using System;
using System.Windows.Forms;
using System.Drawing;
using SistemaPOS.Models;
using SistemaPOS.Services;
using SistemaPOS.Helpers;

namespace SistemaPOS.Forms
{
    public partial class ProductoEditForm : Form
    {
        private int? idProducto;
        private TextBox txtCodigo, txtSKU, txtNombre, txtDescripcion;
        private TextBox txtPrecioC, txtPrecioV, txtStock, txtStockMin;
        private ComboBox cboCategoria;
        private Label lblMargen;
        private CheckBox chkControlVencimiento;
        private DateTimePicker dtpFechaVencimiento;
        private TextBox txtLote;
        private TextBox txtDiasAviso;
        private Producto productoOriginal;
        private CheckBox chkAutoCodigo;
        private CheckBox chkModoCargaRapida;
        private Label lblEstadoCargaRapida;
        private int productosCreadosSesion = 0;
        private bool huboCambios = false;

        public ProductoEditForm(int? id = null, string codigoPrefill = null)
        {
            idProducto = id;
            InitializeComponent();
            CargarCategorias();

            if (idProducto.HasValue)
                CargarProducto();
            else if (!string.IsNullOrEmpty(codigoPrefill))
                txtCodigo.Text = codigoPrefill;
        }

        private void InitializeComponent()
        {
            this.Text = idProducto.HasValue ? "Editar Producto" : "Nuevo Producto";
            this.Size = new Size(580, 750);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;

            UITheme.ApplyTheme(this);

            Panel header = UITheme.CrearHeaderBar(
                idProducto.HasValue ? "Editar Producto" : "Nuevo Producto",
                idProducto.HasValue ? "Modifique los datos del producto" : "Complete los datos del nuevo producto"
            );

            // Panel scrollable — sin padding (usaremos offset manual para centrar)
            Panel panelContenido = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = UITheme.DarkBackground
            };

            // ── Dimensiones del layout ──────────────────────────────────────────
            // Ancho útil del panel ≈ 564px (580 - 16 bordes)
            // Margen lateral: 40px a cada lado → contenido de 484px
            int lx = 40;          // x de inicio (margen izquierdo)
            int fw = 484;         // ancho total del área de contenido
            int colW = 232;       // ancho de cada columna de 2
            int col2X = lx + colW + 20; // x de la columna derecha (gap 20px)
            int y = 18;

            if (!idProducto.HasValue)
            {
                chkModoCargaRapida = new CheckBox
                {
                    Text = "⚡ Modo carga rápida (guardar y continuar con el siguiente)",
                    Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                    ForeColor = UITheme.SuccessColor,
                    Location = new Point(lx, y),
                    AutoSize = true,
                    Checked = true
                };
                panelContenido.Controls.Add(chkModoCargaRapida);
                y += 24;

                chkAutoCodigo = new CheckBox
                {
                    Text = "🎲 Auto-generar código EAN-13 si queda vacío",
                    Font = new Font("Segoe UI", 8.8f),
                    ForeColor = UITheme.TextSecondary,
                    Location = new Point(lx, y),
                    AutoSize = true,
                    Checked = true
                };
                panelContenido.Controls.Add(chkAutoCodigo);
                y += 24;

                lblEstadoCargaRapida = new Label
                {
                    Text = "",
                    Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
                    ForeColor = UITheme.SuccessColor,
                    Location = new Point(lx, y),
                    Size = new Size(fw, 20),
                    Visible = false
                };
                panelContenido.Controls.Add(lblEstadoCargaRapida);
                y += 22;
            }

            // ── CÓDIGO DE BARRAS ────────────────────────────────────────────────
            panelContenido.Controls.Add(CrearLabel("CÓDIGO DE BARRAS *", lx, y));
            y += 22;
            txtCodigo = CrearTextBox(lx, y, fw - 225);
            panelContenido.Controls.Add(txtCodigo);

            Button btnEscanear = new Button
            {
                Text = "📷 Escanear",
                Location = new Point(lx + fw - 215, y),
                Size = new Size(105, 34),
                Cursor = Cursors.Hand
            };
            UITheme.StyleButton(btnEscanear, UITheme.AccentColor);
            btnEscanear.Click += (s, e) =>
            {
                using (var camForm = new CameraScannerForm(modoContinuo: false))
                {
                    if (camForm.ShowDialog() == DialogResult.OK && !string.IsNullOrEmpty(camForm.CodigoEscaneado))
                    {
                        txtCodigo.Text = camForm.CodigoEscaneado;
                        txtNombre.Focus();
                    }
                }
            };
            panelContenido.Controls.Add(btnEscanear);

            Button btnEanGen = new Button
            {
                Text = "🎲 EAN-13",
                Location = new Point(lx + fw - 102, y),
                Size = new Size(102, 34),
                Cursor = Cursors.Hand
            };
            UITheme.StyleButton(btnEanGen, UITheme.SecondaryColor);
            btnEanGen.Click += (s, e) =>
            {
                txtCodigo.Text = BarcodeHelper.GenerarEan13Aleatorio();
                BarcodeHelper.ReproducirBeepExito();
                txtNombre.Focus();
            };
            panelContenido.Controls.Add(btnEanGen);
            y += 46;

            // ── SKU ─────────────────────────────────────────────────────────────
            panelContenido.Controls.Add(CrearLabel("SKU (OPCIONAL)", lx, y));
            y += 22;
            txtSKU = CrearTextBox(lx, y, fw);
            panelContenido.Controls.Add(txtSKU);
            y += 46;

            // ── NOMBRE ──────────────────────────────────────────────────────────
            panelContenido.Controls.Add(CrearLabel("NOMBRE DEL PRODUCTO *", lx, y));
            y += 22;
            txtNombre = CrearTextBox(lx, y, fw);
            panelContenido.Controls.Add(txtNombre);
            y += 46;

            // ── DESCRIPCIÓN ─────────────────────────────────────────────────────
            panelContenido.Controls.Add(CrearLabel("DESCRIPCIÓN", lx, y));
            y += 22;
            txtDescripcion = new TextBox
            {
                Location = new Point(lx, y),
                Size = new Size(fw, 58),
                Multiline = true,
                Font = UITheme.FontRegular
            };
            UITheme.StyleTextBox(txtDescripcion);
            panelContenido.Controls.Add(txtDescripcion);
            y += 68;

            // ── CATEGORÍA ───────────────────────────────────────────────────────
            panelContenido.Controls.Add(CrearLabel("CATEGORÍA", lx, y));
            y += 22;
            cboCategoria = new ComboBox
            {
                Location = new Point(lx, y),
                Size = new Size(240, 30),
                DropDownStyle = ComboBoxStyle.DropDownList,
                ItemHeight = 24
            };
            UITheme.StyleComboBox(cboCategoria);
            cboCategoria.DrawMode = DrawMode.OwnerDrawFixed;
            cboCategoria.DrawItem += ComboBox_DrawItem;
            panelContenido.Controls.Add(cboCategoria);

            Button btnAddCat = new Button
            {
                Text = "+",
                Location = new Point(lx + 248, y),
                Size = new Size(34, 30),
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI", 11f, FontStyle.Bold)
            };
            UITheme.StyleButton(btnAddCat, UITheme.SecondaryColor);
            btnAddCat.Click += (s, e) =>
            {
                string nueva = InventarioForm.PedirNombreCategoria(this);
                if (string.IsNullOrWhiteSpace(nueva)) return;
                try
                {
                    int newId = ProductoService.CrearCategoria(nueva);
                    CargarCategorias();
                    if (newId > 0) cboCategoria.SelectedValue = newId;
                    huboCambios = true;
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error al crear categoría: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };
            panelContenido.Controls.Add(btnAddCat);
            y += 46;

            // ── Separador visual ────────────────────────────────────────────────
            Panel sep1 = new Panel { Location = new Point(lx, y), Size = new Size(fw, 1), BackColor = UITheme.WithAlpha(UITheme.TextSecondary, 60) };
            panelContenido.Controls.Add(sep1);
            y += 14;

            // ── PRECIOS (2 columnas) ─────────────────────────────────────────────
            panelContenido.Controls.Add(CrearLabel("PRECIO COMPRA *", lx, y));
            panelContenido.Controls.Add(CrearLabel("PRECIO VENTA *", col2X, y));
            y += 22;
            txtPrecioC = CrearTextBox(lx, y, colW);
            txtPrecioV = CrearTextBox(col2X, y, colW);
            panelContenido.Controls.Add(txtPrecioC);
            panelContenido.Controls.Add(txtPrecioV);
            y += 40;

            // ── Margen calculado ────────────────────────────────────────────────
            lblMargen = new Label
            {
                Text = "Margen: —",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                ForeColor = UITheme.TextMuted,
                Location = new Point(lx, y),
                AutoSize = true
            };
            panelContenido.Controls.Add(lblMargen);
            y += 30;

            txtPrecioC.TextChanged += ActualizarMargen;
            txtPrecioV.TextChanged += ActualizarMargen;

            // ── Separador visual ────────────────────────────────────────────────
            Panel sep2 = new Panel { Location = new Point(lx, y), Size = new Size(fw, 1), BackColor = UITheme.WithAlpha(UITheme.TextSecondary, 60) };
            panelContenido.Controls.Add(sep2);
            y += 14;

            // ── STOCK (2 columnas) ───────────────────────────────────────────────
            panelContenido.Controls.Add(CrearLabel("STOCK ACTUAL *", lx, y));
            panelContenido.Controls.Add(CrearLabel("STOCK MÍNIMO *", col2X, y));
            y += 22;
            txtStock = CrearTextBox(lx, y, colW);
            txtStockMin = CrearTextBox(col2X, y, colW);
            txtStockMin.Text = "5";

            if (idProducto.HasValue)
            {
                txtStock.BackColor = Color.FromArgb(40, 50, 65);
                Label lblStockNota = new Label
                {
                    Text = "Los cambios de stock generan un movimiento automático",
                    Font = new Font("Segoe UI", 7, FontStyle.Italic),
                    ForeColor = UITheme.TextMuted,
                    Location = new Point(lx, y + 35),
                    AutoSize = true
                };
                panelContenido.Controls.Add(lblStockNota);
            }

            panelContenido.Controls.Add(txtStock);
            panelContenido.Controls.Add(txtStockMin);
            y += 60;

            // ── Separador visual Caducidad ──────────────────────────────────────
            Panel sep3 = new Panel { Location = new Point(lx, y), Size = new Size(fw, 1), BackColor = UITheme.WithAlpha(UITheme.TextSecondary, 60) };
            panelContenido.Controls.Add(sep3);
            y += 14;

            // ── CONTROL DE CADUCIDAD Y LOTE ─────────────────────────────────────
            chkControlVencimiento = new CheckBox
            {
                Text = "⏰ Controlar fecha de vencimiento y lote para este producto",
                Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                ForeColor = Color.FromArgb(96, 165, 250),
                Location = new Point(lx, y),
                Size = new Size(fw, 24),
                AutoSize = true
            };
            panelContenido.Controls.Add(chkControlVencimiento);
            y += 30;

            panelContenido.Controls.Add(CrearLabel("FECHA DE VENCIMIENTO", lx, y));
            panelContenido.Controls.Add(CrearLabel("N° DE LOTE (BATCH)", col2X, y));
            y += 22;

            dtpFechaVencimiento = new DateTimePicker
            {
                Location = new Point(lx, y),
                Size = new Size(colW, 30),
                Format = DateTimePickerFormat.Short,
                Font = new Font("Segoe UI", 10.5f),
                Value = DateTime.Today.AddMonths(1),
                Enabled = false
            };
            txtLote = CrearTextBox(col2X, y, colW);
            txtLote.Enabled = false;

            panelContenido.Controls.Add(dtpFechaVencimiento);
            panelContenido.Controls.Add(txtLote);
            y += 40;

            panelContenido.Controls.Add(CrearLabel("AVISAR CON ANTICIPACIÓN (DÍAS ANTES)", lx, y));
            y += 22;
            txtDiasAviso = CrearTextBox(lx, y, 90);
            txtDiasAviso.Text = "15";
            txtDiasAviso.Enabled = false;
            panelContenido.Controls.Add(txtDiasAviso);

            Label lblDiasInfo = new Label
            {
                Text = "días antes de expirar para generar alertas en amarillo/rojo",
                Font = new Font("Segoe UI", 8.2f, FontStyle.Italic),
                ForeColor = UITheme.TextMuted,
                Location = new Point(lx + 100, y + 6),
                AutoSize = true
            };
            panelContenido.Controls.Add(lblDiasInfo);
            y += 50;

            chkControlVencimiento.CheckedChanged += (s, e) =>
            {
                bool activo = chkControlVencimiento.Checked;
                dtpFechaVencimiento.Enabled = activo;
                txtLote.Enabled = activo;
                txtDiasAviso.Enabled = activo;
            };

            // ── BOTONES ──────────────────────────────────────────────────────────
            int btnW = (fw - 14) / 2;   // dos botones con gap 14px
            int btn2X = lx + btnW + 14;

            RoundedButton btnGuardar = new RoundedButton
            {
                Text = "✔ GUARDAR",
                Location = new Point(lx, y),
                Size = new Size(btnW, 50),
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                ButtonColor = UITheme.SuccessColor,
                HoverColor = UITheme.LightenColor(UITheme.SuccessColor, 20),
                PressColor = UITheme.DarkenColor(UITheme.SuccessColor, 15),
                Radius = 8
            };
            btnGuardar.Click += BtnGuardar_Click;
            panelContenido.Controls.Add(btnGuardar);

            RoundedButton btnCancelar = new RoundedButton
            {
                Text = "✕ CERRAR",
                Location = new Point(btn2X, y),
                Size = new Size(btnW, 50),
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                ButtonColor = UITheme.DangerColor,
                HoverColor = UITheme.LightenColor(UITheme.DangerColor, 20),
                PressColor = UITheme.DarkenColor(UITheme.DangerColor, 15),
                Radius = 8
            };
            btnCancelar.Click += (s, e) =>
            {
                this.DialogResult = huboCambios ? DialogResult.OK : DialogResult.Cancel;
                this.Close();
            };
            panelContenido.Controls.Add(btnCancelar);

            this.FormClosing += (s, e) =>
            {
                if (huboCambios && this.DialogResult != DialogResult.OK)
                    this.DialogResult = DialogResult.OK;
            };

            this.AcceptButton = btnGuardar;
            this.CancelButton = btnCancelar;

            this.Controls.Add(panelContenido);
            this.Controls.Add(header);

            ConfigurarNavegacionEnter();
        }

        private void ConfigurarNavegacionEnter()
        {
            txtCodigo.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    if (string.IsNullOrWhiteSpace(txtCodigo.Text) && chkAutoCodigo != null && chkAutoCodigo.Checked)
                    {
                        txtCodigo.Text = BarcodeHelper.GenerarEan13Aleatorio();
                    }
                    txtNombre.Focus();
                }
            };
            txtSKU.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.Handled = true; e.SuppressKeyPress = true; txtNombre.Focus(); } };
            txtNombre.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.Handled = true; e.SuppressKeyPress = true; cboCategoria.Focus(); } };
            cboCategoria.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.Handled = true; e.SuppressKeyPress = true; txtPrecioC.Focus(); } };
            txtPrecioC.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.Handled = true; e.SuppressKeyPress = true; txtPrecioV.Focus(); } };
            txtPrecioV.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.Handled = true; e.SuppressKeyPress = true; txtStock.Focus(); } };
            txtStock.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    if (!idProducto.HasValue && chkModoCargaRapida != null && chkModoCargaRapida.Checked)
                        BtnGuardar_Click(s, e);
                    else
                        txtStockMin.Focus();
                }
            };
            txtStockMin.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.Handled = true; e.SuppressKeyPress = true; BtnGuardar_Click(s, e); } };
        }

        private void ActualizarMargen(object sender, EventArgs e)
        {
            decimal precioC, precioV;
            if (decimal.TryParse(txtPrecioC.Text, out precioC) &&
                decimal.TryParse(txtPrecioV.Text, out precioV) && precioV > 0)
            {
                decimal margen = ((precioV - precioC) / precioV) * 100;
                lblMargen.Text = string.Format("Margen: {0:F1}%   |   Utilidad por unidad: {1}",
                    margen, (precioV - precioC).ToString("C"));
                lblMargen.ForeColor = margen >= 0 ? UITheme.SuccessColor : UITheme.DangerColor;
            }
            else
            {
                lblMargen.Text = "Margen: —";
                lblMargen.ForeColor = UITheme.TextMuted;
            }
        }

        private Label CrearLabel(string texto, int x, int y)
        {
            return new Label
            {
                Text = texto,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(x, y),
                AutoSize = true
            };
        }

        private TextBox CrearTextBox(int x, int y, int width)
        {
            TextBox txt = new TextBox
            {
                Location = new Point(x, y),
                Size = new Size(width, 32),
                Font = new Font("Segoe UI", 11)
            };
            UITheme.StyleTextBox(txt);
            return txt;
        }

        private void ComboBox_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            var cbo = (ComboBox)sender;
            bool selected = (e.State & DrawItemState.Selected) != 0;
            Color bg = selected ? UITheme.PrimaryColor : UITheme.InputBackground;
            using (SolidBrush brush = new SolidBrush(bg))
                e.Graphics.FillRectangle(brush, e.Bounds);
            string text = cbo.GetItemText(cbo.Items[e.Index]);
            using (SolidBrush fg = new SolidBrush(UITheme.TextPrimary))
                e.Graphics.DrawString(text, cbo.Font, fg, e.Bounds.X + 4, e.Bounds.Y + 4);
        }

        private void CargarCategorias()
        {
            // Asignar DisplayMember/ValueMember ANTES de DataSource para evitar flash blanco
            cboCategoria.DisplayMember = "NombreCategoria";
            cboCategoria.ValueMember = "IdCategoria";
            cboCategoria.DataSource = ProductoService.ObtenerCategorias();
        }

        private void CargarProducto()
        {
            var productos = ProductoService.ObtenerTodos(false);
            productoOriginal = productos.Find(p => p.IdProducto == idProducto.Value);

            if (productoOriginal != null)
            {
                txtCodigo.Text = productoOriginal.CodigoBarras;
                txtSKU.Text = productoOriginal.SKU;
                txtNombre.Text = productoOriginal.Nombre;
                txtDescripcion.Text = productoOriginal.Descripcion;
                txtPrecioC.Text = productoOriginal.PrecioCompra.ToString("F2");
                txtPrecioV.Text = productoOriginal.PrecioVenta.ToString("F2");
                txtStock.Text = productoOriginal.StockActual.ToString();
                txtStockMin.Text = productoOriginal.StockMinimo.ToString();

                cboCategoria.SelectedValue = productoOriginal.IdCategoria;

                if (productoOriginal.FechaVencimiento.HasValue)
                {
                    chkControlVencimiento.Checked = true;
                    dtpFechaVencimiento.Value = productoOriginal.FechaVencimiento.Value;
                    txtLote.Text = productoOriginal.Lote;
                    txtDiasAviso.Text = (productoOriginal.DiasAvisoVencimiento > 0 ? productoOriginal.DiasAvisoVencimiento : 15).ToString();
                }
                else
                {
                    chkControlVencimiento.Checked = false;
                    dtpFechaVencimiento.Value = DateTime.Today.AddMonths(1);
                    txtLote.Text = "";
                    txtDiasAviso.Text = "15";
                }
            }
        }

        private void BtnGuardar_Click(object sender, EventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(txtCodigo.Text) && !idProducto.HasValue && chkAutoCodigo != null && chkAutoCodigo.Checked)
                {
                    txtCodigo.Text = BarcodeHelper.GenerarEan13Aleatorio();
                }

                if (string.IsNullOrWhiteSpace(txtCodigo.Text))
                {
                    MessageBox.Show("El código de barras es obligatorio", "Validación",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtCodigo.Focus();
                    return;
                }

                if (string.IsNullOrWhiteSpace(txtNombre.Text))
                {
                    MessageBox.Show("El nombre es obligatorio", "Validación",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtNombre.Focus();
                    return;
                }

                decimal precioC, precioV;
                int stock, stockMin;

                if (!decimal.TryParse(txtPrecioC.Text, out precioC) || precioC < 0)
                {
                    MessageBox.Show("Precio de compra inválido", "Validación",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtPrecioC.Focus();
                    return;
                }

                if (!decimal.TryParse(txtPrecioV.Text, out precioV) || precioV < 0)
                {
                    MessageBox.Show("Precio de venta inválido", "Validación",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtPrecioV.Focus();
                    return;
                }

                if (!int.TryParse(txtStock.Text, out stock) || stock < 0)
                {
                    MessageBox.Show("Stock actual inválido", "Validación",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtStock.Focus();
                    return;
                }

                if (!int.TryParse(txtStockMin.Text, out stockMin) || stockMin < 0)
                {
                    MessageBox.Show("Stock mínimo inválido", "Validación",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtStockMin.Focus();
                    return;
                }

                DateTime? fechaVenc = null;
                string loteVal = "";
                int diasAvisoVal = 15;

                if (chkControlVencimiento.Checked)
                {
                    fechaVenc = dtpFechaVencimiento.Value.Date;
                    loteVal = txtLote.Text.Trim();
                    int da;
                    if (int.TryParse(txtDiasAviso.Text.Trim(), out da) && da > 0)
                        diasAvisoVal = da;
                }

                Producto p = new Producto
                {
                    CodigoBarras = txtCodigo.Text.Trim(),
                    SKU = txtSKU.Text.Trim(),
                    Nombre = txtNombre.Text.Trim(),
                    Descripcion = txtDescripcion.Text.Trim(),
                    IdCategoria = (int)cboCategoria.SelectedValue,
                    PrecioCompra = precioC,
                    PrecioVenta = precioV,
                    StockActual = stock,
                    StockMinimo = stockMin,
                    FechaVencimiento = fechaVenc,
                    Lote = loteVal,
                    DiasAvisoVencimiento = diasAvisoVal
                };

                if (idProducto.HasValue)
                {
                    int stockAnterior = productoOriginal != null ? productoOriginal.StockActual : stock;
                    p.IdProducto = idProducto.Value;
                    ProductoService.ActualizarProducto(p);

                    if (stock != stockAnterior)
                    {
                        ProductoService.RegistrarMovimientoInventario(
                            idProducto.Value, "Ajuste",
                            Math.Abs(stock - stockAnterior),
                            stockAnterior, stock,
                            "Ajuste directo desde edición de producto");
                    }

                    MessageBox.Show("Producto actualizado correctamente", "Éxito",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    ProductoService.CrearProducto(p);

                    if (stock > 0)
                    {
                        var nuevo = ProductoService.BuscarPorCodigo(p.CodigoBarras);
                        if (nuevo != null)
                        {
                            ProductoService.RegistrarMovimientoInventario(
                                nuevo.IdProducto, "Entrada",
                                stock, 0, stock,
                                "Stock inicial al crear producto");
                        }
                    }

                    if (!idProducto.HasValue && chkModoCargaRapida != null && chkModoCargaRapida.Checked)
                    {
                        huboCambios = true;
                        productosCreadosSesion++;
                        if (lblEstadoCargaRapida != null)
                        {
                            lblEstadoCargaRapida.Text = string.Format("✔ Guardado (#{0}): {1} — listo para el siguiente", productosCreadosSesion, p.Nombre);
                            lblEstadoCargaRapida.Visible = true;
                        }
                        txtCodigo.Clear();
                        txtSKU.Clear();
                        txtNombre.Clear();
                        txtDescripcion.Clear();
                        txtPrecioC.Clear();
                        txtPrecioV.Clear();
                        txtStock.Clear();
                        if (string.IsNullOrWhiteSpace(txtStockMin.Text)) txtStockMin.Text = "5";
                        chkControlVencimiento.Checked = false;
                        txtLote.Clear();
                        txtCodigo.Focus();
                        return;
                    }

                    MessageBox.Show("Producto creado correctamente", "Éxito",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }

                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (UnauthorizedAccessException ex)
            {
                MessageBox.Show(ex.Message, "Acceso Denegado", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show(ex.Message, "Error de Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al guardar: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
