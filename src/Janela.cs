// Janela principal
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Digitalizar")]
[assembly: AssemblyProduct("Digitalizar")]
[assembly: AssemblyDescription("Digitalização com edição rápida")]
[assembly: AssemblyCompany("Giosepe Luiz dos Santos")]
[assembly: AssemblyCopyright("© 2026 Giosepe Luiz dos Santos")]
[assembly: AssemblyVersion("3.6.0.0")]
[assembly: AssemblyFileVersion("3.6.0.0")]

namespace Digitalizar
{
    class Janela : FormaModerna
    {
        static int S(int v) { return Tema.S(v); }

        Seletor selScanner, selFonte, selTamanho, selTipo, selModo, selDpi, selPasta;
        Botao btnScan, btnFixar;
        BotaoAcao btnCopiar, btnAbrir, btnPasta, btnEditar, btnPartilhar, btnNovo, btnSalvarPdf, btnSalvarComo, btnDuplicar;
        Panel acoes, divisa;
        Label tituloMetro;
        FaixaPaginas faixa;
        Action ajustarBotoes;
        BotaoIcone btnMenu, btnOpcoes, btnScanCompacto;
        BarraProgresso barra;
        LinhaEstado lblStatus;
        PreviaImagem preview;
        Interruptor swOtimizar;
        Bitmap previaTmp;
        TelaVazia lblVazio;
        Panel esquerda, conteudo, compacto;

        List<ScannerInfo> scanners = new List<ScannerInfo>();
        string pasta = Prefs.Obter("pasta", Config.PastaPadrao);
        Documento doc;                         // digitalização aberta (uma imagem, ou as páginas do PDF)
        string ultimoArquivo { get { return doc == null ? null : doc.Caminho; } }

        // animação da barra lateral
        readonly System.Windows.Forms.Timer anim = new System.Windows.Forms.Timer { Interval = 10 };
        bool expandida = true;
        int larguraDe, larguraPara;
        DateTime inicioAnim;
        const double DURACAO = 220; // ms
        int LARG_EXP { get { return S(410); } }
        int LARG_COMP { get { return S(64); } }

        public Janela()
        {
            Text = "Digitalizar";
            Barra.Titulo = "Digitalizar";
            Size = new Size(S(1140), S(840));
            MinimumSize = new Size(S(760), S(700));
            StartPosition = FormStartPosition.CenterScreen;

            Montar();
            FinalizarBarra();
            anim.Tick += (s, e) => PassoAnimacao();
            RestaurarJanela();
            Shown += (s, e) =>
            {
                if (Prefs.Obter("painel", "expandido") == "recolhido") RecolherSemAnimacao();
                Detectar();
                Atualizador.VerificarAutomatico(this);
                OferecerFixar();
            };
            Activated += (s, e) => OferecerFixar();
            FormClosing += (s, e) => { if (!ResolverPendente()) { e.Cancel = true; return; } tentarFixar.Stop(); GuardarJanela(); };
        }

        Seletor NovoSeletor(Control pai, string titulo, string icone, string[] itens, string padrao, ref int y)
        {
            var s = new Seletor { Titulo = titulo, Icone = icone, Left = S(16), Top = y, Width = S(378) };
            if (itens != null) { s.Itens = itens; s.Selecionar(padrao); }
            pai.Controls.Add(s);
            y += s.Height + S(8);
            return s;
        }

        void Montar()
        {
            // ---- barra de título: menu à esquerda, opções à direita
            btnMenu = new BotaoIcone("menu", L.T("Recolher / expandir painel"));
            btnMenu.Click += (s, e) => AlternarPainel();
            Barra.AdicionarInicio(btnMenu);

            btnOpcoes = new BotaoIcone("opcoes", L.T("Opções"));
            btnOpcoes.Click += (s, e) => { using (var o = new Opcoes()) o.ShowDialog(this); };
            Barra.AdicionarDireita(btnOpcoes);

            // ---- painéis
            esquerda = new Panel { Dock = DockStyle.Left, Width = LARG_EXP, BackColor = Tema.BG };
            Barra.Lateral = esquerda;
            conteudo = new Panel { Left = 0, Top = 0, Width = LARG_EXP, Height = 10, BackColor = Tema.BG, AutoScroll = true, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Bottom };
            compacto = new Panel { Left = 0, Top = 0, Width = LARG_COMP, BackColor = Tema.BG, Visible = false, Dock = DockStyle.Fill };
            esquerda.Controls.Add(conteudo);
            esquerda.Controls.Add(compacto);
            esquerda.Resize += (s, e) =>
            {
                Barra.Invalidate();
                conteudo.Height = esquerda.Height;
                if (altDistribuida != esquerda.Height) Distribuir();
            };
            divisa = new Panel { Dock = DockStyle.Left, Width = 1, BackColor = Tema.BORDA };

            var direita = new Panel { Dock = DockStyle.Fill, BackColor = Tema.PREV };
            var area = new Panel { Dock = DockStyle.Fill, BackColor = Tema.PREV, Padding = new Padding(S(20), S(20), S(20), S(8)) };
            direita.Controls.Add(area);
            Controls.Add(direita);
            Controls.Add(divisa);
            Controls.Add(esquerda);

            tituloMetro = new Label { Text = "Digitalizar", Font = Tema.Fonte(26f, FontStyle.Regular, "Segoe UI Light"), AutoSize = true, UseMnemonic = false, Visible = false };
            conteudo.Controls.Add(tituloMetro);
            int y = S(8);                       // as posições finais são dadas por Distribuir()
            selScanner = NovoSeletor(conteudo, L.T("Scanner"), "scanner", null, null, ref y);
            selScanner.LinkTexto = L.T("Detectar");
            selScanner.LinkClicado += (s, e) => Detectar();
            selScanner.Alterado += (s, e) => { if (selScanner.Indice >= 0 && selScanner.Indice < scanners.Count) Prefs.Definir("scanner", scanners[selScanner.Indice].Nome); };

            selFonte = NovoSeletor(conteudo, L.T("Fonte"), "vidro", Config.Fontes.Select(L.T).ToArray(), null, ref y);
            selFonte.Indice = 0;
            selTamanho = NovoSeletor(conteudo, L.T("Tamanho do documento"), "pagina", Config.Tamanhos.Select(t => t.ToString()).ToArray(),
                                     null, ref y);
            selTamanho.Indice = Math.Min(Config.Tamanhos.Length - 1, Math.Max(0, Prefs.ObterInt("tamanho", Config.TamanhoPadrao)));
            int linha = y;                      // tipo e resolução lado a lado
            selTipo = NovoSeletor(conteudo, L.T("Tipo de arquivo"), "arquivo", Config.Tipos, Prefs.Obter("tipo", Config.TipoPadrao), ref y);
            if (selTipo.Indice < 0) selTipo.Selecionar(Config.TipoPadrao);
            selDpi = NovoSeletor(conteudo, L.T("Resolução (DPI)"), "dpi", Config.Resolucoes, Prefs.Obter("dpi", Config.ResolucaoPadrao), ref linha);
            if (selDpi.Indice < 0) selDpi.Selecionar(Config.ResolucaoPadrao);
            selTipo.Width = selDpi.Width = S(185);
            selDpi.Left = S(16) + S(193);
            selModo = NovoSeletor(conteudo, L.T("Modo de cor"), "cor", Config.Modos.Select(L.T).ToArray(), null, ref y);
            selModo.Indice = Math.Max(0, Array.IndexOf(Config.Modos, Prefs.Obter("modo", Config.ModoPadrao)));
            selTamanho.Alterado += (s, e) => Prefs.Definir("tamanho", selTamanho.Indice);
            selTipo.Alterado += (s, e) => { Prefs.Definir("tipo", selTipo.Valor); AtualizarEstadoPdf(); };
            selModo.Alterado += (s, e) =>
            {
                if (selModo.Indice < 0) return;
                string m = Config.Modos[selModo.Indice];
                Prefs.Definir("modo", m);
                if (doc != null && doc.Modo != m) MudarModoDocumento(m);   // troca o modo depois de digitalizar
            };
            selDpi.Alterado += (s, e) => Prefs.Definir("dpi", selDpi.Valor);

            swOtimizar = new Interruptor(L.T("Otimizar"))
            {
                Icone = "raio", Subtitulo = L.T("Endireita e tira as bordas"), Left = S(16), Top = y, Width = S(378), Height = S(60), Ligado = Prefs.ObterBool("otimizar", true)
            };
            swOtimizar.Alterado += (s, e) => Prefs.Definir("otimizar", swOtimizar.Ligado ? "1" : "0");
            conteudo.Controls.Add(swOtimizar);
            y += swOtimizar.Height + S(8);

            selPasta = new Seletor
            {
                Titulo = L.T("Salvar arquivo em"), Icone = "pasta", Seta = false, CorDestaque = true, LinkTexto = L.T("Padrão"),
                Left = S(16), Top = y, Width = S(378), Height = S(78)
            };
            selPasta.Clicado += (s, e) => EscolherPasta();
            selPasta.LinkClicado += (s, e) => { pasta = Config.PastaPadrao; Prefs.Definir("pasta", pasta); AtualizarPasta(); };
            conteudo.Controls.Add(selPasta);
            y += selPasta.Height + S(14);
            AtualizarPasta();

            btnScan = new Botao(L.T("Digitalizar (ação)"), true, "scanner") { Left = S(16), Top = y, Width = S(378), Height = S(46), Font = Tema.Fonte(11.5f, FontStyle.Bold, "Segoe UI Semibold") };
            btnScan.Click += (s, e) => IniciarScan();
            conteudo.Controls.Add(btnScan);
            y += btnScan.Height + S(10);

            barra = new BarraProgresso { Left = S(16), Top = y, Width = S(378) };
            conteudo.Controls.Add(barra);
            y += S(12);

            lblStatus = new LinhaEstado { Left = S(16), Top = y, Width = S(378), Height = S(72) };
            conteudo.Controls.Add(lblStatus);
            CoresLateral();
            Distribuir();

            // ---- painel compacto (barra lateral recolhida)
            btnScanCompacto = new BotaoIcone(null, L.T("Digitalizar (ação)")) { Left = S(10), Top = S(8), Size = new Size(S(44), S(44)), Imagem = Tema.IconeBmp(32) };
            btnScanCompacto.Click += (s, e) => IniciarScan();
            compacto.Controls.Add(btnScanCompacto);

            // ---- lado direito
            acoes = new Panel { Dock = DockStyle.Bottom, Height = S(78), BackColor = Tema.ACOES_BG };
            btnSalvarPdf = new BotaoAcao(L.T("Salvar PDF"), L.T("Salvar PDF") + " (Ctrl+S)", "salvar", true) { Visible = false };
            btnSalvarComo = new BotaoAcao(L.T("Salvar como"), L.T("Salvar como…") + " (Ctrl+Shift+S)", "salvarcomo") { Visible = false };
            btnNovo = new BotaoAcao(L.T("Novo PDF"), L.T("Novo PDF"), "novo") { Visible = false };
            btnEditar = new BotaoAcao(L.T("Editar"), L.T("Edição rápida"), "editar");
            btnDuplicar = new BotaoAcao(L.T("Duplicar"), L.T("Duplicar página") + " (Ctrl+D)", "duplicar") { Visible = false };
            btnCopiar = new BotaoAcao(L.T("Copiar"), L.T("Copiar imagem"), "copiar");
            btnPartilhar = new BotaoAcao(L.T("Compartilhar"), L.T("Compartilhar"), "compartilhar");
            btnAbrir = new BotaoAcao(L.T("Abrir"), L.T("Abrir"), "abrir");
            btnPasta = new BotaoAcao(L.T("Pasta"), L.T("Abrir pasta"), "pasta");
            var todos = new[] { btnSalvarPdf, btnSalvarComo, btnNovo, btnEditar, btnDuplicar, btnCopiar, btnPartilhar, btnAbrir, btnPasta };
            foreach (var b in todos) acoes.Controls.Add(b);
            btnSalvarPdf.Click += (s, e) => SalvarPdf();
            btnSalvarComo.Click += (s, e) => SalvarPdfComo();
            btnNovo.Click += (s, e) => NovoPdf();
            btnDuplicar.Click += (s, e) => { if (doc != null) DuplicarPagina(doc.Indice); };
            ajustarBotoes = () =>
            {
                bool somar = MostraPdf;
                var bs = todos.Where(b => somar || (b != btnSalvarPdf && b != btnSalvarComo && b != btnNovo && b != btnDuplicar)).ToArray();
                int n = bs.Length, vao = S(Tema.Metro ? 2 : 7), margem = S(Tema.Metro ? 8 : 20);
                int livre = acoes.ClientSize.Width - 2 * margem - (n - 1) * vao;
                foreach (bool aperto in new[] { false, true })
                {
                    foreach (var b in bs) b.Apertado = aperto;
                    if (bs.Sum(b => b.LarguraCompleta) <= livre) break;
                }
                int soma = bs.Sum(b => b.LarguraCompleta);
                bool so = soma > livre;
                // a barra é preenchida de ponta a ponta, com larguras iguais; se algum nome não couber, a sobra é repartida
                int igual = Math.Min(livre / n, S(150));
                bool iguais = so || bs.All(b => b.LarguraCompleta <= igual);
                int sobra = iguais ? 0 : Math.Max(0, livre - soma) / n;
                int total = (iguais ? igual * n : soma + sobra * n) + (n - 1) * vao;
                int x = (acoes.ClientSize.Width - total) / 2, topo = (acoes.Height - bs[0].Height) / 2;
                foreach (var b in bs)
                {
                    int w = iguais ? igual : b.LarguraCompleta + sobra;
                    b.Ajustar(x, topo, w, so);
                    x += w + vao;
                }
            };
            acoes.Resize += (s, e) => ajustarBotoes();
            btnEditar.Click += (s, e) => Editar();
            btnCopiar.Click += (s, e) => Copiar();
            btnPartilhar.Click += (s, e) => Partilhar();
            btnAbrir.Click += (s, e) => Abrir();
            btnPasta.Click += (s, e) => AbrirPasta();

            preview = new PreviaImagem { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Tema.PREV, Visible = false };
            preview.DoubleClick += (s, e) => Editar();
            lblVazio = new TelaVazia { Dock = DockStyle.Fill, Text = L.T("A pré-visualização aparece aqui\ndepois de digitalizar.") };
            btnFixar = new Botao(L.T("Fixar na barra de tarefas"), false, "fixar") { Visible = false };
            btnFixar.Click += (s, e) => Fixar();
            tentarFixar.Tick += (s, e) => TentarFixar();
            lblVazio.Controls.Add(btnFixar);
            lblVazio.Resize += (s, e) => PosicionarFixar();
            area.Controls.Add(lblVazio);
            area.Controls.Add(preview);
            faixa = new FaixaPaginas { Dock = DockStyle.Bottom, Visible = false };
            faixa.PaginaEscolhida += i => EscolherPagina(i);
            faixa.PaginaExcluir += i => ExcluirPagina(i);
            faixa.PaginaDuplicar += i => DuplicarPagina(i);
            faixa.PaginaMenu += (i, pt) => MenuPagina(i, pt);
            faixa.Adicionar += (s, e) => { if (btnScan.Enabled) IniciarScan(); };
            area.Controls.Add(faixa);
            direita.Controls.Add(acoes);

            AcoesAtivas(false);
        }

        public override void TemaMudou()
        {
            base.TemaMudou();
            if (acoes == null) return;
            acoes.BackColor = Tema.ACOES_BG;
            CoresLateral();
            Distribuir();
            ajustarBotoes();
            PosicionarFixar();
        }

        // ------------------------------------------------ fixar na barra de tarefas (Windows)
        readonly System.Windows.Forms.Timer tentarFixar = new System.Windows.Forms.Timer { Interval = 1000 };
        int tentativasFixar;

        /// Oferece na tela vazia, até o usuário responder uma vez. O Windows só permite com a janela na frente e leva
        /// alguns segundos para reconhecer um atalho novo, por isso confere ao ativar e tenta por mais 10 segundos
        void OferecerFixar()
        {
            if (!Config.Windows || !Atualizador.Instalado || Prefs.ObterBool("fixar_oferecido", false)) return;
            tentativasFixar = 10;
            tentarFixar.Start();
        }

        void TentarFixar()
        {
            if (btnFixar.Visible || doc != null || tentativasFixar-- <= 0) { tentarFixar.Stop(); return; }
            BarraDeTarefas.SePuder(() => { if (!IsDisposed && doc == null) { PosicionarFixar(); btnFixar.Visible = true; } });
        }

        void Fixar()
        {
            btnFixar.Enabled = false;
            BarraDeTarefas.Pedir(fixado =>
            {
                if (IsDisposed) return;
                btnFixar.Enabled = true;
                btnFixar.Visible = false;
                Prefs.Definir("fixar_oferecido", 1);        // sim ou não, não pergunta de novo
            });
        }

        void PosicionarFixar() { btnFixar.Location = new Point((lblVazio.Width - btnFixar.Width) / 2, lblVazio.Height / 2 + S(80)); }

        // ------------------------------------------------ painel lateral
        void CoresLateral()
        {
            esquerda.BackColor = conteudo.BackColor = compacto.BackColor = Tema.LATERAL;
            divisa.BackColor = Tema.BORDA;
            divisa.Visible = Tema.Grupos;
        }

        /// Reparte a altura do painel: as opções e os espaços crescem juntos com a janela, e o botão Digitalizar fica embaixo
        int altDistribuida;
        void Distribuir()
        {
            if (lblStatus == null) return;
            altDistribuida = esquerda.Height;
            bool gr = Tema.Grupos;
            // cada bloco: controle, altura mínima, altura máxima; "null" é um espaço entre divisões
            var blocos = new List<Control>();
            var min = new List<int>();
            var max = new List<int>();
            Action<Control, int, int> add = (c, a, b) => { blocos.Add(c); min.Add(S(a)); max.Add(S(b)); };
            if (gr)
            {
                add(selScanner, 52, 86); add(selFonte, 42, 74);
                add(null, 9, 54);
                add(selTamanho, 42, 74); add(selTipo, 42, 74); add(selDpi, 42, 74); add(selModo, 42, 74);
                add(null, 5, 44);
                add(swOtimizar, 46, 78);
                add(null, 5, 44);
                add(selPasta, 52, 86);
            }
            else
            {
                foreach (var c in new Control[] { selScanner, selFonte, selTamanho, selTipo, selModo }) { add(c, 54, 90); add(null, 7, 26); }
                add(swOtimizar, 44, 76); add(null, 7, 26);
                add(selPasta, 72, 104);
            }
            selScanner.Grupo = 1; selFonte.Grupo = 3; selTamanho.Grupo = 1; selTipo.Grupo = selDpi.Grupo = 2; selModo.Grupo = 3; selPasta.Grupo = 0;

            int altBotao = S(46), altStatus = S(56), altTitulo = S(62);
            int rodape = S(12) + altBotao + S(9) + barra.Height + S(9) + altStatus, H = esquerda.Height, y = S(gr && Config.Windows ? 6 : 12);
            int folga = H - y - rodape - min.Sum();
            tituloMetro.Visible = Tema.Metro && folga >= altTitulo + S(40);      // título grande e fino, a marca do Windows 8
            if (tituloMetro.Visible) folga -= altTitulo;
            double t = Math.Max(0, Math.Min(1, folga / (double)(max.Sum() - min.Sum())));

            conteudo.SuspendLayout();
            if (conteudo.AutoScroll != folga < 0)           // só rola quando nem as alturas mínimas cabem
            {
                conteudo.AutoScrollPosition = Point.Empty;
                conteudo.AutoScroll = folga < 0;
                Tema.BarrasRolagem(conteudo);
            }
            int rol = conteudo.AutoScrollPosition.Y, esq = S(16), larg = S(378), meio = S(185);
            if (tituloMetro.Visible) { tituloMetro.Location = new Point(S(10), y - S(6) + rol); y += altTitulo; }
            for (int i = 0; i < blocos.Count; i++)
            {
                int h = (int)(min[i] + (max[i] - min[i]) * t);
                if (blocos[i] == selTipo && !gr)            // tipo e resolução lado a lado
                {
                    selTipo.SetBounds(esq, y + rol, meio, h);
                    selDpi.SetBounds(esq + larg - meio, y + rol, meio, h);
                }
                else if (blocos[i] != null) blocos[i].SetBounds(esq, y + rol, larg, h);
                y += h;
            }
            y = Math.Max(y, H - rodape) + S(12);
            btnScan.SetBounds(esq, y + rol, larg, altBotao); y += altBotao + S(9);
            barra.SetBounds(esq, y + rol, larg, barra.Height); y += barra.Height + S(9);
            lblStatus.SetBounds(esq, y + rol, larg, altStatus - S(4));
            conteudo.ResumeLayout();
            foreach (Control c in conteudo.Controls) c.Invalidate();
        }

        // ------------------------------------------------ barra lateral recolhível
        void RecolherSemAnimacao()
        {
            expandida = false;
            esquerda.Width = LARG_COMP;
            conteudo.Visible = false;
            compacto.Visible = true;
        }

        void RestaurarJanela()
        {
            var p = Prefs.Obter("janela", "").Split(new[] { ',' });
            int x, y, w, h;
            if (p.Length < 5 || !int.TryParse(p[0], out x) || !int.TryParse(p[1], out y) || !int.TryParse(p[2], out w) || !int.TryParse(p[3], out h)) return;
            var r = new Rectangle(x, y, Math.Max(w, MinimumSize.Width), Math.Max(h, MinimumSize.Height));
            bool visivel = false;
            foreach (var sc in Screen.AllScreens) if (sc.WorkingArea.IntersectsWith(r)) visivel = true;
            if (!visivel) return;
            StartPosition = FormStartPosition.Manual;
            Bounds = r;
            if (p[4] == "max") WindowState = FormWindowState.Maximized;
        }

        public void GuardarAgora() { GuardarJanela(); }

        void GuardarJanela()
        {
            var r = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
            if (WindowState == FormWindowState.Minimized) return;
            Prefs.Definir("janela", r.X + "," + r.Y + "," + r.Width + "," + r.Height + "," + (WindowState == FormWindowState.Maximized ? "max" : "normal"));
        }

        void AlternarPainel()
        {
            expandida = !expandida;
            Prefs.Definir("painel", expandida ? "expandido" : "recolhido");
            larguraDe = esquerda.Width;
            larguraPara = expandida ? LARG_EXP : LARG_COMP;
            inicioAnim = DateTime.Now;
            if (expandida) { compacto.Visible = false; conteudo.Visible = true; }
            anim.Start();
        }

        void PassoAnimacao()
        {
            double t = Math.Min(1, (DateTime.Now - inicioAnim).TotalMilliseconds / DURACAO);
            double e = 1 - Math.Pow(1 - t, 3);                       // ease-out cúbico
            esquerda.Width = (int)Math.Round(larguraDe + (larguraPara - larguraDe) * e);
            conteudo.Left = expandida ? (int)((e - 1) * S(40)) : (int)(-e * S(40));   // desliza enquanto recolhe/expande
            if (t >= 1)
            {
                anim.Stop();
                conteudo.Left = 0;
                if (!expandida) { conteudo.Visible = false; compacto.Visible = true; }
            }
        }

        // ------------------------------------------------ estado
        void AtualizarPasta()
        {
            string nome = Path.GetFileName(pasta.TrimEnd(new[] { '\\' }));
            selPasta.ValorFixo = string.IsNullOrEmpty(nome) ? pasta : nome;
            selPasta.Subtitulo = pasta;
            selPasta.Invalidate();
        }

        void AcoesAtivas(bool ativo)
        {
            btnEditar.Enabled = btnCopiar.Enabled = btnPartilhar.Enabled = btnAbrir.Enabled = btnPasta.Enabled = btnNovo.Enabled = ativo;
            btnSalvarComo.Enabled = btnDuplicar.Enabled = ativo;
            btnSalvarPdf.Enabled = ativo && doc != null && doc.Pendente;
        }

        void Ocupado(bool ocupado, string texto)
        {
            if (texto != null) lblStatus.Text = texto;
            btnScan.Enabled = !ocupado;
            btnScanCompacto.Enabled = !ocupado;
            barra.Ativo = ocupado;
            Cursor = ocupado ? Cursors.AppStarting : Cursors.Default;
        }

        void EmSegundoPlano(ThreadStart acao)
        {
            var t = new Thread(acao) { IsBackground = true };
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
        }

        void Detectar()
        {
            Ocupado(true, L.T("Procurando scanners…"));
            EmSegundoPlano(() =>
            {
                List<ScannerInfo> lista = null; string erro = null;
                try { lista = Wia.Listar(); }
                catch (Exception e) { erro = Wia.MensagemErro(e); }
                BeginInvoke((Action)(() => Detectado(lista ?? new List<ScannerInfo>(), erro)));
            });
        }

        void Detectado(List<ScannerInfo> lista, string erro)
        {
            Ocupado(false, null);
            scanners = lista;
            selScanner.Itens = lista.Select(s => s.Nome).ToArray();
            if (lista.Count > 0)
            {
                string salvo = Prefs.Obter("scanner", "");
                int i = lista.FindIndex(s => s.Nome == salvo);
                if (i < 0) i = lista.FindIndex(s => s.Nome.ToUpper().Contains("HP") || s.Nome.ToUpper().Contains("DESKJET"));
                selScanner.Indice = -1;
                selScanner.Indice = i >= 0 ? i : 0;
                lblStatus.Text = L.F("{0} scanner(s) encontrado(s). Pronto.", lista.Count);
            }
            else
            {
                selScanner.Indice = -1;
                lblStatus.Text = erro ?? L.T("Nenhum scanner encontrado. Verifique se a impressora está ligada e conectada (Wi-Fi/USB) e clique em 'Detectar'.");
            }
        }

        void EscolherPasta()
        {
            using (var d = new FolderBrowserDialog())
            {
                d.Description = L.T("Escolher pasta de destino");
                d.SelectedPath = Directory.Exists(pasta) ? pasta : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                if (d.ShowDialog(this) == DialogResult.OK) { pasta = d.SelectedPath; Prefs.Definir("pasta", pasta); AtualizarPasta(); }
            }
        }

        string ModoSelecionado() { return Config.Modos[Math.Max(0, selModo.Indice)]; }

        void IniciarScan()
        {
            int idx = selScanner.Indice;
            if (idx < 0 || idx >= scanners.Count)
            {
                MessageBox.Show(this, L.T("Selecione um scanner (clique em 'Detectar')."), "Digitalizar", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            var sc = scanners[idx];
            string modo = ModoSelecionado();
            int dpi = int.Parse(selDpi.Valor);
            string tipo = selTipo.Valor;
            string destino = pasta;
            bool otimizar = swOtimizar.Ligado;
            var tam = Config.Tamanhos[Math.Max(0, selTamanho.Indice)];
            if (tipo != "PDF" && !ResolverPendente()) return;      // o PDF aberto vai ser substituído

            // o scanner sempre digitaliza em cor: assim dá para trocar para cinza ou preto e branco (e voltar) depois
            if (dpi >= 1200 &&
                MessageBox.Show(this, L.T("1200 DPI gera um arquivo muito grande e demora vários minutos. Continuar?"),
                    "Digitalizar", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            AcoesAtivas(false);
            Ocupado(true, L.F("Digitalizando ({0}, {1}, {2} DPI)…", L.T(tam.Nome), L.T(modo), dpi));
            EmSegundoPlano(() =>
            {
                try
                {
                    Bitmap img = Wia.Digitalizar(sc.Id, "Cor", dpi, tam.L, tam.A);
                    if (otimizar) img = Otimizando(img);
                    var pag = new Pagina(img, dpi, modo);
                    BeginInvoke((Action)(() => PaginaPronta(pag, tipo, destino)));
                }
                catch (Exception e)
                {
                    string msg = Wia.MensagemErro(e);
                    BeginInvoke((Action)(() => Falhou(msg)));
                }
            });
        }

        /// Otimiza a página (bordas pretas, inclinação, orientação) com a borda em degradê girando na pré-visualização.
        /// Roda no segundo plano; qualquer falha devolve a imagem original sem mudar nada.
        Bitmap Otimizando(Bitmap img)
        {
            var ini = DateTime.UtcNow;
            try
            {
                Bitmap mini = Imagens.Reduzir(img, 1400);
                BeginInvoke((Action)(() =>
                {
                    lblStatus.Text = L.T("Otimizando…");
                    if (previaTmp != null) previaTmp.Dispose();
                    previaTmp = mini;
                    preview.Image = mini;
                    preview.Visible = true;
                    lblVazio.Visible = false;
                    preview.Animando = true;
                }));
                Bitmap nova = Otimizar.Processar(img);
                int falta = 1100 - (int)(DateTime.UtcNow - ini).TotalMilliseconds;
                if (falta > 0) Thread.Sleep(falta);       // deixa a animação aparecer, mesmo quando é rápido
                if (nova != null) { img.Dispose(); return nova; }
            }
            catch (Exception) { }
            return img;
        }

        /// A digitalização terminou: entra no documento (nova página do PDF aberto, ou documento novo) e é salva
        void PaginaPronta(Pagina pag, string tipo, string destino)
        {
            Ocupado(false, null);
            preview.Animando = false;
            preview.Image = null;
            if (previaTmp != null) { previaTmp.Dispose(); previaTmp = null; }
            bool somar = tipo == "PDF" && doc != null && doc.EhPdf;
            if (!somar)
            {
                if (doc != null) doc.Dispose();
                doc = new Documento(tipo, ModoSelecionado());
            }
            doc.Adicionar(pag);
            if (doc.EhPdf)
            {
                // PDF não salva sozinho: as páginas se juntam e o arquivo só é gravado em "Salvar PDF"
                destinoPdf = destino;
                Mostrar();
                lblStatus.Text = L.F("Página {0} de {1}", doc.Indice + 1, doc.Paginas.Count) + " · " + L.T("Ainda não salvo. Clique em Salvar PDF para gravar o arquivo.");
                return;
            }
            string erro = Gravar(destino);
            Mostrar();
            if (erro != null) { Falhou(erro); return; }
            lblStatus.Text = L.T("Salvo:") + " " + Path.GetFileName(doc.Caminho) + "\n" + L.T("Dica: troque o modo de cor para converter esta imagem.");
        }

        string destinoPdf;

        /// Grava o PDF aberto (com todas as páginas) e libera o botão
        bool SalvarPdf()
        {
            if (doc == null || !doc.EhPdf) return true;
            string erro = Gravar(destinoPdf ?? pasta);
            Mostrar();
            if (erro != null) { Falhou(erro); return false; }
            lblStatus.Text = L.T("Salvo:") + " " + Path.GetFileName(doc.Caminho) + " · " + L.F("Página {0} de {1}", doc.Indice + 1, doc.Paginas.Count);
            return true;
        }

        /// Grava o PDF aberto com o nome e na pasta que o usuário escolher; daí em diante "Salvar PDF" usa esse arquivo
        void SalvarPdfComo()
        {
            if (doc == null || !doc.EhPdf || !btnSalvarComo.Enabled) return;
            string sugestao = doc.Caminho ?? Imagens.NovoCaminho(destinoPdf ?? pasta, "PDF");
            using (var d = new SaveFileDialog())
            {
                d.Title = L.T("Salvar como");
                d.Filter = "PDF (*.pdf)|*.pdf";
                d.DefaultExt = "pdf";
                d.AddExtension = true;
                d.OverwritePrompt = true;
                d.InitialDirectory = Path.GetDirectoryName(sugestao);
                d.FileName = Path.GetFileName(sugestao);
                if (d.ShowDialog(this) != DialogResult.OK) return;
                string anterior = doc.Caminho, novo = d.FileName;
                if (!novo.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)) novo += ".pdf";
                doc.Caminho = novo;
                if (!SalvarPdf()) doc.Caminho = anterior;
            }
        }

        /// Se há um PDF sem salvar, pergunta o que fazer. Devolve false se o usuário cancelou
        bool ResolverPendente()
        {
            if (doc == null || !doc.Pendente) return true;
            var r = MessageBox.Show(this, L.T("O PDF ainda não foi salvo. Salvar agora?"), "Digitalizar", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            if (r == DialogResult.Cancel) return false;
            if (r == DialogResult.Yes) return SalvarPdf();
            doc.Pendente = false;
            return true;
        }

        string Gravar() { return Gravar(pasta); }

        string Gravar(string destino)
        {
            try { doc.Salvar(destino); return null; }
            catch (Exception e) { return e.Message; }
        }

        /// Atualiza a pré-visualização, a faixa de páginas e os botões conforme o documento aberto
        void Mostrar()
        {
            var img = doc == null ? null : doc.ImagemAtual;
            preview.Image = img;
            preview.Visible = img != null;
            lblVazio.Visible = img == null;
            faixa.Doc = doc;
            AtualizarEstadoPdf();
            faixa.Atualizar();
            if (faixa.Visible) faixa.GarantirVisivel(doc.Indice);
            AcoesAtivas(img != null);
        }

        /// Páginas só funcionam com PDF: o botão vira "Adicionar página" enquanto há um PDF aberto e o tipo PDF está escolhido
        bool MostraPdf { get { return selTipo != null && selTipo.Valor == "PDF" && doc != null && doc.EhPdf; } }

        void AtualizarEstadoPdf()
        {
            bool somar = MostraPdf;
            btnScan.Text = somar ? L.T("Adicionar página") : L.T("Digitalizar (ação)");
            btnScan.Icone = somar ? "mais" : "scanner";
            btnScan.Invalidate();
            if (faixa != null) faixa.Visible = somar;
            btnNovo.Visible = btnSalvarComo.Visible = btnDuplicar.Visible = somar;
            btnSalvarPdf.Visible = somar;
            btnSalvarPdf.Enabled = somar && doc.Pendente;
            // com duas páginas ou mais o tipo fica travado em PDF; com uma só, destrava
            bool travar = doc != null && doc.EhPdf && doc.Paginas.Count >= 2;
            if (travar && selTipo.Valor != "PDF") selTipo.Selecionar("PDF");
            selTipo.Enabled = !travar;
            if (ajustarBotoes != null) ajustarBotoes();
        }

        void MudarModoDocumento(string modo)
        {
            Cursor = Cursors.WaitCursor;
            try
            {
                preview.Image = null;
                doc.MudarModo(modo);
                string erro = doc.EhPdf ? null : Gravar();
                Mostrar();
                if (erro != null) Falhou(erro);
                else if (doc.EhPdf) lblStatus.Text = L.T("Modo de cor alterado.") + " " + L.T("Ainda não salvo. Clique em Salvar PDF para gravar o arquivo.");
                else lblStatus.Text = L.T("Modo de cor alterado e salvo:") + " " + Path.GetFileName(doc.Caminho);
            }
            finally { Cursor = Cursors.Default; }
        }

        void EscolherPagina(int i)
        {
            if (doc == null) return;
            preview.Image = null;
            doc.Selecionar(i);
            Mostrar();
            lblStatus.Text = L.F("Página {0} de {1}", doc.Indice + 1, doc.Paginas.Count);
        }

        void ExcluirPagina(int i)
        {
            if (doc == null || doc.Paginas.Count < 2) return;
            if (MessageBox.Show(this, L.F("Excluir a página {0}?", i + 1), L.T("Excluir página"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            preview.Image = null;
            doc.Excluir(i);
            Mostrar();
            lblStatus.Text = L.F("Página {0} de {1}", doc.Indice + 1, doc.Paginas.Count) + " · " + L.T("Ainda não salvo. Clique em Salvar PDF para gravar o arquivo.");
        }

        void DuplicarPagina(int i)
        {
            if (doc == null || !doc.EhPdf || !btnDuplicar.Enabled) return;
            preview.Image = null;
            string erro = null;
            Cursor = Cursors.WaitCursor;
            try { doc.Duplicar(i); }
            catch (Exception e) { erro = e.Message; }       // sem memória para mais uma página, por exemplo
            finally { Cursor = Cursors.Default; }
            Mostrar();
            if (erro != null) { Falhou(erro); return; }
            lblStatus.Text = L.F("Página {0} duplicada.", i + 1) + " " + L.F("Página {0} de {1}", doc.Indice + 1, doc.Paginas.Count) + " · " + L.T("Ainda não salvo. Clique em Salvar PDF para gravar o arquivo.");
        }

        /// Menu do botão direito numa página da faixa
        void MenuPagina(int i, Point pt)
        {
            if (doc == null || !btnDuplicar.Enabled) return;
            if (i != doc.Indice) EscolherPagina(i);
            var m = new ContextMenuStrip
            {
                Renderer = new RenderMenu(), ShowImageMargin = false, ShowCheckMargin = false,
                BackColor = Tema.CARD, Font = Tema.Fonte(10.5f), Padding = new Padding(0, S(4), 0, S(4))
            };
            Action<string, string, string, bool, Action> item = (texto, icone, tecla, ativo, acao) =>
            {
                var it = new ToolStripMenuItem(texto) { Tag = icone, ShortcutKeyDisplayString = tecla, Enabled = ativo, AutoSize = false, Size = new Size(S(260), S(36)) };
                it.Click += (s, e) => acao();
                m.Items.Add(it);
            };
            item(L.T("Duplicar página"), "duplicar", "Ctrl+D", true, () => DuplicarPagina(i));
            item(L.T("Edição rápida"), "editar", "", true, Editar);
            m.Items.Add(new ToolStripSeparator());
            item(L.T("Excluir página"), "excluir", "Del", doc.Paginas.Count > 1, () => ExcluirPagina(i));
            m.Show(faixa, pt);
        }

        /// Fecha o PDF aberto (o arquivo continua salvo) para começar outro
        void NovoPdf()
        {
            if (doc == null || !ResolverPendente()) return;
            preview.Image = null;
            doc.Dispose();
            doc = null;
            Mostrar();
            lblStatus.Text = L.T("Pronto para um novo PDF.");
        }

        void Falhou(string msg)
        {
            preview.Animando = false;
            Ocupado(false, L.T("Falhou:") + " " + msg);
            MessageBox.Show(this, msg, "Digitalizar", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        // ------------------------------------------------ ações
        void Editar()
        {
            if (doc == null || doc.ImagemAtual == null || doc.PaginaAtual.Original == null) return;
            bool pdf = doc.EhPdf;
            string nomeArq = doc.Caminho ?? Imagens.NovoCaminho(pasta, doc.Tipo);
            // o editor ajusta o original em cor e converte para o modo no fim: assim os ajustes valem também no preto e branco
            using (var ed = new Editor(doc.PaginaAtual.Original, doc.Modo, nomeArq, pdf))
            {
                if (ed.ShowDialog(this) == DialogResult.OK && ed.ResultadoImagem != null)
                {
                    preview.Image = null;
                    doc.SubstituirAtual(ed.ResultadoImagem);
                    if (!pdf && ed.ResultadoCaminho != null) doc.Caminho = ed.ResultadoCaminho;
                    Mostrar();
                    if (pdf) lblStatus.Text = L.T("Página editada.") + " " + L.T("Ainda não salvo. Clique em Salvar PDF para gravar o arquivo.");
                    else lblStatus.Text = L.T("Editado e salvo:") + " " + Path.GetFileName(doc.Caminho);
                }
            }
        }

        void Copiar()
        {
            if (doc == null || doc.ImagemAtual == null) return;
            try { Clipboard.SetImage(doc.ImagemAtual); lblStatus.Text = L.T("Imagem copiada. Cole com Ctrl+V."); }
            catch (Exception e) { MessageBox.Show(this, e.Message, L.T("Copiar imagem"), MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        void Partilhar()
        {
            if (ultimoArquivo == null || !File.Exists(ultimoArquivo)) return;
            if (!Config.Windows)
            {
                AbrirPasta();
                lblStatus.Text = L.T("Pasta aberta: arraste o arquivo para onde quiser compartilhar.");
                return;
            }
            if (!Partilha.Abrir(Handle, ultimoArquivo))
            {
                MessageBox.Show(this, L.T("Não foi possível abrir a janela de compartilhamento do Windows.") + "\n" +
                    L.T("O arquivo vai ser mostrado no Explorador: clique nele com o botão direito → Compartilhar."),
                    L.T("Compartilhar"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                AbrirPasta();
            }
        }

        void Abrir()
        {
            if (ultimoArquivo == null || !File.Exists(ultimoArquivo)) return;
            if (Config.Windows) Process.Start(new ProcessStartInfo(ultimoArquivo) { UseShellExecute = true });
            else try { Process.Start("xdg-open", "\"" + ultimoArquivo + "\""); } catch { }
        }

        void AbrirPasta()
        {
            if (!Config.Windows)
            {
                string alvo = ultimoArquivo != null && File.Exists(ultimoArquivo) ? Path.GetDirectoryName(ultimoArquivo) : pasta;
                try { Process.Start("xdg-open", "\"" + alvo + "\""); } catch { }
                return;
            }
            if (ultimoArquivo != null && File.Exists(ultimoArquivo))
                Process.Start("explorer.exe", "/select,\"" + ultimoArquivo + "\"");
            else if (Directory.Exists(pasta))
                Process.Start("explorer.exe", "\"" + pasta + "\"");
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.F1) { using (var f = new Sobre()) f.ShowDialog(this); return true; }
            if (MostraPdf && btnDuplicar.Enabled)       // atalhos do PDF (parados enquanto o scanner trabalha)
            {
                if (keyData == (Keys.Control | Keys.D)) { DuplicarPagina(doc.Indice); return true; }
                if (keyData == (Keys.Control | Keys.S)) { if (doc.Pendente) SalvarPdf(); return true; }
                if (keyData == (Keys.Control | Keys.Shift | Keys.S)) { SalvarPdfComo(); return true; }
                if (keyData == Keys.Delete) { ExcluirPagina(doc.Indice); return true; }
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) anim.Dispose();
            base.Dispose(disposing);
        }
    }

    static class Programa
    {
        /// Fecha e abre de novo o programa (usado ao trocar de idioma)
        public static void Reiniciar()
        {
            string exe = Assembly.GetExecutingAssembly().Location;
            Fechar(() => { if (Config.Windows) Process.Start(exe); else Process.Start("mono", "\"" + exe + "\""); });
        }

        /// Guarda a janela, faz o que foi pedido e encerra
        public static void Fechar(Action antes)
        {
            try
            {
                foreach (Form f in Application.OpenForms) { var jp = f as Janela; if (jp != null) jp.GuardarAgora(); }
                antes();
            }
            catch { }
            Environment.Exit(0);
        }

        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

        [STAThread]
        static void Main()
        {
            // qualquer erro que feche o programa é mostrado e gravado em erro.log, na pasta do programa
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) => RelatarErro(e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => RelatarErro(e.ExceptionObject as Exception);
            try
            {
                try { SetProcessDPIAware(); } catch { }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                using (var g = Graphics.FromHwnd(IntPtr.Zero)) Tema.Escala = g.DpiX / 96f;
                Tema.Carregar();
                L.Iniciar();
                Atualizador.LimparAntigos();
                BarraDeTarefas.Identificar();
                Application.Run(new Janela());
            }
            catch (Exception e) { RelatarErro(e); }
        }

        static void RelatarErro(Exception e)
        {
            string txt = (e == null ? "erro desconhecido" : e.ToString());
            try
            {
                string pasta = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
                File.AppendAllText(Path.Combine(pasta, "erro.log"), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\r\n" + txt + "\r\n\r\n");
            }
            catch { }
            try { MessageBox.Show("O Digitalizar encontrou um erro:\n\n" + txt, "Digitalizar", MessageBoxButtons.OK, MessageBoxIcon.Error); } catch { }
        }
    }
}
