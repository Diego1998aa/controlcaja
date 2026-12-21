using System;
using System.Collections.Generic;

namespace SistemaPOS.Models
{
    public class Usuario
    {
        public int IdUsuario { get; set; }
        public string NombreUsuario { get; set; }
        public string NombreCompleto { get; set; }
        public string Rol { get; set; }
        public bool Activo { get; set; }
        public DateTime FechaCreacion { get; set; }
        public DateTime? UltimoAcceso { get; set; }
        public string Pin { get; set; }
        public string CodigoCredencial { get; set; }
    }

    public class Producto
    {
        public int IdProducto { get; set; }
        public string CodigoBarras { get; set; }
        public string SKU { get; set; }
        public string Nombre { get; set; }
        public string Descripcion { get; set; }
        public decimal PrecioCompra { get; set; }
        public decimal PrecioVenta { get; set; }
        public int StockActual { get; set; }
        public int StockMinimo { get; set; }
        public int IdCategoria { get; set; }
        public string NombreCategoria { get; set; }
        public string Estado { get; set; }
        public DateTime? FechaVencimiento { get; set; }
        public string Lote { get; set; }
        public int DiasAvisoVencimiento { get; set; }

        public Producto()
        {
            Estado = "Activo";
            DiasAvisoVencimiento = 15;
        }

        // Métodos auxiliares
        public bool TieneBajoStock() { return StockActual > 0 && StockActual <= StockMinimo; }
        public bool SinStock() { return StockActual <= 0; }

        public bool TieneControlVencimiento() { return FechaVencimiento.HasValue; }
        
        public bool EstaVencido() 
        { 
            return FechaVencimiento.HasValue && FechaVencimiento.Value.Date < DateTime.Today; 
        }

        public bool ProximoAVencer(int? diasLimite = null)
        {
            if (!FechaVencimiento.HasValue || EstaVencido()) return false;
            int dias = diasLimite.HasValue ? diasLimite.Value : (DiasAvisoVencimiento > 0 ? DiasAvisoVencimiento : 15);
            return (FechaVencimiento.Value.Date - DateTime.Today).TotalDays <= dias;
        }

        public int? DiasRestantesVencimiento
        {
            get
            {
                if (!FechaVencimiento.HasValue) return null;
                return (int)(FechaVencimiento.Value.Date - DateTime.Today).TotalDays;
            }
        }

        public string EstadoVencimientoTexto
        {
            get
            {
                if (!FechaVencimiento.HasValue) return "Sin control";
                if (EstaVencido())
                {
                    int diasPasados = Math.Abs(DiasRestantesVencimiento.Value);
                    return diasPasados == 0 ? "🔴 VENCE HOY" : string.Format("🔴 VENCIDO ({0}d)", diasPasados);
                }
                if (ProximoAVencer())
                {
                    int dias = DiasRestantesVencimiento.Value;
                    return dias == 0 ? "⚠️ VENCE HOY" : string.Format("⚠️ Vence en {0}d", dias);
                }
                return string.Format("✅ Vigente ({0}d)", DiasRestantesVencimiento.Value);
            }
        }
    }

    public class Categoria
    {
        public int IdCategoria { get; set; }
        public string NombreCategoria { get; set; }
    }

    public class MovimientoInventario
    {
        public int IdMovimiento { get; set; }
        public int IdProducto { get; set; }
        public string NombreProducto { get; set; }
        public string TipoMovimiento { get; set; }
        public int Cantidad { get; set; }
        public int StockAnterior { get; set; }
        public int StockNuevo { get; set; }
        public string Motivo { get; set; }
        public string NombreUsuario { get; set; }
        public DateTime FechaHora { get; set; }
    }

    public class ItemVenta
    {
        public Producto Producto { get; set; }
        public int Cantidad { get; set; }
        public decimal Subtotal { get; private set; }

        public ItemVenta(Producto producto, int cantidad)
        {
            Producto = producto;
            Cantidad = cantidad;
            CalcularSubtotal();
        }

        public void IncrementarCantidad() { Cantidad++; CalcularSubtotal(); }
        public void DecrementarCantidad() { if (Cantidad > 1) Cantidad--; CalcularSubtotal(); }
        public void SetCantidad(int nuevaCantidad) { Cantidad = Math.Max(1, nuevaCantidad); CalcularSubtotal(); }
        public void CalcularSubtotal() { Subtotal = Producto.PrecioVenta * Cantidad; }
    }

    public static class SesionActual
    {
        public static Usuario UsuarioActivo { get; set; }

        /// <summary>
        /// Verifica si el usuario actual es Supervisor
        /// </summary>
        public static bool EsSupervisor()
        {
            return UsuarioActivo != null && UsuarioActivo.Rol == RolesPermisos.Supervisor;
        }

        /// <summary>
        /// Verifica si el usuario actual es Vendedor
        /// </summary>
        public static bool EsVendedor()
        {
            return UsuarioActivo != null && UsuarioActivo.Rol == RolesPermisos.Vendedor;
        }

        /// <summary>
        /// Verifica si el usuario actual es Cajera
        /// </summary>
        public static bool EsCajera()
        {
            return UsuarioActivo != null && UsuarioActivo.Rol == RolesPermisos.Cajera;
        }

        /// <summary>
        /// Verifica si el usuario actual tiene un permiso específico
        /// </summary>
        /// <param name="permiso">El permiso a verificar</param>
        /// <returns>True si tiene el permiso, False en caso contrario</returns>
        public static bool TienePermiso(Permiso permiso)
        {
            if (UsuarioActivo == null)
                return false;

            return RolesPermisos.TienePermiso(UsuarioActivo.Rol, permiso);
        }

        /// <summary>
        /// Cierra la sesión del usuario actual
        /// </summary>
        public static void CerrarSesion()
        {
            UsuarioActivo = null;
        }
    }

    public class TurnoCaja
    {
        public int IdTurno { get; set; }
        public int IdUsuario { get; set; }
        public string NombreUsuario { get; set; }
        public DateTime FechaApertura { get; set; }
        public DateTime? FechaCierre { get; set; }
        public decimal MontoInicial { get; set; }
        public decimal TotalVentasEfectivo { get; set; }
        public decimal TotalVentasTarjeta { get; set; }
        public decimal TotalVentasTransferencia { get; set; }
        public decimal TotalIngresos { get; set; }
        public decimal TotalEgresos { get; set; }
        public decimal EfectivoEsperado { get; set; }
        public decimal? EfectivoReal { get; set; }
        public decimal Diferencia { get; set; }
        public string Estado { get; set; } // 'ABIERTO' o 'CERRADO'
        public string Observaciones { get; set; }

        public bool EstaAbierto { get { return Estado == "ABIERTO"; } }
    }

    public class MovimientoCaja
    {
        public int IdMovimientoCaja { get; set; }
        public int IdTurno { get; set; }
        public int IdUsuario { get; set; }
        public string NombreUsuario { get; set; }
        public string Tipo { get; set; } // 'INGRESO' o 'EGRESO'
        public decimal Monto { get; set; }
        public string Motivo { get; set; }
        public DateTime FechaHora { get; set; }
    }

    public class ResumenTurnoCaja
    {
        public int IdTurno { get; set; }
        public string Cajero { get; set; }
        public DateTime FechaApertura { get; set; }
        public DateTime? FechaCierre { get; set; }
        public string Estado { get; set; }
        public decimal MontoInicial { get; set; }
        public int CantidadVentas { get; set; }
        public decimal TotalVentasEfectivo { get; set; }
        public decimal TotalVentasTarjeta { get; set; }
        public decimal TotalVentasTransferencia { get; set; }
        public decimal TotalVendido { get; set; }
        public decimal TotalIngresos { get; set; }
        public decimal TotalEgresos { get; set; }
        public decimal EfectivoEsperado { get; set; }
        public decimal EfectivoReal { get; set; }
        public decimal Diferencia { get; set; }
        public string Observaciones { get; set; }
    }

    public class Cliente
    {
        public int IdCliente { get; set; }
        public string RUT { get; set; }
        public string RazonSocial { get; set; }
        public string Giro { get; set; }
        public string Direccion { get; set; }
        public string Comuna { get; set; }
        public string Telefono { get; set; }
        public string Email { get; set; }
        public DateTime FechaRegistro { get; set; }
    }

    public class DetallePagoMixto
    {
        public decimal MontoEfectivo { get; set; }
        public decimal EfectivoEntregado { get; set; }
        public decimal MontoTarjeta { get; set; }
        public string VoucherTarjeta { get; set; }
        public decimal MontoTransferencia { get; set; }
        public string ComprobanteTransferencia { get; set; }

        public decimal TotalCubierto
        {
            get { return MontoEfectivo + MontoTarjeta + MontoTransferencia; }
        }

        public decimal CambioEfectivo
        {
            get { return EfectivoEntregado > MontoEfectivo ? EfectivoEntregado - MontoEfectivo : 0; }
        }
    }
}

