// Controles com visual Windows 11 (tema claro/escuro dinâmico)
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Digitalizar
{
    abstract class ControleDesenhado : Control
    {
        protected ControleDesenhado()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }
    }

    // ---------------------------------------------------------------- menu
    class CoresMenu : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground { get { return Tema.CARD; } }
        public override Color MenuBorder { get { return Tema.BORDA; } }
        public override Color MenuItemBorder { get { return Tema.MENU_SEL; } }
        public override Color MenuItemSelected { get { return Tema.MENU_SEL; } }
        public override Color ImageMarginGradientBegin { get { return Tema.CARD; } }
        public override Color ImageMarginGradientMiddle { get { return Tema.CARD; } }
        public override Color ImageMarginGradientEnd { get { return Tema.CARD; } }
    }

    class RenderMenu : ToolStripProfessionalRenderer
    {
        public RenderMenu() : base(new CoresMenu()) { RoundedEdges = false; }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            var mi = e.Item as ToolStripMenuItem;
            if (mi != null && !string.IsNullOrEmpty(mi.ShortcutKeyDisplayString) && e.Text == mi.ShortcutKeyDisplayString)
            {
                TextRenderer.DrawText(e.Graphics, e.Text, e.TextFont, new Rectangle(0, 0, e.Item.Width - Tema.S(14), e.Item.Height), Tema.TXT2,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
                return;
            }
            int x = Tema.S(22);
            string icone = e.Item.Tag as string;
            if (icone != null)
            {
                Icones.Desenhar(e.Graphics, icone, new RectangleF(Tema.S(12), 0, Tema.S(18), e.Item.Height), Tema.S(18), e.Item.Enabled ? Tema.TXT : Tema.DESAB);
                x = Tema.S(40);
            }
            var r = new Rectangle(x, 0, e.Item.Width - x - Tema.S(8), e.Item.Height);
            TextRenderer.DrawText(e.Graphics, e.Text, e.TextFont, r, e.Item.Enabled ? Tema.TXT : Tema.DESAB,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            var g = e.Graphics;
            var r = new Rectangle(Point.Empty, e.Item.Size);
            using (var b = new SolidBrush(Tema.CARD)) g.FillRectangle(b, r);
            var item = (ToolStripMenuItem)e.Item;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (e.Item.Selected || item.Checked)
            {
                var c = e.Item.Selected ? Tema.MENU_SEL : Tema.CARD_HOVER;
                using (var p = Tema.Arredondado(new RectangleF(Tema.S(4), Tema.S(2), r.Width - Tema.S(8), r.Height - Tema.S(4)), Tema.Metro ? 0 : Tema.S(5)))
                using (var b = new SolidBrush(c)) g.FillPath(b, p);
            }
            if (item.Checked)
            {
                float h = Tema.S(16);
                var pr = new RectangleF(Tema.S(8), (r.Height - h) / 2f, Tema.S(3), h);
                using (var p = Tema.Arredondado(pr, Tema.S(1) + 0.5f))
                using (var b = new SolidBrush(Tema.AZUL)) g.FillPath(b, p);
            }
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e) { }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            using (var b = new SolidBrush(Tema.CARD)) e.Graphics.FillRectangle(b, 0, 0, e.Item.Width, e.Item.Height);
            using (var p = new Pen(Tema.BORDA)) e.Graphics.DrawLine(p, Tema.S(12), e.Item.Height / 2, e.Item.Width - Tema.S(12), e.Item.Height / 2);
        }
    }

    // ---------------------------------------------------------------- seletor (card clicável)
    class Seletor : ControleDesenhado
    {
        public string Titulo = "";
        public string Subtitulo;
        public string ValorFixo;
        public bool CorDestaque;
        public bool Seta = true;
        public string LinkTexto;
        public string Icone;
        public int Grupo;               // lugar na lista agrupada (Ubuntu e macOS): 0 = sozinho, 1 = primeiro, 2 = do meio, 3 = último
        public event EventHandler LinkClicado;
        public event EventHandler Alterado;
        public event EventHandler Clicado;

        string[] itens = new string[0];
        int indice = -1;
        bool hover, hoverLink;

        public Seletor() { Cursor = Cursors.Hand; Height = Tema.S(60); }

        public string[] Itens
        {
            get { return itens; }
            set { itens = value ?? new string[0]; if (indice >= itens.Length) indice = itens.Length - 1; Invalidate(); }
        }

        public int Indice
        {
            get { return indice; }
            set
            {
                if (value == indice) return;
                indice = value; Invalidate();
                if (Alterado != null) Alterado(this, EventArgs.Empty);
            }
        }

        public string Valor { get { return indice >= 0 && indice < itens.Length ? itens[indice] : null; } }
        public void Selecionar(string v) { Indice = Array.IndexOf(itens, v); }

        // duas linhas: nome em cima e valor embaixo; nas listas agrupadas as opções simples cabem numa linha só
        bool DuasLinhas { get { return !Tema.Grupos || !string.IsNullOrEmpty(LinkTexto) || !string.IsNullOrEmpty(Subtitulo); } }
        bool TresLinhas { get { return !Tema.Grupos && !string.IsNullOrEmpty(Subtitulo); } }
        int TopoTexto { get { return (Height - Tema.S(TresLinhas ? 60 : 41)) / 2; } }

        Rectangle RetLink()
        {
            if (string.IsNullOrEmpty(LinkTexto)) return Rectangle.Empty;
            var sz = TextRenderer.MeasureText(LinkTexto, Tema.Fonte(9f), Size.Empty, TextFormatFlags.NoPadding);
            if (Tema.Grupos)        // botãozinho na linha
            {
                int w = sz.Width + Tema.S(Tema.Ubuntu ? 20 : 18), h = Tema.S(Tema.Ubuntu ? 30 : 23);
                return new Rectangle(Width - Tema.S(Seta ? 35 : 12) - w, (Height - h) / 2, w, h);
            }
            return new Rectangle(Width - Tema.S(14) - sz.Width, TopoTexto - Tema.S(1), sz.Width, sz.Height + Tema.S(2));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Tema.FundoPai(this));
            if (Tema.Grupos) { PintarLinha(g); return; }
            Tema.Cartao(g, new RectangleF(0, 0, Width, Height), hover && Enabled ? Tema.CARD_HOVER : Tema.CARD, hover && Enabled && Tema.Metro ? Tema.TXT2 : Tema.CONTORNO, Tema.RaioCartao);

            int x = Tema.S(14), y = TopoTexto;
            if (Icone != null)
            {
                Tema.Chip(g, new RectangleF(Tema.S(12), (Height - Tema.S(38)) / 2, Tema.S(38), Tema.S(38)), Icone);
                x = Tema.S(62);
            }
            var rl = RetLink();
            TextRenderer.DrawText(g, Titulo, Tema.Fonte(8.5f),
                new Rectangle(x, y, Width - x - Tema.S(14) - rl.Width, Tema.S(17)), Tema.TXT2,
                TextFormatFlags.Left | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

            if (rl != Rectangle.Empty)
                TextRenderer.DrawText(g, LinkTexto, Tema.Fonte(9f, hoverLink ? FontStyle.Underline : FontStyle.Regular),
                    rl.Location, hoverLink ? Tema.AZUL_HOVER : Tema.ACENTO_TXT, TextFormatFlags.NoPadding);

            string valor = ValorFixo ?? Valor ?? "—";
            var rv = new Rectangle(x, y + Tema.S(17), Width - x - (Seta ? Tema.S(32) : Tema.S(14)), Tema.S(24));
            TextRenderer.DrawText(g, valor, Tema.Fonte(11f), rv, !Enabled ? Tema.DESAB : CorDestaque ? Tema.ACENTO_TXT : Tema.TXT,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

            if (TresLinhas)
                TextRenderer.DrawText(g, Subtitulo, Tema.Fonte(8.5f),
                    new Rectangle(x, y + Tema.S(42), Width - x - Tema.S(14), Tema.S(18)), Tema.TXT2,
                    TextFormatFlags.Left | TextFormatFlags.SingleLine | TextFormatFlags.PathEllipsis | TextFormatFlags.NoPadding);

            if (Seta) DesenharSeta(g, Width - Tema.S(20), rl == Rectangle.Empty ? Height / 2f : rv.Top + rv.Height / 2f);
        }

        /// Linha de lista, como nas Configurações do Ubuntu e nos Ajustes do Sistema do macOS: nome à esquerda, valor à direita
        void PintarLinha(Graphics g)
        {
            int x = Tema.S(14);
            if (Icone != null) x = Tema.S(48);
            Tema.LinhaGrupo(g, new RectangleF(0, 0, Width, Height), hover && Enabled ? Tema.CARD_HOVER : Tema.CARD, Grupo, Tema.Mac ? x : 1);
            if (Icone != null)
            {
                int d = Tema.S(Tema.Mac ? 26 : 22);
                Tema.Chip(g, new RectangleF(Tema.S(Tema.Mac ? 12 : 14), (Height - d) / 2, d, d), Icone);
            }
            var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding;
            string valor = ValorFixo ?? Valor ?? "—";
            var ft = Tema.Fonte(10f);
            var rl = RetLink();
            int fim = rl != Rectangle.Empty ? rl.Left - Tema.S(5) : Width - Tema.S(Seta ? 36 : 14);
            if (DuasLinhas)
            {
                int y = (Height - Tema.S(39)) / 2;
                TextRenderer.DrawText(g, Titulo, ft, new Rectangle(x, y, fim - x, Tema.S(21)), Tema.TXT, flags | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
                TextRenderer.DrawText(g, string.IsNullOrEmpty(Subtitulo) ? valor : Subtitulo, Tema.Fonte(9f), new Rectangle(x, y + Tema.S(20), fim - x, Tema.S(19)), Tema.TXT2,
                    flags | TextFormatFlags.Left | (string.IsNullOrEmpty(Subtitulo) ? TextFormatFlags.EndEllipsis : TextFormatFlags.PathEllipsis));
            }
            else
            {
                int livre = fim - x, vw = Math.Min(TextRenderer.MeasureText(valor, ft, Size.Empty, flags).Width + Tema.S(2), livre * 6 / 10);
                TextRenderer.DrawText(g, valor, ft, new Rectangle(fim - vw, 0, vw, Height), !Enabled ? Tema.DESAB : Tema.TXT2, flags | TextFormatFlags.Right | TextFormatFlags.EndEllipsis);
                TextRenderer.DrawText(g, Titulo, ft, new Rectangle(x, 0, livre - vw - Tema.S(8), Height), Enabled ? Tema.TXT : Tema.DESAB, flags | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
            }
            if (rl != Rectangle.Empty)
            {
                Color f = hoverLink ? Tema.BOTAO_HOVER : Tema.BOTAO;
                Tema.Cartao(g, rl, f, Tema.Ubuntu ? f : Tema.BOTAO_BORDA, Tema.Ubuntu ? Tema.RaioBotao : 5);
                TextRenderer.DrawText(g, LinkTexto, Tema.Fonte(9f), rl, Tema.TXT, flags | TextFormatFlags.HorizontalCenter);
            }
            if (Seta) DesenharSeta(g, Width - Tema.S(21), Height / 2f);
        }

        void DesenharSeta(Graphics g, float cx, float cy)
        {
            float a = Tema.S(4);
            Color cor = Enabled ? Tema.AZUL : Tema.DESAB;
            if (Tema.Mac)       // setas duplas num quadradinho colorido, como nos menus do macOS
            {
                float l = Tema.S(17);
                using (var p = Tema.Arredondado(new RectangleF(cx - l / 2, cy - l / 2, l, l), Tema.S(5)))
                using (var b = new SolidBrush(cor)) g.FillPath(b, p);
                using (var pen = new Pen(Tema.TXT_SOBRE_AZUL, Math.Max(1.4f, Tema.Escala * 1.5f)) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    float s = Tema.S(3), d = Tema.S(2);
                    g.DrawLines(pen, new[] { new PointF(cx - s, cy - d), new PointF(cx, cy - d - s), new PointF(cx + s, cy - d) });
                    g.DrawLines(pen, new[] { new PointF(cx - s, cy + d), new PointF(cx, cy + d + s), new PointF(cx + s, cy + d) });
                }
                return;
            }
            using (var pen = new Pen(Tema.Ubuntu && Enabled ? Tema.TXT : cor, Math.Max(1.5f, Tema.Escala * 1.6f)) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawLines(pen, new[] { new PointF(cx - a, cy - a / 2), new PointF(cx, cy + a / 2), new PointF(cx + a, cy - a / 2) });
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; hoverLink = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            bool h = RetLink().Contains(e.Location);
            if (h != hoverLink) { hoverLink = h; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            if (RetLink().Contains(e.Location)) { if (LinkClicado != null) LinkClicado(this, EventArgs.Empty); return; }
            if (Seta && itens.Length > 0) AbrirMenu();
            else if (Clicado != null) Clicado(this, EventArgs.Empty);
        }

        void AbrirMenu()
        {
            var m = new ContextMenuStrip
            {
                Renderer = new RenderMenu(), ShowImageMargin = false, ShowCheckMargin = false,
                BackColor = Tema.CARD, Font = Tema.Fonte(11f), Padding = new Padding(0, Tema.S(4), 0, Tema.S(4))
            };
            for (int i = 0; i < itens.Length; i++)
            {
                if (itens[i] == "-") { m.Items.Add(new ToolStripSeparator()); continue; }
                int k = i;
                var it = new ToolStripMenuItem(itens[i]) { Checked = i == indice, AutoSize = false };
                it.Size = new Size(Width - Tema.S(4), Tema.S(36));
                it.Click += (s, e) => Indice = k;
                m.Items.Add(it);
            }
            m.MaximumSize = new Size(Width + Tema.S(20), Tema.S(460));
            m.Closed += (s, e) => { hover = false; Invalidate(); };
            m.Show(this, new Point(0, Height - Tema.S(2)));
        }
    }

    // ---------------------------------------------------------------- botão (com ícone opcional)
    class Botao : ControleDesenhado
    {
        public bool Primario;
        public string Icone;
        bool hover, press;
        int larguraAuto;

        int LarguraNatural { get { return TextRenderer.MeasureText(Text, Font).Width + Tema.S(30) + (Icone != null ? Tema.S(26) : 0); } }

        public Botao(string texto, bool primario, string icone = null)
        {
            Text = texto;
            Primario = primario;
            Icone = icone;
            Cursor = Cursors.Hand;
            Font = Tema.Fonte(10f, primario ? FontStyle.Bold : FontStyle.Regular);
            Height = Tema.S(38);
            Width = larguraAuto = LarguraNatural;
        }

        /// A fonte muda com o estilo: quem tem a largura do próprio texto se ajusta
        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            if (larguraAuto > 0 && Width == larguraAuto) Width = larguraAuto = LarguraNatural;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Tema.FundoPai(this));
            Color fundo, txt;
            if (Primario)
            {
                fundo = !Enabled ? Tema.Misturar(Tema.AZUL, Tema.BG, 0.6) : press ? Tema.AZUL_PRESS : hover ? Tema.AZUL_HOVER : Tema.AZUL;
                txt = Enabled ? Tema.TXT_SOBRE_AZUL : Tema.Misturar(Tema.TXT_SOBRE_AZUL, fundo, 0.5);
            }
            else
            {
                fundo = !Enabled ? Tema.CARD : press ? Tema.BOTAO_PRESS : hover ? Tema.BOTAO_HOVER : Tema.BOTAO;
                txt = Enabled ? Tema.TXT : Tema.DESAB;
            }
            int raio = Tema.Ubuntu && Primario && Height >= Tema.S(44) ? (int)(Height / 2f / Tema.Escala) - 1 : Tema.RaioBotao;      // botão principal em pílula, como no GNOME
            Tema.Cartao(g, new RectangleF(0, 0, Width, Height), fundo, Primario || Tema.Ubuntu ? fundo : Tema.BOTAO_BORDA, raio);

            var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding;
            var tt = TextRenderer.MeasureText(Text, Font, Size.Empty, flags);
            int gw = Icone != null ? Tema.S(26) : 0;
            int x = Math.Max(Tema.S(8), (Width - tt.Width - gw) / 2);
            if (Icone != null) Icones.Desenhar(g, Icone, new RectangleF(x, 0, Tema.S(18), Height), Tema.S(18), txt);
            TextRenderer.DrawText(g, Text, Font, new Rectangle(x + gw, 0, Width - x - gw, Height), txt, flags | TextFormatFlags.EndEllipsis);
        }

        protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Cursor = Enabled ? Cursors.Hand : Cursors.Default; Invalidate(); }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; press = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { press = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { press = false; Invalidate(); base.OnMouseUp(e); }
    }

    // ---------------------------------------------------------------- botão da barra de ações: ícone em cima, nome embaixo
    class BotaoAcao : ControleDesenhado
    {
        public bool Primario;
        readonly string icone, nome;
        bool hover, press, soIcone;
        readonly ToolTip dica = new ToolTip();

        public BotaoAcao(string nome, string dicaTexto, string icone, bool primario = false)
        {
            this.nome = nome; this.icone = icone; Primario = primario;
            Cursor = Cursors.Hand;
            Font = Tema.Fonte(8.5f);
            Margin = new Padding(0, 0, Tema.S(6), 0);
            Size = new Size(LarguraCompleta, Tema.S(56));
            dica.SetToolTip(this, dicaTexto);
        }

        public bool Apertado;           // folga menor em volta do nome, quando falta pouco para todos caberem
        public int LarguraCompleta { get { return Math.Max(Tema.S(Apertado ? 50 : 62), TextRenderer.MeasureText(nome, Font, Size.Empty, TextFormatFlags.NoPadding).Width + Tema.S(Apertado ? 8 : 14)); } }

        /// Posição e largura na barra; com "so" aparece só o ícone (janela estreita)
        public void Ajustar(int x, int y, int largura, bool so) { soIcone = so; SetBounds(x, y, largura, Height); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Tema.FundoPai(this));
            var ri = new RectangleF(0, soIcone ? 0 : Tema.S(7), Width, soIcone ? Height : Tema.S(26));
            Color txt;
            if (Tema.Metro)     // barra de aplicativo do Windows 8: ícones dentro de círculos, sobre a cor de destaque
            {
                Color fundo = Tema.FundoPai(this), tinta = Tema.TXT_SOBRE_AZUL;
                txt = Enabled ? tinta : Tema.Misturar(tinta, fundo, 0.55);
                float d = Math.Min(Tema.S(36), Width - 2);
                var c = new RectangleF((Width - d) / 2f, soIcone ? (Height - d) / 2f : 1, d, d);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                bool cheio = Enabled && (press || Primario);
                if (cheio || hover && Enabled) using (var b = new SolidBrush(cheio ? tinta : Tema.Misturar(fundo, tinta, 0.25))) g.FillEllipse(b, c);
                using (var pen = new Pen(txt, Math.Max(2f, Tema.Escala * 2f))) g.DrawEllipse(pen, c.X + 1, c.Y + 1, c.Width - 2, c.Height - 2);
                Icones.Desenhar(g, icone, c, Tema.S(19), cheio ? fundo : txt);
            }
            else
            {
                Color fundo;
                if (Primario && Enabled) { fundo = press ? Tema.AZUL_PRESS : hover ? Tema.AZUL_HOVER : Tema.AZUL; txt = Tema.TXT_SOBRE_AZUL; }
                else { fundo = !Enabled ? Tema.FundoPai(this) : press ? Tema.BOTAO_PRESS : hover ? Tema.BOTAO_HOVER : Tema.BOTAO; txt = Enabled ? Tema.TXT : Tema.DESAB; }
                bool sombra = Tema.Mac && Enabled;      // botões do macOS: sem relevo, só uma sombrinha embaixo
                if (sombra) Tema.Cartao(g, new RectangleF(0, 1, Width, Height - 1), Color.FromArgb(26, 0, 0, 0), Color.FromArgb(20, 0, 0, 0), Tema.RaioBotao);
                Tema.Cartao(g, new RectangleF(0, 0, Width, Height - (sombra ? 1 : 0)), fundo, Tema.Ubuntu || Primario && Enabled ? fundo : Enabled ? Tema.BOTAO_BORDA : Tema.BORDA, Tema.RaioBotao);
                Icones.Desenhar(g, icone, ri, Tema.S(20), txt);
            }
            if (!soIcone)
                TextRenderer.DrawText(g, nome, Font, new Rectangle(0, Tema.S(Tema.Metro ? 39 : 35), Width, Tema.S(18)), txt,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
        }

        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Cursor = Enabled ? Cursors.Hand : Cursors.Default; Invalidate(); }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; press = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { press = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { press = false; Invalidate(); base.OnMouseUp(e); }
        protected override void Dispose(bool disposing) { if (disposing) dica.Dispose(); base.Dispose(disposing); }
    }

    // ---------------------------------------------------------------- título de seção com ícone
    class TituloSecao : ControleDesenhado
    {
        readonly string icone;

        public TituloSecao(string texto, string icone)
        {
            Text = texto; this.icone = icone;
            Font = Tema.Fonte(11f, FontStyle.Bold, "Segoe UI Semibold");
            Height = Tema.S(26);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Tema.FundoPai(this));
            Icones.Desenhar(e.Graphics, icone, new RectangleF(0, 0, Tema.S(20), Height), Tema.S(20), Tema.AZUL);
            TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(Tema.S(28), 0, Width - Tema.S(28), Height), Tema.TXT,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        }
    }

    // ---------------------------------------------------------------- linha de estado, com ícone
    class LinhaEstado : ControleDesenhado
    {
        public LinhaEstado() { Font = Tema.Fonte(9f); }

        protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Tema.FundoPai(this));
            if (string.IsNullOrEmpty(Text)) return;
            Icones.Desenhar(e.Graphics, "info", new RectangleF(0, 0, Tema.S(17), Tema.S(18)), Tema.S(17), Tema.AZUL);
            TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(Tema.S(25), 0, Width - Tema.S(25), Height), Tema.TXT2,
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        }
    }

    // ---------------------------------------------------------------- área da pré-visualização antes da primeira digitalização
    class TelaVazia : ControleDesenhado
    {
        public TelaVazia() { Font = Tema.Fonte(11f); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Tema.PREV);
            float d = Tema.S(96), cy = Height / 2f - Tema.S(50);
            var r = new RectangleF((Width - d) / 2f, cy - d / 2, d, d);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var p = Tema.Arredondado(r, Tema.Metro ? 0 : d / 2 - 0.01f))
            using (var b = new SolidBrush(Tema.Metro ? Tema.AZUL : Tema.Misturar(Tema.PREV, Tema.AZUL, 0.12))) g.FillPath(b, p);
            Icones.Desenhar(g, "scanner", r, Tema.S(50), Tema.Metro ? Tema.TXT_SOBRE_AZUL : Tema.AZUL);
            TextRenderer.DrawText(g, Text, Font, new Rectangle(0, (int)(cy + d / 2) + Tema.S(16), Width, Tema.S(60)), Tema.TXT2,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.WordBreak);
        }
    }

    // ---------------------------------------------------------------- barra de progresso
    class BarraProgresso : ControleDesenhado
    {
        readonly Timer timer = new Timer { Interval = 16 };
        float pos;
        bool ativo;

        public BarraProgresso()
        {
            Height = Tema.S(4);
            timer.Tick += (s, e) => { pos += 0.012f; if (pos > 1.3f) pos = -0.3f; Invalidate(); };
        }

        public bool Ativo
        {
            get { return ativo; }
            set { ativo = value; pos = -0.3f; timer.Enabled = value; Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Tema.FundoPai(this));
            if (!ativo) return;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = RectangleF.Intersect(new RectangleF(pos * Width, 0, Width * 0.3f, Height), new RectangleF(0, 0, Width, Height));
            if (r.Width > 1)
                using (var p = Tema.Arredondado(r, Height / 2f - 0.01f))
                using (var b = new SolidBrush(Tema.AZUL)) g.FillPath(b, p);
        }

        protected override void Dispose(bool disposing) { if (disposing) timer.Dispose(); base.Dispose(disposing); }
    }

    // ---------------------------------------------------------------- interruptor (switch)
    class Interruptor : ControleDesenhado
    {
        bool ligado, hover;
        public event EventHandler Alterado;
        public string Icone, Subtitulo;         // com ícone vira uma linha inteira: ícone, nome, explicação e a chave à direita

        public Interruptor(string texto)
        {
            Text = texto;
            Cursor = Cursors.Hand;
            Font = Tema.Fonte(9.5f);
            Height = Tema.S(28);
            Width = Tema.S(56) + TextRenderer.MeasureText(texto, Font).Width;
        }

        public bool Ligado
        {
            get { return ligado; }
            set { if (value == ligado) return; ligado = value; Invalidate(); if (Alterado != null) Alterado(this, EventArgs.Empty); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Tema.FundoPai(this));
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding;
            float w = Tema.S(Tema.Metro ? 50 : Tema.Ubuntu ? 46 : Tema.Mac ? 38 : 40), h = Tema.S(Tema.Ubuntu ? 26 : Tema.Mac ? 22 : Tema.Metro ? 19 : 20);
            if (Icone != null)
            {
                bool gr = Tema.Grupos;
                int d = Tema.S(gr ? Tema.Mac ? 26 : 22 : 38), x = Tema.S(gr ? 48 : 62), y = (Height - Tema.S(41)) / 2;
                Tema.Chip(g, new RectangleF(Tema.S(!gr || Tema.Mac ? 12 : 14), (Height - d) / 2, d, d), Icone);
                float xc = Width - Tema.S(14) - w;
                int lt = (int)xc - x - Tema.S(8);
                TextRenderer.DrawText(g, Text, Tema.Fonte(gr ? 10f : 11f), new Rectangle(x, y, lt, Tema.S(23)), Tema.TXT, flags);
                TextRenderer.DrawText(g, Subtitulo, Tema.Fonte(gr ? 9f : 8.5f), new Rectangle(x, y + Tema.S(22), lt, Tema.S(18)), Tema.TXT2, flags);
                Chave(g, xc, (Height - h) / 2f, w, h);
                return;
            }
            Chave(g, 0.5f, (Height - h) / 2f, w, h);
            TextRenderer.DrawText(g, Text, Font, new Rectangle((int)w + Tema.S(12), 0, Width - (int)w - Tema.S(12), Height), Enabled ? Tema.TXT : Tema.DESAB, flags);
        }

        void Chave(Graphics g, float x, float y, float w, float h)
        {
            if (Tema.Metro)     // chave retangular do Windows 8
            {
                g.SmoothingMode = SmoothingMode.None;
                float t = Tema.S(2), bw = Tema.S(12);
                using (var pen = new Pen(Tema.BORDA, t)) g.DrawRectangle(pen, x + t / 2, y + t / 2, w - t, h - t);
                using (var b = new SolidBrush(ligado ? Tema.AZUL : Tema.TRILHO)) g.FillRectangle(b, x + 2 * t, y + 2 * t, w - 4 * t, h - 4 * t);
                using (var b = new SolidBrush(Tema.TXT)) g.FillRectangle(b, ligado ? x + w - bw : x, y, bw, h);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                return;
            }
            bool cheia = Tema.Ubuntu || Tema.Mac;       // bolinha branca grande sobre trilho cheio
            Color liga = Tema.Mac && Tema.Destaque == "tema" ? (Tema.Escuro ? Color.FromArgb(0x32, 0xd7, 0x4b) : Color.FromArgb(0x34, 0xc7, 0x59)) : Tema.AZUL;
            using (var p = Tema.Arredondado(new RectangleF(x, y, w, h), h / 2 - 0.01f))
            {
                using (var b = new SolidBrush(ligado ? (hover && !cheia ? Tema.AZUL_HOVER : liga) : cheia ? Tema.TRILHO : hover ? Tema.CARD_HOVER : Tema.ENTRADA)) g.FillPath(b, p);
                if (!ligado && !cheia) using (var pen = new Pen(Tema.TXT2, 1f)) g.DrawPath(pen, p);
            }
            float d = cheia ? h - Tema.S(4) : ligado ? Tema.S(12) : Tema.S(10);
            float cx = ligado ? x + w - h / 2 : x + h / 2, cy = y + h / 2;
            using (var b = new SolidBrush(cheia ? Color.White : ligado ? Tema.TXT_SOBRE_AZUL : Tema.TXT2)) g.FillEllipse(b, cx - d / 2, cy - d / 2, d, d);
        }

        protected override void OnClick(EventArgs e) { Ligado = !Ligado; base.OnClick(e); }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
    }

    // ---------------------------------------------------------------- escolha em segmentos (claro | escuro | do sistema)
    class Segmentos : ControleDesenhado
    {
        readonly string[] nomes, icones;
        int indice, sobre = -1;
        public event EventHandler Alterado;

        public Segmentos(string[] nomes, string[] icones)
        {
            this.nomes = nomes; this.icones = icones;
            Height = Tema.S(40);
            Cursor = Cursors.Hand;
            Font = Tema.Fonte(9.5f);
        }

        public int Indice { get { return indice; } set { if (value == indice) return; indice = value; Invalidate(); if (Alterado != null) Alterado(this, EventArgs.Empty); } }

        RectangleF Ret(int i)
        {
            float m = Tema.S(3), w = (Width - 2 * m) / nomes.Length;
            return new RectangleF(m + i * w, m, w, Height - 2 * m);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Tema.FundoPai(this));
            Tema.Cartao(g, new RectangleF(0, 0, Width, Height), Tema.CARD, Tema.CONTORNO, Tema.RaioBotao);
            for (int i = 0; i < nomes.Length; i++)
            {
                var r = Ret(i);
                bool sel = i == indice;
                if (sel || i == sobre)
                    using (var p = Tema.Arredondado(r, Tema.Metro ? 0 : Tema.S(Tema.RaioBotao - 2)))
                    using (var b = new SolidBrush(sel ? Tema.AZUL : Tema.CARD_HOVER)) g.FillPath(b, p);
                Color cor = sel ? Tema.TXT_SOBRE_AZUL : Tema.TXT;
                int tw = TextRenderer.MeasureText(nomes[i], Font, Size.Empty, TextFormatFlags.NoPadding).Width, gw = Tema.S(24);
                float x = r.X + Math.Max(Tema.S(6), (r.Width - tw - gw) / 2f);
                Icones.Desenhar(g, icones[i], new RectangleF(x, r.Y, Tema.S(17), r.Height), Tema.S(17), cor);
                TextRenderer.DrawText(g, nomes[i], Font, new Rectangle((int)x + gw, (int)r.Y, (int)(r.Right - x) - gw, (int)r.Height), cor,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            }
        }

        int Achar(Point p) { for (int i = 0; i < nomes.Length; i++) if (Ret(i).Contains(p)) return i; return -1; }
        protected override void OnMouseMove(MouseEventArgs e) { int i = Achar(e.Location); if (i != sobre) { sobre = i; Invalidate(); } base.OnMouseMove(e); }
        protected override void OnMouseLeave(EventArgs e) { sobre = -1; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseClick(MouseEventArgs e) { int i = Achar(e.Location); if (i >= 0) Indice = i; base.OnMouseClick(e); }
    }

    // ---------------------------------------------------------------- miniatura de um tema: uma janelinha no estilo dele
    class CartaoEstilo : ControleDesenhado
    {
        public readonly string Id;
        readonly string nome;
        bool selecionado, hover;

        public CartaoEstilo(string id, string nome) { Id = id; this.nome = nome; Cursor = Cursors.Hand; Font = Tema.Fonte(9f); }

        public bool Selecionado { get { return selecionado; } set { selecionado = value; Invalidate(); } }

        static Color C(int claro, int escuro) { return Color.FromArgb(255, Color.FromArgb(Tema.Escuro ? escuro : claro)); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Tema.FundoPai(this));
            Tema.Cartao(g, new RectangleF(0, 0, Width, Height), hover ? Tema.CARD_HOVER : Tema.CARD, selecionado ? Tema.AZUL : Tema.CONTORNO, Tema.RaioCartao);
            if (selecionado)
                using (var p = Tema.Arredondado(new RectangleF(1, 1, Width - 3, Height - 3), Tema.S(Tema.RaioCartao)))
                using (var pen = new Pen(Tema.AZUL, Tema.S(2))) g.DrawPath(pen, p);

            bool ub = Id == "ubuntu", me = Id == "metro", ma = Id == "macos";
            Color bg = ub ? C(0xebebeb, 0x393939) : me ? C(0xffffff, 0x1d1d1d) : ma ? C(0xe6e6e9, 0x2a2a2d) : C(0xf5f6f8, 0x1c1d20);
            Color barra = ub ? C(0xfefefe, 0x1d1d20) : me ? C(0x2d89ef, 0x2d89ef) : ma ? C(0xf6f6f7, 0x3c3c40) : bg;
            Color linha = ub ? C(0xffffff, 0x575757) : me ? C(0xbdbdbd, 0x6a6a6a) : ma ? C(0xffffff, 0x4c4c50) : C(0xdde1e7, 0x3c4046);
            Color cor = ub ? C(0xe95420, 0xe95420) : me ? C(0x2d89ef, 0x2d89ef) : ma ? C(0x007aff, 0x0a84ff) : C(0x005fb8, 0x4cc2ff);
            var r = new RectangleF(Tema.S(10), Tema.S(10), Width - Tema.S(20), Height - Tema.S(42));
            float raio = me ? 0 : Tema.S(5), hb = Tema.S(14);
            using (var p = Tema.Arredondado(r, raio))
            {
                using (var b = new SolidBrush(bg)) g.FillPath(b, p);
                var est = g.Save();
                g.SetClip(new RectangleF(r.X - 1, r.Y - 1, r.Width + 2, hb + 1));
                using (var b = new SolidBrush(barra)) g.FillPath(b, p);
                g.Restore(est);
                using (var pen = new Pen(C(0xb8bcc4, 0x5a5e66))) g.DrawPath(pen, p);
            }
            float d = Tema.S(6), by = r.Y + (hb - d) / 2;
            for (int i = 0; i < 3; i++)
            {
                if (ma)
                    using (var b = new SolidBrush(Color.FromArgb(255, Color.FromArgb(new[] { 0xff5f57, 0xfebc2e, 0x28c840 }[i])))) g.FillEllipse(b, r.X + Tema.S(6) + i * Tema.S(9), by, d, d);
                else if (ub)
                    using (var b = new SolidBrush(C(0xb4b4b4, 0x6b6b6b))) g.FillEllipse(b, r.Right - Tema.S(12) - i * Tema.S(9), by, d, d);
                else if (me)
                    using (var b = new SolidBrush(i == 0 ? Color.FromArgb(0xc7, 0x50, 0x50) : Color.White))
                        if (i == 0) g.FillRectangle(b, r.Right - Tema.S(17), r.Y, Tema.S(14), Tema.S(9)); else g.FillRectangle(b, r.Right - Tema.S(17) - i * Tema.S(10), r.Y + Tema.S(7), Tema.S(6), Tema.S(1));
                else
                    using (var b = new SolidBrush(C(0x8a8f98, 0xa9afb8))) g.FillRectangle(b, r.Right - Tema.S(12) - i * Tema.S(9), r.Y + hb / 2, Tema.S(5), Math.Max(1, Tema.S(1)));
            }
            float lw = r.Width * 0.44f, ly = r.Y + hb + Tema.S(5), lh = (r.Bottom - ly - Tema.S(4)) / 3f;
            for (int i = 0; i < 3; i++)
                using (var p = Tema.Arredondado(new RectangleF(r.X + Tema.S(6), ly + i * lh, lw, lh - Tema.S(3)), me ? 0 : Tema.S(2)))
                using (var b = new SolidBrush(i == 2 ? cor : linha)) g.FillPath(b, p);
            using (var b = new SolidBrush(Color.White)) g.FillRectangle(b, r.X + r.Width * 0.62f, ly, r.Width * 0.27f, r.Bottom - ly - Tema.S(7));
            using (var pen = new Pen(C(0xc4c8ce, 0x8a8f98))) g.DrawRectangle(pen, r.X + r.Width * 0.62f, ly, r.Width * 0.27f, r.Bottom - ly - Tema.S(7));

            TextRenderer.DrawText(g, nome, Font, new Rectangle(Tema.S(4), Height - Tema.S(28), Width - Tema.S(8), Tema.S(20)), selecionado ? Tema.AZUL : Tema.TXT,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
    }

    // ---------------------------------------------------------------- amostra de cor (paleta)
    class Amostra : ControleDesenhado
    {
        public Func<Color> Cor;
        public string Icone;            // "sistema" ou "pincel" (cor original do tema)
        bool selecionada, hover;
        readonly ToolTip dica = new ToolTip();

        public Amostra(string nome)
        {
            Size = new Size(Tema.S(36), Tema.S(36));
            Cursor = Cursors.Hand;
            dica.SetToolTip(this, nome);
        }

        public bool Selecionada { get { return selecionada; } set { selecionada = value; Invalidate(); } }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Tema.FundoPai(this));
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float m = Tema.S(5), d = Width - 2 * m;
            Color c = Cor();
            if (selecionada || hover)
                using (var p = Tema.Arredondado(new RectangleF(Tema.S(1), Tema.S(1), Width - Tema.S(3), Height - Tema.S(3)), Tema.Metro ? 0 : (Width - Tema.S(3)) / 2f - 0.01f))
                using (var pen = new Pen(selecionada ? Tema.TXT : Tema.TXT2, Tema.S(2))) g.DrawPath(pen, p);
            using (var p = Tema.Arredondado(new RectangleF(m, m, d, d), Tema.Metro ? 0 : d / 2 - 0.01f))
            using (var b = new SolidBrush(c)) g.FillPath(b, p);
            double lum = (0.299 * c.R + 0.587 * c.G + 0.114 * c.B) / 255.0;
            Icones.Desenhar(g, Icone ?? (selecionada ? "certo" : null), new RectangleF(0, 0, Width, Height), Tema.S(15), lum > 0.55 ? Color.Black : Color.White);
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void Dispose(bool disposing) { if (disposing) dica.Dispose(); base.Dispose(disposing); }
    }

    // ---------------------------------------------------------------- deslizador (slider)
    class Deslizador : ControleDesenhado
    {
        public string Titulo = "";
        public int Min = 0, Max = 100, Padrao = 0;
        public Func<int, string> Formato;
        public Func<int, int> Encaixe;
        public event EventHandler Alterado;
        int valor;
        bool arrastando, hover;

        public Deslizador() { Height = Tema.S(48); Cursor = Cursors.Hand; }

        public int Valor
        {
            get { return valor; }
            set
            {
                int v = Math.Max(Min, Math.Min(Max, value));
                if (v == valor) return;
                valor = v; Invalidate();
                if (Alterado != null) Alterado(this, EventArgs.Empty);
            }
        }

        public void DefinirSemEvento(int v) { valor = Math.Max(Min, Math.Min(Max, v)); Invalidate(); }

        int X0 { get { return Tema.S(9); } }
        int X1 { get { return Width - Tema.S(9); } }
        int YT { get { return Tema.S(33); } }
        float Pos(int v) { return X0 + (v - Min) * (X1 - X0) / (float)Math.Max(1, Max - Min); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Tema.FundoPai(this));
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color acento = Enabled ? Tema.AZUL : Tema.DESAB;

            TextRenderer.DrawText(g, Titulo, Tema.Fonte(9.5f), new Point(0, Tema.S(2)), Enabled ? Tema.TXT : Tema.DESAB, TextFormatFlags.NoPadding);
            string txt = Formato != null ? Formato(valor) : valor.ToString();
            var sz = TextRenderer.MeasureText(txt, Tema.Fonte(9.5f), Size.Empty, TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, txt, Tema.Fonte(9.5f), new Point(Width - sz.Width, Tema.S(2)),
                valor == Padrao || !Enabled ? Tema.TXT2 : Tema.AZUL, TextFormatFlags.NoPadding);

            float h = Tema.S(4);
            using (var p = Tema.Arredondado(new RectangleF(X0, YT - h / 2, X1 - X0, h), h / 2 - 0.01f))
            using (var b = new SolidBrush(Tema.TRILHO)) g.FillPath(b, p);

            float zero = (Min < 0 && Max > 0) ? Pos(0) : X0;
            float px = Pos(valor);
            float a = Math.Min(zero, px), w = Math.Abs(px - zero);
            if (w > 0.5f) using (var b = new SolidBrush(acento)) g.FillRectangle(b, a, YT - h / 2, w, h);

            if (Tema.Metro)     // polegar retangular do Windows 8
            {
                g.SmoothingMode = SmoothingMode.None;
                using (var b = new SolidBrush(Enabled ? Tema.TXT : Tema.DESAB)) g.FillRectangle(b, px - Tema.S(5), YT - Tema.S(9), Tema.S(10), Tema.S(18));
                return;
            }
            if (Tema.Mac || Tema.Ubuntu)
            {
                float rr = Tema.S(9);
                using (var b = new SolidBrush(Color.FromArgb(40, 0, 0, 0))) g.FillEllipse(b, px - rr, YT - rr + 1.5f, 2 * rr, 2 * rr);
                using (var b = new SolidBrush(Tema.POLEGAR)) g.FillEllipse(b, px - rr, YT - rr, 2 * rr, 2 * rr);
                using (var pen = new Pen(Tema.BOTAO_BORDA)) g.DrawEllipse(pen, px - rr, YT - rr, 2 * rr, 2 * rr);
                return;
            }
            float r = Tema.S(10);
            using (var b = new SolidBrush(Tema.POLEGAR)) g.FillEllipse(b, px - r, YT - r, 2 * r, 2 * r);
            using (var pen = new Pen(Tema.BOTAO_BORDA)) g.DrawEllipse(pen, px - r, YT - r, 2 * r, 2 * r);
            float ri = arrastando ? Tema.S(4) : hover ? Tema.S(7) : Tema.S(5);
            using (var b = new SolidBrush(acento)) g.FillEllipse(b, px - ri, YT - ri, 2 * ri, 2 * ri);
        }

        void Mover(int x)
        {
            int v = Min + (int)Math.Round((x - X0) / (double)(X1 - X0) * (Max - Min));
            v = Math.Max(Min, Math.Min(Max, v));
            if (Encaixe != null) v = Encaixe(v);
            Valor = v;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) { arrastando = true; Mover(e.X); Invalidate(); }
            base.OnMouseDown(e);
        }
        protected override void OnMouseMove(MouseEventArgs e) { if (arrastando) Mover(e.X); base.OnMouseMove(e); }
        protected override void OnMouseUp(MouseEventArgs e) { arrastando = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnMouseDoubleClick(MouseEventArgs e) { Valor = Padrao; base.OnMouseDoubleClick(e); }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }
    }

    // ---------------------------------------------------------------- editor de curvas
    class CurvaEditor : ControleDesenhado
    {
        readonly List<Point> pts = new List<Point> { new Point(0, 0), new Point(255, 255) };
        public int[] Histograma;
        public event EventHandler Alterado;
        int arrastando = -1;

        public CurvaEditor() { Cursor = Cursors.Cross; }

        int M { get { return Tema.S(8); } }
        RectangleF Area { get { return new RectangleF(M, M, Width - 2 * M, Height - 2 * M); } }

        PointF ParaTela(double x, double y)
        {
            var a = Area;
            return new PointF((float)(a.X + x / 255.0 * a.Width), (float)(a.Bottom - y / 255.0 * a.Height));
        }

        Point ParaCurva(int x, int y)
        {
            var a = Area;
            int cx = (int)Math.Round((x - a.X) / a.Width * 255), cy = (int)Math.Round((a.Bottom - y) / a.Height * 255);
            return new Point(Math.Max(0, Math.Min(255, cx)), Math.Max(0, Math.Min(255, cy)));
        }

        public bool Identidade { get { return pts.Count == 2 && pts[0] == new Point(0, 0) && pts[1] == new Point(255, 255); } }

        public void Repor(bool evento)
        {
            pts.Clear(); pts.Add(new Point(0, 0)); pts.Add(new Point(255, 255));
            Invalidate();
            if (evento && Alterado != null) Alterado(this, EventArgs.Empty);
        }

        public byte[] Lut()
        {
            int n = pts.Count;
            var x = new double[n]; var y = new double[n];
            for (int i = 0; i < n; i++) { x[i] = pts[i].X; y[i] = pts[i].Y; }
            var d = new double[n - 1]; var m = new double[n];
            for (int i = 0; i < n - 1; i++) d[i] = (y[i + 1] - y[i]) / (x[i + 1] - x[i]);
            m[0] = d[0]; m[n - 1] = d[n - 2];
            for (int i = 1; i < n - 1; i++) m[i] = d[i - 1] * d[i] <= 0 ? 0 : (d[i - 1] + d[i]) / 2;
            for (int i = 0; i < n - 1; i++)
            {
                if (d[i] == 0) { m[i] = 0; m[i + 1] = 0; continue; }
                double a = m[i] / d[i], b = m[i + 1] / d[i], s = a * a + b * b;
                if (s > 9) { double t = 3 / Math.Sqrt(s); m[i] = t * a * d[i]; m[i + 1] = t * b * d[i]; }
            }
            var lut = new byte[256];
            int seg = 0;
            for (int v = 0; v < 256; v++)
            {
                double r;
                if (v <= x[0]) r = y[0];
                else if (v >= x[n - 1]) r = y[n - 1];
                else
                {
                    while (v > x[seg + 1]) seg++;
                    double h = x[seg + 1] - x[seg], t = (v - x[seg]) / h, t2 = t * t, t3 = t2 * t;
                    r = (2 * t3 - 3 * t2 + 1) * y[seg] + (t3 - 2 * t2 + t) * h * m[seg]
                      + (-2 * t3 + 3 * t2) * y[seg + 1] + (t3 - t2) * h * m[seg + 1];
                }
                lut[v] = (byte)Math.Max(0, Math.Min(255, Math.Round(r)));
            }
            return lut;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Tema.FundoPai(this));
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var a = Area;
            using (var p = Tema.Arredondado(new RectangleF(0, 0, Width - 1, Height - 1), Tema.S(Tema.RaioBotao)))
            {
                using (var b = new SolidBrush(Tema.CURVA_BG)) g.FillPath(b, p);
                using (var pen = new Pen(Tema.CONTORNO)) g.DrawPath(pen, p);
            }

            if (Histograma != null)
            {
                double max = 0;
                for (int i = 0; i < 256; i++) max = Math.Max(max, Math.Sqrt(Histograma[i]));
                if (max > 0)
                    using (var b = new SolidBrush(Tema.CURVA_HIST))
                        for (int i = 0; i < 256; i++)
                        {
                            float hh = (float)(Math.Sqrt(Histograma[i]) / max * a.Height);
                            g.FillRectangle(b, a.X + i / 256f * a.Width, a.Bottom - hh, a.Width / 256f + 0.6f, hh);
                        }
            }

            using (var pen = new Pen(Tema.CURVA_GRADE))
                for (int i = 1; i < 4; i++)
                {
                    g.DrawLine(pen, a.X + a.Width * i / 4, a.Y, a.X + a.Width * i / 4, a.Bottom);
                    g.DrawLine(pen, a.X, a.Y + a.Height * i / 4, a.Right, a.Y + a.Height * i / 4);
                }
            using (var pen = new Pen(Tema.TRILHO) { DashStyle = DashStyle.Dash })
                g.DrawLine(pen, ParaTela(0, 0), ParaTela(255, 255));

            var lut = Lut();
            var linha = new PointF[256];
            for (int i = 0; i < 256; i++) linha[i] = ParaTela(i, lut[i]);
            using (var pen = new Pen(Tema.AZUL, Math.Max(1.5f, Tema.Escala * 2))) g.DrawLines(pen, linha);

            float r = Tema.S(5);
            foreach (var p in pts)
            {
                var c = ParaTela(p.X, p.Y);
                using (var b = new SolidBrush(Tema.CARD)) g.FillEllipse(b, c.X - r, c.Y - r, 2 * r, 2 * r);
                using (var pen = new Pen(Tema.AZUL, 2f)) g.DrawEllipse(pen, c.X - r, c.Y - r, 2 * r, 2 * r);
            }
        }

        int Achar(Point m)
        {
            int melhor = -1; double dmin = Tema.S(10);
            for (int i = 0; i < pts.Count; i++)
            {
                var c = ParaTela(pts[i].X, pts[i].Y);
                double d = Math.Sqrt((c.X - m.X) * (c.X - m.X) + (c.Y - m.Y) * (c.Y - m.Y));
                if (d < dmin) { dmin = d; melhor = i; }
            }
            return melhor;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            int i = Achar(e.Location);
            if (e.Button == MouseButtons.Right)
            {
                if (i > 0 && i < pts.Count - 1) { pts.RemoveAt(i); Invalidate(); if (Alterado != null) Alterado(this, EventArgs.Empty); }
                return;
            }
            if (e.Button != MouseButtons.Left) return;
            if (i < 0)
            {
                var c = ParaCurva(e.X, e.Y);
                if (c.X <= 0 || c.X >= 255 || pts.Exists(p => p.X == c.X)) return;
                pts.Add(c);
                pts.Sort((p1, p2) => p1.X.CompareTo(p2.X));
                i = pts.IndexOf(c);
                Invalidate();
                if (Alterado != null) Alterado(this, EventArgs.Empty);
            }
            arrastando = i;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (arrastando < 0) { Cursor = Achar(e.Location) >= 0 ? Cursors.Hand : Cursors.Cross; return; }
            var c = ParaCurva(e.X, e.Y);
            int i = arrastando;
            if (i == 0) c.X = 0;
            else if (i == pts.Count - 1) c.X = 255;
            else c.X = Math.Max(pts[i - 1].X + 1, Math.Min(pts[i + 1].X - 1, c.X));
            if (pts[i] == c) return;
            pts[i] = c;
            Invalidate();
            if (Alterado != null) Alterado(this, EventArgs.Empty);
        }

        protected override void OnMouseUp(MouseEventArgs e) { arrastando = -1; }
    }

    // ---------------------------------------------------------------- faixa de páginas do PDF
    class FaixaPaginas : ControleDesenhado
    {
        public Documento Doc;
        public event Action<int> PaginaEscolhida;
        public event Action<int> PaginaExcluir;
        public event Action<int> PaginaDuplicar;
        public event Action<int, Point> PaginaMenu;     // botão direito numa página
        public event EventHandler Adicionar;

        readonly ToolTip dica = new ToolTip();
        string textoDica;
        int desl, sobre = -2;           // sobre: -1 = botão "+", >= 0 = página
        static int S(int v) { return Tema.S(v); }

        public FaixaPaginas()
        {
            Height = S(136);
            Cursor = Cursors.Default;
        }

        int LargItem { get { return S(72); } }
        int AltItem { get { return S(92); } }
        int Espaco { get { return S(18); } }

        Rectangle Retangulo(int i)   // i == número de páginas: botão "+"
        {
            return new Rectangle(S(10) + i * (LargItem + Espaco) - desl, S(14), LargItem, AltItem);
        }

        Rectangle BotaoX(Rectangle r)
        {
            int d = S(24);
            return new Rectangle(r.Right - d + S(8), r.Top - S(8), d, d);      // metade para fora do canto
        }

        Rectangle BotaoDup(Rectangle r)
        {
            int d = S(24);
            return new Rectangle(r.Left - S(8), r.Top - S(8), d, d);
        }

        int Total { get { return Doc == null ? 0 : Doc.Paginas.Count; } }

        int LarguraTotal { get { return S(14) + (Total + 1) * (LargItem + Espaco); } }

        void Limitar()
        {
            int max = Math.Max(0, LarguraTotal - Width);
            desl = Math.Max(0, Math.Min(max, desl));
        }

        public void GarantirVisivel(int i)
        {
            var r = Retangulo(i);
            if (r.Left < 0) desl += r.Left - S(8);
            else if (r.Right > Width) desl += r.Right - Width + S(8);
            Limitar();
            Invalidate();
        }

        public void Atualizar() { Limitar(); Invalidate(); }

        int Acertar(Point pt, out bool noX, out bool noDup)
        {
            noX = noDup = false;
            for (int i = 0; i < Total; i++)      // primeiro os botões, que ficam por cima e saem um pouco da miniatura
            {
                if (i != Doc.Indice && i != sobre) continue;
                var r = Retangulo(i);
                if (Total > 1 && BotaoX(r).Contains(pt)) { noX = true; return i; }
                if (BotaoDup(r).Contains(pt)) { noDup = true; return i; }
            }
            for (int i = 0; i <= Total; i++)
                if (Retangulo(i).Contains(pt)) return i == Total ? -1 : i;
            return -2;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Tema.FundoPai(this));
            if (Doc == null) return;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBilinear;
            var fonte = Tema.Fonte(9f);
            for (int i = 0; i <= Total; i++)
            {
                var r = Retangulo(i);
                if (r.Right < 0 || r.Left > Width) continue;
                if (i == Total)
                {
                    using (var p = Tema.Arredondado(new RectangleF(r.X, r.Y, r.Width - 1, r.Height - 1), S(Math.Min(8, Tema.RaioCartao))))
                    {
                        using (var b = new SolidBrush(sobre == -1 ? Tema.CARD_HOVER : Tema.CARD)) g.FillPath(b, p);
                        using (var pen = new Pen(Tema.BOTAO_BORDA) { DashStyle = DashStyle.Dash }) g.DrawPath(pen, p);
                    }
                    Icones.Desenhar(g, "mais", r, S(26), sobre == -1 ? Tema.AZUL : Tema.TXT2);
                    continue;
                }
                bool sel = i == Doc.Indice;
                using (var p = Tema.Arredondado(new RectangleF(r.X, r.Y, r.Width - 1, r.Height - 1), S(Math.Min(8, Tema.RaioCartao))))
                {
                    using (var b = new SolidBrush(Tema.CARD)) g.FillPath(b, p);
                    var mini = Doc.Paginas[i].Mini;
                    if (mini != null)
                    {
                        var area = Rectangle.Inflate(r, -S(5), -S(5));
                        double esc = Math.Min(area.Width / (double)mini.Width, area.Height / (double)mini.Height);
                        int w = Math.Max(1, (int)(mini.Width * esc)), h = Math.Max(1, (int)(mini.Height * esc));
                        var d = new Rectangle(area.X + (area.Width - w) / 2, area.Y + (area.Height - h) / 2, w, h);
                        g.DrawImage(mini, d);
                        using (var pen = new Pen(Tema.BOTAO_BORDA)) g.DrawRectangle(pen, d);
                    }
                    using (var pen = new Pen(sel ? Tema.AZUL : Tema.BOTAO_BORDA, sel ? 2.5f : 1f)) g.DrawPath(pen, p);
                }
                TextRenderer.DrawText(g, (i + 1).ToString(), fonte, new Rectangle(r.X, r.Bottom + S(2), r.Width, S(20)),
                    sel ? Tema.ACENTO_TXT : Tema.TXT2, TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.NoPadding);
            }
            for (int i = 0; i < Total; i++)
            {
                if (i != Doc.Indice && i != sobre) continue;
                var r = Retangulo(i);
                var bd = BotaoDup(r);
                Bolinha(g, bd, Tema.AZUL);
                Icones.Desenhar(g, "duplicar", bd, S(15), Tema.TXT_SOBRE_AZUL);
                if (Total > 1)
                {
                    var x = BotaoX(r);
                    Bolinha(g, x, Color.FromArgb(43, 45, 49));
                    using (var pen = new Pen(Color.White, Math.Max(1.6f, Tema.Escala * 1.5f)))
                    {
                        int m = S(8);
                        g.DrawLine(pen, x.Left + m, x.Top + m, x.Right - m, x.Bottom - m);
                        g.DrawLine(pen, x.Right - m, x.Top + m, x.Left + m, x.Bottom - m);
                    }
                }
            }
        }

        /// Fundo dos botões da miniatura: redondo, ou quadrado no Windows 8
        static void Bolinha(Graphics g, Rectangle r, Color cor)
        {
            if (Tema.Metro) { using (var b = new SolidBrush(cor)) g.FillRectangle(b, r); return; }
            using (var b = new SolidBrush(Color.FromArgb(50, 0, 0, 0))) g.FillEllipse(b, r.X - 1, r.Y, r.Width + 2, r.Height + 2);
            using (var b = new SolidBrush(cor)) g.FillEllipse(b, r);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            bool x, dup; int i = Acertar(e.Location, out x, out dup);
            if (i != sobre) { sobre = i; Invalidate(); }
            Cursor = i == -2 ? Cursors.Default : Cursors.Hand;
            string texto = dup ? L.T("Duplicar página") + " (Ctrl+D)" : x ? L.T("Excluir página") : null;
            if (texto != textoDica) { textoDica = texto; dica.SetToolTip(this, texto); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e) { sobre = -2; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            bool noX, noDup; int i = Acertar(e.Location, out noX, out noDup);
            if (e.Button == MouseButtons.Right && i >= 0 && PaginaMenu != null) { PaginaMenu(i, e.Location); return; }
            if (e.Button != MouseButtons.Left) return;
            if (i == -1) { if (Adicionar != null) Adicionar(this, EventArgs.Empty); }
            else if (i >= 0 && noX) { if (PaginaExcluir != null) PaginaExcluir(i); }
            else if (i >= 0 && noDup) { if (PaginaDuplicar != null) PaginaDuplicar(i); }
            else if (i >= 0 && i != Doc.Indice) { if (PaginaEscolhida != null) PaginaEscolhida(i); }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            desl -= Math.Sign(e.Delta) * (LargItem + Espaco);
            Limitar();
            Invalidate();
            base.OnMouseWheel(e);
        }

        protected override void OnResize(EventArgs e) { base.OnResize(e); Limitar(); }
        protected override void Dispose(bool disposing) { if (disposing) dica.Dispose(); base.Dispose(disposing); }
    }

    // ---------------------------------------------------------------- pré-visualização com a borda em degradê girando (otimização em andamento)
    class PreviaImagem : PictureBox
    {
        readonly Timer relogio = new Timer { Interval = 30 };
        double fase;
        bool animando;

        public PreviaImagem()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            relogio.Tick += (s, e) => { fase = (fase + 0.012) % 1.0; Invalidate(); };
        }

        public bool Animando
        {
            get { return animando; }
            set
            {
                if (value == animando) return;
                animando = value;
                if (value) relogio.Start(); else relogio.Stop();
                Invalidate();
            }
        }

        static readonly Color[] Paleta =
        {
            Color.FromArgb(76, 194, 255), Color.FromArgb(139, 92, 246), Color.FromArgb(244, 90, 170), Color.FromArgb(255, 176, 64), Color.FromArgb(76, 194, 255)
        };

        static Color Gradiente(double t)
        {
            t = t - Math.Floor(t);
            double p = t * (Paleta.Length - 1);
            int i = Math.Min(Paleta.Length - 2, (int)p);
            double f = p - i;
            Color a = Paleta[i], b = Paleta[i + 1];
            return Color.FromArgb((int)(a.R + (b.R - a.R) * f), (int)(a.G + (b.G - a.G) * f), (int)(a.B + (b.B - a.B) * f));
        }

        // Folha já reduzida para o tamanho da tela: a animação e a sombra não precisam refazer a conta a cada quadro
        Bitmap pronta;
        Image origem;

        Bitmap Folha(Size t)
        {
            if (pronta != null && ReferenceEquals(origem, Image) && pronta.Size == t) return pronta;
            SoltarFolha();
            var b = new Bitmap(t.Width, t.Height, System.Drawing.Imaging.PixelFormat.Format24bppRgb);
            using (var g = Graphics.FromImage(b))
            using (var a = new System.Drawing.Imaging.ImageAttributes())
            {
                a.SetWrapMode(WrapMode.TileFlipXY);
                g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(Image, new Rectangle(0, 0, t.Width, t.Height), 0, 0, Image.Width, Image.Height, GraphicsUnit.Pixel, a);
            }
            pronta = b; origem = Image;
            return b;
        }

        void SoltarFolha() { if (pronta != null) pronta.Dispose(); pronta = null; origem = null; }

        /// Retângulo em que a imagem aparece, com uma folga para a sombra
        Rectangle AreaImagem()
        {
            if (Image == null) return ClientRectangle;
            int f = Tema.S(14);
            double r = Math.Min(Math.Max(1, ClientSize.Width - 2 * f) / (double)Image.Width, Math.Max(1, ClientSize.Height - 2 * f) / (double)Image.Height);
            int w = Math.Max(1, (int)(Image.Width * r)), h = Math.Max(1, (int)(Image.Height * r));
            return new Rectangle((ClientSize.Width - w) / 2, (ClientSize.Height - h) / 2, w, h);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Image == null) { SoltarFolha(); return; }
            var g = e.Graphics;
            Rectangle ri = AreaImagem();
            Tema.Sombra(g, ri, 12, Tema.Escuro ? 96 : 40);
            g.DrawImageUnscaled(Folha(ri.Size), ri.Location);
            if (!animando) return;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float grossura = Tema.S(12);
            var r = new RectangleF(ri.X + grossura / 2f, ri.Y + grossura / 2f, ri.Width - grossura, ri.Height - grossura);
            if (r.Width < 10 || r.Height < 10) return;
            // percurso do retângulo em 240 trechos; a "cabeça" do degradê gira e a cauda vai sumindo
            int N = 360;
            double per = 2 * (r.Width + r.Height);
            Func<double, PointF> Ponto = d =>
            {
                d = d % per; if (d < 0) d += per;
                if (d < r.Width) return new PointF((float)(r.Left + d), r.Top);
                d -= r.Width; if (d < r.Height) return new PointF(r.Right, (float)(r.Top + d));
                d -= r.Height; if (d < r.Width) return new PointF((float)(r.Right - d), r.Bottom);
                d -= r.Width; return new PointF(r.Left, (float)(r.Bottom - d));
            };
            Color fundo = BackColor;
            for (int i = 0; i < N; i++)
            {
                double t0 = (double)i / N;
                double cauda = 1.0 - ((t0 - fase) % 1.0 + 1.0) % 1.0;           // 1 na cabeça, 0 no fim da cauda
                double k = 0.30 + 0.70 * Math.Pow(cauda, 1.6);                   // opaco: a cauda se mistura com o fundo
                Color c = Gradiente(t0 + fase);
                Color cor = Color.FromArgb((int)(fundo.R + (c.R - fundo.R) * k), (int)(fundo.G + (c.G - fundo.G) * k), (int)(fundo.B + (c.B - fundo.B) * k));
                using (var pen = new Pen(cor, grossura) { StartCap = LineCap.Flat, EndCap = LineCap.Flat })
                    g.DrawLine(pen, Ponto(t0 * per), Ponto((t0 + 1.6 / N) * per));
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { relogio.Dispose(); SoltarFolha(); }
            base.Dispose(disposing);
        }
    }
}
