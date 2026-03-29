// --- LÓGICA DEL BANNER / SLIDER ---
let currentSlide = 0;
const slides = document.querySelectorAll('.banner-slider img');
const totalSlides = slides.length;
const slideInterval = 5000; // 5 segundos

function showSlide(index) {
    const slider = document.querySelector('.banner-slider');
    // SEGURIDAD: Solo ejecutar si el slider existe y tiene imágenes
    if (slider && totalSlides > 0) {
        currentSlide = index % totalSlides;
        const offset = -currentSlide * 100;
        slider.style.transform = `translateX(${offset}vw)`;
    }
}

function autoSlide() {
    showSlide(currentSlide + 1);
}

let slideTimer = setInterval(autoSlide, slideInterval);

const container = document.querySelector('.banner-container');
// SEGURIDAD: Solo agregar eventos si el contenedor existe (evita el error de null)
if (container) {
    container.addEventListener('mouseover', () => {
        clearInterval(slideTimer);
    });

    container.addEventListener('mouseout', () => {
        clearInterval(slideTimer);
        slideTimer = setInterval(autoSlide, slideInterval);
    });
}

// Inicializar el primer slide si existen elementos
if (totalSlides > 0) {
    showSlide(currentSlide);
}


// --- LÓGICA DEL MENÚ ---
const menuIcon = document.getElementById('menu-icon');
const menu = document.getElementById('menu');

// SEGURIDAD: Línea 34 corregida para verificar que el icono exista
if (menuIcon && menu) {
    menuIcon.addEventListener('click', () => {
        if (menu.style.display === 'block') {
            menu.style.display = 'none';
        } else {
            menu.style.display = 'block';
        }
    });
}