// Janela de opções: idioma, tema (Digitalizar, Ubuntu, Windows 8 Metro, macOS), modo claro/escuro, cor de destaque e atualizações
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace Digitalizar
{
    class Opcoes : FormaModerna
    {
        readonly List<CartaoEstilo> estilos = new List<CartaoEstilo>();
        readonly List<Amostra> cores = new List<Amostra>();
        Panel cartaoCor, cartaoAtu;
        static int S(int v) { return Tema.S(v); }

        public Opcoes()
        {
            Text = L.T("Opções");
            Barra.Titulo = Text;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(S(580), Math.Min(S(806), Screen.PrimaryScreen.WorkingArea.Height - S(30)));
            MinimumSize = new Size(Size.Width, S(480));

            var corpo = new Panel { Dock = DockStyle.Fill, BackColor = Tema.BG, AutoScroll = true };
            var rodape = new Panel { Dock = DockStyle.Bottom, Height = S(66), BackColor = Tema.BG };
            Controls.Add(corpo);
            Controls.Add(rodape);
            int y = S(12);

            // ---- idioma
            Titulo(corpo, L.T("Idioma"), "globo", ref y);
            var selIdioma = new Seletor { Titulo = L.T("Idioma da interface"), Icone = "globo", Left = S(24), Top = y, Width = S(508) };
            var nomes = new string[L.Codigos.Length];
            for (int i = 0; i < nomes.Length; i++) nomes[i] = L.Nome(L.Codigos[i]);
            selIdioma.Itens = nomes;
            selIdioma.Indice = Math.Max(0, Array.IndexOf(L.Codigos, L.Escolhido));
            corpo.Controls.Add(selIdioma);
            y += selIdioma.Height + S(18);
            var reiniciar = new Botao(L.T("Reiniciar agora"), true, "desfazer") { Top = S(14), Visible = false };
            reiniciar.Click += (s, e) => Programa.Reiniciar();
            rodape.Controls.Add(reiniciar);
            selIdioma.Alterado += (s, e) =>
            {
                string cod = L.Codigos[selIdioma.Indice];
                if (cod == L.Separador) { selIdioma.Indice = Math.Max(0, Array.IndexOf(L.Codigos, L.Escolhido)); return; }
                Prefs.Definir("idioma", cod);
                bool muda = cod != L.Escolhido;
                selIdioma.Titulo = muda ? L.T("O novo idioma é aplicado ao reiniciar o programa.") : L.T("Idioma da interface");
                selIdioma.Invalidate();
                reiniciar.Visible = muda;
            };

            // ---- tema
            Titulo(corpo, L.T("Tema"), "pincel", ref y);
            string[] nomesTema = { "Digitalizar", "Ubuntu", "Windows 8 Metro", "macOS" };
            for (int i = 0; i < 4; i++)
            {
                var c = new CartaoEstilo(Tema.Estilos[i], nomesTema[i]) { Left = S(24) + i * S(128), Top = y, Width = S(124), Height = S(114) };
                c.Click += (s, e) => { Tema.DefinirEstilo(c.Id); Marcar(); };
                corpo.Controls.Add(c);
                estilos.Add(c);
            }
            y += S(114) + S(18);

            // ---- modo
            Titulo(corpo, L.T("Modo"), "luz", ref y);
            string[] modos = { "claro", "escuro", "sistema" };
            var seg = new Segmentos(new[] { L.T("Claro"), L.T("Escuro"), L.T("Do sistema") }, new[] { "luz", "lua", "sistema" }) { Left = S(24), Top = y, Width = S(508) };
            seg.Indice = Math.Max(0, Array.IndexOf(modos, Tema.ModoTema));
            seg.Alterado += (s, e) => { Tema.Definir(modos[seg.Indice], Tema.Destaque); Marcar(); };
            corpo.Controls.Add(seg);
            y += seg.Height + S(18);

            // ---- cor de destaque
            Titulo(corpo, L.T("Cor de destaque"), "cor", ref y);
            cartaoCor = Cartao(corpo, y, S(86));
            Action<Amostra, string> add = (a, id) =>
            {
                a.Tag = id;
                a.Left = S(14) + cores.Count * S(40);
                a.Top = S(12);
                a.Click += (s, e) => { Tema.Definir(Tema.ModoTema, id); Marcar(); };
                cartaoCor.Controls.Add(a);
                cores.Add(a);
            };
            add(new Amostra(L.T("Cor original do tema")) { Cor = () => Tema.CorDoEstilo(), Icone = "pincel" }, "tema");
            foreach (var p in Tema.Paleta)
            {
                var cd = p;
                add(new Amostra(L.T(cd.Nome)) { Cor = () => Tema.Escuro ? cd.Escuro : cd.Claro }, cd.Id);
            }
            add(new Amostra(L.T("Cor de destaque do Windows")) { Cor = () => Tema.DestaqueSistema(), Icone = "sistema" }, "sistema");
            cartaoCor.Controls.Add(new Label
            {
                Text = L.T("Cada tema começa com a sua cor original."),
                ForeColor = Tema.TXT2, BackColor = Tema.CARD, Font = Tema.Fonte(8.5f), Left = S(16), Top = S(56), AutoSize = true
            });
            y += cartaoCor.Height + S(18);

            // ---- atualizações
            Titulo(corpo, L.T("Atualizações"), "girar", ref y);
            cartaoAtu = Cartao(corpo, y, S(84));
            var swAuto = new Interruptor(L.T("Verificar automaticamente")) { Left = S(16), Top = S(12), Ligado = Atualizador.AutoLigado };
            swAuto.Width += S(20);
            swAuto.Alterado += (s, e) => Atualizador.AutoLigado = swAuto.Ligado;
            cartaoAtu.Controls.Add(swAuto);
            var lblAtu = new Label
            {
                Text = L.F("Versão instalada: {0}", Atualizador.VersaoTexto), ForeColor = Tema.TXT2, BackColor = Tema.CARD,
                Font = Tema.Fonte(9f), Left = S(16), Top = S(46), Width = S(310), Height = S(34)
            };
            cartaoAtu.Controls.Add(lblAtu);
            var verificar = new Botao(L.T("Verificar agora"), false, "girar") { Top = S(22) };
            verificar.Left = S(508) - S(16) - verificar.Width;
            verificar.Click += (s, e) =>
            {
                verificar.Enabled = false;
                lblAtu.Text = L.T("Procurando atualizações…");
                var t = new Thread(() =>
                {
                    InfoAtualizacao info = null; string erro = null;
                    try { info = Atualizador.Consultar(); } catch (Exception ex) { erro = ex.Message; }
                    try
                    {
                        BeginInvoke((Action)(() =>
                        {
                            verificar.Enabled = true;
                            if (erro != null) lblAtu.Text = L.T("Não foi possível verificar as atualizações.") + "\n" + erro;
                            else if (info.Nova)
                            {
                                lblAtu.Text = L.F("Nova versão disponível: {0}", info.Versao);
                                Atualizador.Mostrar(this, info);
                            }
                            else lblAtu.Text = L.F("Você já está na versão mais recente ({0}).", Atualizador.VersaoTexto);
                        }));
                    }
                    catch { }
                }) { IsBackground = true };
                t.Start();
            };
            cartaoAtu.Controls.Add(verificar);
            y += cartaoAtu.Height + S(12);
            corpo.Controls.Add(new Label { Left = 0, Top = y, Width = 1, Height = 1, BackColor = Tema.BG });

            // ---- rodapé
            var sobre = new Botao(L.T("Sobre o Digitalizar"), false, "info") { Top = S(14), Left = S(24) };
            sobre.Click += (s, e) => { using (var f = new Sobre()) f.ShowDialog(this); };
            rodape.Controls.Add(sobre);
            var fechar = new Botao(L.T("Fechar"), true, "certo") { Top = S(14) };
            fechar.Width = Math.Max(fechar.Width, S(120));
            fechar.Click += (s, e) => Close();
            rodape.Controls.Add(fechar);
            Action arrumar = () =>
            {
                fechar.Left = rodape.Width - S(24) - fechar.Width;
                reiniciar.Left = fechar.Left - S(8) - reiniciar.Width;
            };
            rodape.Resize += (s, e) => arrumar();
            arrumar();

            Marcar();
            FinalizarBarra();
        }

        void Titulo(Control pai, string t, string icone, ref int y)
        {
            pai.Controls.Add(new TituloSecao(t, icone) { Left = S(24), Top = y, Width = S(508) });
            y += S(32);
        }

        Panel Cartao(Control pai, int y, int altura)
        {
            var p = new Panel { Left = S(24), Top = y, Width = S(508), Height = altura, BackColor = Tema.CARD };
            // o fundo do painel é a cor do cartão; os cantos de fora são pintados com a cor da janela
            p.Paint += (s, e) => Tema.Moldurar(e.Graphics, p);
            pai.Controls.Add(p);
            return p;
        }

        void Marcar()
        {
            foreach (var c in estilos) c.Selecionado = c.Id == Tema.Estilo;
            foreach (var a in cores) a.Selecionada = (string)a.Tag == Tema.Destaque;
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape) { Close(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }
}
