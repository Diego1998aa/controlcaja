using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

// Requiere referencias a System, System.Drawing y System.Windows.Forms (SistemaPOS.csproj).

namespace SistemaPOS.Helpers
{
    // ==========================================
    // PALETA DE COLORES MODERNA
    // ==========================================
    public static class UITheme
    {
        // Fondos principales (Modern Midnight Slate)
        // Tema CLARO (Aurora): fondo gris-azulado suave, tarjetas blancas, acentos indigo/cian.
        // Tema OSCURO: paleta original. El tema se elige en ThemeEngine (se guarda en configuracion).
        public static readonly Color DarkBackground = ThemeEngine.Pick(Color.FromArgb(238, 242, 249), Color.FromArgb(11, 17, 32));
        public static readonly Color PanelBackground = ThemeEngine.Pick(Color.FromArgb(255, 255, 255), Color.FromArgb(30, 41, 59));
        public static readonly Color LightPanel = ThemeEngine.Pick(Color.FromArgb(226, 232, 240), Color.FromArgb(51, 65, 85));
        public static readonly Color InputBackground = ThemeEngine.Pick(Color.FromArgb(248, 250, 252), Color.FromArgb(15, 23, 42));
        public static readonly Color SurfaceColor = ThemeEngine.Pick(Color.FromArgb(255, 255, 255), Color.FromArgb(17, 24, 39));

        // Texto
        public static readonly Color TextPrimary = ThemeEngine.Pick(Color.FromArgb(15, 23, 42), Color.FromArgb(248, 250, 252));
        public static readonly Color TextSecondary = ThemeEngine.Pick(Color.FromArgb(71, 85, 105), Color.FromArgb(148, 163, 184));
        public static readonly Color TextMuted = ThemeEngine.Pick(Color.FromArgb(100, 116, 139), Color.FromArgb(100, 116, 139));

        // Colores de Accion
        public static readonly Color PrimaryColor = ThemeEngine.Pick(Color.FromArgb(79, 70, 229), Color.FromArgb(59, 130, 246));
        public static readonly Color PrimaryDark = ThemeEngine.Pick(Color.FromArgb(67, 56, 202), Color.FromArgb(37, 99, 235));
        public static readonly Color PrimaryLight = ThemeEngine.Pick(Color.FromArgb(99, 102, 241), Color.FromArgb(96, 165, 250));
        public static readonly Color SecondaryColor = ThemeEngine.Pick(Color.FromArgb(100, 116, 139), Color.FromArgb(51, 65, 85));
        public static readonly Color AccentColor = ThemeEngine.Pick(Color.FromArgb(8, 145, 178), Color.FromArgb(6, 182, 212));
        public static readonly Color SuccessColor = ThemeEngine.Pick(Color.FromArgb(5, 150, 105), Color.FromArgb(16, 185, 129));
        public static readonly Color DangerColor = ThemeEngine.Pick(Color.FromArgb(220, 38, 38), Color.FromArgb(239, 68, 68));
        public static readonly Color WarningColor = ThemeEngine.Pick(Color.FromArgb(217, 119, 6), Color.FromArgb(245, 158, 11));
        public static readonly Color InfoColor = ThemeEngine.Pick(Color.FromArgb(2, 132, 199), Color.FromArgb(56, 189, 248));
        public static readonly Color ErrorColor = DangerColor;

        // Bordes
        public static readonly Color BorderColor = ThemeEngine.Pick(Color.FromArgb(226, 232, 240), Color.FromArgb(51, 65, 85));
        public static readonly Color BorderLight = ThemeEngine.Pick(Color.FromArgb(203, 213, 225), Color.FromArgb(71, 85, 105));
        public static readonly Color PanelBorder = BorderColor;

        // Sidebar
        public static readonly Color SidebarBackground = ThemeEngine.Pick(Color.FromArgb(255, 255, 255), Color.FromArgb(9, 14, 26));
        public static readonly Color SidebarHover = ThemeEngine.Pick(Color.FromArgb(238, 242, 255), Color.FromArgb(30, 41, 59));
        public static readonly Color SidebarActive = ThemeEngine.Pick(Color.FromArgb(79, 70, 229), Color.FromArgb(37, 99, 235));
        public static readonly Color SidebarActiveBg = ThemeEngine.Pick(Color.FromArgb(224, 231, 255), Color.FromArgb(40, 48, 62));
        public static readonly Color SidebarDangerHover = ThemeEngine.Pick(Color.FromArgb(254, 226, 226), Color.FromArgb(52, 28, 34));
        public static readonly Color DisabledBg = ThemeEngine.Pick(Color.FromArgb(203, 213, 225), Color.FromArgb(55, 65, 81));
        public static readonly Color FieldBackground = ThemeEngine.Pick(Color.FromArgb(241, 245, 249), Color.FromArgb(55, 65, 81));

        // Fuentes
        public static readonly Font FontTitle = new Font("Segoe UI", 18, FontStyle.Bold);
        public static readonly Font FontSubtitle = new Font("Segoe UI", 13, FontStyle.Bold);
        public static readonly Font FontRegular = new Font("Segoe UI", 10, FontStyle.Regular);
        public static readonly Font FontText = FontRegular;
        public static readonly Font FontBold = new Font("Segoe UI", 10, FontStyle.Bold);
        public static readonly Font FontSmall = new Font("Segoe UI", 9, FontStyle.Regular);
        public static readonly Font FontLarge = new Font("Segoe UI", 14, FontStyle.Regular);
        public static readonly Font FontIcon = new Font("Segoe UI", 16, FontStyle.Regular);

        // Radio de bordes
        public const int BorderRadius = 10;
        public const int BorderRadiusSmall = 6;

        // ==========================================
        // METODOS DE ESTILO
        // ==========================================

        private static Icon _appIconCache;

        /// <summary>
        /// Asigna el ícono oficial de ZyncPOS a la ventana (barra de título y barra de tareas).
        /// </summary>
        public static void AplicarIcono(Form form)
        {
            if (form == null) return;
            try
            {
                if (_appIconCache == null)
                {
                    string icoPath = Path.Combine(Application.StartupPath, "Resources", "zyncpos.ico");
                    if (File.Exists(icoPath))
                        _appIconCache = new Icon(icoPath);
                    else
                        _appIconCache = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                }
                if (_appIconCache != null) form.Icon = _appIconCache;
            }
            catch { }
        }

        public static void ApplyTheme(Form form)
        {
            form.AutoScaleMode = AutoScaleMode.None;
            form.BackColor = DarkBackground;
            form.ForeColor = TextPrimary;
            form.Font = FontRegular;
            AplicarIcono(form);
            ThemeEngine.Apply(form);
        }

        /// <summary>
        /// Reduce parpadeo al redibujar paneles y controles personalizados.
        /// </summary>
        public static void SetDoubleBuffered(Control control, bool enabled = true)
        {
            if (control == null) return;
            typeof(Control).InvokeMember("DoubleBuffered",
                BindingFlags.SetProperty | BindingFlags.Instance | BindingFlags.NonPublic,
                null, control, new object[] { enabled });
        }

        // ==========================================
        // DIBUJO Y CENTRADO PROFESIONAL DE BOTONES
        // ==========================================

        public static GraphicsPath CreateRoundedPath(Rectangle rect, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int safeRadius = Math.Max(0, Math.Min(radius, Math.Min(rect.Width, rect.Height) / 2));
            if (safeRadius == 0)
            {
                path.AddRectangle(rect);
                path.CloseFigure();
                return path;
            }
            int d = safeRadius * 2;
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void ExtractIconAndText(string fullText, string explicitIcon, out string icon, out string text)
        {
            if (!string.IsNullOrEmpty(explicitIcon))
            {
                icon = explicitIcon;
                text = fullText ?? "";
                return;
            }

            if (string.IsNullOrEmpty(fullText))
            {
                icon = "";
                text = "";
                return;
            }

            string trimmed = fullText.Trim();
            if (trimmed.Length == 0)
            {
                icon = "";
                text = "";
                return;
            }

            int codePoint = GetFirstCodePoint(trimmed);

            // Verificar si empieza con un emoji, icono MDL2 o símbolo común de acción
            bool isIcon = IsMdl2PrivateUseIcon(codePoint) ||
                          (codePoint >= 0x1F300 && codePoint <= 0x1FAFF) || // Emojis y símbolos Unicode
                          (codePoint >= 0x2600 && codePoint <= 0x27BF) ||   // Dingbats, misceláneos (✔, ✖, ✏, etc.)
                          (codePoint >= 0x2190 && codePoint <= 0x21FF) ||   // Flechas y giros (⟳, ↻, etc.)
                          codePoint == '+' || codePoint == '-' || codePoint == 'x' || codePoint == 'X' ||
                          codePoint == 0x2713 || codePoint == 0x2714 || codePoint == 0x2715 || codePoint == 0x2716 ||
                          codePoint == 0x2795 || codePoint == 0x2796 || codePoint == 0x2705 || codePoint == 0x274C;

            if (isIcon)
            {
                int charCount = char.IsSurrogatePair(trimmed, 0) ? 2 : 1;
                if (trimmed.Length > charCount && trimmed[charCount] == '\uFE0F')
                    charCount++;

                string potentialIcon = trimmed.Substring(0, charCount);
                string rest = trimmed.Substring(charCount).TrimStart();
                if (!string.IsNullOrEmpty(rest))
                {
                    icon = potentialIcon;
                    text = rest;
                    return;
                }
            }

            icon = "";
            text = fullText;
        }

        public static void DrawButtonContent(Graphics g, Rectangle bounds, string fullText, string explicitIcon, Font baseFont, Color foreColor, bool isPressed)
        {
            string icon, text;
            ExtractIconAndText(fullText, explicitIcon, out icon, out text);

            int yOffset = isPressed ? 1 : 0;
            int xOffset = isPressed ? 1 : 0;

            if (string.IsNullOrEmpty(icon))
            {
                // Solo texto, perfectamente centrado con ClearType
                Rectangle textRect = new Rectangle(bounds.X + xOffset, bounds.Y + yOffset, bounds.Width, bounds.Height);
                TextRenderer.DrawText(g, text, baseFont, textRect, foreColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
                return;
            }

            if (string.IsNullOrEmpty(text))
            {
                // Solo icono centrado
                using (Font iconFont = CreateIconGlyphFont(icon, baseFont.Size, baseFont.Style))
                {
                    Rectangle iconRect = new Rectangle(bounds.X + xOffset, bounds.Y + yOffset, bounds.Width, bounds.Height);
                    TextRenderer.DrawText(g, icon, iconFont, iconRect, foreColor,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
                }
                return;
            }

            // Ambos icono y texto: medición exacta con NoPadding para alineación simétrica perfecta
            using (Font iconFont = CreateIconGlyphFont(icon, baseFont.Size, baseFont.Style))
            using (Font textFont = new Font("Segoe UI", baseFont.Size, baseFont.Style))
            {
                Size szIcon = TextRenderer.MeasureText(g, icon, iconFont, Size.Empty, TextFormatFlags.NoPadding);
                Size szText = TextRenderer.MeasureText(g, text, textFont, Size.Empty, TextFormatFlags.NoPadding);

                int gap = 7;
                int totalW = szIcon.Width + gap + szText.Width;
                int startX = bounds.X + Math.Max(4, (bounds.Width - totalW) / 2) + xOffset;

                int iconY = bounds.Y + (bounds.Height - szIcon.Height) / 2 + yOffset;
                int textY = bounds.Y + (bounds.Height - szText.Height) / 2 + yOffset;

                // Dibujar icono
                Rectangle iconRect = new Rectangle(startX, iconY, szIcon.Width + 2, szIcon.Height);
                TextRenderer.DrawText(g, icon, iconFont, iconRect, foreColor,
                    TextFormatFlags.NoPadding | TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

                // Dibujar texto
                int textX = startX + szIcon.Width + gap;
                int textMaxW = Math.Max(10, bounds.Right - textX - 4);
                Rectangle textRect = new Rectangle(textX, textY, textMaxW, szText.Height);
                TextRenderer.DrawText(g, text, textFont, textRect, foreColor,
                    TextFormatFlags.NoPadding | TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
        }

        public static void StyleButton(Button btn, Color backColor, int radius = 7)
        {
            btn.BackColor = backColor;
            btn.ForeColor = Color.White;
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.Cursor = Cursors.Hand;
            btn.TextAlign = ContentAlignment.MiddleCenter;
            btn.ImageAlign = ContentAlignment.MiddleCenter;
            btn.TextImageRelation = TextImageRelation.ImageBeforeText;
            if (btn.Font == null || btn.Font.Size < 9f)
            {
                btn.Font = new Font("Segoe UI", 9.75f, FontStyle.Bold);
            }

            SetDoubleBuffered(btn, true);

            Action updateRegion = () =>
            {
                if (btn.Width <= 1 || btn.Height <= 1) return;
                using (GraphicsPath path = CreateRoundedPath(new Rectangle(0, 0, btn.Width, btn.Height), radius))
                {
                    Region oldRegion = btn.Region;
                    btn.Region = new Region(path);
                    if (oldRegion != null) oldRegion.Dispose();
                }
            };

            updateRegion();
            btn.SizeChanged += (s, e) => updateRegion();

            // FIX: Evitar acumular event handlers si se llama multiples veces
            if (btn.Tag != null && btn.Tag.ToString() == "_styled") return;
            btn.Tag = "_styled";

            Color hoverColor = LightenColor(backColor, 20);
            Color pressColor = DarkenColor(backColor, 15);
            Color disabledBg = DisabledBg;

            bool isHovering = false;
            bool isPressed = false;

            btn.MouseEnter += (s, e) => { isHovering = true; btn.Invalidate(); };
            btn.MouseLeave += (s, e) => { isHovering = false; isPressed = false; btn.Invalidate(); };
            btn.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) { isPressed = true; btn.Invalidate(); } };
            btn.MouseUp += (s, e) => { isPressed = false; btn.Invalidate(); };

            btn.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

                Color bg = !btn.Enabled ? disabledBg : (isPressed ? pressColor : (isHovering ? hoverColor : backColor));
                Color fg = !btn.Enabled ? TextMuted : btn.ForeColor;

                Rectangle rect = new Rectangle(0, 0, btn.Width, btn.Height);
                using (GraphicsPath path = CreateRoundedPath(rect, radius))
                using (SolidBrush brush = new SolidBrush(bg))
                {
                    e.Graphics.FillPath(brush, path);
                }

                DrawButtonContent(e.Graphics, rect, btn.Text, null, btn.Font, fg, isPressed);
            };
        }

        public static void StyleTextBox(TextBox txt)
        {
            txt.BackColor = FieldBackground;
            txt.ForeColor = TextPrimary;
            txt.BorderStyle = BorderStyle.FixedSingle;
            txt.Font = FontRegular;
        }

        /// <summary>
        /// FIX: Siempre establece BackColor transparente para evitar
        /// que el fondo del label tape otros controles.
        /// </summary>
        public static void StyleLabel(Label lbl, Font font = null, Color? color = null)
        {
            lbl.Font = font ?? FontRegular;
            lbl.ForeColor = color ?? TextPrimary;
            lbl.BackColor = Color.Transparent;
        }

        public static void StyleDataGridView(DataGridView dgv)
        {
            SetDoubleBuffered(dgv, true);
            dgv.BackgroundColor = DarkBackground;
            dgv.BorderStyle = BorderStyle.None;
            dgv.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            dgv.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            dgv.GridColor = ThemeEngine.Pick(Color.FromArgb(226, 232, 240), Color.FromArgb(38, 49, 68));

            dgv.EnableHeadersVisualStyles = false;
            dgv.ColumnHeadersDefaultCellStyle.BackColor = ThemeEngine.Pick(Color.FromArgb(241, 245, 249), Color.FromArgb(15, 23, 42));
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = TextSecondary;
            dgv.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            dgv.ColumnHeadersDefaultCellStyle.SelectionBackColor = dgv.ColumnHeadersDefaultCellStyle.BackColor;
            dgv.ColumnHeadersDefaultCellStyle.Padding = new Padding(10, 6, 10, 6);
            dgv.ColumnHeadersHeight = 44;

            dgv.DefaultCellStyle.BackColor = ThemeEngine.Pick(Color.FromArgb(255, 255, 255), Color.FromArgb(22, 32, 50));
            dgv.DefaultCellStyle.ForeColor = TextPrimary;
            dgv.DefaultCellStyle.SelectionBackColor = PrimaryDark;
            dgv.DefaultCellStyle.SelectionForeColor = Color.White;
            dgv.DefaultCellStyle.Font = FontRegular;
            dgv.DefaultCellStyle.Padding = new Padding(10, 4, 10, 4);

            dgv.AlternatingRowsDefaultCellStyle.BackColor = ThemeEngine.Pick(Color.FromArgb(246, 248, 253), Color.FromArgb(27, 39, 61));
            dgv.AlternatingRowsDefaultCellStyle.SelectionBackColor = PrimaryDark;
            dgv.AlternatingRowsDefaultCellStyle.SelectionForeColor = Color.White;

            dgv.RowTemplate.Height = 40;
            dgv.RowHeadersVisible = false;
            dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgv.MultiSelect = false;
            dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        }

        public static void StyleComboBox(ComboBox cbo)
        {
            cbo.BackColor = InputBackground;
            cbo.ForeColor = TextPrimary;
            cbo.FlatStyle = FlatStyle.Flat;
            cbo.Font = FontRegular;
        }

        public static void StyleDateTimePicker(DateTimePicker dtp)
        {
            dtp.BackColor = InputBackground;
            dtp.ForeColor = TextPrimary;
            dtp.Font = FontRegular;
        }

        // ==========================================
        // UTILIDADES DE COLOR
        // ==========================================

        public static Color LightenColor(Color color, int amount)
        {
            int r = Math.Min(255, color.R + amount);
            int g = Math.Min(255, color.G + amount);
            int b = Math.Min(255, color.B + amount);
            return Color.FromArgb(color.A, r, g, b);
        }

        public static Color DarkenColor(Color color, int amount)
        {
            int r = Math.Max(0, color.R - amount);
            int g = Math.Max(0, color.G - amount);
            int b = Math.Max(0, color.B - amount);
            return Color.FromArgb(color.A, r, g, b);
        }

        public static Color WithAlpha(Color color, int alpha)
        {
            return Color.FromArgb(alpha, color.R, color.G, color.B);
        }

        /// <summary>
        /// Primer punto de código Unicode (incluye pares sustitutos de emoji).
        /// </summary>
        public static int GetFirstCodePoint(string s)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            return s.Length >= 2 && char.IsSurrogatePair(s, 0) ? char.ConvertToUtf32(s, 0) : s[0];
        }

        /// <summary>
        /// Iconos Segoe MDL2 viven en el área U+E000–U+F8FF. Fuera de eso (emojis, etc.) usar Segoe UI Emoji.
        /// </summary>
        public static bool IsMdl2PrivateUseIcon(int codePoint)
        {
            return codePoint >= 0xE000 && codePoint <= 0xF8FF;
        }

        /// <summary>
        /// Fuente adecuada para un glifo de icono en sidebar, KPI u otros labels.
        /// </summary>
        public static Font CreateIconGlyphFont(string iconText, float emSize, FontStyle style = FontStyle.Regular)
        {
            if (string.IsNullOrEmpty(iconText))
                return new Font("Segoe UI", emSize, style);
            int cp = GetFirstCodePoint(iconText);
            if (IsMdl2PrivateUseIcon(cp))
                return new Font("Segoe MDL2 Assets", emSize, style);
            return new Font("Segoe UI Emoji", emSize, style);
        }

        // ==========================================
        // DIALOGOS
        // ==========================================

        public static void MostrarNotificacion(string mensaje, string titulo = "Notificacion", MessageBoxIcon icon = MessageBoxIcon.Information)
        {
            MessageBox.Show(mensaje, titulo, MessageBoxButtons.OK, icon);
        }

        public static DialogResult MostrarConfirmacion(string mensaje, string titulo = "Confirmar")
        {
            return MessageBox.Show(mensaje, titulo, MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        }

        // ==========================================
        // CREACION DE COMPONENTES REUTILIZABLES
        // ==========================================

        public static Panel CrearPanel(int x, int y, int width, int height, Color? backgroundColor = null)
        {
            return new Panel
            {
                Location = new Point(x, y),
                Size = new Size(width, height),
                BackColor = backgroundColor ?? PanelBackground,
                Padding = new Padding(10)
            };
        }

        public static Label CrearBadge(string texto, Color color, int x, int y)
        {
            Label badge = new Label
            {
                Text = texto,
                Font = new Font("Segoe UI", 8, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = color,
                AutoSize = false,
                Size = new Size(80, 22),
                Location = new Point(x, y),
                TextAlign = ContentAlignment.MiddleCenter
            };
            return badge;
        }

        /// <summary>
        /// Carga el logo oficial de la empresa desde Resources\logo.png sin bloquear el archivo en disco.
        /// </summary>
        public static Image CargarLogoEmpresa()
        {
            try
            {
                string logoPath = Path.Combine(Application.StartupPath, "Resources", "logo.png");
                if (!File.Exists(logoPath)) return null;
                byte[] bytes = File.ReadAllBytes(logoPath);
                using (var ms = new MemoryStream(bytes))
                using (var img = Image.FromStream(ms))
                {
                    return new Bitmap(img);
                }
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Crea el encabezado moderno del menú lateral con el logo de Urbanzync y la marca ZyncPOS.
        /// </summary>
        public static Panel CrearSidebarLogoPanel(string subtitulo)
        {
            Panel logoPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 78,
                BackColor = Color.Transparent
            };

            Image logoImg = CargarLogoEmpresa();
            if (logoImg != null)
            {
                RoundedPanel logoCard = new RoundedPanel
                {
                    Location = new Point(14, 15),
                    Size = new Size(64, 46),
                    BackColor = ThemeEngine.Pick(Color.FromArgb(241, 245, 249), Color.FromArgb(18, 28, 44)),
                    BorderColor = ThemeEngine.Pick(Color.FromArgb(203, 213, 225), Color.FromArgb(46, 68, 98)),
                    BorderWidth = 1,
                    Radius = 10,
                    Padding = new Padding(6, 5, 6, 5)
                };
                PictureBox picLogo = new PictureBox
                {
                    Image = logoImg,
                    SizeMode = PictureBoxSizeMode.Zoom,
                    Dock = DockStyle.Fill,
                    BackColor = Color.Transparent
                };
                logoCard.Controls.Add(picLogo);
                logoPanel.Controls.Add(logoCard);

                Label lblBrand = new Label
                {
                    Text = "ZyncPOS",
                    Font = new Font("Segoe UI", 14.5f, FontStyle.Bold),
                    ForeColor = AccentColor,
                    Location = new Point(88, 17),
                    Size = new Size(132, 26),
                    BackColor = Color.Transparent
                };
                logoPanel.Controls.Add(lblBrand);

                Label lblSub = new Label
                {
                    Text = subtitulo,
                    Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
                    ForeColor = TextMuted,
                    Location = new Point(89, 43),
                    Size = new Size(132, 16),
                    BackColor = Color.Transparent
                };
                logoPanel.Controls.Add(lblSub);
            }
            else
            {
                Label lblLogo = new Label
                {
                    Text = "\U0001F6D2  ZyncPOS",
                    Font = new Font("Segoe UI Emoji", 15, FontStyle.Bold),
                    ForeColor = AccentColor,
                    Dock = DockStyle.Fill,
                    TextAlign = ContentAlignment.MiddleCenter
                };
                logoPanel.Controls.Add(lblLogo);
            }

            Panel logoSep = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 1,
                BackColor = BorderColor
            };
            logoPanel.Controls.Add(logoSep);
            return logoPanel;
        }

        public static Panel CrearHeaderBar(string titulo, string subtitulo = null, int headerHeight = 65)
        {
            Panel header = new Panel
            {
                Dock = DockStyle.Top,
                Height = headerHeight,
                BackColor = SurfaceColor,
                Padding = new Padding(20, 0, 20, 0)
            };

            string icon, text;
            ExtractIconAndText(titulo, null, out icon, out text);

            int titleX = 20;

            if (!string.IsNullOrEmpty(icon))
            {
                Label lblIcon = new Label
                {
                    Text = icon,
                    Font = CreateIconGlyphFont(icon, 18f, FontStyle.Regular),
                    ForeColor = AccentColor,
                    BackColor = Color.Transparent,
                    AutoSize = false,
                    Size = new Size(32, 28),
                    Location = new Point(20, subtitulo != null ? 8 : 16),
                    TextAlign = ContentAlignment.MiddleCenter
                };
                header.Controls.Add(lblIcon);
                titleX = 56;
            }

            Label lblTitulo = new Label
            {
                Text = text,
                Font = new Font("Segoe UI", 15, FontStyle.Bold),
                ForeColor = TextPrimary,
                BackColor = Color.Transparent,
                AutoSize = false,
                Location = new Point(titleX, subtitulo != null ? 8 : 16),
                Size = new Size(500, 28),
                TextAlign = ContentAlignment.MiddleLeft
            };
            header.Controls.Add(lblTitulo);

            Label lblSub = null;
            if (subtitulo != null)
            {
                lblSub = new Label
                {
                    Text = subtitulo,
                    Font = new Font("Segoe UI", 9),
                    ForeColor = TextSecondary,
                    BackColor = Color.Transparent,
                    AutoSize = false,
                    Location = new Point(titleX, 38),
                    Size = new Size(500, 18),
                    TextAlign = ContentAlignment.MiddleLeft
                };
                header.Controls.Add(lblSub);
            }

            Panel lineaAccent = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 3,
                BackColor = PrimaryColor
            };
            lineaAccent.Paint += (s, e) =>
            {
                if (lineaAccent.Width <= 1 || lineaAccent.Height <= 0) return;
                using (LinearGradientBrush gb = new LinearGradientBrush(lineaAccent.ClientRectangle, PrimaryColor, AccentColor, LinearGradientMode.Horizontal))
                    e.Graphics.FillRectangle(gb, lineaAccent.ClientRectangle);
            };
            header.Controls.Add(lineaAccent);

            header.Resize += (s, e) =>
            {
                // Dejar 220px libres a la derecha para que controles como lblReloj no queden tapados
                int anchoDisponible = Math.Max(120, header.Width - titleX - 220);
                lblTitulo.Size = new Size(anchoDisponible, 28);
                if (lblSub != null)
                    lblSub.Size = new Size(anchoDisponible, 18);
            };

            return header;
        }

        public static Panel CrearTarjetaKPI(string titulo, string icono, Color colorAccent, ref Label lblValor, int width = 240)
        {
            Panel card = new Panel
            {
                Size = new Size(width, 94),
                BackColor = ThemeEngine.Pick(Color.FromArgb(255, 255, 255), Color.FromArgb(20, 32, 50)),
                Margin = new Padding(0, 0, 12, 12),
                Padding = new Padding(0)
            };

            Panel barra = new Panel
            {
                Dock = DockStyle.Left,
                Width = 4,
                BackColor = colorAccent
            };

            Label lblTitle = new Label
            {
                Text = titulo.ToUpper(),
                Font = new Font("Segoe UI", 8.25f, FontStyle.Bold),
                ForeColor = TextSecondary,
                BackColor = Color.Transparent,
                Location = new Point(14, 12),
                AutoSize = true
            };

            // Contenedor visual elegante para el icono en la esquina superior derecha
            Panel pnlIconWrap = new Panel
            {
                Size = new Size(32, 32),
                Location = new Point(card.Width - 44, 10),
                BackColor = Color.FromArgb(28, colorAccent.R, colorAccent.G, colorAccent.B),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };

            Label lblIcono = new Label
            {
                Text = icono,
                Font = CreateIconGlyphFont(icono, 13f, FontStyle.Regular),
                ForeColor = colorAccent,
                BackColor = Color.Transparent,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter
            };
            pnlIconWrap.Controls.Add(lblIcono);

            lblValor = new Label
            {
                Text = "0",
                Font = new Font("Segoe UI", 16f, FontStyle.Bold),
                ForeColor = TextPrimary,
                BackColor = Color.Transparent,
                Location = new Point(14, 38),
                Size = new Size(card.Width - 28, 48),
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true
            };

            card.Controls.Add(lblValor);
            card.Controls.Add(lblTitle);
            card.Controls.Add(pnlIconWrap);
            card.Controls.Add(barra);

            Label valLabel = lblValor;
            card.Resize += (s, e) =>
            {
                pnlIconWrap.Location = new Point(card.Width - 44, 10);
                valLabel.Size = new Size(card.Width - 28, 48);
            };

            Color normalBg = card.BackColor;
            Color hoverBg = ThemeEngine.Pick(Color.FromArgb(243, 245, 255), Color.FromArgb(28, 44, 70));

            card.MouseEnter += (s, e) => card.BackColor = hoverBg;
            card.MouseLeave += (s, e) => card.BackColor = normalBg;
            foreach (Control ctrl in card.Controls)
            {
                ctrl.MouseEnter += (s, e) => card.BackColor = hoverBg;
                ctrl.MouseLeave += (s, e) => card.BackColor = normalBg;
            }

            return card;
        }
    }

    // ==========================================
    // CONTROLES CUSTOM
    // ==========================================

    public class RoundedPanel : Panel
    {
        public int Radius { get; set; }
        public Color BorderColor { get; set; }
        public int BorderWidth { get; set; }

        private Region _currentRegion;

        public RoundedPanel()
        {
            Radius = UITheme.BorderRadius;
            BorderColor = Color.Transparent;
            BorderWidth = 0;
            this.DoubleBuffered = true;
            this.SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw, true);
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            UpdateRegion();
        }

        private void UpdateRegion()
        {
            if (this.Width <= 1 || this.Height <= 1) return;

            Rectangle rect = new Rectangle(0, 0, this.Width, this.Height);
            GraphicsPath path = CreateRoundedPath(rect, Radius);

            Region oldRegion = _currentRegion;
            _currentRegion = new Region(path);
            this.Region = _currentRegion;
            if (oldRegion != null)
            {
                oldRegion.Dispose();
            }
            path.Dispose();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (this.Width <= 1 || this.Height <= 1) return;

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle fillRect = new Rectangle(0, 0, this.Width, this.Height);
            using (GraphicsPath path = CreateRoundedPath(fillRect, Radius))
            using (SolidBrush brush = new SolidBrush(this.BackColor))
            {
                e.Graphics.FillPath(brush, path);
            }

            if (BorderWidth > 0 && BorderColor != Color.Transparent)
            {
                Rectangle borderRect = new Rectangle(0, 0, this.Width - 1, this.Height - 1);
                using (GraphicsPath borderPath = CreateRoundedPath(borderRect, Math.Max(0, Radius - 1)))
                using (Pen pen = new Pen(BorderColor, BorderWidth))
                {
                    pen.Alignment = PenAlignment.Inset;
                    e.Graphics.DrawPath(pen, borderPath);
                }
            }
        }

        private GraphicsPath CreateRoundedPath(Rectangle rect, int radius)
        {
            return UITheme.CreateRoundedPath(rect, radius);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_currentRegion != null)
                {
                    _currentRegion.Dispose();
                }
            }
            base.Dispose(disposing);
        }
    }

    public class RoundedButton : Control, IButtonControl
    {
        public int Radius { get; set; }
        public Color ButtonColor { get; set; }
        public Color HoverColor { get; set; }
        public Color PressColor { get; set; }
        public string IconText { get; set; }
        public DialogResult DialogResult { get; set; }

        private bool _isHovering = false;
        private bool _isPressed = false;
        private Region _currentRegion;

        public void NotifyDefault(bool value) { }
        public void PerformClick() { OnClick(EventArgs.Empty); }

        public RoundedButton()
        {
            Radius = UITheme.BorderRadiusSmall;
            ButtonColor = UITheme.PrimaryColor;
            HoverColor = UITheme.PrimaryLight;
            PressColor = UITheme.PrimaryDark;
            IconText = "";
            DialogResult = DialogResult.None;

            this.DoubleBuffered = true;
            this.SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw, true);
            this.Cursor = Cursors.Hand;
            this.Font = new Font("Segoe UI", 11, FontStyle.Bold);
            this.ForeColor = Color.White;
            this.Size = new Size(200, 45);
        }

        public override Color BackColor
        {
            get { return base.BackColor; }
            set
            {
                base.BackColor = value;
                if (value != Color.Transparent && value != Color.Empty)
                {
                    ButtonColor = value;
                    HoverColor = UITheme.LightenColor(value, 20);
                    PressColor = UITheme.DarkenColor(value, 15);
                    Invalidate();
                }
            }
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            UpdateRegion();
        }

        private void UpdateRegion()
        {
            if (this.Width <= 0 || this.Height <= 0) return;

            using (GraphicsPath path = CreateRoundedPath(new Rectangle(0, 0, Width, Height), Radius))
            {
                Region oldRegion = _currentRegion;
                _currentRegion = new Region(path);
                this.Region = _currentRegion;
                if (oldRegion != null)
                {
                    oldRegion.Dispose();
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            Color bg;
            Color fg;
            if (!this.Enabled)
            {
                bg = UITheme.DisabledBg;
                fg = UITheme.TextMuted;
            }
            else
            {
                bg = _isPressed ? PressColor : (_isHovering ? HoverColor : ButtonColor);
                fg = this.ForeColor;
            }

            Rectangle rect = new Rectangle(0, 0, Width, Height);
            using (GraphicsPath path = UITheme.CreateRoundedPath(rect, Radius))
            using (SolidBrush brush = new SolidBrush(bg))
            {
                e.Graphics.FillPath(brush, path);
            }

            UITheme.DrawButtonContent(e.Graphics, rect, this.Text, this.IconText, this.Font, fg, _isPressed);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _isHovering = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _isHovering = false;
            _isPressed = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            _isPressed = true;
            Invalidate();
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            _isPressed = false;
            Invalidate();
            base.OnMouseUp(e);
        }

        private GraphicsPath CreateRoundedPath(Rectangle rect, int radius)
        {
            return UITheme.CreateRoundedPath(rect, radius);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_currentRegion != null)
                {
                    _currentRegion.Dispose();
                }
            }
            base.Dispose(disposing);
        }
    }

    public class ModernTextBox : Panel
    {
        private readonly TextBox _innerTextBox;
        private readonly Label _placeholderLabel;
        private readonly Label _iconLabel;
        private readonly int _leftPadding;
        private readonly int _rightPadding = 12;

        private Color _baseBackColor = ThemeEngine.Pick(Color.FromArgb(241, 245, 249), Color.FromArgb(44, 55, 74));
        private Color _focusBorderColor = UITheme.PrimaryColor;

        public string PlaceholderText { get; set; }

        public new string Text
        {
            get { return _innerTextBox.Text; }
            set { _innerTextBox.Text = value; UpdatePlaceholder(); }
        }

        public bool UseSystemPasswordChar
        {
            get { return _innerTextBox.UseSystemPasswordChar; }
            set { _innerTextBox.UseSystemPasswordChar = value; }
        }

        public bool ReadOnly
        {
            get { return _innerTextBox.ReadOnly; }
            set { _innerTextBox.ReadOnly = value; }
        }

        public int MaxLength
        {
            get { return _innerTextBox.MaxLength; }
            set { _innerTextBox.MaxLength = value; }
        }

        public TextBox InnerTextBox { get { return _innerTextBox; } }

        public new event EventHandler TextChanged
        {
            add { _innerTextBox.TextChanged += value; }
            remove { _innerTextBox.TextChanged -= value; }
        }

        public event KeyEventHandler InnerKeyDown
        {
            add { _innerTextBox.KeyDown += value; }
            remove { _innerTextBox.KeyDown -= value; }
        }

        public ModernTextBox(string placeholder = "", string iconText = "")
        {
            PlaceholderText = placeholder;
            this.Height = 42;
            this.BackColor = _baseBackColor;
            this.Margin = Padding.Empty;
            this.Padding = Padding.Empty;
            this.DoubleBuffered = true;
            this.SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

            _leftPadding = !string.IsNullOrEmpty(iconText) ? 38 : 12;

            _iconLabel = null;
            if (!string.IsNullOrEmpty(iconText))
            {
                _iconLabel = new Label
                {
                    Text = iconText,
                    Font = new Font("Segoe UI Emoji", 11),
                    ForeColor = UITheme.TextMuted,
                    BackColor = _baseBackColor,
                    Location = new Point(10, 10),
                    AutoSize = true
                };
                this.Controls.Add(_iconLabel);
            }

            _innerTextBox = new TextBox
            {
                BorderStyle = BorderStyle.None,
                BackColor = _baseBackColor,
                ForeColor = UITheme.TextPrimary,
                Font = new Font("Segoe UI", 11),
                Location = new Point(_leftPadding, 11),
                Width = 120
            };
            _innerTextBox.GotFocus += (s, e) => { UpdatePlaceholder(); Invalidate(); };
            _innerTextBox.LostFocus += (s, e) => { UpdatePlaceholder(); Invalidate(); };
            _innerTextBox.TextChanged += (s, e) => { UpdatePlaceholder(); };

            _placeholderLabel = new Label
            {
                Text = placeholder,
                Font = new Font("Segoe UI", 11),
                ForeColor = UITheme.TextMuted,
                BackColor = _baseBackColor,
                AutoSize = false,
                Location = new Point(_leftPadding, 10),
                Size = new Size(120, 20),
                TextAlign = ContentAlignment.MiddleLeft,
                Cursor = Cursors.IBeam
            };
            _placeholderLabel.Click += (s, e) => _innerTextBox.Focus();

            this.Controls.Add(_innerTextBox);
            this.Controls.Add(_placeholderLabel);
            this.Resize += (s, e) => LayoutInnerControls();

            LayoutInnerControls();
            UpdatePlaceholder();
        }

        public void SetBaseColor(Color color)
        {
            _baseBackColor = color;
            this.BackColor = color;
            _innerTextBox.BackColor = color;
            _placeholderLabel.BackColor = color;
            if (_iconLabel != null) _iconLabel.BackColor = color;
        }

        private void UpdatePlaceholder()
        {
            _placeholderLabel.Visible = string.IsNullOrEmpty(_innerTextBox.Text) && !_innerTextBox.Focused;
        }

        private void LayoutInnerControls()
        {
            int availableWidth = Math.Max(60, this.Width - _leftPadding - _rightPadding);
            int textHeight = TextRenderer.MeasureText("Ag", _innerTextBox.Font).Height;
            int y = Math.Max(4, (this.Height - textHeight) / 2 - 1);

            _innerTextBox.Location = new Point(_leftPadding, y + 1);
            _innerTextBox.Size = new Size(availableWidth, textHeight + 2);

            _placeholderLabel.Location = new Point(_leftPadding, y);
            _placeholderLabel.Size = new Size(availableWidth, textHeight + 3);

            if (_iconLabel != null)
            {
                int iconY = Math.Max(4, (this.Height - _iconLabel.PreferredHeight) / 2);
                _iconLabel.Location = new Point(10, iconY);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            if (_innerTextBox.Focused)
            {
                using (Pen pen = new Pen(_focusBorderColor, 2))
                {
                    e.Graphics.DrawLine(pen, 0, this.Height - 1, this.Width, this.Height - 1);
                }
            }
        }

        public new bool Focus()
        {
            return _innerTextBox.Focus();
        }

        public void Clear()
        {
            _innerTextBox.Clear();
        }

        public void SelectAll()
        {
            _innerTextBox.SelectAll();
        }
    }

    public class SidebarItem : Panel
    {
        private const int ItemHeight = 50;
        private const int AccentWidth = 4;
        private const int IconColumnWidth = 40;
        private const int IconLeft = 14;
        private const int TextGap = 8;
        private const int RightPad = 10;

        public string IconText { get; set; }
        public string LabelText { get; set; }
        public bool IsActive { get; set; }
        public bool IsDangerStyle { get; private set; }
        public new Action OnClick { get; set; }

        private Label _iconLabel;
        private Label _textLabel;
        private Panel _accentBar;
        private Color _normalBg;
        private Color _hoverBg;

        public SidebarItem(string icon, string text, Action onClick, bool isActive = false, bool dangerStyle = false)
        {
            IconText = icon;
            LabelText = text;
            OnClick = onClick;
            IsActive = isActive;
            IsDangerStyle = dangerStyle;

            UITheme.SetDoubleBuffered(this, true);
            this.Height = ItemHeight;
            this.Width = 200;
            this.Margin = new Padding(0, 0, 0, 6);
            this.Cursor = Cursors.Hand;

            if (dangerStyle)
            {
                _hoverBg = UITheme.SidebarDangerHover;
                _normalBg = Color.Transparent;
            }
            else
            {
                _hoverBg = UITheme.SidebarHover;
                _normalBg = isActive ? UITheme.SidebarActiveBg : Color.Transparent;
            }

            this.BackColor = _normalBg;

            _accentBar = new Panel
            {
                Dock = DockStyle.Left,
                Width = AccentWidth,
                BackColor = isActive ? UITheme.AccentColor : Color.Transparent,
                Cursor = Cursors.Hand
            };

            _iconLabel = new Label
            {
                Text = icon,
                Font = UITheme.CreateIconGlyphFont(icon, 14f, FontStyle.Regular),
                ForeColor = isActive ? UITheme.AccentColor : UITheme.TextSecondary,
                BackColor = Color.Transparent,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Cursor = Cursors.Hand,
                UseMnemonic = false
            };

            _textLabel = new Label
            {
                Text = text,
                Font = new Font("Segoe UI", 10.25f, isActive ? FontStyle.Bold : FontStyle.Regular),
                ForeColor = isActive ? UITheme.TextPrimary : UITheme.TextSecondary,
                BackColor = Color.Transparent,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleLeft,
                Cursor = Cursors.Hand,
                AutoEllipsis = true,
                UseMnemonic = false
            };

            this.Controls.Add(_textLabel);
            this.Controls.Add(_iconLabel);
            this.Controls.Add(_accentBar);

            this.Click += (s, e) => InvokeClick();
            _iconLabel.Click += (s, e) => InvokeClick();
            _textLabel.Click += (s, e) => InvokeClick();
            _accentBar.Click += (s, e) => InvokeClick();

            EventHandler onEnter = (s, e) => ApplyHoverVisual();
            EventHandler onLeave = (s, e) => HandleMouseLeaveChild();

            this.MouseEnter += onEnter;
            _iconLabel.MouseEnter += onEnter;
            _textLabel.MouseEnter += onEnter;
            _accentBar.MouseEnter += onEnter;

            this.MouseLeave += onLeave;
            _iconLabel.MouseLeave += onLeave;
            _textLabel.MouseLeave += onLeave;
            _accentBar.MouseLeave += onLeave;

            this.Resize += (s, e) => LayoutItem();
            LayoutItem();
        }

        private void InvokeClick()
        {
            if (OnClick != null)
                OnClick();
        }

        private void HandleMouseLeaveChild()
        {
            Point pt = PointToClient(Control.MousePosition);
            if (!ClientRectangle.Contains(pt))
                ApplyIdleBackground();
        }

        private void ApplyHoverVisual()
        {
            if (IsActive) return;
            this.BackColor = _hoverBg;
            if (IsDangerStyle)
                _accentBar.BackColor = Color.FromArgb(180, UITheme.DangerColor.R, UITheme.DangerColor.G, UITheme.DangerColor.B);
            else
                _accentBar.BackColor = Color.FromArgb(90, UITheme.AccentColor.R, UITheme.AccentColor.G, UITheme.AccentColor.B);
        }

        private void ApplyIdleBackground()
        {
            if (IsActive)
            {
                this.BackColor = IsDangerStyle ? Color.Transparent : UITheme.SidebarActiveBg;
                _accentBar.BackColor = UITheme.AccentColor;
            }
            else
            {
                this.BackColor = _normalBg;
                _accentBar.BackColor = Color.Transparent;
            }
        }

        private void LayoutItem()
        {
            int textLeft = IconLeft + IconColumnWidth + TextGap;
            int textW = Math.Max(48, Width - textLeft - RightPad);
            _iconLabel.SetBounds(IconLeft, 0, IconColumnWidth, Height);
            _textLabel.SetBounds(textLeft, 0, textW, Height);
        }

        public void SetActive(bool active)
        {
            IsActive = active;
            _accentBar.BackColor = active ? UITheme.AccentColor : Color.Transparent;
            _iconLabel.ForeColor = active ? UITheme.AccentColor : UITheme.TextSecondary;
            _textLabel.ForeColor = active ? UITheme.TextPrimary : UITheme.TextSecondary;
            _textLabel.Font = new Font("Segoe UI", 10.25f, active ? FontStyle.Bold : FontStyle.Regular);

            if (IsDangerStyle)
            {
                _normalBg = Color.Transparent;
                this.BackColor = Color.Transparent;
            }
            else
            {
                _normalBg = active ? UITheme.SidebarActiveBg : Color.Transparent;
                this.BackColor = active ? UITheme.SidebarActiveBg : Color.Transparent;
            }
        }
    }

    /// <summary>
    /// Label que NO pinta fondo: solo dibuja texto.
    /// Funciona correctamente sobre RoundedPanel y cualquier control con OnPaint custom.
    /// </summary>
    public class TransparentLabel : Control
    {
        private ContentAlignment _textAlign = ContentAlignment.TopLeft;
        private bool _useCompatibleTextRendering = false;

        public ContentAlignment TextAlign
        {
            get { return _textAlign; }
            set { _textAlign = value; Invalidate(); }
        }

        public bool UseCompatibleTextRendering
        {
            get { return _useCompatibleTextRendering; }
            set { _useCompatibleTextRendering = value; Invalidate(); }
        }

        public TransparentLabel()
        {
            SetStyle(
                ControlStyles.SupportsTransparentBackColor |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint, true);
            this.BackColor = Color.Transparent;
            this.TabStop = false;
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x20; // WS_EX_TRANSPARENT
                return cp;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (string.IsNullOrEmpty(this.Text)) return;

            TextFormatFlags flags = TextFormatFlags.Default;

            // Horizontal
            if (_textAlign == ContentAlignment.TopCenter ||
                _textAlign == ContentAlignment.MiddleCenter ||
                _textAlign == ContentAlignment.BottomCenter)
                flags |= TextFormatFlags.HorizontalCenter;
            else if (_textAlign == ContentAlignment.TopRight ||
                     _textAlign == ContentAlignment.MiddleRight ||
                     _textAlign == ContentAlignment.BottomRight)
                flags |= TextFormatFlags.Right;

            // Vertical
            if (_textAlign == ContentAlignment.MiddleLeft ||
                _textAlign == ContentAlignment.MiddleCenter ||
                _textAlign == ContentAlignment.MiddleRight)
                flags |= TextFormatFlags.VerticalCenter;
            else if (_textAlign == ContentAlignment.BottomLeft ||
                     _textAlign == ContentAlignment.BottomCenter ||
                     _textAlign == ContentAlignment.BottomRight)
                flags |= TextFormatFlags.Bottom;

            TextRenderer.DrawText(e.Graphics, this.Text, this.Font,
                this.ClientRectangle, this.ForeColor, flags);
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            if (this.AutoSize) CalculateAutoSize();
            Invalidate();
        }

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            if (this.AutoSize) CalculateAutoSize();
            Invalidate();
        }

        private void CalculateAutoSize()
        {
            if (!this.AutoSize) return;
            Size textSize = TextRenderer.MeasureText(this.Text, this.Font);
            this.Size = new Size(textSize.Width + 2, textSize.Height);
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            Size textSize = TextRenderer.MeasureText(this.Text, this.Font);
            return new Size(textSize.Width + 2, textSize.Height);
        }
    }
}