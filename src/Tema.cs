// Tema (claro / escuro / sistema), cor de destaque e configurações guardadas
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Digitalizar
{
    class CorDestaque
    {
        public string Id, Nome;
        public Color Escuro, Claro;
        public CorDestaque(string id, string nome, int escuro, int claro)
        {
            Id = id; Nome = nome;
            Escuro = Color.FromArgb(255, Color.FromArgb(escuro));
            Claro = Color.FromArgb(255, Color.FromArgb(claro));
        }
    }

    // ---------------------------------------------------------------- preferências guardadas (config.ini)
    static class Prefs
    {
        static readonly SortedDictionary<string, string> valores = new SortedDictionary<string, string>();

        static readonly string doUsuario = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Digitalizar", "config.ini");
        static string arquivo;

        /// A versão portátil do Windows (reconhecida por data/portatil.txt, que vem no pacote) guarda tudo na própria pasta;
        /// a instalada, a do Linux e as portáteis antigas, na pasta de dados do usuário
        public static string Arquivo
        {
            get
            {
                if (arquivo != null) return arquivo;
                arquivo = doUsuario;
                try
                {
                    string data = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "data");
                    if (!Config.Windows || !File.Exists(Path.Combine(data, "portatil.txt"))) return arquivo;
                    string local = Path.Combine(data, "config.ini");
                    if (!File.Exists(local))
                    {
                        if (File.Exists(doUsuario)) File.Copy(doUsuario, local);        // traz as configurações de uma versão anterior
                        else File.WriteAllText(local, "");
                    }
                    else using (new FileStream(local, FileMode.Open, FileAccess.ReadWrite)) { }
                    arquivo = local;
                }
                catch { }       // pasta sem permissão de gravação (pendrive protegido, Arquivos de Programas): fica na do usuário
                return arquivo;
            }
        }

        public static bool Portatil { get { return Arquivo != doUsuario; } }

        public static void Carregar()
        {
            try
            {
                if (!File.Exists(Arquivo)) return;
                foreach (var l in File.ReadAllLines(Arquivo))
                {
                    int i = l.IndexOf('=');
                    if (i <= 0 || l.StartsWith("#")) continue;
                    valores[l.Substring(0, i).Trim()] = l.Substring(i + 1).Trim();
                }
            }
            catch { }
        }

        public static string Obter(string chave, string padrao)
        {
            string v;
            return valores.TryGetValue(chave, out v) && v.Length > 0 ? v : padrao;
        }

        public static bool ObterBool(string chave, bool padrao)
        {
            string v = Obter(chave, padrao ? "1" : "0");
            return v == "1" || v == "true";
        }

        public static int ObterInt(string chave, int padrao)
        {
            int v;
            return int.TryParse(Obter(chave, ""), out v) ? v : padrao;
        }

        public static void Definir(string chave, string valor)
        {
            valor = (valor ?? "").Replace("\r", " ").Replace("\n", " ");
            string atual;
            if (valores.TryGetValue(chave, out atual) && atual == valor) return;
            valores[chave] = valor;
            Guardar();
        }

        public static void Definir(string chave, int valor) { Definir(chave, valor.ToString()); }

        static void Guardar()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Arquivo));
                var linhas = new List<string> { "# Configurações do Digitalizar (gerado automaticamente)" };
                foreach (var kv in valores) linhas.Add(kv.Key + "=" + kv.Value);
                File.WriteAllLines(Arquivo, linhas.ToArray());
            }
            catch { }
        }
    }

    static class Tema
    {
        // ---------------------------------------------------- paleta atual
        public static Color BG, CARD, CARD_HOVER, CONTORNO, BORDA, PREV, TXT, TXT2, DESAB;
        public static Color BOTAO, BOTAO_HOVER, BOTAO_PRESS, BOTAO_BORDA;
        public static Color TRILHO, POLEGAR, ENTRADA, ENTRADA_BORDA, CURVA_BG, CURVA_HIST, CURVA_GRADE, MENU_SEL;
        public static Color AZUL, AZUL_HOVER, AZUL_PRESS, TXT_SOBRE_AZUL;
        public static Color BARRA, BARRA_TXT, CHIP_BG, CHIP_TXT, ACOES_BG;
        public static Color LATERAL;        // fundo do painel lateral da janela principal
        public static Color ACENTO_TXT;     // cor de destaque quando usada em texto (com contraste suficiente)
        public static bool Escuro = true;

        // ---------------------------------------------------- formas do estilo atual (Digitalizar, Ubuntu, Windows 8 Metro ou macOS)
        public static int RaioCartao = 10, RaioBotao = 8, AltBarra = 44, Traco = 1;
        public static bool Metro { get { return Estilo == "metro"; } }
        public static bool Ubuntu { get { return Estilo == "ubuntu"; } }
        public static bool Mac { get { return Estilo == "macos"; } }
        /// Ubuntu e macOS juntam as opções em listas de linhas, com a barra de título dividida entre o painel e o conteúdo
        public static bool Grupos { get { return Ubuntu || Mac; } }

        public static readonly CorDestaque[] Paleta =
        {
            new CorDestaque("azul",     "Azul",      0x4cc2ff, 0x005fb8),
            new CorDestaque("turquesa", "Turquesa",  0x3fd6cf, 0x00747a),
            new CorDestaque("verde",    "Verde",     0x6ccb5f, 0x0f7b0f),
            new CorDestaque("lima",     "Lima",      0xb4d455, 0x5a7a00),
            new CorDestaque("amarelo",  "Âmbar",     0xffc83d, 0x9a6400),
            new CorDestaque("laranja",  "Laranja",   0xffa35c, 0xc25700),
            new CorDestaque("vermelho", "Vermelho",  0xff8a80, 0xc42b1c),
            new CorDestaque("rosa",     "Rosa",      0xff8fc8, 0xbf0077),
            new CorDestaque("roxo",     "Roxo",      0xc29bff, 0x6b3fbf),
            new CorDestaque("grafite",  "Grafite",   0xb8c2cc, 0x4a5560),
        };

        // ---------------------------------------------------- escala / fontes / ícone
        public static float Escala = 1f;
        public static int S(int v) { return (int)Math.Round(v * Escala); }

        // Fontes já criadas, com o pedido original, para poderem ser trocadas quando o estilo muda
        class FonteCriada { public Font F; public float Tam; public FontStyle Estilo; public string Nome; }
        static readonly Dictionary<string, FonteCriada> fontes = new Dictionary<string, FonteCriada>();

        public static Font Fonte(float tam, FontStyle estilo = FontStyle.Regular, string nome = "Segoe UI")
        {
            bool ub = Ubuntu && FamiliaUbuntu != null, mac = Mac && TemVariavel;
            string k = (ub ? "u|" : mac ? "m|" : "|") + nome + "|" + tam + "|" + estilo;
            FonteCriada f;
            if (!fontes.TryGetValue(k, out f))
            {
                f = new FonteCriada { Tam = tam, Estilo = estilo, Nome = nome };
                f.F = ub ? new Font(FamiliaUbuntu, tam, nome.EndsWith("Semibold") ? estilo | FontStyle.Bold : estilo)
                    : new Font(!mac ? nome : nome.EndsWith("Semibold") ? "Segoe UI Variable Text Semibold" : "Segoe UI Variable Text", tam, estilo);
                fontes[k] = f;
            }
            return f.F;
        }

        static Font FonteDoEstilo(Font atual)
        {
            foreach (var f in new List<FonteCriada>(fontes.Values))
                if (ReferenceEquals(f.F, atual)) return Fonte(f.Tam, f.Estilo, f.Nome);
            return null;
        }

        // No macOS a letra é a San Francisco; a mais parecida que o Windows 11 traz é a Segoe UI Variable (sem ela, fica a Segoe UI)
        static int variavel = -1;
        static bool TemVariavel
        {
            get
            {
                if (variavel < 0)
                {
                    variavel = 0;
                    if (Config.Windows)
                        try { using (new FontFamily("Segoe UI Variable Text Semibold")) using (new FontFamily("Segoe UI Variable Text")) variavel = 1; } catch { }
                }
                return variavel == 1;
            }
        }

        // A fonte do Ubuntu vai embutida no programa (licença em fontes/LICENCA-FONTE-UBUNTU.txt)
        [DllImport("gdi32.dll")] static extern IntPtr AddFontMemResourceEx(IntPtr dados, uint tam, IntPtr reservado, ref uint quantas);
        static System.Drawing.Text.PrivateFontCollection colUbuntu;
        static FontFamily familiaUbuntu;
        static bool ubuntuLida;
        static FontFamily FamiliaUbuntu
        {
            get
            {
                if (ubuntuLida) return familiaUbuntu;
                ubuntuLida = true;
                if (!Config.Windows)        // o Mono não mede fontes carregadas da memória: usa a que vem no Ubuntu; sem ela, a fonte padrão
                {
                    try
                    {
                        var f = new FontFamily("Ubuntu");
                        using (var t = new Font(f, 10f, FontStyle.Regular)) if (t.Height > 0) familiaUbuntu = f;
                    }
                    catch { familiaUbuntu = null; }
                    return familiaUbuntu;
                }
                try
                {
                    colUbuntu = new System.Drawing.Text.PrivateFontCollection();
                    foreach (string n in new[] { "Ubuntu-Regular.ttf", "Ubuntu-Bold.ttf" })
                        using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(n))
                        {
                            var b = new byte[s.Length];
                            int lido = 0, k;
                            while (lido < b.Length && (k = s.Read(b, lido, b.Length - lido)) > 0) lido += k;
                            IntPtr p = Marshal.AllocCoTaskMem(b.Length);      // precisa continuar na memória enquanto a fonte existir
                            Marshal.Copy(b, 0, p, b.Length);
                            colUbuntu.AddMemoryFont(p, b.Length);
                            uint q = 0;
                            if (Config.Windows) AddFontMemResourceEx(p, (uint)b.Length, IntPtr.Zero, ref q);   // para o TextRenderer (GDI)
                        }
                    if (colUbuntu.Families.Length > 0) familiaUbuntu = colUbuntu.Families[0];
                }
                catch { familiaUbuntu = null; }
                return familiaUbuntu;
            }
        }

        static Icon icone;
        public static Icon Icone
        {
            get
            {
                if (icone == null)
                    try
                    {
                        using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("Digitalizar.ico"))
                            if (s != null) icone = new Icon(s);
                    }
                    catch { }
                return icone;
            }
        }

        static readonly Dictionary<int, Bitmap> iconesBmp = new Dictionary<int, Bitmap>();
        static readonly int[] tamanhosIcone = { 16, 20, 24, 32, 40, 48, 64 };
        public static Bitmap IconeBmp(int tam)
        {
            int t = tamanhosIcone[tamanhosIcone.Length - 1];
            foreach (int x in tamanhosIcone) if (x >= tam) { t = x; break; }
            Bitmap b;
            if (!iconesBmp.TryGetValue(t, out b))
            {
                try
                {
                    using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("ico_" + t + ".png"))
                        b = new Bitmap(s);
                }
                catch { b = new Bitmap(t, t); }
                iconesBmp[t] = b;
            }
            return b;
        }

        // ---------------------------------------------------- utilitários de desenho
        public static GraphicsPath Arredondado(RectangleF r, float raio)
        {
            var p = new GraphicsPath();
            if (raio < 0.5f) { p.AddRectangle(r); return p; }
            float d = Math.Max(1f, raio * 2);
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        /// Cartão padrão da interface, com os cantos e a borda do estilo atual
        public static void Cartao(Graphics g, RectangleF r, Color fundo, Color borda, int raio)
        {
            float t = Math.Max(1, S(Traco)), m = Metro ? t / 2 : 0;
            if (raio == 0) g.SmoothingMode = SmoothingMode.None;
            using (var p = Arredondado(new RectangleF(r.X + m, r.Y + m, r.Width - 1 - 2 * m, r.Height - 1 - 2 * m), S(raio)))
            {
                using (var b = new SolidBrush(fundo)) g.FillPath(b, p);
                using (var pen = new Pen(borda, t)) g.DrawPath(pen, p);
            }
            g.SmoothingMode = SmoothingMode.AntiAlias;
        }

        /// Linha de uma lista agrupada. pos: 0 = sozinha, 1 = primeira, 2 = do meio, 3 = última; o traço que separa da próxima começa em xTraco
        public static void LinhaGrupo(Graphics g, RectangleF r, Color fundo, int pos, float xTraco)
        {
            bool topo = pos == 0 || pos == 1, fim = pos == 0 || pos == 3;
            float d = 2 * S(RaioCartao), x = r.X, y = topo ? r.Y : r.Y - 4, dir = r.Right - 1, b = fim ? r.Bottom - 1 : r.Bottom + 4;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var p = new GraphicsPath())
            {
                if (topo) { p.AddArc(x, y, d, d, 180, 90); p.AddArc(dir - d, y, d, d, 270, 90); }
                else { p.AddLine(x, y, dir, y); }
                if (fim) { p.AddArc(dir - d, b - d, d, d, 0, 90); p.AddArc(x, b - d, d, d, 90, 90); }
                else { p.AddLine(dir, b, x, b); }
                p.CloseFigure();
                using (var br = new SolidBrush(fundo)) g.FillPath(br, p);
                using (var pen = new Pen(CONTORNO)) g.DrawPath(pen, p);
            }
            if (!fim)
            {
                g.SmoothingMode = SmoothingMode.None;
                using (var pen = new Pen(CONTORNO)) g.DrawLine(pen, xTraco, r.Bottom - 1, dir - (Mac ? S(12) : 1), r.Bottom - 1);
                g.SmoothingMode = SmoothingMode.AntiAlias;
            }
        }

        /// Sombra suave em volta de uma folha
        public static void Sombra(Graphics g, RectangleF r, int tamanho, int forca)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int n = Math.Max(2, S(tamanho));
            for (int i = n; i > 0; i--)
                using (var p = Arredondado(new RectangleF(r.X - i, r.Y - i + n / 3f, r.Width + 2 * i, r.Height + 2 * i), i + 1))
                using (var b = new SolidBrush(Color.FromArgb(Math.Max(1, forca / n), 0, 0, 0))) g.FillPath(b, p);
        }

        /// Contorno arredondado num painel com fundo de cartão
        public static void Moldurar(Graphics g, Control p)
        {
            var r = new RectangleF(0, 0, p.Width, p.Height);
            float raio = S(RaioCartao);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (raio > 0)
                using (var fora = new GraphicsPath())
                using (var c = Arredondado(new RectangleF(0, 0, p.Width - 1, p.Height - 1), raio))
                using (var b = new SolidBrush(FundoPai(p)))
                {
                    fora.AddRectangle(new RectangleF(-2, -2, r.Width + 4, r.Height + 4));
                    fora.AddPath(c, false);
                    g.FillPath(b, fora);
                }
            float t = Math.Max(1, S(Traco)), m = Metro ? t / 2 : 0;
            if (Metro) g.SmoothingMode = SmoothingMode.None;
            using (var c = Arredondado(new RectangleF(m, m, p.Width - 1 - 2 * m, p.Height - 1 - 2 * m), raio))
            using (var pen = new Pen(CONTORNO, t)) g.DrawPath(pen, c);
        }

        /// Quadradinho colorido com um ícone dentro
        public static void Chip(Graphics g, RectangleF r, string icone)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (Ubuntu) { Icones.Desenhar(g, icone, r, S(20), TXT); return; }        // ícones simbólicos, sem fundo, como nas Configurações do Ubuntu
            using (var p = Arredondado(r, Metro ? 0 : Mac ? r.Width * 0.24f : S(8)))
            using (var b = new SolidBrush(Mac ? CorMac(icone) : CHIP_BG)) g.FillPath(b, p);
            Icones.Desenhar(g, icone, r, r.Width * (Mac ? 0.66f : 0.56f), Mac ? Color.White : CHIP_TXT);
        }

        /// Ajustes do Sistema do macOS: cada assunto tem o seu quadradinho colorido (com outra cor de destaque escolhida, vale ela)
        static Color CorMac(string icone)
        {
            if (Destaque != "tema") return AZUL;
            switch (icone)
            {
                case "scanner": case "arquivo": return C(0x8e8e93);
                case "vidro": return C(0x32ade6);
                case "pagina": return C(0xff9500);
                case "dpi": return C(0x5856d6);
                case "cor": return C(0xff2d55);
                case "raio": return C(0x34c759);
                default: return AZUL;
            }
        }

        public static Color FundoPai(Control c)
        {
            var barra = c.Parent as BarraTitulo;
            if (barra != null) return barra.FundoEm(c.Left);
            return FundoDoPai(c);
        }

        static Color FundoDoPai(Control c) { return c.Parent != null ? c.Parent.BackColor : BG; }

        public static Color Misturar(Color a, Color b, double t)
        {
            return Color.FromArgb(255, (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }

        static Color C(int rgb) { return Color.FromArgb(255, Color.FromArgb(rgb)); }

        // ---------------------------------------------------- configurações
        public static string ModoTema = "escuro";      // claro | escuro | sistema
        public static string Destaque = "azul";        // id da paleta | sistema | tema (a cor original do estilo)
        public static string Estilo = "digitalizar";   // digitalizar | ubuntu | metro | macos
        public static readonly string[] Estilos = { "digitalizar", "ubuntu", "metro", "macos" };

        public static void Carregar()
        {
            Prefs.Carregar();
            ModoTema = Prefs.Obter("tema", "escuro");
            Destaque = Prefs.Obter("destaque", "azul");
            Estilo = Prefs.Obter("estilo", "digitalizar");
            if (Array.IndexOf(Estilos, Estilo) < 0) Estilo = "digitalizar";
            Calcular();
            SystemEvents.UserPreferenceChanged += (s, e) =>
            {
                if (ModoTema != "sistema" && Destaque != "sistema") return;
                foreach (Form f in Application.OpenForms) { f.BeginInvoke((Action)Reaplicar); break; }
            };
        }

        public static void Guardar()
        {
            Prefs.Definir("tema", ModoTema);
            Prefs.Definir("destaque", Destaque);
            Prefs.Definir("estilo", Estilo);
        }

        public static void Definir(string modo, string destaque)
        {
            ModoTema = modo; Destaque = destaque;
            Guardar();
            Reaplicar();
        }

        /// Troca o estilo; cada um começa com a sua cor original
        public static void DefinirEstilo(string estilo)
        {
            if (estilo == Estilo) return;
            Estilo = estilo; Destaque = "tema";
            Guardar();
            Reaplicar();
        }

        /// Cor original do estilo atual
        public static Color CorDoEstilo()
        {
            if (Ubuntu) return C(0xe95420);
            if (Metro) return C(0x2d89ef);
            if (Mac) return C(Escuro ? 0x0a84ff : 0x007aff);
            return Escuro ? Paleta[0].Escuro : Paleta[0].Claro;
        }

        static bool SistemaEscuro()
        {
            try
            {
                object v = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1);
                return v is int && (int)v == 0;
            }
            catch { return false; }
        }

        public static Color DestaqueSistema()
        {
            try
            {
                object v = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\DWM", "AccentColor", null);
                if (v is int)
                {
                    int abgr = (int)v;
                    return Color.FromArgb(255, abgr & 0xff, (abgr >> 8) & 0xff, (abgr >> 16) & 0xff);
                }
            }
            catch { }
            return C(0x0078d4);
        }

        static void Calcular()
        {
            Escuro = ModoTema == "sistema" ? SistemaEscuro() : ModoTema != "claro";
            RaioCartao = Metro ? 0 : Ubuntu ? 12 : Mac ? 9 : 10;
            RaioBotao = Metro ? 0 : Mac ? 7 : Ubuntu ? 9 : 8;
            AltBarra = Metro ? 40 : Ubuntu ? 47 : Mac ? 52 : 44;
            Traco = Metro ? 2 : 1;
            // BG, CARD, PREV, TXT, TXT2 e ENTRADA precisam ser todas diferentes entre si: é por elas que Reaplicar reconhece o papel de cada controle
            // Ubuntu: cores do tema Yaru (github.com/ubuntu/yaru); macOS: cores do sistema (NSColor); Windows 8: ui-light.css / ui-dark.css do WinJS
            if (Ubuntu && Escuro)
                Cores(0x2c2c2c, 0x454545, 0x1d1d20, 0xffffff, 0xbdbdbd, 0x343434, 0x4d4d4d, 0x505050, 0x4a4a4a, 0x575757, 0x404040, 0x5c5c5c, 0x6b6b6b, 0xffffff, 0x1d1d20);
            else if (Ubuntu)
                Cores(0xfafafa, 0xffffff, 0xfefefe, 0x2f2f34, 0x6a6a6e, 0xfdfdfd, 0xf4f4f4, 0xdcdcdc, 0xebebeb, 0xe0e0e0, 0xd3d3d3, 0xd0d0d0, 0xcccccc, 0xffffff, 0xfefefe);
            else if (Metro && Escuro)
                Cores(0x1d1d1d, 0x1e1e1e, 0x111111, 0xffffff, 0xb0b0b0, 0x262626, 0x2b2b2b, 0x6a6a6a, 0x444444, 0x555555, 0x333333, 0x444444, 0x777777, 0xffffff, 0x2d89ef);
            else if (Metro)
                Cores(0xffffff, 0xfefefe, 0xf0f0f0, 0x111111, 0x666666, 0xfdfdfd, 0xf2f2f2, 0xbdbdbd, 0xd5d5d5, 0xe2e2e2, 0xc4c4c4, 0xd5d5d5, 0xa6a6a6, 0x111111, 0x2d89ef);
            else if (Mac && Escuro)
                Cores(0x2a2a2d, 0x38383b, 0x1e1e20, 0xf5f5f7, 0xa1a1a6, 0x313134, 0x404044, 0x48484b, 0x5a5a5e, 0x66666a, 0x4e4e52, 0x66666a, 0x5d5d62, 0xffffff, 0x333336);
            else if (Mac)
                Cores(0xececec, 0xffffff, 0xfefefe, 0x1d1d1f, 0x7a7a7f, 0xfdfdfd, 0xf4f4f6, 0xdedee1, 0xfcfcfc, 0xf4f4f6, 0xe6e6e9, 0xd4d4d8, 0xd6d6da, 0xffffff, 0xf8f8f9);
            else if (Escuro)
                Cores(0x1c1d20, 0x27292d, 0x222428, 0xffffff, 0xa9afb8, 0x2d2f34, 0x2f3237, 0x34373c, 0x2f3237, 0x3a3e44, 0x292c30, 0x41454c, 0x5d626b, 0x454a52, 0x1c1d20);
            else
                Cores(0xf5f6f8, 0xffffff, 0xe9ecf0, 0x1a1c20, 0x5d636d, 0xfdfdfe, 0xf8f9fb, 0xe2e5ea, 0xfcfcfd, 0xf3f5f7, 0xeaedf0, 0xd6dae0, 0x8a8f98, 0xffffff, 0xf5f6f8);
            LATERAL = Ubuntu ? C(Escuro ? 0x393939 : 0xebebeb) : Mac ? C(Escuro ? 0x2a2a2d : 0xe6e6e9) : BG;
            DESAB = Misturar(TXT2, BG, 0.45);
            CURVA_BG = Escuro ? Misturar(BG, Color.Black, 0.25) : CARD;
            CURVA_HIST = Misturar(CURVA_BG, TXT, 0.15); CURVA_GRADE = Misturar(CURVA_BG, TXT, 0.09);
            MENU_SEL = Misturar(CARD, TXT, Escuro ? 0.10 : 0.07);

            Color a;
            if (Destaque == "tema") a = CorDoEstilo();
            else if (Destaque == "sistema")
            {
                Color s = DestaqueSistema();
                a = Escuro ? Misturar(s, Color.White, 0.45) : Misturar(s, Color.Black, 0.12);
            }
            else
            {
                CorDestaque cd = Paleta[0];
                foreach (var p in Paleta) if (p.Id == Destaque) cd = p;
                a = Escuro ? cd.Escuro : cd.Claro;
            }
            AZUL = a;
            AZUL_HOVER = Escuro ? Misturar(a, Color.White, 0.18) : Misturar(a, Color.White, 0.12);
            AZUL_PRESS = Escuro ? Misturar(a, Color.Black, 0.12) : Misturar(a, Color.Black, 0.15);
            double lum = (0.299 * a.R + 0.587 * a.G + 0.114 * a.B) / 255.0;
            TXT_SOBRE_AZUL = lum > 0.55 ? Color.Black : Color.White;

            ACENTO_TXT = AZUL;
            if (Ubuntu && Destaque == "tema") ACENTO_TXT = C(Escuro ? 0xff7f45 : 0xc34113);

            // o Metro pinta a barra de título e a barra de ações com a cor de destaque
            if (Metro) BARRA = AZUL;
            BARRA_TXT = Metro ? TXT_SOBRE_AZUL : TXT;
            ACOES_BG = Metro ? AZUL : PREV;
            bool cheio = Metro || Mac;
            CHIP_BG = cheio ? AZUL : Misturar(CARD, AZUL, Escuro ? 0.20 : 0.12);
            CHIP_TXT = cheio ? TXT_SOBRE_AZUL : AZUL;
        }

        static void Cores(int bg, int card, int prev, int txt, int txt2, int entrada, int cardHover, int borda,
                          int botao, int botaoHover, int botaoPress, int botaoBorda, int trilho, int polegar, int barra)
        {
            BG = C(bg); CARD = C(card); PREV = C(prev); TXT = C(txt); TXT2 = C(txt2); ENTRADA = C(entrada); CARD_HOVER = C(cardHover);
            BORDA = CONTORNO = C(borda); BOTAO = C(botao); BOTAO_HOVER = C(botaoHover); BOTAO_PRESS = C(botaoPress);
            BOTAO_BORDA = ENTRADA_BORDA = C(botaoBorda); TRILHO = C(trilho); POLEGAR = C(polegar); BARRA = C(barra);
        }

        // ---------------------------------------------------- aplicar a todas as janelas abertas
        public static void Reaplicar()
        {
            var antigas = new[] { BG, CARD, PREV, TXT, TXT2, ENTRADA };
            Calcular();
            var novas = new[] { BG, CARD, PREV, TXT, TXT2, ENTRADA };
            foreach (Form f in Application.OpenForms)
            {
                Trocar(f, antigas, novas);
                Janela(f);
                f.Invalidate(true);
                var fm = f as FormaModerna;
                if (fm != null) fm.TemaMudou();
            }
        }

        static void Trocar(Control c, Color[] antigas, Color[] novas)
        {
            // os filhos primeiro: quem herda a cor do pai precisa ser reconhecido enquanto o pai ainda tem a cor antiga
            foreach (Control f in c.Controls) Trocar(f, antigas, novas);
            for (int i = 0; i < antigas.Length; i++)
            {
                if (c.BackColor.ToArgb() == antigas[i].ToArgb()) { c.BackColor = novas[i]; break; }
            }
            for (int i = 0; i < antigas.Length; i++)
            {
                if (c.ForeColor.ToArgb() == antigas[i].ToArgb()) { c.ForeColor = novas[i]; break; }
            }
            var fonte = FonteDoEstilo(c.Font);
            if (fonte != null && !ReferenceEquals(fonte, c.Font)) c.Font = fonte;
        }

        // ---------------------------------------------------- integração com o Windows
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);
        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] static extern int SetWindowTheme(IntPtr hwnd, string app, string id);

        public static void Janela(Form f)
        {
            if (!f.IsHandleCreated || Environment.OSVersion.Platform != PlatformID.Win32NT) return;
            try
            {
                int v = Escuro ? 1 : 0;
                DwmSetWindowAttribute(f.Handle, 20, ref v, 4);     // modo escuro do contorno
                int canto = Metro ? 1 : 2;
                DwmSetWindowAttribute(f.Handle, 33, ref canto, 4); // cantos retos no Metro, arredondados nos outros (Windows 11)
                int contorno = Metro ? AZUL.R | AZUL.G << 8 | AZUL.B << 16 : -1;
                DwmSetWindowAttribute(f.Handle, 34, ref contorno, 4); // cor do contorno (-1 = padrão do Windows)
            }
            catch { }
            BarrasRolagem(f);
        }

        public static void BarrasRolagem(Control c)
        {
            try
            {
                var sc = c as ScrollableControl;
                if (sc != null && sc.AutoScroll && c.IsHandleCreated)
                    SetWindowTheme(c.Handle, Escuro ? "DarkMode_Explorer" : "Explorer", null);
            }
            catch { }
            foreach (Control f in c.Controls) BarrasRolagem(f);
        }
    }
}
