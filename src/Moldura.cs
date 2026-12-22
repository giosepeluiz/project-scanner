// Janela com barra de título integrada (como o Chrome), mantendo encaixe (snap), sombra e animações do Windows
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Digitalizar
{
    class FormaModerna : Form
    {
        const int WM_NCCALCSIZE = 0x83, WM_NCHITTEST = 0x84, WM_NCMOUSEMOVE = 0xA0, WM_NCLBUTTONDOWN = 0xA1,
                  WM_NCLBUTTONUP = 0xA2, WM_NCLBUTTONDBLCLK = 0xA3, WM_NCMOUSELEAVE = 0x2A2;
        const int HTCLIENT = 1, HTCAPTION = 2, HTMAXBUTTON = 9, HTTOP = 12, HTTOPLEFT = 13, HTTOPRIGHT = 14;

        [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
        [StructLayout(LayoutKind.Sequential)] struct NCCALCSIZE_PARAMS { public RECT r0, r1, r2; public IntPtr pos; }
        [StructLayout(LayoutKind.Sequential)] struct TRACKMOUSEEVENT { public int cbSize; public int dwFlags; public IntPtr hwnd; public int dwHoverTime; }

        [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h);
        [DllImport("user32.dll")] static extern int GetSystemMetrics(int i);
        [DllImport("user32.dll")] static extern bool TrackMouseEvent(ref TRACKMOUSEEVENT e);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr a, int x, int y, int cx, int cy, uint f);

        public BarraTitulo Barra;
        static readonly bool Win = Environment.OSVersion.Platform == PlatformID.Win32NT;
        bool pressMax;

        public FormaModerna()
        {
            FormBorderStyle = FormBorderStyle.Sizable;
            BackColor = Tema.BG;
            ForeColor = Tema.TXT;
            Font = Tema.Fonte(10f);
            if (Tema.Icone != null) Icon = Tema.Icone;
            Barra = new BarraTitulo(this) { Dock = DockStyle.Top };
            Contornar();
        }

        /// Adiciona a barra por último, para ela ficar no topo de tudo (docking)
        protected void FinalizarBarra()
        {
            Controls.Add(Barra);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Tema.Janela(this);
            if (Win) SetWindowPos(Handle, IntPtr.Zero, 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0004 | 0x0020 | 0x0200); // FRAMECHANGED
        }

        protected override void OnShown(EventArgs e) { base.OnShown(e); Tema.BarrasRolagem(this); }     // os painéis só têm handle agora
        protected override void OnActivated(EventArgs e) { base.OnActivated(e); Barra.Ativa = true; }
        protected override void OnDeactivate(EventArgs e) { base.OnDeactivate(e); Barra.Ativa = false; }
        protected override void OnResize(EventArgs e) { base.OnResize(e); if (Barra != null) { Contornar(); Barra.Invalidate(); } }

        public virtual void TemaMudou() { Contornar(); Barra.TemaMudou(); }

        /// No Windows 8 a janela tem uma moldura grossa na cor de destaque
        void Contornar()
        {
            int m = Win && Tema.Metro && WindowState != FormWindowState.Maximized ? Tema.S(2) : 0;
            if (Padding.Left != m) { Padding = new Padding(m, 0, m, m); Invalidate(); }
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if (Win && Tema.Metro) e.Graphics.Clear(Tema.AZUL);
            else base.OnPaintBackground(e);
        }

        int FrameY() { return GetSystemMetrics(33) + GetSystemMetrics(92); }

        protected override void WndProc(ref Message m)
        {
            if (!Win) { base.WndProc(ref m); return; }
            switch (m.Msg)
            {
                case WM_NCCALCSIZE:
                    if (m.WParam != IntPtr.Zero)
                    {
                        var p = (NCCALCSIZE_PARAMS)Marshal.PtrToStructure(m.LParam, typeof(NCCALCSIZE_PARAMS));
                        int topo = p.r0.T;
                        base.WndProc(ref m);
                        p = (NCCALCSIZE_PARAMS)Marshal.PtrToStructure(m.LParam, typeof(NCCALCSIZE_PARAMS));
                        p.r0.T = topo + (IsZoomed(Handle) ? FrameY() : 0);
                        Marshal.StructureToPtr(p, m.LParam, false);
                        m.Result = IntPtr.Zero;
                        return;
                    }
                    break;

                case WM_NCHITTEST:
                    base.WndProc(ref m);
                    if ((int)m.Result == HTCLIENT)
                    {
                        var pt = PointToClient(new Point((short)((long)m.LParam & 0xffff), (short)(((long)m.LParam >> 16) & 0xffff)));
                        bool max = WindowState == FormWindowState.Maximized;
                        int borda = Tema.S(5);
                        if (!max && pt.Y < borda && FormBorderStyle == FormBorderStyle.Sizable)
                            m.Result = (IntPtr)(pt.X < Tema.S(14) ? HTTOPLEFT : pt.X > ClientSize.Width - Tema.S(14) ? HTTOPRIGHT : HTTOP);
                        else if (pt.Y < Barra.Height)
                            m.Result = (IntPtr)(Barra.RetMax.Contains(pt) ? HTMAXBUTTON : HTCAPTION);
                    }
                    return;

                case WM_NCMOUSEMOVE:
                    Barra.HoverMax = (int)m.WParam == HTMAXBUTTON;
                    var t = new TRACKMOUSEEVENT { cbSize = Marshal.SizeOf(typeof(TRACKMOUSEEVENT)), dwFlags = 0x02 | 0x10, hwnd = Handle };
                    TrackMouseEvent(ref t);
                    break;

                case WM_NCMOUSELEAVE:
                    Barra.HoverMax = false; pressMax = false; Barra.PressMax = false;
                    break;

                case WM_NCLBUTTONDOWN:
                case WM_NCLBUTTONDBLCLK:
                    if ((int)m.WParam == HTMAXBUTTON) { pressMax = true; Barra.PressMax = true; m.Result = IntPtr.Zero; return; }
                    break;

                case WM_NCLBUTTONUP:
                    if ((int)m.WParam == HTMAXBUTTON)
                    {
                        if (pressMax) AlternarMaximizar();
                        pressMax = false; Barra.PressMax = false;
                        m.Result = IntPtr.Zero;
                        return;
                    }
                    break;
            }
            base.WndProc(ref m);
        }

        public void AlternarMaximizar()
        {
            if (!MaximizeBox) return;
            WindowState = WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized;
        }
    }

    // ---------------------------------------------------------------- barra de título
    class BarraTitulo : Control
    {
        const int HTTRANSPARENT = -1;
        readonly FormaModerna janela;
        public string Titulo = "";
        public int InicioTitulo;                // margem à esquerda (ex.: botão de menu)
        bool ativa = true, hoverMax, pressMax;
        int hover = -1, press = -1;             // 0 = minimizar, 2 = fechar

        public BarraTitulo(FormaModerna f)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            janela = f;
            InicioTitulo = Tema.S(14);
            BackColor = Tema.BARRA;
            Height = Tema.S(Tema.AltBarra);
        }

        /// Controle (botão de menu) que fica no começo da barra
        public Control Inicio;

        /// Painel lateral da janela principal: no Ubuntu e no macOS ele sobe até o topo e divide a barra em duas
        public Control Lateral;
        int Divisa { get { return Tema.Grupos && Lateral != null && Lateral.Width > Tema.S(200) ? Lateral.Width : 0; } }

        /// Cor da barra na posição x
        public Color FundoEm(int x)
        {
            if (x < Divisa) return Tema.LATERAL;
            return Tema.Ubuntu && Lateral == null ? Tema.BG : Tema.BARRA;
        }

        public void TemaMudou()
        {
            BackColor = Tema.BARRA;
            Height = Tema.S(Tema.AltBarra);
            Arrumar();
            Invalidate(true);
        }

        /// Posiciona o menu e os botões da direita conforme o estilo
        public void Arrumar()
        {
            if (Inicio != null)
            {
                Inicio.Left = LarguraEsquerda + Tema.S(6);
                Inicio.Top = (Height - Inicio.Height) / 2;
                InicioTitulo = Inicio.Right + Tema.S(8);
            }
            for (int i = 0; i < direita.Count; i++)
            {
                var c = direita[i];
                c.Left = Width - LarguraBotoes - (i + 1) * (c.Width + Tema.S(2)) - Tema.S(4);
                c.Top = (Height - c.Height) / 2;
            }
        }

        readonly System.Collections.Generic.List<Control> direita = new System.Collections.Generic.List<Control>();
        protected override void OnResize(EventArgs e) { base.OnResize(e); Arrumar(); }

        public bool Ativa { set { ativa = value; Invalidate(); } }
        public bool HoverMax { set { if (hoverMax != value) { hoverMax = value; Invalidate(); } } }
        public bool PressMax { set { if (pressMax != value) { pressMax = value; Invalidate(); } } }

        int LB { get { return Tema.S(Tema.Ubuntu ? 36 : 46); } }
        int NBotoes { get { return !Config.Windows ? 0 : janela.MaximizeBox ? 3 : (janela.MinimizeBox ? 2 : 1); } }
        /// Espaço dos botões da janela à direita (no estilo macOS eles ficam à esquerda)
        public int LarguraBotoes { get { return Tema.Mac ? 0 : LB * NBotoes + (Tema.Ubuntu && NBotoes > 0 ? Tema.S(6) : 0); } }
        int LarguraEsquerda { get { return Tema.Mac && Config.Windows ? Tema.S(78) : 0; } }

        Rectangle Ret(int i)   // i: 0 min, 1 max, 2 fechar
        {
            if (!Config.Windows) return Rectangle.Empty;   // no Linux a janela usa a decoração do sistema
            if (Tema.Mac)                                  // semáforo: fechar, minimizar, ampliar
            {
                int k = i == 2 ? 0 : i == 0 ? 1 : 2;
                if (i == 0 && !janela.MinimizeBox || i == 1 && !janela.MaximizeBox) return Rectangle.Empty;
                return new Rectangle(Tema.S(14) + k * Tema.S(20), (Height - Tema.S(20)) / 2, Tema.S(20), Tema.S(20));
            }
            int x = Width - (Tema.Ubuntu ? Tema.S(6) : 0);
            if (i == 2) return new Rectangle(x - LB, 0, LB, Height);
            if (i == 1) return janela.MaximizeBox ? new Rectangle(x - 2 * LB, 0, LB, Height) : Rectangle.Empty;
            if (!janela.MinimizeBox) return Rectangle.Empty;
            return new Rectangle(x - (janela.MaximizeBox ? 3 : 2) * LB, 0, LB, Height);
        }

        public Rectangle RetMax { get { return Ret(1); } }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x84) // WM_NCHITTEST
            {
                var pt = PointToClient(new Point((short)((long)m.LParam & 0xffff), (short)(((long)m.LParam >> 16) & 0xffff)));
                bool sobreBotao = Ret(0).Contains(pt) || Ret(2).Contains(pt);
                if (!sobreBotao || pt.Y < Tema.S(5) && janela.WindowState != FormWindowState.Maximized)
                {
                    m.Result = (IntPtr)HTTRANSPARENT;
                    return;
                }
            }
            base.WndProc(ref m);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(FundoEm(Width));
            int div = Divisa;
            if (div > 0)
            {
                using (var b = new SolidBrush(Tema.LATERAL)) g.FillRectangle(b, 0, 0, div, Height);
                using (var pen = new Pen(Tema.BORDA)) g.DrawLine(pen, div, 0, div, Height);
            }
            Color txt = ativa ? Tema.BARRA_TXT : Tema.Misturar(Tema.BARRA_TXT, FundoEm(Width), 0.45);
            if (Tema.Mac) using (var pen = new Pen(Tema.BORDA)) g.DrawLine(pen, div, Height - 1, Width, Height - 1);

            if (!Config.Windows) return;   // título e botões já aparecem na decoração do sistema
            var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding;
            if (Tema.Mac && div > 0)            // como no Captura de Imagem: título em negrito, à esquerda, sobre o conteúdo
                TextRenderer.DrawText(g, Titulo, Tema.Fonte(11f, FontStyle.Bold, "Segoe UI Semibold"), new Rectangle(div + Tema.S(20), 0, Width - div - Tema.S(80), Height), txt, flags | TextFormatFlags.Left);
            else if (Tema.Ubuntu && div > 0)    // como no Arquivos do Ubuntu: título centralizado sobre o painel
                TextRenderer.DrawText(g, Titulo, Tema.Fonte(10.5f, FontStyle.Bold, "Segoe UI Semibold"), new Rectangle(InicioTitulo, 0, div - 2 * InicioTitulo, Height), txt, flags | TextFormatFlags.HorizontalCenter);
            else if (Tema.Ubuntu || Tema.Metro || Tema.Mac)
            {
                var fonte = Tema.Metro ? Tema.Fonte(12f) : Tema.Fonte(10.5f, FontStyle.Bold, "Segoe UI Semibold");
                int lado = Math.Max(InicioTitulo, LarguraBotoes + direita.Count * Tema.S(44)) + Tema.S(6);
                lado = Math.Max(lado, LarguraEsquerda);
                var area = new Rectangle(lado, 0, Width - 2 * lado, Height);
                if (Tema.Metro)
                {
                    int w = Tema.S(18), tw = Math.Min(area.Width - w - Tema.S(8), TextRenderer.MeasureText(Titulo, fonte, Size.Empty, TextFormatFlags.SingleLine | TextFormatFlags.NoPadding).Width);
                    int x = area.X + (area.Width - tw - w - Tema.S(8)) / 2;
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(Tema.IconeBmp(w), x, (Height - w) / 2, w, w);
                    area = new Rectangle(x + w + Tema.S(8), 0, tw + Tema.S(4), Height);
                }
                TextRenderer.DrawText(g, Titulo, fonte, area, txt, flags | (Tema.Metro ? TextFormatFlags.Left : TextFormatFlags.HorizontalCenter));
            }
            else
            {
                int x = InicioTitulo;
                int w = Tema.S(16);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(Tema.IconeBmp(w), x, (Height - w) / 2, w, w);
                x += w + Tema.S(12);
                TextRenderer.DrawText(g, Titulo, Tema.Fonte(9f), new Rectangle(x, 0, Width - x - LarguraBotoes, Height), txt, flags | TextFormatFlags.Left);
            }

            // botões da janela
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (Tema.Mac) { Semaforo(g); return; }
            for (int i = 0; i < 3; i++)
            {
                var r = Ret(i);
                if (r.IsEmpty) continue;
                bool h = i == 1 ? hoverMax : hover == i;
                bool p = i == 1 ? pressMax : press == i;
                Color cor = txt;
                if (Tema.Ubuntu)
                {
                    float d = Tema.S(24);
                    using (var br = new SolidBrush(Tema.Misturar(FundoEm(Width), Tema.TXT, p ? 0.24 : h ? 0.15 : 0.08)))
                        g.FillEllipse(br, r.X + (r.Width - d) / 2f, (Height - d) / 2f, d, d);
                }
                else if (i == 2 && (h || p || Tema.Metro))
                {
                    // no Windows 8 o botão de fechar é sempre vermelho
                    Color f = Tema.Metro ? (p ? Color.FromArgb(0x99, 0x3d, 0x3d) : h ? Color.FromArgb(0xe0, 0x43, 0x43) : Color.FromArgb(0xc7, 0x50, 0x50))
                                         : p ? Color.FromArgb(0xc8, 0x3b, 0x2e) : Color.FromArgb(0xc4, 0x2b, 0x1c);
                    var rf = Tema.Metro ? new Rectangle(r.X, 0, r.Width - Tema.S(4), Tema.S(24)) : r;
                    using (var br = new SolidBrush(f)) g.FillRectangle(br, rf);
                    r = rf; cor = Color.White;
                }
                else if (h || p)
                    using (var br = new SolidBrush(Tema.Misturar(BackColor, Tema.BARRA_TXT, p ? 0.20 : 0.11))) g.FillRectangle(br, Tema.Metro ? new Rectangle(r.X, 0, r.Width, Tema.S(24)) : r);
                if (Tema.Metro) r = new Rectangle(r.X, 0, r.Width, Tema.S(24));
                Simbolo(g, i, r, cor, Tema.S(5));
            }
        }

        /// Traço, quadrado ou X dos botões da janela
        void Simbolo(Graphics g, int i, RectangleF r, Color cor, float m)
        {
            float cx = (float)Math.Floor(r.X + r.Width / 2f), cy = (float)Math.Floor(r.Y + r.Height / 2f);
            using (var pen = new Pen(cor, Math.Max(1f, Tema.Escala * (Tema.Metro ? 1.6f : 1.1f))))
            {
                if (i == 2) { g.DrawLine(pen, cx - m, cy - m, cx + m, cy + m); g.DrawLine(pen, cx + m, cy - m, cx - m, cy + m); return; }
                g.SmoothingMode = SmoothingMode.None;
                if (i == 0) g.DrawLine(pen, cx - m, cy, cx + m, cy);
                else if (janela.WindowState == FormWindowState.Maximized)
                {
                    float d = Tema.S(2);
                    g.DrawRectangle(pen, cx - m, cy - m + d, 2 * m - d, 2 * m - d);
                    g.DrawLines(pen, new[] { new PointF(cx - m + d, cy - m + d), new PointF(cx - m + d, cy - m), new PointF(cx + m, cy - m), new PointF(cx + m, cy + m - d), new PointF(cx + m - d, cy + m - d) });
                }
                else g.DrawRectangle(pen, cx - m, cy - m, 2 * m, 2 * m);
                g.SmoothingMode = SmoothingMode.AntiAlias;
            }
        }

        void Semaforo(Graphics g)
        {
            var cores = new[] { Color.FromArgb(0xff, 0x5f, 0x57), Color.FromArgb(0xfe, 0xbc, 0x2e), Color.FromArgb(0x28, 0xc8, 0x40) };
            bool algum = hover >= 0 || hoverMax;
            for (int k = 0; k < 3; k++)
            {
                int i = k == 0 ? 2 : k == 1 ? 0 : 1;
                var r = Ret(i);
                bool existe = !r.IsEmpty;
                if (!existe) r = new Rectangle(Tema.S(14) + k * Tema.S(20), (Height - Tema.S(20)) / 2, Tema.S(20), Tema.S(20));
                float d = Tema.S(12);
                var c = new RectangleF(r.X + (r.Width - d) / 2f, r.Y + (r.Height - d) / 2f, d, d);
                Color cor = existe && (ativa || algum) ? cores[k] : Tema.Misturar(BackColor, Tema.TXT, 0.18);
                if (existe && (i == 1 ? pressMax : press == i)) cor = Tema.Misturar(cor, Color.Black, 0.2);
                using (var b = new SolidBrush(cor)) g.FillEllipse(b, c);
                using (var pen = new Pen(Color.FromArgb(40, 0, 0, 0))) g.DrawEllipse(pen, c);
                if (!algum || !existe) continue;
                float m = Tema.S(3), cx = c.X + d / 2, cy = c.Y + d / 2;
                using (var pen = new Pen(Color.FromArgb(150, 0, 0, 0), Math.Max(1.2f, Tema.Escala * 1.2f)))
                {
                    if (k == 0) { g.DrawLine(pen, cx - m, cy - m, cx + m, cy + m); g.DrawLine(pen, cx + m, cy - m, cx - m, cy + m); }
                    else { g.DrawLine(pen, cx - m, cy, cx + m, cy); if (k == 2) g.DrawLine(pen, cx, cy - m, cx, cy + m); }
                }
            }
        }

        int Botao(Point p) { if (Ret(0).Contains(p)) return 0; if (Ret(2).Contains(p)) return 2; return -1; }

        protected override void OnMouseMove(MouseEventArgs e) { int b = Botao(e.Location); if (b != hover) { hover = b; Invalidate(); } base.OnMouseMove(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = -1; press = -1; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { press = Botao(e.Location); Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            int b = Botao(e.Location);
            if (e.Button == MouseButtons.Left && b == press)
            {
                if (b == 0) janela.WindowState = FormWindowState.Minimized;
                else if (b == 2) janela.Close();
            }
            press = -1; Invalidate();
            base.OnMouseUp(e);
        }

        /// Coloca um controle (ex.: engrenagem) à esquerda dos botões da janela
        public void AdicionarDireita(Control c)
        {
            Controls.Add(c);
            direita.Add(c);
            Arrumar();
        }

        public void AdicionarInicio(Control c)
        {
            Controls.Add(c);
            Inicio = c;
            Arrumar();
        }
    }

    // ---------------------------------------------------------------- botão só com ícone (barra de título / barra lateral)
    class BotaoIcone : Control
    {
        public string Icone;
        public Bitmap Imagem;
        bool hover, press;
        readonly ToolTip dica = new ToolTip();

        public BotaoIcone(string icone, string dicaTexto)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Icone = icone;
            Size = new Size(Tema.S(40), Tema.S(34));
            Cursor = Cursors.Hand;
            if (!string.IsNullOrEmpty(dicaTexto)) dica.SetToolTip(this, dicaTexto);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Tema.FundoPai(this));
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color fundo = Tema.FundoPai(this), tinta = Parent is BarraTitulo ? Tema.BARRA_TXT : Tema.TXT;
            if (hover || press)
                using (var p = Tema.Arredondado(new RectangleF(0, 0, Width - 1, Height - 1), Tema.Metro ? 0 : Tema.S(6)))
                using (var b = new SolidBrush(Tema.Misturar(fundo, tinta, press ? 0.18 : 0.10))) g.FillPath(b, p);
            if (Imagem != null)
            {
                int w = Tema.S(20);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(Imagem, (Width - w) / 2, (Height - w) / 2, w, w);
            }
            else Icones.Desenhar(g, Icone, ClientRectangle, Tema.S(20), tinta);
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; press = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { press = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { press = false; Invalidate(); base.OnMouseUp(e); }
        protected override void Dispose(bool disposing) { if (disposing) dica.Dispose(); base.Dispose(disposing); }
    }
}
