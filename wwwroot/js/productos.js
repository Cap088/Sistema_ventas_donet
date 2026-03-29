// 1. VARIABLES GLOBALES (Se comparten en todas las funciones)
if (typeof modalId === 'undefined') {
    var modalId = 0;
    var modalCantidad = 1;
    var modalNombre = "";
    var modalPrecio = 0;
    var modalImagenes = [];
}

document.addEventListener("DOMContentLoaded", () => {
    actualizarContadorCarrito();

    // FETCH ÚNICO PARA  PÁGINAS index y productos.html
    fetch('/Home/GetProductos')
        .then(res => {
            if (!res.ok) throw new Error("Error en el servidor");
            return res.json();
        })
        .then(productos => {
            // Identificar contenedores en la página actual
            const contenedorHome = document.querySelector('.productos-container');
            const contGato = document.getElementById('productos-gato');
            const contPerro = document.getElementById('productos-perro');

            // LÓGICA PARA LA HOME (index.html)
            if (contenedorHome) {
                contenedorHome.innerHTML = "";
                productos.slice(0, 4).forEach(prod => {
                    contenedorHome.appendChild(crearCard(prod));
                });
            }

            // LÓGICA PARA PÁGINA DE PRODUCTOS (productos.html)
            if (contGato || contPerro) {
                if (contGato) contGato.innerHTML = "";
                if (contPerro) contPerro.innerHTML = "";

                productos.forEach(prod => {
                    const card = crearCard(prod);
                    if (prod.categoria === 'gato' && contGato) {
                        contGato.appendChild(card);
                    } else if (prod.categoria === 'perro' && contPerro) {
                        contPerro.appendChild(card);
                    }
                });
            }
        })
        .catch(err => console.error("Error cargando productos:", err));
});

// FUNCIÓN PARA CREAR LA TARJETA (Idéntica para todos)
function crearCard(prod) {
    const rutaImg = corregirRutaImagen(prod.imagen_principal);
    const div = document.createElement('div');
    div.classList.add('producto');
    
    // Configuracion del clic para abrir el modal
    div.onclick = () => abrirModal({
        id: prod.id_producto,
        nombre: prod.nombre_producto,
        precio: prod.precio,
        descripcion: prod.descripcion,
        imagenes: [rutaImg]
    });

    div.innerHTML = `
        <img src="${rutaImg}" alt="${prod.nombre_producto}">
        <div class="producto-info">
            <h3>${prod.nombre_producto}</h3>
            <p class="precio">$${parseFloat(prod.precio).toLocaleString()}</p>
            <button class="btn-agregar" onclick="event.stopPropagation(); agregarProducto(${prod.id_producto}, '${prod.nombre_producto}', ${prod.precio}, '${rutaImg}')">
                Agregar al carrito
            </button>
        </div>
    `;
    return div;
}

// FUNCIONES DEL MODAL (Funcionan en cualquier página)
function abrirModal(p) {
    modalId = p.id;
    modalNombre = p.nombre;
    modalPrecio = p.precio;
    modalImagenes = p.imagenes;
    modalCantidad = 1;

    document.getElementById("modalNombre").textContent = p.nombre;
    document.getElementById("modalDescripcion").textContent = p.descripcion;
    document.getElementById("modalPrecio").textContent = p.precio.toLocaleString();
    document.getElementById("modalCantidad").textContent = modalCantidad;
    document.getElementById("imagenGrande").src = p.imagenes[0];
    document.getElementById("modalProducto").style.display = "block";
}

function cerrarModal() {
    document.getElementById("modalProducto").style.display = "none";
}

function cambiarCantidad(valor) {
    modalCantidad = Math.max(1, modalCantidad + valor);
    document.getElementById("modalCantidad").textContent = modalCantidad;
}

function agregarDesdeModal() {
    if (modalId !== 0) {
        agregarProducto(modalId, modalNombre, modalPrecio, modalImagenes[0], modalCantidad);
        cerrarModal();
    }
}

// LÓGICA DEL CARRITO
function agregarProducto(id, nombre, precio, imagen, cantidad = 1) {
    let carrito = JSON.parse(localStorage.getItem('carrito')) || [];
    const index = carrito.findIndex(p => parseInt(p.id) === parseInt(id));

    if (index >= 0) {
        carrito[index].cantidad += parseInt(cantidad);
    } else {
        carrito.push({
            id: parseInt(id),
            nombre: nombre,
            precio: parseFloat(precio),
            imagen: imagen,
            cantidad: parseInt(cantidad)
        });
    }
    localStorage.setItem('carrito', JSON.stringify(carrito));
    actualizarContadorCarrito();
}

function actualizarContadorCarrito() {
    const carrito = JSON.parse(localStorage.getItem('carrito')) || [];
    const total = carrito.reduce((acc, p) => acc + p.cantidad, 0);
    const contador = document.getElementById('contador-carrito');
    if (contador) contador.innerText = total;
}

function corregirRutaImagen(ruta) {
    if (!ruta) return "/img/logo/logo.png";

    let limpia = ruta.trim();
    limpia = limpia.replace('static/', '').replace('./', '');

    return limpia.startsWith('/') ? limpia : '/' + limpia;
}