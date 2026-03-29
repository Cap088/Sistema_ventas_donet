using Microsoft.AspNetCore.Mvc;
using MySql.Data.MySqlClient;
using System.Data;

namespace PetsFriend.Controllers
{
    [Route("api/[controller]")] // Esto habilita la ruta /api/productos
    [ApiController]
    public class ProductosController : ControllerBase
    {
        // Tu cadena de conexión (la misma que usabas en Python)
        private string connectionString = "Server=localhost;Database=petsfriend_db;Uid=root;Pwd=;";

        [HttpGet]
        public IActionResult GetProductos()
        {
            try
            {
                DataTable tabla = new DataTable();
                using (MySqlConnection conn = new MySqlConnection(connectionString))
                {
                    conn.Open();
                    string query = "SELECT id_producto, nombre_producto, descripcion, precio, stock, categoria, imagen_principal FROM productos";
                    MySqlCommand cmd = new MySqlCommand(query, conn);
                    MySqlDataAdapter adapter = new MySqlDataAdapter(cmd);
                    adapter.Fill(tabla);
                }

                // .NET convierte automáticamente el DataTable a un JSON que tu JS entenderá
                return Ok(tabla);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }
    }
}