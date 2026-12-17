// Bleach: Soul Resurrección recomp launcher. Builds with the .NET Framework csc (C# 5), see compilar.sh.
// Starts bin\BleachRecomp.exe with the chosen resolution, FPS (= simulation rate: 30, 60, 120),
// display mode, aspect ratio and the user's own game dump. "--jogar [--fps N] [--tela T] [--resolucao R]
// [--proporcao P]" starts
// it straight away with the saved options (shortcuts, Steam, Playnite).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;

// The system file picker keeps the Windows shell theme. Launcher-owned
// messages use GDI+ so the same private face is available in the keyboard guide.
sealed class AvisoLauncher : Form
{
    public static DialogResult Mostrar(IWin32Window dono,string mensagem,string titulo,
        MessageBoxButtons botoes=MessageBoxButtons.OK,MessageBoxIcon icone=MessageBoxIcon.None)
    {
        if (!RecursosControle.FonteDisponivel) return MessageBox.Show(dono,mensagem,titulo,botoes,icone);
        using (var janela=new AvisoLauncher(dono,mensagem,titulo,botoes,icone,null))
            return dono==null ? janela.ShowDialog() : janela.ShowDialog(dono);
    }

    // A question whose answers are the given captions (plus Cancel). Returns the chosen index, or -1.
    static readonly DialogResult[] Escolhas={DialogResult.Yes,DialogResult.No,DialogResult.Retry,DialogResult.Ignore};
    public static int Escolher(IWin32Window dono,string mensagem,string titulo,params string[] opcoes)
    {
        using (var janela=new AvisoLauncher(dono,mensagem,titulo,MessageBoxButtons.OK,MessageBoxIcon.Question,opcoes)) {
            var r=dono==null ? janela.ShowDialog() : janela.ShowDialog(dono);
            return Array.IndexOf(Escolhas,r);
        }
    }

    AvisoLauncher(IWin32Window dono,string mensagem,string titulo,MessageBoxButtons botoes,MessageBoxIcon icone,string[] opcoes)
    {
        Text=titulo; BackColor=EstiloControle.Fundo; ForeColor=Tema.Texto;
        Font=RecursosControle.FonteDisponivel ? RecursosControle.Fonte(10,GraphicsUnit.Point) : new Font("Segoe UI",10f);
        AutoScaleMode=AutoScaleMode.None; FormBorderStyle=FormBorderStyle.FixedDialog;
        StartPosition=dono==null ? FormStartPosition.CenterScreen : FormStartPosition.CenterParent;
        ShowInTaskbar=false; MinimizeBox=false; MaximizeBox=false;
        ShowIcon=icone!=MessageBoxIcon.None;
        if (ShowIcon) Icon=icone==MessageBoxIcon.Error ? SystemIcons.Error :
            icone==MessageBoxIcon.Warning ? SystemIcons.Warning : SystemIcons.Information;

        float k=JanelaLauncher.K;
        var area=(dono==null ? Screen.FromPoint(Cursor.Position) : Screen.FromHandle(dono.Handle)).WorkingArea;
        int pad=(int)(18*k), largura=Math.Min((int)(535*k),area.Width-2*pad);
        var leitura=new Panel { Dock=DockStyle.Fill,AutoScroll=true,Padding=new Padding(pad) };
        var rotulo=new Label { Text=RecursosControle.ParaExibir(mensagem),UseMnemonic=false,UseCompatibleTextRendering=true,
            AutoSize=true,MaximumSize=new Size(largura-2*pad-SystemInformation.VerticalScrollBarWidth,0),
            Location=new Point(pad,pad),Margin=Padding.Empty };
        leitura.Controls.Add(rotulo);
        KeyPreview=true;
        KeyDown+=delegate(object sender,KeyEventArgs e) {
            if (e.Control && e.KeyCode==Keys.C) {
                try { Clipboard.SetText(mensagem); } catch (System.Runtime.InteropServices.ExternalException) {}
                e.SuppressKeyPress=true;
            }
        };
        var rodape=new FlowLayoutPanel { Dock=DockStyle.Bottom,FlowDirection=FlowDirection.RightToLeft,
            WrapContents=false,Height=(int)(52*k), Padding=new Padding(0,(int)(6*k),pad,0) };
        Controls.Add(leitura); Controls.Add(rodape);
        if (opcoes!=null) {
            // Right-to-left flow: Cancel at the right, the first option at the left.
            CancelButton=Adicionar(rodape,L.T("cancelar"),DialogResult.Cancel,k);
            Button primeiro=null;
            for (int i=Math.Min(opcoes.Length,Escolhas.Length)-1;i>=0;i--) primeiro=Adicionar(rodape,opcoes[i],Escolhas[i],k);
            AcceptButton=primeiro;
        } else if (botoes==MessageBoxButtons.YesNoCancel || botoes==MessageBoxButtons.YesNo) {
            if (botoes==MessageBoxButtons.YesNoCancel) CancelButton=Adicionar(rodape,L.T("cancelar"),DialogResult.Cancel,k);
            var nao=Adicionar(rodape,L.T("resposta_nao"),DialogResult.No,k);
            if (botoes==MessageBoxButtons.YesNo) CancelButton=nao;
            AcceptButton=Adicionar(rodape,L.T("resposta_sim"),DialogResult.Yes,k);
        } else {
            var ok=Adicionar(rodape,"OK",DialogResult.OK,k);
            AcceptButton=ok; CancelButton=ok;
        }
        int altura=rotulo.GetPreferredSize(new Size(rotulo.MaximumSize.Width,0)).Height;
        ClientSize=new Size(largura,Math.Min(area.Height-3*pad,Math.Max((int)(125*k),altura+2*pad+rodape.Height)));
    }
    static Button Adicionar(Control pai,string texto,DialogResult resultado,float k)
    {
        var b=new Button { Text=texto,DialogResult=resultado,FlatStyle=FlatStyle.Flat,
            BackColor=EstiloControle.Painel,ForeColor=Tema.Texto,UseCompatibleTextRendering=true,
            Size=new Size(Math.Max((int)(86*k),TextRenderer.MeasureText(texto,pai.Font).Width+(int)(24*k)),(int)(32*k)),
            Margin=new Padding((int)(6*k),0,0,0) };
        pai.Controls.Add(b);
        return b;
    }
}

// Small modal wait box: runs the work off the UI thread, keeps the window responsive.
class Espera : Form
{
    readonly ProgressBar barra;
    public static T Rodar<T>(IWin32Window dono, string mensagem, Func<T> trabalho)
    {
        return Rodar(dono, mensagem, p => trabalho());
    }
    public static T Rodar<T>(IWin32Window dono, string mensagem, Func<Action<int>, T> trabalho)
    {
        T resultado = default(T); Exception erro = null;
        using (var f = new Espera(mensagem))
        {
            bool pronto = false;
            f.FormClosing += delegate(object sender, FormClosingEventArgs e) {
                if (!pronto && e.CloseReason == CloseReason.UserClosing) e.Cancel = true;
            };
            f.Shown += delegate
            {
                var t = new System.Threading.Thread(() =>
                {
                    try {
                        resultado = trabalho(p => f.BeginInvoke((Action)delegate {
                            f.barra.Style = ProgressBarStyle.Continuous;
                            f.barra.Value = p;
                        }));
                    } catch (Exception ex) { erro = ex; }
                    f.BeginInvoke((Action)delegate { pronto = true; f.Close(); });
                });
                t.IsBackground = true; t.Start();
            };
            if (dono != null) f.ShowDialog(dono); else f.ShowDialog();
        }
        if (erro != null) throw erro;
        return resultado;
    }
    Espera(string mensagem)
    {
        Text = Instalacao.Titulo; FormBorderStyle = FormBorderStyle.FixedDialog; ControlBox = false;
        StartPosition = FormStartPosition.CenterParent; ShowInTaskbar = false;
        BackColor = Color.FromArgb(14, 14, 18); ForeColor = Tema.Texto;
        ClientSize = new Size((int)(460 * JanelaLauncher.K), (int)(110 * JanelaLauncher.K));
        var l = new Label { Text = mensagem, AutoSize = false, Dock = DockStyle.Top, Height = (int)(64 * JanelaLauncher.K),
                            TextAlign = ContentAlignment.MiddleCenter, Font = Tema.Fonte(10f,"Segoe UI",FontStyle.Regular), UseCompatibleTextRendering=true };
        barra = new ProgressBar { Style = ProgressBarStyle.Marquee, Dock = DockStyle.Bottom, Height = (int)(18 * JanelaLauncher.K) };
        Controls.Add(l); Controls.Add(barra);
        Padding = new Padding((int)(16 * JanelaLauncher.K));
    }
}

// Brings BLUS30769 saves into the recomp: from an RPCS3 install, a folder or a .zip. The recomp reads
// them from gamedata\dev_hdd0\home\00000001\savedata (cellSaveData.c); its own saves there are moved aside first.
static class ImportacaoSave
{
    const string Prefixo = "BLUS30769";
    public static string Destino
    {
        get { return Path.Combine(Instalacao.Dados, "gamedata", "dev_hdd0", "home", "00000001", "savedata"); }
    }

    static bool EhSave(string pasta)
    {
        return Path.GetFileName(pasta).StartsWith(Prefixo, StringComparison.OrdinalIgnoreCase) &&
               File.Exists(Path.Combine(pasta, "PARAM.SFO"));
    }

    // The BLUS30769 save folders directly inside a savedata folder.
    public static string[] Saves(string savedata)
    {
        var r = new List<string>();
        try {
            if (Directory.Exists(savedata))
                foreach (var d in Directory.GetDirectories(savedata, Prefixo + "*"))
                    if (EhSave(d)) r.Add(d);
        } catch (IOException) {} catch (UnauthorizedAccessException) {}
        r.Sort(StringComparer.OrdinalIgnoreCase);
        return r.ToArray();
    }

    static DateTime UltimaGravacao(string save)
    {
        var t = Directory.GetLastWriteTimeUtc(save);
        foreach (var f in Directory.GetFiles(save)) { var u = File.GetLastWriteTimeUtc(f); if (u > t) t = u; }
        return t;
    }
    public static string Data(string save) { return UltimaGravacao(save).ToLocalTime().ToString("yyyy-MM-dd HH:mm"); }

    // RPCS3: from rpcs3.exe (its dev_hdd0, or the one config\vfs.yml points to; the user with the
    // latest save) or a PARAM.SFO inside a save.
    public static string[] DoRpcs3(string escolhido)
    {
        string pasta = Path.GetDirectoryName(Path.GetFullPath(escolhido));
        if (String.Equals(Path.GetFileName(escolhido), "PARAM.SFO", StringComparison.OrdinalIgnoreCase)) {
            string savedata = Path.GetDirectoryName(pasta);
            return savedata == null ? new string[0] : Saves(savedata);
        }
        var hdd0 = new List<string>();
        try {
            string vfs = Path.Combine(pasta, "config", "vfs.yml");
            if (File.Exists(vfs))
                foreach (var linha in File.ReadAllLines(vfs)) {
                    string l = linha.Trim();
                    if (!l.StartsWith("/dev_hdd0/:")) continue;
                    string v = l.Substring("/dev_hdd0/:".Length).Trim().Trim('"', '\'')
                                .Replace("$(EmulatorDir)", pasta + "\\").Replace('/', '\\');
                    if (v.Length > 0) hdd0.Add(Path.IsPathRooted(v) ? v : Path.Combine(pasta, v));
                }
        } catch (IOException) {} catch (UnauthorizedAccessException) {} catch (ArgumentException) {}
        hdd0.Add(Path.Combine(pasta, "dev_hdd0"));
        string[] melhor = new string[0]; DateTime recente = DateTime.MinValue;
        foreach (var h in hdd0) {
            string home = Path.Combine(h, "home");
            string[] usuarios;
            try { usuarios = Directory.Exists(home) ? Directory.GetDirectories(home) : new string[0]; }
            catch (IOException) { continue; } catch (UnauthorizedAccessException) { continue; }
            foreach (var usuario in usuarios) {
                var saves = Saves(Path.Combine(usuario, "savedata"));
                foreach (var s in saves) {
                    var t = UltimaGravacao(s);
                    if (melhor.Length == 0 || t > recente) { recente = t; melhor = saves; }
                }
            }
        }
        return melhor;
    }

    // A folder (a recomp's data folder, a backup, an extracted .zip): every BLUS30769 save below it,
    // the latest copy of each name, leaving out the saves this recomp is using now.
    public static string[] Procurar(string pasta)
    {
        var achados = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string atual = Path.GetFullPath(Destino).TrimEnd('\\') + "\\";
        var fila = new Queue<KeyValuePair<string, int>>();
        fila.Enqueue(new KeyValuePair<string, int>(Path.GetFullPath(pasta), 0));
        while (fila.Count > 0) {
            var item = fila.Dequeue();
            string d = item.Key;
            if ((d.TrimEnd('\\') + "\\").StartsWith(atual, StringComparison.OrdinalIgnoreCase)) continue;
            if (EhSave(d)) {
                string nome = Path.GetFileName(d), outro;
                if (!achados.TryGetValue(nome, out outro) || UltimaGravacao(d) > UltimaGravacao(outro)) achados[nome] = d;
                continue;
            }
            if (item.Value >= 8) continue;
            try { foreach (var f in Directory.GetDirectories(d)) fila.Enqueue(new KeyValuePair<string, int>(f, item.Value + 1)); }
            catch (IOException) {} catch (UnauthorizedAccessException) {}
        }
        var r = new List<string>(achados.Values);
        r.Sort((a, b) => StringComparer.OrdinalIgnoreCase.Compare(Path.GetFileName(a), Path.GetFileName(b)));
        return r.ToArray();
    }

    // A .zip: unpacked into a scratch folder of the data folder (the caller deletes it), then searched.
    public static string Desempacotar(string zip)
    {
        long total = 0;
        using (var arquivo = System.IO.Compression.ZipFile.OpenRead(zip))
            foreach (var e in arquivo.Entries) total += e.Length;
        if (total > 512L * 1024 * 1024) throw new IOException(L.T("save_zip_grande"));
        string temp = Path.Combine(Instalacao.Dados, "save-zip-temp");
        if (Directory.Exists(temp)) Directory.Delete(temp, true);
        // Entries that would land outside temp are refused by ExtractToDirectory (IOException).
        System.IO.Compression.ZipFile.ExtractToDirectory(zip, temp);
        return temp;
    }

    static readonly string[] Conteudo = { "ICON0.PNG", "ICON1.PAM", "PIC1.PNG", "SND0.AT3", "PARAM.SFO", "PARAM.PFD" };

    // Copies the given save folders into the recomp. Returns the folder the recomp's previous saves
    // were moved to, or null when it had none.
    public static string Importar(string[] saves)
    {
        string destino = Destino;
        string atual = Path.GetFullPath(destino).TrimEnd('\\') + "\\";
        foreach (var s in saves)
            if ((Path.GetFullPath(s).TrimEnd('\\') + "\\").StartsWith(atual, StringComparison.OrdinalIgnoreCase))
                throw new IOException(L.T("save_mesma_pasta"));
        if (saves.Length == 0) throw new IOException(L.T("save_nao_achou_outro"));

        // Copied next to savedata first, so a failed copy leaves the current saves untouched.
        string preparo = Path.Combine(Path.GetDirectoryName(destino), "savedata-importando");
        if (Directory.Exists(preparo)) Directory.Delete(preparo, true);
        Directory.CreateDirectory(preparo);
        foreach (var s in saves) {
            string alvo = Path.Combine(preparo, Path.GetFileName(s));
            Directory.CreateDirectory(alvo);
            var seguros = new List<string>();
            foreach (var f in Directory.GetFiles(s)) {
                string nome = Path.GetFileName(f);
                // RPCS3 keeps no PARAM.PFD and a console's is signed binary data; a recomp's is rebuilt below.
                if (String.Equals(nome, "PARAM.PFD", StringComparison.OrdinalIgnoreCase)) continue;
                File.Copy(f, Path.Combine(alvo, nome));
                if (Array.IndexOf(Conteudo, nome.ToUpperInvariant()) < 0) seguros.Add(nome);
            }
            // The recomp's PARAM.PFD lists the files the game wrote as SECUREFILE, one per line
            // (cellSaveData.c pfd_add). The game writes its data file (GAME.DAT) that way.
            if (seguros.Count > 0)
                File.WriteAllText(Path.Combine(alvo, "PARAM.PFD"), String.Join("\n", seguros.ToArray()) + "\n",
                                  new UTF8Encoding(false));
        }

        string anterior = null;
        var atuais = Saves(destino);
        if (atuais.Length > 0) {
            anterior = Path.Combine(Instalacao.Dados, "saves-anteriores", DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss"));
            Directory.CreateDirectory(anterior);
            foreach (var s in atuais) Directory.Move(s, Path.Combine(anterior, Path.GetFileName(s)));
        }
        Directory.CreateDirectory(destino);
        foreach (var s in Directory.GetDirectories(preparo)) Directory.Move(s, Path.Combine(destino, Path.GetFileName(s)));
        Directory.Delete(preparo, true);
        return anterior;
    }
}

// Opens the community's Discord invite. Discord's own mark, drawn from its outline (no image file),
// as Discord's brand guidelines allow for linking to a server.
sealed class BotaoDiscord : Button
{
    public const string Convite = "https://discord.gg/mguEhmjyUF";
    static readonly Color Cor = Color.FromArgb(88, 101, 242);   // Discord's "Blurple"
    // The mark in a 24-unit box (path data as published in Simple Icons, CC0).
    const string Marca =
        "M20.317 4.3698a19.7913 19.7913 0 00-4.8851-1.5152.0741.0741 0 00-.0785.0371c-.211.3753-.4447.8648-.6083 1.2495" +
        "-1.8447-.2762-3.68-.2762-5.4868 0-.1636-.3933-.4058-.8742-.6177-1.2495a.077.077 0 00-.0785-.037 19.7363 19.7363 0 00" +
        "-4.8852 1.515.0699.0699 0 00-.0321.0277C.5334 9.0458-.319 13.5799.0992 18.0578a.0824.0824 0 00.0312.0561c2.0528 1.5076" +
        " 4.0413 2.4228 5.9929 3.0294a.0777.0777 0 00.0842-.0276c.4616-.6304.8731-1.2952 1.226-1.9942a.076.076 0 00-.0416-.1057" +
        "c-.6528-.2476-1.2743-.5495-1.8722-.8923a.077.077 0 01-.0076-.1277c.1258-.0943.2517-.1923.3718-.2914a.0743.0743 0 01" +
        ".0776-.0105c3.9278 1.7933 8.18 1.7933 12.0614 0a.0739.0739 0 01.0785.0095c.1202.099.246.1981.3728.2924a.077.077 0 01" +
        "-.0066.1276 12.2986 12.2986 0 01-1.873.8914.0766.0766 0 00-.0407.1067c.3604.698.7719 1.3628 1.225 1.9932a.076.076 0 00" +
        ".0842.0286c1.961-.6067 3.9495-1.5219 6.0023-3.0294a.077.077 0 00.0313-.0552c.5004-5.177-.8382-9.6739-3.5485-13.6604" +
        "a.061.061 0 00-.0312-.0286zM8.02 15.3312c-1.1825 0-2.1569-1.0857-2.1569-2.419 0-1.3332.9555-2.4189 2.157-2.4189" +
        " 1.2108 0 2.1757 1.0952 2.1568 2.419 0 1.3332-.9555 2.4189-2.1569 2.4189zm7.9748 0c-1.1825 0-2.1569-1.0857-2.1569" +
        "-2.419 0-1.3332.9554-2.4189 2.1569-2.4189 1.2108 0 2.1757 1.0952 2.1568 2.419 0 1.3332-.946 2.4189-2.1568 2.4189Z";
    bool sobre;

    public BotaoDiscord()
    {
        FlatStyle=FlatStyle.Flat; Cursor=Cursors.Hand; Text="Discord"; AccessibleName="Discord";
        Font=new Font("Segoe UI Semibold",9.5f); ForeColor=Color.White; BackColor=Cor;
        FlatAppearance.BorderSize=0;
        SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);
        Click+=delegate { try { Process.Start(Convite); } catch { } };
    }
    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); sobre=true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); sobre=false; Invalidate(); }

    // Width for a given height: the mark, the caption and the padding around them.
    public Size Tamanho(int altura)
    {
        int texto=TextRenderer.MeasureText(Text,Font).Width;
        return new Size(altura/2+altura*3/5+altura/4+texto+altura/2,altura);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g=e.Graphics;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        using (var fundo=new SolidBrush(sobre ? Color.FromArgb(71,82,196) : Cor)) g.FillRectangle(fundo,ClientRectangle);
        int h=Height, lado=h*3/5, x=h/2;
        using (var marca=Caminho(new RectangleF(x,(h-lado)/2f,lado,lado)))
            g.FillPath(Brushes.White,marca);
        var area=new Rectangle(x+lado+h/4,0,Width-(x+lado+h/4),h);
        TextRenderer.DrawText(g,Text,Font,area,ForeColor,TextFormatFlags.VerticalCenter|TextFormatFlags.Left|TextFormatFlags.NoPadding);
        if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(g,Rectangle.Inflate(ClientRectangle,-2,-2));
    }

    // A small SVG path reader: M L H V C S Z (absolute and relative). The mark's arcs are hairline
    // corner roundings (under 0.1 of 24 units), drawn as straight lines.
    public static GraphicsPath Caminho(RectangleF caixa)
    {
        var p=new GraphicsPath(FillMode.Alternate);
        string s=Marca; int i=0; char cmd=' ';
        float x=0,y=0,x0=0,y0=0,cx=0,cy=0;
        Func<float> num=delegate {
            while (i<s.Length && (s[i]==' '||s[i]==',')) i++;
            int ini=i; bool ponto=false;
            if (i<s.Length && (s[i]=='-'||s[i]=='+')) i++;
            while (i<s.Length && (char.IsDigit(s[i]) || (s[i]=='.' && !ponto))) { if (s[i]=='.') ponto=true; i++; }
            return float.Parse(s.Substring(ini,i-ini),System.Globalization.CultureInfo.InvariantCulture);
        };
        Func<float> flag=delegate { while (s[i]==' '||s[i]==',') i++; return s[i++]-'0'; };
        Func<float,float,PointF> P=(px,py)=>new PointF(caixa.X+px*caixa.Width/24f,caixa.Y+py*caixa.Height/24f);
        while (true) {
            while (i<s.Length && (s[i]==' '||s[i]==',')) i++;
            if (i>=s.Length) break;
            if (char.IsLetter(s[i])) cmd=s[i++];
            bool rel=char.IsLower(cmd);
            float ox=rel?x:0, oy=rel?y:0;
            switch (char.ToUpper(cmd)) {
            case 'M': x=ox+num(); y=oy+num(); x0=x; y0=y; p.StartFigure(); cx=x; cy=y; cmd=rel?'l':'L'; break;
            case 'L': { float nx=ox+num(), ny=oy+num(); p.AddLine(P(x,y),P(nx,ny)); x=nx; y=ny; cx=x; cy=y; break; }
            case 'H': { float nx=ox+num(); p.AddLine(P(x,y),P(nx,y)); x=nx; cx=x; cy=y; break; }
            case 'V': { float ny=oy+num(); p.AddLine(P(x,y),P(x,ny)); y=ny; cx=x; cy=y; break; }
            case 'C': {
                float x1=ox+num(), y1=oy+num(), x2=ox+num(), y2=oy+num(), nx=ox+num(), ny=oy+num();
                p.AddBezier(P(x,y),P(x1,y1),P(x2,y2),P(nx,ny)); cx=x2; cy=y2; x=nx; y=ny; break; }
            case 'S': {
                float x1=2*x-cx, y1=2*y-cy, x2=ox+num(), y2=oy+num(), nx=ox+num(), ny=oy+num();
                p.AddBezier(P(x,y),P(x1,y1),P(x2,y2),P(nx,ny)); cx=x2; cy=y2; x=nx; y=ny; break; }
            case 'A': {
                num(); num(); num(); flag(); flag();
                float nx=ox+num(), ny=oy+num(); p.AddLine(P(x,y),P(nx,ny)); x=nx; y=ny; cx=x; cy=y; break; }
            case 'Z': p.CloseFigure(); x=x0; y=y0; cx=x; cy=y; break;
            default: throw new FormatException("path: "+cmd);
            }
        }
        return p;
    }
}

// A command, rather than a setting in the language/graphics option groups.
// Button keeps the native keyboard, focus and accessibility behaviour.
sealed class BotaoControles : Button
{
    bool sobre;
    public BotaoControles()
    {
        FlatStyle=FlatStyle.Flat;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor,true);
        SetStyle(ControlStyles.Opaque,false);
        BackColor=Color.Transparent; UseVisualStyleBackColor=false;
        Cursor=Cursors.Hand; Font=new Font("Segoe UI",12f);
        Size=new Size(166,37);
    }

    // The angled frame is also the native button's window region. Windows
    // leaves its four outside corners to the wallpaper even on focus/hover.
    PointF[] Contorno(float k)
    {
        return new[]{new PointF(8*k,1*k),new PointF(Width-k,k),
            new PointF(Width-9*k,Height-k),new PointF(k,Height-k)};
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        if (Width<12 || Height<4) return;
        using (var path=new GraphicsPath()) {
            path.AddPolygon(Contorno(JanelaLauncher.K));
            Region=new Region(path);
        }
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); sobre=true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); sobre=false; Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g=e.Graphics;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
        float k=g.DpiX/96f, w=Width, h=Height, meio=h/2;
        if (w<2 || h<2) return;
        var contorno=Contorno(k);
        bool ativo=sobre || (Focused && ShowFocusCues);
        using (var fundo=new LinearGradientBrush(ClientRectangle,
            ativo ? Color.FromArgb(222,79,146,166) : Color.FromArgb(173,78,142,162),
            Color.FromArgb(73,77,135,154),0f))
        using (var borda=new Pen(ativo ? Color.FromArgb(226,242,245) : Color.FromArgb(135,193,210),k)) {
            g.FillPolygon(fundo,contorno); g.DrawPolygon(borda,contorno);
        }
        // The four face buttons form the same diamond used in the layout picker.
        float x=24*k, r=2.4f*k, passo=5.2f*k;
        using (var aro=new Pen(Color.FromArgb(228,241,245),k))
        using (var ouro=new SolidBrush(Color.FromArgb(247,202,72))) {
            g.DrawEllipse(aro,x-r,meio-passo-r,2*r,2*r);
            g.DrawEllipse(aro,x-r-passo,meio-r,2*r,2*r);
            g.DrawEllipse(aro,x-r+passo,meio-r,2*r,2*r);
            g.FillEllipse(ouro,x-r,meio+passo-r,2*r,2*r);
        }
        Tema.TextoCentralizado(g,Text,Font,new RectangleF(38*k,0,w-51*k,h),Color.WhiteSmoke);
        if (Focused && ShowFocusCues)
            ControlPaint.DrawFocusRectangle(g,Rectangle.Inflate(ClientRectangle,-(int)(10*k),-(int)(4*k)),Color.White,Color.Black);
    }
}

// Keep the native list, scrolling, keyboard and accessibility. Only the
// closed field's arrow and edge use the launcher's palette.
sealed class ListaDeTexto : ComboBox
{
    protected override void WndProc(ref Message m)
    {
        const int WM_PAINT=0x0f, WM_PRINT=0x317, WM_PRINTCLIENT=0x318;
        int msg=m.Msg; IntPtr dc=m.WParam;
        base.WndProc(ref m);
        if (msg!=WM_PAINT && msg!=WM_PRINT && msg!=WM_PRINTCLIENT) return;
        if (!IsHandleCreated || Width<4 || Height<4 || (msg!=WM_PAINT && dc==IntPtr.Zero)) return;
        using (var g=msg==WM_PAINT ? CreateGraphics() : Graphics.FromHdc(dc)) {
            float k=g.DpiX/96f;
            int largura=Math.Min(Width,SystemInformation.VerticalScrollBarWidth+(int)(3*k));
            int x=Width-largura;
            using (var tinta=new SolidBrush(BackColor)) g.FillRectangle(tinta,x,0,largura,Height);
            using (var borda=new Pen(Color.FromArgb(112,155,170),k))
                g.DrawRectangle(borda,k/2,k/2,Width-k,Height-k);
            float cx=x+largura/2f, cy=Height/2f;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            using (var seta=new Pen(Color.FromArgb(187,229,240),1.5f*k))
                g.DrawLines(seta,new[]{new PointF(cx-4*k,cy-2*k),new PointF(cx,cy+2*k),new PointF(cx+4*k,cy-2*k)});
        }
    }
}

class JanelaLauncher : Form
{
    readonly Opcoes cfg;
    Image fundo;
    Bitmap fundoComposto;
    Rectangle areaDoFundo;
    Grupo resolucao, fps, tela, vsync, idioma, proporcao, profundidade, frameGen;
    ComboBox texto;
    string TextoSelecionado { get { return ((Traducao.Idioma)texto.SelectedItem).Codigo; } }
    Label rotuloJogo, rResolucao, rFps, rTela, rVsync, rJogo, rTexto, rProporcao, rProfundidade, rFrameGen;
    Opcao trocar;
    Button importarSave;
    BotaoDiscord discord;
    BotaoControles controles;
    Func<string> estado = () => "";   // the game line, rebuilt when the language changes
    BotaoJogar jogar;
    string raizJogo;   // the chosen dump: an .iso or a folder root
    bool elfPronto, fonteAplicada;
    Point arrasto;
    bool layoutAtivo;
    readonly Panel ajustes = new Panel { AutoScroll=true, BackColor=Color.Transparent };
    int fimCabecalho, inicioRodape;
    Opcao fechar, minimizar;

    public JanelaLauncher(Opcoes opcoes)
    {
        cfg = opcoes;
        Text = Instalacao.Titulo;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1104, 621);
        AutoScaleMode=AutoScaleMode.None;
        DoubleBuffered = true;
        BackColor = Color.Black;
        try { Icon = Icon.ExtractAssociatedIcon(typeof(JanelaLauncher).Assembly.Location); } catch { }
        fundo = Arte.Fundo(true);

        MontarControles();
        // Laid out at 96 DPI; fonts are in points and already follow the monitor DPI.
        Scale(new SizeF(K, K));
        var area=Screen.FromPoint(Cursor.Position).WorkingArea;
        ClientSize=new Size(Math.Min(ClientSize.Width,area.Width),Math.Min(ClientSize.Height,area.Height));
        ValidarJogo(cfg["jogo"], false);
        layoutAtivo=true;
        OrganizarInterface();

        MouseDown += delegate(object o, MouseEventArgs e) { if (e.Button == MouseButtons.Left) arrasto = e.Location; };
        MouseMove += delegate(object o, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) Location = new Point(Location.X + e.X - arrasto.X, Location.Y + e.Y - arrasto.Y);
        };
        Shown += delegate
        {
            if (raizJogo == null)
            {
                AvisoLauncher.Mostrar(this, L.T("pedir_dump"), Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                EscolherJogo();
            }
            else OferecerRecompilar();
        };
    }

    // BSRMaster (fork): BSRMaster installed (or removed) its patch for the recomp. The game is recompiled
    // with it by the installed copy of the setup (it needs administrator rights for Program Files).
    // Returns true while that runs: the launcher is hidden and comes back when it ends.
    bool recompilarDepois;
    bool OferecerRecompilar()
    {
        if (recompilarDepois || !Instalacao.PatchBsrPendente()) return false;
        bool comPatch = File.Exists(Instalacao.PatchBsr);
        if (AvisoLauncher.Escolher(this, L.T(comPatch ? "bsr_recompilar" : "bsr_recompilar_sem"), Text,
                                   L.T("bsr_agora"), L.T("bsr_depois")) != 0) { recompilarDepois = true; return false; }
        if (Process.GetProcessesByName(Path.GetFileNameWithoutExtension(Instalacao.Jogo)).Length > 0)
        {
            AvisoLauncher.Mostrar(this, L.T("bsr_jogo_aberto"), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
        Process p;
        try
        {
            p = Process.Start(new ProcessStartInfo(Path.Combine(Instalacao.Pasta, "Desinstalar.exe"),
                "/recompilar /idioma " + L.Idioma + " /dados \"" + Instalacao.Dados + "\"") { UseShellExecute = true });
        }
        catch (Exception) { recompilarDepois = true; return false; }   // e.g. the administrator prompt was declined
        if (p == null) return false;
        Hide();
        var t = new System.Threading.Thread(() =>
        {
            p.WaitForExit();
            int codigo = p.ExitCode;
            BeginInvoke((Action)delegate
            {
                Show(); Activate();
                if (codigo == 0 && !Instalacao.PatchBsrPendente())
                    AvisoLauncher.Mostrar(this, L.T(comPatch ? "bsr_pronto" : "bsr_pronto_sem"), Text,
                                          MessageBoxButtons.OK, MessageBoxIcon.Information);
                else recompilarDepois = true;   // cancelled or failed: the previous game is kept
            });
        });
        t.IsBackground = true; t.Start();
        return true;
    }

    void SalvarCfg(bool exigirGravacao = false)
    {
        cfg["resolucao"] = resolucao.Valor; cfg["fps"] = fps.Valor; cfg["tela"] = tela.Valor; cfg["vsync"] = vsync.Valor; cfg["idioma"] = L.Idioma;
        cfg["framegen"] = frameGen.Valor;
        cfg["proporcao"] = proporcao.Valor;
        cfg["dof"] = profundidade.Valor;
        if (texto.Items.Count>1) cfg["texto"] = TextoSelecionado;
        if (raizJogo != null) cfg["jogo"] = raizJogo;
        if (exigirGravacao) cfg.Gravar(); else cfg.Salvar();
    }

    Label Rotulo(Control pai)
    {
        var l = new Label { AutoSize = true, BackColor = Color.Transparent, ForeColor = Color.FromArgb(221,224,228),
                            Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
        pai.Controls.Add(l); return l;
    }

    void MontarControles()
    {
        Controls.Add(ajustes);
        rResolucao = Rotulo(ajustes);
        resolucao = new Grupo(ajustes, 0, 0, 68, "720p", "720p", "1080p", "1080p", "1440p", "1440p", "4K", "4K");
        rFps = Rotulo(ajustes);
        fps = new Grupo(ajustes, 0, 0, 60, "30", "30", "60", "60", "120", "120");
        rTela = Rotulo(ajustes);
        tela = new Grupo(ajustes, 0, 0, 100, "", "semborda", "", "janela");
        // V-Sync off presents at once and may tear (VRR monitors and the lowest latency).
        rVsync = Rotulo(ajustes);
        vsync = new Grupo(ajustes, 0, 0, 52, "", "on", "", "off");
        vsync.Valor = Execucao.VSync(cfg["vsync"]);
        rProfundidade = Rotulo(ajustes);
        profundidade = new Grupo(ajustes, 0, 0, 52, "", "on", "", "off");
        profundidade.Valor = cfg["dof"] == "off" ? "off" : "on";
        resolucao.Valor = cfg.Ou("resolucao", "4K"); fps.Valor = cfg.Ou("fps", "60"); tela.Valor = Execucao.Tela(cfg["tela"]);
        if (resolucao.Valor == null) resolucao.Valor = "4K";
        if (fps.Valor == null) fps.Valor = "60";
        rFrameGen = Rotulo(ajustes);
        frameGen = new Grupo(ajustes, 0, 0, 60, "", "off", "DLSS", "dlss", "FSR", "fsr");
        frameGen.Valor = Execucao.FrameGen(cfg["framegen"]);
        if (tela.Valor == null) tela.Valor = "semborda";

        rJogo = Rotulo(this);
        rotuloJogo = new Label { AutoSize = false, BackColor = Color.Transparent, ForeColor = Tema.Texto,
                                 Font = new Font("Segoe UI", 9.5f),
                                 AutoEllipsis = false, UseMnemonic=false };
        Controls.Add(rotuloJogo);
        trocar = new Opcao("", "jogo");
        trocar.Click += delegate { EscolherJogo(); };
        Controls.Add(trocar);

        // Monitor shape (ultrawide, experimental): wider 3D view, HUD and menus filling the screen.
        rProporcao = Rotulo(ajustes);
        proporcao = new Grupo(ajustes, 0, 0, 40, "", "auto", "16:9", "16:9", "21:9", "21:9", "32:9", "32:9");
        proporcao.Valor = Execucao.Proporcao(cfg["proporcao"]);
        rProporcao.Visible = Execucao.Ultrawide;
        foreach (var o in proporcao.Opcoes) o.Visible = Execucao.Ultrawide;

        // The game's own text: English (the disc) or the translation shipped in traducao\.
        rTexto = Rotulo(ajustes);
        texto=new ListaDeTexto { DropDownStyle=ComboBoxStyle.DropDownList, FlatStyle=FlatStyle.Flat,
            DrawMode=DrawMode.OwnerDrawFixed, MaxDropDownItems=9, IntegralHeight=true,
            Font=new Font("Segoe UI",10.5f), BackColor=Color.FromArgb(26,44,53), ForeColor=Tema.Texto };
        foreach (var opcao in Traducao.Instalados()) texto.Items.Add(opcao);
        string salvo=Programa.TextoDoJogo(cfg);
        texto.SelectedIndex=0;
        for (int i=0;i<texto.Items.Count;i++)
            if (String.Equals(((Traducao.Idioma)texto.Items[i]).Codigo,salvo,StringComparison.OrdinalIgnoreCase))
                texto.SelectedIndex=i;
        texto.Visible=rTexto.Visible=texto.Items.Count>1;
        texto.DrawItem+=delegate(object sender,DrawItemEventArgs e) {
            if (e.Index<0) return;
            bool realce=(e.State&DrawItemState.Selected)!=0 && (e.State&DrawItemState.ComboBoxEdit)==0;
            using (var cor=new SolidBrush(realce ? Color.FromArgb(42,90,110) : texto.BackColor))
                e.Graphics.FillRectangle(cor,e.Bounds);
            using (var tinta=new SolidBrush(texto.ForeColor))
            using (var formato=new StringFormat { LineAlignment=StringAlignment.Center, FormatFlags=StringFormatFlags.NoWrap,
                    Trimming=StringTrimming.EllipsisCharacter }) {
                var area=e.Bounds; area.Inflate(-Dip(8),0);
                e.Graphics.DrawString(texto.Items[e.Index].ToString(),texto.Font,tinta,area,formato);
            }
            if ((e.State&DrawItemState.Focus)!=0) e.DrawFocusRectangle();
        };
        texto.SelectionChangeCommitted+=delegate { SalvarCfg(); };
        ajustes.Controls.Add(texto);

        jogar = new BotaoJogar { EstiloMenu=true };
        jogar.Click += delegate { Jogar(); };
        Controls.Add(jogar);

        fechar = new Opcao("×", "x") { Location = new Point(1104 - 46, 10), Size = new Size(36, 30) };
        fechar.Font = new Font("Segoe UI", 10f);
        fechar.Click += delegate { SalvarCfg(); Close(); };
        Controls.Add(fechar);
        minimizar = new Opcao("–", "min") { Location = new Point(1104 - 88, 10), Size = new Size(36, 30) };
        minimizar.Click += delegate { WindowState = FormWindowState.Minimized; };
        Controls.Add(minimizar);
        controles = new BotaoControles();
        controles.Click += delegate { using (var editor = new Controles(cfg)) editor.ShowDialog(this); };
        Controls.Add(controles);
        importarSave = new Button { AutoSize=true, AutoSizeMode=AutoSizeMode.GrowAndShrink, FlatStyle=FlatStyle.Flat,
            Padding=new Padding(8,1,8,1), Cursor=Cursors.Hand, Font=new Font("Segoe UI",9.5f),
            BackColor=EstiloControle.Fundo, ForeColor=Tema.Texto, UseCompatibleTextRendering=true };
        importarSave.FlatAppearance.BorderColor=EstiloControle.Suave;
        importarSave.Click += delegate { ImportarSave(); };
        Controls.Add(importarSave);
        discord = new BotaoDiscord();
        Controls.Add(discord);
        idioma = new Grupo(this, 1104 - 88 - 10 - 4 * 46, 10, 40, L.Nomes[0], L.Codigos[0], L.Nomes[1], L.Codigos[1],
                       L.Nomes[2], L.Codigos[2], L.Nomes[3], L.Codigos[3]);
        foreach (var o in idioma.Opcoes) { o.Height = 30; o.Font = new Font("Segoe UI Semibold", 9f); }
        foreach (Control item in ajustes.Controls) {
            var opcao=item as Opcao;
            if (opcao!=null) opcao.EstiloMenu=true;
        }
        foreach (Control item in Controls) {
            var opcao=item as Opcao;
            if (opcao!=null) opcao.EstiloMenu=true;
        }
        idioma.Valor = L.Idioma;
        idioma.Mudou += delegate {
            if (L.Idioma==idioma.Valor) return;
            L.Idioma=idioma.Valor;
            AplicarIdioma();
            SalvarCfg();
        };
        AplicarIdioma();
    }

    const int WS_EX_COMPOSITED=0x02000000, WM_SETREDRAW=0x000B;
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hwnd,int msg,IntPtr wParam,IntPtr lParam);
    [DllImport("user32.dll")] static extern bool RedrawWindow(IntPtr hwnd,IntPtr rect,IntPtr region,uint flags);

    protected override CreateParams CreateParams
    {
        get {
            var cp=base.CreateParams;
            // The form and its child HWNDs present together, including first show.
            cp.ExStyle |= WS_EX_COMPOSITED;
            return cp;
        }
    }

    void AplicarIdioma()
    {
        // Before first show there is no visible frame to preserve. Once open,
        // keep the previous frame until every caption and hit area is ready.
        bool visivel=IsHandleCreated && Visible;
        if (visivel) SendMessage(Handle,WM_SETREDRAW,IntPtr.Zero,IntPtr.Zero);
        SuspendLayout();
        ajustes.SuspendLayout();
        try {
            rResolucao.Text = L.T("resolucao"); rFps.Text = L.T("fps"); rTela.Text = L.T("modo_tela"); rJogo.Text = L.T("jogo"); rTexto.Text = L.T("texto_jogo");
            tela.Opcoes[0].Text = L.T("sem_borda"); tela.Opcoes[1].Text = L.T("janela");
            rVsync.Text = L.T("vsync"); vsync.Opcoes[0].Text = L.T("sim"); vsync.Opcoes[1].Text = L.T("nao");
            rProfundidade.Text = L.T("dof"); profundidade.Opcoes[0].Text = L.T("sim"); profundidade.Opcoes[1].Text = L.T("nao");
            rFrameGen.Text = L.T("framegen"); frameGen.Opcoes[0].Text = L.T("nao");
            rProporcao.Text = L.T("proporcao"); proporcao.Opcoes[0].Text = L.T("auto");
            trocar.Text = L.T("escolher_jogo"); jogar.Text = L.T("jogar");
            controles.Text = L.T("controles");
            importarSave.Text = L.T("save_importar");
            texto.AccessibleName=rTexto.Text;
            rotuloJogo.Text = RecursosControle.ParaExibir(estado());
            OrganizarInterface();
        } finally {
            ajustes.ResumeLayout(true);
            ResumeLayout(true);
            if (visivel) {
                SendMessage(Handle,WM_SETREDRAW,new IntPtr(1),IntPtr.Zero);
                const uint RDW_INVALIDATE=1, RDW_ERASE=4, RDW_ALLCHILDREN=0x80, RDW_FRAME=0x400;
                RedrawWindow(Handle,IntPtr.Zero,IntPtr.Zero,RDW_INVALIDATE|RDW_ERASE|RDW_ALLCHILDREN|RDW_FRAME);
            }
        }
    }

    static int Dip(float n) { return (int)Math.Ceiling(n*K); }

    // One row per setting. Measure the translated labels at the actual DPI
    // before dividing the sidebar into evenly spaced columns for that row.
    void OrganizarInterface()
    {
        if (!layoutAtivo || ClientSize.Width<=0 || ClientSize.Height<=0) return;
        SuspendLayout();
        ajustes.SuspendLayout();
        try {
            int w=ClientSize.Width, h=ClientSize.Height;
            int margem=Dip(24), espaco=Dip(9), topo=Dip(11), botao=Dip(34);
            fechar.Location=new Point(w-margem-fechar.Width,topo);
            minimizar.Location=new Point(fechar.Left-espaco-minimizar.Width,topo);
            int x=minimizar.Left-Dip(20);
            for (int i=idioma.Opcoes.Count-1;i>=0;i--) {
                var o=idioma.Opcoes[i]; x-=o.Width; o.Location=new Point(x,topo); x-=espaco;
            }
            controles.Location=new Point(margem,topo);
            // Header commands in a row after Controls, wrapping below it when the window is narrow.
            int limite=idioma.Opcoes[0].Left-espaco, xCab=controles.Right+espaco, yCab=topo;
            int alturaLinha=controles.Height, fundoCab=controles.Bottom;
            var tamSave=importarSave.PreferredSize;   // AutoSize applies a new caption only after this pass
            foreach (Control c in new Control[] { importarSave, discord }) {
                var tam=c==discord ? discord.Tamanho(tamSave.Height) : tamSave;
                if (xCab+tam.Width>limite) { xCab=margem; yCab=fundoCab+espaco; alturaLinha=tam.Height; }
                c.Bounds=new Rectangle(xCab,yCab+Math.Max(0,(alturaLinha-tam.Height)/2),tam.Width,tam.Height);
                fundoCab=Math.Max(fundoCab,c.Top+tam.Height);
                xCab+=tam.Width+espaco;
            }
            fimCabecalho=Math.Max(fundoCab,fechar.Bottom)+topo;

            int acao=Math.Min(Dip(164),w/5);
            int pasta;
            using (var g=CreateGraphics())
                pasta=Math.Max(Dip(122),(int)Math.Ceiling(g.MeasureString(trocar.Text,trocar.Font).Width)+Dip(20));
            int livre=Math.Max(Dip(90),w-2*margem-acao-pasta-2*Dip(18));
            int caminho=rotuloJogo.GetPreferredSize(new Size(livre,0)).Height;
            int nome=rJogo.PreferredHeight;
            int alturaRodape=Math.Max(Dip(76),nome+Dip(4)+caminho+Dip(22));
            inicioRodape=h-alturaRodape;
            int meio=inicioRodape+alturaRodape/2;
            rJogo.Location=new Point(margem,meio-(nome+Dip(4)+caminho)/2);
            rotuloJogo.SetBounds(margem,rJogo.Bottom+Dip(4),livre,caminho+1);
            jogar.SetBounds(w-margem-acao,meio-Dip(23),acao,Dip(46));
            trocar.SetBounds(jogar.Left-Dip(18)-pasta,meio-botao/2,pasta,botao);

            Label[] legendas={rResolucao,rFps,rFrameGen,rTela,rVsync,rProporcao,rProfundidade,rTexto};
            Grupo[] grupos={resolucao,fps,frameGen,tela,vsync,proporcao,profundidade};
            var linhas=new List<int>();
            int larguraMinima=0, alturaLegenda=0;
            using (var g=CreateGraphics()) {
                for (int i=0;i<grupos.Length;i++) {
                    if (grupos[i]==proporcao && !Execucao.Ultrawide) continue;
                    linhas.Add(i);
                    var pref=legendas[i].GetPreferredSize(Size.Empty);
                    alturaLegenda=Math.Max(alturaLegenda,pref.Height);
                    int maior=0, n=0;
                    foreach (var o in grupos[i].Opcoes) {
                        maior=Math.Max(maior,(int)Math.Ceiling(g.MeasureString(o.Text,o.Font).Width)+Dip(15));
                        n++;
                    }
                    larguraMinima=Math.Max(larguraMinima,Math.Max(pref.Width,n*maior+(n-1)*espaco));
                }
            }
            if (texto.Items.Count>1) {
                linhas.Add(grupos.Length);
                var pref=rTexto.GetPreferredSize(Size.Empty);
                alturaLegenda=Math.Max(alturaLegenda,pref.Height);
                larguraMinima=Math.Max(larguraMinima,pref.Width);
            }
            int painel=Math.Max(larguraMinima+2*margem+SystemInformation.VerticalScrollBarWidth,
                Math.Min(Dip(374),w*35/100));
            ajustes.SetBounds(0,fimCabecalho,painel,Math.Max(1,inicioRodape-fimCabecalho));
            int interno=Dip(6), bloco=alturaLegenda+interno+botao;
            int intervalo=Math.Max(Dip(9),Math.Min(Dip(29),(ajustes.Height-linhas.Count*bloco)/(linhas.Count+1)));
            int conteudo=linhas.Count*(bloco+intervalo)+intervalo;
            ajustes.AutoScrollMinSize=new Size(0,conteudo);
            int coluna=painel-2*margem-(conteudo>ajustes.Height ? SystemInformation.VerticalScrollBarWidth : 0);
            int y=Math.Max(intervalo,(ajustes.Height-conteudo)/2+intervalo)+ajustes.AutoScrollPosition.Y;
            foreach (int i in linhas) {
                legendas[i].Location=new Point(margem,y);
                if (i==grupos.Length) {
                    texto.ItemHeight=Math.Max(1,botao-Dip(6));
                    texto.SetBounds(margem,y+alturaLegenda+interno,coluna,botao);
                    break;
                }
                var opcoes=grupos[i].Opcoes;
                int count=opcoes.Count, celulas=coluna-(count-1)*espaco;
                for (int j=0;j<count;j++) {
                    int esquerda=margem+j*espaco+j*celulas/count;
                    int largura=(j+1)*celulas/count-j*celulas/count;
                    opcoes[j].SetBounds(esquerda,y+alturaLegenda+interno,largura,botao);
                }
                y+=bloco+intervalo;
            }
        } finally { ajustes.ResumeLayout(true); ResumeLayout(false); }
        Invalidate(true);
    }
    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        OrganizarInterface();
    }

    protected override void OnLoad(EventArgs e)
    {
        PrepararFundo();
        base.OnLoad(e);
    }

    void LiberarFundoComposto()
    {
        if (fundoComposto!=null) { fundoComposto.Dispose(); fundoComposto=null; }
    }

    bool PrepararFundo()
    {
        if (!layoutAtivo || fundo==null || ClientSize.Width<1 || ClientSize.Height<1) return false;
        if (fundoComposto!=null && fundoComposto.Size==ClientSize && areaDoFundo==ajustes.Bounds) return true;
        LiberarFundoComposto();
        fundoComposto=new Bitmap(ClientSize.Width,ClientSize.Height,PixelFormat.Format32bppPArgb);
        areaDoFundo=ajustes.Bounds;
        using (var g=Graphics.FromImage(fundoComposto)) {
            g.Clear(BackColor);
            DesenharFundo(g);
        }
        return true;
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        if (!PrepararFundo()) { base.OnPaintBackground(e); return; }
        // WinForms asks the parent for the background of every transparent
        // child. Copy just the requested pixels from the prepared artwork.
        var area=Rectangle.Intersect(ClientRectangle,e.ClipRectangle);
        if (!area.IsEmpty) e.Graphics.DrawImage(fundoComposto,area,area,GraphicsUnit.Pixel);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) {
            layoutAtivo=false;
            LiberarFundoComposto();
            if (fundo!=null) { fundo.Dispose(); fundo=null; }
        }
        base.Dispose(disposing);
    }

    void DesenharFundo(Graphics g)
    {
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        int w=ClientSize.Width, h=ClientSize.Height, painel=ajustes.Width;
        if (w<=0 || h<=0) return;
        // PIC1 is a single composition. Carry its stone texture beneath the
        // settings and keep the face and logo in the open side of the frame.
        float escala=Math.Max((float)h/fundo.Height,(float)w/fundo.Width);
        if (inicioRodape>0) {
            float alturaLivre=(inicioRodape-Dip(23))/.865f;
            escala=Math.Min(escala,Math.Max(.90f*w/fundo.Width,alturaLivre/fundo.Height));
        }
        float iw=fundo.Width*escala, ih=fundo.Height*escala;
        float esquerda=Math.Min(0,Math.Max(w-iw,painel+.45f*(w-painel)-.60f*iw));
        if (iw<w) esquerda=w-iw;
        float yArte=Math.Min((h-ih)*.32f,inicioRodape-Dip(8)-.909f*ih);
        yArte=Math.Max(yArte,Dip(2)-.05f*ih);
        if (esquerda>0) {
            // Extend only the stone margin when fitting the full illustration.
            var salvo=g.Save();
            g.TranslateTransform(esquerda,yArte); g.ScaleTransform(-1,1);
            g.DrawImage(fundo,new RectangleF(0,0,iw,ih)); g.Restore(salvo);
        }
        g.DrawImage(fundo,new RectangleF(esquerda,yArte,iw,ih));
        var lateral=new Rectangle(0,0,Math.Max(2,painel+Dip(104)),h);
        using (var sombra=new LinearGradientBrush(lateral,Color.Black,Color.Transparent,0f)) {
            sombra.InterpolationColors=new ColorBlend {
                Positions=new[]{0f,.56f,.77f,1f},
                Colors=new[]{Color.FromArgb(214,6,9,14),Color.FromArgb(217,6,9,14),
                    Color.FromArgb(194,6,9,14),Color.FromArgb(0,6,9,14)}
            };
            g.FillRectangle(sombra,lateral);
        }
        // The original menu frames its type with fine rules. Only the command
        // strip at the bottom spans the full illustration.
        int guia=Dip(15);
        using (var linha=new Pen(Color.FromArgb(93,209,218,224),Math.Max(1,K*.65f))) {
            g.DrawLine(linha,guia,0,guia,inicioRodape);
            g.DrawLine(linha,0,fimCabecalho,painel-Dip(22),fimCabecalho);
        }
        int inicioIdiomas=idioma.Opcoes[0].Left-Dip(18);
        var ferramentas=new Rectangle(inicioIdiomas,0,w-inicioIdiomas,fechar.Bottom+Dip(9));
        if (ferramentas.Width>0 && ferramentas.Height>0)
            using (var faixa=new LinearGradientBrush(ferramentas,Color.Transparent,Color.Black,0f)) {
                faixa.InterpolationColors=new ColorBlend { Positions=new[]{0f,.10f,1f},
                    Colors=new[]{Color.FromArgb(0,4,5,8),Color.FromArgb(165,4,5,8),Color.FromArgb(202,4,5,8)} };
                g.FillRectangle(faixa,ferramentas);
            }
        using (var faixa=new SolidBrush(Color.FromArgb(226,7,8,12)))
            g.FillRectangle(faixa,0,inicioRodape,w,h-inicioRodape);
        using (var linha=new Pen(Color.FromArgb(155,104,44,48),K))
            g.DrawLine(linha,0,inicioRodape,w,inicioRodape);
        using (var linha=new Pen(Color.FromArgb(79,214,223,230),Math.Max(1,K*.65f)))
            g.DrawLine(linha,0,inicioRodape+Dip(4),w,inicioRodape+Dip(4));
        // Fork credits, in the lower right corner of the illustration (pixels: the bitmap is at 96 DPI).
        using (var fonte=new Font("Segoe UI",11.5f*K,GraphicsUnit.Pixel))
        using (var sombra=new SolidBrush(Color.FromArgb(190,0,0,0)))
        using (var tinta=new SolidBrush(Color.FromArgb(225,232,234,238)))
        using (var formato=new StringFormat { Alignment=StringAlignment.Far, LineAlignment=StringAlignment.Far }) {
            const string creditos="fork by r99pha\ncredits to xPXavierx";
            g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            var area=new RectangleF(0,0,w-Dip(24),inicioRodape-Dip(12));
            g.DrawString(creditos,fonte,sombra,new RectangleF(area.X+1,area.Y+1,area.Width,area.Height),formato);
            g.DrawString(creditos,fonte,tinta,area,formato);
        }
    }

    void AplicarFonteDoDump()
    {
        if (fonteAplicada || !RecursosControle.FonteDisponivel) return;
        SuspendLayout();
        try {
            var itens=new List<Control>();
            foreach (Control item in Controls) if (item!=ajustes) itens.Add(item);
            foreach (Control item in ajustes.Controls) itens.Add(item);
            foreach (Control item in itens) {
                item.Font=RecursosControle.Fonte(item.Font.SizeInPoints,GraphicsUnit.Point);
                var rotulo=item as Label;
                if (rotulo!=null) rotulo.UseCompatibleTextRendering=true;
            }
            Font=RecursosControle.Fonte(10,GraphicsUnit.Point);
            fonteAplicada=true;
        } finally { ResumeLayout(true); }
        Invalidate(true);
    }

    void Estado(Func<string> texto, Color cor) { estado = texto; rotuloJogo.Text = RecursosControle.ParaExibir(texto()); rotuloJogo.ForeColor = cor; AtualizarJogar(); OrganizarInterface(); }

    bool ValidarJogo(string escolhida, bool avisar)
    {
        raizJogo = null; elfPronto = false;
        if (string.IsNullOrEmpty(escolhida)) { Estado(() => L.T("nenhum_jogo"), Color.FromArgb(255, 150, 140)); return false; }
        var dump = new Dump(Dump.EhIso(escolhida) ? escolhida : (Dump.AcharRaiz(escolhida) ?? escolhida));
        Cursor = Cursors.WaitCursor;
        string raiz = dump.Abrir();
        Cursor = Cursors.Default;
        try
        {
            if (raiz == null || !File.Exists(Path.Combine(raiz, "PS3_GAME", "USRDIR", "EBOOT.BIN")))
            {
                Estado(() => L.T("nenhum_jogo"), Color.FromArgb(255, 150, 140));
                if (avisar) AvisoLauncher.Mostrar(this, dump.Iso && raiz == null ? L.T("iso_falhou") : L.T("sem_eboot"),
                    Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            if (!Dump.EhBleach(raiz))
            {
                Estado(() => dump.Origem + L.T("nao_blus"), Color.FromArgb(255, 150, 140));
                if (avisar) AvisoLauncher.Mostrar(this, L.T("nao_bleach"), Text,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            string hash = Dump.HashEbootDivergente(Path.Combine(raiz, "PS3_GAME", "USRDIR", "EBOOT.BIN"));
            if (!Dump.SelecionarRevisao(hash))
            {
                Estado(() => L.T("eboot_reinstalar"), Color.FromArgb(255, 200, 120));
                if (avisar) AvisoLauncher.Mostrar(this, L.T("eboot_reinstalar"), Text);
                return false;
            }
            raizJogo = dump.Origem;
            RecursosControle.Carregar(raiz);
            bool primeiraFonte=!fonteAplicada && RecursosControle.FonteDisponivel;
            AplicarFonteDoDump();
            if (Arte.GuardarDoDump(raiz) || primeiraFonte) {
                var anterior=fundo; fundo=Arte.Fundo(true); anterior.Dispose(); LiberarFundoComposto(); Invalidate(true);
            }
            elfPronto = Dump.ElfPronto();
            if (!elfPronto && avisar)
            {
                string erro = Espera.Rodar(this, L.T("preparando"), () => Dump.Decifrar(raiz));
                if (erro != null) AvisoLauncher.Mostrar(this, erro, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                elfPronto = erro == null;
            }
            bool pronto = elfPronto;
            Estado(() => dump.Origem + (!pronto ? L.T("falta_eboot") : hash == null ? "   ✓ BLUS30769" : "   ⚠ " + L.T("eboot_experimental")),
                   elfPronto && hash == null ? Color.FromArgb(150, 225, 160) : Color.FromArgb(255, 200, 120));
            return elfPronto;
        }
        finally { dump.Fechar(); }
    }

    void EscolherJogo()
    {
        using (var dlg = new OpenFileDialog { Title = "Bleach: Soul Resurrección (BLUS30769)",
                                              Filter = L.T("filtro_jogo"),
                                              CheckFileExists = true, AutoUpgradeEnabled = true })
        {
            try
            {
                if (raizJogo != null) dlg.InitialDirectory = Dump.EhIso(raizJogo) ? Path.GetDirectoryName(raizJogo)
                                                                                    : Path.Combine(raizJogo, "PS3_GAME");
            }
            catch { }
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            ValidarJogo(Dump.EhIso(dlg.FileName) ? dlg.FileName : Path.GetDirectoryName(dlg.FileName), true);
            SalvarCfg();
        }
    }

    void ImportarSave()
    {
        string titulo = L.T("save_importar");
        if (Process.GetProcessesByName(Path.GetFileNameWithoutExtension(Instalacao.Jogo)).Length > 0) {
            AvisoLauncher.Mostrar(this, L.T("save_jogo_aberto"), titulo, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        int fonte = AvisoLauncher.Escolher(this, L.T("save_de_onde"), titulo, "RPCS3", L.T("save_pasta"), L.T("save_zip"));
        if (fonte < 0) return;
        string origem = null, temp = null;
        string[] saves;
        try {
            if (fonte == 0) {
                using (var dlg = new OpenFileDialog { Title = titulo, Filter = L.T("filtro_save_rpcs3"),
                                                      CheckFileExists = true, AutoUpgradeEnabled = true }) {
                    try { if (cfg["rpcs3"] != null && Directory.Exists(cfg["rpcs3"])) dlg.InitialDirectory = cfg["rpcs3"]; } catch { }
                    if (dlg.ShowDialog(this) != DialogResult.OK) return;
                    origem = dlg.FileName;
                    saves = ImportacaoSave.DoRpcs3(origem);
                    if (saves.Length > 0) { cfg["rpcs3"] = Path.GetDirectoryName(origem); SalvarCfg(); }
                }
            } else if (fonte == 1) {
                using (var dlg = new FolderBrowserDialog { Description = L.T("save_escolher_pasta"), ShowNewFolderButton = false }) {
                    try { if (cfg["save_pasta"] != null && Directory.Exists(cfg["save_pasta"])) dlg.SelectedPath = cfg["save_pasta"]; } catch { }
                    if (dlg.ShowDialog(this) != DialogResult.OK) return;
                    origem = dlg.SelectedPath;
                    saves = Espera.Rodar(this, L.T("save_procurando"), () => ImportacaoSave.Procurar(origem));
                    cfg["save_pasta"] = origem; SalvarCfg();
                }
            } else {
                using (var dlg = new OpenFileDialog { Title = titulo, Filter = L.T("filtro_zip"),
                                                      CheckFileExists = true, AutoUpgradeEnabled = true }) {
                    if (dlg.ShowDialog(this) != DialogResult.OK) return;
                    origem = dlg.FileName;
                    temp = Espera.Rodar(this, L.T("save_procurando"), () => ImportacaoSave.Desempacotar(origem));
                    saves = ImportacaoSave.Procurar(temp);
                }
            }
            if (saves.Length == 0) {
                AvisoLauncher.Mostrar(this, L.T(fonte == 0 ? "save_nao_achou" : "save_nao_achou_outro"), titulo,
                                      MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            var lista = new StringBuilder();
            foreach (var s in saves)
                lista.Append("•  ").Append(Path.GetFileName(s)).Append("   (").Append(ImportacaoSave.Data(s)).Append(")\n");
            string pergunta = L.F("save_confirmar", lista.ToString().TrimEnd('\n'), origem);
            if (ImportacaoSave.Saves(ImportacaoSave.Destino).Length > 0) pergunta += "\n\n" + L.T("save_aviso_atual");
            if (AvisoLauncher.Mostrar(this, pergunta, titulo, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            string anterior = ImportacaoSave.Importar(saves);
            AvisoLauncher.Mostrar(this, L.T("save_importado") + (anterior == null ? "" : "\n\n" + L.F("save_anterior", anterior)),
                                  titulo, MessageBoxButtons.OK, MessageBoxIcon.Information);
        } catch (Exception ex) {
            AvisoLauncher.Mostrar(this, L.F("save_erro", ex.Message), titulo, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        } finally {
            if (temp != null) try { Directory.Delete(temp, true); } catch { }
        }
    }

    void AtualizarJogar() { if (jogar != null) jogar.Enabled = raizJogo != null; }

    // Public build: the PS3 system fonts and font modules come from the official firmware file.
    public static string PrepararFirmware(IWin32Window dono)
    {
        string raiz = Firmware.Raiz();
        if (raiz != null) return raiz;
        var r = AvisoLauncher.Mostrar(dono, L.T("pedir_pup"), Instalacao.Titulo, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Information);
        if (r == DialogResult.Cancel) return null;
        if (r == DialogResult.Yes)
            try { Process.Start(L.T("url_sony")); } catch { }
        using (var dlg = new OpenFileDialog { Title = L.T("titulo_pup"), Filter = L.T("filtro_pup"),
                                              CheckFileExists = true })
        {
            if (dlg.ShowDialog(dono) != DialogResult.OK) return null;
            string erro = Espera.Rodar(dono, L.T("extraindo"), () => Firmware.InstalarPup(dlg.FileName));
            if (erro != null) { AvisoLauncher.Mostrar(dono, erro, Instalacao.Titulo, MessageBoxButtons.OK, MessageBoxIcon.Warning); return null; }
        }
        return Firmware.Raiz();
    }

    void Jogar()
    {
        if (raizJogo == null) { EscolherJogo(); return; }
        if (OferecerRecompilar()) return;
        if (!elfPronto && !ValidarJogo(raizJogo, true)) return;
        SalvarCfg();
        string firmware = PrepararFirmware(this);
        if (firmware == null) return;
        var dump = new Dump(raizJogo);
        Cursor = Cursors.WaitCursor;
        string raiz = dump.Abrir();
        Cursor = Cursors.Default;
        if (raiz == null) { AvisoLauncher.Mostrar(this, L.T("nao_abriu"), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
        string res = resolucao.Valor, f = fps.Valor, t = tela.Valor, tx = TextoSelecionado, pr = proporcao.Valor, vs = vsync.Valor, fg = frameGen.Valor;
        Hide();
        var thread = new System.Threading.Thread(() =>
        {
            int codigo; string falha = null;
            try { codigo = Execucao.Rodar(raiz, firmware, res, f, t, Traducao.Preparar(raiz, tx), pr, vs, fg); }
            catch (Exception ex) { codigo = -1; falha = ex.Message; }
            dump.Fechar();
            BeginInvoke((Action)delegate
            {
                Show(); Activate();
                if (falha != null) AvisoLauncher.Mostrar(this, L.T("nao_iniciou") + falha, Text);
                else if (codigo != 0) Programa.AvisarErro(this);
            });
        });
        thread.IsBackground = true; thread.Start();
    }

    public static float K = 1f;   // monitor DPI / 96
}

static class Programa
{
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetProcessDPIAware();

    public static void AvisarErro(IWin32Window dono)
    {
        AvisoLauncher.Mostrar(dono, L.T("erro_jogo") + Instalacao.Logs, Instalacao.Titulo,
            MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    // Any unexpected failure is written to the data folder and shown, never a silent exit.
    static void Falha(Exception ex)
    {
        try { Directory.CreateDirectory(Instalacao.Dados);
              File.WriteAllText(Path.Combine(Instalacao.Dados, "launcher-erro.txt"), DateTime.Now + "\r\n" + ex, Encoding.UTF8); } catch { }
        AvisoLauncher.Mostrar(null, L.T("erro_launcher") + ex.Message + L.T("detalhes_em") +
                        Path.Combine(Instalacao.Dados, "launcher-erro.txt"), Instalacao.Titulo, MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    // The game text chosen in the launcher; until then, the launcher's own language when the game has it.
    public static string TextoDoJogo(Opcoes cfg)
    {
        string t = cfg["texto"];
        if (t == "en" || Traducao.Disponivel(t)) return t;
        return Traducao.Disponivel(L.Idioma) ? L.Idioma : "en";
    }

    // "--jogar": start with the saved options (any --fps/--tela/--resolucao given replaces them),
    // no window, the process lasting as long as the game (Steam and Playnite track it). Anything
    // still missing (the dump, the firmware) opens the launcher instead.
    static int Direto(Opcoes cfg)
    {
        string jogo = cfg["jogo"];
        if (string.IsNullOrEmpty(jogo)) return -2;
        string firmware = Firmware.Raiz();
        if (firmware == null) return -2;
        var dump = new Dump(jogo);
        string raiz = dump.Abrir();
        try
        {
            if (raiz == null || !Dump.EhBleach(raiz)) return -2;
            if (!Dump.SelecionarRevisao(Dump.HashEbootDivergente(Path.Combine(raiz, "PS3_GAME", "USRDIR", "EBOOT.BIN")))) return -2;
            if (!Dump.ElfPronto())
            {
                string erro = Dump.Decifrar(raiz);
                if (erro != null) { RecursosControle.Carregar(raiz); AvisoLauncher.Mostrar(null, erro, Instalacao.Titulo, MessageBoxButtons.OK, MessageBoxIcon.Warning); return 1; }
            }
            int codigo = Execucao.Rodar(raiz, firmware, cfg.Ou("resolucao", "4K"), cfg.Ou("fps", "60"), Execucao.Tela(cfg["tela"]),
                                        Traducao.Preparar(raiz, TextoDoJogo(cfg)), cfg["proporcao"], Execucao.VSync(cfg["vsync"]), cfg["framegen"]);
            if (codigo != 0) { RecursosControle.Carregar(raiz); AvisarErro(null); }
            return codigo;
        }
        finally { dump.Fechar(); }
    }

    [STAThread]   // file and folder dialogs are COM and need a single-threaded apartment
    static int Main(string[] args)
    {
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += delegate(object s, System.Threading.ThreadExceptionEventArgs e) { Falha(e.Exception); };
        AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e)
            { var ex = e.ExceptionObject as Exception; if (ex != null) Falha(ex); };
        // Crisp at high scaling (e.g. 4K at 250%) instead of a stretched bitmap.
        try { SetProcessDPIAware(); } catch { }
        using (var g = Graphics.FromHwnd(IntPtr.Zero)) JanelaLauncher.K = g.DpiX / 96f;
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        var cfg = Opcoes.Ler();
        // English unless the player picked another language (here or in the installer).
        string inicial = cfg["idioma"];
        if (inicial == null) try { inicial = File.ReadAllText(L.Arquivo(Instalacao.Pasta)).Trim(); } catch { }
        L.Idioma = inicial ?? "en";
        bool direto = false;
        for (int i = 0; i < args.Length; i++)
        {
            string a = args[i].ToLowerInvariant(), v = i + 1 < args.Length ? args[i + 1] : null;
            string vm = v == null ? null : v.ToLowerInvariant();
            if (vm == "br" || (vm == "pt-br" && Traducao.Disponivel("pt"))) vm = "pt";
            if (a == "--jogar" || a == "--play" || a == "--jugar") direto = true;
            else if (a == "--fps" && (v == "30" || v == "60" || v == "120")) { cfg["fps"] = v; i++; }
            else if (a == "--vsync" && (vm == "on" || vm == "off")) { cfg["vsync"] = vm; i++; }
            else if (a == "--framegen" && (vm == "off" || vm == "dlss" || vm == "fsr")) { cfg["framegen"] = vm; i++; }
            else if ((a == "--texto" || a == "--text") && (vm == "en" || Traducao.Disponivel(vm))) { cfg["texto"] = vm; i++; }
            else if ((a == "--tela" || a == "--display") && vm != null)
            {
                // "fullscreen"/"exclusiva" (older shortcuts) now mean borderless fullscreen.
                string t = vm == "fullscreen" || vm == "exclusiva" || vm == "borderless" || vm == "semborda" ? "semborda"
                         : vm == "windowed" || vm == "janela" ? "janela" : null;
                if (t != null) cfg["tela"] = t;
                i++;
            }
            else if ((a == "--resolucao" || a == "--resolution") && v != null)
            {
                string r = v.ToUpperInvariant() == "4K" ? "4K" : v.ToLowerInvariant();
                if (r == "720p" || r == "1080p" || r == "1440p" || r == "4K") cfg["resolucao"] = r;
                i++;
            }
            else if ((a == "--proporcao" || a == "--aspect" || a == "--format") && vm != null)
            {
                if (Execucao.Proporcao(vm) == vm) cfg["proporcao"] = vm;
                i++;
            }
        }
        if (direto)
        {
            try { int codigo = Direto(cfg); if (codigo != -2) return codigo; }
            catch (Exception ex) { Falha(ex); return 1; }
        }
        Application.Run(new JanelaLauncher(cfg));
        return 0;
    }
}
