using System;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using SistemaPOS.Helpers;
using SistemaPOS.Services;

namespace SistemaPOS.Forms
{
    public partial class HistorialAuditoriaForm : Form
    {
        private enum FiltroModuloAuditoria
        {
            Todos,
            Caja,
            Ventas,
            Inventario,
            Seguridad
        }

        private DateTimePicker dtpInicio;
        private DateTimePicker dtpFin;
        private TextBox txtFiltro;
        private Button btnLimpiarBusqueda;
        private DataGridView dgvAuditoria;
        private Label lblConteo;

        private Button pillTodos;
        private Button pillCaja;
        private Button pillVentas;
        private Button pillInventario;
        private Button pillSeguridad;
        private FiltroModuloAuditoria filtroModuloActivo = FiltroModuloAuditoria.Todos;

        // Panel lateral de detalle
        private Panel pnlDetalle;
        private Panel pnlDetEmpty;
        private Panel pnlDetBody;
        private Label lblDetId;
        private Label lblDetModulo;
        private Label lblDetAccion;
        private Label lblDetUsuario;
        private Label lblDetFecha;
        private TextBox txtDetDetalle;
        private Button btnCopiarDetalle;

        private DataTable _dtAuditoriaCache;

        public HistorialAuditoriaForm()
        {
            InitializeComponent();
            this.Load += (s, e) => CargarDatos();
        }

        private void InitializeComponent()
        {
            this.Text = "Registro de Auditoría y Seguridad | ZyncPOS";
            this.Size = new Size(1220, 690);
            this.MinimumSize = new Size(960, 520);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MaximizeBox = true;
            this.MinimizeBox = true;
            this.BackColor = UITheme.DarkBackground;
            this.ForeColor = UITheme.TextPrimary;
            this.KeyPreview = true;
            this.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.F5) CargarDatos();
                else if (e.KeyCode == Keys.Escape) this.Close();
            };
            UITheme.AplicarIcono(this);

            // ==========================================
            // HEADER
            // ==========================================
            Panel header = UITheme.CrearHeaderBar(
                "Registro de Auditoría y Trazabilidad",
                "Historial de acciones críticas realizadas en el sistema  •  F5 para actualizar"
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
                Size = new Size(300, 34),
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

            txtFiltro = new TextBox
            {
                Location = new Point(12, 8),
                Width = 254,
                Font = new Font("Segoe UI", 9.5f),
                BorderStyle = BorderStyle.None,
                BackColor = UITheme.InputBackground,
                ForeColor = UITheme.TextPrimary
            };

            Label lblPlaceholder = new Label
            {
                Text = "Buscar usuario, módulo, acción o detalle...",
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
                Location = new Point(270, 4),
                Size = new Size(24, 26),
                Cursor = Cursors.Hand,
                Visible = false
            };
            btnLimpiarBusqueda.FlatAppearance.BorderSize = 0;
            btnLimpiarBusqueda.Click += (s, e) => { txtFiltro.Text = ""; txtFiltro.Focus(); CargarDatos(); };
            lblPlaceholder.Click += (s, e) => txtFiltro.Focus();

            Action actualizarPlaceholder = () =>
            {
                bool vacio = string.IsNullOrEmpty(txtFiltro.Text);
                lblPlaceholder.Visible = vacio;
                btnLimpiarBusqueda.Visible = !vacio;
            };
            txtFiltro.TextChanged += (s, e) => { actualizarPlaceholder(); AplicarFiltrosEnGrid(); };
            txtFiltro.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) CargarDatos(); };
            txtFiltro.GotFocus += (s, e) => { if (!string.IsNullOrEmpty(txtFiltro.Text)) lblPlaceholder.Visible = false; };
            txtFiltro.LostFocus += (s, e) => actualizarPlaceholder();

            pnlSearch.Controls.Add(lblPlaceholder);
            pnlSearch.Controls.Add(txtFiltro);
            pnlSearch.Controls.Add(btnLimpiarBusqueda);

            // Rango de fechas
            Label lblDesde = new Label
            {
                Text = "Desde:",
                Font = new Font("Segoe UI", 8.75f, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(328, 19),
                AutoSize = true,
                BackColor = Color.Transparent
            };

            dtpInicio = new DateTimePicker
            {
                Location = new Point(376, 15),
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
                Location = new Point(496, 19),
                AutoSize = true,
                BackColor = Color.Transparent
            };

            dtpFin = new DateTimePicker
            {
                Location = new Point(540, 15),
                Width = 112,
                Format = DateTimePickerFormat.Short,
                Font = new Font("Segoe UI", 9.5f),
                Value = DateTime.Now
            };
            UITheme.StyleDateTimePicker(dtpFin);

            Button btnBuscar = new Button
            {
                Text = "Filtrar",
                Location = new Point(662, 12),
                Size = new Size(88, 34),
                Cursor = Cursors.Hand
            };
            UITheme.StyleButton(btnBuscar, UITheme.PrimaryColor);
            btnBuscar.Click += (s, e) => CargarDatos();

            Button btnTodos = CrearBotonSecundario("Últimos 30 días", new Size(122, 34));
            btnTodos.Location = new Point(758, 12);
            btnTodos.Click += (s, e) =>
            {
                txtFiltro.Clear();
                dtpInicio.Value = DateTime.Now.AddDays(-30);
                dtpFin.Value = DateTime.Now;
                filtroModuloActivo = FiltroModuloAuditoria.Todos;
                ActualizarEstilosPills();
                CargarDatos();
            };

            // Botón refrescar alineado a la derecha
            Button btnRefrescar = CrearBotonSecundario("⟳ Refrescar", new Size(110, 34));
            btnRefrescar.Location = new Point(pnlToolbar.Width - 126, 12);
            btnRefrescar.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnRefrescar.Click += (s, e) => CargarDatos();
            pnlToolbar.Controls.Add(btnRefrescar);

            // Fila 2: Pills de filtro rápido por módulo
            pillTodos = CrearPillFiltro("Todos (0)", FiltroModuloAuditoria.Todos, 110);
            pillTodos.Location = new Point(16, 58);

            pillCaja = CrearPillFiltro("Caja (0)", FiltroModuloAuditoria.Caja, 102);
            pillCaja.Location = new Point(134, 58);

            pillVentas = CrearPillFiltro("Ventas (0)", FiltroModuloAuditoria.Ventas, 110);
            pillVentas.Location = new Point(244, 58);

            pillInventario = CrearPillFiltro("Inventario (0)", FiltroModuloAuditoria.Inventario, 126);
            pillInventario.Location = new Point(362, 58);

            pillSeguridad = CrearPillFiltro("Seguridad / Otros (0)", FiltroModuloAuditoria.Seguridad, 162);
            pillSeguridad.Location = new Point(496, 58);

            lblConteo = new Label
            {
                Text = "Cargando...",
                Font = new Font("Segoe UI", 8.75f),
                ForeColor = UITheme.TextMuted,
                AutoSize = false,
                Size = new Size(300, 26),
                Location = new Point(pnlToolbar.Width - 316, 60),
                TextAlign = ContentAlignment.MiddleRight,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                BackColor = Color.Transparent
            };

            pnlToolbar.Controls.AddRange(new Control[]
            {
                pnlSearch, lblDesde, dtpInicio, lblHasta, dtpFin, btnBuscar, btnTodos,
                pillTodos, pillCaja, pillVentas, pillInventario, pillSeguridad, lblConteo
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
                Text = "Seleccione un evento para inspeccionar su detalle completo  •  F5 para actualizar",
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
            // PANEL LATERAL DERECHO: DETALLE DEL EVENTO
            // ==========================================
            pnlDetalle = ConstruirPanelDetalle();

            // ==========================================
            // GRILLA DE AUDITORÍA
            // ==========================================
            Panel pnlGridWrap = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UITheme.DarkBackground,
                Padding = new Padding(14, 12, 14, 12)
            };

            dgvAuditoria = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                RowHeadersVisible = false,
                EditMode = DataGridViewEditMode.EditProgrammatically
            };
            UITheme.StyleDataGridView(dgvAuditoria);
            dgvAuditoria.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgvAuditoria.ColumnHeadersHeight = 42;
            dgvAuditoria.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
            dgvAuditoria.RowTemplate.Height = 38;
            dgvAuditoria.DefaultCellStyle.Padding = new Padding(6, 4, 6, 4);
            dgvAuditoria.ColumnHeadersDefaultCellStyle.Padding = new Padding(6, 4, 6, 4);

            dgvAuditoria.CellPainting += DgvAuditoria_CellPainting;
            dgvAuditoria.SelectionChanged += (s, e) => ActualizarDetalle();

            pnlGridWrap.Controls.Add(dgvAuditoria);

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
                Text = "Seleccione un registro de la tabla para ver la trazabilidad completa del evento.",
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
                Text = "EVENTO SELECCIONADO",
                Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
                ForeColor = UITheme.TextMuted,
                Location = new Point(0, 0),
                AutoSize = true,
                BackColor = Color.Transparent
            };

            lblDetId = new Label
            {
                Text = "Evento #0",
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                ForeColor = UITheme.TextPrimary,
                Location = new Point(0, 20),
                Size = new Size(135, 28),
                BackColor = Color.Transparent
            };

            lblDetModulo = new Label
            {
                Text = "Módulo",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                ForeColor = UITheme.PrimaryColor,
                BackColor = UITheme.WithAlpha(UITheme.PrimaryColor, 22),
                Padding = new Padding(7, 3, 7, 3),
                AutoSize = true,
                Location = new Point(150, 23)
            };

            lblDetAccion = new Label
            {
                Text = "",
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                ForeColor = UITheme.AccentColor,
                Location = new Point(0, 54),
                Size = new Size(256, 38),
                BackColor = Color.Transparent
            };

            // Tarjeta de Origen
            Panel cardMeta = CrearTarjetaDetalle(new Point(0, 96), new Size(256, 74));
            Label lblTitMeta = new Label
            {
                Text = "ORIGEN DEL EVENTO",
                Font = new Font("Segoe UI", 7.25f, FontStyle.Bold),
                ForeColor = UITheme.TextMuted,
                Location = new Point(12, 10),
                AutoSize = true,
                BackColor = Color.Transparent
            };
            lblDetUsuario = new Label
            {
                Text = "Usuario: -",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = UITheme.TextPrimary,
                Location = new Point(12, 29),
                Size = new Size(232, 20),
                BackColor = Color.Transparent
            };
            lblDetFecha = new Label
            {
                Text = "Fecha: -",
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(12, 49),
                Size = new Size(232, 18),
                BackColor = Color.Transparent
            };
            cardMeta.Controls.AddRange(new Control[] { lblTitMeta, lblDetUsuario, lblDetFecha });

            // Tarjeta de Detalle Completo
            Label lblTitDetalle = new Label
            {
                Text = "DETALLE COMPLETO",
                Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
                ForeColor = UITheme.TextMuted,
                Location = new Point(0, 184),
                AutoSize = true,
                BackColor = Color.Transparent
            };

            Panel cardDetalle = CrearTarjetaDetalle(new Point(0, 204), new Size(256, 175));
            txtDetDetalle = new TextBox
            {
                Location = new Point(10, 10),
                Size = new Size(236, 155),
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BorderStyle = BorderStyle.None,
                Font = new Font("Segoe UI", 9f),
                BackColor = UITheme.InputBackground,
                ForeColor = UITheme.TextPrimary
            };
            cardDetalle.Controls.Add(txtDetDetalle);

            // Acción inferior
            Panel pnlAcciones = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 44,
                BackColor = Color.Transparent
            };

            btnCopiarDetalle = CrearBotonSecundario("Copiar Detalle", new Size(256, 36));
            btnCopiarDetalle.Location = new Point(0, 4);
            btnCopiarDetalle.Click += (s, e) =>
            {
                if (!string.IsNullOrEmpty(txtDetDetalle.Text))
                {
                    Clipboard.SetText(txtDetDetalle.Text);
                    MessageBox.Show("Detalle copiado al portapapeles.", "Auditoría", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            };
            pnlAcciones.Controls.Add(btnCopiarDetalle);

            pnlDetBody.Controls.AddRange(new Control[]
            {
                lblSeccion, lblDetId, lblDetModulo, lblDetAccion,
                cardMeta, lblTitDetalle, cardDetalle, pnlAcciones
            });

            panel.Controls.Add(pnlDetBody);
            panel.Controls.Add(pnlDetEmpty);
            return panel;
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

        private Button CrearPillFiltro(string texto, FiltroModuloAuditoria tipo, int width)
        {
            var btn = new Button
            {
                Text = texto,
                Size = new Size(width, 28),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Tag = tipo
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.Click += (s, e) =>
            {
                filtroModuloActivo = tipo;
                ActualizarEstilosPills();
                AplicarFiltrosEnGrid();
            };
            return btn;
        }

        private void ActualizarEstilosPills()
        {
            Button[] pills = { pillTodos, pillCaja, pillVentas, pillInventario, pillSeguridad };
            foreach (var p in pills)
            {
                if (p == null) continue;
                var tipo = (FiltroModuloAuditoria)p.Tag;
                bool activo = (tipo == filtroModuloActivo);
                p.BackColor = activo ? UITheme.PrimaryColor : UITheme.InputBackground;
                p.ForeColor = activo ? Color.White : UITheme.TextSecondary;
            }
        }

        private void CargarDatos()
        {
            _dtAuditoriaCache = AuditoriaService.ObtenerHistorial(dtpInicio.Value, dtpFin.Value, null);
            ActualizarConteoPills();
            AplicarFiltrosEnGrid();
        }

        private static bool PerteneceAModulo(string modulo, FiltroModuloAuditoria filtro)
        {
            if (filtro == FiltroModuloAuditoria.Todos) return true;
            string m = (modulo ?? "").ToLowerInvariant();
            if (filtro == FiltroModuloAuditoria.Caja) return m.Contains("caja") || m.Contains("turno");
            if (filtro == FiltroModuloAuditoria.Ventas) return m.Contains("venta") || m.Contains("cobro") || m.Contains("pos");
            if (filtro == FiltroModuloAuditoria.Inventario) return m.Contains("invent") || m.Contains("prod") || m.Contains("stock");
            // Seguridad / Otros
            return !(m.Contains("caja") || m.Contains("turno") || m.Contains("venta") || m.Contains("cobro") || m.Contains("pos") || m.Contains("invent") || m.Contains("prod") || m.Contains("stock"));
        }

        private void ActualizarConteoPills()
        {
            if (_dtAuditoriaCache == null) return;
            int total = _dtAuditoriaCache.Rows.Count;
            int caja = 0, ventas = 0, inv = 0, seg = 0;

            foreach (DataRow r in _dtAuditoriaCache.Rows)
            {
                string mod = r["Módulo"] != DBNull.Value ? r["Módulo"].ToString() : "";
                if (PerteneceAModulo(mod, FiltroModuloAuditoria.Caja)) caja++;
                else if (PerteneceAModulo(mod, FiltroModuloAuditoria.Ventas)) ventas++;
                else if (PerteneceAModulo(mod, FiltroModuloAuditoria.Inventario)) inv++;
                else seg++;
            }

            pillTodos.Text = string.Format("Todos ({0})", total);
            pillCaja.Text = string.Format("Caja ({0})", caja);
            pillVentas.Text = string.Format("Ventas ({0})", ventas);
            pillInventario.Text = string.Format("Inventario ({0})", inv);
            pillSeguridad.Text = string.Format("Seguridad / Otros ({0})", seg);
        }

        private void AplicarFiltrosEnGrid()
        {
            if (_dtAuditoriaCache == null) return;

            DataView dv = _dtAuditoriaCache.DefaultView;
            string filtro = "";

            if (filtroModuloActivo == FiltroModuloAuditoria.Caja)
                filtro = "(Módulo LIKE '%Caja%' OR Módulo LIKE '%Turno%')";
            else if (filtroModuloActivo == FiltroModuloAuditoria.Ventas)
                filtro = "(Módulo LIKE '%Venta%' OR Módulo LIKE '%Cobro%' OR Módulo LIKE '%POS%')";
            else if (filtroModuloActivo == FiltroModuloAuditoria.Inventario)
                filtro = "(Módulo LIKE '%Invent%' OR Módulo LIKE '%Prod%' OR Módulo LIKE '%Stock%')";
            else if (filtroModuloActivo == FiltroModuloAuditoria.Seguridad)
                filtro = "NOT (Módulo LIKE '%Caja%' OR Módulo LIKE '%Turno%' OR Módulo LIKE '%Venta%' OR Módulo LIKE '%Cobro%' OR Módulo LIKE '%POS%' OR Módulo LIKE '%Invent%' OR Módulo LIKE '%Prod%' OR Módulo LIKE '%Stock%')";

            string texto = txtFiltro != null ? txtFiltro.Text.Trim().Replace("'", "''") : "";
            if (!string.IsNullOrEmpty(texto))
            {
                string fTexto = string.Format("(Usuario LIKE '%{0}%' OR Módulo LIKE '%{0}%' OR Acción LIKE '%{0}%' OR Detalle LIKE '%{0}%')", texto);
                filtro = string.IsNullOrEmpty(filtro) ? fTexto : "(" + filtro + ") AND " + fTexto;
            }

            dv.RowFilter = filtro;
            dgvAuditoria.DataSource = dv;

            if (dgvAuditoria.Columns["ID"] != null)
            {
                dgvAuditoria.Columns["ID"].FillWeight = 8;
                dgvAuditoria.Columns["ID"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            }
            if (dgvAuditoria.Columns["Fecha/Hora"] != null) dgvAuditoria.Columns["Fecha/Hora"].FillWeight = 16;
            if (dgvAuditoria.Columns["Usuario"] != null) dgvAuditoria.Columns["Usuario"].FillWeight = 12;
            if (dgvAuditoria.Columns["Módulo"] != null)
            {
                dgvAuditoria.Columns["Módulo"].FillWeight = 12;
                dgvAuditoria.Columns["Módulo"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            }
            if (dgvAuditoria.Columns["Acción"] != null) dgvAuditoria.Columns["Acción"].FillWeight = 18;
            if (dgvAuditoria.Columns["Detalle"] != null) dgvAuditoria.Columns["Detalle"].FillWeight = 34;

            int mostrados = dv.Count;
            int total = _dtAuditoriaCache.Rows.Count;
            lblConteo.Text = mostrados == total
                ? string.Format("{0} eventos registrados", total)
                : string.Format("Mostrando {0} de {1} eventos", mostrados, total);

            ActualizarDetalle();
        }

        private Color ColorPorModulo(string modulo)
        {
            string m = (modulo ?? "").ToLowerInvariant();
            if (m.Contains("caja") || m.Contains("turno")) return UITheme.SuccessColor;
            if (m.Contains("venta") || m.Contains("cobro")) return UITheme.PrimaryColor;
            if (m.Contains("invent") || m.Contains("prod") || m.Contains("stock")) return UITheme.AccentColor;
            return UITheme.WarningColor;
        }

        private void DgvAuditoria_CellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;

            if (dgvAuditoria.Columns[e.ColumnIndex].Name == "Módulo")
            {
                e.PaintBackground(e.CellBounds, true);
                string val = e.Value != null ? e.Value.ToString() : "";
                Color badgeColor = ColorPorModulo(val);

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
                    pill, badgeColor, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

                e.Handled = true;
            }
        }

        private void ActualizarDetalle()
        {
            if (dgvAuditoria.SelectedRows.Count == 0)
            {
                pnlDetEmpty.Visible = true;
                pnlDetBody.Visible = false;
                return;
            }

            DataGridViewRow row = dgvAuditoria.SelectedRows[0];
            if (row.Cells["ID"].Value == null)
            {
                pnlDetEmpty.Visible = true;
                pnlDetBody.Visible = false;
                return;
            }

            pnlDetEmpty.Visible = false;
            pnlDetBody.Visible = true;

            string id = row.Cells["ID"].Value.ToString();
            string fecha = row.Cells["Fecha/Hora"].Value != null ? row.Cells["Fecha/Hora"].Value.ToString() : "";
            string usuario = row.Cells["Usuario"].Value != null ? row.Cells["Usuario"].Value.ToString() : "";
            string modulo = row.Cells["Módulo"].Value != null ? row.Cells["Módulo"].Value.ToString() : "";
            string accion = row.Cells["Acción"].Value != null ? row.Cells["Acción"].Value.ToString() : "";
            string detalle = row.Cells["Detalle"].Value != null ? row.Cells["Detalle"].Value.ToString() : "";

            lblDetId.Text = "Evento #" + id;
            Color cMod = ColorPorModulo(modulo);
            lblDetModulo.Text = modulo;
            lblDetModulo.ForeColor = cMod;
            lblDetModulo.BackColor = UITheme.WithAlpha(cMod, 24);

            lblDetAccion.Text = accion;
            lblDetUsuario.Text = "Usuario: " + usuario;
            lblDetFecha.Text = "Fecha: " + fecha;
            txtDetDetalle.Text = detalle;
        }
    }
}
