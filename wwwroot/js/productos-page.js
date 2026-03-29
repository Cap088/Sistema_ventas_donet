document.addEventListener("DOMContentLoaded", () => {
  fetch('/Home/GetProductos')
    .then(res => res.json())
    .then(data => {
      const contGato = document.getElementById('productos-gato');
      const contPerro = document.getElementById('productos-perro');

      if (contGato) contGato.innerHTML = "";
      if (contPerro) contPerro.innerHTML = "";

      data.forEach(prod => {
        const card = crearCardProducto(prod);
        
        if (prod.categoria === 'gato' && contGato) {
          contGato.appendChild(card);
        } else if (prod.categoria === 'perro' && contPerro) {
          contPerro.appendChild(card);
        }
      });
    })
    .catch(err => console.error("Error al cargar productos:", err));

  actualizarContadorCarrito();
});

function crearCardProducto(prod) {
  const div = document.createElement('div');
  div.classList.add('producto');

  const imagenRuta = corregirRutaImagen(prod.imagen_principal);

  // --- REINTEGRACION DEL MODAL ---
  // Al hacer clic en la tarjeta (div), se abre el modal con los datos de la base de datos
  div.onclick = () => abrirModal({
      id: prod.id_producto,
      nombre: prod.nombre_producto,
      precio: prod.precio,
      descripcion: prod.descripcion,
      imagenes: [imagenRuta] // Puedes pasar un array si tienes más fotos
  });

  div.innerHTML = `
    <div class="producto-card">
      <img src="${imagenRuta}" alt="${prod.nombre_producto}">
      <div class="producto-info">
        <h3>${prod.nombre_producto}</h3>
        <p class="precio">$${parseFloat(prod.precio).toLocaleString()}</p>
        <button class="btn-agregar" onclick="event.stopPropagation(); agregarProducto(${prod.id_producto}, '${prod.nombre_producto}', ${prod.precio}, '${imagenRuta}')">
          Agregar al carrito
        </button>
      </div>
    </div>
  `;
  return div;
}

// --- FUNCIONES DEL MODAL ---

// Variable global para que el botón "Agregar" del modal sepa qué ID usar
let modalIdActual = null;

function abrirModal(producto) {
  modalIdActual = producto.id; // Guardando el ID
  
  document.getElementById("modalNombre").textContent = producto.nombre;
  document.getElementById("modalDescripcion").textContent = producto.descripcion;
  document.getElementById("modalPrecio").textContent = `$${producto.precio.toLocaleString()}`;
  document.getElementById("modalCantidad").textContent = 1;
  document.getElementById("imagenGrande").src = producto.imagenes[0];

  const miniaturas = document.getElementById("miniaturas");
  if (miniaturas) {
    miniaturas.innerHTML = "";
    producto.imagenes.forEach((src) => {
      const img = document.createElement("img");
      img.src = src;
      // Al hacer clic en miniatura, cambia la grande
      img.onclick = (e) => {
          e.stopPropagation();
          document.getElementById("imagenGrande").src = src;
      };
      miniaturas.appendChild(img);
    });
  }

  const modal = document.getElementById("modalProducto");
  if (modal) modal.style.display = "block";
}

// Función para el botón "Agregar al carrito" que está DENTRO del modal
function agregarDesdeModal() {
    const nombre = document.getElementById("modalNombre").textContent;
    const precio = parseFloat(document.getElementById("modalPrecio").textContent.replace(/[^0-9.-]+/g,""));
    const imagen = document.getElementById("imagenGrande").src;
    const cantidad = parseInt(document.getElementById("modalCantidad").textContent);

    if (modalIdActual) {
        agregarProducto(modalIdActual, nombre, precio, imagen, cantidad);
        cerrarModal();
    }
}

// --- FUNCIONES PARA EL MODAL ---

function cambiarCantidadModal(valor) {
    let cantElem = document.getElementById("modalCantidad");
    let nuevaCant = parseInt(cantElem.textContent) + valor;
    if (nuevaCant >= 1) {
        cantElem.textContent = nuevaCant;
    }
}

function cerrarModal() {
  document.getElementById("modalProducto").style.display = "none";
}
