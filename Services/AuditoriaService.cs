using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using SistemaPOS.Data;
using SistemaPOS.Models;

namespace SistemaPOS.Services
{
    public static class AuditoriaService
    {
        public static void Registrar(string accion, string modulo, string detalle)
        {
            try
            {
                int idUsuario = SesionActual.UsuarioActivo != null ? SesionActual.UsuarioActivo.IdUsuario : 0;
                string nombreUsuario = SesionActual.UsuarioActivo != null ? SesionActual.UsuarioActivo.NombreUsuario : "Sistema";

                string sql = @"
                    INSERT INTO Auditoria (IdUsuario, Usuario, Accion, Modulo, Detalle, FechaHora)
                    VALUES (@usuarioId, @usuario, @accion, @modulo, @detalle, CURRENT_TIMESTAMP);
                ";

                DatabaseHelper.ExecuteNonQuery(sql, new SQLiteParameter[]
                {
                    new SQLiteParameter("@usuarioId", idUsuario),
                    new SQLiteParameter("@usuario", nombreUsuario),
                    new SQLiteParameter("@accion", accion ?? ""),
                    new SQLiteParameter("@modulo", modulo ?? ""),
                    new SQLiteParameter("@detalle", detalle ?? "")
                });
            }
            catch { }
        }

        public static DataTable ObtenerHistorial(DateTime? inicio = null, DateTime? fin = null, string filtro = null)
        {
            string sql = @"
                SELECT 
                    IdAuditoria as 'ID',
                    STRFTIME('%d/%m/%Y %H:%M:%S', FechaHora) as 'Fecha/Hora',
                    Usuario,
                    Modulo as 'Módulo',
                    Accion as 'Acción',
                    Detalle
                FROM Auditoria
            ";

            List<string> condiciones = new List<string>();
            List<SQLiteParameter> prms = new List<SQLiteParameter>();

            if (inicio.HasValue && fin.HasValue)
            {
                condiciones.Add("FechaHora BETWEEN @inicio AND @fin");
                prms.Add(new SQLiteParameter("@inicio", inicio.Value.Date.ToString("yyyy-MM-dd 00:00:00")));
                prms.Add(new SQLiteParameter("@fin", fin.Value.Date.ToString("yyyy-MM-dd 23:59:59")));
            }

            if (!string.IsNullOrWhiteSpace(filtro))
            {
                condiciones.Add("(Usuario LIKE @f OR Modulo LIKE @f OR Accion LIKE @f OR Detalle LIKE @f)");
                prms.Add(new SQLiteParameter("@f", "%" + filtro.Trim() + "%"));
            }

            if (condiciones.Count > 0)
            {
                sql += " WHERE " + string.Join(" AND ", condiciones);
            }

            sql += " ORDER BY IdAuditoria DESC LIMIT 200";

            return DatabaseHelper.ExecuteQuery(sql, prms.ToArray());
        }
    }
}
