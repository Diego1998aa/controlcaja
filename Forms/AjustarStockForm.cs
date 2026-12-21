using System;
using System.Windows.Forms;
using System.Drawing;
using System.Data.SQLite;
using SistemaPOS.Data;
using SistemaPOS.Models;
using SistemaPOS.Helpers;
using SistemaPOS.Services;

namespace SistemaPOS.Forms
{
    public partial class AjustarStockForm : Form
    {
        private int idProducto;
        private int stockActual;
        private decimal costoUnitario;
        private string nombreProducto;
        private bool iniciarComoMerma;
        private TextBox txtCantidad;
        private ComboBox cboTipo;
        private ComboBox cboMotivoMerma;
        private Label lblMotivoMerma;
        private TextBox txtMotivo;
        private Label lblNuevoStock;

        public AjustarStockForm(int idProducto, string nombreProducto, int stockActual, bool iniciarComoMerma = false)
        {
            this.idProducto = idProducto;
            this.nombreProducto = nombreProducto;
            this.stockActual = stockActual;
            this.iniciarComoMerma = iniciarComoMerma;
            var prod = ProductoService.BuscarPorId(idProducto);
            this.costoUnitario = prod != null ? prod.PrecioCompra : 0m;
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Text = "Ajustar Stock";
            this.Size = new Size(550, 620);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            UITheme.ApplyTheme(this);

            var header = UITheme.CrearHeaderBar("Ajuste de Inventario", nombreProducto);
            this.Controls.Add(header);

            // Panel centrado: (534 - 470) / 2 ≈ 32px de margen
            RoundedPanel panel = new RoundedPanel
            {
                Location = new Point(32, 100),
                Size = new Size(470, 390),
                BackColor = UITheme.PanelBackground,
                Radius = 12
            };

            // Stock actual (grande y destacado)
            Label lblStockActualTitulo = new Label
            {
                Text = "STOCK ACTUAL",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(20, 20),
                AutoSize = true
            };
            panel.Controls.Add(lblStockActualTitulo);

            Label lblStockValor = new Label
            {
                Text = stockActual.ToString() + " unidades",
                Font = new Font("Segoe UI", 24, FontStyle.Bold),
                ForeColor = UITheme.AccentColor,
                Location = new Point(20, 42),
                AutoSize = true
            };
            panel.Controls.Add(lblStockValor);

            Panel separador = new Panel
            {
                Location = new Point(20, 90),
                Size = new Size(430, 1),
                BackColor = UITheme.WithAlpha(UITheme.TextSecondary, 100)
            };
            panel.Controls.Add(separador);

            // Tipo de movimiento
            Label lblTipo = new Label
            {
                Text = "TIPO DE MOVIMIENTO",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(20, 110),
                AutoSize = true
            };
            panel.Controls.Add(lblTipo);

            cboTipo = new ComboBox
            {
                Location = new Point(20, 132),
                Size = new Size(260, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = UITheme.FontRegular
            };
            UITheme.StyleComboBox(cboTipo);
            cboTipo.Items.AddRange(new string[] { "Entrada (Compra)", "Merma (Pérdida)", "Salida (Uso)", "Ajuste (Corrección)" });
            cboTipo.SelectedIndex = iniciarComoMerma ? 1 : 0;
            cboTipo.SelectedIndexChanged += (s, e) => ActualizarControlesTipo();
            panel.Controls.Add(cboTipo);

            // Cantidad
            Label lblCant = new Label
            {
                Text = "CANTIDAD",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(300, 110),
                AutoSize = true
            };
            panel.Controls.Add(lblCant);

            txtCantidad = new TextBox
            {
                Location = new Point(300, 132),
                Size = new Size(150, 28),
                Font = new Font("Segoe UI", 11)
            };
            UITheme.StyleTextBox(txtCantidad);
            txtCantidad.KeyPress += (s, e) => { if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar)) e.Handled = true; };
            txtCantidad.TextChanged += (s, e) => ActualizarPreview();
            panel.Controls.Add(txtCantidad);

            // Preview del nuevo stock
            lblNuevoStock = new Label
            {
                Text = "Nuevo stock: ingrese una cantidad",
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                ForeColor = UITheme.TextMuted,
                Location = new Point(20, 175),
                Size = new Size(430, 22),
                AutoSize = false
            };
            panel.Controls.Add(lblNuevoStock);

            Panel separador2 = new Panel
            {
                Location = new Point(20, 205),
                Size = new Size(430, 1),
                BackColor = UITheme.WithAlpha(UITheme.TextSecondary, 60)
            };
            panel.Controls.Add(separador2);

            // Motivo Merma (visible cuando Tipo == Merma)
            lblMotivoMerma = new Label
            {
                Text = "MOTIVO DE MERMA",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = UITheme.WarningColor,
                Location = new Point(20, 212),
                AutoSize = true
            };
            panel.Controls.Add(lblMotivoMerma);

            cboMotivoMerma = new ComboBox
            {
                Location = new Point(20, 232),
                Size = new Size(210, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = UITheme.FontRegular
            };
            UITheme.StyleComboBox(cboMotivoMerma);
            cboMotivoMerma.Items.AddRange(MermaService.MotivosDisponibles);
            cboMotivoMerma.SelectedIndex = 0;
            panel.Controls.Add(cboMotivoMerma);

            // Observación / Notas
            Label lblMotivo = new Label
            {
                Text = "OBSERVACIÓN / NOTAS",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(245, 212),
                AutoSize = true
            };
            panel.Controls.Add(lblMotivo);

            txtMotivo = new TextBox
            {
                Location = new Point(20, 268),
                Size = new Size(430, 48),
                Font = UITheme.FontRegular,
                Multiline = true
            };
            UITheme.StyleTextBox(txtMotivo);
            panel.Controls.Add(txtMotivo);

            // Info text
            Label lblInfo = new Label
            {
                Text = "• Entrada: suma stock  |  • Merma: descuenta stock y registra pérdida financiera\n• Ajuste: reemplaza stock exacto",
                Font = new Font("Segoe UI", 8),
                ForeColor = UITheme.TextMuted,
                Location = new Point(20, 326),
                Size = new Size(430, 40)
            };
            panel.Controls.Add(lblInfo);

            ActualizarControlesTipo();

            this.Controls.Add(panel);

            // Botones — centrados sobre la ventana (cliente ≈ 534px)
            // Total botones = 160+14+145 = 319px → inicio en (534-319)/2 ≈ 108
            int btnY = 515;
            RoundedButton btnGuardar = new RoundedButton
            {
                Text = "✔ GUARDAR",
                Location = new Point(108, btnY),
                Size = new Size(160, 44),
                ButtonColor = UITheme.SuccessColor,
                HoverColor = UITheme.LightenColor(UITheme.SuccessColor, 20),
                PressColor = UITheme.DarkenColor(UITheme.SuccessColor, 15),
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                Radius = 8,
                DialogResult = DialogResult.OK
            };
            btnGuardar.Click += BtnGuardar_Click;
            this.Controls.Add(btnGuardar);

            RoundedButton btnCancelar = new RoundedButton
            {
                Text = "✕ CANCELAR",
                Location = new Point(282, btnY),
                Size = new Size(145, 44),
                ButtonColor = UITheme.DangerColor,
                HoverColor = UITheme.LightenColor(UITheme.DangerColor, 20),
                PressColor = UITheme.DarkenColor(UITheme.DangerColor, 15),
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                Radius = 8,
                DialogResult = DialogResult.Cancel
            };
            btnCancelar.Click += (s, e) => this.DialogResult = DialogResult.Cancel;
            this.Controls.Add(btnCancelar);

            this.AcceptButton = btnGuardar;
            this.CancelButton = btnCancelar;
        }

        private void ActualizarControlesTipo()
        {
            bool esMerma = cboTipo.SelectedItem != null && cboTipo.SelectedItem.ToString().StartsWith("Merma");
            if (lblMotivoMerma != null) lblMotivoMerma.Visible = esMerma;
            if (cboMotivoMerma != null) cboMotivoMerma.Visible = esMerma;
            ActualizarPreview();
        }

        private void ActualizarPreview()
        {
            int cantidad;
            if (!int.TryParse(txtCantidad.Text, out cantidad) || cantidad <= 0)
            {
                lblNuevoStock.Text = "Nuevo stock: ingrese una cantidad";
                lblNuevoStock.ForeColor = UITheme.TextMuted;
                return;
            }

            string tipo = cboTipo.SelectedItem.ToString().Split(' ')[0];
            int nuevoStock = stockActual;

            if (tipo == "Entrada") nuevoStock += cantidad;
            else if (tipo == "Salida" || tipo == "Merma") nuevoStock -= cantidad;
            else if (tipo == "Ajuste") nuevoStock = cantidad;

            if (nuevoStock < 0)
            {
                lblNuevoStock.Text = string.Format("Nuevo stock: {0} — ¡No puede ser negativo!", nuevoStock);
                lblNuevoStock.ForeColor = UITheme.DangerColor;
            }
            else if (tipo == "Merma")
            {
                decimal perdida = costoUnitario * cantidad;
                lblNuevoStock.Text = string.Format("Nuevo stock: {0} u. (-{1})  |  Pérdida: {2:C0}",
                    nuevoStock, cantidad, perdida);
                lblNuevoStock.ForeColor = UITheme.DangerColor;
            }
            else
            {
                lblNuevoStock.Text = string.Format("Nuevo stock: {0} unidades  ({1}{2})",
                    nuevoStock,
                    nuevoStock > stockActual ? "+" : "",
                    nuevoStock - stockActual);
                lblNuevoStock.ForeColor = nuevoStock >= stockActual ? UITheme.SuccessColor : UITheme.WarningColor;
            }
        }

        private void BtnGuardar_Click(object sender, EventArgs e)
        {
            int cantidad;
            if (!int.TryParse(txtCantidad.Text, out cantidad) || cantidad <= 0)
            {
                MessageBox.Show("Ingrese una cantidad válida.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string tipo = cboTipo.SelectedItem.ToString().Split(' ')[0]; // Entrada, Merma, Salida, Ajuste
            if (tipo == "Merma")
            {
                try
                {
                    string motivoMerma = cboMotivoMerma.SelectedItem != null ? cboMotivoMerma.SelectedItem.ToString() : "Otro";
                    int userId = SesionActual.UsuarioActivo != null ? SesionActual.UsuarioActivo.IdUsuario : 1;
                    MermaService.RegistrarMerma(idProducto, cantidad, motivoMerma, txtMotivo.Text, userId);
                    this.DialogResult = DialogResult.OK;
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error al registrar merma: " + ex.Message, "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                return;
            }

            int nuevoStock = stockActual;

            if (tipo == "Entrada") nuevoStock += cantidad;
            else if (tipo == "Salida") nuevoStock -= cantidad;
            else if (tipo == "Ajuste") nuevoStock = cantidad;

            if (nuevoStock < 0)
            {
                MessageBox.Show("El stock no puede ser negativo.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            lock (DatabaseHelper.WriteLock)
            {
            using (var conn = DatabaseHelper.GetOpenConnection())
            {
                using (var trans = conn.BeginTransaction())
                {
                    try
                    {
                        int stockActualDb = stockActual;
                        using (var cmdGet = new SQLiteCommand("SELECT StockActual FROM Productos WHERE IdProducto = @id", conn, trans))
                        {
                            cmdGet.Parameters.AddWithValue("@id", idProducto);
                            object res = cmdGet.ExecuteScalar();
                            if (res != null && res != DBNull.Value)
                                stockActualDb = Convert.ToInt32(res);
                        }

                        if (tipo == "Entrada") nuevoStock = stockActualDb + cantidad;
                        else if (tipo == "Salida") nuevoStock = stockActualDb - cantidad;
                        else if (tipo == "Ajuste") nuevoStock = cantidad;

                        if (nuevoStock < 0)
                        {
                            trans.Rollback();
                            MessageBox.Show("El stock no puede ser negativo (Stock actual en BD: " + stockActualDb + ").", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }

                        string sqlUpdate = "UPDATE Productos SET StockActual = @stock WHERE IdProducto = @id";
                        using (var cmd = new SQLiteCommand(sqlUpdate, conn, trans))
                        {
                            cmd.Parameters.AddWithValue("@stock", nuevoStock);
                            cmd.Parameters.AddWithValue("@id", idProducto);
                            cmd.ExecuteNonQuery();
                        }

                        string sqlMov = @"INSERT INTO Movimientos_Inventario
                            (IdProducto, TipoMovimiento, Cantidad, StockAnterior, StockNuevo, Motivo, IdUsuario, FechaHora)
                            VALUES (@id, @tipo, @cant, @ant, @nue, @mot, @user, datetime('now', 'localtime'))";
                        using (var cmd = new SQLiteCommand(sqlMov, conn, trans))
                        {
                            cmd.Parameters.AddWithValue("@id", idProducto);
                            cmd.Parameters.AddWithValue("@tipo", tipo);
                            cmd.Parameters.AddWithValue("@cant", cantidad);
                            cmd.Parameters.AddWithValue("@ant", stockActualDb);
                            cmd.Parameters.AddWithValue("@nue", nuevoStock);
                            cmd.Parameters.AddWithValue("@mot", txtMotivo.Text);
                            cmd.Parameters.AddWithValue("@user", SesionActual.UsuarioActivo != null ? SesionActual.UsuarioActivo.IdUsuario : 1);
                            cmd.ExecuteNonQuery();
                        }

                        trans.Commit();

                        AuditoriaService.Registrar("Ajuste de Stock", "Inventario",
                            string.Format("Producto #{0} ({1}). Tipo: {2}, Cant: {3}, Stock: {4} -> {5}. Motivo: {6}",
                                idProducto, nombreProducto, tipo, cantidad, stockActualDb, nuevoStock, txtMotivo.Text));

                        this.DialogResult = DialogResult.OK;
                    }
                    catch (Exception ex)
                    {
                        trans.Rollback();
                        MessageBox.Show("Error: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
            }
        }
    }
}
