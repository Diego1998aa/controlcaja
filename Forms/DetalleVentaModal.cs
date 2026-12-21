using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using SistemaPOS.Helpers;
using SistemaPOS.Services;

namespace SistemaPOS.Forms
{
    public class DetalleVentaModal : Form
    {
        private int idVenta;
        private DataGridView dgvProductos;
        private Panel pnlMain;
        private Panel pnlInfo;
        private Panel pnlTotales;

        public DetalleVentaModal(int idVenta)
        {
            this.idVenta = idVenta;
            InitializeComponent();
            CargarDatos();
        }

        private void InitializeComponent()
        {
            this.Text = string.Format("Detalle de Venta #{0} | ZyncPOS", idVenta);
            this.Size = new Size(840, 680);
            this.MinimumSize = new Size(760, 580);
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = UITheme.DarkBackground;
            this.ForeColor = UITheme.TextPrimary;
            this.KeyPreview = true;
            this.KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) this.Close(); };

            // Header Bar
            Panel header = UITheme.CrearHeaderBar(
                string.Format("🧾  Detalle de Venta #{0}", idVenta),
                "Desglose completo de productos, montos tributarios y comprobante"
            );

            // Panel contenedor principal
            pnlMain = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(15, 10, 15, 10),
                BackColor = Color.Transparent
            };
            this.Controls.Add(pnlMain);
            this.Controls.Add(header);
            this.Controls.SetChildIndex(pnlMain, 0);

            // Panel superior de información de la venta
            pnlInfo = new Panel
            {
                Dock = DockStyle.Top,
                Height = 110,
                BackColor = UITheme.SurfaceColor,
                Padding = new Padding(15, 10, 15, 10)
            };
            pnlMain.Controls.Add(pnlInfo);

            // DataGridView de productos
            dgvProductos = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = UITheme.PanelBackground,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                RowHeadersVisible = false,
                BorderStyle = BorderStyle.None
            };
            UITheme.StyleDataGridView(dgvProductos);

            // Panel inferior con botones y totales
            Panel pnlInferior = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 105,
                BackColor = UITheme.SurfaceColor,
                Padding = new Padding(15, 10, 15, 10)
            };

            // Totales (derecha del panel inferior)
            pnlTotales = new Panel
            {
                Dock = DockStyle.Right,
                Width = 320,
                BackColor = Color.Transparent
            };
            pnlInferior.Controls.Add(pnlTotales);

            // Botones de acción (izquierda del panel inferior)
            RoundedButton btnImprimir = new RoundedButton
            {
                Text = "🖨️ IMPRIMIR TICKET",
                Location = new Point(10, 15),
                Size = new Size(180, 40),
                ButtonColor = UITheme.SuccessColor,
                HoverColor = UITheme.LightenColor(UITheme.SuccessColor, 20),
                PressColor = UITheme.DarkenColor(UITheme.SuccessColor, 15),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Radius = 8
            };
            btnImprimir.Click += (s, e) =>
            {
                try
                {
                    TicketPrinterService.ImprimirVenta(idVenta, esReimpresion: true, mostrarVistaPrevia: false, parent: this);
                    MessageBox.Show("Ticket enviado a la impresora.", "Impresión Exitosa", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error al imprimir ticket: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };
            pnlInferior.Controls.Add(btnImprimir);

            RoundedButton btnVistaPrevia = new RoundedButton
            {
                Text = "👁️ VISTA PREVIA",
                Location = new Point(200, 15),
                Size = new Size(150, 40),
                ButtonColor = UITheme.PrimaryColor,
                HoverColor = UITheme.LightenColor(UITheme.PrimaryColor, 20),
                PressColor = UITheme.DarkenColor(UITheme.PrimaryColor, 15),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Radius = 8
            };
            btnVistaPrevia.Click += (s, e) =>
            {
                try
                {
                    TicketPrinterService.ImprimirVenta(idVenta, esReimpresion: true, mostrarVistaPrevia: true, parent: this);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error al previsualizar ticket: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };
            pnlInferior.Controls.Add(btnVistaPrevia);

            RoundedButton btnVerTimbre = new RoundedButton
            {
                Text = "🏛️ TIMBRE SII",
                Location = new Point(360, 15),
                Size = new Size(130, 40),
                ButtonColor = Color.FromArgb(107, 70, 193), // Morado institucional
                HoverColor = UITheme.LightenColor(Color.FromArgb(107, 70, 193), 20),
                PressColor = UITheme.DarkenColor(Color.FromArgb(107, 70, 193), 15),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Radius = 8,
                Visible = !Data.DatabaseHelper.EsModoControlInterno()
            };
            btnVerTimbre.Click += (s, e) =>
            {
                using (var modalTimbre = new TimbreElectronicoModal(idVenta))
                {
                    modalTimbre.ShowDialog(this);
                }
            };
            pnlInferior.Controls.Add(btnVerTimbre);

            RoundedButton btnCerrar = new RoundedButton
            {
                Text = "CERRAR",
                Location = new Point(10, 65),
                Size = new Size(100, 28),
                ButtonColor = UITheme.SurfaceColor,
                HoverColor = UITheme.PanelBackground,
                PressColor = UITheme.DarkBackground,
                Font = new Font("Segoe UI", 9, FontStyle.Regular),
                Radius = 6
            };
            btnCerrar.Click += (s, e) => this.Close();
            pnlInferior.Controls.Add(btnCerrar);

            pnlMain.Controls.Add(dgvProductos);
            pnlMain.Controls.Add(pnlInferior);
            pnlMain.Controls.SetChildIndex(pnlInfo, 2);
            pnlMain.Controls.SetChildIndex(dgvProductos, 1);
            pnlMain.Controls.SetChildIndex(pnlInferior, 0);
        }

        private void CargarDatos()
        {
            DataRow venta = VentaService.ObtenerVentaPorId(idVenta);
            if (venta == null)
            {
                MessageBox.Show("No se encontró la información de la venta seleccionada.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                this.Close();
                return;
            }

            pnlInfo.Controls.Clear();

            bool modoControlInterno = Data.DatabaseHelper.EsModoControlInterno();
            string tipoDoc = modoControlInterno
                ? "Comprobante Interno"
                : (venta["TipoDocumento"] != DBNull.Value ? venta["TipoDocumento"].ToString() : "Boleta");
            string fecha = venta["FechaHora"] != DBNull.Value ? Convert.ToDateTime(venta["FechaHora"]).ToString("dd/MM/yyyy HH:mm") : "-";
            string cajero = venta["NombreCajero"] != DBNull.Value ? venta["NombreCajero"].ToString() : "Cajero";
            string metodo = venta["MetodoPago"] != DBNull.Value ? venta["MetodoPago"].ToString() : "Efectivo";
            string estado = venta["Estado"] != DBNull.Value ? venta["Estado"].ToString() : "Completada";
            string voucher = venta["NumeroVoucher"] != DBNull.Value ? venta["NumeroVoucher"].ToString() : "";
            string rutCli = venta["RUTCliente"] != DBNull.Value ? venta["RUTCliente"].ToString() : "";
            string razonCli = venta["RazonSocialCliente"] != DBNull.Value ? venta["RazonSocialCliente"].ToString() : "";

            // Badges superiores
            Label lblFolioDoc = new Label
            {
                Text = string.Format("{0}  Nº {1:D6}", tipoDoc.ToUpper(), idVenta),
                Font = new Font("Segoe UI", 12.5f, FontStyle.Bold),
                ForeColor = UITheme.AccentColor,
                Location = new Point(15, 12),
                AutoSize = true
            };
            pnlInfo.Controls.Add(lblFolioDoc);

            Label lblEstado = new Label
            {
                Text = estado.ToUpper(),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = estado == "Anulada" ? UITheme.DangerColor : UITheme.SuccessColor,
                Location = new Point(320, 14),
                Padding = new Padding(8, 2, 8, 2),
                AutoSize = true
            };
            pnlInfo.Controls.Add(lblEstado);

            Label lblFecha = new Label
            {
                Text = "📅 Fecha: " + fecha,
                Font = new Font("Segoe UI", 9f),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(15, 45),
                AutoSize = true
            };
            pnlInfo.Controls.Add(lblFecha);

            Label lblCajero = new Label
            {
                Text = "👤 Cajero(a): " + cajero,
                Font = new Font("Segoe UI", 9f),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(230, 45),
                AutoSize = true
            };
            pnlInfo.Controls.Add(lblCajero);

            Label lblMetodo = new Label
            {
                Text = "💳 Método: " + metodo + (!string.IsNullOrWhiteSpace(voucher) ? " (Voucher: " + voucher + ")" : ""),
                Font = new Font("Segoe UI", 9f),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(430, 45),
                AutoSize = true
            };
            pnlInfo.Controls.Add(lblMetodo);

            // Datos del cliente si existen
            if (!modoControlInterno && !string.IsNullOrWhiteSpace(rutCli) && !string.IsNullOrWhiteSpace(razonCli))
            {
                Label lblCliente = new Label
                {
                    Text = string.Format("🏢 Receptor: {0} ({1})", razonCli, rutCli),
                    Font = new Font("Segoe UI", 9f, FontStyle.Italic),
                    ForeColor = UITheme.TextMuted,
                    Location = new Point(15, 75),
                    AutoSize = true
                };
                pnlInfo.Controls.Add(lblCliente);
            }

            // Cargar productos
            DataTable dtItems = VentaService.ObtenerDetalleProductosVenta(idVenta);
            dgvProductos.DataSource = dtItems;

            if (dgvProductos.Columns["IdDetalle"] != null) dgvProductos.Columns["IdDetalle"].Visible = false;
            if (dgvProductos.Columns["IdProducto"] != null) dgvProductos.Columns["IdProducto"].Visible = false;
            if (dgvProductos.Columns["PrecioUnitario"] != null)
            {
                dgvProductos.Columns["PrecioUnitario"].HeaderText = "Precio Unit.";
                dgvProductos.Columns["PrecioUnitario"].DefaultCellStyle.Format = "C0";
            }
            if (dgvProductos.Columns["Subtotal"] != null)
            {
                dgvProductos.Columns["Subtotal"].DefaultCellStyle.Format = "C0";
            }
            if (dgvProductos.Columns["CodigoBarras"] != null)
            {
                dgvProductos.Columns["CodigoBarras"].HeaderText = "Cód. Barras";
            }

            // Cargar totales
            pnlTotales.Controls.Clear();

            decimal subtotal = venta["Subtotal"] != DBNull.Value ? Convert.ToDecimal(venta["Subtotal"]) : 0;
            decimal descuento = venta["Descuento"] != DBNull.Value ? Convert.ToDecimal(venta["Descuento"]) : 0;
            decimal total = venta["Total"] != DBNull.Value ? Convert.ToDecimal(venta["Total"]) : 0;
            decimal recibido = venta["MontoRecibido"] != DBNull.Value ? Convert.ToDecimal(venta["MontoRecibido"]) : total;
            decimal cambio = venta["MontoCambio"] != DBNull.Value ? Convert.ToDecimal(venta["MontoCambio"]) : 0;

            int y = 5;
            if (descuento > 0)
            {
                Label lblDesc = new Label
                {
                    Text = string.Format("Descuento: -{0:C0}", descuento),
                    Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                    ForeColor = UITheme.AccentColor,
                    Location = new Point(10, y),
                    AutoSize = true
                };
                pnlTotales.Controls.Add(lblDesc);
                y += 20;
            }

            Label lblTotal = new Label
            {
                Text = string.Format("TOTAL: {0:C0}", total),
                Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
                ForeColor = UITheme.TextPrimary,
                Location = new Point(10, y),
                AutoSize = true
            };
            pnlTotales.Controls.Add(lblTotal);
            y += 28;

            Label lblPago = new Label
            {
                Text = string.Format("Recibido: {0:C0}  |  Vuelto: {1:C0}", recibido, cambio),
                Font = new Font("Segoe UI", 9f),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(10, y),
                AutoSize = true
            };
            pnlTotales.Controls.Add(lblPago);
        }
    }
}
