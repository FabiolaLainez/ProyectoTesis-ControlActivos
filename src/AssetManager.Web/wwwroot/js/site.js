(function () {
    'use strict';

    // --------------------------------------------------------------
    // Barra lateral responsive
    // --------------------------------------------------------------
    const body = document.body;
    const sidebar = document.getElementById('sidebarMenu');

    function abrirSidebar() {
        if (!sidebar) {
            return;
        }

        sidebar.classList.add('abierto');
        body.classList.add('sidebar-abierto');
    }

    function cerrarSidebar() {
        if (!sidebar) {
            return;
        }

        sidebar.classList.remove('abierto');
        body.classList.remove('sidebar-abierto');
    }

    document.addEventListener('click', function (event) {
        const toggle = event.target.closest('[data-sidebar-toggle]');

        if (toggle) {
            event.preventDefault();
            sidebar && sidebar.classList.contains('abierto') ? cerrarSidebar() : abrirSidebar();
            return;
        }

        if (event.target.closest('[data-sidebar-close]')) {
            event.preventDefault();
            cerrarSidebar();
        }
    });

    document.addEventListener('keydown', function (event) {
        if (event.key === 'Escape') {
            cerrarSidebar();
        }
    });

    // --------------------------------------------------------------
    // Tema claro u oscuro (persistido en localStorage)
    // --------------------------------------------------------------
    const CLAVE_TEMA = 'am-tema';

    function temaActual() {
        return document.documentElement.getAttribute('data-bs-theme') === 'dark'
            ? 'oscuro'
            : 'claro';
    }

    function aplicarTema(tema) {
        document.documentElement.setAttribute('data-bs-theme', tema === 'oscuro' ? 'dark' : 'light');

        try {
            localStorage.setItem(CLAVE_TEMA, tema);
        } catch (e) { /* almacenamiento no disponible */ }

        const etiqueta = tema === 'oscuro'
            ? 'Cambiar a tema claro'
            : 'Cambiar a tema oscuro';

        document.querySelectorAll('[data-theme-toggle]').forEach(function (boton) {
            boton.setAttribute('aria-pressed', String(tema === 'oscuro'));
            boton.setAttribute('aria-label', etiqueta);
            boton.setAttribute('title', etiqueta);
        });
    }

    document.addEventListener('click', function (event) {
        const boton = event.target.closest('[data-theme-toggle]');

        if (boton) {
            event.preventDefault();
            aplicarTema(temaActual() === 'oscuro' ? 'claro' : 'oscuro');
        }
    });

    // Sincroniza las etiquetas de los botones al cargar.
    aplicarTema(temaActual());

    // --------------------------------------------------------------
    // Confirmación para acciones destructivas
    // --------------------------------------------------------------
    document.addEventListener('submit', function (event) {
        const submitter = event.submitter;
        const mensaje = submitter && submitter.getAttribute('data-confirm');

        if (mensaje && !window.confirm(mensaje)) {
            event.preventDefault();
        }
    });

    // --------------------------------------------------------------
    // Matriz de permisos: seleccionar/deseleccionar por módulo
    // --------------------------------------------------------------
    function actualizarEstadoModulo(modulo) {
        const checks = Array.from(
            document.querySelectorAll('.permiso-check[data-modulo="' + modulo + '"]')
        );

        if (checks.length === 0) {
            return;
        }

        const seleccionados = checks.filter(function (check) { return check.checked; }).length;
        const control = document.querySelector('[data-check-all="' + modulo + '"]');

        if (!control) {
            return;
        }

        control.checked = seleccionados === checks.length;
        control.indeterminate = seleccionados > 0 && seleccionados < checks.length;
    }

    document.addEventListener('change', function (event) {
        const controlTodos = event.target.closest('[data-check-all]');

        if (controlTodos) {
            const modulo = controlTodos.getAttribute('data-check-all');
            const checks = document.querySelectorAll(
                '.permiso-check[data-modulo="' + modulo + '"]'
            );

            checks.forEach(function (check) {
                check.checked = controlTodos.checked;
            });

            controlTodos.indeterminate = false;
            return;
        }

        const checkPermiso = event.target.closest('.permiso-check');

        if (checkPermiso) {
            actualizarEstadoModulo(checkPermiso.getAttribute('data-modulo'));
        }
    });

    document.querySelectorAll('[data-check-all]').forEach(function (control) {
        actualizarEstadoModulo(control.getAttribute('data-check-all'));
    });

    // --------------------------------------------------------------
    // Mostrar u ocultar la contraseña (botón del ojito)
    // --------------------------------------------------------------
    document.addEventListener('click', function (event) {
        const boton = event.target.closest('[data-toggle-password]');

        if (!boton) {
            return;
        }

        const campo = document.getElementById(boton.getAttribute('data-toggle-password'));

        if (!campo) {
            return;
        }

        const estabaVisible = campo.type === 'text';
        campo.type = estabaVisible ? 'password' : 'text';

        boton.setAttribute('aria-pressed', String(!estabaVisible));
        boton.setAttribute('aria-label', estabaVisible ? 'Mostrar contraseña' : 'Ocultar contraseña');
        boton.setAttribute('title', estabaVisible ? 'Mostrar contraseña' : 'Ocultar contraseña');

        const iconoOjo = boton.querySelector('.icon-eye');
        const iconoOjoTachado = boton.querySelector('.icon-eye-off');

        if (iconoOjo) {
            iconoOjo.classList.toggle('d-none', !estabaVisible);
        }

        if (iconoOjoTachado) {
            iconoOjoTachado.classList.toggle('d-none', estabaVisible);
        }

        campo.focus();
    });
})();
