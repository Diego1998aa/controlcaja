using System;
using System.Data;
using System.Data.SQLite;
using System.IO;

namespace SistemaPOS.Data
{
    public static class DatabaseHelper
    {
        private static string dbPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "pos_database.db");
        private static string connectionString = string.Format("Data Source={0};Version=3;BusyTimeout=5000;Journal Mode=Wal;Synchronous=Normal;Foreign Keys=True;", dbPath);
        public static readonly object WriteLock = new object();

        public static SQLiteConnection GetConnection()
        {
            return new SQLiteConnection(connectionString);
        }

        public static SQLiteConnection GetOpenConnection()
        {
            var conn = new SQLiteConnection(connectionString);
            conn.Open();
            ApplyPragmas(conn);
            return conn;
        }

        public static void ApplyPragmas(SQLiteConnection conn)
        {
            if (conn == null || conn.State != ConnectionState.Open) return;
            using (var cmd = new SQLiteCommand("PRAGMA journal_mode=WAL; PRAGMA busy_timeout=5000; PRAGMA synchronous=NORMAL; PRAGMA foreign_keys=ON;", conn))
            {
                cmd.ExecuteNonQuery();
            }
        }

        public static void ExecuteInWriteLock(Action action)
        {
            lock (WriteLock)
            {
                action();
            }
        }

        public static T ExecuteInWriteLock<T>(Func<T> action)
        {
            lock (WriteLock)
            {
                return action();
            }
        }

        public static void InitializeDatabase()
        {
            string dir = System.IO.Path.GetDirectoryName(dbPath);
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

            if (!File.Exists(dbPath))
            {
                string legacyPath = "pos_database.db";
                if (File.Exists(legacyPath))
                {
                    File.Copy(legacyPath, dbPath, true);
                }
                else
                {
                    SQLiteConnection.CreateFile(dbPath);
                    using (var conn = GetConnection())
                    {
                        conn.Open();
                        string sql = @"
                            CREATE TABLE IF NOT EXISTS Usuarios (
                                IdUsuario INTEGER PRIMARY KEY AUTOINCREMENT,
                                NombreUsuario TEXT UNIQUE,
                                Password TEXT,
                                NombreCompleto TEXT,
                                Rol TEXT,
                                Activo INTEGER DEFAULT 1,
                                FechaCreacion DATETIME DEFAULT CURRENT_TIMESTAMP,
                                UltimoAcceso DATETIME,
                                Salt TEXT,
                                PasswordHash TEXT
                            );
                            
                            CREATE TABLE IF NOT EXISTS Categorias (
                                IdCategoria INTEGER PRIMARY KEY AUTOINCREMENT,
                                NombreCategoria TEXT UNIQUE
                            );

                            CREATE TABLE IF NOT EXISTS Productos (
                                IdProducto INTEGER PRIMARY KEY AUTOINCREMENT,
                                CodigoBarras TEXT UNIQUE,
                                SKU TEXT,
                                Nombre TEXT NOT NULL,
                                Descripcion TEXT,
                                PrecioCompra DECIMAL(10,2),
                                PrecioVenta DECIMAL(10,2),
                                StockActual INTEGER DEFAULT 0,
                                StockMinimo INTEGER DEFAULT 5,
                                IdCategoria INTEGER,
                                Estado TEXT DEFAULT 'Activo',
                                FechaVencimiento TEXT,
                                Lote TEXT,
                                DiasAvisoVencimiento INTEGER DEFAULT 15,
                                FOREIGN KEY(IdCategoria) REFERENCES Categorias(IdCategoria)
                            );

                            CREATE TABLE IF NOT EXISTS Ventas (
                                IdVenta INTEGER PRIMARY KEY AUTOINCREMENT,
                                IdPedido INTEGER,
                                IdUsuarioCajero INTEGER,
                                FechaHora DATETIME DEFAULT CURRENT_TIMESTAMP,
                                Subtotal DECIMAL(10,2),
                                IVA DECIMAL(10,2),
                                Descuento DECIMAL(10,2) DEFAULT 0,
                                Total DECIMAL(10,2),
                                MetodoPago TEXT,
                                MontoRecibido DECIMAL(10,2),
                                MontoCambio DECIMAL(10,2),
                                Estado TEXT DEFAULT 'Completada',
                                FOREIGN KEY(IdUsuarioCajero) REFERENCES Usuarios(IdUsuario)
                            );

                            CREATE TABLE IF NOT EXISTS Detalle_Venta (
                                IdDetalle INTEGER PRIMARY KEY AUTOINCREMENT,
                                IdVenta INTEGER,
                                IdProducto INTEGER,
                                Cantidad INTEGER,
                                PrecioUnitario DECIMAL(10,2),
                                Subtotal DECIMAL(10,2),
                                FOREIGN KEY(IdVenta) REFERENCES Ventas(IdVenta),
                                FOREIGN KEY(IdProducto) REFERENCES Productos(IdProducto)
                            );

                            CREATE TABLE IF NOT EXISTS Pedidos (
                                IdPedido INTEGER PRIMARY KEY AUTOINCREMENT,
                                IdUsuarioVendedor INTEGER,
                                IdCliente INTEGER,
                                Fecha DATETIME DEFAULT CURRENT_TIMESTAMP,
                                Total DECIMAL(10,2),
                                Estado TEXT DEFAULT 'PENDIENTE',
                                FOREIGN KEY(IdUsuarioVendedor) REFERENCES Usuarios(IdUsuario)
                            );

                            CREATE TABLE IF NOT EXISTS Detalle_Pedido (
                                IdDetallePedido INTEGER PRIMARY KEY AUTOINCREMENT,
                                IdPedido INTEGER,
                                IdProducto INTEGER,
                                Cantidad INTEGER,
                                PrecioUnitario DECIMAL(10,2),
                                Subtotal DECIMAL(10,2),
                                FOREIGN KEY(IdPedido) REFERENCES Pedidos(IdPedido),
                                FOREIGN KEY(IdProducto) REFERENCES Productos(IdProducto)
                            );

                            CREATE TABLE IF NOT EXISTS Movimientos_Inventario (
                                IdMovimiento INTEGER PRIMARY KEY AUTOINCREMENT,
                                IdProducto INTEGER,
                                TipoMovimiento TEXT,
                                Cantidad INTEGER,
                                StockAnterior INTEGER,
                                StockNuevo INTEGER,
                                Motivo TEXT,
                                IdUsuario INTEGER,
                                FechaHora DATETIME DEFAULT CURRENT_TIMESTAMP,
                                FOREIGN KEY(IdProducto) REFERENCES Productos(IdProducto),
                                FOREIGN KEY(IdUsuario) REFERENCES Usuarios(IdUsuario)
                            );

                            INSERT OR IGNORE INTO Usuarios (NombreUsuario, Password, NombreCompleto, Rol) 
                            VALUES ('admin', '240be518fabd2724ddb6f04eeb1da5967448d7e831c08c8fa822809f74c720a9', 'Administrador', 'Supervisor');
                            
                            INSERT OR IGNORE INTO Categorias (NombreCategoria) VALUES ('General');
                            INSERT OR IGNORE INTO Categorias (NombreCategoria) VALUES ('Bebidas');
                            INSERT OR IGNORE INTO Categorias (NombreCategoria) VALUES ('Alimentos');
                            INSERT OR IGNORE INTO Categorias (NombreCategoria) VALUES ('Limpieza');
                            INSERT OR IGNORE INTO Categorias (NombreCategoria) VALUES ('Botillería / Alcoholes');
                            INSERT OR IGNORE INTO Categorias (NombreCategoria) VALUES ('Bebidas y Jugos');
                            INSERT OR IGNORE INTO Categorias (NombreCategoria) VALUES ('Panadería y Pastelería');
                            INSERT OR IGNORE INTO Categorias (NombreCategoria) VALUES ('Rotisería y Fiambrería');
                            INSERT OR IGNORE INTO Categorias (NombreCategoria) VALUES ('Lácteos y Refrigerados');
                            INSERT OR IGNORE INTO Categorias (NombreCategoria) VALUES ('Abarrotes / Despensa');
                            INSERT OR IGNORE INTO Categorias (NombreCategoria) VALUES ('Frutas y Verduras');
                            INSERT OR IGNORE INTO Categorias (NombreCategoria) VALUES ('Congelados');
                            INSERT OR IGNORE INTO Categorias (NombreCategoria) VALUES ('Snacks y Confites');
                            INSERT OR IGNORE INTO Categorias (NombreCategoria) VALUES ('Cigarros y Tabaco');
                            INSERT OR IGNORE INTO Categorias (NombreCategoria) VALUES ('Aseo y Limpieza');
                            INSERT OR IGNORE INTO Categorias (NombreCategoria) VALUES ('Cuidado Personal / Perfumería');
                            INSERT OR IGNORE INTO Categorias (NombreCategoria) VALUES ('Mascotas');
                            INSERT OR IGNORE INTO Categorias (NombreCategoria) VALUES ('Bazar / General');
                        ";
                        using (var cmd = new SQLiteCommand(sql, conn))
                        {
                            cmd.ExecuteNonQuery();
                        }
                    }
                }
            }
            EnsureMigrations();
            EnsureIndexes();
            EnableWalMode();
        }

        private static void EnsureIndexes()
        {
            try
            {
                ExecuteNonQuery(@"
                    CREATE INDEX IF NOT EXISTS idx_productos_codigo ON Productos(CodigoBarras);
                    CREATE INDEX IF NOT EXISTS idx_productos_nombre ON Productos(Nombre);
                    CREATE INDEX IF NOT EXISTS idx_productos_estado ON Productos(Estado);
                    CREATE INDEX IF NOT EXISTS idx_ventas_turno ON Ventas(IdTurno);
                    CREATE INDEX IF NOT EXISTS idx_ventas_fecha ON Ventas(FechaHora);
                    CREATE INDEX IF NOT EXISTS idx_detalle_venta_idventa ON Detalle_Venta(IdVenta);
                    CREATE INDEX IF NOT EXISTS idx_pedidos_estado_fecha ON Pedidos(Estado, Fecha);
                    CREATE INDEX IF NOT EXISTS idx_movimientos_prod ON Movimientos_Inventario(IdProducto);
                ");
            }
            catch { }
        }

        private static void EnableWalMode()
        {
            try
            {
                ExecuteNonQuery("PRAGMA journal_mode=WAL; PRAGMA busy_timeout=5000; PRAGMA synchronous=NORMAL; PRAGMA foreign_keys=ON;");
            }
            catch { }
        }

        public static DataTable ExecuteQuery(string query, SQLiteParameter[] parameters = null)
        {
            using (var conn = GetOpenConnection())
            {
                using (var cmd = new SQLiteCommand(query, conn))
                {
                    if (parameters != null) cmd.Parameters.AddRange(parameters);
                    using (var adapter = new SQLiteDataAdapter(cmd))
                    {
                        DataTable dt = new DataTable();
                        adapter.Fill(dt);
                        return dt;
                    }
                }
            }
        }

        public static int ExecuteNonQuery(string query, SQLiteParameter[] parameters = null)
        {
            lock (WriteLock)
            {
                using (var conn = GetOpenConnection())
                {
                    using (var cmd = new SQLiteCommand(query, conn))
                    {
                        if (parameters != null) cmd.Parameters.AddRange(parameters);
                        return cmd.ExecuteNonQuery();
                    }
                }
            }
        }

        public static bool ColumnaExiste(string tabla, string columna)
        {
            DataTable cols = ExecuteQuery(string.Format("PRAGMA table_info({0})", tabla));
            foreach (DataRow r in cols.Rows)
            {
                if (string.Equals(r["name"].ToString(), columna, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        public static int ObtenerSchemaVersion()
        {
            try
            {
                object res = ExecuteScalar("PRAGMA user_version;");
                return res != null ? Convert.ToInt32(res) : 0;
            }
            catch { return 0; }
        }

        private static void EnsureMigrations()
        {
            try
            {
                int schemaVersion = ObtenerSchemaVersion();
                if (schemaVersion < 1)
                {
                DataTable ucols = ExecuteQuery("PRAGMA table_info(Usuarios)");
                bool hasSalt = false, hasHash = false;
                foreach (DataRow r in ucols.Rows)
                {
                    var name = r["name"].ToString();
                    if (name == "Salt") hasSalt = true;
                    if (name == "PasswordHash") hasHash = true;
                }
                if (!hasSalt) ExecuteNonQuery("ALTER TABLE Usuarios ADD COLUMN Salt TEXT");
                if (!hasHash) ExecuteNonQuery("ALTER TABLE Usuarios ADD COLUMN PasswordHash TEXT");

                DataTable pcols = ExecuteQuery("PRAGMA table_info(Productos)");
                bool hasEstado = false;
                bool hasFechaVenc = false;
                bool hasLote = false;
                bool hasDiasAviso = false;

                foreach (DataRow r in pcols.Rows)
                {
                    var name = r["name"].ToString();
                    if (name == "Estado") hasEstado = true;
                    if (name == "FechaVencimiento") hasFechaVenc = true;
                    if (name == "Lote") hasLote = true;
                    if (name == "DiasAvisoVencimiento") hasDiasAviso = true;
                }
                if (!hasEstado)
                {
                    ExecuteNonQuery("ALTER TABLE Productos ADD COLUMN Estado TEXT DEFAULT 'Activo'");
                    ExecuteNonQuery("UPDATE Productos SET Estado = 'Activo' WHERE Estado IS NULL");
                }
                if (!hasFechaVenc)
                {
                    ExecuteNonQuery("ALTER TABLE Productos ADD COLUMN FechaVencimiento TEXT");
                }
                if (!hasLote)
                {
                    ExecuteNonQuery("ALTER TABLE Productos ADD COLUMN Lote TEXT");
                }
                if (!hasDiasAviso)
                {
                    ExecuteNonQuery("ALTER TABLE Productos ADD COLUMN DiasAvisoVencimiento INTEGER DEFAULT 15");
                }

                DataTable vcols = ExecuteQuery("PRAGMA table_info(Ventas)");
                bool hasNumeroVoucher = false;
                bool hasIdPedido = false;
                bool hasIdTurno = false;
                bool hasTipoDocumento = false;
                bool hasIdCliente = false;
                bool hasRUTCliente = false;
                bool hasRazonSocialCliente = false;
                bool hasGiroCliente = false;
                bool hasDireccionCliente = false;
                bool hasComunaCliente = false;
                bool hasMontoEfectivo = false;
                bool hasMontoTarjeta = false;
                bool hasMontoTransferencia = false;
                bool hasComprobanteTransferencia = false;

                foreach (DataRow r in vcols.Rows)
                {
                    var name = r["name"].ToString();
                    if (name == "NumeroVoucher") hasNumeroVoucher = true;
                    if (name == "IdPedido") hasIdPedido = true;
                    if (name == "IdTurno") hasIdTurno = true;
                    if (name == "TipoDocumento") hasTipoDocumento = true;
                    if (name == "IdCliente") hasIdCliente = true;
                    if (name == "RUTCliente") hasRUTCliente = true;
                    if (name == "RazonSocialCliente") hasRazonSocialCliente = true;
                    if (name == "GiroCliente") hasGiroCliente = true;
                    if (name == "DireccionCliente") hasDireccionCliente = true;
                    if (name == "ComunaCliente") hasComunaCliente = true;
                    if (name == "MontoEfectivo") hasMontoEfectivo = true;
                    if (name == "MontoTarjeta") hasMontoTarjeta = true;
                    if (name == "MontoTransferencia") hasMontoTransferencia = true;
                    if (name == "ComprobanteTransferencia") hasComprobanteTransferencia = true;
                }
                if (!hasNumeroVoucher) ExecuteNonQuery("ALTER TABLE Ventas ADD COLUMN NumeroVoucher TEXT");
                if (!hasIdPedido) ExecuteNonQuery("ALTER TABLE Ventas ADD COLUMN IdPedido INTEGER");
                if (!hasIdTurno) ExecuteNonQuery("ALTER TABLE Ventas ADD COLUMN IdTurno INTEGER");
                if (!hasTipoDocumento) ExecuteNonQuery("ALTER TABLE Ventas ADD COLUMN TipoDocumento TEXT DEFAULT 'Boleta'");
                if (!hasIdCliente) ExecuteNonQuery("ALTER TABLE Ventas ADD COLUMN IdCliente INTEGER");
                if (!hasRUTCliente) ExecuteNonQuery("ALTER TABLE Ventas ADD COLUMN RUTCliente TEXT");
                if (!hasRazonSocialCliente) ExecuteNonQuery("ALTER TABLE Ventas ADD COLUMN RazonSocialCliente TEXT");
                if (!hasGiroCliente) ExecuteNonQuery("ALTER TABLE Ventas ADD COLUMN GiroCliente TEXT");
                if (!hasDireccionCliente) ExecuteNonQuery("ALTER TABLE Ventas ADD COLUMN DireccionCliente TEXT");
                if (!hasComunaCliente) ExecuteNonQuery("ALTER TABLE Ventas ADD COLUMN ComunaCliente TEXT");
                if (!hasMontoEfectivo) ExecuteNonQuery("ALTER TABLE Ventas ADD COLUMN MontoEfectivo DECIMAL(10,2) DEFAULT 0");
                if (!hasMontoTarjeta) ExecuteNonQuery("ALTER TABLE Ventas ADD COLUMN MontoTarjeta DECIMAL(10,2) DEFAULT 0");
                if (!hasMontoTransferencia) ExecuteNonQuery("ALTER TABLE Ventas ADD COLUMN MontoTransferencia DECIMAL(10,2) DEFAULT 0");
                if (!hasComprobanteTransferencia) ExecuteNonQuery("ALTER TABLE Ventas ADD COLUMN ComprobanteTransferencia TEXT");

                // Migración para Tabla de Clientes (Facturación DTE)
                ExecuteNonQuery(@"
                    CREATE TABLE IF NOT EXISTS Clientes (
                        IdCliente INTEGER PRIMARY KEY AUTOINCREMENT,
                        RUT TEXT UNIQUE,
                        RazonSocial TEXT NOT NULL,
                        Giro TEXT,
                        Direccion TEXT,
                        Comuna TEXT,
                        Telefono TEXT,
                        Email TEXT,
                        FechaRegistro DATETIME DEFAULT CURRENT_TIMESTAMP
                    );

                    CREATE TABLE IF NOT EXISTS Auditoria (
                        IdAuditoria INTEGER PRIMARY KEY AUTOINCREMENT,
                        IdUsuario INTEGER,
                        Usuario TEXT,
                        Accion TEXT NOT NULL,
                        Modulo TEXT NOT NULL,
                        Detalle TEXT,
                        FechaHora DATETIME DEFAULT CURRENT_TIMESTAMP
                    );
                ");

                DataTable pedCols = ExecuteQuery("PRAGMA table_info(Pedidos)");
                bool hasNota = false;
                foreach (DataRow r in pedCols.Rows)
                {
                    if (r["name"].ToString() == "Nota") hasNota = true;
                }
                if (!hasNota)
                {
                    ExecuteNonQuery("ALTER TABLE Pedidos ADD COLUMN Nota TEXT");
                }

                // Migración para Control y Arqueo de Caja (Turnos y Movimientos)
                ExecuteNonQuery(@"
                    CREATE TABLE IF NOT EXISTS Turnos_Caja (
                        IdTurno INTEGER PRIMARY KEY AUTOINCREMENT,
                        IdUsuario INTEGER NOT NULL,
                        FechaApertura DATETIME DEFAULT CURRENT_TIMESTAMP,
                        FechaCierre DATETIME,
                        MontoInicial DECIMAL(10,2) NOT NULL,
                        TotalVentasEfectivo DECIMAL(10,2) DEFAULT 0,
                        TotalVentasTarjeta DECIMAL(10,2) DEFAULT 0,
                        TotalVentasTransferencia DECIMAL(10,2) DEFAULT 0,
                        TotalIngresos DECIMAL(10,2) DEFAULT 0,
                        TotalEgresos DECIMAL(10,2) DEFAULT 0,
                        EfectivoEsperado DECIMAL(10,2) DEFAULT 0,
                        EfectivoReal DECIMAL(10,2),
                        Diferencia DECIMAL(10,2) DEFAULT 0,
                        Estado TEXT DEFAULT 'ABIERTO',
                        Observaciones TEXT,
                        FOREIGN KEY(IdUsuario) REFERENCES Usuarios(IdUsuario)
                    );

                    CREATE TABLE IF NOT EXISTS Movimientos_Caja (
                        IdMovimientoCaja INTEGER PRIMARY KEY AUTOINCREMENT,
                        IdTurno INTEGER NOT NULL,
                        IdUsuario INTEGER NOT NULL,
                        Tipo TEXT NOT NULL,
                        Monto DECIMAL(10,2) NOT NULL,
                        Motivo TEXT NOT NULL,
                        FechaHora DATETIME DEFAULT CURRENT_TIMESTAMP,
                        FOREIGN KEY(IdTurno) REFERENCES Turnos_Caja(IdTurno),
                        FOREIGN KEY(IdUsuario) REFERENCES Usuarios(IdUsuario)
                    );
                ");

                // Migración para tablas de Pedidos
                ExecuteNonQuery(@"
                    CREATE TABLE IF NOT EXISTS Pedidos (
                        IdPedido INTEGER PRIMARY KEY AUTOINCREMENT,
                        IdUsuarioVendedor INTEGER,
                        IdCliente INTEGER,
                        Fecha DATETIME DEFAULT CURRENT_TIMESTAMP,
                        Total DECIMAL(10,2),
                        Estado TEXT DEFAULT 'PENDIENTE',
                        FOREIGN KEY(IdUsuarioVendedor) REFERENCES Usuarios(IdUsuario)
                    );

                    CREATE TABLE IF NOT EXISTS Detalle_Pedido (
                        IdDetallePedido INTEGER PRIMARY KEY AUTOINCREMENT,
                        IdPedido INTEGER,
                        IdProducto INTEGER,
                        Cantidad INTEGER,
                        PrecioUnitario DECIMAL(10,2),
                        Subtotal DECIMAL(10,2),
                        FOREIGN KEY(IdPedido) REFERENCES Pedidos(IdPedido),
                        FOREIGN KEY(IdProducto) REFERENCES Productos(IdProducto)
                    );
                ");

                // Migración para Tabla de Configuración
                ExecuteNonQuery(@"
                    CREATE TABLE IF NOT EXISTS Configuracion (
                        Clave TEXT PRIMARY KEY,
                        Valor TEXT
                    )
                ");

                // Datos por defecto si no existen
                var count = ExecuteScalar("SELECT COUNT(*) FROM Configuracion");
                if (Convert.ToInt32(count) == 0)
                {
                    ExecuteNonQuery("INSERT INTO Configuracion (Clave, Valor) VALUES ('NombreEmpresa', 'ZyncPOS')");
                    ExecuteNonQuery("INSERT INTO Configuracion (Clave, Valor) VALUES ('RUT', '11.111.111-1')");
                    ExecuteNonQuery("INSERT INTO Configuracion (Clave, Valor) VALUES ('Direccion', 'Calle Principal #123, Ciudad')");
                    ExecuteNonQuery("INSERT INTO Configuracion (Clave, Valor) VALUES ('Telefono', '+56 9 1234 5678')");
                    ExecuteNonQuery("INSERT INTO Configuracion (Clave, Valor) VALUES ('Giro', 'Venta al por menor')");
                    ExecuteNonQuery("INSERT INTO Configuracion (Clave, Valor) VALUES ('ModoControlInterno', '1')");
                }
                else
                {
                    ExecuteNonQuery("UPDATE Configuracion SET Valor = 'ZyncPOS' WHERE Clave = 'NombreEmpresa' AND Valor = 'Mi Empresa S.A.'");
                }

                // Migración de roles antiguos a nuevos (Cajero -> Cajera)
                var usuariosConRolAntiguo = ExecuteQuery("SELECT IdUsuario, Rol FROM Usuarios WHERE Rol = 'Cajero'");
                if (usuariosConRolAntiguo.Rows.Count > 0)
                {
                    // Por defecto, convertir "Cajero" antiguo a "Cajera" nuevo
                    // El administrador puede ajustar luego si algunos deben ser "Vendedor"
                    foreach (DataRow row in usuariosConRolAntiguo.Rows)
                    {
                        int id = Convert.ToInt32(row["IdUsuario"]);
                        ExecuteNonQuery("UPDATE Usuarios SET Rol = 'Cajera' WHERE IdUsuario = @id",
                            new SQLiteParameter[] { new SQLiteParameter("@id", id) });
                    }

                    // Mostrar notificación al usuario (solo una vez)
                    var migracionRealizada = ExecuteScalar("SELECT Valor FROM Configuracion WHERE Clave = 'MigracionRolesRealizada'");
                    if (migracionRealizada == null)
                    {
                        ExecuteNonQuery("INSERT INTO Configuracion (Clave, Valor) VALUES ('MigracionRolesRealizada', 'Si')");
                        System.Windows.Forms.MessageBox.Show(
                            "Se han actualizado los roles de usuario.\n" +
                            "Los usuarios 'Cajero' ahora son 'Cajera'.\n" +
                            "Los nuevos roles disponibles son: Vendedor, Cajera, Supervisor.\n" +
                            "Puede ajustar los roles desde el módulo de Usuarios.",
                            "Migración de Roles",
                            System.Windows.Forms.MessageBoxButtons.OK,
                            System.Windows.Forms.MessageBoxIcon.Information
                        );
                    }
                }

                ExecuteNonQuery("PRAGMA user_version = 1;");
                }

                if (schemaVersion < 2)
                {
                    ExecuteNonQuery(@"
                        CREATE TABLE IF NOT EXISTS Mermas (
                            IdMerma INTEGER PRIMARY KEY AUTOINCREMENT,
                            ProductoId INTEGER NOT NULL,
                            Cantidad INTEGER NOT NULL,
                            CostoUnitario DECIMAL(10,2) NOT NULL DEFAULT 0,
                            CostoTotalPerdido DECIMAL(10,2) NOT NULL DEFAULT 0,
                            Motivo TEXT NOT NULL,
                            Observacion TEXT,
                            UsuarioId INTEGER,
                            Fecha DATETIME DEFAULT CURRENT_TIMESTAMP,
                            FOREIGN KEY(ProductoId) REFERENCES Productos(IdProducto),
                            FOREIGN KEY(UsuarioId) REFERENCES Usuarios(IdUsuario)
                        );
                        CREATE INDEX IF NOT EXISTS idx_mermas_fecha ON Mermas(Fecha);
                        CREATE INDEX IF NOT EXISTS idx_mermas_prod ON Mermas(ProductoId);

                        INSERT OR IGNORE INTO Configuracion (Clave, Valor) VALUES ('Vencimiento_DiasAlertaUrgente', '7');
                        INSERT OR IGNORE INTO Configuracion (Clave, Valor) VALUES ('Vencimiento_DiasAlertaPreventiva', '15');
                        INSERT OR IGNORE INTO Configuracion (Clave, Valor) VALUES ('Balanza_PrefijosPesables', '20,21,22,23,24,25,26,27,28,29');
                        INSERT OR IGNORE INTO Configuracion (Clave, Valor) VALUES ('Balanza_Modo', 'Peso');
                        INSERT OR IGNORE INTO Configuracion (Clave, Valor) VALUES ('Seguridad_ArqueoCiego', '1');
                        INSERT OR IGNORE INTO Configuracion (Clave, Valor) VALUES ('Seguridad_AuthEliminarItem', '1');
                        INSERT OR IGNORE INTO Configuracion (Clave, Valor) VALUES ('Seguridad_AuthDescuentoManual', '1');
                        INSERT OR IGNORE INTO Configuracion (Clave, Valor) VALUES ('Seguridad_AuthAnularPedido', '1');
                    ");
                    ExecuteNonQuery("PRAGMA user_version = 2;");
                }

                if (schemaVersion < 3)
                {
                    if (!ColumnaExiste("Usuarios", "Pin"))
                        ExecuteNonQuery("ALTER TABLE Usuarios ADD COLUMN Pin TEXT");
                    if (!ColumnaExiste("Usuarios", "CodigoCredencial"))
                        ExecuteNonQuery("ALTER TABLE Usuarios ADD COLUMN CodigoCredencial TEXT");

                    if (!ColumnaExiste("Pedidos", "Puesto"))
                        ExecuteNonQuery("ALTER TABLE Pedidos ADD COLUMN Puesto TEXT");
                    if (!ColumnaExiste("Pedidos", "CantidadItems"))
                        ExecuteNonQuery("ALTER TABLE Pedidos ADD COLUMN CantidadItems INTEGER DEFAULT 0");

                    ExecuteNonQuery("INSERT OR IGNORE INTO Configuracion (Clave, Valor) VALUES ('Tablets_InactividadSegundos', '120');");
                    ExecuteNonQuery("PRAGMA user_version = 3;");
                }

                if (schemaVersion < 4)
                {
                    ExecuteNonQuery("INSERT OR IGNORE INTO Configuracion (Clave, Valor) VALUES ('ModoControlInterno', '1');");
                    ExecuteNonQuery("PRAGMA user_version = 4;");
                }

                if (schemaVersion < 5)
                {
                    ExecuteNonQuery(@"
                        INSERT OR IGNORE INTO Categorias (NombreCategoria) VALUES ('Botillería / Alcoholes');
                        INSERT OR IGNORE INTO Categorias (NombreCategoria) VALUES ('Bebidas y Jugos');
                        INSERT OR IGNORE INTO Categorias (NombreCategoria) VALUES ('Panadería y Pastelería');
                        INSERT OR IGNORE INTO Categorias (NombreCategoria) VALUES ('Rotisería y Fiambrería');
                        INSERT OR IGNORE INTO Categorias (NombreCategoria) VALUES ('Lácteos y Refrigerados');
                        INSERT OR IGNORE INTO Categorias (NombreCategoria) VALUES ('Abarrotes / Despensa');
                        INSERT OR IGNORE INTO Categorias (NombreCategoria) VALUES ('Frutas y Verduras');
                        INSERT OR IGNORE INTO Categorias (NombreCategoria) VALUES ('Congelados');
                        INSERT OR IGNORE INTO Categorias (NombreCategoria) VALUES ('Snacks y Confites');
                        INSERT OR IGNORE INTO Categorias (NombreCategoria) VALUES ('Cigarros y Tabaco');
                        INSERT OR IGNORE INTO Categorias (NombreCategoria) VALUES ('Aseo y Limpieza');
                        INSERT OR IGNORE INTO Categorias (NombreCategoria) VALUES ('Cuidado Personal / Perfumería');
                        INSERT OR IGNORE INTO Categorias (NombreCategoria) VALUES ('Mascotas');
                        INSERT OR IGNORE INTO Categorias (NombreCategoria) VALUES ('Bazar / General');
                    ");
                    ExecuteNonQuery("PRAGMA user_version = 5;");
                }
            }
            catch { }
        }

        public static string GetConfiguracion(string clave)
        {
            try
            {
                var result = ExecuteScalar("SELECT Valor FROM Configuracion WHERE Clave = @clave", 
                    new SQLiteParameter[] { new SQLiteParameter("@clave", clave) });
                return result != null ? result.ToString() : "";
            }
            catch { return ""; }
        }

        public static void SetConfiguracion(string clave, string valor)
        {
            string sql = "INSERT OR REPLACE INTO Configuracion (Clave, Valor) VALUES (@clave, @valor)";
            ExecuteNonQuery(sql, new SQLiteParameter[] { 
                new SQLiteParameter("@clave", clave),
                new SQLiteParameter("@valor", valor)
            });
        }

        public static int GetConfigInt(string clave, int defaultValue)
        {
            string val = GetConfiguracion(clave);
            int parsed;
            return int.TryParse(val, out parsed) ? parsed : defaultValue;
        }

        public static decimal GetConfigDecimal(string clave, decimal defaultValue)
        {
            string val = GetConfiguracion(clave);
            decimal parsed;
            return decimal.TryParse(val, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out parsed)
                ? parsed
                : (decimal.TryParse(val, out parsed) ? parsed : defaultValue);
        }

        public static bool GetConfigBool(string clave, bool defaultValue)
        {
            string val = GetConfiguracion(clave);
            if (string.IsNullOrEmpty(val)) return defaultValue;
            return val == "1" || val.Equals("true", StringComparison.OrdinalIgnoreCase);
        }

        public static bool EsModoControlInterno()
        {
            return GetConfigBool("ModoControlInterno", true);
        }

        public static decimal ObtenerTasaIVA()
        {
            decimal pct = GetConfigDecimal("IVA_Porcentaje", 19m);
            if (pct < 0m) pct = 0m;
            if (pct > 50m) pct = 50m;
            return pct / 100m;
        }

        public static int ObtenerPuertoTablets()
        {
            int p = GetConfigInt("Tablets_Puerto", 5000);
            return (p >= 1024 && p <= 65535) ? p : 5000;
        }

        public static object ExecuteScalar(string query, SQLiteParameter[] parameters = null)
        {
            lock (WriteLock)
            {
                using (var conn = GetOpenConnection())
                {
                    using (var cmd = new SQLiteCommand(query, conn))
                    {
                        if (parameters != null) cmd.Parameters.AddRange(parameters);
                        return cmd.ExecuteScalar();
                    }
                }
            }
        }

        public static void BackupDatabase(string destinationPath)
        {
            string destDir = Path.GetDirectoryName(destinationPath);
            if (!string.IsNullOrEmpty(destDir) && !Directory.Exists(destDir))
                Directory.CreateDirectory(destDir);

            using (var source = GetOpenConnection())
            using (var destination = new SQLiteConnection(string.Format("Data Source={0};Version=3;", destinationPath)))
            {
                destination.Open();
                source.BackupDatabase(destination, "main", "main", -1, null, 0);
            }
        }
    }
}
