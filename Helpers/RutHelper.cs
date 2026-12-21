using System;
using System.Text.RegularExpressions;

namespace SistemaPOS.Helpers
{
    public static class RutHelper
    {
        /// <summary>
        /// Limpia el RUT eliminando puntos, guiones y espacios en blanco.
        /// Convierte la letra 'k' a mayúscula.
        /// </summary>
        public static string Limpiar(string rut)
        {
            if (string.IsNullOrWhiteSpace(rut))
                return string.Empty;

            rut = rut.Replace(".", "").Replace("-", "").Trim().ToUpperInvariant();
            return Regex.Replace(rut, @"[^0-9K]", "");
        }

        /// <summary>
        /// Valida si un RUT chileno es válido utilizando el algoritmo oficial de Módulo 11.
        /// </summary>
        public static bool Validar(string rut)
        {
            rut = Limpiar(rut);

            // Longitud mínima en Chile: 1 dígito + DV (ej. 1-9) -> 2 caracteres
            // Longitud máxima: 8 dígitos + DV (ej. 99.999.999-9) -> 9 caracteres
            if (rut.Length < 2 || rut.Length > 9)
                return false;

            string cuerpo = rut.Substring(0, rut.Length - 1);
            char dv = rut[rut.Length - 1];

            int rutNumerico;
            if (!int.TryParse(cuerpo, out rutNumerico))
                return false;

            char dvCalculado = CalcularDigitoVerificador(rutNumerico);
            return dv == dvCalculado;
        }

        /// <summary>
        /// Calcula el dígito verificador correspondiente a un número de RUT mediante Módulo 11.
        /// </summary>
        public static char CalcularDigitoVerificador(int rut)
        {
            int suma = 0;
            int factor = 2;

            while (rut > 0)
            {
                suma += (rut % 10) * factor;
                rut /= 10;
                factor = (factor == 7) ? 2 : factor + 1;
            }

            int resto = suma % 11;
            int resultado = 11 - resto;

            if (resultado == 11)
                return '0';
            if (resultado == 10)
                return 'K';

            return resultado.ToString()[0];
        }

        /// <summary>
        /// Formatea un RUT al estándar chileno: 12.345.678-9
        /// Si no es válido o está incompleto, devuelve el texto limpio o con guión.
        /// </summary>
        public static string Formatear(string rut)
        {
            rut = Limpiar(rut);

            if (rut.Length < 2)
                return rut;

            string cuerpo = rut.Substring(0, rut.Length - 1);
            char dv = rut[rut.Length - 1];

            long numero;
            if (long.TryParse(cuerpo, out numero))
            {
                return string.Format("{0:N0}-{1}", numero, dv).Replace(",", ".");
            }

            return string.Format("{0}-{1}", cuerpo, dv);
        }
    }
}
