using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Printing;
using System.Linq;
using System.Windows.Forms;
using SistemaPOS.Data;
using SistemaPOS.Helpers;
using SistemaPOS.Models;
using SistemaPOS.Services;

namespace SistemaPOS.Forms
{
    public partial class CobrarForm : Form
    {
        private List<ItemVenta> items;
        private decimal total;
        private decimal tasaIVA;
        private int? idPedido;

        // Tipo de Documento (DTE)
        private RadioButton rbBoleta;
        private RadioButton rbFactura;
        private Panel pnlFactura;
        private TextBox txtRutCliente;
        private Label lblRutEstado;
        private TextBox txtRazonSocial;
        private TextBox txtGiroCliente;
        private TextBox txtDireccionCliente;
        private TextBox txtComunaCliente;
        private RoundedButton btnBuscarCliente;

        // Método de Pago
        private ComboBox cboMetodoPago;

        // Panel Pago Simple (Efectivo / Tarjeta / Transferencia)
        private Panel pnlPagoSimple;
        private Label lblRecibido;
        private TextBox txtRecibido;
        private FlowLayoutPanel pnlBilletesRapidos;
        private Label lblCambioSimple;
        private Label lblReferencia;
        private TextBox txtReferencia;
        private RoundedButton btnTransbankSimple;
        private RoundedButton btnTransbankMixto;

        // Panel Pago Mixto
        private Panel pnlPagoMixto;
        private TextBox txtMixtoEfectivo;
        private TextBox txtMixtoRecibido;
        private Label lblMixtoCambio;
        private TextBox txtMixtoTarjeta;
        private TextBox txtMixtoVoucher;
        private TextBox txtMixtoTransferencia;
        private TextBox txtMixtoComprobante;
        private Label lblMixtoResumen;
        private Label lblMixtoPendiente;

        // Descuentos y Promociones
        private decimal subtotalOriginal;
        private decimal descuentoMonto = 0;
        private Label lblTotal;
        private Label lblTotalSub;
        private TextBox txtDescuentoValor;
        private ComboBox cboTipoDescuento;
        private Usuario supervisorQueAutorizoDescuento = null;

        // Botón principal
        private RoundedButton btnPagar;
        private RoundedButton btnCancelar;

        public CobrarForm(List<ItemVenta> items, decimal tasaIVA, int? idPedido = null)
        {
            this.items = items;
            this.tasaIVA = tasaIVA;
            this.idPedido = idPedido;
            this.subtotalOriginal = items.Sum(i => i.Subtotal);
            this.total = this.subtotalOriginal;

            InitializeComponent();
            if (idPedido.HasValue)
                this.Text = string.Format("Cobrar Pedido #{0}", idPedido);
        }

        private void InitializeComponent()
        {
            this.Text = "Procesar Cobro";
            this.Size = new Size(740, 820);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;

            UITheme.ApplyTheme(this);

            // Header Bar
            Panel header = UITheme.CrearHeaderBar("Procesar Cobro de Venta", 
                idPedido.HasValue ? string.Format("Pedido Pendiente #{0}", idPedido) : "Caja Central - Punto de Emisión");

            // Panel contenedor scrollable
            Panel pnlScroll = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = UITheme.DarkBackground,
                Padding = new Padding(24, 15, 24, 15)
            };

            // 1. TARJETA TOTAL
            RoundedPanel pnlTotalCard = new RoundedPanel
            {
                Dock = DockStyle.Top,
                Height = 98,
                BackColor = Color.FromArgb(17, 24, 39),
                Radius = 12,
                Padding = new Padding(15, 8, 15, 8)
            };

            Label lblTotalLabel = new Label
            {
                Text = "TOTAL A PAGAR",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary,
                Dock = DockStyle.Top,
                Height = 16,
                TextAlign = ContentAlignment.MiddleCenter
            };

            lblTotal = new Label
            {
                Text = string.Format("{0:C}", total),
                Font = new Font("Segoe UI", 26, FontStyle.Bold),
                ForeColor = UITheme.SuccessColor,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter
            };

            lblTotalSub = new Label
            {
                Text = "",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(234, 179, 8), // Amarillo
                Dock = DockStyle.Bottom,
                Height = 18,
                TextAlign = ContentAlignment.MiddleCenter,
                Visible = false
            };

            pnlTotalCard.Controls.Add(lblTotal);
            pnlTotalCard.Controls.Add(lblTotalSub);
            pnlTotalCard.Controls.Add(lblTotalLabel);

            // Espaciador
            Panel spDesc = new Panel { Dock = DockStyle.Top, Height = 8, BackColor = Color.Transparent };

            // 1.1 TARJETA DESCUENTO
            RoundedPanel pnlDescuentoCard = new RoundedPanel
            {
                Dock = DockStyle.Top,
                Height = 52,
                BackColor = Color.FromArgb(24, 32, 47),
                Radius = 10,
                Padding = new Padding(12, 8, 12, 8)
            };

            Label lblDescTitulo = new Label
            {
                Text = "🏷️ Descuento:",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = UITheme.AccentColor,
                Location = new Point(12, 14),
                AutoSize = true
            };

            txtDescuentoValor = new TextBox
            {
                Location = new Point(115, 11),
                Width = 70,
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                Text = "0",
                TextAlign = HorizontalAlignment.Right
            };
            UITheme.StyleTextBox(txtDescuentoValor);

            cboTipoDescuento = new ComboBox
            {
                Location = new Point(190, 11),
                Width = 50,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            cboTipoDescuento.Items.AddRange(new object[] { "%", "$" });
            cboTipoDescuento.SelectedIndex = 0;
            UITheme.StyleComboBox(cboTipoDescuento);

            RoundedButton btnAplicarDesc = new RoundedButton
            {
                Text = "Aplicar",
                Location = new Point(245, 10),
                Size = new Size(68, 28),
                Radius = 5,
                ButtonColor = UITheme.PrimaryColor,
                HoverColor = UITheme.LightenColor(UITheme.PrimaryColor, 20),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            };
            btnAplicarDesc.Click += (s, e) =>
            {
                decimal v = ParseDecimal(txtDescuentoValor.Text);
                bool esPorc = cboTipoDescuento.SelectedIndex == 0;
                AplicarDescuento(v, esPorc);
            };

            txtDescuentoValor.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    btnAplicarDesc.PerformClick();
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                }
            };

            // Botones rápidos de descuento
            FlowLayoutPanel pnlDescRapido = new FlowLayoutPanel
            {
                Location = new Point(320, 8),
                Size = new Size(345, 34),
                BackColor = Color.Transparent
            };

            int[] porcentajesDesc = new int[] { 0, 5, 10, 15, 20 };
            foreach (int p in porcentajesDesc)
            {
                int val = p;
                Button btnP = new Button
                {
                    Text = val == 0 ? "0%" : val + "%",
                    Width = 46,
                    Height = 28,
                    Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                    Cursor = Cursors.Hand
                };
                UITheme.StyleButton(btnP, val == 0 ? Color.FromArgb(75, 85, 99) : Color.FromArgb(45, 55, 72));
                btnP.Click += (s, e) =>
                {
                    txtDescuentoValor.Text = val.ToString();
                    cboTipoDescuento.SelectedIndex = 0;
                    AplicarDescuento(val, true);
                };
                pnlDescRapido.Controls.Add(btnP);
            }

            pnlDescuentoCard.Controls.Add(lblDescTitulo);
            pnlDescuentoCard.Controls.Add(txtDescuentoValor);
            pnlDescuentoCard.Controls.Add(cboTipoDescuento);
            pnlDescuentoCard.Controls.Add(btnAplicarDesc);
            pnlDescuentoCard.Controls.Add(pnlDescRapido);

            // Espaciador
            Panel sp1 = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = Color.Transparent, Visible = !DatabaseHelper.EsModoControlInterno() };

            bool modoControlInterno = DatabaseHelper.EsModoControlInterno();

            // 2. SELECCIÓN DE DOCUMENTO TRIBUTARIO (DTE)
            RoundedPanel pnlDTE = new RoundedPanel
            {
                Dock = DockStyle.Top,
                Height = 55,
                BackColor = UITheme.PanelBackground,
                Radius = 10,
                Padding = new Padding(15, 10, 15, 10),
                Visible = !modoControlInterno
            };

            Label lblTipoDoc = new Label
            {
                Text = "DOCUMENTO:",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(15, 17),
                AutoSize = true
            };

            rbBoleta = new RadioButton
            {
                Text = "📄 Boleta Electrónica",
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                ForeColor = UITheme.TextPrimary,
                Location = new Point(135, 14),
                AutoSize = true,
                Checked = true
            };
            rbBoleta.CheckedChanged += (s, e) => ActualizarVisibilidadDTE();

            rbFactura = new RadioButton
            {
                Text = "🏢 Factura Electrónica (R.U.T.)",
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                ForeColor = UITheme.TextPrimary,
                Location = new Point(320, 14),
                AutoSize = true
            };
            rbFactura.CheckedChanged += (s, e) => ActualizarVisibilidadDTE();

            pnlDTE.Controls.Add(lblTipoDoc);
            pnlDTE.Controls.Add(rbBoleta);
            pnlDTE.Controls.Add(rbFactura);

            // 3. PANEL DATOS DE FACTURA (DESPLEGABLE)
            pnlFactura = new Panel
            {
                Dock = DockStyle.Top,
                Height = 195,
                BackColor = Color.FromArgb(24, 32, 47),
                Padding = new Padding(15, 10, 15, 10),
                Visible = false
            };

            Label lblTituloFac = new Label
            {
                Text = "DATOS DE LA EMPRESA / CLIENTE RECEPTOR (FACTURA)",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                ForeColor = UITheme.AccentColor,
                Location = new Point(15, 8),
                AutoSize = true
            };
            pnlFactura.Controls.Add(lblTituloFac);

            // Fila 1: RUT + Estado + Botón Buscar
            Label lblRut = new Label { Text = "R.U.T. Empresa:", ForeColor = UITheme.TextSecondary, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), Location = new Point(15, 32), AutoSize = true };
            txtRutCliente = new TextBox { Location = new Point(15, 52), Width = 150, Font = new Font("Segoe UI", 10) };
            UITheme.StyleTextBox(txtRutCliente);
            txtRutCliente.TextChanged += TxtRutCliente_TextChanged;
            txtRutCliente.Leave += TxtRutCliente_Leave;

            lblRutEstado = new Label { Text = "", Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), Location = new Point(172, 56), AutoSize = true };

            btnBuscarCliente = new RoundedButton
            {
                Text = "Buscar Cliente",
                IconText = "🔍",
                ButtonColor = UITheme.PrimaryColor,
                HoverColor = UITheme.LightenColor(UITheme.PrimaryColor, 20),
                Location = new Point(280, 50),
                Size = new Size(130, 30),
                Radius = 6,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            };
            btnBuscarCliente.Click += BtnBuscarCliente_Click;

            // Fila 1 Derecha: Giro
            Label lblGiro = new Label { Text = "Giro Comercial:", ForeColor = UITheme.TextSecondary, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), Location = new Point(430, 32), AutoSize = true };
            txtGiroCliente = new TextBox { Location = new Point(430, 52), Width = 230, Font = new Font("Segoe UI", 10) };
            UITheme.StyleTextBox(txtGiroCliente);

            // Fila 2: Razón Social
            Label lblRazon = new Label { Text = "Razón Social:", ForeColor = UITheme.TextSecondary, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), Location = new Point(15, 88), AutoSize = true };
            txtRazonSocial = new TextBox { Location = new Point(15, 108), Width = 395, Font = new Font("Segoe UI", 10) };
            UITheme.StyleTextBox(txtRazonSocial);

            // Fila 2 Derecha: Comuna
            Label lblComuna = new Label { Text = "Comuna / Ciudad:", ForeColor = UITheme.TextSecondary, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), Location = new Point(430, 88), AutoSize = true };
            txtComunaCliente = new TextBox { Location = new Point(430, 108), Width = 230, Font = new Font("Segoe UI", 10) };
            UITheme.StyleTextBox(txtComunaCliente);

            // Fila 3: Dirección
            Label lblDir = new Label { Text = "Dirección Comercial:", ForeColor = UITheme.TextSecondary, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), Location = new Point(15, 142), AutoSize = true };
            txtDireccionCliente = new TextBox { Location = new Point(15, 162), Width = 645, Font = new Font("Segoe UI", 10) };
            UITheme.StyleTextBox(txtDireccionCliente);

            pnlFactura.Controls.Add(lblRut);
            pnlFactura.Controls.Add(txtRutCliente);
            pnlFactura.Controls.Add(lblRutEstado);
            pnlFactura.Controls.Add(btnBuscarCliente);
            pnlFactura.Controls.Add(lblGiro);
            pnlFactura.Controls.Add(txtGiroCliente);
            pnlFactura.Controls.Add(lblRazon);
            pnlFactura.Controls.Add(txtRazonSocial);
            pnlFactura.Controls.Add(lblComuna);
            pnlFactura.Controls.Add(txtComunaCliente);
            pnlFactura.Controls.Add(lblDir);
            pnlFactura.Controls.Add(txtDireccionCliente);

            // Espaciador
            Panel sp2 = new Panel { Dock = DockStyle.Top, Height = 12, BackColor = Color.Transparent };

            // 4. SELECTOR DE MÉTODO DE PAGO
            RoundedPanel pnlMetodo = new RoundedPanel
            {
                Dock = DockStyle.Top,
                Height = 65,
                BackColor = UITheme.PanelBackground,
                Radius = 10,
                Padding = new Padding(15, 10, 15, 10)
            };

            Label lblMetodo = new Label
            {
                Text = "MÉTODO DE PAGO:",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(15, 20),
                AutoSize = true
            };

            cboMetodoPago = new ComboBox
            {
                Location = new Point(160, 16),
                Width = 260,
                Height = 32,
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(55, 65, 81),
                ForeColor = UITheme.TextPrimary,
                FlatStyle = FlatStyle.Flat
            };
            cboMetodoPago.Items.AddRange(new string[] { "Efectivo", "Tarjeta", "Transferencia", "Pago Mixto (Dividido)" });
            cboMetodoPago.SelectedIndex = 0;
            cboMetodoPago.SelectedIndexChanged += CboMetodoPago_SelectedIndexChanged;

            pnlMetodo.Controls.Add(lblMetodo);
            pnlMetodo.Controls.Add(cboMetodoPago);

            // Espaciador
            Panel sp3 = new Panel { Dock = DockStyle.Top, Height = 12, BackColor = Color.Transparent };

            // 5. PANEL PAGO SIMPLE (Efectivo / Tarjeta / Transferencia)
            pnlPagoSimple = new Panel
            {
                Dock = DockStyle.Top,
                Height = 175,
                BackColor = UITheme.PanelBackground,
                Padding = new Padding(15, 10, 15, 10)
            };

            lblRecibido = new Label
            {
                Text = "MONTO RECIBIDO EN EFECTIVO:",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(15, 10),
                AutoSize = true
            };

            txtRecibido = new TextBox
            {
                Location = new Point(15, 32),
                Width = 260,
                Height = 40,
                Font = new Font("Segoe UI", 18, FontStyle.Bold)
            };
            UITheme.StyleTextBox(txtRecibido);
            txtRecibido.TextChanged += TxtRecibido_TextChanged;
            txtRecibido.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) BtnPagar_Click(s, e); };

            lblCambioSimple = new Label
            {
                Text = "VUELTO: $0",
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                ForeColor = UITheme.SuccessColor,
                Location = new Point(300, 38),
                AutoSize = true
            };

            // Billetes rápidos
            pnlBilletesRapidos = new FlowLayoutPanel
            {
                Location = new Point(15, 82),
                Size = new Size(650, 40),
                BackColor = Color.Transparent
            };

            AgregarBotonBillete("Exacto", total);
            AgregarBotonBillete("$1.000", 1000);
            AgregarBotonBillete("$2.000", 2000);
            AgregarBotonBillete("$5.000", 5000);
            AgregarBotonBillete("$10.000", 10000);
            AgregarBotonBillete("$20.000", 20000);

            // Campo para Voucher o Código de Transacción
            lblReferencia = new Label
            {
                Text = "NÚMERO DE VOUCHER / OPERACIÓN:",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(15, 126),
                AutoSize = true,
                Visible = false
            };

            txtReferencia = new TextBox
            {
                Location = new Point(15, 144),
                Width = 260,
                Font = new Font("Segoe UI", 11),
                Visible = false
            };
            UITheme.StyleTextBox(txtReferencia);

            btnTransbankSimple = new RoundedButton
            {
                Text = "💳 Cobrar en POS Transbank",
                Location = new Point(285, 140),
                Size = new Size(220, 36),
                ButtonColor = Color.FromArgb(59, 130, 246),
                HoverColor = Color.FromArgb(96, 165, 250),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Radius = 6,
                Visible = false
            };
            btnTransbankSimple.Click += (s, e) => EjecutarCobroTransbank(total, (op, aut) =>
            {
                txtReferencia.Text = op;
                btnPagar.Focus();
            });

            pnlPagoSimple.Controls.Add(lblRecibido);
            pnlPagoSimple.Controls.Add(txtRecibido);
            pnlPagoSimple.Controls.Add(lblCambioSimple);
            pnlPagoSimple.Controls.Add(pnlBilletesRapidos);
            pnlPagoSimple.Controls.Add(lblReferencia);
            pnlPagoSimple.Controls.Add(txtReferencia);
            pnlPagoSimple.Controls.Add(btnTransbankSimple);

            // 6. PANEL PAGO MIXTO (DIVIDIDO)
            pnlPagoMixto = new Panel
            {
                Dock = DockStyle.Top,
                Height = 220,
                BackColor = UITheme.PanelBackground,
                Padding = new Padding(15, 10, 15, 10),
                Visible = false
            };

            // Fila Efectivo Mixto
            Label lblMEf = new Label { Text = "💵 Efectivo a Cobrar:", ForeColor = UITheme.TextSecondary, Font = new Font("Segoe UI", 9, FontStyle.Bold), Location = new Point(15, 14), AutoSize = true };
            txtMixtoEfectivo = new TextBox { Location = new Point(150, 10), Width = 120, Font = new Font("Segoe UI", 11, FontStyle.Bold) };
            UITheme.StyleTextBox(txtMixtoEfectivo);
            txtMixtoEfectivo.TextChanged += (s, e) => RecalcularPagoMixto();

            Label lblMRec = new Label { Text = "Paga con:", ForeColor = UITheme.TextSecondary, Font = new Font("Segoe UI", 8.5f), Location = new Point(285, 15), AutoSize = true };
            txtMixtoRecibido = new TextBox { Location = new Point(345, 10), Width = 100, Font = new Font("Segoe UI", 11) };
            UITheme.StyleTextBox(txtMixtoRecibido);
            txtMixtoRecibido.TextChanged += (s, e) => RecalcularPagoMixto();

            lblMixtoCambio = new Label { Text = "Vuelto: $0", ForeColor = UITheme.SuccessColor, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), Location = new Point(460, 14), AutoSize = true };

            RoundedButton btnRestoEfectivo = CrearBotonAutoResto("+ Restante a Efectivo", () =>
            {
                decimal tarjeta = ParseDecimal(txtMixtoTarjeta.Text);
                decimal trans = ParseDecimal(txtMixtoTransferencia.Text);
                decimal falta = Math.Max(0, total - (tarjeta + trans));
                txtMixtoEfectivo.Text = falta.ToString("N0");
                txtMixtoRecibido.Text = falta.ToString("N0");
            });
            btnRestoEfectivo.Location = new Point(560, 8);
            pnlPagoMixto.Controls.Add(btnRestoEfectivo);

            // Fila Tarjeta Mixto
            Label lblMTar = new Label { Text = "💳 Tarjeta a Cobrar:", ForeColor = UITheme.TextSecondary, Font = new Font("Segoe UI", 9, FontStyle.Bold), Location = new Point(15, 52), AutoSize = true };
            txtMixtoTarjeta = new TextBox { Location = new Point(150, 48), Width = 120, Font = new Font("Segoe UI", 11, FontStyle.Bold) };
            UITheme.StyleTextBox(txtMixtoTarjeta);
            txtMixtoTarjeta.TextChanged += (s, e) => RecalcularPagoMixto();

            Label lblMVouch = new Label { Text = "N° Voucher:", ForeColor = UITheme.TextSecondary, Font = new Font("Segoe UI", 8.5f), Location = new Point(285, 53), AutoSize = true };
            txtMixtoVoucher = new TextBox { Location = new Point(355, 48), Width = 110, Font = new Font("Segoe UI", 10) };
            UITheme.StyleTextBox(txtMixtoVoucher);

            btnTransbankMixto = new RoundedButton
            {
                Text = "💳 POS",
                Location = new Point(472, 46),
                Size = new Size(80, 28),
                ButtonColor = Color.FromArgb(59, 130, 246),
                HoverColor = Color.FromArgb(96, 165, 250),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Radius = 6
            };
            btnTransbankMixto.Click += (s, e) =>
            {
                decimal mTar = ParseDecimal(txtMixtoTarjeta.Text);
                if (mTar <= 0)
                {
                    MessageBox.Show("Ingrese primero el monto a cobrar con tarjeta.", "Monto requerido", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtMixtoTarjeta.Focus();
                    return;
                }
                EjecutarCobroTransbank(mTar, (op, aut) =>
                {
                    txtMixtoVoucher.Text = op;
                    RecalcularPagoMixto();
                });
            };
            pnlPagoMixto.Controls.Add(btnTransbankMixto);

            RoundedButton btnRestoTarjeta = CrearBotonAutoResto("+ Restante a Tarjeta", () =>
            {
                decimal ef = ParseDecimal(txtMixtoEfectivo.Text);
                decimal trans = ParseDecimal(txtMixtoTransferencia.Text);
                decimal falta = Math.Max(0, total - (ef + trans));
                txtMixtoTarjeta.Text = falta.ToString("N0");
            });
            btnRestoTarjeta.Location = new Point(560, 46);
            pnlPagoMixto.Controls.Add(btnRestoTarjeta);

            // Fila Transferencia Mixto
            Label lblMTrans = new Label { Text = "📱 Transf. a Cobrar:", ForeColor = UITheme.TextSecondary, Font = new Font("Segoe UI", 9, FontStyle.Bold), Location = new Point(15, 90), AutoSize = true };
            txtMixtoTransferencia = new TextBox { Location = new Point(150, 86), Width = 120, Font = new Font("Segoe UI", 11, FontStyle.Bold) };
            UITheme.StyleTextBox(txtMixtoTransferencia);
            txtMixtoTransferencia.TextChanged += (s, e) => RecalcularPagoMixto();

            Label lblMComp = new Label { Text = "N° Comprobante:", ForeColor = UITheme.TextSecondary, Font = new Font("Segoe UI", 8.5f), Location = new Point(285, 91), AutoSize = true };
            txtMixtoComprobante = new TextBox { Location = new Point(390, 86), Width = 150, Font = new Font("Segoe UI", 10) };
            UITheme.StyleTextBox(txtMixtoComprobante);

            RoundedButton btnRestoTrans = CrearBotonAutoResto("+ Restante a Transf.", () =>
            {
                decimal ef = ParseDecimal(txtMixtoEfectivo.Text);
                decimal tarjeta = ParseDecimal(txtMixtoTarjeta.Text);
                decimal falta = Math.Max(0, total - (ef + tarjeta));
                txtMixtoTransferencia.Text = falta.ToString("N0");
            });
            btnRestoTrans.Location = new Point(560, 84);
            pnlPagoMixto.Controls.Add(btnRestoTrans);

            // Resumen de Cobertura
            Panel pnlResumenCuadratura = new Panel
            {
                Location = new Point(15, 130),
                Size = new Size(650, 75),
                BackColor = Color.FromArgb(17, 24, 39),
                BorderStyle = BorderStyle.FixedSingle
            };

            lblMixtoResumen = new Label
            {
                Text = "Total Venta: $0  |  Cubierto: $0",
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                ForeColor = UITheme.TextPrimary,
                Location = new Point(15, 10),
                AutoSize = true
            };

            lblMixtoPendiente = new Label
            {
                Text = "Faltante por cubrir: $0",
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                ForeColor = UITheme.DangerColor,
                Location = new Point(15, 38),
                AutoSize = true
            };

            pnlResumenCuadratura.Controls.Add(lblMixtoResumen);
            pnlResumenCuadratura.Controls.Add(lblMixtoPendiente);

            pnlPagoMixto.Controls.Add(lblMEf);
            pnlPagoMixto.Controls.Add(txtMixtoEfectivo);
            pnlPagoMixto.Controls.Add(lblMRec);
            pnlPagoMixto.Controls.Add(txtMixtoRecibido);
            pnlPagoMixto.Controls.Add(lblMixtoCambio);
            pnlPagoMixto.Controls.Add(lblMTar);
            pnlPagoMixto.Controls.Add(txtMixtoTarjeta);
            pnlPagoMixto.Controls.Add(lblMVouch);
            pnlPagoMixto.Controls.Add(txtMixtoVoucher);
            pnlPagoMixto.Controls.Add(lblMTrans);
            pnlPagoMixto.Controls.Add(txtMixtoTransferencia);
            pnlPagoMixto.Controls.Add(lblMComp);
            pnlPagoMixto.Controls.Add(txtMixtoComprobante);
            pnlPagoMixto.Controls.Add(pnlResumenCuadratura);

            // 7. BOTONES INFERIORES
            Panel pnlBotones = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 65,
                BackColor = Color.FromArgb(17, 24, 39),
                Padding = new Padding(15, 8, 15, 8)
            };

            btnPagar = new RoundedButton
            {
                Text = "CONFIRMAR PAGO Y EMITIR",
                IconText = "✔",
                ButtonColor = UITheme.SuccessColor,
                HoverColor = UITheme.LightenColor(UITheme.SuccessColor, 20),
                PressColor = UITheme.DarkenColor(UITheme.SuccessColor, 15),
                Size = new Size(290, 48),
                Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
                Radius = 8
            };
            btnPagar.Click += BtnPagar_Click;

            btnCancelar = new RoundedButton
            {
                Text = "CANCELAR",
                IconText = "✕",
                ButtonColor = UITheme.DangerColor,
                HoverColor = UITheme.LightenColor(UITheme.DangerColor, 20),
                PressColor = UITheme.DarkenColor(UITheme.DangerColor, 15),
                Size = new Size(150, 48),
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                Radius = 8,
                DialogResult = DialogResult.Cancel
            };
            btnCancelar.Click += (s, e) => this.Close();

            pnlBotones.Resize += (s, e) =>
            {
                int gap = 16;
                int startX = (pnlBotones.ClientSize.Width - (btnPagar.Width + gap + btnCancelar.Width)) / 2;
                if (startX < 0) startX = 0;
                int by = (pnlBotones.ClientSize.Height - btnPagar.Height) / 2;
                btnPagar.Location = new Point(startX, by);
                btnCancelar.Location = new Point(startX + btnPagar.Width + gap, by);
            };

            pnlBotones.Controls.Add(btnPagar);
            pnlBotones.Controls.Add(btnCancelar);

            // AGREGAR AL SCROLL (orden inverso para Dock.Top)
            pnlScroll.Controls.Add(pnlPagoMixto);
            pnlScroll.Controls.Add(pnlPagoSimple);
            pnlScroll.Controls.Add(sp3);
            pnlScroll.Controls.Add(pnlMetodo);
            pnlScroll.Controls.Add(sp2);
            pnlScroll.Controls.Add(pnlFactura);
            pnlScroll.Controls.Add(pnlDTE);
            pnlScroll.Controls.Add(sp1);
            pnlScroll.Controls.Add(pnlDescuentoCard);
            pnlScroll.Controls.Add(spDesc);
            pnlScroll.Controls.Add(pnlTotalCard);

            this.Controls.Add(pnlScroll);
            this.Controls.Add(pnlBotones);
            this.Controls.Add(header);

            this.AcceptButton = btnPagar;
            this.CancelButton = btnCancelar;

            CboMetodoPago_SelectedIndexChanged(null, null);
        }

        private void AplicarDescuento(decimal valor, bool esPorcentaje)
        {
            decimal nuevoDescuento = 0;
            if (esPorcentaje)
            {
                if (valor < 0) valor = 0;
                if (valor > 100) valor = 100;
                nuevoDescuento = Math.Round(subtotalOriginal * (valor / 100m), 0);
            }
            else
            {
                nuevoDescuento = valor;
            }

            if (nuevoDescuento < 0) nuevoDescuento = 0;
            if (nuevoDescuento > subtotalOriginal) nuevoDescuento = subtotalOriginal;

            // Regla de Supervisor: si está activa la autorización de descuentos manuales (o si supera 10%)
            decimal porcEfectivo = subtotalOriginal > 0 ? (nuevoDescuento / subtotalOriginal) * 100m : 0;
            bool exigirSiempreDesc = DatabaseHelper.GetConfigBool("Seguridad_AuthDescuentoManual", true);
            if (((exigirSiempreDesc && nuevoDescuento > 0) || porcEfectivo > 10.01m) && supervisorQueAutorizoDescuento == null)
            {
                var sup = AutorizacionSupervisorModal.Solicitar(
                    string.Format("Descuento manual del {0:N1}% (${1:N0})", porcEfectivo, nuevoDescuento), this);

                if (sup == null)
                {
                    MessageBox.Show("Los descuentos manuales requieren autorización de un Supervisor.", "Autorización Requerida", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtDescuentoValor.Text = "0";
                    cboTipoDescuento.SelectedIndex = 0;
                    return;
                }
                supervisorQueAutorizoDescuento = sup;
            }

            descuentoMonto = nuevoDescuento;
            total = Math.Max(0, subtotalOriginal - descuentoMonto);

            lblTotal.Text = string.Format("{0:C}", total);
            if (descuentoMonto > 0)
            {
                lblTotalSub.Text = string.Format("Subtotal: {0:C}  |  Descuento: -{1:C}", subtotalOriginal, descuentoMonto);
                lblTotalSub.Visible = true;
            }
            else
            {
                lblTotalSub.Visible = false;
            }

            ActualizarValoresCobroTrasDescuento();
        }

        private void ActualizarValoresCobroTrasDescuento()
        {
            if (pnlBilletesRapidos != null)
            {
                pnlBilletesRapidos.Controls.Clear();
                AgregarBotonBillete("Exacto", total);
                AgregarBotonBillete("$1.000", 1000);
                AgregarBotonBillete("$2.000", 2000);
                AgregarBotonBillete("$5.000", 5000);
                AgregarBotonBillete("$10.000", 10000);
                AgregarBotonBillete("$20.000", 20000);
            }

            string metodo = cboMetodoPago.SelectedItem != null ? cboMetodoPago.SelectedItem.ToString() : "Efectivo";
            if (metodo == "Tarjeta" || metodo == "Transferencia")
            {
                txtRecibido.Text = total.ToString("N0");
            }
            else if (metodo == "Efectivo")
            {
                TxtRecibido_TextChanged(this, EventArgs.Empty);
            }
            else if (metodo == "Pago Mixto (Dividido)")
            {
                RecalcularPagoMixto();
            }
        }

        private RoundedButton CrearBotonAutoResto(string texto, Action accion)
        {
            RoundedButton btn = new RoundedButton
            {
                Text = texto,
                ButtonColor = Color.FromArgb(55, 65, 81),
                HoverColor = Color.FromArgb(75, 85, 99),
                Size = new Size(135, 28),
                Radius = 6,
                Font = new Font("Segoe UI", 7.5f, FontStyle.Bold)
            };
            btn.Click += (s, e) => accion();
            return btn;
        }

        private void AgregarBotonBillete(string texto, decimal monto)
        {
            Button btn = new Button
            {
                Text = texto,
                Size = new Size(85, 32),
                BackColor = Color.FromArgb(45, 55, 72),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderColor = Color.FromArgb(75, 85, 99);
            btn.Click += (s, e) =>
            {
                if (texto == "Exacto")
                {
                    txtRecibido.Text = total.ToString("N0");
                }
                else
                {
                    decimal actual = ParseDecimal(txtRecibido.Text);
                    txtRecibido.Text = (actual + monto).ToString("N0");
                }
                txtRecibido.Focus();
                txtRecibido.SelectionStart = txtRecibido.Text.Length;
            };
            pnlBilletesRapidos.Controls.Add(btn);
        }

        private void ActualizarVisibilidadDTE()
        {
            bool modoControlInterno = DatabaseHelper.EsModoControlInterno();
            pnlFactura.Visible = !modoControlInterno && rbFactura.Checked;
            if (!modoControlInterno && rbFactura.Checked)
            {
                txtRutCliente.Focus();
            }
        }

        private void TxtRutCliente_TextChanged(object sender, EventArgs e)
        {
            string rutRaw = txtRutCliente.Text;
            if (string.IsNullOrWhiteSpace(rutRaw))
            {
                lblRutEstado.Text = "";
                return;
            }

            if (RutHelper.Validar(rutRaw))
            {
                lblRutEstado.Text = "✔ RUT Válido";
                lblRutEstado.ForeColor = UITheme.SuccessColor;
            }
            else
            {
                lblRutEstado.Text = "✘ RUT Inválido";
                lblRutEstado.ForeColor = UITheme.DangerColor;
            }
        }

        private void TxtRutCliente_Leave(object sender, EventArgs e)
        {
            string rutRaw = txtRutCliente.Text.Trim();
            if (string.IsNullOrWhiteSpace(rutRaw)) return;

            if (RutHelper.Validar(rutRaw))
            {
                txtRutCliente.Text = RutHelper.Formatear(rutRaw);
                Cliente c = ClienteService.BuscarPorRut(rutRaw);
                if (c != null)
                {
                    txtRazonSocial.Text = c.RazonSocial;
                    txtGiroCliente.Text = c.Giro;
                    txtDireccionCliente.Text = c.Direccion;
                    txtComunaCliente.Text = c.Comuna;
                }
            }
        }

        private void BtnBuscarCliente_Click(object sender, EventArgs e)
        {
            using (var modal = new BuscarClienteModal())
            {
                if (modal.ShowDialog(this) == DialogResult.OK && modal.ClienteSeleccionado != null)
                {
                    var c = modal.ClienteSeleccionado;
                    txtRutCliente.Text = c.RUT;
                    txtRazonSocial.Text = c.RazonSocial;
                    txtGiroCliente.Text = c.Giro;
                    txtDireccionCliente.Text = c.Direccion;
                    txtComunaCliente.Text = c.Comuna;
                    lblRutEstado.Text = "✔ RUT Válido";
                    lblRutEstado.ForeColor = UITheme.SuccessColor;
                }
            }
        }

        private void CboMetodoPago_SelectedIndexChanged(object sender, EventArgs e)
        {
            string metodo = cboMetodoPago.SelectedItem != null ? cboMetodoPago.SelectedItem.ToString() : "Efectivo";
            bool esMixto = metodo == "Pago Mixto (Dividido)";
            bool esEfectivo = metodo == "Efectivo";
            bool esTarjeta = metodo == "Tarjeta";
            bool esTransferencia = metodo == "Transferencia";

            pnlPagoSimple.Visible = !esMixto;
            pnlPagoMixto.Visible = esMixto;

            if (!esMixto)
            {
                pnlBilletesRapidos.Visible = esEfectivo;
                lblCambioSimple.Visible = esEfectivo;

                if (esEfectivo)
                {
                    lblRecibido.Text = "MONTO RECIBIDO EN EFECTIVO:";
                    txtRecibido.Enabled = true;
                    txtRecibido.Clear();
                    lblReferencia.Visible = false;
                    txtReferencia.Visible = false;
                }
                else if (esTarjeta)
                {
                    lblRecibido.Text = "MONTO A COBRAR EN TARJETA:";
                    txtRecibido.Text = total.ToString("N0");
                    txtRecibido.Enabled = false;
                    lblReferencia.Text = "NÚMERO DE VOUCHER / CÓDIGO TRANSBANK:";
                    lblReferencia.Visible = true;
                    txtReferencia.Visible = true;
                    txtReferencia.Clear();
                    txtReferencia.Focus();
                }
                else if (esTransferencia)
                {
                    lblRecibido.Text = "MONTO A TRANSFERIR:";
                    txtRecibido.Text = total.ToString("N0");
                    txtRecibido.Enabled = false;
                    lblReferencia.Text = "NÚMERO DE COMPROBANTE / TRANSACCIÓN:";
                    lblReferencia.Visible = true;
                    txtReferencia.Visible = true;
                    txtReferencia.Clear();
                    txtReferencia.Focus();
                }

                if (btnTransbankSimple != null)
                {
                    btnTransbankSimple.Visible = esTarjeta && TransbankPosService.EstaHabilitado();
                }
            }
            else
            {
                // Iniciar valores de pago mixto por defecto
                txtMixtoEfectivo.Text = "0";
                txtMixtoRecibido.Text = "0";
                txtMixtoTarjeta.Text = "0";
                txtMixtoVoucher.Clear();
                txtMixtoTransferencia.Text = "0";
                txtMixtoComprobante.Clear();
                RecalcularPagoMixto();

                if (btnTransbankMixto != null)
                {
                    btnTransbankMixto.Visible = TransbankPosService.EstaHabilitado();
                }
            }
        }

        private void EjecutarCobroTransbank(decimal montoACobrar, Action<string, string> alAprobar)
        {
            int ticket = idPedido.HasValue ? idPedido.Value : new Random().Next(1000, 99999);
            using (var modal = new TransbankCobroModal(montoACobrar, ticket))
            {
                if (modal.ShowDialog(this) == DialogResult.OK && modal.Resultado != null && modal.Resultado.Exitosa)
                {
                    alAprobar(modal.Resultado.NumeroOperacion, modal.Resultado.CodigoAutorizacion);
                }
            }
        }

        private void TxtRecibido_TextChanged(object sender, EventArgs e)
        {
            string metodo = cboMetodoPago.SelectedItem != null ? cboMetodoPago.SelectedItem.ToString() : "Efectivo";
            if (metodo != "Efectivo") return;

            decimal recibido = ParseDecimal(txtRecibido.Text);
            if (recibido >= total)
            {
                decimal cambio = recibido - total;
                lblCambioSimple.Text = string.Format("VUELTO: {0:C}", cambio);
                lblCambioSimple.ForeColor = UITheme.SuccessColor;
            }
            else
            {
                decimal falta = total - recibido;
                lblCambioSimple.Text = string.Format("FALTAN: {0:C}", falta);
                lblCambioSimple.ForeColor = UITheme.DangerColor;
            }
        }

        private void RecalcularPagoMixto()
        {
            decimal efCobrar = ParseDecimal(txtMixtoEfectivo.Text);
            decimal efRecibido = ParseDecimal(txtMixtoRecibido.Text);
            decimal tarjeta = ParseDecimal(txtMixtoTarjeta.Text);
            decimal trans = ParseDecimal(txtMixtoTransferencia.Text);

            decimal cubierto = efCobrar + tarjeta + trans;
            decimal diferencia = total - cubierto;

            lblMixtoResumen.Text = string.Format("Total Venta: {0:C}  |  Total Cubierto: {1:C}", total, cubierto);

            if (diferencia == 0)
            {
                lblMixtoPendiente.Text = "✔ TOTAL CUBIERTO AL 100%";
                lblMixtoPendiente.ForeColor = UITheme.SuccessColor;
            }
            else if (diferencia > 0)
            {
                lblMixtoPendiente.Text = string.Format("⚠ Faltante por cubrir: {0:C}", diferencia);
                lblMixtoPendiente.ForeColor = UITheme.DangerColor;
            }
            else
            {
                lblMixtoPendiente.Text = string.Format("⚠ Sobran {0:C} en la asignación", Math.Abs(diferencia));
                lblMixtoPendiente.ForeColor = Color.FromArgb(234, 179, 8); // Amarillo
            }

            // Vuelto en efectivo
            if (efCobrar > 0 && efRecibido >= efCobrar)
            {
                lblMixtoCambio.Text = string.Format("Vuelto: {0:C}", efRecibido - efCobrar);
                lblMixtoCambio.ForeColor = UITheme.SuccessColor;
            }
            else if (efCobrar > 0 && efRecibido < efCobrar)
            {
                lblMixtoCambio.Text = string.Format("Falta Ef.: {0:C}", efCobrar - efRecibido);
                lblMixtoCambio.ForeColor = UITheme.DangerColor;
            }
            else
            {
                lblMixtoCambio.Text = "Vuelto: $0";
                lblMixtoCambio.ForeColor = UITheme.SuccessColor;
            }
        }

        private void BtnPagar_Click(object sender, EventArgs e)
        {
            string metodo = cboMetodoPago.SelectedItem != null ? cboMetodoPago.SelectedItem.ToString() : "Efectivo";
            bool modoControlInterno = DatabaseHelper.EsModoControlInterno();
            string tipoDocumento = modoControlInterno ? "Comprobante Interno" : (rbFactura.Checked ? "Factura" : "Boleta");

            // 1. Validaciones de Factura
            Cliente clienteFactura = null;
            if (!modoControlInterno && tipoDocumento == "Factura")
            {
                string rut = txtRutCliente.Text.Trim();
                if (!RutHelper.Validar(rut))
                {
                    MessageBox.Show("Para emitir Factura Electrónica debe ingresar un R.U.T. válido de la empresa.", "RUT Inválido", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtRutCliente.Focus();
                    return;
                }

                if (string.IsNullOrWhiteSpace(txtRazonSocial.Text))
                {
                    MessageBox.Show("Debe ingresar la Razón Social de la empresa.", "Dato Requerido", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtRazonSocial.Focus();
                    return;
                }

                if (string.IsNullOrWhiteSpace(txtGiroCliente.Text))
                {
                    MessageBox.Show("Debe ingresar el Giro Comercial de la empresa.", "Dato Requerido", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtGiroCliente.Focus();
                    return;
                }

                if (string.IsNullOrWhiteSpace(txtDireccionCliente.Text))
                {
                    MessageBox.Show("Debe ingresar la Dirección Comercial de la empresa.", "Dato Requerido", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtDireccionCliente.Focus();
                    return;
                }

                clienteFactura = new Cliente
                {
                    RUT = RutHelper.Formatear(rut),
                    RazonSocial = txtRazonSocial.Text.Trim(),
                    Giro = txtGiroCliente.Text.Trim(),
                    Direccion = txtDireccionCliente.Text.Trim(),
                    Comuna = txtComunaCliente.Text.Trim()
                };
            }

            // 2. Validaciones según Método de Pago
            decimal montoRecibido = 0;
            string voucher = null;
            string comprobante = null;
            DetallePagoMixto pagoMixto = null;

            if (metodo == "Efectivo")
            {
                montoRecibido = ParseDecimal(txtRecibido.Text);
                if (montoRecibido < total)
                {
                    MessageBox.Show("El monto recibido en efectivo es insuficiente para cubrir el total de la venta.", "Monto Insuficiente", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtRecibido.Focus();
                    return;
                }
            }
            else if (metodo == "Tarjeta")
            {
                voucher = txtReferencia.Text.Trim();
                if (string.IsNullOrWhiteSpace(voucher))
                {
                    MessageBox.Show("Ingrese el número de voucher de la transacción con tarjeta.", "Voucher Requerido", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtReferencia.Focus();
                    return;
                }
                montoRecibido = total;
            }
            else if (metodo == "Transferencia")
            {
                comprobante = txtReferencia.Text.Trim();
                if (string.IsNullOrWhiteSpace(comprobante))
                {
                    MessageBox.Show("Ingrese el número de comprobante o autorización de la transferencia bancaria.", "Comprobante Requerido", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtReferencia.Focus();
                    return;
                }
                montoRecibido = total;
            }
            else if (metodo == "Pago Mixto (Dividido)")
            {
                decimal efCobrar = ParseDecimal(txtMixtoEfectivo.Text);
                decimal efRecibido = ParseDecimal(txtMixtoRecibido.Text);
                decimal tarCobrar = ParseDecimal(txtMixtoTarjeta.Text);
                decimal transCobrar = ParseDecimal(txtMixtoTransferencia.Text);

                decimal cubierto = efCobrar + tarCobrar + transCobrar;
                if (cubierto != total)
                {
                    MessageBox.Show(string.Format("La suma de los métodos de pago ({0:C}) debe ser exactamente igual al total a pagar ({1:C}).", cubierto, total), 
                        "Pago No Cuadrado", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (efCobrar > 0 && efRecibido < efCobrar)
                {
                    MessageBox.Show("El efectivo entregado por el cliente es menor al monto asignado a cobrar en efectivo.", "Efectivo Insuficiente", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtMixtoRecibido.Focus();
                    return;
                }

                if (tarCobrar > 0 && string.IsNullOrWhiteSpace(txtMixtoVoucher.Text))
                {
                    MessageBox.Show("Ingrese el número de voucher para el cobro con tarjeta.", "Voucher Requerido", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtMixtoVoucher.Focus();
                    return;
                }

                pagoMixto = new DetallePagoMixto
                {
                    MontoEfectivo = efCobrar,
                    EfectivoEntregado = efRecibido > 0 ? efRecibido : efCobrar,
                    MontoTarjeta = tarCobrar,
                    VoucherTarjeta = txtMixtoVoucher.Text.Trim(),
                    MontoTransferencia = transCobrar,
                    ComprobanteTransferencia = txtMixtoComprobante.Text.Trim()
                };

                montoRecibido = pagoMixto.TotalCubierto + pagoMixto.CambioEfectivo;
            }

            // 3. Verificar Turno de Caja Abierto
            var turno = CajaService.ObtenerTurnoActivo();
            if (turno == null)
            {
                DialogResult dr = MessageBox.Show(
                    "La caja se encuentra CERRADA.\n\nPara poder procesar ventas y registrar el dinero, debe realizar la Apertura de Caja ingresando el fondo inicial.\n\n¿Desea abrir la caja ahora?",
                    "Caja Cerrada",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning);

                if (dr == DialogResult.Yes)
                {
                    using (var fApertura = new AperturaCajaForm())
                    {
                        if (fApertura.ShowDialog(this) != DialogResult.OK)
                            return;
                        turno = CajaService.ObtenerTurnoActivo();
                    }
                }
                else
                {
                    return;
                }
            }

            // 4. Registrar la Venta
            try
            {
                int? idTurnoActual = turno != null ? (int?)turno.IdTurno : null;
                int idVenta = VentaService.RegistrarVenta(
                    items, 
                    metodo, 
                    montoRecibido, 
                    SesionActual.UsuarioActivo.IdUsuario, 
                    descuentoMonto, 
                    tasaIVA, 
                    voucher, 
                    idPedido, 
                    idTurnoActual,
                    tipoDocumento,
                    clienteFactura,
                    pagoMixto,
                    comprobante
                );

                // Auditoría de descuento si se aplicó
                if (descuentoMonto > 0)
                {
                    string infoDesc = string.Format("Venta #{0} con descuento de ${1:N0} (Subtotal: ${2:N0}, Cobrado: ${3:N0})",
                        idVenta, descuentoMonto, subtotalOriginal, total);
                    if (supervisorQueAutorizoDescuento != null)
                        infoDesc += string.Format(" | Autorizado por: {0}", supervisorQueAutorizoDescuento.NombreUsuario);
                    AuditoriaService.Registrar("Descuento Aplicado", "Ventas", infoDesc);
                }

                // 5. Apertura Automática de Gaveta de Dinero RJ11 (si el pago incluye efectivo)
                try
                {
                    bool huboEfectivo = (metodo == "Efectivo") ||
                                        (metodo == "Pago Mixto (Dividido)" && pagoMixto != null && pagoMixto.MontoEfectivo > 0);
                    string autoAbrir = DatabaseHelper.GetConfiguracion("Gaveta_AutoAbrir");
                    if (huboEfectivo && autoAbrir != "0")
                    {
                        TicketPrinterService.AbrirGaveta();
                    }
                }
                catch { /* No interrumpir el flujo si la gaveta o impresora no responden */ }

                // 6. Imprimir Ticket Térmico Oficial
                try
                {
                    decimal cambioFinal = 0;
                    if (metodo == "Efectivo") cambioFinal = montoRecibido - total;
                    else if (metodo == "Pago Mixto (Dividido)" && pagoMixto != null) cambioFinal = pagoMixto.CambioEfectivo;

                    ImprimirTicketOficial(idVenta, montoRecibido, cambioFinal, metodo, voucher, tipoDocumento, clienteFactura, pagoMixto);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Venta registrada pero hubo un error al imprimir el comprobante: " + ex.Message, "Error de Impresión", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }

                // 6. Mensaje de Éxito
                string msgExito = modoControlInterno
                    ? string.Format("¡Comprobante Interno Nº {0} Registrado con Éxito!", idVenta)
                    : string.Format("¡{0} Nº {1} Registrada con Éxito!", tipoDocumento.ToUpper(), idVenta);
                if (metodo == "Efectivo" && montoRecibido > total)
                {
                    msgExito += string.Format("\n\nCambio / Vuelto a entregar: {0:C}", montoRecibido - total);
                }
                else if (metodo == "Pago Mixto (Dividido)" && pagoMixto != null && pagoMixto.CambioEfectivo > 0)
                {
                    msgExito += string.Format("\n\nCambio / Vuelto de efectivo: {0:C}", pagoMixto.CambioEfectivo);
                }

                MessageBox.Show(msgExito, "Venta Exitosa", MessageBoxButtons.OK, MessageBoxIcon.Information);
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al registrar la venta: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ImprimirTicketOficial(int idVenta, decimal montoRecibido, decimal cambio, 
                                          string metodoPago, string voucher, string tipoDocumento, 
                                          Cliente cliente, DetallePagoMixto pagoMixto)
        {
            if (DatabaseHelper.EsModoControlInterno())
            {
                bool impDirecta = DatabaseHelper.GetConfiguracion("Impresora_Directa") == "1";
                bool impresoraValida = false;
                if (impDirecta)
                {
                    var ps = new PrinterSettings();
                    string nombreImp = DatabaseHelper.GetConfiguracion("Impresora_Nombre");
                    if (!string.IsNullOrWhiteSpace(nombreImp)) ps.PrinterName = nombreImp;
                    impresoraValida = ps.IsValid;
                }
                TicketPrinterService.ImprimirVenta(idVenta, false, !(impDirecta && impresoraValida), this);
                return;
            }

            PrintDocument pd = new PrintDocument();

            // Configurar impresora desde base de datos si existe
            string nombreImpresora = DatabaseHelper.GetConfiguracion("Impresora_Nombre");
            if (!string.IsNullOrWhiteSpace(nombreImpresora))
            {
                pd.PrinterSettings.PrinterName = nombreImpresora;
            }

            pd.PrintPage += (sender, e) =>
            {
                Graphics g = e.Graphics;
                Font fontSmall = new Font("Arial", 7);
                Font fontRegular = new Font("Arial", 8);
                Font fontBold = new Font("Arial", 8, FontStyle.Bold);
                Font fontHeader = new Font("Arial", 10, FontStyle.Bold);
                Font fontBox = new Font("Arial", 9.5f, FontStyle.Bold);

                int y = 10;
                int ancho = 280;
                int x = 5;

                StringFormat centro = new StringFormat { Alignment = StringAlignment.Center };
                StringFormat derecha = new StringFormat { Alignment = StringAlignment.Far };
                Pen pen = new Pen(Color.Black, 2);

                string nombreEmpresa = DatabaseHelper.GetConfiguracion("NombreEmpresa");
                string rutEmpresa = DatabaseHelper.GetConfiguracion("RUT");
                string direccionEmpresa = DatabaseHelper.GetConfiguracion("Direccion");
                string telefonoEmpresa = DatabaseHelper.GetConfiguracion("Telefono");
                string giroEmpresa = DatabaseHelper.GetConfiguracion("Giro");

                if (string.IsNullOrWhiteSpace(nombreEmpresa)) nombreEmpresa = "ZYNCPOS - URBANZYNC SPA";
                if (string.IsNullOrWhiteSpace(rutEmpresa)) rutEmpresa = "76.123.456-7";

                // RECUADRO TRIBUTARIO SII
                Rectangle rectBox = new Rectangle(x + 10, y, ancho - 20, 62);
                g.DrawRectangle(pen, rectBox);

                int yBox = y + 6;
                g.DrawString(string.Format("R.U.T.: {0}", rutEmpresa), fontBox, Brushes.Black, new RectangleF(x, yBox, ancho, 16), centro); yBox += 16;
                string tituloDoc = tipoDocumento == "Factura" ? "FACTURA ELECTRÓNICA" : "BOLETA ELECTRÓNICA";
                g.DrawString(tituloDoc, fontBox, Brushes.Black, new RectangleF(x, yBox, ancho, 16), centro); yBox += 16;
                g.DrawString(string.Format("Nº {0:D6}", idVenta), fontBox, Brushes.Black, new RectangleF(x, yBox, ancho, 16), centro);

                y += 70;
                g.DrawString("S.I.I. - SANTIAGO PONIENTE", fontBold, Brushes.Black, new RectangleF(x, y, ancho, 15), centro); y += 22;

                // DATOS DEL EMISOR
                g.DrawString(nombreEmpresa, fontHeader, Brushes.Black, x, y); y += 15;
                if (!string.IsNullOrWhiteSpace(giroEmpresa))
                {
                    g.DrawString(giroEmpresa, fontSmall, Brushes.Black, x, y); y += 13;
                }
                g.DrawString("Dirección: " + direccionEmpresa, fontSmall, Brushes.Black, new RectangleF(x, y, ancho, 24)); y += 22;
                if (!string.IsNullOrWhiteSpace(telefonoEmpresa))
                {
                    g.DrawString("Tel: " + telefonoEmpresa, fontSmall, Brushes.Black, x, y); y += 13;
                }

                g.DrawLine(Pens.Gray, x, y, ancho, y); y += 6;

                // DATOS DE LA VENTA
                g.DrawString("Fecha emisión: " + DateTime.Now.ToString("dd/MM/yyyy HH:mm"), fontSmall, Brushes.Black, x, y); y += 12;
                g.DrawString("Cajero: " + SesionActual.UsuarioActivo.NombreUsuario, fontSmall, Brushes.Black, x, y); y += 12;

                // DATOS DEL CLIENTE SI ES FACTURA
                if (tipoDocumento == "Factura" && cliente != null)
                {
                    g.DrawLine(Pens.Black, x, y, ancho, y); y += 5;
                    g.DrawString("DATOS DEL RECEPTOR:", fontBold, Brushes.Black, x, y); y += 13;
                    g.DrawString("R.U.T.: " + cliente.RUT, fontBold, Brushes.Black, x, y); y += 12;
                    g.DrawString("Razón Social: " + cliente.RazonSocial, fontSmall, Brushes.Black, new RectangleF(x, y, ancho, 24)); y += 20;
                    g.DrawString("Giro: " + cliente.Giro, fontSmall, Brushes.Black, x, y); y += 12;
                    g.DrawString("Dirección: " + cliente.Direccion + ", " + cliente.Comuna, fontSmall, Brushes.Black, new RectangleF(x, y, ancho, 24)); y += 20;
                }

                g.DrawLine(Pens.Black, x, y, ancho, y); y += 6;

                // ENCABEZADO DE PRODUCTOS
                g.DrawString("DESCRIPCIÓN", fontBold, Brushes.Black, x, y);
                g.DrawString("CANT", fontBold, Brushes.Black, x + 165, y);
                g.DrawString("TOTAL", fontBold, Brushes.Black, ancho - 5, y, derecha);
                y += 14;
                g.DrawLine(Pens.Black, x, y, ancho, y); y += 5;

                // ITEMS
                foreach (var item in items)
                {
                    string nom = item.Producto.Nombre;
                    if (nom.Length > 24) nom = nom.Substring(0, 24) + "...";

                    g.DrawString(nom, fontRegular, Brushes.Black, x, y);
                    g.DrawString(item.Cantidad.ToString(), fontRegular, Brushes.Black, x + 172, y);
                    g.DrawString(item.Subtotal.ToString("N0"), fontRegular, Brushes.Black, ancho - 5, y, derecha);
                    y += 13;
                }

                g.DrawLine(Pens.Black, x, y, ancho, y); y += 6;

                // TOTALES Y DESGLOSE TRIBUTARIO
                decimal totalFinal = total;
                decimal neto = Math.Round(totalFinal / (1 + tasaIVA), 0);
                decimal iva = totalFinal - neto;

                float xLbl = x + 130;
                float xVal = ancho - 5;

                if (descuentoMonto > 0)
                {
                    g.DrawString("SUBTOTAL BRUTO: $", fontRegular, Brushes.Black, xLbl, y, derecha);
                    g.DrawString(subtotalOriginal.ToString("N0"), fontRegular, Brushes.Black, xVal, y, derecha); y += 14;

                    g.DrawString("DESCUENTO: -$ ", fontRegular, Brushes.Black, xLbl, y, derecha);
                    g.DrawString(descuentoMonto.ToString("N0"), fontRegular, Brushes.Black, xVal, y, derecha); y += 14;
                }

                if (tipoDocumento == "Factura")
                {
                    g.DrawString("MONTO NETO: $", fontRegular, Brushes.Black, xLbl, y, derecha);
                    g.DrawString(neto.ToString("N0"), fontRegular, Brushes.Black, xVal, y, derecha); y += 14;

                    g.DrawString("I.V.A. (19%): $", fontRegular, Brushes.Black, xLbl, y, derecha);
                    g.DrawString(iva.ToString("N0"), fontRegular, Brushes.Black, xVal, y, derecha); y += 14;
                }

                g.DrawString("TOTAL A PAGAR: $", fontHeader, Brushes.Black, xLbl, y, derecha);
                g.DrawString(totalFinal.ToString("N0"), fontHeader, Brushes.Black, xVal, y, derecha); y += 20;

                if (tipoDocumento == "Boleta")
                {
                    g.DrawString(string.Format("El IVA de esta boleta es: ${0:N0}", iva), fontSmall, Brushes.Black, xVal, y, derecha); y += 18;
                }

                g.DrawLine(Pens.Gray, x, y, ancho, y); y += 6;

                // DESGLOSE DEL PAGO
                g.DrawString("DETALLE DEL PAGO:", fontBold, Brushes.Black, x, y); y += 13;
                if (metodoPago == "Pago Mixto (Dividido)" && pagoMixto != null)
                {
                    if (pagoMixto.MontoEfectivo > 0)
                    {
                        g.DrawString(string.Format("• Efectivo: ${0:N0} (Recibido: ${1:N0})", pagoMixto.MontoEfectivo, pagoMixto.EfectivoEntregado), fontSmall, Brushes.Black, x, y); y += 12;
                    }
                    if (pagoMixto.MontoTarjeta > 0)
                    {
                        string extraVoucher = !string.IsNullOrWhiteSpace(pagoMixto.VoucherTarjeta) ? " [Voucher: " + pagoMixto.VoucherTarjeta + "]" : "";
                        g.DrawString(string.Format("• Tarjeta: ${0:N0}{1}", pagoMixto.MontoTarjeta, extraVoucher), fontSmall, Brushes.Black, x, y); y += 12;
                    }
                    if (pagoMixto.MontoTransferencia > 0)
                    {
                        string extraComp = !string.IsNullOrWhiteSpace(pagoMixto.ComprobanteTransferencia) ? " [Comp: " + pagoMixto.ComprobanteTransferencia + "]" : "";
                        g.DrawString(string.Format("• Transf.: ${0:N0}{1}", pagoMixto.MontoTransferencia, extraComp), fontSmall, Brushes.Black, x, y); y += 12;
                    }
                    if (cambio > 0)
                    {
                        g.DrawString(string.Format("• VUELTO: ${0:N0}", cambio), fontBold, Brushes.Black, x, y); y += 13;
                    }
                }
                else
                {
                    g.DrawString(string.Format("• Forma de Pago: {0}", metodoPago), fontSmall, Brushes.Black, x, y); y += 12;
                    if (metodoPago == "Efectivo")
                    {
                        g.DrawString(string.Format("• Pagado: ${0:N0}  |  Vuelto: ${1:N0}", montoRecibido, cambio), fontSmall, Brushes.Black, x, y); y += 12;
                    }
                    else if (!string.IsNullOrWhiteSpace(voucher))
                    {
                        g.DrawString(string.Format("• N° Voucher: {0}", voucher), fontSmall, Brushes.Black, x, y); y += 12;
                    }
                }

                y += 10;

                // TIMBRE ELECTRÓNICO OFICIAL SII (PDF417)
                int tipoDte = TimbreElectronicoService.ObtenerTipoDte(tipoDocumento);
                string primerItem = items.Count > 0 ? items[0].Producto.Nombre : "VENTA EN LOCAL";
                string rutReceptor = cliente != null ? cliente.RUT : "66666666-6";
                string razonReceptor = cliente != null ? cliente.RazonSocial : "CONSUMIDOR FINAL";
                string xmlTed = TimbreElectronicoService.GenerarXmlTED(rutEmpresa, tipoDte, idVenta, DateTime.Now, rutReceptor, razonReceptor, totalFinal, primerItem);
                Bitmap bmpTed = TimbreElectronicoService.GenerarPdf417(xmlTed, ancho - 30, 75);

                g.DrawString("Timbre Electrónico D.T.E.", fontBold, Brushes.Black, new RectangleF(x, y, ancho, 14), centro); y += 14;
                g.DrawString("Res. 80 de 2014 - Verifique documento: www.sii.cl", fontSmall, Brushes.Black, new RectangleF(x, y, ancho, 14), centro); y += 18;

                if (bmpTed != null)
                {
                    int xBmp = x + (ancho - bmpTed.Width) / 2;
                    g.DrawImage(bmpTed, xBmp, y, bmpTed.Width, bmpTed.Height);
                    y += bmpTed.Height + 6;
                }

                g.DrawString(string.Format("DTE Tipo: {0} ({1})  |  Folio: #{2:D6}", tipoDte, tipoDocumento, idVenta), fontSmall, Brushes.Black, new RectangleF(x, y, ancho, 14), centro);
                y += 18;

                // PIE DE PÁGINA PERSONALIZADO DEL NEGOCIO
                string pieDePagina = DatabaseHelper.GetConfiguracion("Ticket_PieDePagina");
                if (!string.IsNullOrWhiteSpace(pieDePagina))
                {
                    y += 18;
                    g.DrawLine(Pens.Gray, x, y, ancho, y); y += 6;
                    g.DrawString(pieDePagina, fontSmall, Brushes.Black, new RectangleF(x, y, ancho, 32), centro);
                }
            };

            bool impresionDirecta = DatabaseHelper.GetConfiguracion("Impresora_Directa") == "1";
            if (impresionDirecta && pd.PrinterSettings.IsValid)
            {
                pd.Print();
            }
            else
            {
                using (PrintPreviewDialog previewDialog = new PrintPreviewDialog())
                {
                    previewDialog.Document = pd;
                    previewDialog.Width = 420;
                    previewDialog.Height = 650;
                    previewDialog.StartPosition = FormStartPosition.CenterScreen;
                    previewDialog.ShowDialog();
                }
            }
        }

        private decimal ParseDecimal(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return 0;
            string limpio = texto.Replace(".", "").Replace("$", "").Trim();
            decimal val;
            if (decimal.TryParse(limpio, out val)) return val;
            return 0;
        }
    }
}
