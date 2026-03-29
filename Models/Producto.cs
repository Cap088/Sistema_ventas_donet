namespace Petfriend_DotNet.Models
{
    public class Producto
    {
        public int id_producto { get; set; }
        public string nombre_producto { get; set; }
        public decimal precio { get; set; }
        public string descripcion { get; set; }
        public string imagen_principal { get; set; }
        public string categoria { get; set; }
        public int stock { get; set; }
    }
}