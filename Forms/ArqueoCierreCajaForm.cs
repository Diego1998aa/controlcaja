using System;
using System.Drawing;
using System.Windows.Forms;
using SistemaPOS.Helpers;
using SistemaPOS.Models;
using SistemaPOS.Services;

namespace SistemaPOS.Forms
{
    public partial class ArqueoCierreCajaForm : Form
    {
        private TurnoCaja turnoActivo;
        private ResumenTurnoCaja resumen;
        private TextBox txtEfectivoReal;
        private Label lblEsperado;
        private Label lblDiferencia;
        private TextBox txtObservaciones;
        private RoundedButton btnCerrarTurno;
        private RoundedButton btnArqueoParcial;
        private Panel pnlFilasResumen;
        private bool modoArqueoCiego;
        private bool arqueoRevelado = false;

        public bool TurnoCerrado { get; private set; }

        public ArqueoCierreCajaForm()
        {
            this.turnoActivo = CajaService.ObtenerTurnoActivo();
            this.modoArqueoCiego = SistemaPOS.Data.DatabaseHelper.GetConfigBool("Seguridad_ArqueoCiego", true);
            this.arqueoRevelado = !this.modoArqueoCiego;
            InitializeComponent();
            CargarDatos();
        }

        private void InitializeComponent()
        {
            this.Text = "Arqueo y Cierre de Caja | ZyncPOS";
            this.Size = new Size(880, 680);
            this.MinimumSize = new Size(820, 620);
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = UITheme.DarkBackground;
            this.ForeColor = UITheme.TextPrimary;

            // Header Bar
            Panel header = UITheme.CrearHeaderBar(
                "📊  Arqueo y Cierre de Caja",
                turnoActivo != null
                    ? string.Format("Turno #{0}  •  Cajero(a): {1}  •  Apertura: {2:dd/MM/yyyy HH:mm}",
                        turnoActivo.IdTurno, turnoActivo.NombreUsuario, turnoActivo.FechaApertura)
                    : "No hay turno activo para arquear"
            );
            this.Controls.Add(header);

            // Panel Principal dividido en 2 columnas
            TableLayoutPanel mainTable = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(20, 10, 20, 10),
                BackColor = Color.Transparent
            };
            mainTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52));
            mainTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48));

            // ==========================================
            // COLUMNA IZQUIERDA: RESUMEN DE VENTAS Y CAJA
            // ==========================================
            Panel pnlIzquierda = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UITheme.SurfaceColor,
                Padding = new Padding(18)
            };

            Label lblTituloResumen = new Label
            {
                Text = "RESUMEN DEL TURNO DE CAJA",
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                ForeColor = UITheme.AccentColor,
                Dock = DockStyle.Top,
                Height = 28
            };
            pnlIzquierda.Controls.Add(lblTituloResumen);

            pnlFilasResumen = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true
            };
            pnlIzquierda.Controls.Add(pnlFilasResumen);

            // ==========================================
            // COLUMNA DERECHA: CONTEO FÍSICO Y CUADRATURA
            // ==========================================
            Panel pnlDerecha = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UITheme.SurfaceColor,
                Padding = new Padding(20)
            };

            Label lblTituloConteo = new Label
            {
                Text = "CONTEO FÍSICO DE EFECTIVO",
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                ForeColor = UITheme.AccentColor,
                Dock = DockStyle.Top,
                Height = 28
            };
            pnlDerecha.Controls.Add(lblTituloConteo);

            Label lblDescConteo = new Label
            {
                Text = "Cuente todo el dinero en efectivo que hay en la gaveta / cajón e ingrese el total aquí:",
                Font = new Font("Segoe UI", 9),
                ForeColor = UITheme.TextSecondary,
                Dock = DockStyle.Top,
                Height = 35
            };
            pnlDerecha.Controls.Add(lblDescConteo);

            txtEfectivoReal = new TextBox
            {
                Dock = DockStyle.Top,
                Height = 44,
                Font = new Font("Segoe UI", 20, FontStyle.Bold),
                TextAlign = HorizontalAlignment.Right,
                BackColor = Color.FromArgb(55, 65, 81),
                ForeColor = UITheme.SuccessColor
            };
            txtEfectivoReal.TextChanged += (s, e) => RecalcularDiferencia();
            pnlDerecha.Controls.Add(txtEfectivoReal);

            Panel sepDer1 = new Panel { Dock = DockStyle.Top, Height = 10 };
            pnlDerecha.Controls.Add(sepDer1);

            // Botón Calculadora de Billetes y Monedas Chilenas
            Button btnCalculadora = new Button
            {
                Text = "🪙 Calculadora de Billetes y Monedas (CLP)",
                Dock = DockStyle.Top,
                Height = 36,
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI", 9, FontStyle.Bold)
            };
            UITheme.StyleButton(btnCalculadora, UITheme.SecondaryColor);
            btnCalculadora.Click += (s, e) => AbrirCalculadoraDenominaciones();
            pnlDerecha.Controls.Add(btnCalculadora);

            Panel sepDer2 = new Panel { Dock = DockStyle.Top, Height = 18 };
            pnlDerecha.Controls.Add(sepDer2);

            // Tarjeta de Cuadratura / Diferencia
            Panel pnlCuadratura = new Panel
            {
                Dock = DockStyle.Top,
                Height = 110,
                BackColor = Color.FromArgb(17, 24, 39),
                Padding = new Padding(12)
            };

            lblEsperado = new Label
            {
                Text = "Efectivo Esperado: $0",
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary,
                Dock = DockStyle.Top,
                Height = 24
            };

            lblDiferencia = new Label
            {
                Text = "DIFERENCIA: $0",
                Font = new Font("Segoe UI", 16, FontStyle.Bold),
                ForeColor = UITheme.SuccessColor,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter
            };

            pnlCuadratura.Controls.Add(lblDiferencia);
            pnlCuadratura.Controls.Add(lblEsperado);
            pnlDerecha.Controls.Add(pnlCuadratura);

            Panel sepDer3 = new Panel { Dock = DockStyle.Top, Height = 15 };
            pnlDerecha.Controls.Add(sepDer3);

            // Observaciones
            Label lblObs = new Label
            {
                Text = "OBSERVACIONES DEL CIERRE:",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary,
                Dock = DockStyle.Top,
                Height = 20
            };
            pnlDerecha.Controls.Add(lblObs);

            txtObservaciones = new TextBox
            {
                Dock = DockStyle.Top,
                Height = 55,
                Multiline = true,
                Font = new Font("Segoe UI", 9.5f),
                BackColor = Color.FromArgb(55, 65, 81),
                ForeColor = UITheme.TextPrimary
            };
            pnlDerecha.Controls.Add(txtObservaciones);

            mainTable.Controls.Add(pnlIzquierda, 0, 0);
            mainTable.Controls.Add(pnlDerecha, 1, 0);
            this.Controls.Add(mainTable);

            // ==========================================
            // BARRA DE BOTONES INFERIOR
            // ==========================================
            Panel pnlBotones = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 70,
                BackColor = UITheme.SurfaceColor,
                Padding = new Padding(20, 10, 20, 10)
            };

            btnCerrarTurno = new RoundedButton
            {
                Text = "🔒 CERRAR TURNO (CORTE Z)",
                Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
                ButtonColor = UITheme.DangerColor,
                HoverColor = UITheme.LightenColor(UITheme.DangerColor, 20),
                PressColor = UITheme.DarkenColor(UITheme.DangerColor, 15),
                Size = new Size(270, 48),
                Radius = 8,
                Cursor = Cursors.Hand
            };
            btnCerrarTurno.Click += BtnCerrarTurno_Click;

            btnArqueoParcial = new RoundedButton
            {
                Text = "🖨️ ARQUEO PARCIAL (CORTE X)",
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                ButtonColor = UITheme.PrimaryColor,
                HoverColor = UITheme.PrimaryLight,
                PressColor = UITheme.PrimaryDark,
                Size = new Size(260, 48),
                Radius = 8,
                Cursor = Cursors.Hand
            };
            btnArqueoParcial.Click += BtnArqueoParcial_Click;

            RoundedButton btnCerrarVentana = new RoundedButton
            {
                Text = "✕ SALIR",
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                ButtonColor = UITheme.SecondaryColor,
                HoverColor = UITheme.LightenColor(UITheme.SecondaryColor, 20),
                PressColor = UITheme.DarkenColor(UITheme.SecondaryColor, 15),
                Size = new Size(130, 48),
                Radius = 8,
                Cursor = Cursors.Hand,
                DialogResult = DialogResult.Cancel
            };
            btnCerrarVentana.Click += (s, e) => this.Close();

            pnlBotones.Resize += (s, e) =>
            {
                int gap = 14;
                int totalW = btnCerrarTurno.Width + gap + btnArqueoParcial.Width + gap + btnCerrarVentana.Width;
                int startX = (pnlBotones.ClientSize.Width - totalW) / 2;
                if (startX < 0) startX = 0;
                int by = (pnlBotones.ClientSize.Height - btnCerrarTurno.Height) / 2;

                btnCerrarTurno.Location = new Point(startX, by);
                btnArqueoParcial.Location = new Point(startX + btnCerrarTurno.Width + gap, by);
                btnCerrarVentana.Location = new Point(startX + btnCerrarTurno.Width + gap + btnArqueoParcial.Width + gap, by);
            };

            pnlBotones.Controls.Add(btnCerrarTurno);
            pnlBotones.Controls.Add(btnArqueoParcial);
            pnlBotones.Controls.Add(btnCerrarVentana);
            this.Controls.Add(pnlBotones);
            mainTable.BringToFront();
        }

        private void CargarDatos()
        {
            if (turnoActivo == null)
            {
                MessageBox.Show("No se encontró ningún turno de caja abierto para realizar arqueo.", "Caja Cerrada", MessageBoxButtons.OK, MessageBoxIcon.Information);
                btnCerrarTurno.Enabled = false;
                btnArqueoParcial.Enabled = false;
                txtEfectivoReal.Enabled = false;
                return;
            }

            resumen = CajaService.ObtenerResumenTurno(turnoActivo.IdTurno);
            if (resumen == null) return;

            if (!arqueoRevelado)
            {
                lblEsperado.Text = "Efectivo Esperado: 🔒 OCULTO (Arqueo Ciego)";
                lblDiferencia.Text = "Ingrese el efectivo contado para cerrar";
                lblDiferencia.ForeColor = UITheme.TextMuted;
                txtEfectivoReal.Text = "";
            }
            else
            {
                lblEsperado.Text = string.Format("Efectivo Esperado en Gaveta: {0:C0}", resumen.EfectivoEsperado);
                RecalcularDiferencia();
            }

            // Construir lista visual en la columna izquierda
            if (pnlFilasResumen != null)
            {
                pnlFilasResumen.Controls.Clear();
                if (!arqueoRevelado)
                {
                    Label lblCiego = new Label
                    {
                        Text = "🔒 MODO ARQUEO CIEGO ACTIVO\n\nPor seguridad antifraude, los montos esperados del sistema permanecen ocultos hasta confirmar el conteo físico y cerrar el turno.\n\nCuente el efectivo de la gaveta (puede usar la Calculadora de Billetes y Monedas) y presione CERRAR TURNO.",
                        Font = new Font("Segoe UI", 10f),
                        ForeColor = UITheme.TextSecondary,
                        Dock = DockStyle.Fill,
                        Padding = new Padding(10, 30, 10, 10)
                    };
                    pnlFilasResumen.Controls.Add(lblCiego);
                    return;
                }
                int y = 5;

                Action<string, decimal, Color, bool> agregarFila = (titulo, valor, color, esDestacado) =>
                {
                    Panel fila = new Panel { Location = new Point(0, y), Size = new Size(Math.Max(300, pnlFilasResumen.Width - 10), 26), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
                    Label lblT = new Label
                    {
                        Text = titulo,
                        Font = new Font("Segoe UI", esDestacado ? 10 : 9.5f, esDestacado ? FontStyle.Bold : FontStyle.Regular),
                        ForeColor = esDestacado ? UITheme.TextPrimary : UITheme.TextSecondary,
                        Dock = DockStyle.Left,
                        AutoSize = true
                    };
                    Label lblV = new Label
                    {
                        Text = valor.ToString("C0"),
                        Font = new Font("Segoe UI", esDestacado ? 10.5f : 9.5f, FontStyle.Bold),
                        ForeColor = color,
                        Dock = DockStyle.Right,
                        AutoSize = true
                    };
                    fila.Controls.Add(lblV);
                    fila.Controls.Add(lblT);
                    pnlFilasResumen.Controls.Add(fila);
                    y += 28;
                };

                Action<string> agregarSeccion = (sec) =>
                {
                    y += 5;
                    Label lblS = new Label
                    {
                        Text = sec,
                        Font = new Font("Segoe UI", 9, FontStyle.Bold),
                        ForeColor = UITheme.AccentColor,
                        Location = new Point(0, y),
                        Size = new Size(Math.Max(300, pnlFilasResumen.Width - 10), 20),
                        Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
                    };
                    pnlFilasResumen.Controls.Add(lblS);
                    y += 22;
                };

                agregarSeccion("MOVIMIENTOS DE EFECTIVO");
                agregarFila("💵 Fondo Inicial de Caja:", resumen.MontoInicial, UITheme.TextPrimary, false);
                agregarFila("➕ Ventas en Efectivo:", resumen.TotalVentasEfectivo, UITheme.SuccessColor, false);
                agregarFila("🟢 Ingresos de Caja Chica:", resumen.TotalIngresos, UITheme.SuccessColor, false);
                agregarFila("🔴 Egresos / Gastos de Caja:", resumen.TotalEgresos, UITheme.DangerColor, false);

                Panel sep = new Panel { Location = new Point(0, y), Size = new Size(Math.Max(300, pnlFilasResumen.Width - 10), 2), BackColor = UITheme.PrimaryColor, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
                pnlFilasResumen.Controls.Add(sep);
                y += 6;

                agregarFila("💰 EFECTIVO ESPERADO EN CAJA:", resumen.EfectivoEsperado, UITheme.SuccessColor, true);

                agregarSeccion("OTROS MEDIOS DE PAGO");
                agregarFila("💳 Ventas con Tarjeta (POS/Transbank):", resumen.TotalVentasTarjeta, UITheme.PrimaryLight, false);
                agregarFila("📱 Ventas por Transferencia:", resumen.TotalVentasTransferencia, UITheme.PrimaryLight, false);

                Panel sep2 = new Panel { Location = new Point(0, y), Size = new Size(Math.Max(300, pnlFilasResumen.Width - 10), 1), BackColor = UITheme.BorderColor, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
                pnlFilasResumen.Controls.Add(sep2);
                y += 6;

                agregarSeccion("TOTAL GENERAL DEL TURNO");
                agregarFila("Nº Transacciones Realizadas:", resumen.CantidadVentas, UITheme.TextPrimary, false);
                agregarFila("🛍️ TOTAL VENDIDO (TODO MEDIO):", resumen.TotalVendido, UITheme.AccentColor, true);
            }
        }

        private void RecalcularDiferencia()
        {
            if (resumen == null) return;
            if (!arqueoRevelado) return;

            decimal real;
            string textoLimpio = txtEfectivoReal.Text.Replace("$", "").Replace(".", "").Replace(",", "").Trim();
            if (!decimal.TryParse(textoLimpio, out real)) real = 0;

            decimal dif = real - resumen.EfectivoEsperado;

            if (dif == 0)
            {
                lblDiferencia.Text = "✔ CAJA CUADRADA EXACTA ($0)";
                lblDiferencia.ForeColor = UITheme.SuccessColor;
            }
            else if (dif > 0)
            {
                lblDiferencia.Text = string.Format("▲ SOBRANTE: +{0:C0}", dif);
                lblDiferencia.ForeColor = Color.FromArgb(56, 189, 248); // Celeste claro
            }
            else
            {
                lblDiferencia.Text = string.Format("▼ FALTANTE: {0:C0}", dif);
                lblDiferencia.ForeColor = UITheme.DangerColor;
            }
        }

        private void AbrirCalculadoraDenominaciones()
        {
            using (Form dlg = new Form())
            {
                dlg.Text = "Desglose de Billetes y Monedas (Chile)";
                dlg.Size = new Size(420, 560);
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.BackColor = UITheme.DarkBackground;
                dlg.ForeColor = UITheme.TextPrimary;

                Panel top = UITheme.CrearHeaderBar("Conteo de Moneda", "Ingrese cantidad de piezas de cada denominación");
                dlg.Controls.Add(top);

                Panel pnlCampos = new Panel { Dock = DockStyle.Fill, Padding = new Padding(20, 10, 20, 10), AutoScroll = true };
                dlg.Controls.Add(pnlCampos);

                int[] denominaciones = { 20000, 10000, 5000, 2000, 1000, 500, 100, 50, 10 };
                NumericUpDown[] upDowns = new NumericUpDown[denominaciones.Length];
                Label lblTotalCalc = new Label
                {
                    Text = "Total contado: $0",
                    Font = new Font("Segoe UI", 14, FontStyle.Bold),
                    ForeColor = UITheme.SuccessColor,
                    Dock = DockStyle.Bottom,
                    Height = 40,
                    TextAlign = ContentAlignment.MiddleCenter
                };

                Action calcularTotal = () =>
                {
                    decimal tot = 0;
                    for (int i = 0; i < denominaciones.Length; i++)
                    {
                        tot += upDowns[i].Value * denominaciones[i];
                    }
                    lblTotalCalc.Text = string.Format("Total contado: {0:C0}", tot);
                };

                int py = 10;
                for (int i = 0; i < denominaciones.Length; i++)
                {
                    int den = denominaciones[i];
                    Label lblDen = new Label
                    {
                        Text = string.Format(den >= 1000 ? "Billete ${0:N0}:" : "Moneda ${0:N0}:", den),
                        Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                        Location = new Point(15, py + 4),
                        Width = 160
                    };

                    NumericUpDown num = new NumericUpDown
                    {
                        Location = new Point(180, py),
                        Width = 90,
                        Font = new Font("Segoe UI", 10),
                        Maximum = 99999,
                        TextAlign = HorizontalAlignment.Right
                    };
                    num.ValueChanged += (s, e) => calcularTotal();
                    upDowns[i] = num;

                    pnlCampos.Controls.Add(lblDen);
                    pnlCampos.Controls.Add(num);
                    py += 36;
                }

                Panel pnlBot = new Panel { Dock = DockStyle.Bottom, Height = 55, Padding = new Padding(15, 8, 15, 8) };
                RoundedButton btnAplicar = new RoundedButton
                {
                    Text = "✔ APLICAR TOTAL",
                    Dock = DockStyle.Fill,
                    ButtonColor = UITheme.SuccessColor,
                    HoverColor = UITheme.LightenColor(UITheme.SuccessColor, 20),
                    PressColor = UITheme.DarkenColor(UITheme.SuccessColor, 15),
                    Font = new Font("Segoe UI", 11, FontStyle.Bold),
                    Radius = 8
                };
                btnAplicar.Click += (s, e) =>
                {
                    decimal tot = 0;
                    for (int i = 0; i < denominaciones.Length; i++)
                    {
                        tot += upDowns[i].Value * denominaciones[i];
                    }
                    txtEfectivoReal.Text = tot.ToString("N0");
                    dlg.Close();
                };
                pnlBot.Controls.Add(btnAplicar);

                dlg.Controls.Add(lblTotalCalc);
                dlg.Controls.Add(pnlBot);
                pnlCampos.BringToFront();

                dlg.ShowDialog(this);
            }
        }

        private void BtnArqueoParcial_Click(object sender, EventArgs e)
        {
            if (resumen == null) return;

            if (modoArqueoCiego)
            {
                var sup = AutorizacionSupervisorModal.Solicitar("Autorización para imprimir Arqueo Parcial (Corte X) en modo ciego", this);
                if (sup == null) return;
                AuditoriaService.Registrar("CORTE_X_AUTORIZADO", "Caja", "Corte X autorizado por supervisor: " + sup.NombreUsuario);
            }

            decimal real;
            string textoLimpio = txtEfectivoReal.Text.Replace("$", "").Replace(".", "").Replace(",", "").Trim();
            if (!decimal.TryParse(textoLimpio, out real)) real = 0;

            try
            {
                CajaService.ImprimirTicketArqueo(resumen, esCierreFinal: false, efectivoRealIngresado: real, observacionesIngresadas: txtObservaciones.Text.Trim());
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al generar comprobante de arqueo: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnCerrarTurno_Click(object sender, EventArgs e)
        {
            if (turnoActivo == null || resumen == null) return;

            decimal real;
            string textoLimpio = txtEfectivoReal.Text.Replace("$", "").Replace(".", "").Trim();
            if (!decimal.TryParse(textoLimpio, out real) || real < 0)
            {
                MessageBox.Show("Por favor ingrese el total de efectivo contado en caja.", "Dato requerido", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtEfectivoReal.Focus();
                return;
            }

            decimal dif = real - resumen.EfectivoEsperado;
            string detalleDif = dif == 0
                ? "Caja cuadrada exactamente ($0)."
                : (dif > 0 ? string.Format("Sobrante de +{0:C0}", dif) : string.Format("Faltante de {0:C0}", dif));

            string pregunta = !arqueoRevelado
                ? string.Format(
                    "¿Confirma que el efectivo físico contado en gaveta es {0:C0}?\n\n" +
                    "Se cerrará definitivamente el Turno #{1} y luego se mostrará la cuadratura exacta (Corte Z).",
                    real, resumen.IdTurno)
                : string.Format(
                    "¿Está seguro de que desea CERRAR DEFINITIVAMENTE el Turno #{0}?\n\n" +
                    "• Efectivo esperado: {1:C0}\n" +
                    "• Efectivo contado:   {2:C0}\n" +
                    "• Resultado:          {3}\n\n" +
                    "Una vez cerrado el turno, no se podrán añadir más ventas al mismo y se imprimirá el comprobante final (Corte Z).",
                    resumen.IdTurno, resumen.EfectivoEsperado, real, detalleDif
                );

            DialogResult confirm = MessageBox.Show(pregunta, "Confirmar Cierre de Caja", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (confirm != DialogResult.Yes) return;

            try
            {
                CajaService.CerrarTurno(resumen.IdTurno, real, txtObservaciones.Text.Trim());

                // Actualizar resumen con los datos de cierre y revelar cuadratura
                resumen.EfectivoReal = real;
                resumen.Diferencia = dif;
                resumen.FechaCierre = DateTime.Now;
                resumen.Estado = "CERRADO";
                arqueoRevelado = true;
                CargarDatos();
                txtEfectivoReal.Text = real.ToString("N0");

                try
                {
                    CajaService.ImprimirTicketArqueo(resumen, esCierreFinal: true, efectivoRealIngresado: real, observacionesIngresadas: txtObservaciones.Text.Trim());
                }
                catch (Exception exImpr)
                {
                    MessageBox.Show("El turno se cerró correctamente pero hubo un problema al imprimir el comprobante: " + exImpr.Message, "Aviso Impresión", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }

                MessageBox.Show(
                    string.Format("Turno #{0} cerrado exitosamente.\n\n• Esperado: {1:C0}\n• Contado: {2:C0}\n• Resultado: {3}",
                        resumen.IdTurno, resumen.EfectivoEsperado, real, detalleDif),
                    "Turno Cerrado", MessageBoxButtons.OK, MessageBoxIcon.Information);
                TurnoCerrado = true;
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al cerrar turno de caja: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
