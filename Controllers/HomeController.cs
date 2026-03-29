using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Petfriend_DotNet.Models;
using MySql.Data.MySqlClient;
using Microsoft.AspNetCore.Http;
using Newtonsoft.Json;
using System.Collections.Generic;
using System;

namespace Petfriend_DotNet.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;
    private readonly string _connectionString;

    public HomeController(ILogger<HomeController> logger, IConfiguration configuration)
    {
        _logger = logger;
        _connectionString = configuration.GetConnectionString("DefaultConnection")
                            ?? "Server=localhost;Database=petsfriend_db;Uid=root;Pwd=;";
    }

    // --- VISTAS BÁSICAS ---
    public IActionResult Index() => View();
    public IActionResult Productos() => View();
    public IActionResult Servicios() => View();
    public IActionResult Nosotros() => View();
    public IActionResult Contactanos() => View();
    public IActionResult Carrito() => View();
    public IActionResult Checkout() => View();

    // --- LÓGICA DE PRODUCTOS ---
    [HttpGet]
    public IActionResult GetProductos()
    {
        try
        {
            var productos = new List<object>();
            using (MySqlConnection conn = new MySqlConnection(_connectionString))
            {
                conn.Open();
                string query = "SELECT id_producto, nombre_producto, precio, descripcion, imagen_principal, categoria, stock FROM productos";
                MySqlCommand cmd = new MySqlCommand(query, conn);
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        productos.Add(new
                        {
                            id_producto = reader["id_producto"],
                            nombre_producto = reader["nombre_producto"],
                            precio = reader["precio"],
                            descripcion = reader["descripcion"],
                            imagen_principal = reader["imagen_principal"],
                            categoria = reader["categoria"],
                            stock = reader["stock"]
                        });
                    }
                }
            }
            return Json(productos);
        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }

    // --- LÓGICA DE LOGIN ---
    [HttpGet]
    public IActionResult Login() => View();

    [HttpPost]
    public IActionResult Login(string email, string password)
    {
        try
        {
            using (MySqlConnection conn = new MySqlConnection(_connectionString))
            {
                conn.Open();
                string query = "SELECT id_usuario, nombre, rol, password FROM usuarios WHERE email = @email LIMIT 1";
                MySqlCommand cmd = new MySqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@email", email);

                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        string hashEnDB = reader["password"].ToString();
                        if (BCrypt.Net.BCrypt.Verify(password, hashEnDB))
                        {
                            HttpContext.Session.SetInt32("user_id", Convert.ToInt32(reader["id_usuario"]));
                            HttpContext.Session.SetString("user_name", reader["nombre"].ToString());
                            HttpContext.Session.SetString("rol", reader["rol"].ToString());
                            return RedirectToAction("Index");
                        }
                    }
                }
            }
            ViewBag.Error = "Credenciales incorrectas.";
            return View();
        }
        catch (Exception ex)
        {
            ViewBag.Error = "Error: " + ex.Message;
            return View();
        }
    }

    // --- LÓGICA DE REGISTRO ---
    [HttpGet]
    public IActionResult Registro() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    [ActionName("Registro")]
    public IActionResult ProcesarRegistro(string nombre, string apellido, string cedula, string fecha_nacimiento, string email, string password, bool envio_credenciales)
    {
        try
        {
            string passwordHash = BCrypt.Net.BCrypt.HashPassword(password);
            using (MySqlConnection conn = new MySqlConnection(_connectionString))
            {
                conn.Open();
                string query = @"INSERT INTO usuarios
                    (nombre, apellido, cedula, fecha_nacimiento, email, password, credenciales_por_email)
                    VALUES (@nom, @ape, @ced, @fec, @ema, @pas, @envio)";

                MySqlCommand cmd = new MySqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@nom", nombre);
                cmd.Parameters.AddWithValue("@ape", apellido);
                cmd.Parameters.AddWithValue("@ced", cedula);
                cmd.Parameters.AddWithValue("@fec", DateTime.Parse(fecha_nacimiento));
                cmd.Parameters.AddWithValue("@ema", email);
                cmd.Parameters.AddWithValue("@pas", passwordHash);
                cmd.Parameters.AddWithValue("@envio", envio_credenciales);
                cmd.ExecuteNonQuery();
            }
            return RedirectToAction("Login");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error en registro");
            ViewBag.Error = "No se pudo registrar. Verifique si el correo o cédula ya existen.";
            return View("Registro");
        }
    }

    // --- SISTEMA DE PAGOS Y FACTURACIÓN ---
    [HttpPost]
    public IActionResult ProcesarPago(string nombre_cliente, string email_cliente, string direccion_envio,
                                    string numero_tarjeta, string fecha_expiracion, string codigo_cvv,
                                    string carrito_data, decimal total_venta)
    {
        int? idUsuario = HttpContext.Session.GetInt32("user_id");
        try
        {
            using (MySqlConnection conn = new MySqlConnection(_connectionString))
            {
                conn.Open();
                using (var trans = conn.BeginTransaction())
                {
                    try
                    {
                        string queryVenta = @"INSERT INTO ventas (id_usuario, total_venta, nombre_cliente, email_cliente, direccion_envio, estado) 
                                            VALUES (@idU, @total, @nom, @email, @dir, 'completada');
                                            SELECT LAST_INSERT_ID();";
                        MySqlCommand cmdVenta = new MySqlCommand(queryVenta, conn, trans);
                        cmdVenta.Parameters.AddWithValue("@idU", (object?)idUsuario ?? DBNull.Value);
                        cmdVenta.Parameters.AddWithValue("@total", total_venta);
                        cmdVenta.Parameters.AddWithValue("@nom", nombre_cliente);
                        cmdVenta.Parameters.AddWithValue("@email", email_cliente);
                        cmdVenta.Parameters.AddWithValue("@dir", direccion_envio);
                        int idVenta = Convert.ToInt32(cmdVenta.ExecuteScalar());

                        string queryPago = @"INSERT INTO pagos (id_venta, numero_tarjeta, fecha_expiracion, codigo_cvv, monto) 
                     VALUES (@idV, @numT, @fecE, @cvv, @monto)";

                        MySqlCommand cmdPago = new MySqlCommand(queryPago, conn, trans);
                        cmdPago.Parameters.AddWithValue("@idV", idVenta);
                        cmdPago.Parameters.AddWithValue("@numT", numero_tarjeta); // Viene del formulario
                        cmdPago.Parameters.AddWithValue("@fecE", fecha_expiracion); // Viene del formulario
                        cmdPago.Parameters.AddWithValue("@cvv", codigo_cvv); // Viene del formulario
                        cmdPago.Parameters.AddWithValue("@monto", total_venta); // Viene del formulario

                        cmdPago.ExecuteNonQuery();

                        var productos = JsonConvert.DeserializeObject<List<CarritoItem>>(carrito_data ?? "[]");
                        foreach (var item in productos)
                        {
                            string qDetalle = "INSERT INTO detalle_venta (id_venta, id_producto, nombre_producto, cantidad, precio_unitario) VALUES (@idV, @idP, @nomP, @cant, @pre)";
                            MySqlCommand cmdDet = new MySqlCommand(qDetalle, conn, trans);
                            cmdDet.Parameters.AddWithValue("@idV", idVenta);
                            cmdDet.Parameters.AddWithValue("@idP", item.id);
                            cmdDet.Parameters.AddWithValue("@nomP", item.nombre);
                            cmdDet.Parameters.AddWithValue("@cant", item.cantidad);
                            cmdDet.Parameters.AddWithValue("@pre", item.precio);
                            cmdDet.ExecuteNonQuery();

                            string qStock = "UPDATE productos SET stock = stock - @cant WHERE id_producto = @idP";
                            MySqlCommand cmdStk = new MySqlCommand(qStock, conn, trans);
                            cmdStk.Parameters.AddWithValue("@cant", item.cantidad);
                            cmdStk.Parameters.AddWithValue("@idP", item.id);
                            cmdStk.ExecuteNonQuery();
                        }
                        trans.Commit();
                        ViewBag.IdVenta = idVenta;
                        ViewBag.Nombre = nombre_cliente;
                        ViewBag.Email = email_cliente;
                        ViewBag.Direccion = direccion_envio;
                        ViewBag.Total = total_venta;
                        return View("Exito");
                    }
                    catch { trans.Rollback(); throw; }
                }
            }
        }
        catch (Exception ex)
        {
            ViewBag.Error = "Error en pago: " + ex.Message;
            return View("Checkout");
        }
    }

    public IActionResult Logout()
    {
        HttpContext.Session.Clear();
        return RedirectToAction("Index");
    }

    public class CarritoItem
    {
        public int id { get; set; }
        public string? nombre { get; set; }
        public decimal precio { get; set; }
        public int cantidad { get; set; }
    }
}