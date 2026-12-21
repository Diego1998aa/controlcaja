using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using SistemaPOS.Data;

namespace SistemaPOS.Services
{
    public class InfoRespaldo
    {
        public string NombreArchivo { get; set; }
        public string RutaCompleta { get; set; }
        public DateTime FechaCreacion { get; set; }
        public long TamanoBytes { get; set; }
        public string TamanoFormateado
        {
            get
            {
                if (TamanoBytes < 1024) return TamanoBytes + " B";
                if (TamanoBytes < 1024 * 1024) return (TamanoBytes / 1024.0).ToString("N1") + " KB";
                return (TamanoBytes / (1024.0 * 1024.0)).ToString("N2") + " MB";
            }
        }
    }

    public static class BackupService
    {
        public static string ObtenerCarpetaConfigurada()
        {
            return DatabaseHelper.GetConfiguracion("Backup_CarpetaDestino");
        }

        public static void GuardarCarpetaDestino(string ruta)
        {
            DatabaseHelper.SetConfiguracion("Backup_CarpetaDestino", ruta != null ? ruta.Trim() : "");
        }

        public static string ObtenerDirectorioBackups()
        {
            string personalizada = ObtenerCarpetaConfigurada();
            if (!string.IsNullOrWhiteSpace(personalizada))
            {
                try
                {
                    if (!Directory.Exists(personalizada))
                        Directory.CreateDirectory(personalizada);
                    return personalizada;
                }
                catch { }
            }

            string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Backups");
            if (!Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
            return dir;
        }

        private static string ObtenerRutaBaseDatos()
        {
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "pos_database.db");
        }

        /// <summary>
        /// Crea una copia de seguridad en caliente (SQLite Online Backup API, segura en modo WAL)
        /// en la carpeta configurada (Google Drive/OneDrive o Backups local).
        /// </summary>
        public static string CrearRespaldo(string motivo = "Manual")
        {
            string dirBackups = ObtenerDirectorioBackups();
            string dbOriginal = ObtenerRutaBaseDatos();

            if (!File.Exists(dbOriginal))
            {
                throw new FileNotFoundException("No se encontró el archivo de base de datos para respaldar.", dbOriginal);
            }

            string timestamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
            string nombreArchivo = string.Format("pos_backup_{0}_{1}.db", motivo, timestamp);
            string rutaDestino = Path.Combine(dirBackups, nombreArchivo);

            DatabaseHelper.BackupDatabase(rutaDestino);

            // Limpieza automática preventiva (conservar últimos 30 días)
            try
            {
                LimpiarRespaldosAntiguos(30);
            }
            catch { }

            return rutaDestino;
        }

        /// <summary>
        /// Obtiene la lista de todos los respaldos existentes ordenados del más reciente al más antiguo.
        /// </summary>
        public static List<InfoRespaldo> ObtenerListaRespaldos()
        {
            List<InfoRespaldo> lista = new List<InfoRespaldo>();
            string dir = ObtenerDirectorioBackups();

            if (Directory.Exists(dir))
            {
                var archivos = Directory.GetFiles(dir, "pos_backup_*.db");
                foreach (var archivo in archivos)
                {
                    FileInfo fi = new FileInfo(archivo);
                    lista.Add(new InfoRespaldo
                    {
                        NombreArchivo = fi.Name,
                        RutaCompleta = fi.FullName,
                        FechaCreacion = fi.CreationTime,
                        TamanoBytes = fi.Length
                    });
                }
            }

            lista.Sort((a, b) => b.FechaCreacion.CompareTo(a.FechaCreacion));
            return lista;
        }

        /// <summary>
        /// Elimina respaldos que tengan más de X días de antigüedad.
        /// </summary>
        public static int LimpiarRespaldosAntiguos(int diasRetencion = 30)
        {
            int eliminados = 0;
            string dir = ObtenerDirectorioBackups();
            if (!Directory.Exists(dir)) return 0;

            DateTime limite = DateTime.Now.AddDays(-diasRetencion);
            var archivos = Directory.GetFiles(dir, "pos_backup_*.db");

            foreach (var archivo in archivos)
            {
                FileInfo fi = new FileInfo(archivo);
                if (fi.CreationTime < limite)
                {
                    try
                    {
                        File.Delete(archivo);
                        eliminados++;
                    }
                    catch { }
                }
            }

            return eliminados;
        }

        /// <summary>
        /// Abre la carpeta de respaldos en el Explorador de archivos de Windows.
        /// </summary>
        public static void AbrirCarpetaRespaldos()
        {
            string dir = ObtenerDirectorioBackups();
            Process.Start("explorer.exe", dir);
        }
    }
}
