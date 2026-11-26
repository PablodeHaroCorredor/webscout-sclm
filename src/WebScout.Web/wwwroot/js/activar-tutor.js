const formularioTutor = document.getElementById("activar-cuenta-tutor");

if (formularioTutor) {
    const codigo = window.location.hash.slice(1);
    if (/^[A-Za-z0-9_-]{43}$/.test(codigo)) {
        formularioTutor.elements.codigo.value = codigo;
        formularioTutor.querySelector('button[type="submit"]').disabled = false;
        history.replaceState(null, "", window.location.pathname + window.location.search);
        const confirmar = formularioTutor.elements.confirmacion;
        const clave = formularioTutor.elements.clave;

        function validarConfirmacion() {
            confirmar.setCustomValidity(clave.value === confirmar.value ? "" : "Las contraseñas deben coincidir.");
        }

        clave.addEventListener("input", validarConfirmacion);
        confirmar.addEventListener("input", validarConfirmacion);
    } else {
        formularioTutor.hidden = true;
        document.getElementById("activacion-sin-enlace").hidden = false;
    }
}
