using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using SistemaPOS.Models;
using SistemaPOS.Services;
using SistemaPOS.Data;
using SistemaPOS.Helpers;

namespace SistemaPOS.Forms
{
    public partial class TerminalVentaForm : Form
    {
        private TextBox txtBuscar;
        private DataGridView dgvProductos;
        private Label lblTotal;
        private Label lblSubtotalNeto;
        private Label lblIVA;
        private Label lblCantItems;
        private List<ItemVenta> carrito;
        private CameraScannerForm activeCameraScanner = null;

        public TerminalVentaForm()
        {
            carrito = new List<ItemVenta>();
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Text = "Terminal de Ventas | ZyncPOS";
            this.Size = new Size(1180, 680);
            this.MinimumSize = new Size(960, 520);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MaximizeBox = true;
            this.MinimizeBox = true;
            this.BackColor = UITheme.DarkBackground;
            this.ForeColor = UITheme.TextPrimary;
            this.KeyPreview = true;
            this.KeyDown += TerminalVentaForm_KeyDown;

            // ══════════════════════════════════════════
            // HEADER BAR
            // ══════════════════════════════════════════
            Panel header = UITheme.CrearHeaderBar(
                "\U0001F4B3  Terminal de Ventas",
                "Escanee códigos con la cámara (F3), use pistola lectora o busque por nombre (F2)"
            );

            // ══════════════════════════════════════════
            // BARRA SUPERIOR: ENTRADA Y ACCIONES RÁPIDAS
            // ══════════════════════════════════════════
            Panel panelTop = new Panel
            {
                Dock = DockStyle.Top,
                Height = 90,
                Padding = new Padding(16, 10, 16, 10),
                BackColor = UITheme.SurfaceColor
            };

            Label lblBuscar = new Label
            {
                Text = "\U0001F50D  Código de Barras, SKU o Nombre (Ej: '780123...', 'leche' o multiplicador '3*arroz'):",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary,
                Dock = DockStyle.Top,
                Height = 22
            };

            // Contenedor horizontal para campo de búsqueda + botones de acción
            Panel pnlBusquedaFila = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent
            };

            txtBuscar = new TextBox
            {
                Font = new Font("Segoe UI", 16, FontStyle.Bold),
                Location = new Point(0, 4),
                Width = 420,
                BackColor = Color.FromArgb(55, 65, 81),
                ForeColor = UITheme.TextPrimary,
                BorderStyle = BorderStyle.FixedSingle
            };
            txtBuscar.KeyDown += TxtBuscar_KeyDown;

            // Botón Escáner Cámara
            Button btnCamara = new Button
            {
                Text = "📷 Escáner (F3)",
                Location = new Point(430, 3),
                Size = new Size(145, 38),
                Cursor = Cursors.Hand
            };
            UITheme.StyleButton(btnCamara, UITheme.AccentColor);
            btnCamara.Click += (s, e) => AbrirEscanerCamara();

            // Botón Buscar por Nombre
            Button btnBuscarProd = new Button
            {
                Text = "🔍 Buscar (F2)",
                Location = new Point(583, 3),
                Size = new Size(130, 38),
                Cursor = Cursors.Hand
            };
            UITheme.StyleButton(btnBuscarProd, UITheme.PrimaryColor);
            btnBuscarProd.Click += (s, e) => AbrirBusquedaAvanzada();

            // Botón Vaciar Carrito
            Button btnLimpiar = new Button
            {
                Text = "🗑️ Limpiar (F8)",
                Location = new Point(721, 3),
                Size = new Size(130, 38),
                Cursor = Cursors.Hand
            };
            UITheme.StyleButton(btnLimpiar, UITheme.SecondaryColor);
            btnLimpiar.Click += (s, e) => VaciarCarrito();

            // Botón Diagnóstico / Probador Escáner
            Button btnDiagnostico = new Button
            {
                Text = "🔬 Diagnóstico",
                Location = new Point(859, 3),
                Size = new Size(135, 38),
                Cursor = Cursors.Hand
            };
            UITheme.StyleButton(btnDiagnostico, Color.FromArgb(107, 70, 193));
            btnDiagnostico.Click += (s, e) =>
            {
                using (var testForm = new ScannerTestForm())
                {
                    testForm.ShowDialog();
                }
            };

            // Botón Ayuda de Atajos
            Button btnAtajos = new Button
            {
                Text = "❓ Atajos (F1)",
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(panelTop.Width - 145, 3),
                Size = new Size(125, 38),
                Cursor = Cursors.Hand
            };
            UITheme.StyleButton(btnAtajos, Color.FromArgb(55, 65, 81));
            btnAtajos.Click += (s, e) => MostrarAyudaAtajos();

            panelTop.Resize += (s, e) =>
            {
                btnAtajos.Location = new Point(panelTop.Width - btnAtajos.Width - 16, 3);
            };

            pnlBusquedaFila.Controls.Add(txtBuscar);
            pnlBusquedaFila.Controls.Add(btnCamara);
            pnlBusquedaFila.Controls.Add(btnBuscarProd);
            pnlBusquedaFila.Controls.Add(btnLimpiar);
            pnlBusquedaFila.Controls.Add(btnDiagnostico);
            pnlBusquedaFila.Controls.Add(btnAtajos);

            panelTop.Controls.Add(pnlBusquedaFila);
            panelTop.Controls.Add(lblBuscar);

            // ══════════════════════════════════════════
            // PANEL INFERIOR: RESUMEN FINANCIERO Y COBRO
            // ══════════════════════════════════════════
            Panel panelBottom = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 110,
                Padding = new Padding(20, 10, 20, 10),
                BackColor = UITheme.SurfaceColor
            };

            // Barra decorativa superior
            Panel sepBottom = new Panel
            {
                Dock = DockStyle.Top,
                Height = 2,
                BackColor = UITheme.PrimaryColor
            };
            panelBottom.Controls.Add(sepBottom);

            // Panel Izquierdo: Desglose de Totales
            lblCantItems = new Label
            {
                Text = "0 productos en el pedido",
                Font = new Font("Segoe UI", 10),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(20, 16),
                AutoSize = true
            };

            lblSubtotalNeto = new Label
            {
                Text = "Neto: $0",
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(20, 42),
                AutoSize = true
            };

            lblIVA = new Label
            {
                Text = "IVA (19%): $0",
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(160, 42),
                AutoSize = true
            };

            lblTotal = new Label
            {
                Text = "Total: $0",
                Font = new Font("Segoe UI", 26, FontStyle.Bold),
                ForeColor = UITheme.SuccessColor,
                Location = new Point(20, 62),
                AutoSize = true
            };

            // Panel Central: Botones de Ajuste Rápido de Cantidad (+ / - / Eliminar)
            Panel pnlAjustes = new Panel
            {
                Location = new Point(380, 20),
                Size = new Size(360, 75),
                BackColor = Color.Transparent
            };

            Label lblAjusteTitulo = new Label
            {
                Text = "Modificar Item Seleccionado:",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                ForeColor = UITheme.TextMuted,
                Dock = DockStyle.Top,
                Height = 18
            };

            Button btnSumar = new Button
            {
                Text = "➕ Sumar (+)",
                Location = new Point(0, 24),
                Size = new Size(115, 42)
            };
            UITheme.StyleButton(btnSumar, UITheme.SecondaryColor);
            btnSumar.Click += (s, e) => ModificarCantidadSeleccionada(1);

            Button btnRestar = new Button
            {
                Text = "➖ Restar (-)",
                Location = new Point(122, 24),
                Size = new Size(115, 42)
            };
            UITheme.StyleButton(btnRestar, UITheme.SecondaryColor);
            btnRestar.Click += (s, e) => ModificarCantidadSeleccionada(-1);

            Button btnEliminar = new Button
            {
                Text = "✕ Quitar",
                Location = new Point(244, 24),
                Size = new Size(100, 42)
            };
            UITheme.StyleButton(btnEliminar, UITheme.DangerColor);
            btnEliminar.Click += (s, e) => EliminarItemSeleccionado();

            pnlAjustes.Controls.Add(btnSumar);
            pnlAjustes.Controls.Add(btnRestar);
            pnlAjustes.Controls.Add(btnEliminar);
            pnlAjustes.Controls.Add(lblAjusteTitulo);

            // Botones de Acción: Cobrar Directo (Caja) o Enviar a Cola (Garzón/Tablet)
            RoundedButton btnCobrarDirecto = new RoundedButton
            {
                Text = "⚡ COBRAR DIRECTO (F5)",
                Font = new Font("Segoe UI", 12.5f, FontStyle.Bold),
                ButtonColor = UITheme.SuccessColor,
                HoverColor = UITheme.LightenColor(UITheme.SuccessColor, 20),
                PressColor = UITheme.DarkenColor(UITheme.SuccessColor, 15),
                Size = new Size(230, 65),
                Radius = 8,
                Cursor = Cursors.Hand
            };
            btnCobrarDirecto.Click += (s, e) => CobrarDirecto();

            RoundedButton btnEnviar = new RoundedButton
            {
                Text = "📥 ENVIAR A COLA (F12)",
                Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
                ButtonColor = UITheme.PrimaryColor,
                HoverColor = UITheme.PrimaryLight,
                PressColor = UITheme.PrimaryDark,
                Size = new Size(195, 65),
                Radius = 8,
                Cursor = Cursors.Hand
            };
            btnEnviar.Click += BtnEnviar_Click;

            RoundedButton btnGaveta = new RoundedButton
            {
                Text = "🔓 GAVETA\n(Ctrl+G)",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ButtonColor = Color.FromArgb(16, 185, 129),
                HoverColor = Color.FromArgb(52, 211, 153),
                PressColor = Color.FromArgb(5, 150, 105),
                Size = new Size(115, 65),
                Radius = 8,
                Cursor = Cursors.Hand
            };
            btnGaveta.Click += (s, e) => AbrirGavetaManual();

            panelBottom.Resize += (s, e) =>
            {
                btnEnviar.Location = new Point(panelBottom.Width - btnEnviar.Width - 20, 22);
                btnCobrarDirecto.Location = new Point(btnEnviar.Left - btnCobrarDirecto.Width - 12, 22);
                btnGaveta.Location = new Point(btnCobrarDirecto.Left - btnGaveta.Width - 12, 22);
            };

            panelBottom.Controls.Add(lblCantItems);
            panelBottom.Controls.Add(lblSubtotalNeto);
            panelBottom.Controls.Add(lblIVA);
            panelBottom.Controls.Add(lblTotal);
            panelBottom.Controls.Add(pnlAjustes);
            panelBottom.Controls.Add(btnGaveta);
            panelBottom.Controls.Add(btnCobrarDirecto);
            panelBottom.Controls.Add(btnEnviar);

            // ══════════════════════════════════════════
            // GRID CENTRAL: DETALLE DEL CARRITO
            // ══════════════════════════════════════════
            dgvProductos = new DataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false
            };
            UITheme.StyleDataGridView(dgvProductos);
            dgvProductos.RowTemplate.Height = 42;

            dgvProductos.Columns.Add("Num", "#");
            dgvProductos.Columns.Add("Codigo", "Código / SKU");
            dgvProductos.Columns.Add("Producto", "Descripción del Producto");
            dgvProductos.Columns.Add("Precio", "Precio Unit.");
            dgvProductos.Columns.Add("Cantidad", "Cant.");
            dgvProductos.Columns.Add("Subtotal", "Subtotal");
            dgvProductos.Columns.Add("Stock", "Stock Disp.");

            dgvProductos.Columns[0].Width = 45;
            dgvProductos.Columns[1].Width = 140;
            dgvProductos.Columns[2].FillWeight = 160;
            dgvProductos.Columns[3].Width = 110;
            dgvProductos.Columns[4].Width = 70;
            dgvProductos.Columns[5].Width = 120;
            dgvProductos.Columns[6].Width = 100;

            dgvProductos.CellDoubleClick += (s, e) =>
            {
                if (e.RowIndex >= 0)
                {
                    ModificarCantidadDialog(e.RowIndex);
                }
            };

            // Barra inferior con atajos y tips
            Panel pnlTip = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 26,
                BackColor = Color.FromArgb(20, 26, 38),
                Padding = new Padding(12, 4, 12, 4)
            };

            Label lblTip = new Label
            {
                Text = "\U0001F4A1 Atajos: [F3] Cámara  •  [F2] Buscar  •  [F4] Cantidad  •  [F5 / F10] Cobrar  •  [Ctrl+G] Gaveta  •  [F12] Enviar a Cola  •  [Supr] Quitar  •  [F8] Vaciar",
                Font = UITheme.FontSmall,
                ForeColor = UITheme.TextMuted,
                Dock = DockStyle.Fill
            };
            pnlTip.Controls.Add(lblTip);

            // Ensamblaje
            this.Controls.Add(dgvProductos);
            this.Controls.Add(pnlTip);
            this.Controls.Add(panelBottom);
            this.Controls.Add(panelTop);
            this.Controls.Add(header);

            this.Load += (s, e) => txtBuscar.Focus();
        }

        private void TerminalVentaForm_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F1)
            {
                MostrarAyudaAtajos();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.F2)
            {
                AbrirBusquedaAvanzada();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.F3)
            {
                AbrirEscanerCamara();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.F4)
            {
                if (dgvProductos.SelectedRows.Count > 0)
                {
                    ModificarCantidadDialog(dgvProductos.SelectedRows[0].Index);
                    e.Handled = true;
                }
            }
            else if (e.KeyCode == Keys.F5 || e.KeyCode == Keys.F10)
            {
                CobrarDirecto();
                e.Handled = true;
            }
            else if (e.Control && e.KeyCode == Keys.G)
            {
                AbrirGavetaManual();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.F8)
            {
                VaciarCarrito();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.F12)
            {
                BtnEnviar_Click(sender, e);
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Delete)
            {
                EliminarItemSeleccionado();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Add || e.KeyCode == Keys.Oemplus)
            {
                if (!txtBuscar.Focused)
                {
                    ModificarCantidadSeleccionada(1);
                    e.Handled = true;
                }
            }
            else if (e.KeyCode == Keys.Subtract || e.KeyCode == Keys.OemMinus)
            {
                if (!txtBuscar.Focused)
                {
                    ModificarCantidadSeleccionada(-1);
                    e.Handled = true;
                }
            }
        }

        private void TxtBuscar_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                string input = txtBuscar.Text.Trim();
                if (!string.IsNullOrEmpty(input))
                {
                    ProcesarEntradaBusqueda(input);
                    txtBuscar.Clear();
                }
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }

        /// <summary>
        /// Procesa la entrada del usuario: reconoce multiplicador de cantidad (ej. 3*780123 o 2*arroz)
        /// y busca por código exacto o término de búsqueda.
        /// </summary>
        private void ProcesarEntradaBusqueda(string input)
        {
            int cantidad = 1;
            string termino = input;

            // Soporte para multiplicador de cantidad (ej. 5*780001 o 3*arroz)
            if (input.Contains("*"))
            {
                string[] partes = input.Split('*');
                if (partes.Length == 2 && int.TryParse(partes[0].Trim(), out int cantParsed) && cantParsed > 0)
                {
                    cantidad = cantParsed;
                    termino = partes[1].Trim();
                }
            }

            if (string.IsNullOrEmpty(termino)) return;

            // 0. Soporte para escanear número de pedido de tablet (ej. #123 o PED-123)
            if (termino.StartsWith("#") || termino.StartsWith("PED-", StringComparison.OrdinalIgnoreCase))
            {
                string numStr = termino.ToUpper().Replace("PED-", "").Replace("#", "").Trim();
                int idPed;
                if (int.TryParse(numStr, out idPed) && idPed > 0)
                {
                    if (!PedidoService.TomarPedidoParaCobro(idPed))
                    {
                        MessageBox.Show("El pedido #" + idPed + " no está pendiente o ya está en cobro.", "Pedido", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }
                    var pedido = PedidoService.ObtenerPedidoPorId(idPed);
                    if (pedido != null)
                    {
                        var itemsPed = new List<ItemVenta>();
                        foreach (var det in pedido.Detalles)
                            itemsPed.Add(new ItemVenta(det.Producto, det.Cantidad));
                        bool cobrado = false;
                        try
                        {
                            using (var fCobrar = new CobrarForm(itemsPed, DatabaseHelper.ObtenerTasaIVA(), idPed))
                            {
                                if (fCobrar.ShowDialog(this) == DialogResult.OK) cobrado = true;
                            }
                        }
                        finally
                        {
                            if (!cobrado) PedidoService.LiberarPedidoEnCobro(idPed);
                        }
                    }
                    else
                    {
                        PedidoService.LiberarPedidoEnCobro(idPed);
                    }
                    return;
                }
            }

            // 1. Intentar búsqueda exacta por código de barras, SKU o etiqueta pesable EAN-13
            Producto p = ProductoService.ResolverProductoPorCodigo(termino);
            if (p != null)
            {
                AgregarProductoAlCarrito(p, cantidad);
                return;
            }

            // 2. Búsqueda inteligente por nombre / descripción
            var coincidencias = ProductoService.Buscar(termino, true);
            if (coincidencias.Count == 1)
            {
                AgregarProductoAlCarrito(coincidencias[0], cantidad);
            }
            else if (coincidencias.Count > 1)
            {
                MostrarSelectorProductos(coincidencias, cantidad);
            }
            else
            {
                BarcodeHelper.ReproducirSonidoError();
                MessageBox.Show(
                    string.Format("No se encontró ningún producto con el código o nombre '{0}'.", termino),
                    "Producto No Encontrado",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                txtBuscar.Focus();
            }
        }

        private void AgregarProductoAlCarrito(Producto p, int cantidad)
        {
            if (p == null) return;

            // Validar existencia de stock
            if (p.StockActual <= 0)
            {
                BarcodeHelper.ReproducirSonidoError();
                DialogResult dr = MessageBox.Show(
                    string.Format("El producto '{0}' figura SIN STOCK actual.\n¿Desea agregarlo de todas formas?", p.Nombre),
                    "Sin Stock",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning);

                if (dr != DialogResult.Yes)
                {
                    txtBuscar.Focus();
                    return;
                }
            }

            var itemExistente = carrito.FirstOrDefault(i => i.Producto.IdProducto == p.IdProducto);
            if (itemExistente != null)
            {
                // Advertencia si la cantidad acumulada supera el inventario físico
                if (p.StockActual > 0 && (itemExistente.Cantidad + cantidad) > p.StockActual)
                {
                    MessageBox.Show(
                        string.Format("Atención: La cantidad ({0}) superará el stock disponible ({1}) de '{2}'.",
                            itemExistente.Cantidad + cantidad, p.StockActual, p.Nombre),
                        "Alerta de Stock",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }

                itemExistente.SetCantidad(itemExistente.Cantidad + cantidad);
            }
            else
            {
                if (p.StockActual > 0 && cantidad > p.StockActual)
                {
                    MessageBox.Show(
                        string.Format("Atención: La cantidad ingresada ({0}) supera el stock disponible ({1}).",
                            cantidad, p.StockActual),
                        "Alerta de Stock",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }

                carrito.Add(new ItemVenta(p, cantidad));
            }

            BarcodeHelper.ReproducirBeepExito();
            ActualizarGrid();
            txtBuscar.Focus();
        }

        private void ActualizarGrid()
        {
            dgvProductos.Rows.Clear();
            decimal total = 0;
            int numItem = 1;

            foreach (var item in carrito)
            {
                string codigo = !string.IsNullOrEmpty(item.Producto.CodigoBarras) ? item.Producto.CodigoBarras : item.Producto.SKU;
                dgvProductos.Rows.Add(
                    numItem++,
                    codigo,
                    item.Producto.Nombre,
                    item.Producto.PrecioVenta.ToString("C"),
                    item.Cantidad,
                    item.Subtotal.ToString("C"),
                    item.Producto.StockActual.ToString() + " uds."
                );
                total += item.Subtotal;
            }

            // Cálculo IVA (19% Chile)
            decimal neto = Math.Round(total / 1.19m, 0);
            decimal iva = total - neto;

            lblSubtotalNeto.Text = string.Format("Neto: {0:C}", neto);
            lblIVA.Text = string.Format("IVA (19%): {0:C}", iva);
            lblTotal.Text = string.Format("Total: {0:C}", total);
            lblCantItems.Text = string.Format("{0} producto{1} en el carrito", carrito.Count, carrito.Count != 1 ? "s" : "");

            // Seleccionar última fila agregada
            if (dgvProductos.Rows.Count > 0)
            {
                dgvProductos.ClearSelection();
                dgvProductos.Rows[dgvProductos.Rows.Count - 1].Selected = true;
            }
        }

        /// <summary>
        /// Abre el escáner de cámara en Modo Continuo.
        /// Cada producto enfocado se añade inmediatamente a la lista de compra sin cerrar la ventana.
        /// </summary>
        private void AbrirEscanerCamara()
        {
            if (activeCameraScanner != null && !activeCameraScanner.IsDisposed)
            {
                activeCameraScanner.BringToFront();
                return;
            }

            activeCameraScanner = new CameraScannerForm(modoContinuo: true);
            activeCameraScanner.BarcodeDetected += (codigo, prod) =>
            {
                this.BeginInvoke(new Action(() =>
                {
                    if (prod != null)
                    {
                        AgregarProductoAlCarrito(prod, 1);
                    }
                    else
                    {
                        Producto buscado = ProductoService.BuscarPorCodigo(codigo);
                        if (buscado != null)
                        {
                            AgregarProductoAlCarrito(buscado, 1);
                        }
                    }
                }));
            };

            activeCameraScanner.Show(this);
        }

        private void AbrirBusquedaAvanzada()
        {
            var todos = ProductoService.ObtenerTodos(true);
            MostrarSelectorProductos(todos, 1);
        }

        private void MostrarSelectorProductos(List<Producto> productos, int cantidad)
        {
            using (Form dlg = new Form())
            {
                dlg.Text = "Seleccionar Producto";
                dlg.Size = new Size(720, 520);
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.BackColor = UITheme.DarkBackground;
                dlg.ForeColor = UITheme.TextPrimary;
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;

                Panel top = new Panel { Dock = DockStyle.Top, Height = 55, Padding = new Padding(12) };
                TextBox txtFiltro = new TextBox
                {
                    Dock = DockStyle.Fill,
                    Font = new Font("Segoe UI", 12),
                    BackColor = Color.FromArgb(55, 65, 81),
                    ForeColor = Color.White
                };
                top.Controls.Add(txtFiltro);

                DataGridView grid = new DataGridView
                {
                    Dock = DockStyle.Fill,
                    AllowUserToAddRows = false,
                    ReadOnly = true,
                    SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                    MultiSelect = false
                };
                UITheme.StyleDataGridView(grid);
                grid.Columns.Add("Id", "ID");
                grid.Columns.Add("Codigo", "Código");
                grid.Columns.Add("Nombre", "Producto");
                grid.Columns.Add("Precio", "Precio");
                grid.Columns.Add("Stock", "Stock");

                grid.Columns[0].Visible = false;
                grid.Columns[1].Width = 130;
                grid.Columns[2].FillWeight = 160;
                grid.Columns[3].Width = 100;
                grid.Columns[4].Width = 80;

                Action recargar = () =>
                {
                    grid.Rows.Clear();
                    string f = txtFiltro.Text.Trim().ToLower();
                    foreach (var p in productos)
                    {
                        if (string.IsNullOrEmpty(f) ||
                            (p.Nombre ?? "").ToLower().Contains(f) ||
                            (p.CodigoBarras ?? "").ToLower().Contains(f) ||
                            (p.SKU ?? "").ToLower().Contains(f))
                        {
                            grid.Rows.Add(p.IdProducto, p.CodigoBarras, p.Nombre, p.PrecioVenta.ToString("C"), p.StockActual);
                        }
                    }
                };

                recargar();
                txtFiltro.TextChanged += (s, e) => recargar();

                Panel bottom = new Panel { Dock = DockStyle.Bottom, Height = 58, Padding = new Padding(12, 9, 12, 9) };
                Button btnAceptar = new Button { Text = "✔ Seleccionar (Enter)", Dock = DockStyle.Right, Width = 175 };
                UITheme.StyleButton(btnAceptar, UITheme.PrimaryColor);

                Panel sepBtn = new Panel { Dock = DockStyle.Right, Width = 10 };

                Button btnCancelar = new Button { Text = "✕ Cancelar", Dock = DockStyle.Right, Width = 110 };
                UITheme.StyleButton(btnCancelar, UITheme.SecondaryColor);
                btnCancelar.Click += (s, e) => { dlg.DialogResult = DialogResult.Cancel; dlg.Close(); };

                Action seleccionar = () =>
                {
                    if (grid.SelectedRows.Count > 0)
                    {
                        int id = Convert.ToInt32(grid.SelectedRows[0].Cells["Id"].Value);
                        var prod = productos.FirstOrDefault(x => x.IdProducto == id);
                        if (prod != null)
                        {
                            AgregarProductoAlCarrito(prod, cantidad);
                            dlg.DialogResult = DialogResult.OK;
                            dlg.Close();
                        }
                    }
                };

                btnAceptar.Click += (s, e) => seleccionar();
                grid.CellDoubleClick += (s, e) => seleccionar();

                txtFiltro.KeyDown += (s, e) =>
                {
                    if (e.KeyCode == Keys.Enter) { seleccionar(); e.Handled = true; }
                    else if (e.KeyCode == Keys.Down && grid.Rows.Count > 0) { grid.Focus(); }
                };

                bottom.Controls.Add(btnAceptar);
                bottom.Controls.Add(sepBtn);
                bottom.Controls.Add(btnCancelar);
                dlg.Controls.Add(grid);
                dlg.Controls.Add(bottom);
                dlg.Controls.Add(top);

                dlg.ShowDialog(this);
            }
        }

        private void ModificarCantidadSeleccionada(int delta)
        {
            if (dgvProductos.SelectedRows.Count == 0) return;

            int index = dgvProductos.SelectedRows[0].Index;
            if (index >= 0 && index < carrito.Count)
            {
                if (delta > 0)
                {
                    carrito[index].IncrementarCantidad();
                }
                else
                {
                    if (carrito[index].Cantidad > 1)
                    {
                        carrito[index].DecrementarCantidad();
                    }
                    else
                    {
                        carrito.RemoveAt(index);
                    }
                }
                ActualizarGrid();
            }
        }

        private void ModificarCantidadDialog(int index)
        {
            if (index < 0 || index >= carrito.Count) return;
            var item = carrito[index];

            using (var form = new CantidadForm(item.Producto.Nombre, Math.Max(item.Producto.StockActual, 999)))
            {
                if (form.ShowDialog() == DialogResult.OK)
                {
                    if (form.Cantidad > 0)
                    {
                        item.SetCantidad(form.Cantidad);
                        ActualizarGrid();
                    }
                }
            }
        }

        private void EliminarItemSeleccionado()
        {
            if (dgvProductos.SelectedRows.Count == 0) return;

            int index = dgvProductos.SelectedRows[0].Index;
            if (index >= 0 && index < carrito.Count)
            {
                var item = carrito[index];
                Usuario sup = SesionActual.UsuarioActivo;
                if (DatabaseHelper.GetConfigBool("Seguridad_AuthEliminarItem", true))
                {
                    sup = AutorizacionSupervisorModal.Solicitar(
                        string.Format("Eliminar ítem '{0}' (x{1}) ya escaneado", item.Producto.Nombre, item.Cantidad), this);
                    if (sup == null) return;
                }

                carrito.RemoveAt(index);
                AuditoriaService.Registrar("ELIMINAR_ITEM_CARRITO", "TerminalVentas",
                    string.Format("Ítem '{0}' (Cant: {1}, Subtotal: {2:C0}) eliminado. Autorizado por: {3}",
                        item.Producto.Nombre, item.Cantidad, item.Subtotal, sup != null ? sup.NombreUsuario : "Sistema"));
                ActualizarGrid();
                txtBuscar.Focus();
            }
        }

        private void VaciarCarrito()
        {
            if (carrito.Count == 0) return;

            DialogResult dr = MessageBox.Show(
                "¿Está seguro de que desea vaciar todos los productos del carrito actual?",
                "Confirmar Cancelación",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (dr == DialogResult.Yes)
            {
                Usuario sup = SesionActual.UsuarioActivo;
                if (DatabaseHelper.GetConfigBool("Seguridad_AuthEliminarItem", true))
                {
                    sup = AutorizacionSupervisorModal.Solicitar("Vaciar carrito completo con ítems escaneados", this);
                    if (sup == null) return;
                }

                int cantItems = carrito.Count;
                carrito.Clear();
                AuditoriaService.Registrar("VACIAR_CARRITO", "TerminalVentas",
                    string.Format("Carrito vaciado ({0} líneas). Autorizado por: {1}",
                        cantItems, sup != null ? sup.NombreUsuario : "Sistema"));
                ActualizarGrid();
                txtBuscar.Focus();
            }
        }

        private void MostrarAyudaAtajos()
        {
            string atajos =
                "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━\r\n" +
                "  ATAJOS DE TECLADO - TERMINAL DE VENTAS\r\n" +
                "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━\r\n\r\n" +
                "• [F1]   : Ver esta ventana de ayuda.\r\n" +
                "• [F2]   : Buscar producto en el catálogo por nombre o categoría.\r\n" +
                "• [F3]   : Abrir Escáner de Cámara Web (Modo Continuo).\r\n" +
                "• [F4]   : Cambiar cantidad del ítem seleccionado.\r\n" +
                (Data.DatabaseHelper.EsModoControlInterno()
                    ? "• [F5/F10]: ⚡ COBRAR DIRECTO (Emisión de Comprobante Interno inmediata).\r\n"
                    : "• [F5/F10]: ⚡ COBRAR DIRECTO (Emisión Boleta/Factura inmediata).\r\n") +
                "• [F8]   : Vaciar / Cancelar carrito actual.\r\n" +
                "• [Ctrl+G]: 🔓 Abrir gaveta de dinero manualmente (con auditoría).\r\n" +
                "• [F12]  : Enviar pedido a Cola de Cobro (Garzones/Tablets).\r\n" +
                "• [+]    : Aumentar en 1 la cantidad del producto seleccionado.\r\n" +
                "• [-]    : Disminuir en 1 la cantidad del producto seleccionado.\r\n" +
                "• [Supr] : Eliminar el producto seleccionado del carrito.\r\n" +
                "• [Doble Clic] : Cambiar manualmente la cantidad exacta.\r\n\r\n" +
                "💡 TIP MULTIPLICADOR:\r\n" +
                "Puede escribir '3*7801234' o '5*arroz' en el buscador para añadir múltiples unidades de inmediato!";

            MessageBox.Show(atajos, "Atajos de ZyncPOS", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void CobrarDirecto()
        {
            if (carrito.Count == 0)
            {
                MessageBox.Show("No hay productos en el carrito para cobrar.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtBuscar.Focus();
                return;
            }

            // Verificar si hay turno de caja abierto
            var turnoActivo = CajaService.ObtenerTurnoActivo();
            if (turnoActivo == null)
            {
                DialogResult dr = MessageBox.Show(
                    "La caja se encuentra cerrada actualmente.\n¿Desea abrir la caja ahora con fondo inicial para poder cobrar?",
                    "Caja Cerrada",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (dr == DialogResult.Yes)
                {
                    using (var apForm = new AperturaCajaForm())
                    {
                        if (apForm.ShowDialog(this) != DialogResult.OK)
                        {
                            return;
                        }
                    }
                }
                else
                {
                    return;
                }
            }

            using (var cobrarForm = new CobrarForm(new List<ItemVenta>(carrito), SistemaPOS.Data.DatabaseHelper.ObtenerTasaIVA(), null))
            {
                if (cobrarForm.ShowDialog(this) == DialogResult.OK)
                {
                    carrito.Clear();
                    ActualizarGrid();

                    if (activeCameraScanner != null && !activeCameraScanner.IsDisposed)
                    {
                        activeCameraScanner.Close();
                    }

                    txtBuscar.Focus();
                }
            }
        }

        private void BtnEnviar_Click(object sender, EventArgs e)
        {
            if (carrito.Count == 0)
            {
                MessageBox.Show("No hay productos en el pedido para enviar.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtBuscar.Focus();
                return;
            }

            try
            {
                int idPedido = PedidoService.CrearPedido(SesionActual.UsuarioActivo != null ? SesionActual.UsuarioActivo.IdUsuario : 1, carrito);
                MostrarMensajeExito(idPedido);
                carrito.Clear();
                ActualizarGrid();

                if (activeCameraScanner != null && !activeCameraScanner.IsDisposed)
                {
                    activeCameraScanner.Close();
                }

                txtBuscar.Focus();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al guardar pedido: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void MostrarMensajeExito(int idPedido)
        {
            using (Form msgForm = new Form())
            {
                msgForm.Size = new Size(520, 360);
                msgForm.StartPosition = FormStartPosition.CenterScreen;
                msgForm.FormBorderStyle = FormBorderStyle.None;
                msgForm.BackColor = UITheme.DarkBackground;

                msgForm.Paint += (s, e) =>
                {
                    using (LinearGradientBrush brush = new LinearGradientBrush(
                        msgForm.ClientRectangle,
                        Color.FromArgb(20, 83, 45),
                        Color.FromArgb(22, 101, 52),
                        LinearGradientMode.Vertical))
                    {
                        e.Graphics.FillRectangle(brush, msgForm.ClientRectangle);
                    }
                };

                Label lblCheck = new Label
                {
                    Text = "\u2705",
                    Font = new Font("Segoe UI Emoji", 48),
                    ForeColor = Color.White,
                    Dock = DockStyle.Top,
                    Height = 90,
                    TextAlign = ContentAlignment.MiddleCenter
                };

                Label lblTitulo = new Label
                {
                    Text = "PEDIDO ENVIADO A CAJA",
                    Font = new Font("Segoe UI", 18, FontStyle.Bold),
                    ForeColor = Color.White,
                    Dock = DockStyle.Top,
                    Height = 40,
                    TextAlign = ContentAlignment.MiddleCenter
                };

                Label lblNumero = new Label
                {
                    Text = "Pedido #" + idPedido,
                    Font = new Font("Segoe UI", 48, FontStyle.Bold),
                    ForeColor = Color.White,
                    Dock = DockStyle.Fill,
                    TextAlign = ContentAlignment.MiddleCenter
                };

                Label lblInstruccion = new Label
                {
                    Text = "Presione ENTER o ESC para continuar vendiendo",
                    Font = new Font("Segoe UI", 11),
                    ForeColor = Color.FromArgb(200, 255, 200),
                    Dock = DockStyle.Bottom,
                    Height = 40,
                    TextAlign = ContentAlignment.MiddleCenter
                };

                msgForm.Controls.Add(lblNumero);
                msgForm.Controls.Add(lblTitulo);
                msgForm.Controls.Add(lblCheck);
                msgForm.Controls.Add(lblInstruccion);

                msgForm.KeyDown += (s, e) =>
                {
                    if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Escape)
                        msgForm.Close();
                };

                msgForm.ShowDialog(this);
            }
        }

        private void AbrirGavetaManual()
        {
            if (!SesionActual.TienePermiso(Permiso.GestionarCaja) && !SesionActual.TienePermiso(Permiso.ProcesarCobros))
            {
                MessageBox.Show("No cuenta con permisos de caja para abrir la gaveta de dinero.", "Acceso Restringido",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                TicketPrinterService.AbrirGaveta();
                AuditoriaService.Registrar("APERTURA_MANUAL_GAVETA", "TerminalVentas", "Apertura manual de gaveta de dinero por atajo/botón en Terminal de Ventas");
                System.Media.SystemSounds.Beep.Play();
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo enviar la orden de apertura a la impresora:\n" + ex.Message, "Error Gaveta",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
