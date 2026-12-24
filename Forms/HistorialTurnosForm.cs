using System;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using SistemaPOS.Helpers;
using SistemaPOS.Models;
using SistemaPOS.Services;

namespace SistemaPOS.Forms
{
    public partial class HistorialTurnosForm : Form
    {
        private enum FiltroEstadoTurno
        {
            Todos,
            Abiertos,
            Cerrados,
            ConDiferencia
        }

        private DateTimePicker dtpInicio, dtpFin;
        private TextBox txtBuscar;
        private Button btnLimpiarBusqueda;
        private DataGridView dgvTurnos;
        private Label lblConteo;

        private Button pillTodos;
        private Button pillAbiertos;
        private Button pillCerrados;
        private Button pillConDiferencia;
        private FiltroEstadoTurno filtroActivo = FiltroEstadoTurno.Todos;
        private bool viendoTodo = false;

        // Panel lateral de detalle
        private Panel pnlDetalle;
        private Panel pnlDetEmpty;
        private Panel pnlDetBody;
        private Label lblDetEstado;
        private Label lblDetTurnoNum;
        private Label lblDetCajero;
        private Label lblDetFechas;
        private Label lblDetEsperado;
        private Label lblDetReal;
        private Label lblDetDiferencia;
        private Label lblDetFondo;
        private Label lblDetEfectivo;
        private Label lblDetTarjeta;
        private Label lblDetTransf;
        private Label lblDetIngresos;
        private Label lblDetEgresos;

        private DataTable _dtTurnosCache;

        public HistorialTurnosForm()
        {
            InitializeComponent();
            this.Load += (s, e) => CargarTurnos();
        }

        private void InitializeComponent()
        {
            this.Text = "Historial de Turnos y Arqueos de Caja | ZyncPOS";
            this.Size = new Size(1240, 700);
            this.MinimumSize = new Size(980, 540);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MaximizeBox = true;
            this.MinimizeBox = true;
            this.BackColor = UITheme.DarkBackground;
            this.ForeColor = UITheme.TextPrimary;
            this.KeyPreview = true;
            this.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.F5) CargarTurnos(viendoTodo);
                else if (e.KeyCode == Keys.Escape) this.Close();
            };
            UITheme.AplicarIcono(this);

            // ==========================================
            // HEADER
            // ==========================================
            Panel header = UITheme.CrearHeaderBar(
                "Historial de Turnos y Arqueos de Caja",
                "Consulte aperturas, cierres, cuadraturas de efectivo y reimprima comprobantes  •  F5 para actualizar"
            );

            // ==========================================
            // TOOLBAR SUPERIOR
            // ==========================================
            Panel pnlToolbar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 100,
                BackColor = UITheme.PanelBackground,
                Padding = new Padding(16, 10, 16, 8)
            };
            pnlToolbar.Paint += (s, e) =>
            {
                using (Pen p = new Pen(UITheme.BorderColor, 1))
                    e.Graphics.DrawLine(p, 0, pnlToolbar.Height - 1, pnlToolbar.Width, pnlToolbar.Height - 1);
            };

            // Buscador moderno
            Panel pnlSearch = new Panel
            {
                Location = new Point(16, 12),
                Size = new Size(240, 34),
                BackColor = UITheme.InputBackground
            };
            pnlSearch.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle rect = new Rectangle(0, 0, pnlSearch.Width - 1, pnlSearch.Height - 1);
                using (GraphicsPath path = UITheme.CreateRoundedPath(rect, 7))
                using (Pen p = new Pen(UITheme.BorderLight, 1))
                    e.Graphics.DrawPath(p, path);
            };

            txtBuscar = new TextBox
            {
                Location = new Point(12, 8),
                Width = 194,
                Font = new Font("Segoe UI", 9.5f),
                BorderStyle = BorderStyle.None,
                BackColor = UITheme.InputBackground,
                ForeColor = UITheme.TextPrimary
            };

            Label lblPlaceholder = new Label
            {
                Text = "Buscar turno # o cajero...",
                Font = new Font("Segoe UI", 9f),
                ForeColor = UITheme.TextMuted,
                Location = new Point(12, 8),
                AutoSize = true,
                BackColor = Color.Transparent,
                Cursor = Cursors.IBeam
            };

            btnLimpiarBusqueda = new Button
            {
                Text = "✕",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = UITheme.TextMuted,
                BackColor = UITheme.InputBackground,
                FlatStyle = FlatStyle.Flat,
                Location = new Point(210, 4),
                Size = new Size(24, 26),
                Cursor = Cursors.Hand,
                Visible = false
            };
            btnLimpiarBusqueda.FlatAppearance.BorderSize = 0;
            btnLimpiarBusqueda.Click += (s, e) => { txtBuscar.Text = ""; txtBuscar.Focus(); };
            lblPlaceholder.Click += (s, e) => txtBuscar.Focus();

            Action actualizarPlaceholder = () =>
            {
                bool vacio = string.IsNullOrEmpty(txtBuscar.Text);
                lblPlaceholder.Visible = vacio;
                btnLimpiarBusqueda.Visible = !vacio;
            };
            txtBuscar.TextChanged += (s, e) => { actualizarPlaceholder(); AplicarFiltrosEnGrid(); };
            txtBuscar.GotFocus += (s, e) => { if (!string.IsNullOrEmpty(txtBuscar.Text)) lblPlaceholder.Visible = false; };
            txtBuscar.LostFocus += (s, e) => actualizarPlaceholder();

            pnlSearch.Controls.Add(lblPlaceholder);
            pnlSearch.Controls.Add(txtBuscar);
            pnlSearch.Controls.Add(btnLimpiarBusqueda);

            // Rango de fechas
            Label lblDesde = new Label
            {
                Text = "Desde:",
                Font = new Font("Segoe UI", 8.75f, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(268, 19),
                AutoSize = true,
                BackColor = Color.Transparent
            };

            dtpInicio = new DateTimePicker
            {
                Location = new Point(316, 15),
                Width = 112,
                Format = DateTimePickerFormat.Short,
                Font = new Font("Segoe UI", 9.5f),
                Value = DateTime.Now.AddDays(-7)
            };
            UITheme.StyleDateTimePicker(dtpInicio);

            Label lblHasta = new Label
            {
                Text = "Hasta:",
                Font = new Font("Segoe UI", 8.75f, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(436, 19),
                AutoSize = true,
                BackColor = Color.Transparent
            };

            dtpFin = new DateTimePicker
            {
                Location = new Point(480, 15),
                Width = 112,
                Format = DateTimePickerFormat.Short,
                Font = new Font("Segoe UI", 9.5f),
                Value = DateTime.Now
            };
            UITheme.StyleDateTimePicker(dtpFin);

            Button btnFiltrar = new Button
            {
                Text = "Filtrar",
                Location = new Point(600, 12),
                Size = new Size(84, 34),
                Cursor = Cursors.Hand
            };
            UITheme.StyleButton(btnFiltrar, UITheme.PrimaryColor);
            btnFiltrar.Click += (s, e) => CargarTurnos(false);

            Button btnVerTodo = CrearBotonSecundario("Ver Todo", new Size(92, 34));
            btnVerTodo.Location = new Point(692, 12);
            btnVerTodo.Click += (s, e) => CargarTurnos(true);

            // Botones alineados a la derecha
            int rightX = pnlToolbar.Width - 16;

            Button btnReimprimir = new Button
            {
                Text = "Reimprimir Comprobante",
                Size = new Size(190, 34),
                Location = new Point(rightX - 190, 12),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Cursor = Cursors.Hand
            };
            UITheme.StyleButton(btnReimprimir, UITheme.AccentColor);
            btnReimprimir.Click += (s, e) => ReimprimirComprobanteSeleccionado();
            pnlToolbar.Controls.Add(btnReimprimir);
            rightX -= 198;

            Button btnMovs = CrearBotonSecundario("Ver Gastos/Ingresos", new Size(156, 34));
            btnMovs.Location = new Point(rightX - 156, 12);
            btnMovs.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnMovs.Click += (s, e) => VerMovimientosSeleccionados();
            pnlToolbar.Controls.Add(btnMovs);

            // Fila 2: Pills de filtro rápido
            pillTodos = CrearPillFiltro("Todos (0)", FiltroEstadoTurno.Todos);
            pillTodos.Location = new Point(16, 58);

            pillAbiertos = CrearPillFiltro("Abiertos (0)", FiltroEstadoTurno.Abiertos);
            pillAbiertos.Location = new Point(132, 58);

            pillCerrados = CrearPillFiltro("Cerrados (0)", FiltroEstadoTurno.Cerrados);
            pillCerrados.Location = new Point(254, 58);

            pillConDiferencia = CrearPillFiltro("Con Diferencia (0)", FiltroEstadoTurno.ConDiferencia);
            pillConDiferencia.Location = new Point(378, 58);

            lblConteo = new Label
            {
                Text = "Cargando...",
                Font = new Font("Segoe UI", 8.75f),
                ForeColor = UITheme.TextMuted,
                AutoSize = false,
                Size = new Size(320, 26),
                Location = new Point(pnlToolbar.Width - 336, 60),
                TextAlign = ContentAlignment.MiddleRight,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                BackColor = Color.Transparent
            };

            pnlToolbar.Controls.AddRange(new Control[]
            {
                pnlSearch, lblDesde, dtpInicio, lblHasta, dtpFin, btnFiltrar, btnVerTodo,
                pillTodos, pillAbiertos, pillCerrados, pillConDiferencia, lblConteo
            });

            // ==========================================
            // BARRA INFERIOR MINIMALISTA
            // ==========================================
            Panel pnlFooter = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 28,
                BackColor = UITheme.PanelBackground,
                Padding = new Padding(16, 0, 16, 0)
            };
            pnlFooter.Paint += (s, e) =>
            {
                using (Pen p = new Pen(UITheme.BorderColor, 1))
                    e.Graphics.DrawLine(p, 0, 0, pnlFooter.Width, 0);
            };

            Label lblTip = new Label
            {
                Text = "Doble clic en un turno para reimprimir comprobante  •  F5 para actualizar",
                Font = new Font("Segoe UI", 8.25f),
                ForeColor = UITheme.TextMuted,
                Dock = DockStyle.Left,
                AutoSize = true,
                Padding = new Padding(0, 6, 0, 0),
                BackColor = Color.Transparent
            };

            Label lblEmpresa = new Label
            {
                Text = "Desarrollado por Urbanzync SpA",
                Font = new Font("Segoe UI", 8.25f),
                ForeColor = UITheme.TextMuted,
                Dock = DockStyle.Right,
                AutoSize = true,
                Padding = new Padding(0, 6, 0, 0),
                BackColor = Color.Transparent
            };

            pnlFooter.Controls.Add(lblTip);
            pnlFooter.Controls.Add(lblEmpresa);

            // ==========================================
            // PANEL LATERAL DERECHO: DETALLE DEL TURNO
            // ==========================================
            pnlDetalle = ConstruirPanelDetalle();

            // ==========================================
            // DATAGRIDVIEW DE TURNOS
            // ==========================================
            Panel pnlGridWrap = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UITheme.DarkBackground,
                Padding = new Padding(14, 12, 14, 12)
            };

            dgvTurnos = new DataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                RowHeadersVisible = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                EditMode = DataGridViewEditMode.EditProgrammatically
            };
            UITheme.StyleDataGridView(dgvTurnos);
            dgvTurnos.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgvTurnos.ColumnHeadersHeight = 42;
            dgvTurnos.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
            dgvTurnos.RowTemplate.Height = 40;
            dgvTurnos.DefaultCellStyle.Padding = new Padding(6, 4, 6, 4);
            dgvTurnos.ColumnHeadersDefaultCellStyle.Padding = new Padding(6, 4, 6, 4);

            dgvTurnos.CellPainting += DgvTurnos_CellPainting;
            dgvTurnos.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) ReimprimirComprobanteSeleccionado(); };
            dgvTurnos.SelectionChanged += (s, e) => ActualizarDetalle();

            pnlGridWrap.Controls.Add(dgvTurnos);

            // Orden correcto de apilado Dock: Fill primero, Right, Bottom, Top, Header exterior
            this.Controls.Add(pnlGridWrap);
            this.Controls.Add(pnlDetalle);
            this.Controls.Add(pnlFooter);
            this.Controls.Add(pnlToolbar);
            this.Controls.Add(header);

            ActualizarEstilosPills();
            ActualizarDetalle();
        }

        private Panel ConstruirPanelDetalle()
        {
            Panel panel = new Panel
            {
                Dock = DockStyle.Right,
                Width = 290,
                BackColor = UITheme.PanelBackground,
                Padding = new Padding(16)
            };
            panel.Paint += (s, e) =>
            {
                using (Pen p = new Pen(UITheme.BorderColor, 1))
                    e.Graphics.DrawLine(p, 0, 0, 0, panel.Height);
            };

            pnlDetEmpty = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
            Label lblEmpty = new Label
            {
                Text = "Seleccione un turno de la tabla para ver su cuadratura, desglose y acciones rápidas.",
                Font = new Font("Segoe UI", 9.5f),
                ForeColor = UITheme.TextMuted,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.Transparent
            };
            pnlDetEmpty.Controls.Add(lblEmpty);

            pnlDetBody = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Visible = false };

            Label lblSeccion = new Label
            {
                Text = "TURNO SELECCIONADO",
                Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
                ForeColor = UITheme.TextMuted,
                Location = new Point(0, 0),
                AutoSize = true,
                BackColor = Color.Transparent
            };

            lblDetTurnoNum = new Label
            {
                Text = "Turno #0",
                Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
                ForeColor = UITheme.TextPrimary,
                Location = new Point(0, 20),
                Size = new Size(155, 28),
                BackColor = Color.Transparent
            };

            lblDetEstado = new Label
            {
                Text = "CERRADO",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                ForeColor = UITheme.SuccessColor,
                BackColor = UITheme.WithAlpha(UITheme.SuccessColor, 22),
                Padding = new Padding(7, 3, 7, 3),
                AutoSize = true,
                Location = new Point(172, 23)
            };

            lblDetCajero = new Label
            {
                Text = "",
                Font = new Font("Segoe UI", 9.25f, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(0, 52),
                Size = new Size(256, 20),
                BackColor = Color.Transparent
            };

            lblDetFechas = new Label
            {
                Text = "",
                Font = new Font("Segoe UI", 8.25f),
                ForeColor = UITheme.TextMuted,
                Location = new Point(0, 74),
                Size = new Size(256, 36),
                BackColor = Color.Transparent
            };

            // Tarjeta de Cuadratura
            Panel cardCuadratura = CrearTarjetaDetalle(new Point(0, 118), new Size(256, 108));
            Label lblTitCuad = new Label
            {
                Text = "CUADRATURA DE EFECTIVO",
                Font = new Font("Segoe UI", 7.25f, FontStyle.Bold),
                ForeColor = UITheme.TextMuted,
                Location = new Point(12, 10),
                AutoSize = true,
                BackColor = Color.Transparent
            };
            lblDetEsperado = new Label
            {
                Text = "Esperado: $0",
                Font = new Font("Segoe UI", 9f),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(12, 30),
                Size = new Size(232, 20),
                BackColor = Color.Transparent
            };
            lblDetReal = new Label
            {
                Text = "Contado: $0",
                Font = new Font("Segoe UI", 9f),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(12, 50),
                Size = new Size(232, 20),
                BackColor = Color.Transparent
            };
            lblDetDiferencia = new Label
            {
                Text = "Diferencia: $0",
                Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
                ForeColor = UITheme.SuccessColor,
                Location = new Point(12, 74),
                Size = new Size(232, 24),
                BackColor = Color.Transparent
            };
            cardCuadratura.Controls.AddRange(new Control[] { lblTitCuad, lblDetEsperado, lblDetReal, lblDetDiferencia });

            // Tarjeta de Desglose
            Panel cardDesglose = CrearTarjetaDetalle(new Point(0, 236), new Size(256, 158));
            Label lblTitDesg = new Label
            {
                Text = "DESGLOSE DE MOVIMIENTOS",
                Font = new Font("Segoe UI", 7.25f, FontStyle.Bold),
                ForeColor = UITheme.TextMuted,
                Location = new Point(12, 10),
                AutoSize = true,
                BackColor = Color.Transparent
            };
            lblDetFondo = CrearLineaDesglose(32);
            lblDetEfectivo = CrearLineaDesglose(52);
            lblDetTarjeta = CrearLineaDesglose(72);
            lblDetTransf = CrearLineaDesglose(92);
            lblDetIngresos = CrearLineaDesglose(112);
            lblDetEgresos = CrearLineaDesglose(132);
            cardDesglose.Controls.AddRange(new Control[]
            {
                lblTitDesg, lblDetFondo, lblDetEfectivo, lblDetTarjeta, lblDetTransf, lblDetIngresos, lblDetEgresos
            });

            // Acciones en la parte inferior
            Panel pnlAcciones = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 86,
                BackColor = Color.Transparent
            };

            Button btnDetReimprimir = new Button
            {
                Text = "Reimprimir Comprobante",
                Location = new Point(0, 4),
                Size = new Size(256, 36),
                Cursor = Cursors.Hand
            };
            UITheme.StyleButton(btnDetReimprimir, UITheme.PrimaryColor);
            btnDetReimprimir.Click += (s, e) => ReimprimirComprobanteSeleccionado();

            Button btnDetMovs = CrearBotonSecundario("Ver Gastos / Ingresos", new Size(256, 34));
            btnDetMovs.Location = new Point(0, 46);
            btnDetMovs.Click += (s, e) => VerMovimientosSeleccionados();

            pnlAcciones.Controls.Add(btnDetReimprimir);
            pnlAcciones.Controls.Add(btnDetMovs);

            pnlDetBody.Controls.AddRange(new Control[]
            {
                lblSeccion, lblDetTurnoNum, lblDetEstado, lblDetCajero, lblDetFechas,
                cardCuadratura, cardDesglose, pnlAcciones
            });

            panel.Controls.Add(pnlDetBody);
            panel.Controls.Add(pnlDetEmpty);
            return panel;
        }

        private Label CrearLineaDesglose(int y)
        {
            return new Label
            {
                Text = "",
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(12, y),
                Size = new Size(232, 18),
                BackColor = Color.Transparent
            };
        }

        private Panel CrearTarjetaDetalle(Point loc, Size size)
        {
            Panel p = new Panel { Location = loc, Size = size, BackColor = UITheme.InputBackground };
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
                using (GraphicsPath path = UITheme.CreateRoundedPath(rect, 7))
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

        private Button CrearPillFiltro(string texto, FiltroEstadoTurno tipo)
        {
            var btn = new Button
            {
                Text = texto,
                Size = new Size(116, 28),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Tag = tipo
            };
            if (tipo == FiltroEstadoTurno.ConDiferencia) btn.Width = 148;
            btn.FlatAppearance.BorderSize = 0;
            btn.Click += (s, e) =>
            {
                filtroActivo = tipo;
                ActualizarEstilosPills();
                AplicarFiltrosEnGrid();
            };
            return btn;
        }

        private void ActualizarEstilosPills()
        {
            Button[] pills = { pillTodos, pillAbiertos, pillCerrados, pillConDiferencia };
            foreach (var p in pills)
            {
                if (p == null) continue;
                var tipo = (FiltroEstadoTurno)p.Tag;
                bool activo = (tipo == filtroActivo);
                p.BackColor = activo ? UITheme.PrimaryColor : UITheme.InputBackground;
                p.ForeColor = activo ? Color.White : UITheme.TextSecondary;
            }
        }

        private void CargarTurnos(bool verTodo = false)
        {
            viendoTodo = verTodo;
            DateTime? ini = verTodo ? (DateTime?)null : dtpInicio.Value.Date;
            DateTime? fin = verTodo ? (DateTime?)null : dtpFin.Value.Date;

            _dtTurnosCache = CajaService.ObtenerHistorialTurnos(ini, fin);
            ActualizarConteoPills();
            AplicarFiltrosEnGrid();
        }

        private void ActualizarConteoPills()
        {
            if (_dtTurnosCache == null) return;
            int total = _dtTurnosCache.Rows.Count;
            int abiertos = 0, cerrados = 0, conDif = 0;

            foreach (DataRow row in _dtTurnosCache.Rows)
            {
                string est = row["Estado"] != DBNull.Value ? row["Estado"].ToString() : "";
                if (est == "ABIERTO") abiertos++;
                else cerrados++;

                decimal dif = row["Diferencia"] != DBNull.Value ? Convert.ToDecimal(row["Diferencia"]) : 0m;
                if (est == "CERRADO" && dif != 0m) conDif++;
            }

            pillTodos.Text = string.Format("Todos ({0})", total);
            pillAbiertos.Text = string.Format("Abiertos ({0})", abiertos);
            pillCerrados.Text = string.Format("Cerrados ({0})", cerrados);
            pillConDiferencia.Text = string.Format("Con Diferencia ({0})", conDif);
        }

        private void AplicarFiltrosEnGrid()
        {
            if (_dtTurnosCache == null) return;

            DataView dv = _dtTurnosCache.DefaultView;
            string filtro = "";

            if (filtroActivo == FiltroEstadoTurno.Abiertos)
                filtro = "Estado = 'ABIERTO'";
            else if (filtroActivo == FiltroEstadoTurno.Cerrados)
                filtro = "Estado = 'CERRADO'";
            else if (filtroActivo == FiltroEstadoTurno.ConDiferencia)
                filtro = "Estado = 'CERRADO' AND Diferencia <> 0";

            string texto = txtBuscar != null ? txtBuscar.Text.Trim().Replace("'", "''") : "";
            if (!string.IsNullOrEmpty(texto))
            {
                string fTexto = string.Format("(CONVERT([Turno #], 'System.String') LIKE '%{0}%' OR Cajero LIKE '%{0}%')", texto);
                filtro = string.IsNullOrEmpty(filtro) ? fTexto : "(" + filtro + ") AND " + fTexto;
            }

            dv.RowFilter = filtro;
            dgvTurnos.DataSource = dv;

            FormatearColumnasGrid();

            int mostrados = dv.Count;
            int total = _dtTurnosCache.Rows.Count;
            lblConteo.Text = mostrados == total
                ? string.Format("{0} turnos registrados", total)
                : string.Format("Mostrando {0} de {1} turnos", mostrados, total);

            ActualizarDetalle();
        }

        private void FormatearColumnasGrid()
        {
            if (dgvTurnos.Columns["Turno #"] != null)
            {
                dgvTurnos.Columns["Turno #"].FillWeight = 55;
                dgvTurnos.Columns["Turno #"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            }
            if (dgvTurnos.Columns["Estado"] != null)
            {
                dgvTurnos.Columns["Estado"].FillWeight = 75;
                dgvTurnos.Columns["Estado"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            }

            string[] colsMoneda = { "Fondo Inicial", "Ventas Efectivo", "Ventas Tarjeta", "Ventas Transf.", "Ingresos", "Egresos", "Esperado", "Real Contado", "Diferencia" };
            foreach (string col in colsMoneda)
            {
                if (dgvTurnos.Columns[col] != null)
                {
                    dgvTurnos.Columns[col].DefaultCellStyle.Format = "C0";
                    dgvTurnos.Columns[col].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
            }
        }

        private void DgvTurnos_CellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;

            string colName = dgvTurnos.Columns[e.ColumnIndex].Name;
            if (colName == "Estado")
            {
                e.PaintBackground(e.CellBounds, true);
                string val = e.Value != null ? e.Value.ToString() : "";
                bool esAbierto = val == "ABIERTO";
                Color badgeColor = esAbierto ? UITheme.SuccessColor : UITheme.TextMuted;

                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle pill = new Rectangle(
                    e.CellBounds.X + 8,
                    e.CellBounds.Y + (e.CellBounds.Height - 22) / 2,
                    Math.Max(40, e.CellBounds.Width - 16),
                    22);
                using (GraphicsPath path = UITheme.CreateRoundedPath(pill, 6))
                using (SolidBrush br = new SolidBrush(UITheme.WithAlpha(badgeColor, 26)))
                    e.Graphics.FillPath(br, path);

                TextRenderer.DrawText(e.Graphics, val, new Font("Segoe UI", 8f, FontStyle.Bold),
                    pill, badgeColor, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

                e.Handled = true;
            }
            else if (colName == "Diferencia" && e.Value != null && e.Value != DBNull.Value)
            {
                decimal dif = Convert.ToDecimal(e.Value);
                if (dif > 0)
                    e.CellStyle.ForeColor = UITheme.InfoColor;
                else if (dif < 0)
                    e.CellStyle.ForeColor = UITheme.DangerColor;
                else
                    e.CellStyle.ForeColor = UITheme.SuccessColor;
                e.CellStyle.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            }
        }

        private void ActualizarDetalle()
        {
            if (dgvTurnos.SelectedRows.Count == 0)
            {
                pnlDetEmpty.Visible = true;
                pnlDetBody.Visible = false;
                return;
            }

            DataGridViewRow row = dgvTurnos.SelectedRows[0];
            if (row.Cells["Turno #"].Value == null)
            {
                pnlDetEmpty.Visible = true;
                pnlDetBody.Visible = false;
                return;
            }

            pnlDetEmpty.Visible = false;
            pnlDetBody.Visible = true;

            int idTurno = Convert.ToInt32(row.Cells["Turno #"].Value);
            string cajero = row.Cells["Cajero"].Value != null ? row.Cells["Cajero"].Value.ToString() : "";
            string apertura = row.Cells["Apertura"].Value != null ? row.Cells["Apertura"].Value.ToString() : "";
            string cierre = row.Cells["Cierre"].Value != null && row.Cells["Cierre"].Value != DBNull.Value ? row.Cells["Cierre"].Value.ToString() : "En curso";
            string estado = row.Cells["Estado"].Value != null ? row.Cells["Estado"].Value.ToString() : "";

            decimal fondo = GetDecimalCell(row, "Fondo Inicial");
            decimal efectivo = GetDecimalCell(row, "Ventas Efectivo");
            decimal tarjeta = GetDecimalCell(row, "Ventas Tarjeta");
            decimal transf = GetDecimalCell(row, "Ventas Transf.");
            decimal ingresos = GetDecimalCell(row, "Ingresos");
            decimal egresos = GetDecimalCell(row, "Egresos");
            decimal esperado = GetDecimalCell(row, "Esperado");
            decimal real = GetDecimalCell(row, "Real Contado");
            decimal dif = GetDecimalCell(row, "Diferencia");

            lblDetTurnoNum.Text = string.Format("Turno #{0}", idTurno);
            bool abierto = estado == "ABIERTO";
            Color cEst = abierto ? UITheme.SuccessColor : UITheme.TextMuted;
            lblDetEstado.Text = estado;
            lblDetEstado.ForeColor = cEst;
            lblDetEstado.BackColor = UITheme.WithAlpha(cEst, 24);

            lblDetCajero.Text = "Cajero(a): " + cajero;
            lblDetFechas.Text = string.Format("Apertura: {0}\nCierre: {1}", apertura, cierre);

            lblDetEsperado.Text = string.Format("Efectivo esperado: {0:C0}", esperado);
            lblDetReal.Text = abierto ? "Efectivo contado: Pendiente" : string.Format("Efectivo contado: {0:C0}", real);

            if (abierto)
            {
                lblDetDiferencia.Text = "Turno en curso";
                lblDetDiferencia.ForeColor = UITheme.TextMuted;
            }
            else if (dif == 0)
            {
                lblDetDiferencia.Text = "Cuadrada ($0)";
                lblDetDiferencia.ForeColor = UITheme.SuccessColor;
            }
            else if (dif > 0)
            {
                lblDetDiferencia.Text = string.Format("Sobrante: +{0:C0}", dif);
                lblDetDiferencia.ForeColor = UITheme.InfoColor;
            }
            else
            {
                lblDetDiferencia.Text = string.Format("Faltante: {0:C0}", dif);
                lblDetDiferencia.ForeColor = UITheme.DangerColor;
            }

            lblDetFondo.Text = string.Format("Fondo inicial: {0:C0}", fondo);
            lblDetEfectivo.Text = string.Format("Ventas efectivo: {0:C0}", efectivo);
            lblDetTarjeta.Text = string.Format("Ventas tarjeta: {0:C0}", tarjeta);
            lblDetTransf.Text = string.Format("Transferencias: {0:C0}", transf);
            lblDetIngresos.Text = string.Format("Ingresos caja: {0:C0}", ingresos);
            lblDetEgresos.Text = string.Format("Egresos caja: {0:C0}", egresos);
        }

        private static decimal GetDecimalCell(DataGridViewRow row, string colName)
        {
            if (row.Cells[colName] == null || row.Cells[colName].Value == null || row.Cells[colName].Value == DBNull.Value)
                return 0m;
            return Convert.ToDecimal(row.Cells[colName].Value);
        }

        private void ReimprimirComprobanteSeleccionado()
        {
            if (dgvTurnos.SelectedRows.Count == 0)
            {
                MessageBox.Show("Por favor seleccione un turno de la lista.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            int idTurno = Convert.ToInt32(dgvTurnos.SelectedRows[0].Cells["Turno #"].Value);
            ResumenTurnoCaja resumen = CajaService.ObtenerResumenTurno(idTurno);
            if (resumen != null)
            {
                bool esCierreFinal = resumen.Estado == "CERRADO";
                CajaService.ImprimirTicketArqueo(resumen, esCierreFinal);
            }
        }

        private void VerMovimientosSeleccionados()
        {
            if (dgvTurnos.SelectedRows.Count == 0)
            {
                MessageBox.Show("Por favor seleccione un turno de la lista.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            int idTurno = Convert.ToInt32(dgvTurnos.SelectedRows[0].Cells["Turno #"].Value);
            DataTable dtMovs = CajaService.ObtenerMovimientosTurno(idTurno);

            using (Form dlg = new Form())
            {
                dlg.Text = string.Format("Movimientos de Caja Chica - Turno #{0}", idTurno);
                dlg.Size = new Size(740, 500);
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.BackColor = UITheme.DarkBackground;
                dlg.ForeColor = UITheme.TextPrimary;
                UITheme.AplicarIcono(dlg);

                Panel top = UITheme.CrearHeaderBar(
                    string.Format("Movimientos de Caja - Turno #{0}", idTurno),
                    "Detalle de ingresos y egresos registrados"
                );

                Panel gridWrap = new Panel
                {
                    Dock = DockStyle.Fill,
                    Padding = new Padding(14),
                    BackColor = UITheme.DarkBackground
                };

                DataGridView grid = new DataGridView
                {
                    Dock = DockStyle.Fill,
                    DataSource = dtMovs,
                    ReadOnly = true,
                    AllowUserToAddRows = false,
                    RowHeadersVisible = false,
                    SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                    AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
                };
                UITheme.StyleDataGridView(grid);

                if (grid.Columns["Monto"] != null)
                {
                    grid.Columns["Monto"].DefaultCellStyle.Format = "C0";
                    grid.Columns["Monto"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
                gridWrap.Controls.Add(grid);

                Panel bot = new Panel
                {
                    Dock = DockStyle.Bottom,
                    Height = 56,
                    Padding = new Padding(14, 10, 14, 10),
                    BackColor = UITheme.PanelBackground
                };
                bot.Paint += (s, e) =>
                {
                    using (Pen p = new Pen(UITheme.BorderColor, 1))
                        e.Graphics.DrawLine(p, 0, 0, bot.Width, 0);
                };
                RoundedButton btnCerrar = new RoundedButton
                {
                    Text = "Cerrar",
                    Dock = DockStyle.Right,
                    Width = 110,
                    ButtonColor = UITheme.SecondaryColor,
                    HoverColor = UITheme.LightenColor(UITheme.SecondaryColor, 20),
                    PressColor = UITheme.DarkenColor(UITheme.SecondaryColor, 15),
                    Radius = 7,
                    Cursor = Cursors.Hand
                };
                btnCerrar.Click += (s, e) => dlg.Close();
                bot.Controls.Add(btnCerrar);

                // Orden correcto: Fill, Bottom, Top
                dlg.Controls.Add(gridWrap);
                dlg.Controls.Add(bot);
                dlg.Controls.Add(top);

                dlg.ShowDialog(this);
            }
        }
    }
}
