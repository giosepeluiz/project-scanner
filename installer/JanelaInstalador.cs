// Janela do instalador: 880 × 620, com as telas boas-vindas, licença, opções, instalando e concluído (ou erro)
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Threading;
using System.Windows.Forms;

namespace Digitalizar
{
    /// Botão que também responde ao teclado, com o foco visível
    class BotaoInst : Botao
    {
        public BotaoInst(string t, bool primario, string icone = null) : base(t, primario, icone) { SetStyle(ControlStyles.Selectable, true); TabStop = true; AccessibleRole = AccessibleRole.PushButton; }
        public void Rotulo(string t) { if (Text != t) { Text = t; AccessibleName = t; } Width = TextRenderer.MeasureText(t, Font).Width + Tema.S(30) + (Icone != null ? Tema.S(26) : 0); }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Space) { e.Handled = true; OnClick(EventArgs.Empty); } base.OnKeyDown(e); }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
        protected override void OnPaint(PaintEventArgs e) { base.OnPaint(e); if (Focused && ShowFocusCues) Foco.Desenhar(e.Graphics, this, Primario ? Tema.TXT_SOBRE_AZUL : Tema.AZUL); }
    }

    class ChaveInst : Interruptor
    {
        public ChaveInst(string t) : base(t) { SetStyle(ControlStyles.Selectable, true); TabStop = true; AccessibleRole = AccessibleRole.CheckButton; Font = Tema.Fonte(10f); Height = Tema.S(32); }
        public void Rotulo(string t) { Text = t; AccessibleName = t; Width = Tema.S(62) + TextRenderer.MeasureText(t, Font).Width; Invalidate(); }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Space) { e.Handled = true; Ligado = !Ligado; } base.OnKeyDown(e); }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
        protected override void OnPaint(PaintEventArgs e) { base.OnPaint(e); if (Focused && ShowFocusCues) Foco.Desenhar(e.Graphics, this, Tema.AZUL); }
    }

    static class Foco
    {
        public static void Desenhar(Graphics g, Control c, Color cor)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int m = Tema.S(3);
            using (var p = Tema.Arredondado(new RectangleF(m, m, c.Width - 2 * m - 1, c.Height - 2 * m - 1), Tema.S(5)))
            using (var pen = new Pen(cor, Tema.S(2))) g.DrawPath(pen, p);
        }
    }

    class PainelDuplo : Panel { public PainelDuplo() { DoubleBuffered = true; ResizeRedraw = true; } }

    class JanelaInstalador : FormaModerna
    {
        internal static readonly string[,] Slides =
        {
            { "Digitalize em segundos", "Escolha o scanner, clique e pronto: a página aparece na tela." },
            { "Páginas sempre arrumadas", "O Otimizar tira as bordas pretas e endireita a folha sozinho." },
            { "Várias páginas num só PDF", "Adicione, duplique e exclua páginas antes de salvar." },
            { "Recorte só o que interessa", "Marque a área que fica. O resto é cortado." },
            { "Do seu jeito", "Quatro temas, claro ou escuro, em 15 idiomas." },
        };
        internal static readonly string[] Dicas =
        {
            "O Otimizar pode ser desligado no painel, se você quiser a imagem como veio do scanner.",
            "Para um PDF com várias páginas, escolha o tipo PDF e use o botão +.",
            "Clique com o botão direito numa miniatura para duplicar, editar ou excluir a página.",
            "Dá para trocar entre cor, cinza e preto e branco depois de digitalizar.",
            "Depois de digitalizar, clique em Copiar e cole a imagem onde quiser com Ctrl+V.",
            "No recorte, a área em magenta é a que fica. Enter conclui.",
            "Um duplo clique na imagem abre a Edição rápida.",
            "O JPEG XL guarda a imagem sem perdas. Para enviar a alguém, prefira PDF ou JPEG.",
            "As suas digitalizações ficam só no seu computador. Nada é enviado para a internet.",
            "Para atualizar, rode o instalador novo: as suas configurações são mantidas.",
        };

        internal enum Tela { BoasVindas, Licenca, Opcoes, Trabalhando, Concluido, Erro, Remover }

        readonly bool remover;
        readonly string pastaRemover;
        readonly PainelDuplo area, rodape;
        readonly BotaoInst btnVoltar, btnAvancar, btnCancelar, btnIdioma, btnProcurar, btnCopiar, btnNotas;
        readonly TextBox txtLicenca, txtPasta;
        readonly Panel molduraLicenca, molduraPasta;
        readonly ChaveInst swAceito, swIniciar, swDesktop, swAbrir, swApagar;
        readonly System.Windows.Forms.Timer relogio = new System.Windows.Forms.Timer { Interval = 8000 };
        readonly System.Windows.Forms.Timer suave = new System.Windows.Forms.Timer { Interval = 25 };
        Tela tela;
        int slide, slideAnterior, dica, porcento;
        double fade = 1;
        DateTime inicioFade;
        string etapa = "", erro = "", detalhe = "", exe;
        bool idiomaEscolhido;
        static int S(int v) { return Tema.S(v); }

        public JanelaInstalador(bool remover, string pasta)
        {
            this.remover = remover;
            pastaRemover = pasta;
            MaximizeBox = false;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(S(880), S(620));

            area = new PainelDuplo { Dock = DockStyle.Fill, BackColor = Tema.BG };
            rodape = new PainelDuplo { Dock = DockStyle.Bottom, Height = S(125), BackColor = Tema.CARD };
            Controls.Add(area);
            Controls.Add(rodape);
            area.Paint += (s, e) => PintarArea(e.Graphics);
            rodape.Paint += (s, e) => PintarRodape(e.Graphics);

            btnIdioma = new BotaoInst("", false, "globo");
            btnIdioma.Click += (s, e) => MenuIdioma();
            txtLicenca = new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, BorderStyle = BorderStyle.None, BackColor = Tema.CARD, ForeColor = Tema.TXT, Font = Tema.Fonte(9.5f), Dock = DockStyle.Fill };
            txtLicenca.Text = Motor.Texto("LICENSE").Replace("\r", "").Replace("\n", "\r\n");
            molduraLicenca = Moldura(txtLicenca, S(14));
            swAceito = new ChaveInst("");
            swAceito.Alterado += (s, e) => btnAvancar.Enabled = swAceito.Ligado;
            txtPasta = new TextBox { BorderStyle = BorderStyle.None, BackColor = Tema.ENTRADA, ForeColor = Tema.TXT, Font = Tema.Fonte(10.5f), Dock = DockStyle.Fill };
            txtPasta.Text = pasta ?? Motor.PastaInstalada ?? Motor.PastaPadrao;
            molduraPasta = Moldura(txtPasta, S(9));
            btnProcurar = new BotaoInst("", false, "pasta");
            btnProcurar.Click += (s, e) => Procurar();
            bool nova = Motor.PastaInstalada == null;
            swIniciar = new ChaveInst("") { Ligado = nova || Instalador.TemAtalho(Environment.SpecialFolder.Programs) };
            swDesktop = new ChaveInst("") { Ligado = nova || Instalador.TemAtalho(Environment.SpecialFolder.DesktopDirectory) };
            swAbrir = new ChaveInst("") { Ligado = true };
            swApagar = new ChaveInst("");
            btnCopiar = new BotaoInst("", false, "copiar");
            btnCopiar.Click += (s, e) => { try { Clipboard.SetText(detalhe); } catch { } };
            btnNotas = new BotaoInst("", false, "info");
            btnNotas.Click += (s, e) => Atualizador.AbrirPagina(Motor.Site + "/releases/tag/v" + Motor.Versao);
            area.Controls.AddRange(new Control[] { btnIdioma, molduraLicenca, swAceito, molduraPasta, btnProcurar, swIniciar, swDesktop, swAbrir, swApagar, btnCopiar, btnNotas });

            btnVoltar = new BotaoInst("", false);
            btnAvancar = new BotaoInst("", true);
            btnCancelar = new BotaoInst("", false);
            btnVoltar.Click += (s, e) => Voltar();
            btnAvancar.Click += (s, e) => Avancar();
            btnCancelar.Click += (s, e) => Close();
            rodape.Controls.AddRange(new Control[] { btnVoltar, btnAvancar, btnCancelar });

            relogio.Tick += (s, e) => ProximoSlide();
            relogio.Start();
            suave.Tick += (s, e) => { fade = Math.Min(1, (DateTime.UtcNow - inicioFade).TotalMilliseconds / 400); if (fade >= 1) suave.Stop(); area.Invalidate(); };
            FinalizarBarra();
            Ir(remover ? Tela.Remover : Tela.BoasVindas);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            BeginInvoke((Action)(() =>      // 880 × 620 é a medida de dentro da janela
            {
                Size = new Size(Width + S(880) - ClientSize.Width, Height + S(620) - ClientSize.Height);
                var t = Screen.FromControl(this).WorkingArea;
                Location = new Point(t.X + (t.Width - Width) / 2, t.Y + Math.Max(0, (t.Height - Height) / 2));
                btnAvancar.Focus();
            }));
        }

        Panel Moldura(TextBox t, int m)
        {
            var p = new Panel { BackColor = t.BackColor, Padding = new Padding(m) };
            p.Paint += (s, e) => Tema.Moldurar(e.Graphics, p);
            p.Controls.Add(t);
            return p;
        }

        // ------------------------------------------------------------ navegação
        internal void Ir(Tela t)
        {
            tela = t;
            string titulo = L.T(remover ? "Desinstalar o Digitalizar" : "Instalador do Digitalizar");
            Text = titulo; Barra.Titulo = titulo; Barra.Invalidate();

            btnIdioma.Rotulo(L.Nome(L.Atual));
            swAceito.Rotulo(L.T("Li e aceito a licença"));
            btnProcurar.Rotulo(L.T("Procurar…"));
            swIniciar.Rotulo(L.T("Criar atalho no menu Iniciar"));
            swDesktop.Rotulo(L.T("Criar atalho na Área de Trabalho"));
            swAbrir.Rotulo(L.T("Abrir o programa ao terminar"));
            swApagar.Rotulo(L.T("Apagar também as minhas configurações"));
            btnCopiar.Rotulo(L.T("Copiar detalhes"));
            btnNotas.Rotulo(L.T("Novidades desta versão"));
            btnVoltar.Rotulo(L.T("Voltar"));
            btnCancelar.Rotulo(L.T(t == Tela.Concluido ? "Fechar" : "Cancelar"));
            btnAvancar.Rotulo(L.T(t == Tela.Opcoes ? "Instalar" : t == Tela.Remover ? "Desinstalar" : t == Tela.Concluido ? "Abrir o Digitalizar" : t == Tela.Erro ? "Tentar de novo" : "Avançar"));
            txtPasta.AccessibleName = L.T("Pasta de instalação");
            txtLicenca.AccessibleName = L.T("Licença de uso");

            btnIdioma.Visible = t == Tela.BoasVindas;
            molduraLicenca.Visible = swAceito.Visible = t == Tela.Licenca;
            molduraPasta.Visible = btnProcurar.Visible = swIniciar.Visible = swDesktop.Visible = swAbrir.Visible = t == Tela.Opcoes;
            swApagar.Visible = t == Tela.Remover;
            btnCopiar.Visible = t == Tela.Erro;
            btnNotas.Visible = t == Tela.Concluido && !remover;
            btnVoltar.Visible = t == Tela.Licenca || t == Tela.Opcoes || t == Tela.Erro;
            btnAvancar.Visible = t != Tela.Trabalhando && !(remover && t == Tela.Concluido);
            btnCancelar.Visible = t != Tela.Trabalhando;
            btnAvancar.Enabled = t != Tela.Licenca || swAceito.Ligado;
            Arrumar();
            area.Invalidate(); rodape.Invalidate();
            if (btnAvancar.Visible && btnAvancar.Enabled) btnAvancar.Focus();
            else if (t == Tela.Licenca) swAceito.Focus();
            else if (btnCancelar.Visible) btnCancelar.Focus();
        }

        void Arrumar()
        {
            int m = S(32), w = S(880) - 2 * m, h = S(495) - S(Tema.AltBarra);
            btnIdioma.Location = new Point(m + w - btnIdioma.Width, S(16));
            molduraLicenca.SetBounds(m, S(66), w, h - S(66) - S(58));
            swAceito.Location = new Point(m, h - S(46));
            btnProcurar.Location = new Point(m + w - btnProcurar.Width, S(98));
            molduraPasta.SetBounds(m, S(98), btnProcurar.Left - m - S(8), S(38));
            swIniciar.Location = new Point(m, S(214));
            swDesktop.Location = new Point(m, S(254));
            swAbrir.Location = new Point(m, S(294));
            swApagar.Location = new Point(m, S(166));
            btnCopiar.Location = new Point(m, S(250));
            btnNotas.Location = new Point(m + w - btnNotas.Width, S(20));
            int x = S(880) - S(24);
            foreach (var b in new[] { btnCancelar, btnAvancar, btnVoltar })
                if (EstaVisivel(b)) { x -= b.Width; b.Location = new Point(x, S(125) - S(20) - b.Height); x -= S(8); }
            esquerdaBotoes = x;
        }
        int esquerdaBotoes;

        // Visible só diz a verdade depois de a janela aparecer
        bool EstaVisivel(Control c)
        {
            if (c == btnVoltar) return tela == Tela.Licenca || tela == Tela.Opcoes || tela == Tela.Erro;
            if (c == btnAvancar) return tela != Tela.Trabalhando && !(remover && tela == Tela.Concluido);
            return tela != Tela.Trabalhando;
        }

        void Voltar()
        {
            if (tela == Tela.Licenca) Ir(Tela.BoasVindas);
            else if (tela == Tela.Opcoes) Ir(Tela.Licenca);
            else if (tela == Tela.Erro) Ir(remover ? Tela.Remover : Tela.Opcoes);
        }

        void Avancar()
        {
            if (!btnAvancar.Enabled) return;
            if (tela == Tela.BoasVindas) Ir(Tela.Licenca);
            else if (tela == Tela.Licenca) Ir(Tela.Opcoes);
            else if (tela == Tela.Concluido) Abrir();
            else if (tela != Tela.Trabalhando) Trabalhar();
        }

        void Trabalhar()
        {
            porcento = 0; etapa = "";
            Ir(Tela.Trabalhando);
            string destino = txtPasta.Text;
            bool d = swDesktop.Ligado, i = swIniciar.Ligado, apagar = swApagar.Ligado;
            Action<int, string> passo = (n, t) => { try { BeginInvoke((Action)(() => { porcento = n; etapa = t; rodape.Invalidate(); })); } catch { } };
            var th = new Thread(() =>
            {
                Exception falha = null;
                try
                {
                    if (remover) Motor.Desinstalar(pastaRemover, apagar, false, passo);
                    else exe = Motor.Instalar(destino, d, i, false, passo);
                }
                catch (Exception e) { falha = e; Motor.Log("erro: " + e); }
                BeginInvoke((Action)(() =>
                {
                    if (falha != null) { erro = falha.Message; detalhe = "Digitalizar " + Motor.Versao + "\r\n" + falha; Ir(Tela.Erro); return; }
                    if (!remover && idiomaEscolhido) Prefs.Definir("idioma", L.Atual);
                    Ir(Tela.Concluido);
                    if (!remover && swAbrir.Ligado) Abrir();
                }));
            }) { IsBackground = false };
            th.SetApartmentState(ApartmentState.STA);       // os atalhos usam um objeto COM do Windows
            th.Start();
        }

        void Abrir()
        {
            try { Process.Start(exe); Close(); }
            catch (Exception e) { erro = e.Message; detalhe = e.ToString(); Ir(Tela.Erro); }
        }

        void Procurar()
        {
            using (var f = new FolderBrowserDialog { Description = L.T("Pasta de instalação") })
            {
                if (System.IO.Directory.Exists(txtPasta.Text)) f.SelectedPath = txtPasta.Text;
                if (f.ShowDialog(this) == DialogResult.OK)
                    try { txtPasta.Text = Motor.Destino(f.SelectedPath); } catch { txtPasta.Text = f.SelectedPath; }
            }
        }

        void MenuIdioma()
        {
            var menu = new ContextMenuStrip { Renderer = new RenderMenu(), Font = Tema.Fonte(10f), BackColor = Tema.CARD, ForeColor = Tema.TXT, ShowImageMargin = false };
            foreach (string c in L.Codigos)
            {
                if (c == L.Sistema) continue;
                if (c == L.Separador) { menu.Items.Add(new ToolStripSeparator()); continue; }
                string cod = c;
                menu.Items.Add(new ToolStripMenuItem(L.Nome(c), null, (s, e) => { L.Usar(cod); idiomaEscolhido = true; Ir(tela); }) { ForeColor = Tema.TXT });
            }
            menu.Show(btnIdioma, new Point(0, btnIdioma.Height + S(4)));
        }

        void ProximoSlide()
        {
            // durante a instalação (leva poucos segundos) a imagem fica parada
            if (tela != Tela.BoasVindas && tela != Tela.Concluido || remover) { if (!remover && tela != Tela.Trabalhando) { dica = (dica + 1) % Dicas.Length; rodape.Invalidate(); } return; }
            slideAnterior = slide;
            slide = (slide + 1) % Slides.GetLength(0);
            dica = (dica + 1) % Dicas.Length;
            fade = 0; inicioFade = DateTime.UtcNow; suave.Start();
            rodape.Invalidate();
        }

        internal void Fixar(int s, int d, int pct, string et, string er) { slide = slideAnterior = s; dica = d; porcento = pct; etapa = et; erro = er; relogio.Stop(); area.Invalidate(); rodape.Invalidate(); }

        protected override bool ProcessCmdKey(ref Message msg, Keys k)
        {
            if (k == Keys.Escape && tela != Tela.Trabalhando) { Close(); return true; }
            if (k == Keys.Enter)
            {
                var b = ActiveControl as BotaoInst;
                if (b == btnVoltar) Voltar();
                else if (b == btnCancelar) Close();
                else if (b == btnIdioma) MenuIdioma();
                else if (b == btnProcurar) Procurar();
                else Avancar();
                return true;
            }
            return base.ProcessCmdKey(ref msg, k);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (tela == Tela.Trabalhando) e.Cancel = true;      // nunca para no meio
            base.OnFormClosing(e);
        }

        // ------------------------------------------------------------ desenho
        const TextFormatFlags Quebra = TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
        static Font Titulo(float t) { return Tema.Fonte(t, FontStyle.Bold, "Segoe UI Semibold"); }

        static int Escrever(Graphics g, string t, Font f, Color c, int x, int y, int w)
        {
            int h = TextRenderer.MeasureText(g, t, f, new Size(w, 0), Quebra).Height;
            TextRenderer.DrawText(g, t, f, new Rectangle(x, y, w, h + S(2)), c, Quebra);
            return y + h;
        }

        void PintarArea(Graphics g)
        {
            int m = S(32), w = S(880) - 2 * m, h = area.Height;
            switch (tela)
            {
                case Tela.BoasVindas:
                case Tela.Trabalhando:
                case Tela.Concluido:
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(Tema.IconeBmp(S(48)), m, S(14), S(48), S(48));
                    bool fim = tela == Tela.Concluido;
                    string t1 = fim ? L.T(remover ? "Digitalizar desinstalado" : "Instalação concluída") : tela == Tela.Trabalhando ? L.T(remover ? "Removendo…" : "Instalando…") : "Digitalizar " + Motor.Versao;
                    string t2 = fim ? L.T(remover ? "Os seus arquivos digitalizados continuam nas suas pastas." : "O Digitalizar está pronto para usar.") : L.T("Um programa simples e leve para digitalizar documentos.");
                    int lt = w - S(62) - (tela == Tela.BoasVindas ? btnIdioma.Width + S(10) : fim && !remover ? btnNotas.Width + S(10) : 0);
                    TextRenderer.DrawText(g, t1, Titulo(15f), new Rectangle(m + S(62), S(12), lt, S(30)), Tema.TXT, TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                    TextRenderer.DrawText(g, t2, Tema.Fonte(10f), new Rectangle(m + S(62), S(41), lt, S(22)), Tema.TXT2, TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                    PintarSlide(g, new Rectangle(m, S(76), w, h - S(76) - S(32)));
                    if (!remover) Pontos(g, h - S(20));
                    break;
                case Tela.Licenca:
                    Escrever(g, L.T("Licença de uso"), Titulo(15f), Tema.TXT, m, S(20), w);
                    break;
                case Tela.Opcoes:
                    Escrever(g, L.T("Onde instalar"), Titulo(15f), Tema.TXT, m, S(20), w);
                    Escrever(g, L.T("Pasta de instalação"), Tema.Fonte(10f), Tema.TXT, m, S(70), w);
                    var inst = Motor.VersaoInstalada;
                    Escrever(g, inst != null ? L.F("A versão {0} já está instalada e será atualizada. As suas configurações são mantidas.", inst)
                                             : L.T("Não precisa de administrador. Se a pasta já tiver arquivos, o programa vai para uma subpasta própria."), Tema.Fonte(9.5f), Tema.TXT2, m, S(146), w);
                    break;
                case Tela.Remover:
                    Escrever(g, L.T("Desinstalar o Digitalizar"), Titulo(15f), Tema.TXT, m, S(20), w);
                    int y = Escrever(g, L.T("O programa e os atalhos serão removidos. Os seus arquivos digitalizados não são apagados."), Tema.Fonte(10f), Tema.TXT, m, S(66), w);
                    Escrever(g, pastaRemover ?? "", Tema.Fonte(9.5f), Tema.TXT2, m, y + S(10), w);
                    break;
                case Tela.Erro:
                    Escrever(g, L.T(remover ? "A desinstalação não terminou" : "A instalação não terminou"), Titulo(15f), Tema.TXT, m, S(20), w);
                    int ye = Escrever(g, erro, Tema.Fonte(10.5f), Tema.TXT, m, S(70), w);
                    if (!remover) Escrever(g, L.T("O seu computador ficou como estava. Tente de novo ou escolha outra pasta."), Tema.Fonte(10f), Tema.TXT2, m, ye + S(12), w);
                    break;
            }
        }

        void PintarSlide(Graphics g, Rectangle r)
        {
            Color fundo = Tema.Misturar(Tema.CARD, Tema.AZUL, Tema.Escuro ? 0.10 : 0.09);
            Tema.Cartao(g, r, fundo, Tema.CONTORNO, Tema.RaioCartao);
            var cena = new RectangleF(r.X + S(20), r.Y + S(14), (r.Height - S(28)) * 16 / 9f, r.Height - S(28));
            int x = (int)cena.Right + S(20), wt = r.Right - x - S(24);
            if (fade < 1) Cenas.Desenhar(g, slideAnterior, cena, 1);
            if (fade < 1)       // a imagem nova surge por cima da anterior
                using (var b = new Bitmap(r.Width, r.Height))
                {
                    using (var gb = Graphics.FromImage(b))
                    {
                        gb.Clear(fundo);
                        Cenas.Desenhar(gb, slide, new RectangleF(cena.X - r.X, cena.Y - r.Y, cena.Width, cena.Height), 1);
                    }
                    using (var ia = new System.Drawing.Imaging.ImageAttributes())
                    {
                        ia.SetColorMatrix(new System.Drawing.Imaging.ColorMatrix { Matrix33 = (float)fade });
                        var c = Rectangle.Round(cena);
                        g.DrawImage(b, c, c.X - r.X, c.Y - r.Y, c.Width, c.Height, GraphicsUnit.Pixel, ia);
                    }
                }
            else Cenas.Desenhar(g, slide, cena, 1);
            string a = L.T(Slides[slide, 0]), t = L.T(Slides[slide, 1]);
            if (remover) return;
            int h1 = TextRenderer.MeasureText(g, a, Titulo(15f), new Size(wt, 0), Quebra).Height, h2 = TextRenderer.MeasureText(g, t, Tema.Fonte(10.5f), new Size(wt, 0), Quebra).Height;
            int y = r.Y + (r.Height - h1 - h2 - S(10)) / 2;
            Escrever(g, t, Tema.Fonte(10.5f), Tema.TXT2, x, Escrever(g, a, Titulo(15f), Tema.TXT, x, y, wt) + S(10), wt);
        }

        void Pontos(Graphics g, int y)
        {
            int n = Slides.GetLength(0), x = (S(880) - (n * S(8) + (n - 1) * S(8) + S(14))) / 2;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            for (int i = 0; i < n; i++)
            {
                int w = i == slide ? S(22) : S(8);
                using (var p = Tema.Arredondado(new RectangleF(x, y, w, S(8)), S(8) / 2f - 0.01f))
                using (var b = new SolidBrush(i == slide ? Tema.AZUL : Tema.TRILHO)) g.FillPath(b, p);
                x += w + S(8);
            }
        }

        void PintarRodape(Graphics g)
        {
            using (var pen = new Pen(Tema.BORDA)) g.DrawLine(pen, 0, 0, rodape.Width, 0);
            int x = S(24), w = S(880) - 2 * x;
            if (!remover)
            {
                string rot = L.T("Dica"), d = L.T(Dicas[dica]);
                int lr = TextRenderer.MeasureText(g, rot, Titulo(9.5f), Size.Empty, TextFormatFlags.NoPadding).Width;
                TextRenderer.DrawText(g, rot, Titulo(9.5f), new Point(x, S(14)), Tema.ACENTO_TXT, TextFormatFlags.NoPadding);
                TextRenderer.DrawText(g, d, Tema.Fonte(9.5f), new Rectangle(x + lr + S(10), S(14), w - lr - S(10), S(20)), Tema.TXT, TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
            if (tela == Tela.Trabalhando)
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var p = Tema.Arredondado(new RectangleF(x, S(48), w, S(8)), S(4) - 0.01f)) using (var b = new SolidBrush(Tema.TRILHO)) g.FillPath(b, p);
                if (porcento > 0) using (var p = Tema.Arredondado(new RectangleF(x, S(48), Math.Max(S(8), w * porcento / 100f), S(8)), S(4) - 0.01f)) using (var b = new SolidBrush(Tema.AZUL)) g.FillPath(b, p);
                TextRenderer.DrawText(g, porcento + "%  " + etapa, Tema.Fonte(9f), new Point(x, S(62)), Tema.TXT2, TextFormatFlags.NoPadding);
            }
            TextRenderer.DrawText(g, L.T("Criado por Giosepe Luiz dos Santos com a ajuda do Anthropic Claude Opus 5.5"), Tema.Fonte(8.5f),
                new Rectangle(x, S(125) - S(58), (tela == Tela.Trabalhando ? w : esquerdaBotoes - x - S(8)), S(38)), Tema.TXT2, TextFormatFlags.NoPadding | TextFormatFlags.WordBreak | (tela == Tela.Trabalhando ? TextFormatFlags.Bottom : TextFormatFlags.VerticalCenter));
        }

        protected override void Dispose(bool d) { if (d) { relogio.Dispose(); suave.Dispose(); } base.Dispose(d); }
    }

    /// Ilustrações do instalador, desenhadas por código numa grade de 480 × 270 (16:9): nítidas em qualquer escala e nas cores do tema
    static class Cenas
    {
        static readonly Color Papel = Color.White, Linha = Color.FromArgb(0xc9, 0xcf, 0xd6), Magenta = Color.FromArgb(0xe6, 0x00, 0x9e);

        public static void Desenhar(Graphics g, int n, RectangleF r, float alfa)
        {
            var antes = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TranslateTransform(r.X, r.Y);
            g.ScaleTransform(r.Width / 480f, r.Height / 270f);
            Color corpo = Tema.Escuro ? Color.FromArgb(0x55, 0x5d, 0x68) : Color.FromArgb(0x4a, 0x55, 0x60), claro = Tema.Misturar(corpo, Color.White, 0.18);
            if (n == 0)
            {
                Folha(g, 165, 18, 150, 190, 0);
                Caixa(g, 90, 150, 300, 12, 6, Tema.AZUL);                       // a luz do scanner passando na folha
                Caixa(g, 70, 168, 340, 72, 14, corpo);
                Caixa(g, 70, 168, 340, 22, 11, claro);
                Caixa(g, 96, 206, 92, 10, 5, Tema.Misturar(corpo, Color.Black, 0.3));
                Bola(g, 372, 211, 9, Tema.AZUL);
            }
            else if (n == 1)
            {
                Caixa(g, 34, 42, 170, 196, 8, Color.FromArgb(0x16, 0x18, 0x1b));
                Folha(g, 62, 62, 116, 154, -9);
                Seta(g, 222, 140, 258);
                Folha(g, 292, 38, 152, 202, 0);
            }
            else if (n == 2)
            {
                Folha(g, 96, 46, 136, 180, -7);
                Folha(g, 172, 40, 136, 180, 0);
                Folha(g, 250, 46, 136, 180, 7);
                Bola(g, 384, 214, 25, Tema.AZUL);
                using (var p = new Pen(Tema.TXT_SOBRE_AZUL, 5) { StartCap = LineCap.Round, EndCap = LineCap.Round }) { g.DrawLine(p, 373, 214, 395, 214); g.DrawLine(p, 384, 203, 384, 225); }
            }
            else if (n == 3)
            {
                Folha(g, 150, 14, 180, 240, 0);
                using (var b = new SolidBrush(Color.FromArgb(110, 0, 0, 0))) using (var fora = new Region(new RectangleF(150, 14, 180, 240))) { fora.Exclude(new RectangleF(128, 74, 224, 104)); g.FillRegion(b, fora); }
                using (var b = new SolidBrush(Color.FromArgb(60, Magenta))) g.FillRectangle(b, 128, 74, 224, 104);
                using (var p = new Pen(Magenta, 3)) g.DrawRectangle(p, 128, 74, 224, 104);
                foreach (var c in new[] { new PointF(128, 74), new PointF(352, 74), new PointF(128, 178), new PointF(352, 178) }) { Bola(g, c.X, c.Y, 8, Magenta); Bola(g, c.X, c.Y, 5, Color.White); }
            }
            else
            {
                Mini(g, 40, 18, 0x202020, 0x2b2b2b, 0x4cc2ff, 0x1a1a1a, 8, 0);
                Mini(g, 250, 18, 0xebebeb, 0xffffff, 0xe95420, 0xfefefe, 10, 1);
                Mini(g, 40, 144, 0xffffff, 0xf0f0f0, 0x2d89ef, 0xf0f0f0, 0, 2);
                Mini(g, 250, 144, 0xe6e6e9, 0xffffff, 0x007aff, 0xfefefe, 10, 3);
            }
            g.Restore(antes);
        }

        static Color Cor(int rgb) { return Color.FromArgb(255, Color.FromArgb(rgb)); }
        static void Caixa(Graphics g, float x, float y, float w, float h, float raio, Color c) { using (var p = Tema.Arredondado(new RectangleF(x, y, w, h), raio)) using (var b = new SolidBrush(c)) g.FillPath(b, p); }
        static void Bola(Graphics g, float x, float y, float r, Color c) { using (var b = new SolidBrush(c)) g.FillEllipse(b, x - r, y - r, 2 * r, 2 * r); }

        static void Folha(Graphics g, float x, float y, float w, float h, float giro)
        {
            var s = g.Save();
            g.TranslateTransform(x + w / 2, y + h / 2); g.RotateTransform(giro); g.TranslateTransform(-w / 2, -h / 2);
            for (int i = 6; i > 0; i--) Caixa(g, -i, -i + 2, w + 2 * i, h + 2 * i, 4 + i, Color.FromArgb(9, 0, 0, 0));
            Caixa(g, 0, 0, w, h, 4, Papel);
            float m = w * 0.13f;
            Caixa(g, m, h * 0.09f, w * 0.44f, h * 0.05f, h * 0.02f, Tema.Misturar(Tema.AZUL, Color.FromArgb(0, 0x5f, 0xb8), 0.4));
            for (int i = 0; i < 3; i++) Caixa(g, m, h * (0.21f + i * 0.065f), w * (i == 2 ? 0.5f : 0.74f), h * 0.025f, h * 0.012f, Linha);
            Caixa(g, m, h * 0.44f, w * 0.74f, h * 0.24f, 4, Color.FromArgb(0xf6, 0xd3, 0xa4));
            Bola(g, m + w * 0.56f, h * 0.51f, w * 0.05f, Color.FromArgb(0xe9, 0x8b, 0x3a));
            using (var b = new SolidBrush(Color.FromArgb(0x7d, 0xa8, 0x7b))) g.FillPolygon(b, new[] { new PointF(m + w * 0.06f, h * 0.68f), new PointF(m + w * 0.26f, h * 0.52f), new PointF(m + w * 0.4f, h * 0.61f), new PointF(m + w * 0.5f, h * 0.57f), new PointF(m + w * 0.68f, h * 0.68f) });
            for (int i = 0; i < 3; i++) Caixa(g, m, h * (0.74f + i * 0.065f), w * (i == 2 ? 0.4f : 0.74f), h * 0.025f, h * 0.012f, Linha);
            g.Restore(s);
        }

        static void Seta(Graphics g, float x1, float y, float x2)
        {
            using (var p = new Pen(Tema.AZUL, 6) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            {
                g.DrawLine(p, x1, y, x2, y);
                g.DrawLines(p, new[] { new PointF(x2 - 13, y - 13), new PointF(x2, y), new PointF(x2 - 13, y + 13) });
            }
        }

        static void Mini(Graphics g, float x, float y, int lateral, int cartao, int destaque, int fundo, float raio, int estilo)
        {
            const float w = 190, h = 108;
            for (int i = 5; i > 0; i--) Caixa(g, x - i, y - i + 2, w + 2 * i, h + 2 * i, raio + i, Color.FromArgb(9, 0, 0, 0));
            Caixa(g, x, y, w, h, raio, Cor(fundo));
            using (var p = Tema.Arredondado(new RectangleF(x, y, w, h), raio))
            {
                var s = g.Save(); g.SetClip(p, CombineMode.Intersect);
                using (var b = new SolidBrush(Cor(lateral))) g.FillRectangle(b, x, y, 72, h);
                if (estilo == 2) using (var b = new SolidBrush(Cor(destaque))) { g.FillRectangle(b, x, y, w, 16); g.FillRectangle(b, x + 72, y + h - 18, w, 18); }
                g.Restore(s);
            }
            float rc = estilo == 2 ? 0 : 4;
            for (int i = 0; i < 3; i++) Caixa(g, x + 9, y + 24 + i * 18, 54, 13, rc, Cor(estilo == 2 ? 0xd9d9d9 : estilo == 0 ? 0x3a3a3a : cartao));
            Caixa(g, x + 9, y + h - 24, 54, 14, estilo == 1 ? 6.9f : rc, Cor(destaque));
            Folha(g, x + 106, y + 23, 48, 62, 0);
            if (estilo == 3) { Bola(g, x + 11, y + 11, 3.2f, Cor(0xff5f57)); Bola(g, x + 21, y + 11, 3.2f, Cor(0xfebc2e)); Bola(g, x + 31, y + 11, 3.2f, Cor(0x28c840)); }
            if (estilo == 1) for (int i = 0; i < 3; i++) Bola(g, x + w - 12 - i * 13, y + 11, 4.2f, Cor(0xd8d8d8));
            if (estilo == 2) using (var b = new SolidBrush(Cor(0xc75050))) g.FillRectangle(b, x + w - 22, y, 18, 10);
        }
    }
}
