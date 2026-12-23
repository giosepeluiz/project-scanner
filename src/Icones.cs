// Ícones da interface desenhados por código (traços numa grade de 24 × 24): iguais no Windows e no Linux, em qualquer escala e cor
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;

namespace Digitalizar
{
    static class Icones
    {
        // L = linha   P = polígono fechado   R = retângulo arredondado (x y larg alt raio)   O = círculo (cx cy r)   E = elipse (cx cy rx ry)
        // A = arco (cx cy r início varredura)   B = curva de Bézier   D = ponto cheio (cx cy r)   Q = fatia cheia   G = engrenagem
        static readonly Dictionary<string, string> tracos = new Dictionary<string, string>
        {
            { "menu", "L 4 7 20 7;L 4 12 20 12;L 4 17 20 17" },
            { "opcoes", "G 12 12 9.3 7;O 12 12 3" },
            { "scanner", "R 3 12 18 7.5 2;L 4.5 12 18.5 4.5;L 7 15.8 11.5 15.8" },
            { "vidro", "R 3.5 4 17 16 2.5;O 8.7 9 1.7;L 4 17.5 10 12 14 15.8 16.5 13.5 20 16.8" },
            { "pagina", "P 6 3 14 3 19 8 19 21 6 21;L 14 3 14 8 19 8" },
            { "arquivo", "P 6 3 14 3 19 8 19 21 6 21;L 14 3 14 8 19 8;L 9 13 16 13;L 9 17 14 17" },
            { "dpi", "L 4 9 4 4 9 4;L 15 4 20 4 20 9;L 20 15 20 20 15 20;L 9 20 4 20 4 15;O 12 12 2.6" },
            { "cor", "O 12 8.3 5;O 8 15.2 5;O 16 15.2 5" },
            { "raio", "P 13.5 3 5 13.5 11 13.5 9.5 21 19 10 12.5 10" },
            { "pasta", "P 3 5.5 9.5 5.5 11.5 8 21 8 21 19 3 19" },
            { "mais", "L 12 5 12 19;L 5 12 19 12" },
            { "certo", "L 5 12.5 10 17.5 19.5 7" },
            { "info", "O 12 12 9;L 12 11 12 16.5;D 12 7.8 1.1" },
            { "salvar", "P 4 4 16 4 20 8 20 20 4 20;L 8 4 8 9 15 9 15 4;L 7 20 7 13.5 17 13.5 17 20" },
            { "salvarcomo", "L 9.5 19 3 19 3 3 13.5 3 17 6.5 17 9.5;L 6.5 3 6.5 7.5 12.5 7.5 12.5 3;L 6 19 6 12.5 11.5 12.5;P 12 21 12.8 17.8 18.6 12 21 14.4 15.2 20.2" },
            { "novo", "P 6 3 14 3 19 8 19 21 6 21;L 14 3 14 8 19 8;L 12.5 11.5 12.5 17.5;L 9.5 14.5 15.5 14.5" },
            { "editar", "P 4 20 5 15.5 16 4.5 19.5 8 8.5 19;L 13.5 7 17 10.5" },
            { "duplicar", "R 3 3 13 13 2.5;L 19.2 8 21 9.8 21 19 19 21 9.8 21 8 19.2;L 9.5 6.3 9.5 12.7;L 6.3 9.5 12.7 9.5" },
            { "copiar", "R 8 3 12 14 2.5;L 5 7 4 8 4 19.5 5.5 21 14.5 21 15.8 20" },
            { "compartilhar", "L 10 5 4 5 4 20 19 20 19 16;L 15.5 3.5 21 8.5 15.5 13.5;B 21 8.5 13 8 9 11 8.5 15.5" },
            { "abrir", "L 11 5 4 5 4 20 19 20 19 13;L 14 4 20 4 20 10;L 20 4 11 13" },
            { "excluir", "L 4 6.5 20 6.5;L 9 6.5 9 3.8 15 3.8 15 6.5;L 6 6.5 7 20.5 17 20.5 18 6.5;L 10 10.5 10 16.5;L 14 10.5 14 16.5" },
            { "recortar", "L 7 2.5 7 17 21.5 17;L 2.5 7 17 7 17 21.5" },
            { "desfazer", "L 8 4 4 8 8 12;L 4 8 14 8;A 14 13.5 5.5 -90 180;L 14 19 8 19" },
            { "girar", "A 12 12 8 -30 -300;L 19.6 3.4 19 8.1 14.3 7.8" },
            { "luz", "O 12 12 4;L 12 2.5 12 4.5;L 12 19.5 12 21.5;L 2.5 12 4.5 12;L 19.5 12 21.5 12;L 5.3 5.3 6.7 6.7;L 17.3 17.3 18.7 18.7;L 5.3 18.7 6.7 17.3;L 17.3 6.7 18.7 5.3" },
            { "niveis", "L 3 8 12 8;O 14.5 8 2.5;L 17 8 21 8;L 3 16 6.5 16;O 9 16 2.5;L 11.5 16 21 16" },
            { "curvas", "R 3 3 18 18 2.5;B 6 18 14 18 10 6 18 6" },
            { "limiar", "O 12 12 8.5;Q 12 12 8.5 -90 180" },
            { "fechar", "L 6 6 18 18;L 18 6 6 18" },
            { "globo", "O 12 12 9;E 12 12 4 9;L 3 12 21 12" },
            { "pincel", "P 9.5 12.5 18.8 3 21 5.2 11.5 14.5;B 9 13.5 4.5 13.5 8 19 3 20.5;B 3 20.5 9 22.5 12.5 19.5 11.3 15.2" },
            { "lua", "A 11 13 8 20 230;B 18.5 15.7 12 18 6 12 8.26 5.48" },
            { "fixar", "P 9 3.5 15 3.5 14.5 10 18 14.5 6 14.5 9.5 10;L 12 14.5 12 21" },
            { "sistema", "R 5 5 14 10 1.8;L 3 18.8 21 18.8" },
        };

        static readonly Dictionary<string, KeyValuePair<char, float[]>[]> prontos = new Dictionary<string, KeyValuePair<char, float[]>[]>();

        static KeyValuePair<char, float[]>[] Ler(string nome)
        {
            KeyValuePair<char, float[]>[] r;
            if (prontos.TryGetValue(nome, out r)) return r;
            string t;
            if (!tracos.TryGetValue(nome, out t)) return null;
            var partes = t.Split(new[] { ';' });
            r = new KeyValuePair<char, float[]>[partes.Length];
            for (int i = 0; i < partes.Length; i++)
            {
                var p = partes[i].Split(new[] { ' ' });
                var v = new float[p.Length - 1];
                for (int k = 1; k < p.Length; k++) v[k - 1] = float.Parse(p[k], CultureInfo.InvariantCulture);
                r[i] = new KeyValuePair<char, float[]>(p[0][0], v);
            }
            prontos[nome] = r;
            return r;
        }

        static PointF[] Pontos(float[] v)
        {
            var p = new PointF[v.Length / 2];
            for (int i = 0; i < p.Length; i++) p[i] = new PointF(v[2 * i], v[2 * i + 1]);
            return p;
        }

        /// Desenha o ícone com "tam" pixels de lado, centrado no retângulo
        public static void Desenhar(Graphics g, string nome, RectangleF r, float tam, Color cor)
        {
            var ic = nome == null ? null : Ler(nome);
            if (ic == null) return;
            var estado = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            float e = tam / 24f;
            g.TranslateTransform(r.X + (r.Width - tam) / 2f, r.Y + (r.Height - tam) / 2f);
            g.ScaleTransform(e, e);
            using (var pen = new Pen(cor, Math.Max(1.7f, 1.15f / e)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            using (var b = new SolidBrush(cor))
                foreach (var c in ic)
                {
                    var v = c.Value;
                    switch (c.Key)
                    {
                        case 'L': g.DrawLines(pen, Pontos(v)); break;
                        case 'P': g.DrawPolygon(pen, Pontos(v)); break;
                        case 'B': g.DrawBeziers(pen, Pontos(v)); break;
                        case 'O': g.DrawEllipse(pen, v[0] - v[2], v[1] - v[2], 2 * v[2], 2 * v[2]); break;
                        case 'E': g.DrawEllipse(pen, v[0] - v[2], v[1] - v[3], 2 * v[2], 2 * v[3]); break;
                        case 'D': g.FillEllipse(b, v[0] - v[2], v[1] - v[2], 2 * v[2], 2 * v[2]); break;
                        case 'A': g.DrawArc(pen, v[0] - v[2], v[1] - v[2], 2 * v[2], 2 * v[2], v[3], v[4]); break;
                        case 'Q': g.FillPie(b, v[0] - v[2], v[1] - v[2], 2 * v[2], 2 * v[2], v[3], v[4]); break;
                        case 'R':
                            using (var p = Tema.Arredondado(new RectangleF(v[0], v[1], v[2], v[3]), v[4])) g.DrawPath(pen, p);
                            break;
                        case 'G':
                            var pts = new PointF[32];
                            for (int i = 0; i < 8; i++)
                                for (int k = 0; k < 4; k++)
                                {
                                    double a = (i * 45 + new[] { -14.0, -9.0, 9.0, 14.0 }[k]) * Math.PI / 180, raio = k == 0 || k == 3 ? v[3] : v[2];
                                    pts[i * 4 + k] = new PointF((float)(v[0] + raio * Math.Cos(a)), (float)(v[1] + raio * Math.Sin(a)));
                                }
                            g.DrawPolygon(pen, pts);
                            break;
                    }
                }
            g.Restore(estado);
        }
    }
}
