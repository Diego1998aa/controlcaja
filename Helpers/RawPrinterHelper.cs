using System;
using System.IO;
using System.Runtime.InteropServices;

namespace SistemaPOS.Helpers
{
    /// <summary>
    /// Helper para enviar comandos de bajo nivel (RAW ESC/POS) directamente al spooler
    /// de Windows (winspool.drv). Utilizado para apertura de gaveta de dinero RJ11,
    /// corte de papel y secuencias de control directo en impresoras térmicas.
    /// </summary>
    public static class RawPrinterHelper
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
        public class DOCINFOA
        {
            [MarshalAs(UnmanagedType.LPStr)]
            public string pDocName;
            [MarshalAs(UnmanagedType.LPStr)]
            public string pOutputFile;
            [MarshalAs(UnmanagedType.LPStr)]
            public string pDataType;
        }

        [DllImport("winspool.drv", EntryPoint = "OpenPrinterA", ExactSpelling = true, SetLastError = true, CallingConvention = CallingConvention.StdCall)]
        public static extern bool OpenPrinter([MarshalAs(UnmanagedType.LPStr)] string szPrinter, out IntPtr hPrinter, IntPtr pd);

        [DllImport("winspool.drv", ExactSpelling = true, SetLastError = true, CallingConvention = CallingConvention.StdCall)]
        public static extern bool ClosePrinter(IntPtr hPrinter);

        [DllImport("winspool.drv", EntryPoint = "StartDocPrinterA", ExactSpelling = true, SetLastError = true, CallingConvention = CallingConvention.StdCall)]
        public static extern bool StartDocPrinter(IntPtr hPrinter, int level, [In, MarshalAs(UnmanagedType.LPStruct)] DOCINFOA di);

        [DllImport("winspool.drv", ExactSpelling = true, SetLastError = true, CallingConvention = CallingConvention.StdCall)]
        public static extern bool EndDocPrinter(IntPtr hPrinter);

        [DllImport("winspool.drv", ExactSpelling = true, SetLastError = true, CallingConvention = CallingConvention.StdCall)]
        public static extern bool StartPagePrinter(IntPtr hPrinter);

        [DllImport("winspool.drv", ExactSpelling = true, SetLastError = true, CallingConvention = CallingConvention.StdCall)]
        public static extern bool EndPagePrinter(IntPtr hPrinter);

        [DllImport("winspool.drv", ExactSpelling = true, SetLastError = true, CallingConvention = CallingConvention.StdCall)]
        public static extern bool WritePrinter(IntPtr hPrinter, IntPtr pBytes, int dwCount, out int dwWritten);

        /// <summary>
        /// Envía un arreglo de bytes en formato RAW directamente a la impresora seleccionada.
        /// </summary>
        public static bool SendBytesToPrinter(string szPrinterName, byte[] pBytes)
        {
            if (string.IsNullOrWhiteSpace(szPrinterName) || pBytes == null || pBytes.Length == 0)
                return false;

            IntPtr pUnmanagedBytes = Marshal.AllocCoTaskMem(pBytes.Length);
            Marshal.Copy(pBytes, 0, pUnmanagedBytes, pBytes.Length);

            IntPtr hPrinter;
            DOCINFOA di = new DOCINFOA();
            di.pDocName = "POS_RAW_COMMAND";
            di.pDataType = "RAW";

            bool success = false;
            try
            {
                if (OpenPrinter(szPrinterName.Normalize(), out hPrinter, IntPtr.Zero))
                {
                    if (StartDocPrinter(hPrinter, 1, di))
                    {
                        if (StartPagePrinter(hPrinter))
                        {
                            int dwWritten = 0;
                            success = WritePrinter(hPrinter, pUnmanagedBytes, pBytes.Length, out dwWritten);
                            EndPagePrinter(hPrinter);
                        }
                        EndDocPrinter(hPrinter);
                    }
                    ClosePrinter(hPrinter);
                }
            }
            catch
            {
                success = false;
            }
            finally
            {
                Marshal.FreeCoTaskMem(pUnmanagedBytes);
            }

            return success;
        }
    }
}
