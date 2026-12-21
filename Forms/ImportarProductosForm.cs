using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using SistemaPOS.Data;
using SistemaPOS.Helpers;
using SistemaPOS.Models;

namespace SistemaPOS.Forms
{
    public class ImportarProductosForm : Form
    {
        private DataGridView dgvPreview;
        private Label lblTotalLeidos;
        private Label lblValidos;
        private Label lblErrores;
        private RoundedButton btnImportar;
        private List<ProductoImportado> listaImportar = new List<ProductoImportado>();

        private class ProductoImportado
        {
            public string CodigoBarras { get; set; }
            public string Nombre { get; set; }
            public decimal PrecioVenta { get; set; }
            public decimal PrecioCompra { get; set; }
            public int StockActual { get; set; }
            public int StockMinimo { get; set; }
            public string Categoria { get; set; }
            public bool EsValido { get; set; }
            public string Error { get; set; }
        }

        public ImportarProductosForm()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Text = "Importación Masiva de Productos (CSV / Excel)";
            this.Size = new Size(880, 640);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.BackColor = UITheme.DarkBackground;

            UITheme.ApplyTheme(this);

            // HEADER
            var header = UITheme.CrearHeaderBar(
                "📥  Importador Rápido de Productos (Excel / CSV)",
                "Cargue su catálogo masivo de productos desde una hoja de cálculo o archivo CSV");

            Panel pnlMain = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(20, 15, 20, 15),
                BackColor = UITheme.DarkBackground
            };
            this.Controls.Add(pnlMain);
            this.Controls.Add(header);

            // BARRA SUPERIOR DE ACCIONES (Seleccionar y Descargar Plantilla)
            Panel pnlAcciones = new Panel
            {
                Dock = DockStyle.Top,
                Height = 50,
                BackColor = UITheme.SurfaceColor,
                Padding = new Padding(12, 6, 12, 6)
            };

            RoundedButton btnSeleccionar = new RoundedButton
            {
                Text = "📂 SELECCIONAR ARCHIVO CSV...",
                Location = new Point(12, 6),
                Size = new Size(250, 38),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ButtonColor = UITheme.PrimaryColor,
                HoverColor = UITheme.LightenColor(UITheme.PrimaryColor, 20),
                PressColor = UITheme.DarkenColor(UITheme.PrimaryColor, 15),
                Radius = 7,
                Cursor = Cursors.Hand
            };
            btnSeleccionar.Click += BtnSeleccionar_Click;
            pnlAcciones.Controls.Add(btnSeleccionar);

            Button btnPlantilla = new Button
            {
                Text = "📄 Descargar Plantilla de Ejemplo",
                Location = new Point(275, 6),
                Size = new Size(220, 38),
                BackColor = Color.FromArgb(51, 65, 85),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnPlantilla.FlatAppearance.BorderColor = UITheme.BorderColor;
            btnPlantilla.Click += BtnPlantilla_Click;
            pnlAcciones.Controls.Add(btnPlantilla);

            pnlMain.Controls.Add(pnlAcciones);

            // KPIS DE RESUMEN
            Panel pnlKPIs = new Panel
            {
                Dock = DockStyle.Top,
                Height = 65,
                Padding = new Padding(0, 10, 0, 10)
            };

            lblTotalLeidos = CrearBadgeKPI("Total Leídos: 0", UITheme.TextSecondary, 0, pnlKPIs);
            lblValidos = CrearBadgeKPI("Válidos: 0", UITheme.SuccessColor, 180, pnlKPIs);
            lblErrores = CrearBadgeKPI("Con Errores: 0", UITheme.DangerColor, 340, pnlKPIs);

            pnlMain.Controls.Add(pnlKPIs);

            // GRID DE VISTA PREVIA
            dgvPreview = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = UITheme.PanelBackground,
                BorderStyle = BorderStyle.None,
                RowHeadersVisible = false,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };
            UITheme.StyleDataGridView(dgvPreview);

            dgvPreview.Columns.Add("Codigo", "Código Barras");
            dgvPreview.Columns.Add("Nombre", "Nombre Producto");
            dgvPreview.Columns.Add("PrecioVenta", "Precio Venta");
            dgvPreview.Columns.Add("PrecioCompra", "Precio Compra");
            dgvPreview.Columns.Add("Stock", "Stock Inicial");
            dgvPreview.Columns.Add("Categoria", "Categoría");
            dgvPreview.Columns.Add("Estado", "Validación");

            dgvPreview.Columns["Codigo"].Width = 120;
            dgvPreview.Columns["Nombre"].Width = 220;
            dgvPreview.Columns["PrecioVenta"].Width = 95;
            dgvPreview.Columns["PrecioCompra"].Width = 95;
            dgvPreview.Columns["Stock"].Width = 80;
            dgvPreview.Columns["Categoria"].Width = 110;

            pnlMain.Controls.Add(dgvPreview);

            // BARRA INFERIOR (Botón Importar y Cancelar)
            Panel pnlFooter = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 55,
                Padding = new Padding(0, 10, 0, 0)
            };

            btnImportar = new RoundedButton
            {
                Text = "✔ IMPORTAR AL INVENTARIO",
                Location = new Point(480, 10),
                Size = new Size(230, 42),
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                ButtonColor = UITheme.SuccessColor,
                HoverColor = UITheme.LightenColor(UITheme.SuccessColor, 20),
                PressColor = UITheme.DarkenColor(UITheme.SuccessColor, 15),
                Radius = 8,
                Cursor = Cursors.Hand,
                Enabled = false
            };
            btnImportar.Click += BtnImportar_Click;
            pnlFooter.Controls.Add(btnImportar);

            RoundedButton btnCerrar = new RoundedButton
            {
                Text = "✕ CANCELAR",
                Location = new Point(720, 10),
                Size = new Size(115, 42),
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                ButtonColor = UITheme.SurfaceColor,
                HoverColor = UITheme.LightenColor(UITheme.SurfaceColor, 20),
                PressColor = UITheme.DarkenColor(UITheme.SurfaceColor, 15),
                Radius = 8,
                DialogResult = DialogResult.Cancel
            };
            pnlFooter.Controls.Add(btnCerrar);

            pnlMain.Controls.Add(pnlFooter);
        }

        private Label CrearBadgeKPI(string texto, Color color, int x, Panel parent)
        {
            Label lbl = new Label
            {
                Text = texto,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                ForeColor = color,
                Location = new Point(x, 15),
                AutoSize = true
            };
            parent.Controls.Add(lbl);
            return lbl;
        }

        private void BtnPlantilla_Click(object sender, EventArgs e)
        {
            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Title = "Guardar Plantilla de Ejemplo";
                sfd.Filter = "Archivo CSV (*.csv)|*.csv";
                sfd.FileName = "plantilla_productos_pos.csv";

                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        var sb = new StringBuilder();
                        sb.AppendLine("CodigoBarras;Nombre;PrecioVenta;PrecioCompra;Stock;StockMinimo;Categoria");
                        sb.AppendLine("7801234567890;Bebida Cola 1.5L;1990;1350;24;5;Bebidas");
                        sb.AppendLine("7809876543210;Papas Fritas Corte Americano 150g;1490;950;15;3;Snacks");
                        sb.AppendLine("7801122334455;Galletas Chocolate 120g;850;520;30;6;Golosinas");
                        sb.AppendLine("7805566778899;Aceite Vegetal 900ml;2490;1850;18;4;Abarrotes");

                        File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
                        MessageBox.Show("Plantilla generada exitosamente en:\n" + sfd.FileName + "\n\nPuede abrirla en Excel, rellenar sus productos y luego importarla.", "Plantilla Lista", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Error al generar plantilla: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void BtnSeleccionar_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Title = "Seleccionar Archivo de Productos (CSV)";
                ofd.Filter = "Archivos CSV (*.csv;*.txt)|*.csv;*.txt|Todos los archivos (*.*)|*.*";

                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    ProcesarArchivoCSV(ofd.FileName);
                }
            }
        }

        private void ProcesarArchivoCSV(string rutaArchivo)
        {
            listaImportar.Clear();
            dgvPreview.Rows.Clear();

            try
            {
                // Detectar codificación
                string[] lineas = File.ReadAllLines(rutaArchivo, Encoding.Default);
                if (lineas.Length < 2)
                {
                    MessageBox.Show("El archivo está vacío o solo contiene la cabecera.", "Archivo Vacío", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // Detectar separador (; o ,)
                char separador = ';';
                if (!lineas[0].Contains(";") && lineas[0].Contains(","))
                {
                    separador = ',';
                }

                int validos = 0;
                int errores = 0;

                for (int i = 1; i < lineas.Length; i++)
                {
                    string linea = lineas[i].Trim();
                    if (string.IsNullOrWhiteSpace(linea)) continue;

                    string[] cols = linea.Split(separador);
                    if (cols.Length < 3) continue;

                    var prod = new ProductoImportado();
                    prod.CodigoBarras = cols[0].Trim().Replace("\"", "");
                    prod.Nombre = cols.Length > 1 ? cols[1].Trim().Replace("\"", "") : "";

                    decimal pVenta = 0;
                    if (cols.Length > 2) decimal.TryParse(cols[2].Trim().Replace("$", "").Replace(".", "").Replace(",", "."), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out pVenta);
                    prod.PrecioVenta = pVenta;

                    decimal pCompra = 0;
                    if (cols.Length > 3) decimal.TryParse(cols[3].Trim().Replace("$", "").Replace(".", "").Replace(",", "."), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out pCompra);
                    prod.PrecioCompra = pCompra;

                    int stock = 0;
                    if (cols.Length > 4) int.TryParse(cols[4].Trim(), out stock);
                    prod.StockActual = stock;

                    int min = 3;
                    if (cols.Length > 5) int.TryParse(cols[5].Trim(), out min);
                    prod.StockMinimo = min;

                    prod.Categoria = cols.Length > 6 ? cols[6].Trim().Replace("\"", "") : "General";

                    // Validación
                    if (string.IsNullOrWhiteSpace(prod.Nombre))
                    {
                        prod.EsValido = false;
                        prod.Error = "Falta Nombre";
                        errores++;
                    }
                    else if (prod.PrecioVenta <= 0)
                    {
                        prod.EsValido = false;
                        prod.Error = "Precio inválido";
                        errores++;
                    }
                    else
                    {
                        prod.EsValido = true;
                        prod.Error = "OK";
                        validos++;
                    }

                    listaImportar.Add(prod);

                    int idx = dgvPreview.Rows.Add(
                        prod.CodigoBarras,
                        prod.Nombre,
                        prod.PrecioVenta.ToString("C0"),
                        prod.PrecioCompra.ToString("C0"),
                        prod.StockActual,
                        prod.Categoria,
                        prod.Error
                    );

                    if (!prod.EsValido)
                    {
                        dgvPreview.Rows[idx].DefaultCellStyle.ForeColor = UITheme.DangerColor;
                    }
                }

                lblTotalLeidos.Text = string.Format("Total Leídos: {0}", listaImportar.Count);
                lblValidos.Text = string.Format("Válidos: {0}", validos);
                lblErrores.Text = string.Format("Con Errores: {0}", errores);

                btnImportar.Enabled = validos > 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al leer el archivo: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnImportar_Click(object sender, EventArgs e)
        {
            if (listaImportar.Count == 0) return;

            var confirm = MessageBox.Show(
                string.Format("¿Desea importar {0} productos al catálogo?\n\nSi un código de barra ya existe en el sistema, se actualizará su precio y stock.", listaImportar.FindAll(p => p.EsValido).Count),
                "Confirmar Importación",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (confirm != DialogResult.Yes) return;

            int insertados = 0;
            int actualizados = 0;

            using (var conn = DatabaseHelper.GetConnection())
            {
                conn.Open();
                using (var trans = conn.BeginTransaction())
                {
                    try
                    {
                        // Asegurar categorías
                        var categoriasMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                        using (var cmdCat = new SQLiteCommand("SELECT IdCategoria, NombreCategoria FROM Categorias", conn, trans))
                        using (var reader = cmdCat.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                categoriasMap[reader["NombreCategoria"].ToString()] = Convert.ToInt32(reader["IdCategoria"]);
                            }
                        }

                        foreach (var p in listaImportar)
                        {
                            if (!p.EsValido) continue;

                            // Resolver ID Categoría
                            int idCat = 1;
                            string catNombre = string.IsNullOrWhiteSpace(p.Categoria) ? "General" : p.Categoria.Trim();
                            if (categoriasMap.ContainsKey(catNombre))
                            {
                                idCat = categoriasMap[catNombre];
                            }
                            else
                            {
                                using (var cmdNewCat = new SQLiteCommand("INSERT INTO Categorias (NombreCategoria) VALUES (@nom); SELECT last_insert_rowid();", conn, trans))
                                {
                                    cmdNewCat.Parameters.AddWithValue("@nom", catNombre);
                                    idCat = Convert.ToInt32(cmdNewCat.ExecuteScalar());
                                    categoriasMap[catNombre] = idCat;
                                }
                            }

                            // Verificar si existe por código de barra
                            bool existe = false;
                            int idExistente = 0;
                            if (!string.IsNullOrEmpty(p.CodigoBarras))
                            {
                                using (var cmdCheck = new SQLiteCommand("SELECT IdProducto FROM Productos WHERE CodigoBarras = @cod", conn, trans))
                                {
                                    cmdCheck.Parameters.AddWithValue("@cod", p.CodigoBarras);
                                    var res = cmdCheck.ExecuteScalar();
                                    if (res != null && res != DBNull.Value)
                                    {
                                        existe = true;
                                        idExistente = Convert.ToInt32(res);
                                    }
                                }
                            }

                            if (existe)
                            {
                                string sqlUpd = @"UPDATE Productos 
                                                 SET Nombre = @nom, PrecioVenta = @pventa, PrecioCompra = @pcompra, 
                                                     StockActual = @stock, StockMinimo = @min, IdCategoria = @cat, Estado = 'Activo'
                                                 WHERE IdProducto = @id";
                                using (var cmdUpd = new SQLiteCommand(sqlUpd, conn, trans))
                                {
                                    cmdUpd.Parameters.AddWithValue("@nom", p.Nombre);
                                    cmdUpd.Parameters.AddWithValue("@pventa", p.PrecioVenta);
                                    cmdUpd.Parameters.AddWithValue("@pcompra", p.PrecioCompra);
                                    cmdUpd.Parameters.AddWithValue("@stock", p.StockActual);
                                    cmdUpd.Parameters.AddWithValue("@min", p.StockMinimo);
                                    cmdUpd.Parameters.AddWithValue("@cat", idCat);
                                    cmdUpd.Parameters.AddWithValue("@id", idExistente);
                                    cmdUpd.ExecuteNonQuery();
                                }
                                actualizados++;
                            }
                            else
                            {
                                string sqlIns = @"INSERT INTO Productos (CodigoBarras, SKU, Nombre, Descripcion, PrecioCompra, PrecioVenta, StockActual, StockMinimo, IdCategoria, Estado)
                                                 VALUES (@cod, '', @nom, '', @pcompra, @pventa, @stock, @min, @cat, 'Activo')";
                                using (var cmdIns = new SQLiteCommand(sqlIns, conn, trans))
                                {
                                    cmdIns.Parameters.AddWithValue("@cod", p.CodigoBarras ?? "");
                                    cmdIns.Parameters.AddWithValue("@nom", p.Nombre);
                                    cmdIns.Parameters.AddWithValue("@pcompra", p.PrecioCompra);
                                    cmdIns.Parameters.AddWithValue("@pventa", p.PrecioVenta);
                                    cmdIns.Parameters.AddWithValue("@stock", p.StockActual);
                                    cmdIns.Parameters.AddWithValue("@min", p.StockMinimo);
                                    cmdIns.Parameters.AddWithValue("@cat", idCat);
                                    cmdIns.ExecuteNonQuery();
                                }
                                insertados++;
                            }
                        }

                        trans.Commit();
                    }
                    catch (Exception ex)
                    {
                        trans.Rollback();
                        MessageBox.Show("Error durante la importación: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }
                }
            }

            MessageBox.Show(
                string.Format("¡Importación completada con éxito!\n\n• Nuevos productos insertados: {0}\n• Productos existentes actualizados: {1}", insertados, actualizados),
                "Importación Exitosa",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);

            this.DialogResult = DialogResult.OK;
            this.Close();
        }
    }
}
