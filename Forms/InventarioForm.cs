using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using SistemaPOS.Data;
using SistemaPOS.Helpers;
using SistemaPOS.Models;
using SistemaPOS.Services;

namespace SistemaPOS.Forms
{
    public partial class InventarioForm : Form
    {
        private enum FiltroEstadoInventario
        {
            Todos,
            BajoStock,
            PorVencer,
            Vencidos
        }

        private DataGridView dgvProductos;
        private TextBox txtBuscar;
        private Button btnLimpiarBusqueda;
        private ComboBox cboCategoria;
        private Label lblConteo;

        // Pills de filtro rápido
        private Button pillTodos;
        private Button pillBajoStock;
        private Button pillPorVencer;
        private Button pillVencidos;
        private FiltroEstadoInventario filtroActivo = FiltroEstadoInventario.Todos;

        // Panel lateral de detalle
        private Panel pnlDetalle;
        private Panel pnlDetEmpty;
        private Panel pnlDetBody;
        private Label lblDetCategoria;
        private Label lblDetEstado;
        private Label lblDetNombre;
        private Label lblDetCodigo;
        private Label lblDetPrecioVenta;
        private Label lblDetPrecioCompra;
        private Label lblDetMargen;
        private Label lblDetStockValor;
        private Label lblDetStockMin;
        private Panel pnlStockBar;
        private Label lblDetCaducidad;
        private Label lblDetLote;
        private Button btnDetEditar;
        private Button btnDetAjustar;
        private Button btnDetMerma;
        private Button btnDetMovs;
        private Button btnDetEliminar;

        private List<Producto> _productosCache = new List<Producto>();
        private Producto _productoSeleccionado;
        private string filtroVencimientoInicial = null;

        public InventarioForm(string filtroVencimiento = null)
        {
            this.filtroVencimientoInicial = filtroVencimiento;

            if (!SesionActual.TienePermiso(Permiso.VerInventario))
            {
                MessageBox.Show("No tiene permisos para acceder al inventario.", "Acceso Denegado",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                this.DialogResult = DialogResult.Cancel;
                return;
            }

            InitializeComponent();

            if (!string.IsNullOrEmpty(filtroVencimientoInicial))
            {
                if (filtroVencimientoInicial.IndexOf("Vencid", StringComparison.OrdinalIgnoreCase) >= 0)
                    filtroActivo = FiltroEstadoInventario.Vencidos;
                else if (filtroVencimientoInicial.IndexOf("Crític", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         filtroVencimientoInicial.IndexOf("Próxim", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         filtroVencimientoInicial.IndexOf("Vencer", StringComparison.OrdinalIgnoreCase) >= 0)
                    filtroActivo = FiltroEstadoInventario.PorVencer;
            }

            CargarProductos();
        }

        private void InitializeComponent()
        {
            this.Text = "Gestión de Inventario | ZyncPOS";
            this.Size = new Size(1240, 720);
            this.MinimumSize = new Size(1020, 560);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MaximizeBox = true;
            this.MinimizeBox = true;
            this.BackColor = UITheme.DarkBackground;
            this.KeyPreview = true;
            this.KeyDown += (s, e) => { if (e.KeyCode == Keys.F5) CargarProductos(); };
            UITheme.AplicarIcono(this);

            // ══════════════════════════════════════════
            // HEADER
            // ══════════════════════════════════════════
            Panel header = UITheme.CrearHeaderBar(
                "Gestión de Inventario",
                "Administre su catálogo, precios, stock y vencimientos  •  F5 para actualizar");

            // ══════════════════════════════════════════
            // TOOLBAR SUPERIOR (Buscador + Categoría + Acciones + Pills)
            // ══════════════════════════════════════════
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

            // Buscador moderno con bordes redondeados
            Panel pnlSearch = new Panel
            {
                Location = new Point(16, 12),
                Size = new Size(310, 34),
                BackColor = UITheme.InputBackground
            };
            pnlSearch.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle rect = new Rectangle(0, 0, pnlSearch.Width - 1, pnlSearch.Height - 1);
                using (GraphicsPath path = UITheme.CreateRoundedPath(rect, 7))
                using (Pen p = new Pen(UITheme.BorderLight, 1))
                {
                    e.Graphics.DrawPath(p, path);
                }
            };

            Label lblIconSearch = new Label
            {
                Text = "🔍",
                Font = UITheme.CreateIconGlyphFont("🔍", 10f),
                ForeColor = UITheme.TextMuted,
                Location = new Point(8, 7),
                Size = new Size(22, 20),
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleCenter
            };

            txtBuscar = new TextBox
            {
                Location = new Point(34, 8),
                Width = 244,
                Font = new Font("Segoe UI", 9.75f),
                BorderStyle = BorderStyle.None,
                BackColor = UITheme.InputBackground,
                ForeColor = UITheme.TextPrimary
            };

            Label lblPlaceholder = new Label
            {
                Text = "Buscar producto, código, SKU o lote...",
                Font = new Font("Segoe UI", 9.25f),
                ForeColor = UITheme.TextMuted,
                Location = new Point(34, 8),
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
                Location = new Point(282, 4),
                Size = new Size(24, 26),
                Cursor = Cursors.Hand,
                Visible = false
            };
            btnLimpiarBusqueda.FlatAppearance.BorderSize = 0;
            btnLimpiarBusqueda.Click += (s, e) => { txtBuscar.Text = ""; txtBuscar.Focus(); };

            lblPlaceholder.Click += (s, e) => txtBuscar.Focus();
            lblIconSearch.Click += (s, e) => txtBuscar.Focus();

            Action actualizarPlaceholder = () =>
            {
                bool vacio = string.IsNullOrEmpty(txtBuscar.Text);
                lblPlaceholder.Visible = vacio;
                btnLimpiarBusqueda.Visible = !vacio;
            };

            txtBuscar.TextChanged += (s, e) =>
            {
                actualizarPlaceholder();
                CargarProductos();
            };
            txtBuscar.GotFocus += (s, e) => { if (!string.IsNullOrEmpty(txtBuscar.Text)) lblPlaceholder.Visible = false; };
            txtBuscar.LostFocus += (s, e) => actualizarPlaceholder();

            pnlSearch.Controls.Add(lblPlaceholder);
            pnlSearch.Controls.Add(txtBuscar);
            pnlSearch.Controls.Add(lblIconSearch);
            pnlSearch.Controls.Add(btnLimpiarBusqueda);

            // ComboBox de categorías
            cboCategoria = new ComboBox
            {
                Width = 195,
                Height = 34,
                Location = new Point(336, 13),
                DropDownStyle = ComboBoxStyle.DropDownList,
                ItemHeight = 24
            };
            UITheme.StyleComboBox(cboCategoria);
            cboCategoria.DrawMode = DrawMode.OwnerDrawFixed;
            cboCategoria.DrawItem += (s, e) =>
            {
                e.DrawBackground();
                var cbo = (ComboBox)s;
                bool sel = (e.State & DrawItemState.Selected) != 0;
                using (SolidBrush bg = new SolidBrush(sel ? UITheme.PrimaryColor : UITheme.InputBackground))
                    e.Graphics.FillRectangle(bg, e.Bounds);
                if (e.Index >= 0)
                    using (SolidBrush fg = new SolidBrush(sel ? Color.White : UITheme.TextPrimary))
                        e.Graphics.DrawString(cbo.GetItemText(cbo.Items[e.Index]),
                            cbo.Font, fg, e.Bounds.X + 8, e.Bounds.Y + 4);
            };
            cboCategoria.SelectedIndexChanged += (s, e) => CargarProductos();

            // Botones de acción en fila 1 (alineados a la derecha para responsividad)
            int rightX = pnlToolbar.Width - 16;

            // 1. Botón Primario: + Nuevo Producto
            if (SesionActual.TienePermiso(Permiso.EditarProductos))
            {
                Button btnAgregar = new Button
                {
                    Text = "+ Nuevo Producto",
                    Size = new Size(152, 34),
                    Location = new Point(rightX - 152, 12),
                    Anchor = AnchorStyles.Top | AnchorStyles.Right
                };
                UITheme.StyleButton(btnAgregar, UITheme.PrimaryColor);
                btnAgregar.Click += BtnAgregar_Click;
                pnlToolbar.Controls.Add(btnAgregar);
                rightX -= 160;
            }

            // 2. Botón Menú Herramientas ▾
            ContextMenuStrip menuHerramientas = ConstruirMenuHerramientas();
            Button btnHerramientas = CrearBotonSecundario("Herramientas ▾", new Size(130, 34));
            btnHerramientas.Location = new Point(rightX - 130, 12);
            btnHerramientas.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnHerramientas.Click += (s, e) => menuHerramientas.Show(btnHerramientas, new Point(0, btnHerramientas.Height + 4));
            pnlToolbar.Controls.Add(btnHerramientas);
            rightX -= 138;

            // 3. Botón Escanear
            Button btnEscanearCam = CrearBotonSecundario("Escanear", new Size(96, 34));
            btnEscanearCam.Location = new Point(rightX - 96, 12);
            btnEscanearCam.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnEscanearCam.Click += (s, e) =>
            {
                using (var cam = new CameraScannerForm(false))
                {
                    if (cam.ShowDialog() == DialogResult.OK && !string.IsNullOrEmpty(cam.CodigoEscaneado))
                        txtBuscar.Text = cam.CodigoEscaneado;
                }
            };
            pnlToolbar.Controls.Add(btnEscanearCam);
            rightX -= 104;

            // 4. Botón Refrescar
            Button btnActualizar = CrearBotonSecundario("⟳ Refrescar", new Size(106, 34));
            btnActualizar.Location = new Point(rightX - 106, 12);
            btnActualizar.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnActualizar.Click += (s, e) => CargarProductos();
            pnlToolbar.Controls.Add(btnActualizar);

            // Fila 2 (Y = 58): Pills interactivas de estado
            pillTodos = CrearPillFiltro("Todos (0)", FiltroEstadoInventario.Todos);
            pillTodos.Location = new Point(16, 58);

            pillBajoStock = CrearPillFiltro("Bajo Stock (0)", FiltroEstadoInventario.BajoStock);
            pillBajoStock.Location = new Point(128, 58);

            pillPorVencer = CrearPillFiltro("Por Vencer (0)", FiltroEstadoInventario.PorVencer);
            pillPorVencer.Location = new Point(260, 58);

            pillVencidos = CrearPillFiltro("Vencidos (0)", FiltroEstadoInventario.Vencidos);
            pillVencidos.Location = new Point(394, 58);

            lblConteo = new Label
            {
                Text = "Cargando...",
                Font = new Font("Segoe UI", 8.75f),
                ForeColor = UITheme.TextMuted,
                AutoSize = false,
                Size = new Size(340, 26),
                Location = new Point(pnlToolbar.Width - 356, 60),
                TextAlign = ContentAlignment.MiddleRight,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                BackColor = Color.Transparent
            };

            pnlToolbar.Controls.AddRange(new Control[]
            {
                pnlSearch, cboCategoria,
                pillTodos, pillBajoStock, pillPorVencer, pillVencidos, lblConteo
            });

            // ══════════════════════════════════════════
            // BARRA INFERIOR MINIMALISTA
            // ══════════════════════════════════════════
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
                Text = "Doble clic en un producto para editar  •  F5 para actualizar",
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

            // ══════════════════════════════════════════
            // PANEL LATERAL DERECHO: PRODUCTO SELECCIONADO
            // ══════════════════════════════════════════
            pnlDetalle = ConstruirPanelDetalle();

            // ══════════════════════════════════════════
            // DATAGRIDVIEW DE PRODUCTOS
            // ══════════════════════════════════════════
            Panel pnlGridWrap = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UITheme.DarkBackground,
                Padding = new Padding(14, 12, 14, 12)
            };

            dgvProductos = new DataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                ReadOnly = true,
                EditMode = DataGridViewEditMode.EditProgrammatically
            };
            UITheme.StyleDataGridView(dgvProductos);
            dgvProductos.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgvProductos.ColumnHeadersHeight = 42;
            dgvProductos.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
            dgvProductos.RowTemplate.Height = 42;
            dgvProductos.DefaultCellStyle.Padding = new Padding(8, 4, 8, 4);
            dgvProductos.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 4, 8, 4);

            ConfigurarColumnas();

            dgvProductos.CellPainting += DgvProductos_CellPainting;
            dgvProductos.DoubleClick += (s, e) => { if (SesionActual.TienePermiso(Permiso.EditarProductos)) BtnEditar_Click(s, e); };
            dgvProductos.SelectionChanged += (s, e) => ActualizarDetalle();

            pnlGridWrap.Controls.Add(dgvProductos);

            // Orden de apilado Dock
            this.Controls.Add(pnlGridWrap);   // Fill
            this.Controls.Add(pnlDetalle);    // Right
            this.Controls.Add(pnlFooter);     // Bottom
            this.Controls.Add(pnlToolbar);    // Top
            this.Controls.Add(header);        // Top exterior

            CargarCategorias();
            ActualizarEstilosPills();
            ActualizarDetalle();
        }

        private ContextMenuStrip ConstruirMenuHerramientas()
        {
            var menu = new ContextMenuStrip
            {
                BackColor = UITheme.PanelBackground,
                ForeColor = UITheme.TextPrimary,
                Font = new Font("Segoe UI", 9.5f)
            };

            if (SesionActual.TienePermiso(Permiso.EditarProductos))
            {
                var itemImportar = new ToolStripMenuItem("Importar productos desde CSV...");
                itemImportar.Click += (s, e) =>
                {
                    using (var f = new ImportarProductosForm())
                    {
                        if (f.ShowDialog(this) == DialogResult.OK)
                            CargarProductos();
                    }
                };
                menu.Items.Add(itemImportar);

                var itemCategoria = new ToolStripMenuItem("Nueva categoría...");
                itemCategoria.Click += BtnNuevaCategoria_Click;
                menu.Items.Add(itemCategoria);

                menu.Items.Add(new ToolStripSeparator());
            }

            var itemMermas = new ToolStripMenuItem("Historial de mermas...");
            itemMermas.Click += (s, e) =>
            {
                using (var hm = new HistorialMermasForm())
                    hm.ShowDialog(this);
                CargarProductos();
            };
            menu.Items.Add(itemMermas);

            var itemBalanza = new ToolStripMenuItem("Exportar PLUs balanza...");
            itemBalanza.Click += BtnExportarPlusBalanza_Click;
            menu.Items.Add(itemBalanza);

            menu.Items.Add(new ToolStripSeparator());

            var itemDiag = new ToolStripMenuItem("Diagnóstico de escáner...");
            itemDiag.Click += (s, e) =>
            {
                using (var test = new ScannerTestForm())
                {
                    test.ShowDialog();
                    CargarProductos();
                }
            };
            menu.Items.Add(itemDiag);

            return menu;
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

        private Button CrearPillFiltro(string texto, FiltroEstadoInventario tipo)
        {
            var btn = new Button
            {
                Text = texto,
                Size = new Size(120, 28),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.75f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Tag = tipo
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.Click += (s, e) =>
            {
                filtroActivo = tipo;
                ActualizarEstilosPills();
                CargarProductos();
            };
            btn.Paint += PillFiltro_Paint;
            return btn;
        }

        private void PillFiltro_Paint(object sender, PaintEventArgs e)
        {
            var btn = (Button)sender;
            var tipo = (FiltroEstadoInventario)btn.Tag;
            bool activo = (filtroActivo == tipo);

            Color accent;
            switch (tipo)
            {
                case FiltroEstadoInventario.BajoStock: accent = UITheme.WarningColor; break;
                case FiltroEstadoInventario.PorVencer: accent = ThemeEngine.Pick(Color.FromArgb(234, 88, 12), Color.FromArgb(251, 146, 60)); break;
                case FiltroEstadoInventario.Vencidos: accent = UITheme.DangerColor; break;
                default: accent = UITheme.PrimaryColor; break;
            }

            Color bg = activo
                ? accent
                : ThemeEngine.Pick(Color.FromArgb(241, 245, 249), Color.FromArgb(30, 41, 59));
            Color fg = activo ? Color.White : UITheme.TextSecondary;
            Color border = activo ? accent : UITheme.BorderColor;

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            Rectangle rect = new Rectangle(0, 0, btn.Width - 1, btn.Height - 1);
            using (GraphicsPath path = UITheme.CreateRoundedPath(rect, 13))
            {
                using (SolidBrush br = new SolidBrush(bg))
                    e.Graphics.FillPath(br, path);
                using (Pen pen = new Pen(border, 1))
                    e.Graphics.DrawPath(pen, path);
            }
            TextRenderer.DrawText(e.Graphics, btn.Text, btn.Font,
                new Rectangle(0, 0, btn.Width, btn.Height),
                fg, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        private void ActualizarEstilosPills()
        {
            pillTodos?.Invalidate();
            pillBajoStock?.Invalidate();
            pillPorVencer?.Invalidate();
            pillVencidos?.Invalidate();
        }

        // ══════════════════════════════════════════
        // PANEL LATERAL DE DETALLE
        // ══════════════════════════════════════════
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

            // Estado vacío
            pnlDetEmpty = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
            Label lblEmpty = new Label
            {
                Text = "Seleccione un producto de la tabla para ver su ficha y acciones rápidas.",
                Font = new Font("Segoe UI", 9.5f),
                ForeColor = UITheme.TextMuted,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.Transparent
            };
            pnlDetEmpty.Controls.Add(lblEmpty);

            // Cuerpo con datos
            pnlDetBody = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Visible = false };

            Label lblSeccion = new Label
            {
                Text = "PRODUCTO SELECCIONADO",
                Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
                ForeColor = UITheme.TextMuted,
                Location = new Point(0, 0),
                AutoSize = true,
                BackColor = Color.Transparent
            };

            lblDetCategoria = new Label
            {
                Text = "Categoría",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                ForeColor = UITheme.PrimaryColor,
                BackColor = UITheme.WithAlpha(UITheme.PrimaryColor, 22),
                Padding = new Padding(6, 2, 6, 2),
                AutoSize = true,
                Location = new Point(0, 22)
            };

            lblDetEstado = new Label
            {
                Text = "Activo",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                ForeColor = UITheme.SuccessColor,
                BackColor = UITheme.WithAlpha(UITheme.SuccessColor, 22),
                Padding = new Padding(6, 2, 6, 2),
                AutoSize = true,
                Location = new Point(185, 22)
            };

            lblDetNombre = new Label
            {
                Text = "",
                Font = new Font("Segoe UI", 12f, FontStyle.Bold),
                ForeColor = UITheme.TextPrimary,
                Location = new Point(0, 52),
                Size = new Size(256, 46),
                BackColor = Color.Transparent
            };

            lblDetCodigo = new Label
            {
                Text = "",
                Font = new Font("Segoe UI", 8.75f),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(0, 100),
                Size = new Size(256, 20),
                BackColor = Color.Transparent
            };

            // Tarjeta de Precios
            Panel cardPrecios = CrearTarjetaDetalle(new Point(0, 128), new Size(256, 98));
            Label lblTitPV = new Label
            {
                Text = "PRECIO DE VENTA",
                Font = new Font("Segoe UI", 7.25f, FontStyle.Bold),
                ForeColor = UITheme.TextMuted,
                Location = new Point(12, 10),
                AutoSize = true,
                BackColor = Color.Transparent
            };
            lblDetPrecioVenta = new Label
            {
                Text = "$0",
                Font = new Font("Segoe UI", 16f, FontStyle.Bold),
                ForeColor = UITheme.TextPrimary,
                Location = new Point(10, 24),
                Size = new Size(232, 30),
                BackColor = Color.Transparent
            };
            lblDetPrecioCompra = new Label
            {
                Text = "Compra: $0",
                Font = new Font("Segoe UI", 8.75f),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(12, 64),
                Size = new Size(135, 20),
                BackColor = Color.Transparent
            };
            lblDetMargen = new Label
            {
                Text = "Margen: 0%",
                Font = new Font("Segoe UI", 8.75f, FontStyle.Bold),
                ForeColor = UITheme.SuccessColor,
                Location = new Point(146, 64),
                Size = new Size(98, 20),
                TextAlign = ContentAlignment.MiddleRight,
                BackColor = Color.Transparent
            };
            cardPrecios.Controls.AddRange(new Control[] { lblTitPV, lblDetPrecioVenta, lblDetPrecioCompra, lblDetMargen });

            // Tarjeta de Stock
            Panel cardStock = CrearTarjetaDetalle(new Point(0, 236), new Size(256, 84));
            Label lblTitStock = new Label
            {
                Text = "CONTROL DE STOCK",
                Font = new Font("Segoe UI", 7.25f, FontStyle.Bold),
                ForeColor = UITheme.TextMuted,
                Location = new Point(12, 10),
                AutoSize = true,
                BackColor = Color.Transparent
            };
            lblDetStockValor = new Label
            {
                Text = "0 uds.",
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                ForeColor = UITheme.TextPrimary,
                Location = new Point(12, 28),
                Size = new Size(130, 26),
                BackColor = Color.Transparent
            };
            lblDetStockMin = new Label
            {
                Text = "Mín: 0",
                Font = new Font("Segoe UI", 8.75f),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(145, 33),
                Size = new Size(99, 20),
                TextAlign = ContentAlignment.MiddleRight,
                BackColor = Color.Transparent
            };
            pnlStockBar = new Panel
            {
                Location = new Point(12, 62),
                Size = new Size(232, 8),
                BackColor = UITheme.BorderColor
            };
            pnlStockBar.Paint += PnlStockBar_Paint;
            cardStock.Controls.AddRange(new Control[] { lblTitStock, lblDetStockValor, lblDetStockMin, pnlStockBar });

            // Info de Caducidad y Lote
            lblDetCaducidad = new Label
            {
                Text = "",
                Font = new Font("Segoe UI", 8.75f, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(0, 330),
                Size = new Size(256, 20),
                BackColor = Color.Transparent
            };
            lblDetLote = new Label
            {
                Text = "",
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = UITheme.TextMuted,
                Location = new Point(0, 350),
                Size = new Size(256, 20),
                BackColor = Color.Transparent
            };

            // Acciones contextuales en la parte inferior del panel
            Panel pnlAcciones = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 132,
                BackColor = Color.Transparent
            };

            int yAcc = 0;
            if (SesionActual.TienePermiso(Permiso.EditarProductos))
            {
                btnDetEditar = new Button
                {
                    Text = "Editar Producto",
                    Location = new Point(0, yAcc),
                    Size = new Size(256, 36)
                };
                UITheme.StyleButton(btnDetEditar, UITheme.PrimaryColor);
                btnDetEditar.Click += BtnEditar_Click;
                pnlAcciones.Controls.Add(btnDetEditar);
                yAcc += 44;
            }

            if (SesionActual.TienePermiso(Permiso.AjustarStock))
            {
                btnDetAjustar = CrearBotonSecundario("Ajustar Stock", new Size(124, 34));
                btnDetAjustar.Location = new Point(0, yAcc);
                btnDetAjustar.Click += BtnAjustarStock_Click;

                btnDetMerma = CrearBotonSecundario("Merma", new Size(124, 34));
                btnDetMerma.Location = new Point(132, yAcc);
                btnDetMerma.Click += BtnRegistrarMerma_Click;

                pnlAcciones.Controls.Add(btnDetAjustar);
                pnlAcciones.Controls.Add(btnDetMerma);
                yAcc += 42;
            }

            btnDetMovs = CrearBotonSecundario("Movimientos", new Size(SesionActual.TienePermiso(Permiso.EditarProductos) ? 124 : 256, 34));
            btnDetMovs.Location = new Point(0, yAcc);
            btnDetMovs.Click += BtnHistorial_Click;
            pnlAcciones.Controls.Add(btnDetMovs);

            if (SesionActual.TienePermiso(Permiso.EditarProductos))
            {
                btnDetEliminar = new Button
                {
                    Text = "Eliminar",
                    Location = new Point(132, yAcc),
                    Size = new Size(124, 34)
                };
                UITheme.StyleButton(btnDetEliminar, UITheme.DangerColor);
                btnDetEliminar.Click += BtnEliminar_Click;
                pnlAcciones.Controls.Add(btnDetEliminar);
            }

            pnlDetBody.Controls.AddRange(new Control[]
            {
                lblSeccion, lblDetCategoria, lblDetEstado, lblDetNombre, lblDetCodigo,
                cardPrecios, cardStock, lblDetCaducidad, lblDetLote, pnlAcciones
            });

            panel.Controls.Add(pnlDetBody);
            panel.Controls.Add(pnlDetEmpty);
            return panel;
        }

        private Panel CrearTarjetaDetalle(Point loc, Size size)
        {
            var card = new Panel
            {
                Location = loc,
                Size = size,
                BackColor = UITheme.InputBackground
            };
            card.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle rect = new Rectangle(0, 0, card.Width - 1, card.Height - 1);
                using (GraphicsPath path = UITheme.CreateRoundedPath(rect, 8))
                using (Pen p = new Pen(UITheme.BorderColor, 1))
                {
                    e.Graphics.DrawPath(p, path);
                }
            };
            return card;
        }

        private void PnlStockBar_Paint(object sender, PaintEventArgs e)
        {
            var p = (Panel)sender;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush bg = new SolidBrush(UITheme.BorderColor))
                e.Graphics.FillRectangle(bg, 0, 0, p.Width, p.Height);

            if (_productoSeleccionado == null) return;

            int actual = Math.Max(0, _productoSeleccionado.StockActual);
            int refMax = Math.Max(_productoSeleccionado.StockMinimo * 2, Math.Max(actual, 10));
            float pct = Math.Min(1f, (float)actual / refMax);
            int fillW = Math.Max(actual > 0 ? 6 : 0, (int)(p.Width * pct));

            Color barColor = _productoSeleccionado.SinStock()
                ? UITheme.DangerColor
                : (_productoSeleccionado.TieneBajoStock() ? UITheme.WarningColor : UITheme.SuccessColor);

            if (fillW > 0)
            {
                using (SolidBrush fg = new SolidBrush(barColor))
                    e.Graphics.FillRectangle(fg, 0, 0, fillW, p.Height);
            }
        }

        // ──────────────────────────────────────────────────────────────────────
        // CONFIGURACIÓN DE COLUMNAS DEL GRID
        // ──────────────────────────────────────────────────────────────────────
        private void ConfigurarColumnas()
        {
            dgvProductos.Columns.Clear();
            dgvProductos.Columns.Add("IdProducto", "ID");
            dgvProductos.Columns.Add("Codigo", "Código");
            dgvProductos.Columns.Add("Nombre", "Producto");
            dgvProductos.Columns.Add("Categoria", "Categoría");
            dgvProductos.Columns.Add("PrecioCompra", "P. Compra");
            dgvProductos.Columns.Add("PrecioVenta", "P. Venta");
            dgvProductos.Columns.Add("Margen", "Margen");
            dgvProductos.Columns.Add("Stock", "Stock");
            dgvProductos.Columns.Add("Caducidad", "Vencimiento");
            dgvProductos.Columns.Add("Estado", "Estado");

            dgvProductos.Columns["IdProducto"].Visible = false;

            dgvProductos.Columns["Codigo"].FillWeight = 78;
            dgvProductos.Columns["Nombre"].FillWeight = 175;
            dgvProductos.Columns["Categoria"].FillWeight = 78;
            dgvProductos.Columns["PrecioCompra"].FillWeight = 62;
            dgvProductos.Columns["PrecioVenta"].FillWeight = 62;
            dgvProductos.Columns["Margen"].FillWeight = 56;
            dgvProductos.Columns["Stock"].FillWeight = 68;
            dgvProductos.Columns["Caducidad"].FillWeight = 98;
            dgvProductos.Columns["Estado"].FillWeight = 56;

            dgvProductos.Columns["Codigo"].MinimumWidth = 95;
            dgvProductos.Columns["Nombre"].MinimumWidth = 170;
            dgvProductos.Columns["Categoria"].MinimumWidth = 85;
            dgvProductos.Columns["PrecioCompra"].MinimumWidth = 76;
            dgvProductos.Columns["PrecioVenta"].MinimumWidth = 76;
            dgvProductos.Columns["Margen"].MinimumWidth = 68;
            dgvProductos.Columns["Stock"].MinimumWidth = 76;
            dgvProductos.Columns["Caducidad"].MinimumWidth = 108;
            dgvProductos.Columns["Estado"].MinimumWidth = 66;

            dgvProductos.Columns["PrecioCompra"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            dgvProductos.Columns["PrecioVenta"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            dgvProductos.Columns["Margen"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dgvProductos.Columns["Stock"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dgvProductos.Columns["Caducidad"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dgvProductos.Columns["Estado"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        }

        private void DgvProductos_CellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;

            string colName = dgvProductos.Columns[e.ColumnIndex].Name;
            if (colName != "Stock" && colName != "Caducidad" && colName != "Estado") return;

            int id = Convert.ToInt32(dgvProductos.Rows[e.RowIndex].Cells["IdProducto"].Value);
            Producto prod = _productosCache.FirstOrDefault(p => p.IdProducto == id);
            if (prod == null) return;

            bool selected = (e.State & DataGridViewElementStates.Selected) != 0;
            e.PaintBackground(e.CellBounds, true);

            string texto = e.FormattedValue != null ? e.FormattedValue.ToString() : "";
            Color pillBg = Color.Transparent;
            Color pillFg = selected ? Color.White : UITheme.TextPrimary;
            bool drawPill = false;

            if (colName == "Stock")
            {
                if (prod.SinStock())
                {
                    drawPill = true;
                    pillBg = selected ? Color.FromArgb(185, 28, 28) : ThemeEngine.Pick(Color.FromArgb(254, 226, 226), Color.FromArgb(127, 29, 29));
                    pillFg = selected ? Color.White : ThemeEngine.Pick(Color.FromArgb(185, 28, 28), Color.FromArgb(254, 202, 202));
                }
                else if (prod.TieneBajoStock())
                {
                    drawPill = true;
                    pillBg = selected ? Color.FromArgb(180, 83, 9) : ThemeEngine.Pick(Color.FromArgb(254, 243, 199), Color.FromArgb(120, 53, 15));
                    pillFg = selected ? Color.White : ThemeEngine.Pick(Color.FromArgb(180, 83, 9), Color.FromArgb(253, 230, 138));
                }
                else
                {
                    pillFg = selected ? Color.White : UITheme.TextPrimary;
                }
            }
            else if (colName == "Caducidad")
            {
                int diasUrgente = DatabaseHelper.GetConfigInt("Vencimiento_DiasAlertaUrgente", 7);
                int diasPreventivo = DatabaseHelper.GetConfigInt("Vencimiento_DiasAlertaPreventiva", 15);

                if (prod.EstaVencido())
                {
                    drawPill = true;
                    pillBg = selected ? Color.FromArgb(185, 28, 28) : ThemeEngine.Pick(Color.FromArgb(254, 226, 226), Color.FromArgb(127, 29, 29));
                    pillFg = selected ? Color.White : ThemeEngine.Pick(Color.FromArgb(185, 28, 28), Color.FromArgb(254, 202, 202));
                }
                else if (prod.ProximoAVencer(diasUrgente))
                {
                    drawPill = true;
                    pillBg = selected ? Color.FromArgb(194, 65, 12) : ThemeEngine.Pick(Color.FromArgb(255, 237, 213), Color.FromArgb(124, 45, 18));
                    pillFg = selected ? Color.White : ThemeEngine.Pick(Color.FromArgb(194, 65, 12), Color.FromArgb(254, 215, 170));
                }
                else if (prod.ProximoAVencer(diasPreventivo))
                {
                    drawPill = true;
                    pillBg = selected ? Color.FromArgb(161, 98, 7) : ThemeEngine.Pick(Color.FromArgb(254, 249, 195), Color.FromArgb(113, 63, 18));
                    pillFg = selected ? Color.White : ThemeEngine.Pick(Color.FromArgb(161, 98, 7), Color.FromArgb(254, 240, 138));
                }
                else if (prod.TieneControlVencimiento())
                {
                    drawPill = true;
                    pillBg = selected ? Color.FromArgb(4, 120, 87) : ThemeEngine.Pick(Color.FromArgb(209, 250, 229), Color.FromArgb(6, 78, 59));
                    pillFg = selected ? Color.White : ThemeEngine.Pick(Color.FromArgb(4, 120, 87), Color.FromArgb(167, 243, 208));
                }
                else
                {
                    pillFg = selected ? Color.White : UITheme.TextMuted;
                }
            }
            else if (colName == "Estado")
            {
                drawPill = true;
                bool activo = string.Equals(prod.Estado, "Activo", StringComparison.OrdinalIgnoreCase);
                if (activo)
                {
                    pillBg = selected ? Color.FromArgb(4, 120, 87) : ThemeEngine.Pick(Color.FromArgb(220, 252, 231), Color.FromArgb(20, 83, 45));
                    pillFg = selected ? Color.White : ThemeEngine.Pick(Color.FromArgb(21, 128, 61), Color.FromArgb(134, 239, 172));
                }
                else
                {
                    pillBg = selected ? UITheme.SecondaryColor : ThemeEngine.Pick(Color.FromArgb(241, 245, 249), Color.FromArgb(51, 65, 85));
                    pillFg = selected ? Color.White : UITheme.TextMuted;
                }
            }

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            if (drawPill)
            {
                int padX = 8;
                int pillH = 24;
                int pillW = Math.Max(46, Math.Min(e.CellBounds.Width - 10, TextRenderer.MeasureText(texto, e.CellStyle.Font).Width + padX * 2));
                Rectangle pillRect = new Rectangle(
                    e.CellBounds.X + (e.CellBounds.Width - pillW) / 2,
                    e.CellBounds.Y + (e.CellBounds.Height - pillH) / 2,
                    pillW, pillH);

                using (GraphicsPath path = UITheme.CreateRoundedPath(pillRect, 11))
                using (SolidBrush br = new SolidBrush(pillBg))
                {
                    e.Graphics.FillPath(br, path);
                }
            }

            Font drawFont = drawPill ? new Font("Segoe UI", 8.5f, FontStyle.Bold) : e.CellStyle.Font;
            TextRenderer.DrawText(e.Graphics, texto, drawFont, e.CellBounds, pillFg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            if (drawPill) drawFont.Dispose();

            e.Handled = true;
        }

        // ──────────────────────────────────────────────────────────────────────
        // CARGA DE DATOS
        // ──────────────────────────────────────────────────────────────────────
        private void CargarCategorias()
        {
            var categorias = ProductoService.ObtenerCategorias();
            cboCategoria.Items.Clear();
            cboCategoria.Items.Add("Todas las categorías");
            foreach (var cat in categorias)
                cboCategoria.Items.Add(cat.NombreCategoria);
            cboCategoria.SelectedIndex = 0;
        }

        private void CargarProductos()
        {
            string busqueda = txtBuscar.Text.Trim().ToLower();
            string categoriaSel = cboCategoria.SelectedItem != null ? cboCategoria.SelectedItem.ToString() : null;

            var todos = ProductoService.ObtenerTodos();
            _productosCache = todos;

            int diasUrgente = DatabaseHelper.GetConfigInt("Vencimiento_DiasAlertaUrgente", 7);
            int diasPreventivo = DatabaseHelper.GetConfigInt("Vencimiento_DiasAlertaPreventiva", 15);

            // Actualizar contadores en Pills (sobre el catálogo completo)
            int totalTodos = todos.Count;
            int totalBajoStock = todos.Count(p => p.TieneBajoStock() || p.SinStock());
            int totalPorVencer = todos.Count(p => p.ProximoAVencer(diasPreventivo));
            int totalVencidos = todos.Count(p => p.EstaVencido());

            pillTodos.Text = string.Format("Todos ({0})", totalTodos);
            pillBajoStock.Text = string.Format("Bajo Stock ({0})", totalBajoStock);
            pillPorVencer.Text = string.Format("Por Vencer ({0})", totalPorVencer);
            pillVencidos.Text = string.Format("Vencidos ({0})", totalVencidos);
            ActualizarEstilosPills();

            var filtrados = todos.AsEnumerable();

            if (!string.IsNullOrEmpty(busqueda))
            {
                filtrados = filtrados.Where(p =>
                    (p.Nombre ?? "").ToLower().Contains(busqueda) ||
                    (p.CodigoBarras ?? "").ToLower().Contains(busqueda) ||
                    (p.SKU ?? "").ToLower().Contains(busqueda) ||
                    (p.Lote ?? "").ToLower().Contains(busqueda));
            }

            if (categoriaSel != "Todas las categorías" && !string.IsNullOrEmpty(categoriaSel))
                filtrados = filtrados.Where(p => p.NombreCategoria == categoriaSel);

            switch (filtroActivo)
            {
                case FiltroEstadoInventario.BajoStock:
                    filtrados = filtrados.Where(p => p.TieneBajoStock() || p.SinStock());
                    break;
                case FiltroEstadoInventario.PorVencer:
                    filtrados = filtrados.Where(p => p.ProximoAVencer(diasPreventivo));
                    break;
                case FiltroEstadoInventario.Vencidos:
                    filtrados = filtrados.Where(p => p.EstaVencido());
                    break;
            }

            var lista = filtrados.ToList();

            dgvProductos.Rows.Clear();
            foreach (var p in lista)
            {
                string margen = p.PrecioVenta > 0
                    ? string.Format("{0:F1}%", ((p.PrecioVenta - p.PrecioCompra) / p.PrecioVenta) * 100)
                    : "—";

                string stockTexto = p.SinStock()
                    ? string.Format("0 / {0}", p.StockMinimo)
                    : (p.TieneBajoStock() ? string.Format("{0} / {1}", p.StockActual, p.StockMinimo) : p.StockActual.ToString());

                string vencTexto;
                if (p.FechaVencimiento.HasValue)
                {
                    if (p.EstaVencido())
                        vencTexto = string.Format("Vencido ({0:dd/MM/yy})", p.FechaVencimiento.Value);
                    else if (p.ProximoAVencer(diasPreventivo))
                        vencTexto = string.Format("{0}d ({1:dd/MM/yy})", p.DiasRestantesVencimiento ?? 0, p.FechaVencimiento.Value);
                    else
                        vencTexto = string.Format("{0:dd/MM/yy}", p.FechaVencimiento.Value);
                }
                else
                {
                    vencTexto = "Sin control";
                }

                dgvProductos.Rows.Add(
                    p.IdProducto,
                    string.IsNullOrWhiteSpace(p.CodigoBarras) ? (p.SKU ?? "—") : p.CodigoBarras,
                    p.Nombre,
                    p.NombreCategoria,
                    p.PrecioCompra.ToString("C"),
                    p.PrecioVenta.ToString("C"),
                    margen,
                    stockTexto,
                    vencTexto,
                    p.Estado
                );
            }

            lblConteo.Text = string.Format("Mostrando {0} de {1} productos", lista.Count, totalTodos);
            ActualizarDetalle();
        }

        // ──────────────────────────────────────────────────────────────────────
        // MANEJADORES DE BOTONES
        // ──────────────────────────────────────────────────────────────────────
        private void BtnAgregar_Click(object sender, EventArgs e)
        {
            if (new ProductoEditForm().ShowDialog() == DialogResult.OK)
            {
                CargarCategorias();
                CargarProductos();
            }
        }

        private void BtnNuevaCategoria_Click(object sender, EventArgs e)
        {
            string nueva = PedirNombreCategoria(this);
            if (string.IsNullOrWhiteSpace(nueva)) return;

            try
            {
                ProductoService.CrearCategoria(nueva);
                CargarCategorias();
                int idx = cboCategoria.Items.IndexOf(nueva.Trim());
                if (idx >= 0) cboCategoria.SelectedIndex = idx;
                MessageBox.Show(string.Format("Categoría '{0}' agregada.", nueva.Trim()), "Categoría",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al crear categoría: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        internal static string PedirNombreCategoria(IWin32Window owner)
        {
            using (Form dlg = new Form())
            {
                dlg.Text = "Nueva Categoría";
                dlg.Size = new Size(380, 175);
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                UITheme.ApplyTheme(dlg);

                Label lbl = new Label { Text = "Nombre de la nueva categoría:", Location = new Point(20, 18), AutoSize = true, ForeColor = UITheme.TextPrimary, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
                TextBox txt = new TextBox { Location = new Point(20, 44), Width = 324, Font = new Font("Segoe UI", 10.5f) };
                UITheme.StyleTextBox(txt);

                Button btnOk = new Button { Text = "Guardar", Location = new Point(160, 90), Size = new Size(88, 32), DialogResult = DialogResult.OK };
                UITheme.StyleButton(btnOk, UITheme.SuccessColor);
                Button btnCancel = new Button { Text = "Cancelar", Location = new Point(256, 90), Size = new Size(88, 32), DialogResult = DialogResult.Cancel };
                UITheme.StyleButton(btnCancel, UITheme.SecondaryColor);

                dlg.Controls.AddRange(new Control[] { lbl, txt, btnOk, btnCancel });
                dlg.AcceptButton = btnOk;
                dlg.CancelButton = btnCancel;

                return dlg.ShowDialog(owner) == DialogResult.OK ? txt.Text.Trim() : null;
            }
        }

        private void BtnEditar_Click(object sender, EventArgs e)
        {
            if (_productoSeleccionado != null)
            {
                if (new ProductoEditForm(_productoSeleccionado.IdProducto).ShowDialog() == DialogResult.OK)
                    CargarProductos();
            }
            else
                MessageBox.Show("Seleccione un producto para editar.", "Información",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void BtnAjustarStock_Click(object sender, EventArgs e)
        {
            AbrirAjusteStockSeleccionado(false);
        }

        private void BtnRegistrarMerma_Click(object sender, EventArgs e)
        {
            AbrirAjusteStockSeleccionado(true);
        }

        private void AbrirAjusteStockSeleccionado(bool comoMerma)
        {
            if (_productoSeleccionado != null)
            {
                if (new AjustarStockForm(_productoSeleccionado.IdProducto, _productoSeleccionado.Nombre, _productoSeleccionado.StockActual, comoMerma).ShowDialog() == DialogResult.OK)
                    CargarProductos();
            }
            else
                MessageBox.Show("Seleccione un producto.", "Información",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void BtnExportarPlusBalanza_Click(object sender, EventArgs e)
        {
            string modo = DatabaseHelper.GetConfiguracion("Balanza_Modo");
            if (string.IsNullOrWhiteSpace(modo)) modo = "Peso";

            var todos = ProductoService.ObtenerTodos(true);
            var pesables = todos.Where(p =>
            {
                string cod = !string.IsNullOrWhiteSpace(p.CodigoBarras) ? p.CodigoBarras.Trim() : (p.SKU ?? "").Trim();
                bool esNum = cod.Length > 0 && cod.Length <= 5 && cod.All(char.IsDigit);
                bool esPrefijoBalanza = cod.Length == 13 && BarcodeHelper.EsPrefijoPesable(cod);
                return esNum || esPrefijoBalanza;
            }).ToList();

            if (pesables.Count == 0)
            {
                pesables = todos;
            }

            using (var sfd = new SaveFileDialog())
            {
                sfd.Filter = "Archivo CSV (*.csv)|*.csv";
                sfd.FileName = string.Format("PLUs_Impotec4613_{0:yyyyMMdd}.csv", DateTime.Now);
                if (sfd.ShowDialog(this) == DialogResult.OK)
                {
                    var sb = new System.Text.StringBuilder();
                    sb.AppendLine("PLU;Nombre;PrecioKg;ModoPesable");
                    foreach (var p in pesables)
                    {
                        string raw = !string.IsNullOrWhiteSpace(p.CodigoBarras) ? p.CodigoBarras.Trim() : (p.SKU ?? "").Trim();
                        string plu = raw.Length == 13 ? raw.Substring(2, 5) : raw.PadLeft(5, '0');
                        if (plu.Length > 5) plu = plu.Substring(plu.Length - 5);
                        string nombreLimpio = (p.Nombre ?? "").Replace(";", ",").Replace("\r", " ").Replace("\n", " ");
                        long precioKg = (long)Math.Round(p.PrecioVenta, 0);
                        sb.AppendLine(string.Format("{0};{1};{2};{3}", plu, nombreLimpio, precioKg, modo));
                    }

                    File.WriteAllText(sfd.FileName, sb.ToString(), new System.Text.UTF8Encoding(true));
                    MessageBox.Show(string.Format("Se exportaron {0} PLUs para balanza Impotec 4613.", pesables.Count),
                        "Exportación Exitosa", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }

        private void BtnEliminar_Click(object sender, EventArgs e)
        {
            if (_productoSeleccionado != null)
            {
                if (MessageBox.Show(
                        string.Format("¿Está seguro de eliminar el producto '{0}'?", _productoSeleccionado.Nombre),
                        "Confirmar Eliminación", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                {
                    try
                    {
                        if (ProductoService.DesactivarProducto(_productoSeleccionado.IdProducto))
                        {
                            MessageBox.Show("Producto eliminado correctamente.", "Éxito",
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
                            CargarProductos();
                        }
                        else
                            MessageBox.Show("Error al eliminar el producto.", "Error",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                    catch (UnauthorizedAccessException ex)
                    {
                        MessageBox.Show(ex.Message, "Acceso Denegado",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
            else
                MessageBox.Show("Seleccione un producto para eliminar.", "Información",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void BtnHistorial_Click(object sender, EventArgs e)
        {
            if (_productoSeleccionado != null)
            {
                new HistorialMovimientosForm(_productoSeleccionado.IdProducto, _productoSeleccionado.Nombre).ShowDialog();
            }
            else
                MessageBox.Show("Seleccione un producto para ver su historial.", "Información",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        // ──────────────────────────────────────────────────────────────────────
        // PANEL DE DETALLE
        // ──────────────────────────────────────────────────────────────────────
        private void ActualizarDetalle()
        {
            if (dgvProductos.SelectedRows.Count == 0 || dgvProductos.SelectedRows[0].Cells["IdProducto"].Value == null)
            {
                _productoSeleccionado = null;
                pnlDetBody.Visible = false;
                pnlDetEmpty.Visible = true;
                return;
            }

            int id = Convert.ToInt32(dgvProductos.SelectedRows[0].Cells["IdProducto"].Value);
            _productoSeleccionado = _productosCache.FirstOrDefault(prod => prod.IdProducto == id);

            if (_productoSeleccionado == null)
            {
                pnlDetBody.Visible = false;
                pnlDetEmpty.Visible = true;
                return;
            }

            pnlDetEmpty.Visible = false;
            pnlDetBody.Visible = true;

            var p = _productoSeleccionado;
            lblDetCategoria.Text = string.IsNullOrWhiteSpace(p.NombreCategoria) ? "General" : p.NombreCategoria;

            bool activo = string.Equals(p.Estado, "Activo", StringComparison.OrdinalIgnoreCase);
            lblDetEstado.Text = p.Estado ?? "Activo";
            lblDetEstado.ForeColor = activo ? UITheme.SuccessColor : UITheme.TextMuted;
            lblDetEstado.BackColor = UITheme.WithAlpha(activo ? UITheme.SuccessColor : UITheme.TextMuted, 22);

            lblDetNombre.Text = p.Nombre ?? "—";
            string cod = !string.IsNullOrWhiteSpace(p.CodigoBarras) ? p.CodigoBarras : (!string.IsNullOrWhiteSpace(p.SKU) ? p.SKU : "Sin código");
            lblDetCodigo.Text = "Código: " + cod;

            lblDetPrecioVenta.Text = p.PrecioVenta.ToString("C");
            lblDetPrecioCompra.Text = "Compra: " + p.PrecioCompra.ToString("C");

            if (p.PrecioVenta > 0)
            {
                decimal margenPct = ((p.PrecioVenta - p.PrecioCompra) / p.PrecioVenta) * 100;
                lblDetMargen.Text = string.Format("Margen: {0:F1}%", margenPct);
                lblDetMargen.ForeColor = margenPct >= 15 ? UITheme.SuccessColor : (margenPct > 0 ? UITheme.WarningColor : UITheme.DangerColor);
            }
            else
            {
                lblDetMargen.Text = "Margen: —";
                lblDetMargen.ForeColor = UITheme.TextMuted;
            }

            lblDetStockValor.Text = string.Format("{0} uds.", p.StockActual);
            lblDetStockValor.ForeColor = p.SinStock()
                ? UITheme.DangerColor
                : (p.TieneBajoStock() ? UITheme.WarningColor : UITheme.TextPrimary);
            lblDetStockMin.Text = string.Format("Mínimo: {0}", p.StockMinimo);
            pnlStockBar.Invalidate();

            if (p.FechaVencimiento.HasValue)
            {
                lblDetCaducidad.Text = string.Format("Vence: {0:dd/MM/yyyy} • {1}", p.FechaVencimiento.Value, p.EstadoVencimientoTexto);
                lblDetCaducidad.ForeColor = p.EstaVencido()
                    ? UITheme.DangerColor
                    : (p.ProximoAVencer() ? UITheme.WarningColor : UITheme.SuccessColor);
            }
            else
            {
                lblDetCaducidad.Text = "Caducidad: Sin control";
                lblDetCaducidad.ForeColor = UITheme.TextMuted;
            }

            lblDetLote.Text = !string.IsNullOrWhiteSpace(p.Lote) ? "Lote: " + p.Lote : "Lote: —";
        }
    }
}
