using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using SistemaPOS.Data;
using SistemaPOS.Helpers;
using SistemaPOS.Models;

namespace SistemaPOS.Services
{
    public static class ClienteService
    {
        public static Cliente BuscarPorRut(string rut)
        {
            if (string.IsNullOrWhiteSpace(rut))
                return null;

            string rutLimpio = RutHelper.Limpiar(rut);
            string sql = @"
                SELECT * FROM Clientes 
                WHERE REPLACE(REPLACE(UPPER(RUT), '.', ''), '-', '') = @rut
                LIMIT 1
            ";

            DataTable dt = DatabaseHelper.ExecuteQuery(sql, new SQLiteParameter[]
            {
                new SQLiteParameter("@rut", rutLimpio)
            });

            if (dt.Rows.Count == 0)
                return null;

            return MapearCliente(dt.Rows[0]);
        }

        public static List<Cliente> Buscar(string termino, int limite = 50)
        {
            List<Cliente> lista = new List<Cliente>();
            if (string.IsNullOrWhiteSpace(termino))
                return lista;

            string sql = @"
                SELECT * FROM Clientes 
                WHERE RUT LIKE @term OR RazonSocial LIKE @term OR Giro LIKE @term
                ORDER BY RazonSocial ASC
                LIMIT @limite
            ";

            DataTable dt = DatabaseHelper.ExecuteQuery(sql, new SQLiteParameter[]
            {
                new SQLiteParameter("@term", "%" + termino.Trim() + "%"),
                new SQLiteParameter("@limite", limite)
            });

            foreach (DataRow r in dt.Rows)
            {
                lista.Add(MapearCliente(r));
            }

            return lista;
        }

        public static int GuardarOActualizar(Cliente cliente)
        {
            if (cliente == null)
                throw new ArgumentNullException("cliente");

            if (string.IsNullOrWhiteSpace(cliente.RUT))
                throw new ArgumentException("El RUT del cliente es obligatorio.");

            if (string.IsNullOrWhiteSpace(cliente.RazonSocial))
                throw new ArgumentException("La Razón Social del cliente es obligatoria.");

            string rutFormateado = RutHelper.Formatear(cliente.RUT);

            // Verificar si ya existe
            Cliente existente = BuscarPorRut(cliente.RUT);

            if (existente == null)
            {
                string sqlInsert = @"
                    INSERT INTO Clientes (RUT, RazonSocial, Giro, Direccion, Comuna, Telefono, Email, FechaRegistro)
                    VALUES (@rut, @razon, @giro, @dir, @comuna, @tel, @email, CURRENT_TIMESTAMP);
                    SELECT last_insert_rowid();
                ";

                object result = DatabaseHelper.ExecuteScalar(sqlInsert, new SQLiteParameter[]
                {
                    new SQLiteParameter("@rut", rutFormateado),
                    new SQLiteParameter("@razon", cliente.RazonSocial.Trim()),
                    new SQLiteParameter("@giro", (object)cliente.Giro ?? DBNull.Value),
                    new SQLiteParameter("@dir", (object)cliente.Direccion ?? DBNull.Value),
                    new SQLiteParameter("@comuna", (object)cliente.Comuna ?? DBNull.Value),
                    new SQLiteParameter("@tel", (object)cliente.Telefono ?? DBNull.Value),
                    new SQLiteParameter("@email", (object)cliente.Email ?? DBNull.Value)
                });

                return Convert.ToInt32(result);
            }
            else
            {
                string sqlUpdate = @"
                    UPDATE Clientes SET
                        RazonSocial = @razon,
                        Giro = @giro,
                        Direccion = @dir,
                        Comuna = @comuna,
                        Telefono = @tel,
                        Email = @email
                    WHERE IdCliente = @id
                ";

                DatabaseHelper.ExecuteNonQuery(sqlUpdate, new SQLiteParameter[]
                {
                    new SQLiteParameter("@razon", cliente.RazonSocial.Trim()),
                    new SQLiteParameter("@giro", (object)cliente.Giro ?? DBNull.Value),
                    new SQLiteParameter("@dir", (object)cliente.Direccion ?? DBNull.Value),
                    new SQLiteParameter("@comuna", (object)cliente.Comuna ?? DBNull.Value),
                    new SQLiteParameter("@tel", (object)cliente.Telefono ?? DBNull.Value),
                    new SQLiteParameter("@email", (object)cliente.Email ?? DBNull.Value),
                    new SQLiteParameter("@id", existente.IdCliente)
                });

                return existente.IdCliente;
            }
        }

        private static Cliente MapearCliente(DataRow r)
        {
            return new Cliente
            {
                IdCliente = Convert.ToInt32(r["IdCliente"]),
                RUT = r["RUT"] != DBNull.Value ? r["RUT"].ToString() : "",
                RazonSocial = r["RazonSocial"] != DBNull.Value ? r["RazonSocial"].ToString() : "",
                Giro = r["Giro"] != DBNull.Value ? r["Giro"].ToString() : "",
                Direccion = r["Direccion"] != DBNull.Value ? r["Direccion"].ToString() : "",
                Comuna = r["Comuna"] != DBNull.Value ? r["Comuna"].ToString() : "",
                Telefono = r["Telefono"] != DBNull.Value ? r["Telefono"].ToString() : "",
                Email = r["Email"] != DBNull.Value ? r["Email"].ToString() : "",
                FechaRegistro = r["FechaRegistro"] != DBNull.Value ? Convert.ToDateTime(r["FechaRegistro"]) : DateTime.MinValue
            };
        }
    }
}
