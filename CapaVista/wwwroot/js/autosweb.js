// Mostrar u ocultar los campos de contraseña sin enviar su contenido.
document.addEventListener('click', function (evento) {
    const boton = evento.target.closest('[data-mostrar]');
    if (!boton) return;

    const identificador = boton.getAttribute('data-mostrar');
    const campo = document.getElementById(identificador);
    if (!campo) return;

    const visible = campo.type === 'password';
    campo.type = visible ? 'text' : 'password';
    boton.textContent = visible ? 'Ocultar' : 'Mostrar';
    boton.setAttribute('aria-pressed', visible ? 'true' : 'false');
});
