using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using SistemaPOS.Helpers;
using SistemaPOS.Services;

namespace SistemaPOS.Forms
{
    public partial class TransbankCobroModal : Form
    {
        public TransbankRespuestaVenta Resultado { get; private set; }

        private decimal monto;
        private int ticketNumero;
        private Label lblEstado;
        private ProgressBar progressBar;
        private Panel pnlSimulador;
        private RoundedButton btnCancelar;

        public TransbankCobroModal(decimal monto, int ticketNumero)
        {
            this.monto = monto;
            this.ticketNumero = ticketNumero;

            InitializeComponent();
            this.Load += TransbankCobroModal_Load;
        }

        private void InitializeComponent()
        {
            this.Text = "Procesando Cobro con Transbank POS";
            this.Size = new Size(540, 420);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;

            UITheme.ApplyTheme(this);

            var header = UITheme.CrearHeaderBar("Terminal Transbank POS", "Transacción integrada en tiempo real");
            this.Controls.Add(header);

            Panel pnlMain = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(25, 15, 25, 15),
                BackColor = UITheme.DarkBackground
            };

            // Tarjeta Monto
            RoundedPanel pnlMontoCard = new RoundedPanel
            {
                Dock = DockStyle.Top,
                Height = 80,
                BackColor = Color.FromArgb(17, 24, 39),
                Radius = 10,
                Padding = new Padding(10)
            };

            Label lblMontoT = new Label
            {
                Text = "MONTO A PAGAR EN POS:",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary,
                Dock = DockStyle.Top,
                Height = 18,
                TextAlign = ContentAlignment.MiddleCenter
            };

            Label lblMontoVal = new Label
            {
                Text = string.Format("{0:C}", monto),
                Font = new Font("Segoe UI", 26, FontStyle.Bold),
                ForeColor = Color.FromArgb(59, 130, 246), // Azul moderno
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter
            };

            pnlMontoCard.Controls.Add(lblMontoVal);
            pnlMontoCard.Controls.Add(lblMontoT);

            // Barra de progreso y estado
            Panel pnlEstado = new Panel
            {
                Dock = DockStyle.Top,
                Height = 85,
                Padding = new Padding(0, 15, 0, 5)
            };

            lblEstado = new Label
            {
                Text = "Iniciando comunicación con el terminal...",
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                ForeColor = UITheme.TextPrimary,
                Dock = DockStyle.Top,
                Height = 35,
                TextAlign = ContentAlignment.MiddleCenter
            };

            progressBar = new ProgressBar
            {
                Dock = DockStyle.Bottom,
                Height = 12,
                Style = ProgressBarStyle.Marquee,
                MarqueeAnimationSpeed = 30
            };

            pnlEstado.Controls.Add(lblEstado);
            pnlEstado.Controls.Add(progressBar);

            // Panel de botones de simulación (si está en modo demo)
            pnlSimulador = new Panel
            {
                Dock = DockStyle.Top,
                Height = 90,
                BackColor = Color.FromArgb(24, 32, 47),
                Padding = new Padding(10)
            };

            Label lblSimTitulo = new Label
            {
                Text = "🎮 MODO SIMULACIÓN ACTIVO (Prueba sin POS físico):",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(234, 179, 8),
                Dock = DockStyle.Top,
                Height = 18,
                TextAlign = ContentAlignment.MiddleCenter
            };

            FlowLayoutPanel flpSim = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(10, 5, 0, 0)
            };

            RoundedButton btnSimDebito = new RoundedButton
            {
                Text = "✔ Aprobar Débito",
                ButtonColor = UITheme.SuccessColor,
                Size = new Size(130, 36),
                Radius = 6,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            };
            btnSimDebito.Click += (s, e) => SimularTransaccion("00", "Débito");

            RoundedButton btnSimCredito = new RoundedButton
            {
                Text = "✔ Aprobar Crédito",
                ButtonColor = Color.FromArgb(14, 165, 233),
                Size = new Size(130, 36),
                Radius = 6,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            };
            btnSimCredito.Click += (s, e) => SimularTransaccion("00", "Crédito");

            RoundedButton btnSimRechazo = new RoundedButton
            {
                Text = "✘ Rechazar (Fondos)",
                ButtonColor = Color.FromArgb(239, 68, 68),
                Size = new Size(140, 36),
                Radius = 6,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            };
            btnSimRechazo.Click += (s, e) => SimularTransaccion("04", "Débito");

            flpSim.Controls.Add(btnSimDebito);
            flpSim.Controls.Add(btnSimCredito);
            flpSim.Controls.Add(btnSimRechazo);

            pnlSimulador.Controls.Add(flpSim);
            pnlSimulador.Controls.Add(lblSimTitulo);

            // Botón cancelar
            Panel pnlBotones = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 50,
                Padding = new Padding(0, 5, 0, 0)
            };

            btnCancelar = new RoundedButton
            {
                Text = "CANCELAR OPERACIÓN",
                IconText = "✕",
                ButtonColor = Color.FromArgb(55, 65, 81),
                HoverColor = Color.FromArgb(75, 85, 99),
                Size = new Size(200, 40),
                Radius = 6,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                DialogResult = DialogResult.Cancel
            };
            btnCancelar.Location = new Point((this.ClientSize.Width - btnCancelar.Width) / 2, 5);
            btnCancelar.Click += (s, e) =>
            {
                this.Resultado = new TransbankRespuestaVenta { Exitosa = false, MensajeRespuesta = "Operación cancelada por la cajera." };
                this.DialogResult = DialogResult.Cancel;
                this.Close();
            };
            pnlBotones.Controls.Add(btnCancelar);

            pnlMain.Controls.Add(pnlBotones);
            pnlMain.Controls.Add(pnlSimulador);
            pnlMain.Controls.Add(pnlEstado);
            pnlMain.Controls.Add(pnlMontoCard);

            this.Controls.Add(pnlMain);
            pnlMain.BringToFront();
        }

        private async void TransbankCobroModal_Load(object sender, EventArgs e)
        {
            bool esDemo = TransbankPosService.EsModoSimulacion();
            pnlSimulador.Visible = esDemo;

            if (esDemo)
            {
                lblEstado.Text = "Esperando tarjeta en el POS... (Use los botones de prueba abajo)";
            }
            else
            {
                lblEstado.Text = "Conectando al terminal en " + TransbankPosService.ObtenerPuertoConfigurado() + "...";
                
                // Ejecutar transacción física en segundo plano
                var resp = await Task.Run(() =>
                {
                    return TransbankPosService.ProcesarVentaHardware(monto, ticketNumero, msg =>
                    {
                        if (this.IsHandleCreated)
                        {
                            this.Invoke((MethodInvoker)delegate { lblEstado.Text = msg; });
                        }
                    });
                });

                ProcesarResultadoFinal(resp);
            }
        }

        private void SimularTransaccion(string codigo, string tipoTarjeta)
        {
            Random rnd = new Random();
            bool exito = codigo == "00";

            var resp = new TransbankRespuestaVenta
            {
                Exitosa = exito,
                CodigoRespuesta = codigo,
                MensajeRespuesta = exito ? "Aprobada" : "Saldo Insuficiente en Cuenta",
                Monto = monto,
                CodigoAutorizacion = exito ? rnd.Next(100000, 999999).ToString() : "",
                NumeroOperacion = rnd.Next(1000, 9999).ToString(),
                Ultimos4Digitos = rnd.Next(1000, 9999).ToString(),
                TipoTarjeta = tipoTarjeta,
                FechaTransaccion = DateTime.Now.ToString("dd/MM/yyyy"),
                HoraTransaccion = DateTime.Now.ToString("HH:mm:ss")
            };

            ProcesarResultadoFinal(resp);
        }

        private void ProcesarResultadoFinal(TransbankRespuestaVenta resp)
        {
            this.Resultado = resp;
            if (resp.Exitosa)
            {
                lblEstado.Text = string.Format("✔ ¡PAGO APROBADO! (Aut: {0} - Op: {1})", resp.CodigoAutorizacion, resp.NumeroOperacion);
                lblEstado.ForeColor = UITheme.SuccessColor;
                progressBar.Style = ProgressBarStyle.Continuous;
                progressBar.Value = 100;

                Timer t = new Timer { Interval = 800 };
                t.Tick += (s, e) =>
                {
                    t.Stop();
                    t.Dispose();
                    this.DialogResult = DialogResult.OK;
                    this.Close();
                };
                t.Start();
            }
            else
            {
                lblEstado.Text = "✘ " + resp.MensajeRespuesta;
                lblEstado.ForeColor = UITheme.DangerColor;
                MessageBox.Show(resp.MensajeRespuesta, "Transacción No Aprobada", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
