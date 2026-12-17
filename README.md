# r99pha's BSRRecomp — Bleach: Soul Resurrección PC Recomp (fork)

> **EN —** This is **r99pha's BSRRecomp**, a parallel fork of
> [xPXavierx's recomp](https://github.com/xPXavierx/bleach-soul-resurreccion-recomp), based on its v1.4.1. The
> recompilation is their work. This fork adds:
> - support for the **BSRMaster** patch (skins and movesets): BSRMaster 2.3.0 or newer installs it, as it does for RPCS3, and the launcher recompiles the game with it (a few minutes, only when the patch changes);
> - **Import save…** in the launcher: from RPCS3, from a folder (such as the original recomp's data folder) or from a `.zip`;
> - a fix for the overlapping text on the launcher's Controls screen;
> - a button to the community's Discord server.
>
> It installs side by side with the original, with its own folder, data and uninstall entry. It has no automatic
> updates: download new versions (r1.0, r1.1…) from [Releases](../../releases).
>
> **PT —** Este é o **r99pha's BSRRecomp**, um fork paralelo do
> [recomp do xPXavierx](https://github.com/xPXavierx/bleach-soul-resurreccion-recomp), baseado na v1.4.1 dele. A
> recompilação é trabalho dele. Este fork acrescenta:
> - suporte ao patch do **BSRMaster** (skins e movesets): o BSRMaster 2.3.0 ou mais novo instala o patch, como faz no RPCS3, e o launcher recompila o jogo com ele (alguns minutos, só quando o patch muda);
> - **Importar save…** no launcher: do RPCS3, de uma pasta (como a pasta de dados do recomp original) ou de um `.zip`;
> - a correção do texto encavalado na tela de Controles do launcher;
> - um botão para o servidor da comunidade no Discord.
>
> Ele se instala ao lado do original, com pasta, dados e desinstalação próprios. Não tem atualização automática:
> baixe as versões novas (r1.0, r1.1…) em [Releases](../../releases).

[![Support the original author / Apoie o autor original no Ko-fi](.github/assets/kofi-button.svg)](https://ko-fi.com/pxavier)

**[Português](#português) · [English](#english)**

---
## English

A static recompilation of **Bleach: Soul Resurrección** (PS3, BLUS30769) for Windows. The game's code is
translated from PowerPC/SPU to C++ and built as a native Windows program, rendering with DirectX 12 — it is
not an emulator.

> **This project does not contain the game.** No game code, files, images, sound, text or saves are distributed
> here or in the setup. You need your own, legally obtained copy of the game (BLUS30769, the US release without
> updates), for example a dump of your own disc made on your own PS3.

### Support the original author

The recomp is xPXavierx's work. If you enjoy it, you can support them through **[Ko-fi](https://ko-fi.com/pxavier)**.
Contributions are entirely optional, and the project remains free for everyone.

### What the recomp offers

- Internal resolution from 720p up to 4K.
- 30, 60 or 120 FPS (the simulation runs at the chosen rate; game speed stays the original).
- Borderless fullscreen or windowed. The picture always keeps the chosen aspect ratio, with black bars when the screen has
  another shape.
- **Experimental** ultrawide (21:9 and 32:9): wider 3D view, with the HUD and menus filling the screen.
- Game text in English (original), Brazilian Portuguese, French or Spanish.
- Launcher in English, Portuguese, French and Spanish, with ready-made shortcuts for Steam/Playnite.

### Requirements

- Windows 10 or 11, 64-bit.
- A DirectX 12 graphics card.
- 8 GB of RAM recommended.
- 4 GB free while installing (afterwards the game takes about 0.4 GB).
- An internet connection while installing.
- Your dump of **Bleach: Soul Resurrección BLUS30769**: the `.iso` file or the folder with `PS3_GAME`.

### Installing

1. Download **`BSRRecomp r99pha - Setup.exe`** from [Releases](../../releases).
2. Run it. The first page checks your PC and lists what will be downloaded.
3. Choose the install folder and your game (`.iso` or dump folder). The setup checks that it is BLUS30769.
4. PS3 firmware: keep **Download from Sony** (the setup downloads the official `PS3UPDAT.PUP` from Sony's PS3
   update server) or choose a `PS3UPDAT.PUP` you already have. Only the system fonts are used.
5. Click **Install**. The setup then:
   - decrypts **your** game's `EBOOT.BIN` with RPCS3;
   - extracts the firmware's fonts and font modules;
   - downloads the build tools from their official sites (Python, Capstone, CMake, Ninja and LLVM-MinGW, about
     245 MB, every file checked against its SHA-256);
   - **recompiles the game on your PC** (3 to 20 minutes depending on the CPU);
   - removes the tools and creates the shortcuts.

Downloads are kept in `%LOCALAPPDATA%\r99phaBSRRecomp\downloads`, so a reinstall or an update does not
download everything again.

The verified US disc reports `VERSION 01.02` and `APP_VER 01.00` in `PARAM.SFO`. Setup checks the contents of `PS3_GAME/USRDIR/EBOOT.BIN`. If you see a version error, run `Get-FileHash -Algorithm SHA256 -LiteralPath '.\PS3_GAME\USRDIR\EBOOT.BIN'` in PowerShell from the dump root or the mounted disc. The expected SHA-256 is `bad22f5ef94f516235240efba9d8ba39ac5b0f025d734fe807dc973ccaec67fd`. To report a mismatch, include your hash and the exact error message.

For a different executable from a BLUS30769 disc, the updated setup displays its hash and asks whether to try an experimental installation. It checks the patches against that executable and stores a successful build separately. Compatibility depends on the revision.

#### Why does RPCS3 come with it?

[RPCS3](https://rpcs3.net) is the open-source PS3 emulator (GPL v2). The setup uses its program for only two
things: **decrypting your disc's EBOOT** and **reading Sony's firmware file**. The game does not run on RPCS3;
it runs as a native Windows program.

### Playing

This fork has no **Check for updates** button. To update, download the latest setup from [Releases](../../releases) and run it over your installation. Your saves, controller bindings and other launcher settings are kept.

**Import save…** (at the top of the launcher) copies a Bleach save (BLUS30769) into the recomp: from RPCS3 (pick `rpcs3.exe`), from a folder (any folder with the save inside, such as `%LOCALAPPDATA%\BleachSoulResurreccion` of the original recomp) or from a `.zip`. The save that was there is moved to `%LOCALAPPDATA%\r99phaBSRRecomp\saves-anteriores` first.

**Frame Generation (2×)** is off by default. Choose **DLSS** or **FSR** to generate one intermediate frame per rendered frame on a supported GPU. The FPS selector sets the native gameplay target independently. For example, 60 native FPS targets 120 FPS with generation, and 120 native FPS targets 240 FPS. The display refresh rate limits how many frames you can see. Depth and motion vectors use the output resolution. For tracked meshes, the renderer follows each vertex between native frames, including characters that sample the shadow map. The simulation and input still use the base frame rate. The title bar shows native FPS and the active provider’s counter. Movies and scenes without valid depth, camera and HUD-free color play at their native rate.

Windows setup includes the DLSS and FSR runtime DLLs and verifies their SHA-256 after extraction. Both modes require a compatible GPU and driver.

**Depth of field** is on by default. At resolutions above 720p, the updated renderer smooths the cinematic blur across scenery edges. The launcher also lets you turn it off.

Open the **Bleach Soul Resurrección** shortcut. In the launcher pick the resolution, FPS, display mode, V-Sync, aspect
ratio and the game text language, then click **Play**. The launcher remembers your dump; an `.iso` is mounted by Windows
automatically while the game runs.

- **Saves and settings:** `%LOCALAPPDATA%\r99phaBSRRecomp` (the uninstaller asks whether to remove them).
- **Shaders:** the first time each scene appears, the game prepares its shaders and may pause briefly; after
  that they are kept on disk.
- **Esc does not quit the game.** To quit, use the game's menu, the window's close button or Alt+F4.
- **Shortcuts without the launcher:** see the *Launch options* folder in the install folder (`--play`, `--fps`,
  `--display`, `--vsync on|off`, `--resolution`, `--aspect`, `--text`).

In **Controls**, choose **Automatic**, **PlayStation**, **Xbox**, or **Nintendo** for in-game button icons. Assign a PS3 command to a physical button and choose **Save**. Assigning a command swaps the two bindings. **Restore defaults** and **Save** restore the original bindings and automatic icons. The launcher and direct-play shortcuts use the same profile. Open **Full layout** to review the buttons and stick-press prompts for each controller family. **Game Text** lists the translations installed alongside the original English. On Windows, gameplay uses XInput. If a controller bridge hides the physical model, select its icon layout manually.

**Default controls.** On the keyboard, use the arrow keys for the D-pad and left stick, Z/X/A/S for Cross/Circle/Square/Triangle, Q/W for L1/R1, 1/2 for L2/R2, and Enter/Tab for Start/Select. The keyboard takes over when the game window is focused and the first XInput slot is free. On an Xbox controller, A/B/X/Y correspond to Cross/Circle/Square/Triangle.

### Known issues

- Ultrawide (21:9 / 32:9) is still experimental: some screen may have elements out of place. If you find one, please
  open an issue with a screenshot. For the original experience, use 16:9.
- If the game closes with an error, the logs are in `%LOCALAPPDATA%\r99phaBSRRecomp\logs` (the install
  log is `logs\instalacao.log`). Please open an issue with them.

### For developers

| Folder | Contents |
|---|---|
| `ps3recomp/` | The [ps3recomp](https://github.com/sp00nznet/ps3recomp) SDK (MIT) with this project's changes (runtime, HLE, D3D12 renderer). |
| `bleach-recomp/` | The recomp's own code (`main.cpp`, `native_*.h`, `CMakeLists.txt`), the manifests and `construir.py`, which generates and builds everything from the decrypted EBOOT. |
| `bleach-recomp/edicoes-recompilado.json` | The hand fixes to the generated code, stored as hashes of the original lines + the new lines (the game's code is not in it). |
| `launcher/` | Launcher and setup (C#, .NET Framework 4.8). `montar-instalador-ci.py` builds the complete installer with the tools prepared by `prepare-build.ps1`. |
| `traducao/` | Game text translations: only the translated strings and a hash of each original string. |

**Build the installer:** you can generate the complete **`BSRRecomp r99pha - Setup.exe`** from this
public repository by following the [manual build instructions](docs/installer-verification.md#rebuild-locally-powershell-7-windows).
The steps prepare the required tools, compile the launcher and setup, and package the installer. Building the
installer does not require a game dump or PS3 firmware; those are supplied by the player when installing the game.

**Build the game manually** (with your decrypted EBOOT, the firmware modules, Python 3.11 + `capstone`,
LLVM-MinGW, CMake and Ninja):

```
python bleach-recomp/construir.py --elf EBOOT.elf --firmware <folder with libfont.prx, libfontFT.prx, libfreetype.prx, libresc.prx> --kit . --toolchain <llvm-mingw>\bin --cmake cmake.exe --ninja ninja.exe --trabalho build --saida bin
```

### Credits

- **ps3recomp** — sp00nznet and contributors (MIT).
- **RPCS3** — the RPCS3 team (GPL v2): EBOOT and firmware decryption, and a reference for PS3 behaviour.
- **FFmpeg** (GPL v3) — the game's videos. **LLVM-MinGW** (mstorsjo), **CMake**, **Ninja**, **Python**, **Capstone**.
- Recompilation, fixes, launcher and translations: **xPXavierx** ([original project](https://github.com/xPXavierx/bleach-soul-resurreccion-recomp)).
- This fork (BSRMaster patch, save import, launcher changes): **r99pha**.
- *Bleach* © Tite Kubo/Shueisha, TV Tokyo, dentsu, Pierrot. *Bleach: Soul Resurrección* (developed by Racjin)
  belongs to its respective owners. This is a non-commercial fan project, not affiliated with those rights
  holders. All trademarks belong to their owners.

---
## Português

Uma recompilação estática de **Bleach: Soul Resurrección** (PS3, BLUS30769) para Windows. O código do jogo é
traduzido de PowerPC/SPU para C++ e compilado como um programa nativo do Windows, com renderização em DirectX 12
— não é um emulador.

> **Este projeto não contém o jogo.** Nenhum código, arquivo, imagem, som, texto ou save do jogo é distribuído
> aqui ou no instalador. Você precisa da sua própria cópia original do jogo (BLUS30769, a versão americana sem
> atualização), obtida legalmente, por exemplo fazendo o dump do seu disco no seu PS3.

### Apoie o autor original

O recomp é trabalho do xPXavierx. Se você gostou, pode apoiá-lo pelo **[Ko-fi](https://ko-fi.com/pxavier)**.
As contribuições são totalmente opcionais, e o projeto continua gratuito para todos.

### O que o recomp oferece

- Resolução interna de 720p até 4K.
- 30, 60 ou 120 FPS (a simulação roda na taxa escolhida; a velocidade do jogo continua a original).
- Tela cheia sem borda ou janela. A imagem sempre mantém a proporção escolhida, com barras pretas quando a tela tem outro
  formato.
- Ultrawide **experimental** (21:9 e 32:9): visão 3D mais larga, com HUD e menus preenchendo a tela.
- Texto do jogo em inglês (original), português do Brasil, francês ou espanhol.
- Launcher em inglês, português, francês e espanhol, com atalhos prontos para Steam/Playnite.

### Requisitos

- Windows 10 ou 11, 64 bits.
- Placa de vídeo com DirectX 12.
- 8 GB de RAM recomendados.
- 4 GB livres durante a instalação (depois o jogo ocupa cerca de 0,4 GB).
- Internet durante a instalação.
- Seu dump do **Bleach: Soul Resurrección BLUS30769**: o arquivo `.iso` ou a pasta com `PS3_GAME`.

### Como instalar

1. Baixe **`BSRRecomp r99pha - Setup.exe`** na página de [Releases](../../releases).
2. Abra o setup. A primeira tela verifica o seu PC e mostra o que vai ser baixado.
3. Escolha a pasta de instalação e o seu jogo (`.iso` ou a pasta do dump). O setup confere se é o BLUS30769.
4. Firmware do PS3: deixe **Baixar da Sony** (o setup baixa o `PS3UPDAT.PUP` oficial do servidor de
   atualizações da Sony) ou escolha um `PS3UPDAT.PUP` que você já tenha. Só as fontes do sistema são usadas.
5. Clique em **Instalar**. O setup então:
   - decifra o `EBOOT.BIN` do **seu** jogo com o RPCS3;
   - extrai as fontes e os módulos de fonte do firmware;
   - baixa as ferramentas de compilação dos sites oficiais (Python, Capstone, CMake, Ninja e LLVM-MinGW,
     cerca de 245 MB, cada arquivo conferido por SHA-256);
   - **recompila o jogo no seu PC** (de 3 a 20 minutos, conforme o processador);
   - apaga as ferramentas e cria os atalhos.

Os downloads ficam guardados em `%LOCALAPPDATA%\r99phaBSRRecomp\downloads`; uma reinstalação ou
atualização não baixa tudo de novo.

O disco americano verificado informa `VERSION 01.02` e `APP_VER 01.00` no `PARAM.SFO`. O instalador confere o conteúdo de `PS3_GAME/USRDIR/EBOOT.BIN`. Se aparecer um erro de versão, abra o PowerShell na raiz do dump ou do disco montado e execute `Get-FileHash -Algorithm SHA256 -LiteralPath '.\PS3_GAME\USRDIR\EBOOT.BIN'`. O SHA-256 esperado é `bad22f5ef94f516235240efba9d8ba39ac5b0f025d734fe807dc973ccaec67fd`. Para relatar uma divergência, informe o hash obtido e a mensagem de erro exata.

Para um executável diferente em um disco BLUS30769, o instalador atualizado mostra o hash e pergunta se você quer tentar uma instalação experimental. Ele verifica os patches nesse executável e guarda a compilação em separado quando ela é bem-sucedida. A compatibilidade depende da revisão.

#### Por que o RPCS3 vem junto?

O [RPCS3](https://rpcs3.net) é o emulador de PS3 de código aberto (GPL v2). O setup usa o programa dele só para
duas coisas: **decifrar o EBOOT do seu disco** e **ler o arquivo de firmware da Sony**. O jogo não roda no
RPCS3; ele roda como um programa nativo do Windows.

### Como jogar

Este fork não tem o botão **Verificar atualizações**. Para atualizar, baixe o instalador mais recente em [Releases](../../releases) e rode-o sobre a sua instalação. Seus saves, o remapeamento do controle e as demais configurações são preservados.

**Importar save…** (no topo do launcher) copia um save do Bleach (BLUS30769) para o recomp: do RPCS3 (escolha o `rpcs3.exe`), de uma pasta (qualquer pasta com o save dentro, como a `%LOCALAPPDATA%\BleachSoulResurreccion` do recomp original) ou de um `.zip`. O save que estava lá antes é movido para `%LOCALAPPDATA%\r99phaBSRRecomp\saves-anteriores`.

Em **Geração de quadros (2×)**, escolha **DLSS** ou **FSR** para gerar um quadro intermediário por quadro renderizado em GPUs compatíveis. O seletor de FPS define a taxa nativa da gameplay de forma independente. Por exemplo, 60 FPS nativos têm como alvo 120 FPS com geração, e 120 FPS nativos têm como alvo 240 FPS. A taxa de atualização do monitor limita quantos quadros você pode ver. O título da janela mostra o FPS nativo e o contador do modo escolhido. A opção vem desligada. Vídeos e cenas sem dados válidos de câmera, profundidade e cor antes do HUD mantêm a cadência original.

O instalador do Windows inclui as DLLs de DLSS e FSR e verifica o SHA-256 de cada uma após a extração. Cada modo exige uma GPU e um driver compatíveis.

A **profundidade de campo** vem ligada. Em resoluções acima de 720p, o renderizador atualizado suaviza o desfoque nas bordas do cenário durante as cenas. Você também pode desligar o efeito no launcher.

Abra o atalho **Bleach Soul Resurrección**. No launcher escolha resolução, FPS, modo de tela, V-Sync, proporção e o idioma do
texto do jogo, e clique em **Jogar**. O launcher lembra o seu dump; se ele for um `.iso`, o Windows o monta sozinho
enquanto o jogo roda.

- **Saves e configurações:** `%LOCALAPPDATA%\r99phaBSRRecomp` (o desinstalador pergunta se deve apagá-los).
- **Shaders:** na primeira vez que cada cena aparece, o jogo prepara os shaders dela e pode dar uma pausa curta;
  depois eles ficam guardados no disco.
- **Esc não fecha o jogo.** Para sair, use o menu do jogo, o botão de fechar da janela ou Alt+F4.
- **Atalhos sem launcher:** veja a pasta *Opções de execução* na pasta de instalação (`--jogar`, `--fps`,
  `--tela`, `--vsync on|off`, `--resolucao`, `--proporcao`, `--texto`).

Em **Controles**, escolha **Automático**, **PlayStation**, **Xbox** ou **Nintendo** para os ícones dentro do jogo. Atribua um comando do PS3 ao botão físico e clique em **Salvar**. Atribuir um comando já usado troca os dois botões entre si. **Restaurar padrão** e **Salvar** recuperam os comandos originais e os ícones automáticos. O launcher e o atalho de jogo direto usam o mesmo perfil. Abra **Controle completo** para conferir os botões e os indicadores de pressão dos analógicos de cada controle. **Texto do jogo** lista as traduções instaladas e o inglês original. No Windows, o jogo recebe o controle via XInput. Se o adaptador ocultar o modelo físico, selecione o layout manualmente.

**Controles padrão.** No teclado, as setas acionam o direcional e o analógico esquerdo. Z/X/A/S correspondem a Cruz/Círculo/Quadrado/Triângulo, Q/W a L1/R1, 1/2 a L2/R2 e Enter/Tab a Start/Select. O teclado assume quando a janela do jogo está em primeiro plano e a primeira porta XInput está livre. No controle Xbox, A/B/X/Y correspondem a Cruz/Círculo/Quadrado/Triângulo.

### Problemas conhecidos

- O ultrawide (21:9 / 32:9) ainda é experimental: alguma tela pode ter elementos fora do lugar. Se encontrar uma, abra
  uma *issue* com um print. Para a experiência original, use 16:9.
- Se o jogo fechar com erro, os logs ficam em `%LOCALAPPDATA%\r99phaBSRRecomp\logs` (e o da instalação em
  `logs\instalacao.log`). Abra uma *issue* com eles.

### Para desenvolvedores

| Pasta | Conteúdo |
|---|---|
| `ps3recomp/` | O SDK [ps3recomp](https://github.com/sp00nznet/ps3recomp) (MIT) com as alterações deste projeto (runtime, HLE, renderizador D3D12). |
| `bleach-recomp/` | O código próprio do recomp (`main.cpp`, `native_*.h`, `CMakeLists.txt`), os manifestos e `construir.py`, que gera e compila tudo a partir do EBOOT decifrado. |
| `bleach-recomp/edicoes-recompilado.json` | As correções feitas à mão no código gerado, gravadas como *hash* das linhas originais + linhas novas (o código do jogo não está nele). |
| `launcher/` | Launcher e setup (C#, .NET Framework 4.8). `montar-instalador-ci.py` gera o instalador completo com as ferramentas preparadas por `prepare-build.ps1`. |
| `traducao/` | Traduções do texto do jogo: só os textos traduzidos e o *hash* do texto original. |

**Compilar o instalador:** você pode gerar o **`BSRRecomp r99pha - Setup.exe`** completo a partir deste
repositório público seguindo o [passo a passo de compilação manual](docs/installer-verification.md#rebuild-locally-powershell-7-windows).
As etapas preparam as ferramentas necessárias, compilam o launcher e o setup e montam o instalador. Para gerar
o instalador, não é preciso ter o dump do jogo nem o firmware do PS3; o jogador fornece esses arquivos durante a instalação.

**Compilar o jogo manualmente** (com seu EBOOT decifrado, os módulos de firmware, Python 3.11 + `capstone`,
LLVM-MinGW, CMake e Ninja):

```
python bleach-recomp/construir.py --elf EBOOT.elf --firmware <pasta com libfont.prx, libfontFT.prx, libfreetype.prx, libresc.prx> --kit . --toolchain <llvm-mingw>\bin --cmake cmake.exe --ninja ninja.exe --trabalho build --saida bin
```

### Créditos

- **ps3recomp** — sp00nznet e colaboradores (MIT).
- **RPCS3** — equipe RPCS3 (GPL v2): decifração do EBOOT e do firmware, e referência de comportamento do PS3.
- **FFmpeg** (GPL v3) — vídeos do jogo. **LLVM-MinGW** (mstorsjo), **CMake**, **Ninja**, **Python**, **Capstone**.
- Recompilação, correções, launcher e traduções: **xPXavierx** ([projeto original](https://github.com/xPXavierx/bleach-soul-resurreccion-recomp)).
- Este fork (patch do BSRMaster, importação de save, mudanças no launcher): **r99pha**.
- *Bleach* © Tite Kubo/Shueisha, TV Tokyo, dentsu, Pierrot. *Bleach: Soul Resurrección* (desenvolvido pela Racjin)
  pertence aos seus respectivos donos. Este é um projeto de fãs, sem fins lucrativos e sem ligação com esses
  titulares. Todas as marcas pertencem aos seus donos.
