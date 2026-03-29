using System.Collections.Generic;

namespace Petfriend_DotNet.Models
{
    public class DashboardStats
    {
        public decimal TotalIngresos { get; set; }
        public int TotalUsuarios { get; set; }
        public int ProductosBajoStock { get; set; }
        public List<Producto> ListaProductos { get; set; } = new List<Producto>();
        public List<UsuarioInfo> ListaUsuarios { get; set; } = new List<UsuarioInfo>();
        public List<PagoInfo> ListaPagos { get; set; } = new List<PagoInfo>();
        public List<DetalleVentaInfo> ListaDetalles { get; set; } = new List<DetalleVentaInfo>();
        public List<string> EtiquetasGrafica { get; set; } = new List<string>();
        public List<decimal> DatosGrafica { get; set; } = new List<decimal>();
    }

    public class UsuarioInfo
    {
        public int Id { get; set; }
        public string Nombre { get; set; }
        public string Apellido { get; set; }
        public string Cedula { get; set; }
        public string Fecha_nacimiento { get; set; }
        public string Email { get; set; }
        public string Rol { get; set; }
    }

    public class PagoInfo {
        public int IdPago { get; set; }
        public int IdVenta { get; set; }
        public string NumeroTarjeta { get; set; }
        public decimal Monto { get; set; }
        public string FechaPago { get; set; }
    }

    public class DetalleVentaInfo {
        public int IdDetalle { get; set; }
        public string NombreProducto { get; set; }
        public int Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }
        public decimal Subtotal { get; set; }
    }
}