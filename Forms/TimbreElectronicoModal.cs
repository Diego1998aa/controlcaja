using System;
using System.Data;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using SistemaPOS.Data;
using SistemaPOS.Helpers;
using SistemaPOS.Services;

namespace SistemaPOS.Forms
{
    public class TimbreElectronicoModal : Form
    {
        private int idVenta;
        private string xmlTed;
        private Bitmap bmpTed;

        public TimbreElectronicoModal(int idVenta)
        {
            this.idVenta = idVenta;
            InitializeComponent();
            CargarTimbre();
        }

        private void InitializeComponent()
        {
            this.Text = string.Format("Timbre Electrónico SII (TED) - Folio #{0} | ZyncPOS", idVenta);
            this.Size = new Size(680, 680);
            this.MinimumSize = new Size(620, 600);
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = UITheme.DarkBackground;
            this.ForeColor = UITheme.TextPrimary;
            this.KeyPreview = true;
            this.KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) this.Close(); };

            // Header Bar
            Panel header = UITheme.CrearHeaderBar(
                "🏛️  Timbre Electrónico D.T.E. (S.I.I. Chile)",
                "Resolución Exenta N° 80 de 2014  •  Verificación reglamentaria en www.sii.cl"
            );
            this.Controls.Add(header);
        }

        private void CargarTimbre()
        {
            DataRow venta = VentaService.ObtenerVentaPorId(idVenta);
            if (venta == null)
            {
                MessageBox.Show("No se encontró la venta especificada.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                this.Close();
                return;
            }

            DataTable dtItems = VentaService.ObtenerDetalleProductosVenta(idVenta);

            string rutEmpresa = DatabaseHelper.GetConfiguracion("RUT");
            if (string.IsNullOrWhiteSpace(rutEmpresa)) rutEmpresa = "76.123.456-7";

            string tipoDoc = venta["TipoDocumento"] != DBNull.Value ? venta["TipoDocumento"].ToString() : "Boleta";
            int tipoDte = TimbreElectronicoService.ObtenerTipoDte(tipoDoc);
            decimal total = venta["Total"] != DBNull.Value ? Convert.ToDecimal(venta["Total"]) : 0;
            DateTime fecha = venta["FechaHora"] != DBNull.Value ? Convert.ToDateTime(venta["FechaHora"]) : DateTime.Now;

            string rutReceptor = venta["RUTCliente"] != DBNull.Value ? venta["RUTCliente"].ToString() : "66666666-6";
            string razonReceptor = venta["RazonSocialCliente"] != DBNull.Value ? venta["RazonSocialCliente"].ToString() : "CONSUMIDOR FINAL";
            string primerItem = dtItems.Rows.Count > 0 ? dtItems.Rows[0]["Producto"].ToString() : "VENTA GENERAL";

            // Generar XML TED oficial
            xmlTed = TimbreElectronicoService.GenerarXmlTED(rutEmpresa, tipoDte, idVenta, fecha, rutReceptor, razonReceptor, total, primerItem);
            bmpTed = TimbreElectronicoService.GenerarPdf417(xmlTed, 460, 130);

            // Contenedor principal con scroll
            Panel pnlScroll = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(20, 15, 20, 15),
                BackColor = Color.Transparent
            };
            this.Controls.Add(pnlScroll);
            this.Controls.SetChildIndex(pnlScroll, 0);

            int y = 10;

            // 1. Tarjeta con Imagen del Código PDF417
            RoundedPanel pnlBarraContainer = new RoundedPanel
            {
                Location = new Point(10, y),
                Size = new Size(pnlScroll.Width - 45, 210),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                BackColor = Color.White,
                Radius = 10,
                Padding = new Padding(12)
            };

            Label lblTituloBarra = new Label
            {
                Text = "CÓDIGO DE BARRAS 2D (PDF417) - TIMBRE ELECTRÓNICO DTE",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                ForeColor = Color.Black,
                Dock = DockStyle.Top,
                TextAlign = ContentAlignment.MiddleCenter,
                Height = 22
            };
            pnlBarraContainer.Controls.Add(lblTituloBarra);

            PictureBox picTed = new PictureBox
            {
                Dock = DockStyle.Fill,
                Image = bmpTed,
                SizeMode = PictureBoxSizeMode.CenterImage,
                BackColor = Color.White
            };
            pnlBarraContainer.Controls.Add(picTed);

            Label lblPieBarra = new Label
            {
                Text = string.Format("R.U.T. Emisor: {0}   |   Tipo DTE: {1} ({2})   |   Folio: #{3:D6}", rutEmpresa, tipoDte, tipoDoc, idVenta),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(70, 70, 70),
                Dock = DockStyle.Bottom,
                TextAlign = ContentAlignment.MiddleCenter,
                Height = 22
            };
            pnlBarraContainer.Controls.Add(lblPieBarra);

            pnlScroll.Controls.Add(pnlBarraContainer);
            y += 225;

            // 2. Metadatos Fiscales
            RoundedPanel pnlMeta = new RoundedPanel
            {
                Location = new Point(10, y),
                Size = new Size(pnlScroll.Width - 45, 95),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                BackColor = UITheme.SurfaceColor,
                Radius = 10,
                Padding = new Padding(15, 10, 15, 10)
            };

            Label lblDocInfo = new Label
            {
                Text = string.Format("DOCUMENTO: {0}  |  TOTAL: {1:C0}  |  FECHA: {2:dd/MM/yyyy HH:mm}", tipoDoc.ToUpper(), total, fecha),
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                ForeColor = UITheme.AccentColor,
                Location = new Point(15, 12),
                AutoSize = true
            };
            pnlMeta.Controls.Add(lblDocInfo);

            Label lblReceptorInfo = new Label
            {
                Text = string.Format("RECEPTOR: {0} (RUT: {1})", razonReceptor, rutReceptor),
                Font = new Font("Segoe UI", 9f),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(15, 40),
                AutoSize = true
            };
            pnlMeta.Controls.Add(lblReceptorInfo);

            Label lblResSii = new Label
            {
                Text = "NORMATIVA: Res. Ex. N° 80 del 2014 del SII. Formato estándar para Boletas y Facturas Electrónicas.",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Italic),
                ForeColor = UITheme.TextMuted,
                Location = new Point(15, 65),
                AutoSize = true
            };
            pnlMeta.Controls.Add(lblResSii);

            pnlScroll.Controls.Add(pnlMeta);
            y += 110;

            // 3. Cuadro de texto con el XML del TED
            Label lblXmlTitulo = new Label
            {
                Text = "ESTRUCTURA XML DEL TIMBRE ELECTRÓNICO (<TED>):",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                ForeColor = UITheme.TextPrimary,
                Location = new Point(12, y),
                AutoSize = true
            };
            pnlScroll.Controls.Add(lblXmlTitulo);
            y += 24;

            TextBox txtXml = new TextBox
            {
                Location = new Point(10, y),
                Size = new Size(pnlScroll.Width - 45, 140),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                ReadOnly = true,
                Text = xmlTed,
                Font = new Font("Consolas", 8.5f),
                BackColor = Color.FromArgb(15, 23, 42),
                ForeColor = Color.FromArgb(147, 197, 253),
                BorderStyle = BorderStyle.FixedSingle
            };
            pnlScroll.Controls.Add(txtXml);
            y += 150;

            // 4. Botones de Acción
            FlowLayoutPanel pnlBotones = new FlowLayoutPanel
            {
                Location = new Point(10, y),
                Size = new Size(pnlScroll.Width - 45, 50),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                FlowDirection = FlowDirection.LeftToRight
            };

            RoundedButton btnCopiarXml = new RoundedButton
            {
                Text = "📋 COPIAR XML",
                Size = new Size(140, 38),
                ButtonColor = UITheme.PrimaryColor,
                HoverColor = UITheme.LightenColor(UITheme.PrimaryColor, 20),
                PressColor = UITheme.DarkenColor(UITheme.PrimaryColor, 15),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Radius = 6
            };
            btnCopiarXml.Click += (s, e) =>
            {
                Clipboard.SetText(xmlTed);
                MessageBox.Show("El XML del Timbre Electrónico (<TED>) ha sido copiado al portapapeles.", "Copiado", MessageBoxButtons.OK, MessageBoxIcon.Information);
            };
            pnlBotones.Controls.Add(btnCopiarXml);

            RoundedButton btnGuardarImg = new RoundedButton
            {
                Text = "💾 GUARDAR TIMBRE (PNG)",
                Size = new Size(190, 38),
                ButtonColor = Color.FromArgb(13, 148, 136),
                HoverColor = UITheme.LightenColor(Color.FromArgb(13, 148, 136), 20),
                PressColor = UITheme.DarkenColor(Color.FromArgb(13, 148, 136), 15),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Radius = 6
            };
            btnGuardarImg.Click += (s, e) =>
            {
                if (bmpTed == null) return;
                using (SaveFileDialog sfd = new SaveFileDialog())
                {
                    sfd.Filter = "Imagen PNG (*.png)|*.png";
                    sfd.FileName = string.Format("TED_Folio_{0:D6}.png", idVenta);
                    if (sfd.ShowDialog() == DialogResult.OK)
                    {
                        bmpTed.Save(sfd.FileName, ImageFormat.Png);
                        MessageBox.Show("Imagen del timbre PDF417 guardada exitosamente.", "Éxito", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            };
            pnlBotones.Controls.Add(btnGuardarImg);

            RoundedButton btnImprimirPrueba = new RoundedButton
            {
                Text = "🖨️ IMPRIMIR TICKET",
                Size = new Size(160, 38),
                ButtonColor = UITheme.SuccessColor,
                HoverColor = UITheme.LightenColor(UITheme.SuccessColor, 20),
                PressColor = UITheme.DarkenColor(UITheme.SuccessColor, 15),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Radius = 6
            };
            btnImprimirPrueba.Click += (s, e) =>
            {
                TicketPrinterService.ImprimirVenta(idVenta, esReimpresion: true, mostrarVistaPrevia: false, parent: this);
                MessageBox.Show("Ticket con Timbre Electrónico enviado a la impresora.", "Éxito", MessageBoxButtons.OK, MessageBoxIcon.Information);
            };
            pnlBotones.Controls.Add(btnImprimirPrueba);

            RoundedButton btnCerrar = new RoundedButton
            {
                Text = "CERRAR",
                Size = new Size(95, 38),
                ButtonColor = UITheme.SurfaceColor,
                HoverColor = UITheme.PanelBackground,
                PressColor = UITheme.DarkBackground,
                Font = new Font("Segoe UI", 9f, FontStyle.Regular),
                Radius = 6
            };
            btnCerrar.Click += (s, e) => this.Close();
            pnlBotones.Controls.Add(btnCerrar);

            pnlScroll.Controls.Add(pnlBotones);
        }
    }
}
