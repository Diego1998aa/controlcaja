using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using SistemaPOS.Data;
using SistemaPOS.Helpers;
using SistemaPOS.Models;
using SistemaPOS.Services;

namespace SistemaPOS.Forms
{
    public partial class LoginForm : Form
    {
        private TextBox txtUsuario;
        private TextBox txtContraseña;
        private FuturisticButton btnIniciarSesion;
        private Button btnVerClave;
        private Label lblError;
        private Label lblReloj;
        private Panel pnlHero;
        private Panel pnlCardDerecha;
        private RoundedPanel wrapUsuario;
        private RoundedPanel wrapContraseña;
        private Panel icoUsuario;
        private Panel icoClave;
        private Timer animTimer;

        private bool autenticando = false;
        private bool usuarioFocused = false;
        private bool claveFocused = false;
        private float scanProgress = 0f;
        private float pulsePhase = 0f;
        private string ultimoSegundo = "";

        private const int FormWidth = 900;
        private const int FormHeight = 540;
        private const int HeroWidth = 380;

        // Paleta Futurista Dark Glass & Neon Cyan/Blue
        private static readonly Color BgDeep = Color.FromArgb(7, 11, 22);
        private static readonly Color HeroBgStart = Color.FromArgb(10, 17, 34);
        private static readonly Color HeroBgEnd = Color.FromArgb(6, 10, 20);
        private static readonly Color CardBgStart = Color.FromArgb(15, 22, 41);
        private static readonly Color CardBgEnd = Color.FromArgb(10, 15, 28);

        private static readonly Color NeonCyan = Color.FromArgb(6, 182, 212);
        private static readonly Color NeonCyanBright = Color.FromArgb(34, 211, 238);
        private static readonly Color ElectricBlue = Color.FromArgb(37, 99, 235);
        private static readonly Color ElectricBlueLight = Color.FromArgb(59, 130, 246);
        private static readonly Color NeonViolet = Color.FromArgb(139, 92, 246);
        private static readonly Color EmeraldGlow = Color.FromArgb(16, 185, 129);

        private static readonly Color InputBg = Color.FromArgb(20, 30, 52);
        private static readonly Color InputFocusBg = Color.FromArgb(24, 37, 64);
        private static readonly Color InputBorder = Color.FromArgb(38, 53, 84);
        private static readonly Color InputFocusBorder = NeonCyanBright;
        private static readonly Color TextLabelColor = Color.FromArgb(148, 163, 184);

        public LoginForm()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Text = "ZyncPOS - Control de Caja y Ventas";
            UITheme.AplicarIcono(this);
            this.AutoScaleMode = AutoScaleMode.None;
            this.ClientSize = new Size(FormWidth, FormHeight);
            this.MinimumSize = new Size(FormWidth, FormHeight);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = BgDeep;
            this.FormBorderStyle = FormBorderStyle.None;
            this.MaximizeBox = false;
            this.DoubleBuffered = true;
            this.Opacity = 0.0;

            // Esquinas redondeadas reales de la ventana
            this.Region = new Region(UITheme.CreateRoundedPath(new Rectangle(0, 0, FormWidth, FormHeight), 18));

            // Contenedor raíz con borde luminoso degradado
            Panel rootPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = BgDeep,
                Padding = new Padding(1)
            };
            UITheme.SetDoubleBuffered(rootPanel, true);
            rootPanel.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle rect = new Rectangle(0, 0, rootPanel.Width - 1, rootPanel.Height - 1);
                using (GraphicsPath path = UITheme.CreateRoundedPath(rect, 18))
                using (LinearGradientBrush borderBrush = new LinearGradientBrush(
                    rect,
                    Color.FromArgb(140, NeonCyanBright),
                    Color.FromArgb(110, NeonViolet),
                    LinearGradientMode.ForwardDiagonal))
                using (Pen pen = new Pen(borderBrush, 1.5f))
                {
                    e.Graphics.DrawPath(pen, path);
                }
            };
            this.Controls.Add(rootPanel);

            // ========================================================
            // PANEL IZQUIERDO: HERO FUTURISTA & HUD (380px)
            // ========================================================
            pnlHero = new Panel
            {
                Location = new Point(1, 1),
                Size = new Size(HeroWidth, FormHeight - 2),
                BackColor = HeroBgStart
            };
            UITheme.SetDoubleBuffered(pnlHero, true);
            pnlHero.Paint += PnlHero_Paint;
            EnableDrag(pnlHero);
            rootPanel.Controls.Add(pnlHero);

            // Barra superior de estado HUD en Hero
            Panel hudTop = new Panel
            {
                Location = new Point(28, 22),
                Size = new Size(HeroWidth - 56, 26),
                BackColor = Color.Transparent
            };
            UITheme.SetDoubleBuffered(hudTop, true);
            EnableDrag(hudTop);

            Panel badgeOnline = new Panel
            {
                Location = new Point(0, 2),
                Size = new Size(138, 22),
                BackColor = Color.Transparent
            };
            UITheme.SetDoubleBuffered(badgeOnline, true);
            badgeOnline.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                Rectangle r = new Rectangle(0, 0, badgeOnline.Width - 1, badgeOnline.Height - 1);
                using (GraphicsPath p = UITheme.CreateRoundedPath(r, 11))
                using (SolidBrush bg = new SolidBrush(Color.FromArgb(16, 40, 56)))
                using (Pen border = new Pen(Color.FromArgb(80, NeonCyan), 1f))
                {
                    e.Graphics.FillPath(bg, p);
                    e.Graphics.DrawPath(border, p);
                }

                // Punto pulsante
                float pulse = (float)(0.5 + 0.5 * Math.Sin(pulsePhase));
                int glowAlpha = (int)(55 + 95 * pulse);
                using (SolidBrush glow = new SolidBrush(Color.FromArgb(glowAlpha, EmeraldGlow)))
                {
                    e.Graphics.FillEllipse(glow, 7, 5, 12, 12);
                }
                using (SolidBrush dot = new SolidBrush(Color.FromArgb(52, 211, 153)))
                {
                    e.Graphics.FillEllipse(dot, 10, 8, 6, 6);
                }
                using (Font f = new Font("Segoe UI", 7.2f, FontStyle.Bold))
                using (SolidBrush txt = new SolidBrush(Color.FromArgb(165, 243, 252)))
                {
                    e.Graphics.DrawString("TERMINAL ACTIVO", f, txt, 22, 4);
                }
            };
            hudTop.Controls.Add(badgeOnline);

            lblReloj = new Label
            {
                Text = DateTime.Now.ToString("HH:mm:ss"),
                Font = new Font("Consolas", 9.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(148, 163, 184),
                Location = new Point(hudTop.Width - 90, 3),
                Size = new Size(90, 20),
                TextAlign = ContentAlignment.MiddleRight,
                BackColor = Color.Transparent
            };
            hudTop.Controls.Add(lblReloj);
            pnlHero.Controls.Add(hudTop);

            // Logo oficial de Urbanzync en contenedor HUD futurista
            Image logoEmpresa = UITheme.CargarLogoEmpresa();
            Panel logoFrame = new Panel
            {
                Location = new Point(28, 60),
                Size = new Size(204, 78),
                BackColor = Color.Transparent
            };
            UITheme.SetDoubleBuffered(logoFrame, true);
            logoFrame.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle r = new Rectangle(1, 1, logoFrame.Width - 3, logoFrame.Height - 3);
                using (GraphicsPath p = UITheme.CreateRoundedPath(r, 14))
                using (LinearGradientBrush bg = new LinearGradientBrush(
                    r,
                    Color.FromArgb(220, 14, 26, 48),
                    Color.FromArgb(220, 10, 18, 34),
                    LinearGradientMode.Vertical))
                using (LinearGradientBrush brd = new LinearGradientBrush(
                    r,
                    Color.FromArgb(150, NeonCyanBright),
                    Color.FromArgb(90, ElectricBlue),
                    LinearGradientMode.ForwardDiagonal))
                using (Pen pen = new Pen(brd, 1.2f))
                {
                    e.Graphics.FillPath(bg, p);
                    e.Graphics.DrawPath(pen, p);
                }

                // Esquineros HUD sutiles
                using (Pen hudPen = new Pen(NeonCyanBright, 2f))
                {
                    int c = 10;
                    e.Graphics.DrawLine(hudPen, 0, c, 0, 2);
                    e.Graphics.DrawLine(hudPen, 2, 0, c, 0);

                    e.Graphics.DrawLine(hudPen, logoFrame.Width - c, logoFrame.Height - 1, logoFrame.Width - 2, logoFrame.Height - 1);
                    e.Graphics.DrawLine(hudPen, logoFrame.Width - 1, logoFrame.Height - c, logoFrame.Width - 1, logoFrame.Height - 2);
                }
            };
            EnableDrag(logoFrame);

            if (logoEmpresa != null)
            {
                PictureBox picLogo = new PictureBox
                {
                    Image = logoEmpresa,
                    SizeMode = PictureBoxSizeMode.Zoom,
                    Location = new Point(16, 12),
                    Size = new Size(logoFrame.Width - 32, logoFrame.Height - 24),
                    BackColor = Color.Transparent
                };
                EnableDrag(picLogo);
                logoFrame.Controls.Add(picLogo);
            }
            else
            {
                Label lblFallbackLogo = new Label
                {
                    Text = "ZYNCPOS",
                    Font = new Font("Segoe UI", 16f, FontStyle.Bold),
                    ForeColor = NeonCyanBright,
                    Dock = DockStyle.Fill,
                    TextAlign = ContentAlignment.MiddleCenter,
                    BackColor = Color.Transparent
                };
                EnableDrag(lblFallbackLogo);
                logoFrame.Controls.Add(lblFallbackLogo);
            }
            pnlHero.Controls.Add(logoFrame);

            // Badge versión al lado del logo
            Panel versionBadge = new Panel
            {
                Location = new Point(244, 84),
                Size = new Size(108, 28),
                BackColor = Color.Transparent
            };
            versionBadge.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                Rectangle r = new Rectangle(0, 0, versionBadge.Width - 1, versionBadge.Height - 1);
                using (GraphicsPath p = UITheme.CreateRoundedPath(r, 8))
                using (SolidBrush bg = new SolidBrush(Color.FromArgb(18, 30, 52)))
                using (Pen pen = new Pen(Color.FromArgb(55, 78, 118), 1f))
                {
                    e.Graphics.FillPath(bg, p);
                    e.Graphics.DrawPath(pen, p);
                }
                using (Font f = new Font("Segoe UI", 7.5f, FontStyle.Bold))
                using (SolidBrush txt = new SolidBrush(Color.FromArgb(165, 180, 210)))
                {
                    e.Graphics.DrawString("POS • DTE v2.0", f, txt, 11, 7);
                }
            };
            pnlHero.Controls.Add(versionBadge);

            // Nombre de la empresa configurada
            string nombreEmpresa = DatabaseHelper.GetConfiguracion("NombreEmpresa");
            if (string.IsNullOrWhiteSpace(nombreEmpresa))
            {
                nombreEmpresa = "ZyncPOS";
            }

            Label lblEmpresa = new Label
            {
                Text = nombreEmpresa,
                Font = new Font("Segoe UI", 18.5f, FontStyle.Bold),
                ForeColor = Color.White,
                Location = new Point(28, 148),
                Size = new Size(HeroWidth - 56, 34),
                BackColor = Color.Transparent
            };
            EnableDrag(lblEmpresa);
            pnlHero.Controls.Add(lblEmpresa);

            Label lblSlogan = new Label
            {
                Text = "Punto de Venta Inteligente, Inventario y DTE Chile",
                Font = new Font("Segoe UI", 9f),
                ForeColor = NeonCyanBright,
                Location = new Point(28, 182),
                Size = new Size(HeroWidth - 56, 20),
                BackColor = Color.Transparent
            };
            EnableDrag(lblSlogan);
            pnlHero.Controls.Add(lblSlogan);

            // Separador con degradado luminoso
            Panel sepBar = new Panel
            {
                Location = new Point(28, 210),
                Size = new Size(HeroWidth - 56, 2),
                BackColor = Color.Transparent
            };
            sepBar.Paint += (s, e) =>
            {
                using (LinearGradientBrush b = new LinearGradientBrush(
                    sepBar.ClientRectangle,
                    NeonCyanBright,
                    Color.FromArgb(20, 40, 70),
                    LinearGradientMode.Horizontal))
                {
                    e.Graphics.FillRectangle(b, sepBar.ClientRectangle);
                }
            };
            pnlHero.Controls.Add(sepBar);

            // Tarjetas Glass de Características con íconos vectoriales GDI+
            int cardY = 226;
            CrearTarjetaFeature(pnlHero, FeatureIconType.Bolt, "Punto de Venta y Cobros Rápidos",
                Data.DatabaseHelper.EsModoControlInterno() ? "Comprobante interno, efectivo y tarjetas" : "Boleta, factura, efectivo y tarjetas", cardY);
            cardY += 58;
            CrearTarjetaFeature(pnlHero, FeatureIconType.Box, "Gestión de Inventario y Stock", "Alertas de stock mínimo y vencimientos", cardY);
            cardY += 58;
            CrearTarjetaFeature(pnlHero, FeatureIconType.Chart, "Arqueo de Turnos y Auditoría", "Apertura, cierre de caja y reportes", cardY);

            // Pastilla de roles autorizados (con chips de color limpios, sin emojis rotos)
            Panel pnlRoles = new Panel
            {
                Location = new Point(28, 408),
                Size = new Size(HeroWidth - 56, 68),
                BackColor = Color.Transparent
            };
            UITheme.SetDoubleBuffered(pnlRoles, true);
            pnlRoles.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

                Rectangle r = new Rectangle(0, 0, pnlRoles.Width - 1, pnlRoles.Height - 1);
                using (GraphicsPath p = UITheme.CreateRoundedPath(r, 12))
                using (SolidBrush bg = new SolidBrush(Color.FromArgb(180, 15, 25, 45)))
                using (Pen border = new Pen(Color.FromArgb(42, 66, 102), 1f))
                {
                    e.Graphics.FillPath(bg, p);
                    e.Graphics.DrawPath(border, p);
                }

                using (Font fTit = new Font("Segoe UI", 7.2f, FontStyle.Bold))
                using (SolidBrush bTit = new SolidBrush(Color.FromArgb(120, 140, 175)))
                {
                    e.Graphics.DrawString("ROLES CON ACCESO AL TERMINAL", fTit, bTit, 14, 10);
                }

                // Dibujar 3 chips limpios
                DrawRoleChip(e.Graphics, "Supervisor", NeonCyanBright, 14, 33, 96);
                DrawRoleChip(e.Graphics, "Cajera", Color.FromArgb(96, 165, 250), 118, 33, 82);
                DrawRoleChip(e.Graphics, "Vendedor", Color.FromArgb(52, 211, 153), 208, 33, 96);
            };
            pnlHero.Controls.Add(pnlRoles);

            // Pie de página del Hero
            Panel pnlHeroStatus = new Panel
            {
                Location = new Point(28, 494),
                Size = new Size(HeroWidth - 56, 24),
                BackColor = Color.Transparent
            };
            pnlHeroStatus.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                using (SolidBrush glow = new SolidBrush(Color.FromArgb(70, EmeraldGlow)))
                {
                    e.Graphics.FillEllipse(glow, 0, 5, 12, 12);
                }
                using (SolidBrush dot = new SolidBrush(Color.FromArgb(52, 211, 153)))
                {
                    e.Graphics.FillEllipse(dot, 3, 8, 6, 6);
                }
                using (Font f = new Font("Segoe UI", 8f))
                using (SolidBrush b = new SolidBrush(Color.FromArgb(115, 140, 175)))
                {
                    e.Graphics.DrawString("SQLite Conectada  •  ZyncPOS by Urbanzync SpA", f, b, 17, 4);
                }
            };
            pnlHero.Controls.Add(pnlHeroStatus);

            // ========================================================
            // PANEL DERECHO: FORMULARIO DE ACCESO (518px)
            // ========================================================
            pnlCardDerecha = new Panel
            {
                Location = new Point(HeroWidth + 1, 1),
                Size = new Size(FormWidth - HeroWidth - 2, FormHeight - 2),
                BackColor = CardBgStart
            };
            UITheme.SetDoubleBuffered(pnlCardDerecha, true);
            pnlCardDerecha.Paint += PnlCardDerecha_Paint;
            EnableDrag(pnlCardDerecha);
            rootPanel.Controls.Add(pnlCardDerecha);

            // Barra superior de ventana (Minimizar y Cerrar)
            Panel topBar = new Panel
            {
                Location = new Point(0, 0),
                Size = new Size(pnlCardDerecha.Width, 40),
                BackColor = Color.Transparent
            };
            EnableDrag(topBar);

            Button btnMin = new Button
            {
                Text = "─",
                Size = new Size(36, 28),
                Location = new Point(topBar.Width - 82, 8),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = UITheme.TextMuted,
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand,
                TabStop = false
            };
            btnMin.FlatAppearance.BorderSize = 0;
            btnMin.FlatAppearance.MouseOverBackColor = Color.FromArgb(30, 44, 70);
            btnMin.MouseEnter += (s, e) => btnMin.ForeColor = Color.White;
            btnMin.MouseLeave += (s, e) => btnMin.ForeColor = UITheme.TextMuted;
            btnMin.Click += (s, e) => this.WindowState = FormWindowState.Minimized;
            topBar.Controls.Add(btnMin);

            Button btnClose = new Button
            {
                Text = "✕",
                Size = new Size(36, 28),
                Location = new Point(topBar.Width - 42, 8),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = UITheme.TextMuted,
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand,
                TabStop = false
            };
            btnClose.FlatAppearance.BorderSize = 0;
            btnClose.FlatAppearance.MouseOverBackColor = UITheme.DangerColor;
            btnClose.MouseEnter += (s, e) => btnClose.ForeColor = Color.White;
            btnClose.MouseLeave += (s, e) => btnClose.ForeColor = UITheme.TextMuted;
            btnClose.Click += (s, e) => this.Close();
            topBar.Controls.Add(btnClose);
            pnlCardDerecha.Controls.Add(topBar);

            int formLeft = 52;
            int formInputWidth = pnlCardDerecha.Width - (formLeft * 2); // 414px

            // Pill Badge superior del formulario
            Panel securityPill = new Panel
            {
                Location = new Point(formLeft, 36),
                Size = new Size(216, 22),
                BackColor = Color.Transparent
            };
            securityPill.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                Rectangle r = new Rectangle(0, 0, securityPill.Width - 1, securityPill.Height - 1);
                using (GraphicsPath p = UITheme.CreateRoundedPath(r, 11))
                using (SolidBrush bg = new SolidBrush(Color.FromArgb(16, 36, 56)))
                using (Pen pen = new Pen(Color.FromArgb(80, NeonCyan), 1f))
                {
                    e.Graphics.FillPath(bg, p);
                    e.Graphics.DrawPath(pen, p);
                }
                using (Font f = new Font("Segoe UI", 7f, FontStyle.Bold))
                using (SolidBrush txt = new SolidBrush(NeonCyanBright))
                {
                    e.Graphics.DrawString("ACCESO SEGURO  •  TERMINAL DE CAJA", f, txt, 12, 4);
                }
            };
            pnlCardDerecha.Controls.Add(securityPill);

            // Encabezado del Formulario
            Label lblCardTitle = new Label
            {
                Text = "Bienvenido a ZyncPOS",
                Font = new Font("Segoe UI", 20f, FontStyle.Bold),
                ForeColor = Color.White,
                Location = new Point(formLeft - 2, 64),
                Size = new Size(formInputWidth + 10, 38),
                BackColor = Color.Transparent
            };
            pnlCardDerecha.Controls.Add(lblCardTitle);

            Label lblCardSubtitle = new Label
            {
                Text = "Ingresa tus credenciales para iniciar tu turno de caja",
                Font = new Font("Segoe UI", 9.5f),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(formLeft, 104),
                Size = new Size(formInputWidth, 20),
                BackColor = Color.Transparent
            };
            pnlCardDerecha.Controls.Add(lblCardSubtitle);

            // ----------------------------------------------------
            // CAMPO: USUARIO
            // ----------------------------------------------------
            Label lblUsuario = new Label
            {
                Text = "NOMBRE DE USUARIO",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                ForeColor = TextLabelColor,
                Location = new Point(formLeft, 142),
                AutoSize = true,
                BackColor = Color.Transparent
            };
            pnlCardDerecha.Controls.Add(lblUsuario);

            wrapUsuario = CrearContenedorInput(formLeft, 164, formInputWidth, 46);
            icoUsuario = new Panel
            {
                Location = new Point(10, 11),
                Size = new Size(24, 24),
                BackColor = Color.Transparent
            };
            icoUsuario.Paint += (s, e) => DrawUserVectorIcon(e.Graphics, usuarioFocused ? NeonCyanBright : UITheme.TextSecondary);
            wrapUsuario.Controls.Add(icoUsuario);

            txtUsuario = new TextBox
            {
                Location = new Point(40, 12),
                Size = new Size(formInputWidth - 54, 24),
                BorderStyle = BorderStyle.None,
                BackColor = InputBg,
                ForeColor = UITheme.TextPrimary,
                Font = new Font("Segoe UI", 11f)
            };
            txtUsuario.TextChanged += (s, e) => ResetearEstadoError();
            txtUsuario.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    txtContraseña.Focus();
                    e.SuppressKeyPress = true;
                }
            };
            HookFocus(txtUsuario, wrapUsuario, icoUsuario, true);
            wrapUsuario.Controls.Add(txtUsuario);
            pnlCardDerecha.Controls.Add(wrapUsuario);

            // ----------------------------------------------------
            // CAMPO: CONTRASEÑA
            // ----------------------------------------------------
            Label lblClave = new Label
            {
                Text = "CONTRASEÑA",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                ForeColor = TextLabelColor,
                Location = new Point(formLeft, 224),
                AutoSize = true,
                BackColor = Color.Transparent
            };
            pnlCardDerecha.Controls.Add(lblClave);

            wrapContraseña = CrearContenedorInput(formLeft, 246, formInputWidth, 46);
            icoClave = new Panel
            {
                Location = new Point(10, 11),
                Size = new Size(24, 24),
                BackColor = Color.Transparent
            };
            icoClave.Paint += (s, e) => DrawLockVectorIcon(e.Graphics, claveFocused ? NeonCyanBright : UITheme.TextSecondary);
            wrapContraseña.Controls.Add(icoClave);

            txtContraseña = new TextBox
            {
                Location = new Point(40, 12),
                Size = new Size(formInputWidth - 92, 24),
                BorderStyle = BorderStyle.None,
                BackColor = InputBg,
                ForeColor = UITheme.TextPrimary,
                Font = new Font("Segoe UI", 11f),
                UseSystemPasswordChar = true
            };
            txtContraseña.TextChanged += (s, e) => ResetearEstadoError();
            txtContraseña.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    BtnIniciarSesion_Click(s, e);
                    e.SuppressKeyPress = true;
                }
            };
            HookFocus(txtContraseña, wrapContraseña, icoClave, false);

            btnVerClave = new Button
            {
                Text = "",
                Size = new Size(38, 40),
                Location = new Point(formInputWidth - 44, 3),
                FlatStyle = FlatStyle.Flat,
                ForeColor = UITheme.TextSecondary,
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand,
                TabStop = false
            };
            btnVerClave.FlatAppearance.BorderSize = 0;
            btnVerClave.FlatAppearance.MouseOverBackColor = Color.FromArgb(35, 52, 82);
            btnVerClave.Paint += (s, e) =>
            {
                Color c = txtContraseña.UseSystemPasswordChar ? UITheme.TextSecondary : NeonCyanBright;
                DrawEyeVectorIcon(e.Graphics, c, !txtContraseña.UseSystemPasswordChar);
            };
            btnVerClave.Click += BtnVerClave_Click;

            wrapContraseña.Controls.Add(txtContraseña);
            wrapContraseña.Controls.Add(btnVerClave);
            pnlCardDerecha.Controls.Add(wrapContraseña);

            // Mensaje de Error
            lblError = new Label
            {
                Text = string.Empty,
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
                ForeColor = UITheme.DangerColor,
                Location = new Point(formLeft, 298),
                Size = new Size(formInputWidth, 24),
                TextAlign = ContentAlignment.MiddleLeft,
                BackColor = Color.Transparent,
                Visible = false
            };
            pnlCardDerecha.Controls.Add(lblError);

            // Botón de Inicio de Sesión Futurista con Degradado Cyan -> Blue
            btnIniciarSesion = new FuturisticButton
            {
                Text = "INICIAR SESIÓN   →",
                Size = new Size(formInputWidth, 50),
                Location = new Point(formLeft, 328),
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ButtonColor = NeonCyan,
                GradientEndColor = ElectricBlue,
                HoverColor = NeonCyanBright,
                HoverEndColor = ElectricBlueLight,
                PressColor = Color.FromArgb(8, 145, 178),
                Radius = 12
            };
            btnIniciarSesion.Click += BtnIniciarSesion_Click;
            pnlCardDerecha.Controls.Add(btnIniciarSesion);

            // Tarjeta de acceso rápido futurista
            RoundedPanel pnlHint = new RoundedPanel
            {
                Location = new Point(formLeft, 398),
                Size = new Size(formInputWidth, 64),
                BackColor = Color.FromArgb(16, 25, 44),
                BorderColor = Color.FromArgb(36, 56, 86),
                BorderWidth = 1,
                Radius = 12,
                Cursor = Cursors.Hand
            };

            Panel icoHint = new Panel
            {
                Location = new Point(14, 17),
                Size = new Size(30, 30),
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand
            };
            icoHint.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath p = UITheme.CreateRoundedPath(new Rectangle(0, 0, 29, 29), 8))
                using (SolidBrush bg = new SolidBrush(Color.FromArgb(40, 245, 158, 11)))
                {
                    e.Graphics.FillPath(bg, p);
                }
                DrawBoltIcon(e.Graphics, UITheme.WarningColor, 7, 5);
            };
            pnlHint.Controls.Add(icoHint);

            Label lblHintText = new Label
            {
                Text = "Acceso rápido:  admin  /  admin123\nHaz clic aquí para autocompletar las credenciales",
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = Color.FromArgb(175, 195, 220),
                Location = new Point(54, 13),
                Size = new Size(formInputWidth - 115, 38),
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand
            };
            pnlHint.Controls.Add(lblHintText);

            Label lblQuickTag = new Label
            {
                Text = "AUTO",
                Font = new Font("Segoe UI", 7f, FontStyle.Bold),
                ForeColor = NeonCyanBright,
                Location = new Point(formInputWidth - 54, 22),
                Size = new Size(40, 18),
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.FromArgb(18, 42, 64),
                Cursor = Cursors.Hand
            };
            pnlHint.Controls.Add(lblQuickTag);

            Action autoFill = () =>
            {
                txtUsuario.Text = "admin";
                txtContraseña.Text = "admin123";
                txtContraseña.Focus();
                txtContraseña.SelectAll();
            };

            EventHandler hoverEnter = (s, e) =>
            {
                pnlHint.BorderColor = NeonCyan;
                pnlHint.BackColor = Color.FromArgb(20, 32, 56);
                pnlHint.Invalidate();
            };
            EventHandler hoverLeave = (s, e) =>
            {
                pnlHint.BorderColor = Color.FromArgb(36, 56, 86);
                pnlHint.BackColor = Color.FromArgb(16, 25, 44);
                pnlHint.Invalidate();
            };

            pnlHint.Click += (s, e) => autoFill();
            icoHint.Click += (s, e) => autoFill();
            lblHintText.Click += (s, e) => autoFill();
            lblQuickTag.Click += (s, e) => autoFill();

            pnlHint.MouseEnter += hoverEnter;
            icoHint.MouseEnter += hoverEnter;
            lblHintText.MouseEnter += hoverEnter;
            lblQuickTag.MouseEnter += hoverEnter;
            pnlHint.MouseLeave += hoverLeave;
            icoHint.MouseLeave += hoverLeave;
            lblHintText.MouseLeave += hoverLeave;
            lblQuickTag.MouseLeave += hoverLeave;

            pnlCardDerecha.Controls.Add(pnlHint);

            // Pie de página derecho
            Label lblFooter = new Label
            {
                Text = "© 2026 Urbanzync SpA  •  Paillaco, Chile",
                Font = new Font("Segoe UI", 8f),
                ForeColor = UITheme.TextMuted,
                Location = new Point(formLeft, 494),
                Size = new Size(formInputWidth, 20),
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.Transparent
            };
            pnlCardDerecha.Controls.Add(lblFooter);

            // Timer de animación sutil (fade-in, pulso HUD, haz de luz vertical y reloj)
            animTimer = new Timer { Interval = 35 };
            animTimer.Tick += (s, e) =>
            {
                if (this.Opacity < 1.0 && !autenticando)
                {
                    this.Opacity = Math.Min(1.0, this.Opacity + 0.12);
                }

                scanProgress += 0.012f;
                if (scanProgress > 1.25f) scanProgress = -0.25f;

                pulsePhase += 0.14f;
                if (pulsePhase > Math.PI * 2) pulsePhase -= (float)(Math.PI * 2);

                string seg = DateTime.Now.ToString("HH:mm:ss");
                if (seg != ultimoSegundo)
                {
                    ultimoSegundo = seg;
                    lblReloj.Text = seg;
                }

                // Invalidar solo la franja derecha del hero (línea de escaneo) y el badge online
                pnlHero.Invalidate(new Rectangle(HeroWidth - 4, 0, 4, pnlHero.Height));
                badgeOnline.Invalidate();
            };

            this.Load += (s, e) =>
            {
                animTimer.Start();
                txtUsuario.Focus();
            };
            this.VisibleChanged += (s, e) =>
            {
                if (animTimer != null)
                {
                    if (this.Visible) animTimer.Start();
                    else animTimer.Stop();
                }
            };
            this.FormClosing += (s, e) =>
            {
                if (animTimer != null)
                {
                    animTimer.Stop();
                    animTimer.Dispose();
                    animTimer = null;
                }
            };
        }

        private void PnlHero_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rect = pnlHero.ClientRectangle;

            // Fondo con degradado diagonal profundo
            using (LinearGradientBrush bg = new LinearGradientBrush(rect, HeroBgStart, HeroBgEnd, LinearGradientMode.ForwardDiagonal))
            {
                g.FillRectangle(bg, rect);
            }

            // Resplandor radial Cyan arriba a la izquierda (detrás del logo)
            DrawRadialGlow(g, new Rectangle(-60, -40, 320, 280), Color.FromArgb(42, NeonCyan));

            // Resplandor radial Violeta/Azul abajo a la derecha
            DrawRadialGlow(g, new Rectangle(120, 300, 320, 300), Color.FromArgb(26, NeonViolet));

            // Micro-grilla tecnológica HUD
            using (SolidBrush dotBrush = new SolidBrush(Color.FromArgb(16, 56, 189, 248)))
            {
                for (int x = 18; x < HeroWidth - 10; x += 26)
                {
                    for (int y = 18; y < pnlHero.Height - 10; y += 26)
                    {
                        g.FillRectangle(dotBrush, x, y, 1.5f, 1.5f);
                    }
                }
            }

            // Línea divisoria derecha base
            using (Pen divPen = new Pen(Color.FromArgb(32, 50, 82), 1f))
            {
                g.DrawLine(divPen, HeroWidth - 1, 0, HeroWidth - 1, pnlHero.Height);
            }

            // Haz de luz animado recorriendo el divisor vertical
            int beamHeight = 130;
            int beamY = (int)(scanProgress * pnlHero.Height) - (beamHeight / 2);
            Rectangle beamRect = new Rectangle(HeroWidth - 2, beamY, 2, beamHeight);
            using (LinearGradientBrush beamBrush = new LinearGradientBrush(
                new Rectangle(0, beamY, 2, beamHeight),
                Color.Transparent,
                Color.Transparent,
                LinearGradientMode.Vertical))
            {
                ColorBlend blend = new ColorBlend(3);
                blend.Colors = new Color[] { Color.Transparent, Color.FromArgb(210, NeonCyanBright), Color.Transparent };
                blend.Positions = new float[] { 0f, 0.5f, 1f };
                beamBrush.InterpolationColors = blend;
                g.FillRectangle(beamBrush, beamRect);
            }
        }

        private void PnlCardDerecha_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rect = pnlCardDerecha.ClientRectangle;

            using (LinearGradientBrush bg = new LinearGradientBrush(rect, CardBgStart, CardBgEnd, LinearGradientMode.Vertical))
            {
                g.FillRectangle(bg, rect);
            }

            // Glow ambiental sutil en la esquina superior derecha
            DrawRadialGlow(g, new Rectangle(pnlCardDerecha.Width - 240, -100, 340, 300), Color.FromArgb(22, ElectricBlueLight));
        }

        private static void DrawRadialGlow(Graphics g, Rectangle bounds, Color centerColor)
        {
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(bounds);
                using (PathGradientBrush pgb = new PathGradientBrush(path))
                {
                    pgb.CenterColor = centerColor;
                    pgb.SurroundColors = new Color[] { Color.Transparent };
                    g.FillEllipse(pgb, bounds);
                }
            }
        }

        private enum FeatureIconType { Bolt, Box, Chart }

        private void CrearTarjetaFeature(Panel parent, FeatureIconType iconType, string title, string subtitle, int y)
        {
            Panel card = new Panel
            {
                Location = new Point(28, y),
                Size = new Size(HeroWidth - 56, 50),
                BackColor = Color.Transparent
            };
            UITheme.SetDoubleBuffered(card, true);
            card.Paint += (s, e) =>
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

                Rectangle r = new Rectangle(0, 0, card.Width - 1, card.Height - 1);
                using (GraphicsPath p = UITheme.CreateRoundedPath(r, 10))
                using (SolidBrush bg = new SolidBrush(Color.FromArgb(150, 15, 26, 48)))
                using (Pen border = new Pen(Color.FromArgb(32, 54, 88), 1f))
                {
                    g.FillPath(bg, p);
                    g.DrawPath(border, p);
                }

                // Badge del ícono
                Rectangle iconBox = new Rectangle(10, 9, 32, 32);
                using (GraphicsPath ip = UITheme.CreateRoundedPath(iconBox, 8))
                using (SolidBrush ibg = new SolidBrush(Color.FromArgb(36, NeonCyan)))
                using (Pen iborder = new Pen(Color.FromArgb(80, NeonCyanBright), 1f))
                {
                    g.FillPath(ibg, ip);
                    g.DrawPath(iborder, ip);
                }

                if (iconType == FeatureIconType.Bolt)
                    DrawBoltIcon(g, NeonCyanBright, 19, 15);
                else if (iconType == FeatureIconType.Box)
                    DrawBoxIcon(g, NeonCyanBright, 18, 17);
                else
                    DrawChartIcon(g, NeonCyanBright, 18, 17);

                using (Font fTit = new Font("Segoe UI", 9.2f, FontStyle.Bold))
                using (SolidBrush bTit = new SolidBrush(Color.FromArgb(240, 246, 255)))
                {
                    g.DrawString(title, fTit, bTit, 52, 8);
                }

                using (Font fSub = new Font("Segoe UI", 8f))
                using (SolidBrush bSub = new SolidBrush(Color.FromArgb(140, 160, 190)))
                {
                    g.DrawString(subtitle, fSub, bSub, 52, 26);
                }
            };
            EnableDrag(card);
            parent.Controls.Add(card);
        }

        private static void DrawRoleChip(Graphics g, string text, Color dotColor, int x, int y, int width)
        {
            Rectangle r = new Rectangle(x, y, width, 24);
            using (GraphicsPath p = UITheme.CreateRoundedPath(r, 12))
            using (SolidBrush bg = new SolidBrush(Color.FromArgb(22, 36, 62)))
            using (Pen border = new Pen(Color.FromArgb(70, dotColor), 1f))
            {
                g.FillPath(bg, p);
                g.DrawPath(border, p);
            }
            using (SolidBrush dot = new SolidBrush(dotColor))
            {
                g.FillEllipse(dot, x + 9, y + 8, 7, 7);
            }
            using (Font f = new Font("Segoe UI", 8f, FontStyle.Bold))
            using (SolidBrush b = new SolidBrush(Color.FromArgb(220, 232, 248)))
            {
                g.DrawString(text, f, b, x + 20, y + 4);
            }
        }

        // Íconos vectoriales nítidos en GDI+ (sin dependencias de fuentes de emoji)
        private static void DrawBoltIcon(Graphics g, Color color, int x, int y)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            PointF[] pts = new PointF[]
            {
                new PointF(x + 8, y),
                new PointF(x + 1, y + 10),
                new PointF(x + 6, y + 10),
                new PointF(x + 5, y + 18),
                new PointF(x + 13, y + 8),
                new PointF(x + 8, y + 8)
            };
            using (SolidBrush b = new SolidBrush(color))
            {
                g.FillPolygon(b, pts);
            }
        }

        private static void DrawBoxIcon(Graphics g, Color color, int x, int y)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen p = new Pen(color, 1.6f))
            {
                g.DrawPolygon(p, new Point[]
                {
                    new Point(x + 8, y),
                    new Point(x + 16, y + 4),
                    new Point(x + 16, y + 12),
                    new Point(x + 8, y + 16),
                    new Point(x, y + 12),
                    new Point(x, y + 4)
                });
                g.DrawLine(p, x, y + 4, x + 8, y + 8);
                g.DrawLine(p, x + 16, y + 4, x + 8, y + 8);
                g.DrawLine(p, x + 8, y + 8, x + 8, y + 16);
            }
        }

        private static void DrawChartIcon(Graphics g, Color color, int x, int y)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush b = new SolidBrush(color))
            {
                g.FillRectangle(b, x + 1, y + 9, 3, 7);
                g.FillRectangle(b, x + 6, y + 4, 3, 12);
                g.FillRectangle(b, x + 11, y + 1, 3, 15);
            }
        }

        private static void DrawUserVectorIcon(Graphics g, Color color)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen p = new Pen(color, 1.7f))
            {
                g.DrawEllipse(p, 8, 3, 8, 8);
                g.DrawArc(p, 4, 13, 16, 12, 190, 160);
            }
        }

        private static void DrawLockVectorIcon(Graphics g, Color color)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen p = new Pen(color, 1.7f))
            {
                g.DrawArc(p, 7, 3, 10, 10, 180, 180);
                g.DrawRectangle(p, 5, 9, 14, 11);
            }
            using (SolidBrush b = new SolidBrush(color))
            {
                g.FillEllipse(b, 10.5f, 13f, 3f, 3f);
            }
        }

        private static void DrawEyeVectorIcon(Graphics g, Color color, bool visible)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen p = new Pen(color, 1.6f))
            {
                g.DrawArc(p, 10, 12, 18, 16, 200, 140);
                g.DrawArc(p, 10, 12, 18, 16, 20, 140);
                g.DrawEllipse(p, 16, 17, 6, 6);
                if (visible)
                {
                    g.DrawLine(p, 11, 27, 27, 13);
                }
            }
        }

        private RoundedPanel CrearContenedorInput(int x, int y, int w, int h)
        {
            RoundedPanel p = new RoundedPanel
            {
                Location = new Point(x, y),
                Size = new Size(w, h),
                BackColor = InputBg,
                BorderColor = InputBorder,
                BorderWidth = 1,
                Radius = 12,
                Cursor = Cursors.IBeam
            };
            p.Click += (s, e) =>
            {
                foreach (Control c in p.Controls)
                {
                    if (c is TextBox)
                    {
                        c.Focus();
                        break;
                    }
                }
            };
            return p;
        }

        private void SetInputBorder(RoundedPanel container, Color borderColor, Color bgColor)
        {
            if (container == null) return;
            container.Tag = borderColor;
            container.BorderColor = borderColor;
            container.BackColor = bgColor;
            foreach (Control c in container.Controls)
            {
                if (c is TextBox) c.BackColor = bgColor;
            }
            container.Invalidate();
        }

        private void SetInputBorder(RoundedPanel container, Color borderColor)
        {
            SetInputBorder(container, borderColor, InputBg);
        }

        private void HookFocus(TextBox tb, RoundedPanel container, Panel iconPanel, bool isUser)
        {
            tb.GotFocus += (s, e) =>
            {
                if (isUser) usuarioFocused = true; else claveFocused = true;
                SetInputBorder(container, InputFocusBorder, InputFocusBg);
                iconPanel.Invalidate();
            };
            tb.LostFocus += (s, e) =>
            {
                if (isUser) usuarioFocused = false; else claveFocused = false;
                SetInputBorder(container, InputBorder, InputBg);
                iconPanel.Invalidate();
            };
        }

        private void EnableDrag(Control control)
        {
            Point dragStartScreen = Point.Empty;
            Point formStartPos = Point.Empty;
            bool dragging = false;

            control.MouseDown += (s, e) =>
            {
                if (e.Button == MouseButtons.Left)
                {
                    dragging = true;
                    dragStartScreen = control.PointToScreen(e.Location);
                    formStartPos = this.Location;
                }
            };
            control.MouseMove += (s, e) =>
            {
                if (dragging)
                {
                    Point cur = control.PointToScreen(e.Location);
                    this.Location = new Point(
                        formStartPos.X + cur.X - dragStartScreen.X,
                        formStartPos.Y + cur.Y - dragStartScreen.Y);
                }
            };
            control.MouseUp += (s, e) => { dragging = false; };
        }

        private void BtnVerClave_Click(object sender, EventArgs e)
        {
            txtContraseña.UseSystemPasswordChar = !txtContraseña.UseSystemPasswordChar;
            btnVerClave.Invalidate();
        }

        private void ResetearEstadoError()
        {
            if (lblError != null && lblError.Visible)
            {
                lblError.Visible = false;
                SetInputBorder(wrapUsuario, usuarioFocused ? InputFocusBorder : InputBorder, usuarioFocused ? InputFocusBg : InputBg);
                SetInputBorder(wrapContraseña, claveFocused ? InputFocusBorder : InputBorder, claveFocused ? InputFocusBg : InputBg);
            }
            if (btnIniciarSesion != null && !autenticando && btnIniciarSesion.Text != "INICIAR SESIÓN   →")
            {
                btnIniciarSesion.Text = "INICIAR SESIÓN   →";
                btnIniciarSesion.ButtonColor = NeonCyan;
                btnIniciarSesion.GradientEndColor = ElectricBlue;
                btnIniciarSesion.Invalidate();
            }
        }

        private async Task ShakeCard()
        {
            if (pnlCardDerecha == null) return;
            int baseX = HeroWidth + 1;
            int y = pnlCardDerecha.Location.Y;
            int[] offsets = { 8, -8, 6, -6, 4, -4, 2, -2, 0 };
            foreach (int offset in offsets)
            {
                pnlCardDerecha.Location = new Point(baseX + offset, y);
                await Task.Delay(20);
            }
            pnlCardDerecha.Location = new Point(baseX, y);
        }

        private async void BtnIniciarSesion_Click(object sender, EventArgs e)
        {
            if (autenticando) return;
            autenticando = true;

            lblError.Visible = false;

            string usuarioTexto = txtUsuario.Text != null ? txtUsuario.Text.Trim() : "";
            string contraseñaTexto = txtContraseña.Text != null ? txtContraseña.Text : "";

            if (string.IsNullOrWhiteSpace(usuarioTexto) || string.IsNullOrWhiteSpace(contraseñaTexto))
            {
                lblError.Text = "⚠  Por favor ingrese su usuario y contraseña";
                lblError.ForeColor = UITheme.DangerColor;
                lblError.Visible = true;

                if (string.IsNullOrWhiteSpace(usuarioTexto))
                {
                    SetInputBorder(wrapUsuario, UITheme.DangerColor);
                    txtUsuario.Focus();
                }
                else
                {
                    SetInputBorder(wrapContraseña, UITheme.DangerColor);
                    txtContraseña.Focus();
                }

                await ShakeCard();
                autenticando = false;
                return;
            }

            // Estado visual de verificación
            btnIniciarSesion.Enabled = false;
            btnIniciarSesion.Text = "VERIFICANDO CREDENCIALES...";
            btnIniciarSesion.ButtonColor = Color.FromArgb(48, 62, 88);
            btnIniciarSesion.GradientEndColor = Color.FromArgb(38, 50, 72);
            btnIniciarSesion.Invalidate();
            btnIniciarSesion.Refresh();

            txtUsuario.Enabled = false;
            txtContraseña.Enabled = false;
            this.Cursor = Cursors.WaitCursor;

            Usuario usuario = null;
            try
            {
                usuario = await Task.Run(() => UsuarioService.Autenticar(usuarioTexto, contraseñaTexto));
            }
            catch (Exception ex)
            {
                lblError.Text = "⚠  Error de conexión: " + ex.Message;
                lblError.Visible = true;
            }
            finally
            {
                this.Cursor = Cursors.Default;
            }

            if (usuario != null)
            {
                if (usuario.Rol != RolesPermisos.Vendedor &&
                    usuario.Rol != RolesPermisos.Cajera &&
                    usuario.Rol != RolesPermisos.Supervisor)
                {
                    txtUsuario.Enabled = true;
                    txtContraseña.Enabled = true;
                    btnIniciarSesion.Enabled = true;
                    btnIniciarSesion.Text = "INICIAR SESIÓN   →";
                    btnIniciarSesion.ButtonColor = NeonCyan;
                    btnIniciarSesion.GradientEndColor = ElectricBlue;
                    btnIniciarSesion.Invalidate();

                    lblError.Text = "⚠  Rol de usuario no autorizado";
                    lblError.Visible = true;
                    autenticando = false;
                    return;
                }

                // Confirmación visual de éxito
                btnIniciarSesion.ButtonColor = EmeraldGlow;
                btnIniciarSesion.GradientEndColor = Color.FromArgb(5, 150, 105);
                string primerNombre = !string.IsNullOrWhiteSpace(usuario.NombreCompleto)
                    ? usuario.NombreCompleto.Split(' ')[0]
                    : usuario.NombreUsuario;
                btnIniciarSesion.Text = string.Format("✔  ¡BIENVENIDO, {0}!", primerNombre.ToUpperInvariant());
                btnIniciarSesion.Invalidate();
                btnIniciarSesion.Refresh();

                SetInputBorder(wrapUsuario, EmeraldGlow);
                SetInputBorder(wrapContraseña, EmeraldGlow);

                SesionActual.UsuarioActivo = usuario;

                await Task.Delay(380);

                // Animación de salida suave (fade-out)
                for (double op = 1.0; op > 0.05; op -= 0.15)
                {
                    this.Opacity = Math.Max(0.0, op);
                    await Task.Delay(15);
                }
                this.Hide();
                this.Opacity = 1.0;

                Form formPrincipal = null;
                if (usuario.Rol == RolesPermisos.Vendedor)
                {
                    formPrincipal = new VendedorMainForm();
                }
                else
                {
                    formPrincipal = new MainForm();
                }

                formPrincipal.FormClosed += (s, args) =>
                {
                    if (SesionActual.UsuarioActivo == null)
                    {
                        txtUsuario.Text = "";
                        txtContraseña.Text = "";
                        txtUsuario.Enabled = true;
                        txtContraseña.Enabled = true;
                        SetInputBorder(wrapUsuario, InputBorder);
                        SetInputBorder(wrapContraseña, InputBorder);
                        lblError.Visible = false;
                        btnIniciarSesion.Enabled = true;
                        btnIniciarSesion.Text = "INICIAR SESIÓN   →";
                        btnIniciarSesion.ButtonColor = NeonCyan;
                        btnIniciarSesion.GradientEndColor = ElectricBlue;
                        btnIniciarSesion.Invalidate();
                        autenticando = false;
                        this.Opacity = 1.0;
                        this.Show();
                        txtUsuario.Focus();
                    }
                    else
                    {
                        this.Close();
                    }
                };
                formPrincipal.Show();
            }
            else
            {
                // Credenciales incorrectas
                txtUsuario.Enabled = true;
                txtContraseña.Enabled = true;
                btnIniciarSesion.Enabled = true;

                btnIniciarSesion.Text = "✕  DATOS INCORRECTOS";
                btnIniciarSesion.ButtonColor = UITheme.DangerColor;
                btnIniciarSesion.GradientEndColor = Color.FromArgb(185, 28, 28);
                btnIniciarSesion.Invalidate();

                SetInputBorder(wrapUsuario, UITheme.DangerColor);
                SetInputBorder(wrapContraseña, UITheme.DangerColor);

                lblError.Text = "⚠  Usuario o contraseña incorrectos. Verifique sus datos.";
                lblError.ForeColor = UITheme.DangerColor;
                lblError.Visible = true;

                await ShakeCard();

                txtContraseña.Clear();
                txtContraseña.Focus();

                autenticando = false;
            }
        }

        // Botón futurista con degradado horizontal, brillo superior glass y estados hover/press
        private class FuturisticButton : Control
        {
            private bool isHover = false;
            private bool isPress = false;

            public Color ButtonColor { get; set; }
            public Color GradientEndColor { get; set; }
            public Color HoverColor { get; set; }
            public Color HoverEndColor { get; set; }
            public Color PressColor { get; set; }
            public int Radius { get; set; }

            public FuturisticButton()
            {
                this.SetStyle(
                    ControlStyles.AllPaintingInWmPaint |
                    ControlStyles.UserPaint |
                    ControlStyles.OptimizedDoubleBuffer |
                    ControlStyles.ResizeRedraw |
                    ControlStyles.SupportsTransparentBackColor,
                    true);
                this.BackColor = Color.Transparent;
                this.ForeColor = Color.White;
                this.Cursor = Cursors.Hand;
                this.Radius = 12;
                this.ButtonColor = NeonCyan;
                this.GradientEndColor = ElectricBlue;
                this.HoverColor = NeonCyanBright;
                this.HoverEndColor = ElectricBlueLight;
                this.PressColor = Color.FromArgb(8, 145, 178);
            }

            protected override void OnMouseEnter(EventArgs e)
            {
                isHover = true;
                this.Invalidate();
                base.OnMouseEnter(e);
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                isHover = false;
                isPress = false;
                this.Invalidate();
                base.OnMouseLeave(e);
            }

            protected override void OnMouseDown(MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left)
                {
                    isPress = true;
                    this.Invalidate();
                }
                base.OnMouseDown(e);
            }

            protected override void OnMouseUp(MouseEventArgs e)
            {
                isPress = false;
                this.Invalidate();
                base.OnMouseUp(e);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

                Rectangle rect = new Rectangle(0, 0, this.Width - 1, this.Height - 1);
                if (rect.Width <= 0 || rect.Height <= 0) return;

                Color c1 = isPress ? PressColor : (isHover ? HoverColor : ButtonColor);
                Color c2 = isPress ? PressColor : (isHover ? HoverEndColor : GradientEndColor);

                using (GraphicsPath path = UITheme.CreateRoundedPath(rect, Radius))
                {
                    using (LinearGradientBrush bg = new LinearGradientBrush(rect, c1, c2, LinearGradientMode.Horizontal))
                    {
                        g.FillPath(bg, path);
                    }

                    // Brillo superior glass sutil
                    Rectangle topGloss = new Rectangle(1, 1, rect.Width - 2, rect.Height / 2);
                    using (LinearGradientBrush gloss = new LinearGradientBrush(
                        topGloss,
                        Color.FromArgb(isHover ? 55 : 35, Color.White),
                        Color.FromArgb(0, Color.White),
                        LinearGradientMode.Vertical))
                    {
                        g.SetClip(path);
                        g.FillRectangle(gloss, topGloss);
                        g.ResetClip();
                    }

                    // Borde luminoso sutil
                    using (Pen borderPen = new Pen(Color.FromArgb(isHover ? 160 : 80, Color.White), 1f))
                    {
                        g.DrawPath(borderPen, path);
                    }
                }

                TextRenderer.DrawText(
                    g,
                    this.Text,
                    this.Font,
                    rect,
                    this.ForeColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
        }
    }
}
