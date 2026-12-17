using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Drawing.Imaging;

// BLUS30769 keeps its text face inside BOOT.SPK. The launcher borrows it
// privately from the mounted dump. The font and sprites are never packaged.
static class RecursosControle
{
    static PrivateFontCollection colecao;
    static FontFamily familia;
    static IntPtr memoria;
    static Bitmap[] botoes;
    static readonly Rectangle[] recortes = {
        new Rectangle(0,84,50,28), new Rectangle(168,0,28,28), new Rectangle(224,0,28,28), new Rectangle(56,84,50,28),
        new Rectangle(112,28,28,28), new Rectangle(56,28,28,28), new Rectangle(140,28,28,28), new Rectangle(28,28,28,28),
        new Rectangle(112,60,42,22), new Rectangle(168,60,42,22), new Rectangle(0,60,42,22), new Rectangle(56,60,42,22),
        new Rectangle(28,0,28,28), new Rectangle(0,0,28,28), new Rectangle(84,0,28,28), new Rectangle(56,0,28,28),
        new Rectangle(112,0,28,28), new Rectangle(140,0,28,28), new Rectangle(84,28,28,28), new Rectangle(168,28,28,28),
        new Rectangle(196,0,28,28), new Rectangle(0,28,28,28)
    };
    static RecursosControle()
    {
        AppDomain.CurrentDomain.ProcessExit += delegate {
            if (botoes!=null) foreach (var b in botoes) if (b!=null) b.Dispose();
            if (familia!=null) familia.Dispose();
            if (colecao!=null) colecao.Dispose();
            if (memoria!=IntPtr.Zero) Marshal.FreeHGlobal(memoria);
        };
    }
    static uint LerBE(Stream s)
    {
        uint n=0;
        for (int i=0;i<4;i++) { int b=s.ReadByte(); if (b<0) throw new EndOfStreamException(); n=(n<<8)|(byte)b; }
        return n;
    }
    static byte[] Recurso(string arquivo, int total, int indice, bool gtf, int tamanho, string hash)
    {
        using (var s=File.OpenRead(arquivo)) {
            s.Position=4*indice;
            long header=((total*4+15)&~15)+(long)LerBE(s);
            s.Position=header+20;
            uint bytes=LerBE(s), tipo=LerBE(s);
            if (tipo!=(gtf ? 5u : 0u)) return null;
            long inicio=header+32;
            s.Position=inicio+(gtf ? 16 : 8);
            long offset=LerBE(s);
            if (offset+tamanho>bytes || inicio+offset+tamanho>s.Length) return null;
            s.Position=inicio+offset;
            var dados=new byte[tamanho];
            for (int i=0;i<tamanho;) {
                int lidos=s.Read(dados,i,tamanho-i);
                if (lidos==0) return null;
                i+=lidos;
            }
            using (var sha=SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(dados)).Replace("-","").Equals(hash,StringComparison.OrdinalIgnoreCase) ? dados : null;
        }
    }

    static void CarregarFonte(string pasta)
    {
        byte[] fonte=Recurso(Path.Combine(pasta,"BOOT.SPK"),23,14,false,4129024,
            "79abe1d73d35bf6201421c22ea213e80c8c290a4425d04486e78f63fc241ad9c");
        if (fonte==null) return;
        var local=new PrivateFontCollection();
        IntPtr ptr=Marshal.AllocHGlobal(fonte.Length);
        try {
            Marshal.Copy(fonte,0,ptr,fonte.Length);
            local.AddMemoryFont(ptr,fonte.Length);
            familia=local.Families[0]; colecao=local; memoria=ptr;
            Tema.FamiliaDoJogo=familia;
        } finally {
            if (colecao!=local) { local.Dispose(); Marshal.FreeHGlobal(ptr); }
        }
    }
    static void CarregarBotoes(string pasta)
    {
        byte[] tex=Recurso(Path.Combine(pasta,"BOOTTEX.SPK"),7,6,true,256*256*4,
            "f0a71f05f91d3905a188d6bfef68062e5be97998a24c96498b8ce0f6e0687868");
        if (tex==null) return;
        var sprites=new Bitmap[recortes.Length];
        for (int i=0;i<sprites.Length;i++) {
            Rectangle r=recortes[i];
            var bmp=new Bitmap(r.Width,r.Height,PixelFormat.Format32bppArgb);
            for (int y=0;y<r.Height;y++) for (int x=0;x<r.Width;x++) {
                int pos=0;
                for (int bit=0;bit<8;bit++)
                    pos |= (((x+r.X)>>bit&1)|(((y+r.Y)>>bit&1)<<1))<<(2*bit);
                pos*=4;
                bmp.SetPixel(x,y,Color.FromArgb(tex[pos],tex[pos+1],tex[pos+2],tex[pos+3]));
            }
            sprites[i]=bmp;
        }
        botoes=sprites;
    }
    public static void Carregar(string raiz)
    {
        string pasta=Path.Combine(raiz,"PS3_GAME","USRDIR","SPK");
        try { if (familia==null) CarregarFonte(pasta); }
        catch (IOException) {} catch (UnauthorizedAccessException) {} catch (ArgumentException) {}
        try { if (botoes==null) CarregarBotoes(pasta); }
        catch (IOException) {} catch (UnauthorizedAccessException) {}
    }
    public static bool FonteDisponivel { get { return familia!=null; } }
    // The Japanese font maps U+005C to a yen sign. Keep paths intact for
    // file access and clipboard, and use a slash in the displayed text.
    public static string ParaExibir(string texto)
    { return FonteDisponivel ? texto.Replace('\\','/') : texto; }
    public static Font Fonte(float tamanho, GraphicsUnit unidade)
    {
        return new Font(familia ?? FontFamily.GenericSerif,tamanho,FontStyle.Regular,unidade);
    }
    public static bool DesenharBotao(Graphics g,int id,float x,float y,float r)
    {
        if (botoes==null) return false;
        var bmp=botoes[id];
        float h=2*r, w=h*bmp.Width/bmp.Height;
        var estado=g.Save();
        g.InterpolationMode=InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode=PixelOffsetMode.Half;
        g.DrawImage(bmp,new RectangleF(x-w/2,y-h/2,w,h));
        g.Restore(estado);
        return true;
    }
}
static class EstiloControle
{
    public static readonly Color Fundo = Color.FromArgb(13,15,18);
    public static readonly Color Painel = Color.FromArgb(28,31,36);
    public static readonly Color Linha = Color.FromArgb(75,81,87);
    public static readonly Color Suave = Color.FromArgb(194,198,201);
    public static readonly Color Azul = Color.FromArgb(132,215,238);
    public static readonly string[] Familias = { "auto", "playstation", "xbox", "nintendo" };
    public static string Nome(int id)
    {
        return id == 0 ? L.T("pad_auto") : id == 1 ? "PlayStation" : id == 2 ? "Xbox" : "Nintendo";
    }

    public static void Texto(Graphics g, string texto, float tamanho,
                             Color cor, RectangleF caixa, StringAlignment alinhamento)
    {
        using (var fonte = RecursosControle.Fonte(tamanho,GraphicsUnit.Pixel))
        using (var tinta = new SolidBrush(cor))
        using (var formato = new StringFormat { Alignment=alinhamento, LineAlignment=StringAlignment.Center,
                Trimming=StringTrimming.EllipsisCharacter, FormatFlags=StringFormatFlags.NoWrap })
            g.DrawString(texto, fonte, tinta, caixa, formato);
    }

    public static float Preparar(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        float escala = g.DpiX / 96f;
        g.ScaleTransform(escala, escala);
        return escala;
    }
}

// The disc illustration remains on the user's machine. Keep its original aspect
// ratio and the face in view as the window changes shape.
sealed class CenaControle : TableLayoutPanel
{
    readonly Image arte = Arte.FundoDoDump();
    Bitmap fundo;
    int familia;

    public CenaControle()
    {
        Dock=DockStyle.Fill; Margin=Padding.Empty; BackColor=EstiloControle.Fundo;
        DoubleBuffered=true;
    }

    public void Selecionar(int id)
    {
        familia=id;
        if (arte==null) Invalidate();
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        if (fundo!=null) { fundo.Dispose(); fundo=null; }
        base.OnSizeChanged(e);
    }

    Bitmap MontarFundo()
    {
        int w=ClientSize.Width, h=ClientSize.Height;
        var bitmap=new Bitmap(w,h);
        using (var g=Graphics.FromImage(bitmap)) {
            var area=new Rectangle(0,0,w,h);
            g.Clear(EstiloControle.Fundo);
            if (arte!=null) {
                float zoom=Math.Max(w/(float)arte.Width, h/(arte.Height*.59f));
                float aw=arte.Width*zoom, ah=arte.Height*zoom;
                float x=Math.Min(0, w*.64f-aw*.585f);
                float y=Math.Min(0, h*.30f-ah*.185f);
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                g.DrawImage(arte,new RectangleF(x,y,aw,ah));
            }
            using (var sombra=new LinearGradientBrush(area,Color.Black,Color.Transparent,0f)) {
                sombra.InterpolationColors=new ColorBlend {
                    Positions=new[]{0f,.29f,.52f,1f},
                    Colors=new[]{ Color.FromArgb(221,10,12,16),Color.FromArgb(175,9,11,16),
                                   Color.FromArgb(23,8,10,15),Color.FromArgb(0,8,10,15) }
                };
                g.FillRectangle(sombra,area);
            }
            using (var p=new Pen(Color.FromArgb(72,219,229,235),Math.Max(1,w/1250f))) {
                g.DrawLine(p,w*.039f,0,w*.039f,h);
                g.DrawLine(p,w*.961f,0,w*.961f,h);
            }
        }
        return bitmap;
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        if (ClientSize.Width<1 || ClientSize.Height<1) return;
        if (fundo==null) fundo=MontarFundo();
        e.Graphics.DrawImageUnscaled(fundo,0,0);
        if (arte==null) {
            var g=e.Graphics;
            var estado=g.Save();
            float k=EstiloControle.Preparar(g), w=Width/k, h=Height/k;
            float r=Math.Min(21,h/13);
            if (familia!=0) BotoesControle.Quatro(g,familia,w*.72f,h*.5f,r);
            else for (int i=0;i<3;i++)
                BotoesControle.Quatro(g,i+1,w*(.56f+i*.15f),h*.5f,r*.64f);
            g.Restore(estado);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) {
            if (arte!=null) arte.Dispose();
            if (fundo!=null) fundo.Dispose();
        }
        base.Dispose(disposing);
    }
}

sealed class EscolhaControle : RadioButton
{
    bool sobre;
    public EscolhaControle(int id)
    {
        Text=AccessibleName=EstiloControle.Nome(id);
        AutoSize=false; Dock=DockStyle.Fill; Margin=Padding.Empty; Cursor=Cursors.Hand;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor |
                 ControlStyles.ResizeRedraw,true);
        // RadioButton is Opaque: without this its background (the scene behind) is never painted and the
        // shared double buffer shows what the previous control left there (as BotaoControles, Launcher.cs).
        SetStyle(ControlStyles.Opaque,false);
        BackColor=Color.Transparent;
    }
    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); sobre=true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); sobre=false; Invalidate(); }
    protected override void OnCheckedChanged(EventArgs e) { base.OnCheckedChanged(e); Invalidate(); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g=e.Graphics;
        var estado=g.Save();
        float k=EstiloControle.Preparar(g), w=Width/k, h=Height/k;
        float meio=h/2, faixa=Math.Min(19,meio-2);
        if (Checked) {
            var pontos=new[]{new PointF(5,meio-faixa+4),new PointF(w-4,meio-faixa),
                new PointF(w-22,meio+faixa-4),new PointF(0,meio+faixa)};
            using (var brush=new LinearGradientBrush(new RectangleF(0,0,w,h),Color.White,EstiloControle.Azul,0f)) {
                brush.InterpolationColors=new ColorBlend {
                    Positions=new[]{0f,.25f,.74f,1f}, Colors=new[]{Color.FromArgb(215,101,182,207),
                        Color.FromArgb(247,228,247,250),Color.FromArgb(245,199,236,244),Color.FromArgb(60,57,157,195)}
                };
                g.FillPolygon(brush,pontos);
            }
            using (var luz=new Pen(Color.FromArgb(211,226,246,255),1))
                g.DrawLine(luz,pontos[0],pontos[1]);
            Tema.CursorHistoria(g,15,meio,1);
        }
        var caixa=new RectangleF(47,0,w-64,h);
        if (!Checked) {
            var sombra=caixa; sombra.Offset(1,2);
            EstiloControle.Texto(g,Text,22,Color.Black,sombra,StringAlignment.Near);
        }
        EstiloControle.Texto(g,Text,Checked ? 24 : 22,
            Checked ? Color.FromArgb(11,22,30) : sobre ? EstiloControle.Azul : Color.WhiteSmoke,caixa,StringAlignment.Near);
        g.Restore(estado);
        if (Focused && ShowFocusCues)
            ControlPaint.DrawFocusRectangle(g,Rectangle.Inflate(ClientRectangle,-3,-3),Color.White,Color.Black);
    }
}

static class BotoesControle
{
    // North, east, south and west use the same physical indices as the input mapper.
    static readonly string[][] Legendas={
        new[]{"SEL","L3","R3","START","↑","→","↓","←","L2","R2","L1","R1","△","○","×","□","L","R","↔","↕","L3","R3"},
        new[]{"View","LS","RS","Menu","↑","→","↓","←","LT","RT","LB","RB","Y","B","A","X","LS","RS","↔","↕","LS","RS"},
        new[]{"−","L","R","+","↑","→","↓","←","ZL","ZR","L","R","X","A","B","Y","L","R","↔","↕","L","R"}
    };
    static readonly Color[] PlayStation={ Color.FromArgb(122,224,192),Color.FromArgb(255,143,149),
        Color.FromArgb(155,194,255),Color.FromArgb(235,165,211) };
    // Packed in the launcher from the same renderer used by the game.
    static readonly Bitmap previa = CarregarPrevia();
    static Bitmap CarregarPrevia()
    {
        using (var s=typeof(BotoesControle).Assembly.GetManifestResourceStream("previa-botoes.png"))
        using (var imagem=Image.FromStream(s)) return new Bitmap(imagem);
    }

    public static string Nome(int familia,int id) { return Legendas[familia-1][id]; }

    static void Letra(Graphics g,string texto,float x,float y,float largura,float altura,Color cor)
    {
        using (var path=new GraphicsPath())
        using (var fonte=new FontFamily("Segoe UI Symbol"))
        using (var tinta=new SolidBrush(cor)) {
            path.AddString(texto,fonte,(int)FontStyle.Regular,40,PointF.Empty,StringFormat.GenericTypographic);
            var r=path.GetBounds();
            if (r.Width<=0 || r.Height<=0) return;
            float k=Math.Min(largura/r.Width,altura/r.Height);
            using (var m=new Matrix(k,0,0,k,x-k*(r.Left+r.Width/2),y-k*(r.Top+r.Height/2)))
                path.Transform(m);
            g.FillPath(tinta,path);
        }
    }

    public static void Desenhar(Graphics g,int familia,int id,float x,float y,float r)
    {
        if (familia==2 || familia==3) {
            int celula=(familia-2)*22+id;
            int w=previa.Width/4, h=previa.Height/11;
            var estado=g.Save();
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode=PixelOffsetMode.Half;
            g.DrawImage(previa,new RectangleF(x-2*r,y-r,4*r,2*r),
                new RectangleF((celula%4)*w,(celula/4)*h,w,h),GraphicsUnit.Pixel);
            g.Restore(estado);
            return;
        }
        if (RecursosControle.DesenharBotao(g,id,x,y,r)) return;
        string nome=Nome(familia,id);
        float largura=nome.Length>2 ? r*3.15f : 2*r;
        var caixa=new RectangleF(x-largura/2,y-r,largura,2*r);
        using (var path=Tema.Arredondado(caixa,r))
        using (var tinta=new SolidBrush(Color.FromArgb(20,23,27)))
        using (var aro=new Pen(Color.FromArgb(185,194,202),Math.Max(.85f,r*.072f))) {
            g.FillPath(tinta,path);
            g.DrawPath(aro,path);
        }
        if (familia==1 && id>=12 && id<=15) {
            float s=r*.49f;
            using (var p=new Pen(PlayStation[id-12],r*.15f)) {
                p.LineJoin=LineJoin.Round;
                switch (id) {
                    case 12: g.DrawPolygon(p,new[]{new PointF(x,y-s),new PointF(x+s*1.08f,y+s),new PointF(x-s*1.08f,y+s)}); break;
                    case 13: g.DrawEllipse(p,x-s,y-s,2*s,2*s); break;
                    case 14: g.DrawLine(p,x-s,y-s,x+s,y+s); g.DrawLine(p,x+s,y-s,x-s,y+s); break;
                    case 15: g.DrawRectangle(p,x-s,y-s,2*s,2*s); break;
                }
            }
        } else Letra(g,nome,x,y,largura*.77f,r*1.16f,Color.WhiteSmoke);
    }

    public static void Quatro(Graphics g,int familia,float x,float y,float r)
    {
        float passo=1.78f*r;
        Desenhar(g,familia,12,x,y-passo,r);
        Desenhar(g,familia,13,x+passo,y,r);
        Desenhar(g,familia,14,x,y+passo,r);
        Desenhar(g,familia,15,x-passo,y,r);
    }
}

sealed class PreviaControle : Control
{
    static readonly int[] Acoes={12,14,13};
    static readonly string[] Titulos={"pad_opcoes","pad_confirmar","pad_voltar"};
    int familia;
    string mapa;
    public PreviaControle()
    {
        Dock=DockStyle.Fill; Margin=Padding.Empty; AccessibleRole=AccessibleRole.Graphic;
        BackColor=Color.FromArgb(28,30,33);
        SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.ResizeRedraw|
                 ControlStyles.OptimizedDoubleBuffer,true);
    }
    int Fisico(int id) { return mapa.IndexOf(Controles.Padrao[id]); }
    public void Atualizar(int id,string perfil)
    {
        familia=id; mapa=perfil;
        AccessibleName=L.T("layout_pad")+" · "+EstiloControle.Nome(id);
        if (id==0) AccessibleDescription=L.T("pad_deteccao");
        else {
            string[] descricao=new string[Acoes.Length];
            for (int i=0;i<Acoes.Length;i++)
                descricao[i]=L.T(Titulos[i])+" — "+BotoesControle.Nome(id,Fisico(Acoes[i]));
            AccessibleDescription=String.Join(", ",descricao);
        }
        Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        if (mapa==null || Width<1 || Height<1) return;
        var g=e.Graphics;
        float k=EstiloControle.Preparar(g), w=Width/k, h=Height/k;
        float legenda=26, y=(h+legenda)/2;
        using (var caixa=new SolidBrush(Color.FromArgb(10,11,13))) g.FillRectangle(caixa,0,0,w,legenda);
        using (var linha=new Pen(Color.FromArgb(124,47,49),1)) {
            g.DrawLine(linha,0,.5f,w,.5f);
            g.DrawLine(linha,0,legenda-1,w,legenda-1);
        }
        EstiloControle.Texto(g,L.T(familia==0 ? "pad_deteccao" : "layout_pad"),13,
            Color.WhiteSmoke,new RectangleF(8,0,w-16,legenda),StringAlignment.Center);
        float margem=w*.043f;
        float r=Math.Min(10.4f,(h-legenda)/6.6f);
        if (familia==0) {
            float col=(w-2*margem)/3;
            for (int i=0;i<3;i++) {
                float x=margem+i*col+col*.12f;
                BotoesControle.Quatro(g,i+1,x+3*r,y,r);
                EstiloControle.Texto(g,EstiloControle.Nome(i+1),16,
                    Color.WhiteSmoke,new RectangleF(x+7*r,y-18,col*.87f-7*r,36),StringAlignment.Near);
            }
        } else {
            BotoesControle.Quatro(g,familia,margem+3*r,y,r);
            EstiloControle.Texto(g,EstiloControle.Nome(familia),17,Color.WhiteSmoke,
                new RectangleF(margem+7.5f*r,y-20,w*.32f-7.5f*r,40),StringAlignment.Near);
            float inicio=w*.38f;
            using (var linha=new Pen(EstiloControle.Linha)) g.DrawLine(linha,inicio-12,y-14,inicio-12,y+14);
            float col=(w-inicio-margem)/3;
            for (int i=0;i<Acoes.Length;i++) {
                float x=inicio+col*i+12;
                int id=Fisico(Acoes[i]);
                BotoesControle.Desenhar(g,familia,id,x+13,y,12);
                EstiloControle.Texto(g,L.T(Titulos[i]),14,Color.WhiteSmoke,
                    new RectangleF(x+37,y-17,col-43,34),StringAlignment.Near);
            }
        }
    }
}

sealed class DiagramaControle : Control
{
    int familia=1;
    public DiagramaControle()
    {
        Dock=DockStyle.Fill; Margin=Padding.Empty; BackColor=EstiloControle.Fundo;
        SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|
                 ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
        AccessibleRole=AccessibleRole.Graphic;
        Selecionar(1);
    }

    public void Selecionar(int id)
    {
        familia=id;
        AccessibleName=L.T("pad_completo")+" — "+EstiloControle.Nome(id);
        var nomes=new string[22];
        for (int i=0;i<nomes.Length;i++) nomes[i]=BotoesControle.Nome(id,i);
        AccessibleDescription=String.Join(", ",nomes);
        Invalidate();
    }

    static void Legenda(Graphics g,string chave,float x,float y,float largura)
    {
        using (var fonte=RecursosControle.Fonte(13,GraphicsUnit.Pixel))
        using (var cor=new SolidBrush(EstiloControle.Suave))
        using (var formato=new StringFormat { Alignment=StringAlignment.Center, Trimming=StringTrimming.None })
            g.DrawString(L.T(chave),fonte,cor,new RectangleF(x-largura/2,y+3,largura,35),formato);
    }
    void Botao(Graphics g,int id,float x,float y,float r)
    { BotoesControle.Desenhar(g,familia,id,x,y,r); }
    void Direcional(Graphics g,float x,float y)
    {
        Botao(g,4,x,y-28,14); Botao(g,5,x+29,y,14);
        Botao(g,6,x,y+28,14); Botao(g,7,x-29,y,14);
        Legenda(g,"pad_direcional",x,y+44,150);
    }
    void Analogico(Graphics g,int id,float x,float y)
    {
        Botao(g,id,x,y,21);
        Legenda(g,id==1 ? "pad_esquerdo" : "pad_direito",x,y+24,160);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        if (Width<2 || Height<2) return;
        var g=e.Graphics;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
        // Isotropic coordinates keep icons round at every DPI and window size.
        const float w=850,h=326;
        float k=Math.Min(Width/w,Height/h);
        g.TranslateTransform((Width-w*k)/2,(Height-h*k)/2);
        g.ScaleTransform(k,k);
        using (var painel=new SolidBrush(EstiloControle.Painel))
            g.FillRectangle(painel,620,8,222,309);
        using (var linha=new Pen(EstiloControle.Linha)) {
            g.DrawLine(linha,622,8,840,8);
            g.DrawLine(linha,17,74,583,74);
            g.DrawLine(linha,73,38,174,38);
            g.DrawLine(linha,429,38,527,38);
        }
        // A front-facing plan. Trigger pairs sit above the face, and the
        // left stick changes position on the asymmetric Xbox/Nintendo layouts.
        Legenda(g,"pad_ombros",300,25,246);
        Botao(g,8,68,23,15); Botao(g,10,90,54,15);
        Botao(g,9,533,23,15); Botao(g,11,511,54,15);
        Legenda(g,"pad_centro",300,92,160);
        Botao(g,0,261,138,16); Botao(g,3,340,138,16);
        BotoesControle.Quatro(g,familia,494,157,19);
        Legenda(g,"pad_frente",494,211,154);
        if (familia==1) {
            Direcional(g,104,158);
            Analogico(g,1,205,256);
        } else {
            Analogico(g,1,106,153);
            Direcional(g,208,247);
        }
        Analogico(g,2,390,256);

        EstiloControle.Texto(g,L.T("pad_indicacoes"),16,Color.WhiteSmoke,
            new RectangleF(625,19,212,28),StringAlignment.Center);
        Botao(g,16,682,83,19); Botao(g,17,782,83,19);
        Legenda(g,"pad_esquerdo",682,108,105); Legenda(g,"pad_direito",782,108,105);
        Botao(g,18,682,166,18); Botao(g,19,782,166,18);
        Legenda(g,"pad_eixo_h",682,189,105); Legenda(g,"pad_eixo_v",782,189,105);
        Botao(g,20,682,246,18); Botao(g,21,782,246,18);
        Legenda(g,"pad_alternados",732,269,212);
    }
}

sealed class AbaControle : RadioButton
{
    public AbaControle(string texto)
    {
        Text=AccessibleName=texto; AutoSize=false; Cursor=Cursors.Hand; Margin=Padding.Empty;
        BackColor=EstiloControle.Fundo;
        SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);
        SetStyle(ControlStyles.Opaque,false);   // paint BackColor first (see EscolhaControle)
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g=e.Graphics; float k=g.DpiX/96f;
        var estado=g.Save();
        EstiloControle.Preparar(g);
        EstiloControle.Texto(g,Text,13.5f,Checked ? Color.WhiteSmoke : EstiloControle.Suave,
            new RectangleF(0,0,Width/k,Height/k),StringAlignment.Center);
        g.Restore(estado);
        if (Checked) using (var b=new SolidBrush(EstiloControle.Azul)) g.FillRectangle(b,0,Height-2*k,Width,2*k);
        if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(g,Rectangle.Inflate(ClientRectangle,-3,-4),Color.White,BackColor);
    }
}
