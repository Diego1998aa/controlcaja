using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Windows.Forms;
using SistemaPOS.Data;

namespace SistemaPOS.Helpers
{
    /// <summary>
    /// Motor de temas Claro / Oscuro.
    /// - El tema se guarda en la configuracion ("Tema" = "Claro" | "Oscuro").
    /// - En modo Claro convierte automaticamente los colores oscuros fijos de los formularios
    ///   en una paleta clara y corrige el contraste de los textos.
    /// - En modo Oscuro no modifica nada (comportamiento original).
    /// </summary>
    public static class ThemeEngine
    {
        private static bool? _light;
        private static bool _installed;
        private static readonly ConditionalWeakTable<Control, object> _hooked = new ConditionalWeakTable<Control, object>();
        private static readonly object _marker = new object();
        [ThreadStatic] private static int _busy;

        // ------------------------------------------------------------------
        // Estado del tema
        // ------------------------------------------------------------------
        public static bool IsLight
        {
            get
            {
                if (_light.HasValue) return _light.Value;
                try
                {
                    string v = DatabaseHelper.GetConfiguracion("Tema");
                    _light = string.IsNullOrEmpty(v) ? true : !string.Equals(v, "Oscuro", StringComparison.OrdinalIgnoreCase);
                    return _light.Value;
                }
                catch { return true; }
            }
        }

        public static T Pick<T>(T light, T dark) { return IsLight ? light : dark; }

        public static string NombreTemaOpuesto { get { return IsLight ? "Tema Oscuro" : "Tema Claro"; } }
        public static string IconoTemaOpuesto { get { return IsLight ? "\U0001F319" : "\u2600"; } }

        /// <summary>Activa el motor (llamar una vez al iniciar, con la BD ya inicializada).</summary>
        public static void Install()
        {
            if (_installed) return;
            _installed = true;
            bool dummy = IsLight;
            if (IsLight) Application.AddMessageFilter(new ThemeMessageFilter());
        }

        /// <summary>Pregunta, guarda el tema opuesto y reinicia la aplicacion.</summary>
        public static void AlternarTema(IWin32Window owner)
        {
            string destino = IsLight ? "Oscuro" : "Claro";
            DialogResult r = MessageBox.Show(owner,
                "Se cambiara al tema " + destino.ToLower() + ".\n\nLa aplicacion se reiniciara para aplicar el cambio (se cerrara la sesion actual).\n\n¿Continuar?",
                "Cambiar tema", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (r != DialogResult.Yes) return;
            try { DatabaseHelper.SetConfiguracion("Tema", destino); } catch { }
            Application.Restart();
            Environment.Exit(0);
        }

        // ------------------------------------------------------------------
        // Mapeo de colores
        // ------------------------------------------------------------------
        public static Color C(int r, int g, int b) { return MapLiteral(Color.FromArgb(r, g, b)); }
        public static Color C(int a, int r, int g, int b) { return MapLiteral(Color.FromArgb(a, r, g, b)); }

        private static double Luma(Color c) { return 0.2126 * c.R + 0.7152 * c.G + 0.0722 * c.B; }

        /// <summary>Convierte un color (usado como fondo) oscuro a su equivalente claro.</summary>
        public static Color MapSurface(Color c)
        {
            if (!IsLight || c.A == 0) return c;
            int mx = Math.Max(c.R, Math.Max(c.G, c.B));
            int mn = Math.Min(c.R, Math.Min(c.G, c.B));
            double luma = Luma(c);
            if (c.A < 100 && mx < 12) return c; // sombras
            if (luma >= 90) return c;
            bool blueish = c.B >= c.G && c.B >= c.R;
            if (!blueish && mx - mn > 40)
            {
                // verdes/rojos/ambar oscuros -> version pastel
                return Color.FromArgb(c.A,
                    (int)(c.R + (255 - c.R) * 0.88),
                    (int)(c.G + (255 - c.G) * 0.88),
                    (int)(c.B + (255 - c.B) * 0.88));
            }
            Color s;
            if (luma < 20) s = Color.FromArgb(238, 242, 249);
            else if (luma < 36) s = Color.FromArgb(255, 255, 255);
            else if (luma < 60) s = Color.FromArgb(241, 245, 251);
            else s = Color.FromArgb(226, 232, 240);
            return Color.FromArgb(c.A, s);
        }

        /// <summary>Mapeo para literales Color.FromArgb(...): superficies oscuras, textos claros y acentos brillantes.</summary>
        public static Color MapLiteral(Color c)
        {
            if (!IsLight || c.A == 0) return c;
            double luma = Luma(c);
            int mx = Math.Max(c.R, Math.Max(c.G, c.B));
            int mn = Math.Min(c.R, Math.Min(c.G, c.B));
            if (luma < 90) return MapSurface(c);
            if (mx - mn <= 50 && luma >= 150)
            {
                // texto claro sobre oscuro -> texto oscuro sobre claro
                Color t = luma >= 235 ? Color.FromArgb(15, 23, 42) : (luma >= 190 ? Color.FromArgb(51, 65, 85) : Color.FromArgb(71, 85, 105));
                return Color.FromArgb(c.A, t);
            }
            if (mx - mn > 60 && luma > 140)
            {
                // acentos brillantes -> mas profundos para fondo claro
                return Color.FromArgb(c.A, (int)(c.R * 0.8), (int)(c.G * 0.8), (int)(c.B * 0.8));
            }
            return c;
        }

        // ------------------------------------------------------------------
        // Contraste
        // ------------------------------------------------------------------
        private static double Lin(int v)
        {
            double s = v / 255.0;
            return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        }
        private static double RelLum(Color c) { return 0.2126 * Lin(c.R) + 0.7152 * Lin(c.G) + 0.0722 * Lin(c.B); }
        public static double Contrast(Color a, Color b)
        {
            double l1 = RelLum(a), l2 = RelLum(b);
            if (l1 < l2) { double t = l1; l1 = l2; l2 = t; }
            return (l1 + 0.05) / (l2 + 0.05);
        }

        private static Color AdjustFore(Color fg, Color bg)
        {
            int mx = Math.Max(fg.R, Math.Max(fg.G, fg.B));
            int mn = Math.Min(fg.R, Math.Min(fg.G, fg.B));
            bool neutral = (mx - mn) <= 45;
            bool lightBg = RelLum(bg) > 0.35;
            if (lightBg)
            {
                if (neutral)
                    return Color.FromArgb(fg.A, Luma(fg) >= 200 ? Color.FromArgb(15, 23, 42) : Color.FromArgb(71, 85, 105));
                Color d = fg;
                for (int i = 0; i < 10 && Contrast(d, bg) < 4.5; i++)
                    d = Color.FromArgb(fg.A, (int)(d.R * 0.82), (int)(d.G * 0.82), (int)(d.B * 0.82));
                return d;
            }
            // fondo oscuro/saturado
            if (neutral) return Color.FromArgb(fg.A, 255, 255, 255);
            Color l = fg;
            for (int i = 0; i < 10 && Contrast(l, bg) < 4.5; i++)
                l = Color.FromArgb(fg.A, l.R + (255 - l.R) / 3, l.G + (255 - l.G) / 3, l.B + (255 - l.B) / 3);
            return l;
        }

        private static Color EffectiveBack(Control c)
        {
            Control p = c;
            while (p != null)
            {
                Color col = p.BackColor;
                if (col.A >= 200) return col;
                p = p.Parent;
            }
            return SystemColors.Control;
        }

        // ------------------------------------------------------------------
        // Aplicacion sobre controles
        // ------------------------------------------------------------------
        /// <summary>Convierte el control y todos sus hijos (y sigue vigilando los que se agreguen despues).</summary>
        public static void Apply(Control root)
        {
            if (root == null || !IsLight) return;
            Hook(root);
        }

        private static void Hook(Control c)
        {
            object o;
            if (_hooked.TryGetValue(c, out o)) return;
            _hooked.Add(c, _marker);

            Fix(c);

            c.ControlAdded += OnControlAdded;
            c.BackColorChanged += OnColorChanged;
            c.ForeColorChanged += OnColorChanged;

            foreach (Control child in c.Controls) Hook(child);
        }

        private static void OnControlAdded(object sender, ControlEventArgs e)
        {
            if (e.Control != null) Hook(e.Control);
        }

        private static void OnColorChanged(object sender, EventArgs e)
        {
            if (_busy > 0) return;
            Control c = sender as Control;
            if (c == null) return;
            FixTree(c);
        }

        private static void FixTree(Control c)
        {
            Fix(c);
            foreach (Control child in c.Controls) FixTree(child);
        }

        private static void Fix(Control c)
        {
            _busy++;
            try
            {
                // Fondo
                Color back = c.BackColor;
                Color nb = MapSurface(back);
                if (nb != back) { try { c.BackColor = nb; } catch { } }

                DataGridView dgv = c as DataGridView;
                if (dgv != null) FixGrid(dgv);

                // Texto
                Color fore = c.ForeColor;
                Color eff = EffectiveBack(c);
                // Botones personalizados con degradado propio (fondo transparente): su texto ya es blanco a proposito
                bool botonGradiente = c.BackColor.A < 200 && c.GetType().Name.IndexOf("Button", StringComparison.OrdinalIgnoreCase) >= 0;
                if (fore.A > 0 && eff.A > 0 && !botonGradiente)
                {
                    double ct = Contrast(fore, eff);
                    if (ct < 3.0)
                    {
                        // Texto casi blanco sobre un fondo de color saturado: oscurecer el fondo (boton de color)
                        bool whiteish = fore.R > 235 && fore.G > 235 && fore.B > 235;
                        int mx = Math.Max(eff.R, Math.Max(eff.G, eff.B));
                        int mn = Math.Min(eff.R, Math.Min(eff.G, eff.B));
                        if (whiteish && (mx - mn) > 60 && c.BackColor.A >= 200 && !(c is Form))
                        {
                            Color d = eff;
                            for (int i = 0; i < 10 && Contrast(fore, d) < 3.3; i++)
                                d = Color.FromArgb(d.A, (int)(d.R * 0.88), (int)(d.G * 0.88), (int)(d.B * 0.88));
                            try { c.BackColor = d; } catch { }
                        }
                        else
                        {
                            try { c.ForeColor = AdjustFore(fore, eff); } catch { }
                        }
                    }
                }
            }
            finally { _busy--; }
        }

        private static void FixGrid(DataGridView g)
        {
            g.BackgroundColor = MapSurface(g.BackgroundColor);
            g.GridColor = MapSurface(g.GridColor);
            FixStyle(g.DefaultCellStyle, Color.Empty);
            Color baseBack = g.DefaultCellStyle.BackColor.IsEmpty ? g.BackgroundColor : g.DefaultCellStyle.BackColor;
            FixStyle(g.AlternatingRowsDefaultCellStyle, baseBack);
            FixStyle(g.ColumnHeadersDefaultCellStyle, baseBack);
            FixStyle(g.RowHeadersDefaultCellStyle, baseBack);
        }

        private static void FixStyle(DataGridViewCellStyle s, Color fallbackBack)
        {
            if (s == null) return;
            if (!s.BackColor.IsEmpty) s.BackColor = MapSurface(s.BackColor);
            if (!s.SelectionBackColor.IsEmpty) s.SelectionBackColor = MapSurface(s.SelectionBackColor);
            Color eff = !s.BackColor.IsEmpty ? s.BackColor : fallbackBack;
            if (!s.ForeColor.IsEmpty && !eff.IsEmpty && Contrast(s.ForeColor, eff) < 3.0)
                s.ForeColor = AdjustFore(s.ForeColor, eff);
            if (!s.SelectionForeColor.IsEmpty && !s.SelectionBackColor.IsEmpty && Contrast(s.SelectionForeColor, s.SelectionBackColor) < 3.0)
                s.SelectionForeColor = AdjustFore(s.SelectionForeColor, s.SelectionBackColor);
        }

        // ------------------------------------------------------------------
        // Filtro de mensajes: aplica el tema a cada formulario antes de su primer pintado
        // ------------------------------------------------------------------
        private class ThemeMessageFilter : IMessageFilter
        {
            private const int WM_PAINT = 0x000F;
            private const int WM_TIMER = 0x0113;
            private const int WM_MOUSEMOVE = 0x0200;
            private const int WM_LBUTTONDOWN = 0x0201;

            public bool PreFilterMessage(ref Message m)
            {
                if (m.Msg != WM_PAINT && m.Msg != WM_TIMER && m.Msg != WM_MOUSEMOVE && m.Msg != WM_LBUTTONDOWN)
                    return false;
                try
                {
                    Control c = Control.FromHandle(m.HWnd);
                    if (c == null) return false;
                    Form f = c.FindForm();
                    if (f == null) return false;
                    object o;
                    if (_hooked.TryGetValue(f, out o)) return false;
                    Apply(f);
                    f.Invalidate(true);
                }
                catch { }
                return false;
            }
        }
    }
}
