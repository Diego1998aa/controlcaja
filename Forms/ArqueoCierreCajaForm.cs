using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using SistemaPOS.Helpers;
using SistemaPOS.Models;
using SistemaPOS.Services;

namespace SistemaPOS.Forms
{
    public partial class ArqueoCierreCajaForm : Form
    {
        private TurnoCaja turnoActivo;
        private ResumenTurnoCaja resumen;

        private TextBox txtEfectivoReal;
        private Label lblEsperado;
        private Label lblDiferencia;
        private TextBox txtObservaciones;
        private RoundedButton btnCerrarTurno;
        private RoundedButton btnArqueoParcial;
        private Button btnCalculadora;
        private Panel pnlFilasResumen;
        private Label lblBadgeModo;

        private bool modoArqueoCiego;
        private bool arqueoRevelado = false;

        public bool TurnoCerrado { get; private set; }

        public ArqueoCierreCajaForm()
        {
            this.turnoActivo = CajaService.ObtenerTurnoActivo();
            this.modoArqueoCiego = SistemaPOS.Data.DatabaseHelper.GetConfigBool("Seguridad_ArqueoCiego", true);
            this.arqueoRevelado = !this.modoArqueoCiego;
            InitializeComponent();
            CargarDatos();
        }

        private void InitializeComponent()
        {
            this.Text = "Arqueo y Cierre de Caja | ZyncPOS";
            this.Size = new Size(940, 680);
            this.MinimumSize = new Size(840, 620);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MaximizeBox = true;
            this.MinimizeBox = true;
            this.BackColor = UITheme.DarkBackground;
            this.ForeColor = UITheme.TextPrimary;
            this.KeyPreview = true;
            this.KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) this.Close(); };
            UITheme.AplicarIcono(this);

            // ==========================================
            // HEADER BAR
            // ==========================================
            Panel header = UITheme.CrearHeaderBar(
                "Arqueo y Cierre de Caja",
                turnoActivo != null
                    ? string.Format("Turno #{0}  •  Cajero(a): {1}  •  Apertura: {2:dd/MM/yyyy HH:mm}",
                        turnoActivo.IdTurno, turnoActivo.NombreUsuario, turnoActivo.FechaApertura)
                    : "No hay turno activo para arquear"
            );

            // ==========================================
            // BARRA DE BOTONES INFERIOR
            // ==========================================
            Panel pnlBotones = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 72,
                BackColor = UITheme.PanelBackground,
                Padding = new Padding(20, 10, 20, 10)
            };
            pnlBotones.Paint += (s, e) =>
            {
                using (Pen p = new Pen(UITheme.BorderColor, 1))
                    e.Graphics.DrawLine(p, 0, 0, pnlBotones.Width, 0);
            };

            btnCerrarTurno = new RoundedButton
            {
                Text = "CERRAR TURNO (CORTE Z)",
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                ButtonColor = UITheme.DangerColor,
                HoverColor = UITheme.LightenColor(UITheme.DangerColor, 20),
                PressColor = UITheme.DarkenColor(UITheme.DangerColor, 15),
                Size = new Size(255, 46),
                Radius = 8,
                Cursor = Cursors.Hand
            };
            btnCerrarTurno.Click += BtnCerrarTurno_Click;

            btnArqueoParcial = new RoundedButton
            {
                Text = "ARQUEO PARCIAL (CORTE X)",
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                ButtonColor = UITheme.PrimaryColor,
                HoverColor = UITheme.PrimaryLight,
                PressColor = UITheme.PrimaryDark,
                Size = new Size(250, 46),
                Radius = 8,
                Cursor = Cursors.Hand
            };
            btnArqueoParcial.Click += BtnArqueoParcial_Click;

            RoundedButton btnCerrarVentana = new RoundedButton
            {
                Text = "SALIR",
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                ButtonColor = UITheme.SecondaryColor,
                HoverColor = UITheme.LightenColor(UITheme.SecondaryColor, 20),
                PressColor = UITheme.DarkenColor(UITheme.SecondaryColor, 15),
                Size = new Size(125, 46),
                Radius = 8,
                Cursor = Cursors.Hand,
                DialogResult = DialogResult.Cancel
            };
            btnCerrarVentana.Click += (s, e) => this.Close();

            pnlBotones.Resize += (s, e) =>
            {
                int gap = 14;
                int totalW = btnCerrarTurno.Width + gap + btnArqueoParcial.Width + gap + btnCerrarVentana.Width;
                int startX = Math.Max(12, (pnlBotones.ClientSize.Width - totalW) / 2);
                int by = (pnlBotones.ClientSize.Height - btnCerrarTurno.Height) / 2;

                btnCerrarTurno.Location = new Point(startX, by);
                btnArqueoParcial.Location = new Point(startX + btnCerrarTurno.Width + gap, by);
                btnCerrarVentana.Location = new Point(startX + btnCerrarTurno.Width + gap + btnArqueoParcial.Width + gap, by);
            };

            pnlBotones.Controls.AddRange(new Control[] { btnCerrarTurno, btnArqueoParcial, btnCerrarVentana });

            // ==========================================
            // PANEL PRINCIPAL (2 COLUMNAS)
            // ==========================================
            TableLayoutPanel mainTable = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(18, 14, 18, 14),
                BackColor = Color.Transparent
            };
            mainTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 51));
            mainTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 49));
            mainTable.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            // ------------------------------------------
            // COLUMNA IZQUIERDA: RESUMEN DEL TURNO
            // ------------------------------------------
            Panel pnlIzquierdaWrap = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(0, 0, 8, 0),
                BackColor = Color.Transparent
            };

            Panel pnlIzquierda = CrearTarjetaContenedor();
            pnlIzquierda.Dock = DockStyle.Fill;
            pnlIzquierda.Padding = new Padding(20, 16, 20, 16);

            Panel pnlIzqHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = 34,
                BackColor = Color.Transparent
            };

            Label lblTituloResumen = new Label
            {
                Text = "RESUMEN DEL TURNO DE CAJA",
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                ForeColor = UITheme.AccentColor,
                Location = new Point(0, 4),
                AutoSize = true,
                BackColor = Color.Transparent
            };

            lblBadgeModo = new Label
            {
                Text = modoArqueoCiego ? "ARQUEO CIEGO" : "ARQUEO ABIERTO",
                Font = new Font("Segoe UI", 7.75f, FontStyle.Bold),
                ForeColor = modoArqueoCiego ? UITheme.WarningColor : UITheme.SuccessColor,
                BackColor = UITheme.WithAlpha(modoArqueoCiego ? UITheme.WarningColor : UITheme.SuccessColor, 24),
                Padding = new Padding(8, 3, 8, 3),
                AutoSize = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            pnlIzqHeader.Controls.Add(lblTituloResumen);
            pnlIzqHeader.Controls.Add(lblBadgeModo);
            pnlIzqHeader.Resize += (s, e) =>
            {
                lblBadgeModo.Location = new Point(Math.Max(0, pnlIzqHeader.Width - lblBadgeModo.Width), 3);
            };

            Panel sepIzqHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = 1,
                BackColor = UITheme.BorderColor
            };

            pnlFilasResumen = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(0, 12, 0, 0),
                BackColor = Color.Transparent
            };

            // Orden correcto de Dock: Fill primero, luego Top en orden inverso
            pnlIzquierda.Controls.Add(pnlFilasResumen);
            pnlIzquierda.Controls.Add(sepIzqHeader);
            pnlIzquierda.Controls.Add(pnlIzqHeader);
            pnlIzquierdaWrap.Controls.Add(pnlIzquierda);

            // ------------------------------------------
            // COLUMNA DERECHA: CONTEO FÍSICO Y CUADRATURA
            // ------------------------------------------
            Panel pnlDerechaWrap = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(8, 0, 0, 0),
                BackColor = Color.Transparent
            };

            Panel pnlDerecha = CrearTarjetaContenedor();
            pnlDerecha.Dock = DockStyle.Fill;
            pnlDerecha.Padding = new Padding(20, 16, 20, 16);

            Panel pnlDerHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = 34,
                BackColor = Color.Transparent
            };

            Label lblTituloConteo = new Label
            {
                Text = "CONTEO FÍSICO DE EFECTIVO",
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                ForeColor = UITheme.AccentColor,
                Location = new Point(0, 4),
                AutoSize = true,
                BackColor = Color.Transparent
            };
            pnlDerHeader.Controls.Add(lblTituloConteo);

            Panel sepDerHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = 1,
                BackColor = UITheme.BorderColor
            };

            // Contenedor con flujo vertical explícito y responsivo
            Panel pnlDerBody = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = Color.Transparent
            };

            Label lblDescConteo = new Label
            {
                Text = "Cuente todo el dinero en efectivo que hay en la gaveta / cajón e ingrese el total aquí:",
                Font = new Font("Segoe UI", 9.25f),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(0, 12),
                Size = new Size(380, 36),
                BackColor = Color.Transparent
            };

            // Caja de entrada moderna para efectivo contado
            bool efectivoFocused = false;
            Panel pnlEfectivoBox = new Panel
            {
                Location = new Point(0, 52),
                Size = new Size(380, 50),
                BackColor = UITheme.InputBackground
            };
            UITheme.SetDoubleBuffered(pnlEfectivoBox, true);
            pnlEfectivoBox.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle rect = new Rectangle(0, 0, pnlEfectivoBox.Width - 1, pnlEfectivoBox.Height - 1);
                using (GraphicsPath path = UITheme.CreateRoundedPath(rect, 8))
                {
                    using (SolidBrush br = new SolidBrush(UITheme.InputBackground))
                        e.Graphics.FillPath(br, path);
                    Color border = efectivoFocused ? UITheme.PrimaryColor : UITheme.BorderLight;
                    using (Pen pen = new Pen(border, efectivoFocused ? 1.5f : 1f))
                        e.Graphics.DrawPath(pen, path);
                }
            };

            Label lblPesoPrefix = new Label
            {
                Text = "$",
                Font = new Font("Segoe UI", 17f, FontStyle.Bold),
                ForeColor = UITheme.TextMuted,
                Location = new Point(12, 8),
                Size = new Size(28, 34),
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.Transparent
            };

            txtEfectivoReal = new TextBox
            {
                Location = new Point(44, 7),
                Size = new Size(322, 36),
                Font = new Font("Segoe UI", 20f, FontStyle.Bold),
                TextAlign = HorizontalAlignment.Right,
                BorderStyle = BorderStyle.None,
                BackColor = UITheme.InputBackground,
                ForeColor = UITheme.SuccessColor
            };
            txtEfectivoReal.GotFocus += (s, e) => { efectivoFocused = true; pnlEfectivoBox.Invalidate(); };
            txtEfectivoReal.LostFocus += (s, e) => { efectivoFocused = false; pnlEfectivoBox.Invalidate(); };
            txtEfectivoReal.TextChanged += (s, e) => RecalcularDiferencia();
            lblPesoPrefix.Click += (s, e) => txtEfectivoReal.Focus();

            pnlEfectivoBox.Controls.Add(lblPesoPrefix);
            pnlEfectivoBox.Controls.Add(txtEfectivoReal);

            // Botón Calculadora de Billetes y Monedas Chilenas
            btnCalculadora = CrearBotonSecundario("Calculadora de Billetes y Monedas (CLP)", new Size(380, 38));
            btnCalculadora.Location = new Point(0, 114);
            btnCalculadora.Click += (s, e) => AbrirCalculadoraDenominaciones();

            // Tarjeta de Cuadratura / Diferencia
            Panel pnlCuadratura = new Panel
            {
                Location = new Point(0, 168),
                Size = new Size(380, 108),
                BackColor = UITheme.InputBackground
            };
            UITheme.SetDoubleBuffered(pnlCuadratura, true);
            pnlCuadratura.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle rect = new Rectangle(0, 0, pnlCuadratura.Width - 1, pnlCuadratura.Height - 1);
                using (GraphicsPath path = UITheme.CreateRoundedPath(rect, 8))
                {
                    using (SolidBrush br = new SolidBrush(UITheme.InputBackground))
                        e.Graphics.FillPath(br, path);
                    using (Pen pen = new Pen(UITheme.BorderColor, 1))
                        e.Graphics.DrawPath(pen, path);
                }
                using (Pen pSep = new Pen(UITheme.BorderColor, 1))
                    e.Graphics.DrawLine(pSep, 14, 40, pnlCuadratura.Width - 14, 40);
            };

            lblEsperado = new Label
            {
                Text = "Efectivo Esperado: $0",
                Font = new Font("Segoe UI", 9.75f, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(14, 10),
                Size = new Size(352, 24),
                TextAlign = ContentAlignment.MiddleLeft,
                BackColor = Color.Transparent
            };

            lblDiferencia = new Label
            {
                Text = "DIFERENCIA: $0",
                Font = new Font("Segoe UI", 14.5f, FontStyle.Bold),
                ForeColor = UITheme.SuccessColor,
                Location = new Point(14, 48),
                Size = new Size(352, 50),
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.Transparent
            };

            pnlCuadratura.Controls.Add(lblEsperado);
            pnlCuadratura.Controls.Add(lblDiferencia);

            // Observaciones del cierre
            Label lblObs = new Label
            {
                Text = "OBSERVACIONES DEL CIERRE:",
                Font = new Font("Segoe UI", 8.25f, FontStyle.Bold),
                ForeColor = UITheme.TextMuted,
                Location = new Point(0, 292),
                Size = new Size(380, 20),
                BackColor = Color.Transparent
            };

            bool obsFocused = false;
            Panel pnlObsBox = new Panel
            {
                Location = new Point(0, 314),
                Size = new Size(380, 82),
                BackColor = UITheme.InputBackground
            };
            UITheme.SetDoubleBuffered(pnlObsBox, true);
            pnlObsBox.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle rect = new Rectangle(0, 0, pnlObsBox.Width - 1, pnlObsBox.Height - 1);
                using (GraphicsPath path = UITheme.CreateRoundedPath(rect, 8))
                {
                    using (SolidBrush br = new SolidBrush(UITheme.InputBackground))
                        e.Graphics.FillPath(br, path);
                    Color border = obsFocused ? UITheme.PrimaryColor : UITheme.BorderLight;
                    using (Pen pen = new Pen(border, obsFocused ? 1.5f : 1f))
                        e.Graphics.DrawPath(pen, path);
                }
            };

            txtObservaciones = new TextBox
            {
                Location = new Point(10, 8),
                Size = new Size(360, 66),
                Multiline = true,
                Font = new Font("Segoe UI", 9.5f),
                BorderStyle = BorderStyle.None,
                BackColor = UITheme.InputBackground,
                ForeColor = UITheme.TextPrimary
            };
            txtObservaciones.GotFocus += (s, e) => { obsFocused = true; pnlObsBox.Invalidate(); };
            txtObservaciones.LostFocus += (s, e) => { obsFocused = false; pnlObsBox.Invalidate(); };
            pnlObsBox.Controls.Add(txtObservaciones);

            pnlDerBody.Controls.AddRange(new Control[]
            {
                lblDescConteo,
                pnlEfectivoBox,
                btnCalculadora,
                pnlCuadratura,
                lblObs,
                pnlObsBox
            });

            // Ajustar anchos al redimensionar la columna derecha
            pnlDerBody.Resize += (s, e) =>
            {
                int w = Math.Max(240, pnlDerBody.ClientSize.Width - 2);
                lblDescConteo.Width = w;
                pnlEfectivoBox.Width = w;
                txtEfectivoReal.Width = Math.Max(120, w - 56);
                btnCalculadora.Width = w;
                pnlCuadratura.Width = w;
                lblEsperado.Width = Math.Max(120, w - 28);
                lblDiferencia.Width = Math.Max(120, w - 28);
                lblObs.Width = w;
                pnlObsBox.Width = w;
                txtObservaciones.Width = Math.Max(120, w - 20);
            };

            pnlDerecha.Controls.Add(pnlDerBody);
            pnlDerecha.Controls.Add(sepDerHeader);
            pnlDerecha.Controls.Add(pnlDerHeader);
            pnlDerechaWrap.Controls.Add(pnlDerecha);

            mainTable.Controls.Add(pnlIzquierdaWrap, 0, 0);
            mainTable.Controls.Add(pnlDerechaWrap, 1, 0);

            // Orden de apilado Dock: Fill primero, Bottom, Top
            this.Controls.Add(mainTable);
            this.Controls.Add(pnlBotones);
            this.Controls.Add(header);
        }

        private Panel CrearTarjetaContenedor()
        {
            Panel p = new Panel { BackColor = UITheme.PanelBackground };
            UITheme.SetDoubleBuffered(p, true);
            p.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle rect = new Rectangle(0, 0, p.Width - 1, p.Height - 1);
                using (GraphicsPath path = UITheme.CreateRoundedPath(rect, 10))
                {
                    using (SolidBrush br = new SolidBrush(UITheme.PanelBackground))
                        e.Graphics.FillPath(br, path);
                    using (Pen pen = new Pen(UITheme.BorderColor, 1))
                        e.Graphics.DrawPath(pen, path);
                }
            };
            return p;
        }

        private Panel CrearSubTarjeta(Point loc, Size size)
        {
            Panel p = new Panel
            {
                Location = loc,
                Size = size,
                BackColor = UITheme.InputBackground
            };
            UITheme.SetDoubleBuffered(p, true);
            p.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle rect = new Rectangle(0, 0, p.Width - 1, p.Height - 1);
                using (GraphicsPath path = UITheme.CreateRoundedPath(rect, 8))
                {
                    using (SolidBrush br = new SolidBrush(UITheme.InputBackground))
                        e.Graphics.FillPath(br, path);
                    using (Pen pen = new Pen(UITheme.BorderColor, 1))
                        e.Graphics.DrawPath(pen, path);
                }
            };
            return p;
        }

        private Button CrearBotonSecundario(string texto, Size size)
        {
            var btn = new Button
            {
                Text = texto,
                Size = size,
                FlatStyle = FlatStyle.Flat,
                BackColor = UITheme.InputBackground,
                ForeColor = UITheme.TextPrimary,
                Font = new Font("Segoe UI", 9.25f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;

            bool hover = false;
            btn.MouseEnter += (s, e) => { hover = true; btn.Invalidate(); };
            btn.MouseLeave += (s, e) => { hover = false; btn.Invalidate(); };
            btn.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                Color bg = hover ? UITheme.LightPanel : UITheme.InputBackground;
                Rectangle rect = new Rectangle(0, 0, btn.Width - 1, btn.Height - 1);
                using (GraphicsPath path = UITheme.CreateRoundedPath(rect, 8))
                {
                    using (SolidBrush br = new SolidBrush(bg))
                        e.Graphics.FillPath(br, path);
                    using (Pen pen = new Pen(UITheme.BorderLight, 1))
                        e.Graphics.DrawPath(pen, path);
                }
                TextRenderer.DrawText(e.Graphics, btn.Text, btn.Font,
                    new Rectangle(0, 0, btn.Width, btn.Height),
                    btn.Enabled ? UITheme.TextPrimary : UITheme.TextMuted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            };
            return btn;
        }

        private void CargarDatos()
        {
            if (turnoActivo == null)
            {
                MessageBox.Show("No se encontró ningún turno de caja abierto para realizar arqueo.", "Caja Cerrada", MessageBoxButtons.OK, MessageBoxIcon.Information);
                btnCerrarTurno.Enabled = false;
                btnArqueoParcial.Enabled = false;
                btnCalculadora.Enabled = false;
                txtEfectivoReal.Enabled = false;
                txtObservaciones.Enabled = false;
                return;
            }

            resumen = CajaService.ObtenerResumenTurno(turnoActivo.IdTurno);
            if (resumen == null) return;

            if (lblBadgeModo != null)
            {
                bool ciego = !arqueoRevelado;
                lblBadgeModo.Text = ciego ? "ARQUEO CIEGO" : "ARQUEO REVELADO";
                Color cBadge = ciego ? UITheme.WarningColor : UITheme.SuccessColor;
                lblBadgeModo.ForeColor = cBadge;
                lblBadgeModo.BackColor = UITheme.WithAlpha(cBadge, 24);
            }

            if (!arqueoRevelado)
            {
                lblEsperado.Text = "Efectivo Esperado: OCULTO (Arqueo Ciego)";
                lblEsperado.ForeColor = UITheme.WarningColor;
                lblDiferencia.Text = "Ingrese el efectivo contado para cerrar";
                lblDiferencia.Font = new Font("Segoe UI", 12.5f, FontStyle.Bold);
                lblDiferencia.ForeColor = UITheme.TextMuted;
                txtEfectivoReal.Text = "";
            }
            else
            {
                lblEsperado.Text = string.Format("Efectivo Esperado en Gaveta: {0:C0}", resumen.EfectivoEsperado);
                lblEsperado.ForeColor = UITheme.TextSecondary;
                lblDiferencia.Font = new Font("Segoe UI", 14.5f, FontStyle.Bold);
                RecalcularDiferencia();
            }

            ConstruirResumenVisual();
        }

        private void ConstruirResumenVisual()
        {
            if (pnlFilasResumen == null) return;
            pnlFilasResumen.Controls.Clear();

            int cardW = Math.Max(280, pnlFilasResumen.ClientSize.Width - 6);

            if (!arqueoRevelado)
            {
                // Tarjeta 1: Aviso de Arqueo Ciego
                Panel cardCiego = CrearSubTarjeta(new Point(0, 4), new Size(cardW, 138));
                cardCiego.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

                Label lblPill = new Label
                {
                    Text = "MODO ARQUEO CIEGO ACTIVO",
                    Font = new Font("Segoe UI", 8.25f, FontStyle.Bold),
                    ForeColor = UITheme.WarningColor,
                    BackColor = UITheme.WithAlpha(UITheme.WarningColor, 24),
                    Padding = new Padding(8, 3, 8, 3),
                    Location = new Point(14, 14),
                    AutoSize = true
                };

                Label lblDesc = new Label
                {
                    Text = "Por seguridad antifraude, los montos esperados del sistema permanecen ocultos hasta confirmar el conteo físico y cerrar el turno.",
                    Font = new Font("Segoe UI", 9.25f),
                    ForeColor = UITheme.TextSecondary,
                    Location = new Point(14, 48),
                    Size = new Size(cardW - 28, 72),
                    Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                    BackColor = Color.Transparent
                };

                cardCiego.Controls.Add(lblPill);
                cardCiego.Controls.Add(lblDesc);
                pnlFilasResumen.Controls.Add(cardCiego);

                // Tarjeta 2: Guía rápida de cierre
                Panel cardPasos = CrearSubTarjeta(new Point(0, 154), new Size(cardW, 128));
                cardPasos.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

                Label lblTitPasos = new Label
                {
                    Text = "PASOS PARA EL CIERRE",
                    Font = new Font("Segoe UI", 7.75f, FontStyle.Bold),
                    ForeColor = UITheme.TextMuted,
                    Location = new Point(14, 12),
                    AutoSize = true,
                    BackColor = Color.Transparent
                };

                Label lblPasos = new Label
                {
                    Text = "1. Cuente todo el efectivo físico de la gaveta.\n" +
                           "2. Ingrese el total o use la Calculadora CLP.\n" +
                           "3. Presione Cerrar Turno (Corte Z) para revelar la cuadratura.",
                    Font = new Font("Segoe UI", 9.25f),
                    ForeColor = UITheme.TextPrimary,
                    Location = new Point(14, 36),
                    Size = new Size(cardW - 28, 78),
                    Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                    BackColor = Color.Transparent
                };

                cardPasos.Controls.Add(lblTitPasos);
                cardPasos.Controls.Add(lblPasos);
                pnlFilasResumen.Controls.Add(cardPasos);

                // Tarjeta 3: Información del turno activo
                if (turnoActivo != null)
                {
                    Panel cardInfo = CrearSubTarjeta(new Point(0, 294), new Size(cardW, 102));
                    cardInfo.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

                    Label lblTitInfo = new Label
                    {
                        Text = "INFORMACIÓN DEL TURNO",
                        Font = new Font("Segoe UI", 7.75f, FontStyle.Bold),
                        ForeColor = UITheme.TextMuted,
                        Location = new Point(14, 12),
                        AutoSize = true,
                        BackColor = Color.Transparent
                    };

                    Label lblInfoDetalle = new Label
                    {
                        Text = string.Format("Turno #{0}  •  Estado: {1}\nCajero(a): {2}\nApertura: {3:dd/MM/yyyy HH:mm}",
                            turnoActivo.IdTurno,
                            string.IsNullOrEmpty(turnoActivo.Estado) ? "ABIERTO" : turnoActivo.Estado,
                            turnoActivo.NombreUsuario,
                            turnoActivo.FechaApertura),
                        Font = new Font("Segoe UI", 9f),
                        ForeColor = UITheme.TextSecondary,
                        Location = new Point(14, 34),
                        Size = new Size(cardW - 28, 58),
                        Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                        BackColor = Color.Transparent
                    };

                    cardInfo.Controls.Add(lblTitInfo);
                    cardInfo.Controls.Add(lblInfoDetalle);
                    pnlFilasResumen.Controls.Add(cardInfo);
                }
                return;
            }

            // Modo revelado: filas detalladas sin emojis rotos
            int y = 4;

            Action<string> agregarSeccion = (sec) =>
            {
                y += 6;
                Label lblS = new Label
                {
                    Text = sec,
                    Font = new Font("Segoe UI", 8.25f, FontStyle.Bold),
                    ForeColor = UITheme.AccentColor,
                    Location = new Point(0, y),
                    Size = new Size(cardW, 20),
                    Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                    BackColor = Color.Transparent
                };
                pnlFilasResumen.Controls.Add(lblS);
                y += 24;
            };

            Action<string, string, Color, bool> agregarFilaTexto = (titulo, valorTexto, color, esDestacado) =>
            {
                Panel fila = new Panel
                {
                    Location = new Point(0, y),
                    Size = new Size(cardW, esDestacado ? 34 : 28),
                    Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                    BackColor = esDestacado ? UITheme.InputBackground : Color.Transparent,
                    Padding = esDestacado ? new Padding(10, 4, 10, 4) : new Padding(2, 2, 2, 2)
                };

                Label lblT = new Label
                {
                    Text = titulo,
                    Font = new Font("Segoe UI", esDestacado ? 9.75f : 9.25f, esDestacado ? FontStyle.Bold : FontStyle.Regular),
                    ForeColor = esDestacado ? UITheme.TextPrimary : UITheme.TextSecondary,
                    Dock = DockStyle.Left,
                    AutoSize = true,
                    TextAlign = ContentAlignment.MiddleLeft,
                    BackColor = Color.Transparent
                };

                Label lblV = new Label
                {
                    Text = valorTexto,
                    Font = new Font("Segoe UI", esDestacado ? 10.5f : 9.5f, FontStyle.Bold),
                    ForeColor = color,
                    Dock = DockStyle.Right,
                    AutoSize = true,
                    TextAlign = ContentAlignment.MiddleRight,
                    BackColor = Color.Transparent
                };

                fila.Controls.Add(lblV);
                fila.Controls.Add(lblT);
                pnlFilasResumen.Controls.Add(fila);
                y += esDestacado ? 38 : 30;
            };

            agregarSeccion("MOVIMIENTOS DE EFECTIVO");
            agregarFilaTexto("Fondo Inicial de Caja:", resumen.MontoInicial.ToString("C0"), UITheme.TextPrimary, false);
            agregarFilaTexto("(+) Ventas en Efectivo:", resumen.TotalVentasEfectivo.ToString("C0"), UITheme.SuccessColor, false);
            agregarFilaTexto("(+) Ingresos de Caja Chica:", resumen.TotalIngresos.ToString("C0"), UITheme.SuccessColor, false);
            agregarFilaTexto("(-) Egresos / Gastos de Caja:", resumen.TotalEgresos.ToString("C0"), UITheme.DangerColor, false);

            Panel sep = new Panel
            {
                Location = new Point(0, y + 2),
                Size = new Size(cardW, 2),
                BackColor = UITheme.PrimaryColor,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            pnlFilasResumen.Controls.Add(sep);
            y += 10;

            agregarFilaTexto("EFECTIVO ESPERADO EN CAJA:", resumen.EfectivoEsperado.ToString("C0"), UITheme.SuccessColor, true);

            agregarSeccion("OTROS MEDIOS DE PAGO");
            agregarFilaTexto("Ventas con Tarjeta (POS/Transbank):", resumen.TotalVentasTarjeta.ToString("C0"), UITheme.PrimaryLight, false);
            agregarFilaTexto("Ventas por Transferencia:", resumen.TotalVentasTransferencia.ToString("C0"), UITheme.PrimaryLight, false);

            Panel sep2 = new Panel
            {
                Location = new Point(0, y + 2),
                Size = new Size(cardW, 1),
                BackColor = UITheme.BorderColor,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            pnlFilasResumen.Controls.Add(sep2);
            y += 10;

            agregarSeccion("TOTAL GENERAL DEL TURNO");
            agregarFilaTexto("Nº Transacciones Realizadas:", resumen.CantidadVentas.ToString("N0"), UITheme.TextPrimary, false);
            agregarFilaTexto("TOTAL VENDIDO (TODO MEDIO):", resumen.TotalVendido.ToString("C0"), UITheme.AccentColor, true);
        }

        private void RecalcularDiferencia()
        {
            if (resumen == null) return;
            if (!arqueoRevelado) return;

            decimal real;
            string textoLimpio = txtEfectivoReal.Text.Replace("$", "").Replace(".", "").Replace(",", "").Trim();
            if (!decimal.TryParse(textoLimpio, out real)) real = 0;

            decimal dif = real - resumen.EfectivoEsperado;

            if (dif == 0)
            {
                lblDiferencia.Text = "CAJA CUADRADA EXACTA ($0)";
                lblDiferencia.ForeColor = UITheme.SuccessColor;
            }
            else if (dif > 0)
            {
                lblDiferencia.Text = string.Format("SOBRANTE: +{0:C0}", dif);
                lblDiferencia.ForeColor = UITheme.InfoColor;
            }
            else
            {
                lblDiferencia.Text = string.Format("FALTANTE: {0:C0}", dif);
                lblDiferencia.ForeColor = UITheme.DangerColor;
            }
        }

        private void AbrirCalculadoraDenominaciones()
        {
            using (Form dlg = new Form())
            {
                dlg.Text = "Desglose de Billetes y Monedas (Chile)";
                dlg.Size = new Size(460, 580);
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.BackColor = UITheme.DarkBackground;
                dlg.ForeColor = UITheme.TextPrimary;
                UITheme.AplicarIcono(dlg);

                Panel top = UITheme.CrearHeaderBar("Conteo de Moneda", "Ingrese cantidad de piezas de cada denominación");

                Panel pnlCampos = new Panel
                {
                    Dock = DockStyle.Fill,
                    Padding = new Padding(20, 12, 20, 12),
                    AutoScroll = true,
                    BackColor = Color.Transparent
                };

                int[] denominaciones = { 20000, 10000, 5000, 2000, 1000, 500, 100, 50, 10 };
                NumericUpDown[] upDowns = new NumericUpDown[denominaciones.Length];
                Label[] lblSubtotales = new Label[denominaciones.Length];

                Label lblTotalCalc = new Label
                {
                    Text = "Total contado: $0",
                    Font = new Font("Segoe UI", 14f, FontStyle.Bold),
                    ForeColor = UITheme.SuccessColor,
                    Dock = DockStyle.Bottom,
                    Height = 44,
                    BackColor = UITheme.PanelBackground,
                    TextAlign = ContentAlignment.MiddleCenter
                };

                Action calcularTotal = () =>
                {
                    decimal tot = 0;
                    for (int i = 0; i < denominaciones.Length; i++)
                    {
                        decimal sub = upDowns[i].Value * denominaciones[i];
                        lblSubtotales[i].Text = string.Format("= {0:C0}", sub);
                        lblSubtotales[i].ForeColor = sub > 0 ? UITheme.TextPrimary : UITheme.TextMuted;
                        tot += sub;
                    }
                    lblTotalCalc.Text = string.Format("Total contado: {0:C0}", tot);
                };

                int py = 8;
                for (int i = 0; i < denominaciones.Length; i++)
                {
                    int idx = i;
                    int den = denominaciones[i];

                    Panel row = new Panel
                    {
                        Location = new Point(16, py),
                        Size = new Size(406, 36),
                        BackColor = UITheme.PanelBackground
                    };

                    Label lblDen = new Label
                    {
                        Text = string.Format(den >= 1000 ? "Billete ${0:N0}" : "Moneda ${0:N0}", den),
                        Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                        ForeColor = UITheme.TextPrimary,
                        Location = new Point(12, 8),
                        Size = new Size(135, 20),
                        BackColor = Color.Transparent
                    };

                    NumericUpDown num = new NumericUpDown
                    {
                        Location = new Point(155, 6),
                        Width = 90,
                        Font = new Font("Segoe UI", 10f),
                        Maximum = 99999,
                        TextAlign = HorizontalAlignment.Right,
                        BackColor = UITheme.InputBackground,
                        ForeColor = UITheme.TextPrimary
                    };
                    num.ValueChanged += (s, e) => calcularTotal();
                    upDowns[idx] = num;

                    Label lblSub = new Label
                    {
                        Text = "= $0",
                        Font = new Font("Segoe UI", 9.25f, FontStyle.Bold),
                        ForeColor = UITheme.TextMuted,
                        Location = new Point(255, 8),
                        Size = new Size(138, 20),
                        TextAlign = ContentAlignment.MiddleRight,
                        BackColor = Color.Transparent
                    };
                    lblSubtotales[idx] = lblSub;

                    row.Controls.AddRange(new Control[] { lblDen, num, lblSub });
                    pnlCampos.Controls.Add(row);
                    py += 40;
                }

                Panel pnlBot = new Panel
                {
                    Dock = DockStyle.Bottom,
                    Height = 60,
                    Padding = new Padding(16, 8, 16, 8),
                    BackColor = UITheme.PanelBackground
                };

                Button btnLimpiar = CrearBotonSecundario("Limpiar", new Size(110, 42));
                btnLimpiar.Dock = DockStyle.Left;
                btnLimpiar.Click += (s, e) =>
                {
                    for (int i = 0; i < upDowns.Length; i++) upDowns[i].Value = 0;
                    calcularTotal();
                };

                Panel sepBot = new Panel { Dock = DockStyle.Left, Width = 10, BackColor = Color.Transparent };

                RoundedButton btnAplicar = new RoundedButton
                {
                    Text = "APLICAR TOTAL",
                    Dock = DockStyle.Fill,
                    ButtonColor = UITheme.SuccessColor,
                    HoverColor = UITheme.LightenColor(UITheme.SuccessColor, 20),
                    PressColor = UITheme.DarkenColor(UITheme.SuccessColor, 15),
                    Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                    Radius = 8,
                    Cursor = Cursors.Hand
                };
                btnAplicar.Click += (s, e) =>
                {
                    decimal tot = 0;
                    for (int i = 0; i < denominaciones.Length; i++)
                        tot += upDowns[i].Value * denominaciones[i];
                    txtEfectivoReal.Text = tot.ToString("N0");
                    dlg.Close();
                };

                pnlBot.Controls.Add(btnAplicar);
                pnlBot.Controls.Add(sepBot);
                pnlBot.Controls.Add(btnLimpiar);

                dlg.Controls.Add(pnlCampos);
                dlg.Controls.Add(lblTotalCalc);
                dlg.Controls.Add(pnlBot);
                dlg.Controls.Add(top);

                dlg.ShowDialog(this);
            }
        }

        private void BtnArqueoParcial_Click(object sender, EventArgs e)
        {
            if (resumen == null) return;

            if (modoArqueoCiego)
            {
                var sup = AutorizacionSupervisorModal.Solicitar("Autorización para imprimir Arqueo Parcial (Corte X) en modo ciego", this);
                if (sup == null) return;
                AuditoriaService.Registrar("CORTE_X_AUTORIZADO", "Caja", "Corte X autorizado por supervisor: " + sup.NombreUsuario);
            }

            decimal real;
            string textoLimpio = txtEfectivoReal.Text.Replace("$", "").Replace(".", "").Replace(",", "").Trim();
            if (!decimal.TryParse(textoLimpio, out real)) real = 0;

            try
            {
                CajaService.ImprimirTicketArqueo(resumen, esCierreFinal: false, efectivoRealIngresado: real, observacionesIngresadas: txtObservaciones.Text.Trim());
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al generar comprobante de arqueo: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnCerrarTurno_Click(object sender, EventArgs e)
        {
            if (turnoActivo == null || resumen == null) return;

            decimal real;
            string textoLimpio = txtEfectivoReal.Text.Replace("$", "").Replace(".", "").Trim();
            if (!decimal.TryParse(textoLimpio, out real) || real < 0)
            {
                MessageBox.Show("Por favor ingrese el total de efectivo contado en caja.", "Dato requerido", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtEfectivoReal.Focus();
                return;
            }

            decimal dif = real - resumen.EfectivoEsperado;
            string detalleDif = dif == 0
                ? "Caja cuadrada exactamente ($0)."
                : (dif > 0 ? string.Format("Sobrante de +{0:C0}", dif) : string.Format("Faltante de {0:C0}", dif));

            string pregunta = !arqueoRevelado
                ? string.Format(
                    "¿Confirma que el efectivo físico contado en gaveta es {0:C0}?\n\n" +
                    "Se cerrará definitivamente el Turno #{1} y luego se mostrará la cuadratura exacta (Corte Z).",
                    real, resumen.IdTurno)
                : string.Format(
                    "¿Está seguro de que desea CERRAR DEFINITIVAMENTE el Turno #{0}?\n\n" +
                    "• Efectivo esperado: {1:C0}\n" +
                    "• Efectivo contado:   {2:C0}\n" +
                    "• Resultado:          {3}\n\n" +
                    "Una vez cerrado el turno, no se podrán añadir más ventas al mismo y se imprimirá el comprobante final (Corte Z).",
                    resumen.IdTurno, resumen.EfectivoEsperado, real, detalleDif
                );

            DialogResult confirm = MessageBox.Show(pregunta, "Confirmar Cierre de Caja", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (confirm != DialogResult.Yes) return;

            try
            {
                CajaService.CerrarTurno(resumen.IdTurno, real, txtObservaciones.Text.Trim());

                // Actualizar resumen con los datos de cierre y revelar cuadratura
                resumen.EfectivoReal = real;
                resumen.Diferencia = dif;
                resumen.FechaCierre = DateTime.Now;
                resumen.Estado = "CERRADO";
                arqueoRevelado = true;
                CargarDatos();
                txtEfectivoReal.Text = real.ToString("N0");

                try
                {
                    CajaService.ImprimirTicketArqueo(resumen, esCierreFinal: true, efectivoRealIngresado: real, observacionesIngresadas: txtObservaciones.Text.Trim());
                }
                catch (Exception exImpr)
                {
                    MessageBox.Show("El turno se cerró correctamente pero hubo un problema al imprimir el comprobante: " + exImpr.Message, "Aviso Impresión", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }

                MessageBox.Show(
                    string.Format("Turno #{0} cerrado exitosamente.\n\n• Esperado: {1:C0}\n• Contado: {2:C0}\n• Resultado: {3}",
                        resumen.IdTurno, resumen.EfectivoEsperado, real, detalleDif),
                    "Turno Cerrado", MessageBoxButtons.OK, MessageBoxIcon.Information);
                TurnoCerrado = true;
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al cerrar turno de caja: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
