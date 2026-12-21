using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Text;
using System.Threading;
using SistemaPOS.Data;

namespace SistemaPOS.Services
{
    public class TransbankRespuestaVenta
    {
        public bool Exitosa { get; set; }
        public string MensajeRespuesta { get; set; }
        public string CodigoRespuesta { get; set; }
        public decimal Monto { get; set; }
        public string Ultimos4Digitos { get; set; }
        public string CodigoAutorizacion { get; set; }
        public string NumeroOperacion { get; set; }
        public string TipoTarjeta { get; set; } // Débito o Crédito
        public int NumeroCuotas { get; set; }
        public string FechaTransaccion { get; set; }
        public string HoraTransaccion { get; set; }
    }

    public static class TransbankPosService
    {
        public static bool EstaHabilitado()
        {
            return DatabaseHelper.GetConfiguracion("Transbank_Habilitado") == "1";
        }

        public static bool EsModoSimulacion()
        {
            string modo = DatabaseHelper.GetConfiguracion("Transbank_ModoDemo");
            return string.IsNullOrEmpty(modo) || modo == "1";
        }

        public static string ObtenerPuertoConfigurado()
        {
            string p = DatabaseHelper.GetConfiguracion("Transbank_Puerto");
            return !string.IsNullOrWhiteSpace(p) ? p : "COM1";
        }

        public static int ObtenerBaudrateConfigurado()
        {
            string b = DatabaseHelper.GetConfiguracion("Transbank_Baudrate");
            int baud;
            if (int.TryParse(b, out baud)) return baud;
            return 115200;
        }

        public static string[] ObtenerPuertosDisponibles()
        {
            try
            {
                return SerialPort.GetPortNames();
            }
            catch
            {
                return new string[0];
            }
        }

        /// <summary>
        /// Realiza un sondeo o prueba de comunicación con el POS (comando Poll).
        /// </summary>
        public static bool ProbarConexion(string puerto, int baudrate, out string mensaje)
        {
            if (EsModoSimulacion())
            {
                mensaje = "Conexión exitosa (Modo Simulación / Pruebas activo).";
                return true;
            }

            SerialPort port = null;
            try
            {
                port = new SerialPort(puerto, baudrate, Parity.None, 8, StopBits.One)
                {
                    ReadTimeout = 3000,
                    WriteTimeout = 3000
                };
                port.Open();

                // Comando Poll oficial Transbank POS: <STX>0100<ETX><LRC>
                byte[] pollPacket = ConstruirPaquete("0100");
                port.Write(pollPacket, 0, pollPacket.Length);

                Thread.Sleep(300);

                if (port.BytesToRead > 0)
                {
                    byte[] buffer = new byte[port.BytesToRead];
                    port.Read(buffer, 0, buffer.Length);
                    mensaje = "¡POS conectado y respondiendo correctamente en " + puerto + "!";
                    return true;
                }

                mensaje = "El puerto " + puerto + " se abrió, pero el equipo POS no respondió al comando Poll. Verifique que esté encendido.";
                return false;
            }
            catch (Exception ex)
            {
                mensaje = "Error al conectar al puerto " + puerto + ": " + ex.Message;
                return false;
            }
            finally
            {
                if (port != null && port.IsOpen)
                {
                    try { port.Close(); } catch { }
                    port.Dispose();
                }
            }
        }

        /// <summary>
        /// Procesa una venta en el POS físico por puerto serial.
        /// </summary>
        public static TransbankRespuestaVenta ProcesarVentaHardware(decimal monto, int ticketNumero, Action<string> notificarEstado = null)
        {
            string puerto = ObtenerPuertoConfigurado();
            int baud = ObtenerBaudrateConfigurado();

            SerialPort port = null;
            try
            {
                if (notificarEstado != null) notificarEstado("Abriendo comunicación con el POS en " + puerto + "...");

                port = new SerialPort(puerto, baud, Parity.None, 8, StopBits.One)
                {
                    ReadTimeout = 90000, // hasta 90 segundos para que el cliente pase la tarjeta y digite clave
                    WriteTimeout = 5000
                };
                port.Open();

                // Comando Sale: 0200|monto|ticketNumero|||1
                long montoint = (long)Math.Round(monto, 0);
                string payload = string.Format("0200|{0}|{1}|||1", montoint, ticketNumero);
                byte[] packet = ConstruirPaquete(payload);

                if (notificarEstado != null) notificarEstado("Esperando que el cliente pase su tarjeta en el terminal Transbank...");
                port.Write(packet, 0, packet.Length);

                // Esperar ACK inicial de Transbank (0x06)
                int primerByte = port.ReadByte();
                if (primerByte != 0x06)
                {
                    // Si no es ACK, continuar leyendo
                }

                if (notificarEstado != null) notificarEstado("Cliente ingresando PIN / Procesando con el banco...");

                // Leer respuesta del POS
                StringBuilder raw = new StringBuilder();
                DateTime timeout = DateTime.Now.AddSeconds(90);
                bool inicioRecibido = false;

                while (DateTime.Now < timeout)
                {
                    if (port.BytesToRead > 0)
                    {
                        int b = port.ReadByte();
                        if (b == 0x02) // STX
                        {
                            inicioRecibido = true;
                            raw.Clear();
                            continue;
                        }
                        if (b == 0x03) // ETX
                        {
                            // Leer LRC siguiente
                            if (port.BytesToRead > 0) port.ReadByte();
                            break;
                        }
                        if (inicioRecibido)
                        {
                            raw.Append((char)b);
                        }
                    }
                    else
                    {
                        Thread.Sleep(50);
                    }
                }

                // Enviar ACK de confirmación a Transbank
                port.Write(new byte[] { 0x06 }, 0, 1);

                string respuestaStr = raw.ToString();
                return ParsearRespuestaVenta(respuestaStr, monto);
            }
            catch (TimeoutException)
            {
                return new TransbankRespuestaVenta
                {
                    Exitosa = false,
                    MensajeRespuesta = "Tiempo de espera agotado. El cliente no completó la operación en el POS a tiempo."
                };
            }
            catch (Exception ex)
            {
                return new TransbankRespuestaVenta
                {
                    Exitosa = false,
                    MensajeRespuesta = "Error en comunicación con el POS: " + ex.Message
                };
            }
            finally
            {
                if (port != null && port.IsOpen)
                {
                    try { port.Close(); } catch { }
                    port.Dispose();
                }
            }
        }

        private static byte[] ConstruirPaquete(string mensaje)
        {
            byte[] bytesMensaje = Encoding.ASCII.GetBytes(mensaje);
            byte[] paquete = new byte[bytesMensaje.Length + 3];

            paquete[0] = 0x02; // STX
            Array.Copy(bytesMensaje, 0, paquete, 1, bytesMensaje.Length);
            paquete[paquete.Length - 2] = 0x03; // ETX

            // Calcular LRC (XOR de todos los bytes excepto STX)
            byte lrc = 0;
            for (int i = 1; i < paquete.Length - 1; i++)
            {
                lrc ^= paquete[i];
            }
            paquete[paquete.Length - 1] = lrc;

            return paquete;
        }

        private static TransbankRespuestaVenta ParsearRespuestaVenta(string respuesta, decimal montoOriginal)
        {
            // Formato oficial respuesta venta Transbank:
            // 0210|codigoRespuesta|codigoComercio|idTerminal|ticket|codAutorizacion|monto|ultimos4|nOperacion|tipoTarjeta|...
            var campos = respuesta.Split('|');
            if (campos.Length < 6)
            {
                return new TransbankRespuestaVenta
                {
                    Exitosa = false,
                    MensajeRespuesta = "Respuesta incompleta del terminal POS."
                };
            }

            string codRespuesta = campos.Length > 1 ? campos[1] : "99";
            bool exitosa = codRespuesta == "00" || codRespuesta == "0";

            return new TransbankRespuestaVenta
            {
                Exitosa = exitosa,
                CodigoRespuesta = codRespuesta,
                MensajeRespuesta = exitosa ? "Aprobada" : ObtenerMensajeError(codRespuesta),
                CodigoAutorizacion = campos.Length > 5 ? campos[5] : "",
                Monto = campos.Length > 6 ? ConvertirMonto(campos[6], montoOriginal) : montoOriginal,
                Ultimos4Digitos = campos.Length > 7 ? campos[7] : "",
                NumeroOperacion = campos.Length > 8 ? campos[8] : "",
                TipoTarjeta = campos.Length > 9 ? campos[9] : "Débito",
                FechaTransaccion = DateTime.Now.ToString("dd/MM/yyyy"),
                HoraTransaccion = DateTime.Now.ToString("HH:mm:ss")
            };
        }

        private static decimal ConvertirMonto(string texto, decimal fallback)
        {
            decimal m;
            if (decimal.TryParse(texto, out m)) return m;
            return fallback;
        }

        private static string ObtenerMensajeError(string cod)
        {
            switch (cod)
            {
                case "01": return "Transacción Rechazada por el Banco.";
                case "02": return "Transacción Cancelada en el POS.";
                case "03": return "Tarjeta Vencida o Inválida.";
                case "04": return "Saldo Insuficiente en la Cuenta.";
                case "05": return "Clave (PIN) Errónea o Máximo de Intentos Superado.";
                case "06": return "Transacción No Permitida.";
                default: return "Operación Rechazada por el terminal POS (Código: " + cod + ").";
            }
        }
    }
}
