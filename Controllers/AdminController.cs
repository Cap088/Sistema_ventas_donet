using Microsoft.AspNetCore.Mvc;
using MySql.Data.MySqlClient;
using Petfriend_DotNet.Models;

namespace Petfriend_DotNet.Controllers;

public class AdminController : Controller
{
    private readonly string _connectionString;

    public AdminController(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
                            ?? "Server=localhost;Database=petsfriend_db;Uid=root;Pwd=;";
    }

    private bool IsAdmin() => HttpContext.Session.GetString("rol") == "administrador";

    public IActionResult Dashboard()
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Home");

        var stats = new DashboardStats();

        using (MySqlConnection conn = new MySqlConnection(_connectionString))
        {
            conn.Open();

            // --  RESUMEN RÁPIDO ---
            stats.TotalIngresos = Convert.ToDecimal(new MySqlCommand("SELECT SUM(total_venta) FROM ventas", conn).ExecuteScalar() ?? 0);
            stats.TotalUsuarios = Convert.ToInt32(new MySqlCommand("SELECT COUNT(*) FROM usuarios", conn).ExecuteScalar());
            stats.ProductosBajoStock = Convert.ToInt32(new MySqlCommand("SELECT COUNT(*) FROM productos WHERE stock < 5", conn).ExecuteScalar());

            // TABLA PRODUCTOS
            using (var reader = new MySqlCommand("SELECT id_producto, nombre_producto, precio, stock FROM productos", conn).ExecuteReader())
            {
                while (reader.Read()) stats.ListaProductos.Add(new Producto { id_producto = reader.GetInt32(0), nombre_producto = reader.GetString(1), precio = reader.GetDecimal(2), stock = reader.GetInt32(3) });
            }

            // - TABLA USUARIOS (Con DATE_FORMAT para evitar errores) 
            using (var reader = new MySqlCommand("SELECT id_usuario, nombre, apellido, cedula, DATE_FORMAT(fecha_nacimiento, '%d/%m/%Y'), email, rol FROM usuarios", conn).ExecuteReader())
            {
                while (reader.Read()) stats.ListaUsuarios.Add(new UsuarioInfo { Id = reader.GetInt32(0), Nombre = reader.GetString(1), Apellido = reader.GetString(2), Cedula = reader.GetString(3), Fecha_nacimiento = reader.GetString(4), Email = reader.GetString(5), Rol = reader.GetString(6) });
            }

            // - TABLA PAGOS
            using (var reader = new MySqlCommand("SELECT id_pago, id_venta, numero_tarjeta, monto, DATE_FORMAT(fecha_pago, '%d/%m/%Y %H:%i') FROM pagos", conn).ExecuteReader())
            {
                while (reader.Read()) stats.ListaPagos.Add(new PagoInfo { IdPago = reader.GetInt32(0), IdVenta = reader.GetInt32(1), NumeroTarjeta = reader.GetString(2), Monto = reader.GetDecimal(3), FechaPago = reader.GetString(4) });
            }

            // -- TABLA DETALLE VENTAS
            using (var reader = new MySqlCommand("SELECT id_detalle, nombre_producto, cantidad, precio_unitario, subtotal FROM detalle_venta", conn).ExecuteReader())
            {
                while (reader.Read()) stats.ListaDetalles.Add(new DetalleVentaInfo { IdDetalle = reader.GetInt32(0), NombreProducto = reader.GetString(1), Cantidad = reader.GetInt32(2), PrecioUnitario = reader.GetDecimal(3), Subtotal = reader.GetDecimal(4) });
            }

            // -- GRÁFICA
            using (var reader = new MySqlCommand("SELECT DATE(fecha_venta), SUM(total_venta) FROM ventas GROUP BY DATE(fecha_venta) ORDER BY DATE(fecha_venta) DESC LIMIT 7", conn).ExecuteReader())
            {
                while (reader.Read()) { stats.EtiquetasGrafica.Add(Convert.ToDateTime(reader[0]).ToString("dd/MM")); stats.DatosGrafica.Add(Convert.ToDecimal(reader[1])); }
            }
        }
        return View("dashboard_admin", stats);
    }

    // --- MÉTODOS PARA ACTUALIZAR (EDITAR) ---
    //Logica para editar productos
    [HttpPost]
    public async Task<IActionResult> EditarProducto(int id, string nombre, decimal precio, int stock, string descripcion, string categoria, IFormFile imagen)
    {
        try
        {
            using (MySqlConnection conn = new MySqlConnection(_connectionString))
            {
                await conn.OpenAsync();
                string? nombreImagen = null;

                if (imagen != null && imagen.Length > 0)
                {
                    // Guardamos el archivo físicamente
                    nombreImagen = Guid.NewGuid().ToString() + Path.GetExtension(imagen.FileName);
                    var ruta = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/images/productos", nombreImagen);

                    using (var stream = new FileStream(ruta, FileMode.Create))
                    {
                        await imagen.CopyToAsync(stream);
                    }
                }

                string sql = "UPDATE productos SET nombre_producto=@n, precio=@p, stock=@s, descripcion=@d, categoria=@c";
                if (nombreImagen != null) sql += ", imagen_principal=@img";
                sql += " WHERE id_producto=@id";

                var cmd = new MySqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@n", nombre);
                cmd.Parameters.AddWithValue("@p", precio);
                cmd.Parameters.AddWithValue("@s", stock);
                cmd.Parameters.AddWithValue("@d", descripcion);
                cmd.Parameters.AddWithValue("@c", categoria);
                cmd.Parameters.AddWithValue("@id", id);
                if (nombreImagen != null) cmd.Parameters.AddWithValue("@img", "/images/productos/" + nombreImagen);

                await cmd.ExecuteNonQueryAsync();
            }
            return Json(new { success = true });
        }
        catch (Exception ex) { return Json(new { success = false, message = ex.Message }); }
    }

    //Logica para eliminar productos
    [HttpPost]
    public IActionResult EliminarProducto(int id)
    {
        try
        {
            using (MySqlConnection conn = new MySqlConnection(_connectionString))
            {
                conn.Open();
                // Verificamos si existe el producto antes de borrar
                string sql = "DELETE FROM productos WHERE id_producto = @id";
                var cmd = new MySqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@id", id);

                int filasAfectadas = cmd.ExecuteNonQuery();

                if (filasAfectadas > 0)
                {
                    return Json(new { success = true });
                }
                else
                {
                    return Json(new { success = false, message = "No se encontró el producto." });
                }
            }
        }
        catch (MySqlException ex)
        {
            // Error 1451 es comúnmente una violación de clave foránea en MySQL
            if (ex.Number == 1451)
            {
                return Json(new { success = false, message = "No se puede eliminar el producto porque tiene ventas asociadas. Prueba a poner el stock en 0 mejor." });
            }
            return Json(new { success = false, message = ex.Message });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, message = ex.Message });
        }
    }

    [HttpPost]
    public async Task<IActionResult> AgregarProducto(string nombre, decimal precio, int stock, string descripcion, string categoria, IFormFile imagen)
    {
        try
        {
            using (MySqlConnection conn = new MySqlConnection(_connectionString))
            {
                await conn.OpenAsync();
                string rutaImagen = "/images/productos/default.png"; // Imagen por defecto

                if (imagen != null && imagen.Length > 0)
                {
                    var nombreArchivo = Guid.NewGuid().ToString() + Path.GetExtension(imagen.FileName);
                    var rutaCarpeta = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/images/productos");

                    if (!Directory.Exists(rutaCarpeta)) Directory.CreateDirectory(rutaCarpeta);

                    var rutaFisica = Path.Combine(rutaCarpeta, nombreArchivo);
                    using (var stream = new FileStream(rutaFisica, FileMode.Create))
                    {
                        await imagen.CopyToAsync(stream);
                    }
                    rutaImagen = "/images/productos/" + nombreArchivo;
                }

                string sql = "INSERT INTO productos (nombre_producto, precio, stock, descripcion, categoria, imagen_principal) " +
                            "VALUES (@n, @p, @s, @d, @c, @img)";

                var cmd = new MySqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@n", nombre);
                cmd.Parameters.AddWithValue("@p", precio);
                cmd.Parameters.AddWithValue("@s", stock);
                cmd.Parameters.AddWithValue("@d", descripcion);
                cmd.Parameters.AddWithValue("@c", categoria);
                cmd.Parameters.AddWithValue("@img", rutaImagen);

                await cmd.ExecuteNonQueryAsync();
            }
            return Json(new { success = true });
        }
        catch (Exception ex) { return Json(new { success = false, message = ex.Message }); }
    }

    //Logica para editar usuarios
    [HttpPost]
    public IActionResult EditarUsuario(int id, string rol)
    {
        using (MySqlConnection conn = new MySqlConnection(_connectionString))
        {
            conn.Open();
            var cmd = new MySqlCommand("UPDATE usuarios SET rol=@r WHERE id_usuario=@id", conn);
            cmd.Parameters.AddWithValue("@r", rol); cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
        }
        return Json(new { success = true });
    }

    //Logica para eliminar usuario, siempre y cuando no se administrador
    [HttpPost]
    public IActionResult EliminarUsuario(int id)
    {
        try
        {
            using (MySqlConnection conn = new MySqlConnection(_connectionString))
            {
                conn.Open();

                // Verificamos el rol antes de borrar
                string sqlCheck = "SELECT rol FROM usuarios WHERE id_usuario = @id";
                var cmdCheck = new MySqlCommand(sqlCheck, conn);
                cmdCheck.Parameters.AddWithValue("@id", id);

                var rol = cmdCheck.ExecuteScalar()?.ToString();

                if (rol != null && rol.ToLower() == "administrador")
                {
                    return Json(new { success = false, message = "No se puede eliminar a un usuario con rol de Administrador por seguridad." });
                }

                // Si no es admin borrar
                string sqlDelete = "DELETE FROM usuarios WHERE id_usuario = @id";
                var cmdDelete = new MySqlCommand(sqlDelete, conn);
                cmdDelete.Parameters.AddWithValue("@id", id);
                cmdDelete.ExecuteNonQuery();
            }
            return Json(new { success = true });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, message = "Error al eliminar: " + ex.Message });
        }
    }

    //Logica para editar detalle de ventas
    [HttpPost]
    public IActionResult EditarDetalle(int id, int cantidad)
    {
        try
        {
            using (MySqlConnection conn = new MySqlConnection(_connectionString))
            {
                conn.Open();
                // El subtotal se calcula solo en la DB porque es una columna GENERATED
                string sql = "UPDATE detalle_venta SET cantidad = @cant WHERE id_detalle = @id";
                var cmd = new MySqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@cant", cantidad);
                cmd.Parameters.AddWithValue("@id", id);
                cmd.ExecuteNonQuery();
            }
            return Json(new { success = true });
        }
        catch (Exception ex) { return Json(new { success = false, message = ex.Message }); }
    }

    //Logica para eliminar detalles de ventas
    [HttpPost]
    public IActionResult EliminarDetalle(int id)
    {
        try
        {
            using (MySqlConnection conn = new MySqlConnection(_connectionString))
            {
                conn.Open();
                string sql = "DELETE FROM detalle_venta WHERE id_detalle = @id";
                var cmd = new MySqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@id", id);

                cmd.ExecuteNonQuery();
            }
            return Json(new { success = true });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, message = ex.Message });
        }
    }
}
