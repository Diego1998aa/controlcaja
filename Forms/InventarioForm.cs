using System;
using System.IO;
using System.Windows.Forms;
using System.Drawing;
using System.Linq;
using SistemaPOS.Models;
using SistemaPOS.Services;
using SistemaPOS.Data;
using SistemaPOS.Helpers;

namespace SistemaPOS.Forms
{
    public partial class InventarioForm : Form
    {
        private DataGridView dgvProductos;
        private TextBox txtBuscar;
        private ComboBox cboCategoria;
        private CheckBox chkBajoStock;
        private ComboBox cboFiltroVencimiento;
        private Label lblConteo;
        private Panel pnlDetalle;
        private Label lblDetNombre, lblDetInfoRow;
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

            if (!string.IsNullOrEmpty(filtroVencimientoInicial) && cboFiltroVencimiento.Items.Contains(filtroVencimientoInicial))
            {
                cboFiltroVencimiento.SelectedItem = filtroVencimientoInicial;
            }

            CargarProductos();
        }

        private void InitializeComponent()
        {
            this.Text          = "Gestión de Inventario | ZyncPOS";
            this.Size          = new Size(1150, 680);
            this.MinimumSize   = new Size(950, 520);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MaximizeBox   = true;
            this.MinimizeBox   = true;
            this.BackColor     = UITheme.DarkBackground;
            this.KeyPreview    = true;
            this.KeyDown      += (s, e) => { if (e.KeyCode == Keys.F5) CargarProductos(); };

            // ══════════════════════════════════════════
            // HEADER  (con carrito de supermercado)
            // ══════════════════════════════════════════
            Panel header = UITheme.CrearHeaderBar(
                "\U0001F6D2  Gestión de Inventario",
                "Administre sus productos y stock  •  F5 para actualizar");

            // ══════════════════════════════════════════
            // BARRA DE FILTROS (Organizada en 2 filas limpias y elegantes)
            // ══════════════════════════════════════════
            Panel pnlFiltros = new Panel
            {
                Dock      = DockStyle.Top,
                Height    = 86,
                BackColor = Color.FromArgb(12, 28, 52),
                Padding   = new Padding(14, 6, 14, 6)
            };

            // Contenedor moderno para el buscador con icono permanente y borde sutil
            Panel pnlSearch = new Panel
            {
                Location  = new Point(14, 8),
                Size      = new Size(290, 32),
                BackColor = Color.FromArgb(20, 38, 66)
            };
            pnlSearch.Paint += (s, e) =>
            {
                using (Pen p = new Pen(Color.FromArgb(50, 85, 130), 1))
                {
                    e.Graphics.DrawRectangle(p, 0, 0, pnlSearch.Width - 1, pnlSearch.Height - 1);
                }
            };

            Label lblIconSearch = new Label
            {
                Text      = "🔍",
                Font      = UITheme.CreateIconGlyphFont("🔍", 10.5f),
                ForeColor = UITheme.AccentColor,
                Location  = new Point(8, 7),
                Size      = new Size(20, 20),
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleCenter
            };

            txtBuscar = new TextBox
            {
                Location    = new Point(32, 6),
                Width       = 248,
                Font        = new Font("Segoe UI", 10),
                BorderStyle = BorderStyle.None,
                BackColor   = Color.FromArgb(20, 38, 66),
                ForeColor   = Color.White
            };

            Label lblPlaceholder = new Label
            {
                Text      = "Buscar producto o SKU...",
                Font      = new Font("Segoe UI", 9.5f, FontStyle.Italic),
                ForeColor = Color.FromArgb(148, 163, 184),
                Location  = new Point(32, 6),
                AutoSize  = true,
                BackColor = Color.FromArgb(20, 38, 66),
                Cursor    = Cursors.IBeam
            };

            lblPlaceholder.Click += (s, e) => txtBuscar.Focus();
            lblIconSearch.Click  += (s, e) => txtBuscar.Focus();

            Action actualizarPlaceholder = () =>
            {
                lblPlaceholder.Visible = string.IsNullOrEmpty(txtBuscar.Text);
            };

            txtBuscar.TextChanged += (s, e) =>
            {
                actualizarPlaceholder();
                CargarProductos();
            };
            txtBuscar.GotFocus  += (s, e) => { if (!string.IsNullOrEmpty(txtBuscar.Text)) lblPlaceholder.Visible = false; };
            txtBuscar.LostFocus += (s, e) => actualizarPlaceholder();

            pnlSearch.Controls.Add(lblPlaceholder);
            pnlSearch.Controls.Add(txtBuscar);
            pnlSearch.Controls.Add(lblIconSearch);

            // ComboBox de categorías
            cboCategoria = new ComboBox
            {
                Width         = 180,
                Height        = 32,
                Location      = new Point(314, 8),
                DropDownStyle = ComboBoxStyle.DropDownList,
                ItemHeight    = 22
            };
            UITheme.StyleComboBox(cboCategoria);
            cboCategoria.DrawMode  = DrawMode.OwnerDrawFixed;
            cboCategoria.DrawItem += (s, e) =>
            {
                e.DrawBackground();
                var cbo = (ComboBox)s;
                bool sel = (e.State & DrawItemState.Selected) != 0;
                using (SolidBrush bg = new SolidBrush(sel ? UITheme.PrimaryColor : UITheme.InputBackground))
                    e.Graphics.FillRectangle(bg, e.Bounds);
                if (e.Index >= 0)
                    using (SolidBrush fg = new SolidBrush(UITheme.TextPrimary))
                        e.Graphics.DrawString(cbo.GetItemText(cbo.Items[e.Index]),
                            cbo.Font, fg, e.Bounds.X + 4, e.Bounds.Y + 3);
            };
            cboCategoria.SelectedIndexChanged += (s, e) => CargarProductos();

            // ComboBox de filtro de caducidad y vencimiento
            cboFiltroVencimiento = new ComboBox
            {
                Width         = 205,
                Height        = 32,
                Location      = new Point(504, 8),
                DropDownStyle = ComboBoxStyle.DropDownList,
                ItemHeight    = 22
            };
            int diasUrgente = DatabaseHelper.GetConfigInt("Vencimiento_DiasAlertaUrgente", 7);
            int diasPreventivo = DatabaseHelper.GetConfigInt("Vencimiento_DiasAlertaPreventiva", 15);
            cboFiltroVencimiento.Items.Add("⏰ Todos los vencimientos");
            cboFiltroVencimiento.Items.Add("🔴 Solo Vencidos");
            cboFiltroVencimiento.Items.Add(string.Format("🟠 Críticos ({0}d)", diasUrgente));
            cboFiltroVencimiento.Items.Add(string.Format("⚠️ Próximos a vencer ({0}d)", diasPreventivo));
            cboFiltroVencimiento.Items.Add("✅ Vigentes con control");
            cboFiltroVencimiento.SelectedIndex = 0;
            UITheme.StyleComboBox(cboFiltroVencimiento);
            cboFiltroVencimiento.DrawMode  = DrawMode.OwnerDrawFixed;
            cboFiltroVencimiento.DrawItem += (s, e) =>
            {
                e.DrawBackground();
                var cbo = (ComboBox)s;
                bool sel = (e.State & DrawItemState.Selected) != 0;
                using (SolidBrush bg = new SolidBrush(sel ? UITheme.PrimaryColor : UITheme.InputBackground))
                    e.Graphics.FillRectangle(bg, e.Bounds);
                if (e.Index >= 0)
                    using (SolidBrush fg = new SolidBrush(UITheme.TextPrimary))
                        e.Graphics.DrawString(cbo.GetItemText(cbo.Items[e.Index]),
                            cbo.Font, fg, e.Bounds.X + 4, e.Bounds.Y + 3);
            };
            cboFiltroVencimiento.SelectedIndexChanged += (s, e) => CargarProductos();

            // CheckBox de bajo stock
            chkBajoStock = new CheckBox
            {
                Text      = "⚠️ Solo Bajo stock",
                Font      = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = UITheme.WarningColor,
                Location  = new Point(720, 12),
                AutoSize  = true
            };
            chkBajoStock.CheckedChanged += (s, e) => CargarProductos();

            // ── FILA 2: BOTONES DE ACCIÓN (Y = 46, Height = 32) ───────────────────
            Button btnAgregar = null;
            if (SesionActual.TienePermiso(Permiso.EditarProductos))
            {
                btnAgregar = new Button
                {
                    Text     = "➕ Nuevo Producto",
                    Location = new Point(14, 46),
                    Width    = 145,
                    Height   = 32
                };
                UITheme.StyleButton(btnAgregar, UITheme.SuccessColor);
                btnAgregar.Click += BtnAgregar_Click;
                pnlFiltros.Controls.Add(btnAgregar);
            }

            Button btnImportarCSV = null;
            if (SesionActual.TienePermiso(Permiso.EditarProductos))
            {
                btnImportarCSV = new Button
                {
                    Text     = "📥 Importar CSV",
                    Location = new Point(167, 46),
                    Width    = 135,
                    Height   = 32
                };
                UITheme.StyleButton(btnImportarCSV, Color.FromArgb(13, 148, 136));
                btnImportarCSV.Click += (s, e) =>
                {
                    using (var f = new ImportarProductosForm())
                    {
                        if (f.ShowDialog(this) == DialogResult.OK)
                        {
                            CargarProductos();
                        }
                    }
                };
                pnlFiltros.Controls.Add(btnImportarCSV);
            }

            // Botón Actualizar
            Button btnActualizar = new Button
            {
                Text     = "⟳ Refrescar",
                Location = new Point(310, 46),
                Width    = 115,
                Height   = 32
            };
            UITheme.StyleButton(btnActualizar, UITheme.AccentColor);
            btnActualizar.Click += (s, e) => CargarProductos();

            // Botón Escanear con Cámara
            Button btnEscanearCam = new Button
            {
                Text     = "📷 Escanear",
                Location = new Point(433, 46),
                Width    = 115,
                Height   = 32
            };
            UITheme.StyleButton(btnEscanearCam, UITheme.PrimaryColor);
            btnEscanearCam.Click += (s, e) =>
            {
                using (var cam = new CameraScannerForm(false))
                {
                    if (cam.ShowDialog() == DialogResult.OK && !string.IsNullOrEmpty(cam.CodigoEscaneado))
                    {
                        txtBuscar.Text = cam.CodigoEscaneado;
                    }
                }
            };

            // Botón Diagnóstico de Escáner
            Button btnDiagnostico = new Button
            {
                Text     = "🔬 Diagnóstico",
                Location = new Point(556, 46),
                Width    = 125,
                Height   = 32
            };
            UITheme.StyleButton(btnDiagnostico, Color.FromArgb(107, 70, 193));
            btnDiagnostico.Click += (s, e) =>
            {
                using (var test = new ScannerTestForm())
                {
                    test.ShowDialog();
                    CargarProductos();
                }
            };

            Button btnNuevaCategoria = null;
            if (SesionActual.TienePermiso(Permiso.EditarProductos))
            {
                btnNuevaCategoria = new Button
                {
                    Text     = "🏷️ + Categoría",
                    Location = new Point(689, 46),
                    Width    = 130,
                    Height   = 32
                };
                UITheme.StyleButton(btnNuevaCategoria, UITheme.SecondaryColor);
                btnNuevaCategoria.Click += BtnNuevaCategoria_Click;
                pnlFiltros.Controls.Add(btnNuevaCategoria);
            }

            pnlFiltros.Controls.AddRange(new Control[] {
                pnlSearch, cboCategoria, cboFiltroVencimiento, chkBajoStock,
                btnActualizar, btnEscanearCam, btnDiagnostico
            });

            // ══════════════════════════════════════════
            // BARRA DE ESTADO (conteo de productos)
            // ══════════════════════════════════════════
            Panel pnlStatus = new Panel
            {
                Dock      = DockStyle.Bottom,
                Height    = 24,
                BackColor = Color.FromArgb(10, 24, 45),
                Padding   = new Padding(10, 3, 10, 0)
            };

            lblConteo = new Label
            {
                Text      = "Cargando...",
                Font      = new Font("Segoe UI", 8),
                ForeColor = UITheme.TextMuted,
                AutoSize  = true,
                Location  = new Point(10, 4)
            };
            pnlStatus.Controls.Add(lblConteo);

            // ══════════════════════════════════════════
            // PANEL INFERIOR: botones de acción + logo
            // ══════════════════════════════════════════
            Panel pnlBottom = new Panel
            {
                Dock      = DockStyle.Bottom,
                Height    = 70,
                BackColor = Color.FromArgb(12, 28, 52),
                Padding   = new Padding(15, 10, 15, 10)
            };

            // Separador superior del panel inferior
            Panel sepBottom = new Panel
            {
                Dock      = DockStyle.Top,
                Height    = 1,
                BackColor = UITheme.WithAlpha(UITheme.PrimaryColor, 60)
            };
            pnlBottom.Controls.Add(sepBottom);

            // Botones de acción (lado izquierdo)
            int btnX = 15;

            if (SesionActual.TienePermiso(Permiso.EditarProductos))
            {
                Button btnEditar = new Button
                {
                    Text     = "✏️ Editar",
                    Width    = 115,
                    Height   = 40,
                    Location = new Point(btnX, 15)
                };
                UITheme.StyleButton(btnEditar, UITheme.PrimaryColor);
                btnEditar.Click += BtnEditar_Click;
                pnlBottom.Controls.Add(btnEditar);
                btnX += 125;
            }

            if (SesionActual.TienePermiso(Permiso.AjustarStock))
            {
                Button btnAjustar = new Button
                {
                    Text     = "📦 Ajustar Stock",
                    Width    = 135,
                    Height   = 40,
                    Location = new Point(btnX, 15)
                };
                UITheme.StyleButton(btnAjustar, UITheme.InfoColor);
                btnAjustar.Click += BtnAjustarStock_Click;
                pnlBottom.Controls.Add(btnAjustar);
                btnX += 143;

                Button btnMerma = new Button
                {
                    Text     = "📉 Merma",
                    Width    = 105,
                    Height   = 40,
                    Location = new Point(btnX, 15)
                };
                UITheme.StyleButton(btnMerma, UITheme.WarningColor);
                btnMerma.Click += BtnRegistrarMerma_Click;
                pnlBottom.Controls.Add(btnMerma);
                btnX += 113;
            }

            if (SesionActual.TienePermiso(Permiso.EditarProductos))
            {
                Button btnEliminar = new Button
                {
                    Text     = "🗑️ Eliminar",
                    Width    = 105,
                    Height   = 40,
                    Location = new Point(btnX, 15)
                };
                UITheme.StyleButton(btnEliminar, UITheme.DangerColor);
                btnEliminar.Click += BtnEliminar_Click;
                pnlBottom.Controls.Add(btnEliminar);
                btnX += 113;
            }

            Button btnHistorial = new Button
            {
                Text     = "📋 Movs.",
                Width    = 95,
                Height   = 40,
                Location = new Point(btnX, 15)
            };
            UITheme.StyleButton(btnHistorial, Color.FromArgb(99, 102, 241));
            btnHistorial.Click += BtnHistorial_Click;
            pnlBottom.Controls.Add(btnHistorial);
            btnX += 103;

            Button btnHistorialMermas = new Button
            {
                Text     = "📉 Ver Mermas",
                Width    = 120,
                Height   = 40,
                Location = new Point(btnX, 15)
            };
            UITheme.StyleButton(btnHistorialMermas, Color.FromArgb(180, 83, 9));
            btnHistorialMermas.Click += (s, e) => { using (var hm = new HistorialMermasForm()) hm.ShowDialog(this); CargarProductos(); };
            pnlBottom.Controls.Add(btnHistorialMermas);
            btnX += 128;

            Button btnExportarBalanza = new Button
            {
                Text     = "⚖️ PLUs Balanza",
                Width    = 130,
                Height   = 40,
                Location = new Point(btnX, 15)
            };
            UITheme.StyleButton(btnExportarBalanza, Color.FromArgb(13, 148, 136));
            btnExportarBalanza.Click += BtnExportarPlusBalanza_Click;
            pnlBottom.Controls.Add(btnExportarBalanza);

            // ── Logo + nombre empresa (lado derecho del panel inferior) ──────
            Panel pnlLogoArea = new Panel
            {
                Dock      = DockStyle.Right,
                Width     = 250,
                BackColor = Color.Transparent
            };

            PictureBox picLogo = new PictureBox
            {
                Size      = new Size(90, 40),
                Location  = new Point(12, 14),
                SizeMode  = PictureBoxSizeMode.Zoom,
                BackColor = Color.Transparent
            };
            string logoPath = Path.Combine(Application.StartupPath, "Resources", "logo.png");
            if (File.Exists(logoPath))
            {
                try { picLogo.Image = Image.FromFile(logoPath); }
                catch { /* sin imagen si falla */ }
            }

            Label lblEmpresa = new Label
            {
                Text      = "Desarrollado por Urbanzync SpA",
                Font      = new Font("Segoe UI", 8),
                ForeColor = UITheme.TextMuted,
                AutoSize  = true,
                Location  = new Point(108, 26)
            };

            pnlLogoArea.Controls.Add(picLogo);
            pnlLogoArea.Controls.Add(lblEmpresa);
            pnlBottom.Controls.Add(pnlLogoArea);

            // ══════════════════════════════════════════
            // DATAGRIDVIEW DE PRODUCTOS
            // ══════════════════════════════════════════
            dgvProductos = new DataGridView
            {
                Dock       = DockStyle.Fill,
                AllowUserToAddRows = false,
                RowHeadersVisible  = false,
                SelectionMode      = DataGridViewSelectionMode.FullRowSelect,
                ReadOnly           = true,
                EditMode           = DataGridViewEditMode.EditProgrammatically
            };
            UITheme.StyleDataGridView(dgvProductos);
            ConfigurarColumnas();

            // Paleta azul marino para el inventario
            dgvProductos.DefaultCellStyle.BackColor          = Color.FromArgb(22, 48, 82);
            dgvProductos.DefaultCellStyle.ForeColor          = Color.FromArgb(220, 230, 245);
            dgvProductos.DefaultCellStyle.SelectionBackColor = Color.FromArgb(49, 130, 206);
            dgvProductos.DefaultCellStyle.SelectionForeColor = Color.FromArgb(240, 248, 255);

            dgvProductos.AlternatingRowsDefaultCellStyle.BackColor          = Color.FromArgb(17, 40, 70);
            dgvProductos.AlternatingRowsDefaultCellStyle.ForeColor          = Color.FromArgb(200, 215, 235);
            dgvProductos.AlternatingRowsDefaultCellStyle.SelectionBackColor = Color.FromArgb(49, 130, 206);
            dgvProductos.AlternatingRowsDefaultCellStyle.SelectionForeColor = Color.FromArgb(240, 248, 255);

            dgvProductos.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(12, 28, 52);
            dgvProductos.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(180, 200, 230);
            dgvProductos.ColumnHeadersHeight = 44;
            dgvProductos.RowTemplate.Height  = 40;
            dgvProductos.GridColor           = Color.FromArgb(30, 58, 95);

            dgvProductos.DoubleClick      += (s, e) => { if (SesionActual.TienePermiso(Permiso.EditarProductos)) BtnEditar_Click(s, e); };
            dgvProductos.SelectionChanged += (s, e) => ActualizarDetalle();

            // ══════════════════════════════════════════
            // PANEL DETALLE DEL PRODUCTO SELECCIONADO
            // ══════════════════════════════════════════
            pnlDetalle = new Panel
            {
                Dock      = DockStyle.Bottom,
                Height    = 68,
                BackColor = Color.FromArgb(15, 35, 65)
            };

            Panel sepDetalle = new Panel
            {
                Dock      = DockStyle.Top,
                Height    = 1,
                BackColor = UITheme.WithAlpha(UITheme.TextSecondary, 50)
            };

            Label lblDetTitulo = new Label
            {
                Text      = "PRODUCTO SELECCIONADO",
                Font      = new Font("Segoe UI", 7, FontStyle.Bold),
                ForeColor = UITheme.TextMuted,
                Location  = new Point(15, 6),
                AutoSize  = true
            };

            lblDetNombre = new Label
            {
                Text      = "Haga clic en una fila de la tabla para inspeccionar el producto",
                Font      = new Font("Segoe UI", 10, FontStyle.Bold),
                ForeColor = Color.FromArgb(100, 160, 220),
                Location  = new Point(15, 20),
                AutoSize  = true
            };

            lblDetInfoRow = new Label
            {
                Text      = "",
                Font      = new Font("Segoe UI", 8),
                ForeColor = UITheme.TextSecondary,
                Location  = new Point(15, 46),
                AutoSize  = true
            };

            pnlDetalle.Controls.Add(sepDetalle);
            pnlDetalle.Controls.Add(lblDetTitulo);
            pnlDetalle.Controls.Add(lblDetNombre);
            pnlDetalle.Controls.Add(lblDetInfoRow);

            // ══════════════════════════════════════════
            // AGREGAR AL FORMULARIO  (orden → posición)
            //   Los docked al mismo borde se "apilan":
            //   el ÚLTIMO en Controls[] = más exterior.
            // ══════════════════════════════════════════
            this.Controls.Add(dgvProductos);  // Fill  – zona central
            this.Controls.Add(pnlDetalle);    // Bottom – justo debajo del grid
            this.Controls.Add(pnlStatus);     // Bottom – sobre pnlBottom
            this.Controls.Add(pnlBottom);     // Bottom – borde inferior
            this.Controls.Add(pnlFiltros);    // Top    – justo bajo el header
            this.Controls.Add(header);        // Top    – borde superior

            CargarCategorias();
        }

        // ──────────────────────────────────────────────────────────────────────
        // CONFIGURACIÓN DE COLUMNAS DEL GRID
        // ──────────────────────────────────────────────────────────────────────
        private void ConfigurarColumnas()
        {
            dgvProductos.Columns.Clear();
            dgvProductos.Columns.Add("IdProducto",   "ID");
            dgvProductos.Columns.Add("Codigo",        "Código");
            dgvProductos.Columns.Add("Nombre",        "Producto");
            dgvProductos.Columns.Add("Categoria",     "Categoría");
            dgvProductos.Columns.Add("PrecioCompra",  "P. Compra");
            dgvProductos.Columns.Add("PrecioVenta",   "P. Venta");
            dgvProductos.Columns.Add("Margen",        "% Margen");
            dgvProductos.Columns.Add("Stock",         "Stock");
            dgvProductos.Columns.Add("StockMin",      "Mín.");
            dgvProductos.Columns.Add("Lote",          "Lote");
            dgvProductos.Columns.Add("Vencimiento",   "Vence");
            dgvProductos.Columns.Add("Caducidad",     "Caducidad");
            dgvProductos.Columns.Add("Estado",        "Estado");

            dgvProductos.Columns["IdProducto"].Visible = false;

            // Distribución proporcional de ancho (FillWeight) y anchos mínimos
            dgvProductos.Columns["Codigo"].FillWeight       = 62;
            dgvProductos.Columns["Nombre"].FillWeight       = 145;
            dgvProductos.Columns["Categoria"].FillWeight    = 68;
            dgvProductos.Columns["PrecioCompra"].FillWeight = 62;
            dgvProductos.Columns["PrecioVenta"].FillWeight  = 62;
            dgvProductos.Columns["Margen"].FillWeight       = 52;
            dgvProductos.Columns["Stock"].FillWeight        = 44;
            dgvProductos.Columns["StockMin"].FillWeight     = 40;
            dgvProductos.Columns["Lote"].FillWeight         = 48;
            dgvProductos.Columns["Vencimiento"].FillWeight  = 58;
            dgvProductos.Columns["Caducidad"].FillWeight    = 75;
            dgvProductos.Columns["Estado"].FillWeight       = 48;

            dgvProductos.Columns["Codigo"].MinimumWidth       = 80;
            dgvProductos.Columns["Nombre"].MinimumWidth       = 150;
            dgvProductos.Columns["Categoria"].MinimumWidth    = 80;
            dgvProductos.Columns["PrecioCompra"].MinimumWidth = 72;
            dgvProductos.Columns["PrecioVenta"].MinimumWidth  = 72;
            dgvProductos.Columns["Margen"].MinimumWidth       = 62;
            dgvProductos.Columns["Stock"].MinimumWidth        = 50;
            dgvProductos.Columns["StockMin"].MinimumWidth     = 45;
            dgvProductos.Columns["Lote"].MinimumWidth         = 55;
            dgvProductos.Columns["Vencimiento"].MinimumWidth  = 75;
            dgvProductos.Columns["Caducidad"].MinimumWidth    = 90;
            dgvProductos.Columns["Estado"].MinimumWidth       = 55;

            // Alineación de columnas numéricas y de control
            dgvProductos.Columns["PrecioCompra"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            dgvProductos.Columns["PrecioVenta"].DefaultCellStyle.Alignment  = DataGridViewContentAlignment.MiddleRight;
            dgvProductos.Columns["Margen"].DefaultCellStyle.Alignment       = DataGridViewContentAlignment.MiddleCenter;
            dgvProductos.Columns["Stock"].DefaultCellStyle.Alignment        = DataGridViewContentAlignment.MiddleCenter;
            dgvProductos.Columns["StockMin"].DefaultCellStyle.Alignment     = DataGridViewContentAlignment.MiddleCenter;
            dgvProductos.Columns["Lote"].DefaultCellStyle.Alignment         = DataGridViewContentAlignment.MiddleCenter;
            dgvProductos.Columns["Vencimiento"].DefaultCellStyle.Alignment  = DataGridViewContentAlignment.MiddleCenter;
            dgvProductos.Columns["Caducidad"].DefaultCellStyle.Alignment    = DataGridViewContentAlignment.MiddleCenter;
            dgvProductos.Columns["Estado"].DefaultCellStyle.Alignment       = DataGridViewContentAlignment.MiddleCenter;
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
            string busqueda    = txtBuscar.Text.Trim().ToLower();
            string categoriaSel = cboCategoria.SelectedItem != null ? cboCategoria.SelectedItem.ToString() : null;
            bool   bajoStock   = chkBajoStock.Checked;
            string filtroVenc  = cboFiltroVencimiento != null && cboFiltroVencimiento.SelectedItem != null
                ? cboFiltroVencimiento.SelectedItem.ToString() : null;

            var productos = ProductoService.ObtenerTodos();

            if (!string.IsNullOrEmpty(busqueda))
                productos = productos.Where(p =>
                    p.Nombre.ToLower().Contains(busqueda) ||
                    (p.CodigoBarras ?? "").ToLower().Contains(busqueda) ||
                    (p.SKU ?? "").ToLower().Contains(busqueda) ||
                    (p.Lote ?? "").ToLower().Contains(busqueda)).ToList();

            if (categoriaSel != "Todas las categorías" && !string.IsNullOrEmpty(categoriaSel))
                productos = productos.Where(p => p.NombreCategoria == categoriaSel).ToList();

            if (bajoStock)
                productos = productos.Where(p => p.TieneBajoStock() || p.SinStock()).ToList();

            int diasUrgente = DatabaseHelper.GetConfigInt("Vencimiento_DiasAlertaUrgente", 7);
            int diasPreventivo = DatabaseHelper.GetConfigInt("Vencimiento_DiasAlertaPreventiva", 15);

            if (filtroVenc == "🔴 Solo Vencidos")
            {
                productos = productos.Where(p => p.EstaVencido()).ToList();
            }
            else if (filtroVenc != null && filtroVenc.StartsWith("🟠"))
            {
                productos = productos.Where(p => p.ProximoAVencer(diasUrgente)).ToList();
            }
            else if (filtroVenc != null && filtroVenc.StartsWith("⚠️"))
            {
                productos = productos.Where(p => p.ProximoAVencer(diasPreventivo)).ToList();
            }
            else if (filtroVenc == "✅ Vigentes con control")
            {
                productos = productos.Where(p => p.TieneControlVencimiento() && !p.EstaVencido() && !p.ProximoAVencer(diasPreventivo)).ToList();
            }

            dgvProductos.Rows.Clear();
            foreach (var p in productos)
            {
                string margen = p.PrecioVenta > 0
                    ? string.Format("{0:F1}%", ((p.PrecioVenta - p.PrecioCompra) / p.PrecioVenta) * 100)
                    : "—";

                string strLote = !string.IsNullOrWhiteSpace(p.Lote) ? p.Lote : "—";
                string strVenc = p.FechaVencimiento.HasValue ? p.FechaVencimiento.Value.ToString("dd/MM/yyyy") : "—";

                int rowIndex = dgvProductos.Rows.Add(
                    p.IdProducto,
                    p.CodigoBarras,
                    p.Nombre,
                    p.NombreCategoria,
                    p.PrecioCompra.ToString("C"),
                    p.PrecioVenta.ToString("C"),
                    margen,
                    p.StockActual,
                    p.StockMinimo,
                    strLote,
                    strVenc,
                    p.EstadoVencimientoTexto,
                    p.Estado
                );

                // Semáforo visual: Vencido (Rojo) > Crítico (Naranjo) > Preventivo (Amarillo) > Sin stock (Rojo oscuro) > Bajo stock (Azul)
                if (p.EstaVencido())
                {
                    dgvProductos.Rows[rowIndex].DefaultCellStyle.BackColor = Color.FromArgb(90, 20, 25);
                    dgvProductos.Rows[rowIndex].DefaultCellStyle.ForeColor = Color.FromArgb(255, 170, 170);
                }
                else if (p.ProximoAVencer(diasUrgente))
                {
                    dgvProductos.Rows[rowIndex].DefaultCellStyle.BackColor = Color.FromArgb(100, 48, 16);
                    dgvProductos.Rows[rowIndex].DefaultCellStyle.ForeColor = Color.FromArgb(255, 205, 145);
                }
                else if (p.ProximoAVencer(diasPreventivo))
                {
                    dgvProductos.Rows[rowIndex].DefaultCellStyle.BackColor = Color.FromArgb(85, 65, 15);
                    dgvProductos.Rows[rowIndex].DefaultCellStyle.ForeColor = Color.FromArgb(255, 230, 140);
                }
                else if (p.SinStock())
                {
                    dgvProductos.Rows[rowIndex].DefaultCellStyle.BackColor = Color.FromArgb(100, 28, 32);
                    dgvProductos.Rows[rowIndex].DefaultCellStyle.ForeColor = Color.FromArgb(255, 130, 130);
                }
                else if (p.TieneBajoStock())
                {
                    dgvProductos.Rows[rowIndex].DefaultCellStyle.BackColor = Color.FromArgb(20, 55, 105);
                    dgvProductos.Rows[rowIndex].DefaultCellStyle.ForeColor = Color.FromArgb(140, 210, 255);
                }
            }

            int totalVencidos, totalUrgentes, totalPreventivos;
            ProductoService.ContarAlertasVencimiento(out totalVencidos, out totalUrgentes, out totalPreventivos, diasUrgente, diasPreventivo);
            int bajoStockCount = productos.Count(p => p.TieneBajoStock() || p.SinStock());

            lblConteo.Text = string.Format("Mostrando: {0} producto(s)  |  ⚠️ Bajo Stock: {1}  |  🔴 Vencidos: {2}  |  🟠 Críticos ({3}d): {4}  |  ⏰ Prev. ({5}d): {6}",
                productos.Count, bajoStockCount, totalVencidos, diasUrgente, totalUrgentes, diasPreventivo, totalPreventivos);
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
            if (dgvProductos.SelectedRows.Count > 0)
            {
                int id = Convert.ToInt32(dgvProductos.SelectedRows[0].Cells["IdProducto"].Value);
                if (new ProductoEditForm(id).ShowDialog() == DialogResult.OK)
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
            if (dgvProductos.SelectedRows.Count > 0)
            {
                int    id     = Convert.ToInt32(dgvProductos.SelectedRows[0].Cells["IdProducto"].Value);
                string nombre = dgvProductos.SelectedRows[0].Cells["Nombre"].Value.ToString();
                int    stock  = Convert.ToInt32(dgvProductos.SelectedRows[0].Cells["Stock"].Value);

                if (new AjustarStockForm(id, nombre, stock, comoMerma).ShowDialog() == DialogResult.OK)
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
            if (dgvProductos.SelectedRows.Count > 0)
            {
                int    id     = Convert.ToInt32(dgvProductos.SelectedRows[0].Cells["IdProducto"].Value);
                string nombre = dgvProductos.SelectedRows[0].Cells["Nombre"].Value.ToString();

                if (MessageBox.Show(
                        string.Format("¿Está seguro de eliminar el producto '{0}'?", nombre),
                        "Confirmar Eliminación", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                {
                    try
                    {
                        if (ProductoService.DesactivarProducto(id))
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
            if (dgvProductos.SelectedRows.Count > 0)
            {
                int    id     = Convert.ToInt32(dgvProductos.SelectedRows[0].Cells["IdProducto"].Value);
                string nombre = dgvProductos.SelectedRows[0].Cells["Nombre"].Value.ToString();
                new HistorialMovimientosForm(id, nombre).ShowDialog();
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
            if (dgvProductos.SelectedRows.Count == 0 ||
                dgvProductos.SelectedRows[0].Cells["Nombre"].Value == null)
            {
                lblDetNombre.Text      = "Haga clic en una fila de la tabla para inspeccionar el producto";
                lblDetNombre.ForeColor = Color.FromArgb(100, 160, 220);
                lblDetInfoRow.Text     = "";
                return;
            }

            var    row      = dgvProductos.SelectedRows[0];
            string nombre   = row.Cells["Nombre"].Value      != null ? row.Cells["Nombre"].Value.ToString()      : "—";
            string codigo   = row.Cells["Codigo"].Value      != null ? row.Cells["Codigo"].Value.ToString()      : "—";
            string cat      = row.Cells["Categoria"].Value   != null ? row.Cells["Categoria"].Value.ToString()   : "—";
            string precioC  = row.Cells["PrecioCompra"].Value != null ? row.Cells["PrecioCompra"].Value.ToString() : "—";
            string precioV  = row.Cells["PrecioVenta"].Value  != null ? row.Cells["PrecioVenta"].Value.ToString()  : "—";
            string margen   = row.Cells["Margen"].Value      != null ? row.Cells["Margen"].Value.ToString()      : "—";
            string stock    = row.Cells["Stock"].Value       != null ? row.Cells["Stock"].Value.ToString()       : "—";
            string stockMin = row.Cells["StockMin"].Value    != null ? row.Cells["StockMin"].Value.ToString()    : "—";
            string lote     = row.Cells["Lote"].Value        != null ? row.Cells["Lote"].Value.ToString()        : "—";
            string caducidad = row.Cells["Caducidad"].Value   != null ? row.Cells["Caducidad"].Value.ToString()   : "—";
            string estado   = row.Cells["Estado"].Value      != null ? row.Cells["Estado"].Value.ToString()      : "—";

            lblDetNombre.Text = nombre;

            int stockVal;
            bool sinStock = int.TryParse(stock, out stockVal) && stockVal == 0;
            bool vencido = caducidad.Contains("VENCIDO");
            bool proxVencer = caducidad.Contains("Vence en");

            if (vencido)
            {
                lblDetNombre.ForeColor  = UITheme.DangerColor;
                lblDetInfoRow.ForeColor = Color.FromArgb(248, 113, 113);
            }
            else if (sinStock)
            {
                lblDetNombre.ForeColor  = UITheme.DangerColor;
                lblDetInfoRow.ForeColor = UITheme.DangerColor;
            }
            else if (proxVencer)
            {
                lblDetNombre.ForeColor  = UITheme.WarningColor;
                lblDetInfoRow.ForeColor = UITheme.WarningColor;
            }
            else
            {
                lblDetNombre.ForeColor  = UITheme.TextPrimary;
                lblDetInfoRow.ForeColor = UITheme.TextSecondary;
            }

            string loteInfo = !string.IsNullOrEmpty(lote) && lote != "—" ? string.Format("   •   Lote: {0}", lote) : "";
            string caducidadInfo = !string.IsNullOrEmpty(caducidad) && caducidad != "—" ? string.Format("   •   Caducidad: {0}", caducidad) : "";

            lblDetInfoRow.Text = string.Format(
                "Código: {0}   •   Categoría: {1}   •   P. Compra: {2}   •   P. Venta: {3}" +
                "   •   Margen: {4}   •   Stock: {5} (mín.: {6}){7}{8}   •   Estado: {9}",
                codigo, cat, precioC, precioV, margen, stock, stockMin, loteInfo, caducidadInfo, estado);
        }
    }
}
