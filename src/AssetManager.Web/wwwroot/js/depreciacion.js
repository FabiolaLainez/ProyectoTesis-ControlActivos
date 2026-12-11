(function () {
  'use strict';

  const form = document.getElementById('formDepreciacion');
  if (!form) {
    return;
  }

  // Autocompletado del selector de equipos: un solo campo donde se escribe
  // el código o el nombre y se elige el equipo de la lista de resultados.
  const campoEquipo = document.getElementById('filtroEquipo');
  const listaEquipos = document.getElementById('listaEquipos');
  const codigoEquipo = document.getElementById('Depreciacion_CodigoActivo');
  const datosEquipos = document.getElementById('datosEquipos');

  if (campoEquipo && listaEquipos && codigoEquipo && datosEquipos) {
    const equipos = Array.from(datosEquipos.options)
      .filter((opcion) => opcion.value)
      .map((opcion) => {
        const nombre = opcion.textContent.trim();
        return {
          codigo: opcion.value,
          nombre: nombre,
          texto: `${opcion.value} · ${nombre}`.toLowerCase(),
        };
      });

    let coincidencias = [];

    function cerrarLista() {
      listaEquipos.classList.add('d-none');
      campoEquipo.setAttribute('aria-expanded', 'false');
    }

    function seleccionarEquipo(equipo) {
      codigoEquipo.value = equipo.codigo;
      campoEquipo.value = `${equipo.codigo} · ${equipo.nombre}`;
      cerrarLista();

      const validacion = document.querySelector(
        '[data-valmsg-for="Depreciacion.CodigoActivo"]');

      if (validacion) {
        validacion.textContent = '';
      }
    }

    function pintarLista(termino) {
      coincidencias = equipos.filter((equipo) => equipo.texto.includes(termino));
      listaEquipos.textContent = '';

      if (coincidencias.length === 0) {
        const vacio = document.createElement('div');
        vacio.className = 'list-group-item text-muted';
        vacio.textContent = 'No se encontraron equipos';
        listaEquipos.appendChild(vacio);
      } else {
        coincidencias.forEach((equipo) => {
          const item = document.createElement('button');
          item.type = 'button';
          item.className =
            'list-group-item list-group-item-action d-flex justify-content-between align-items-center';

          const codigo = document.createElement('span');
          codigo.className = 'fw-semibold';
          codigo.textContent = equipo.codigo;

          const nombre = document.createElement('span');
          nombre.className = 'text-muted text-truncate ms-2';
          nombre.style.maxWidth = '18rem';
          nombre.textContent = equipo.nombre;

          item.append(codigo, nombre);

          // Evita que el campo pierda el foco antes del clic.
          item.addEventListener('mousedown', (evento) => evento.preventDefault());
          item.addEventListener('click', () => seleccionarEquipo(equipo));
          listaEquipos.appendChild(item);
        });
      }

      listaEquipos.classList.remove('d-none');
      campoEquipo.setAttribute('aria-expanded', 'true');
    }

    campoEquipo.addEventListener('focus', () => {
      pintarLista(campoEquipo.value.trim().toLowerCase());
    });

    campoEquipo.addEventListener('input', () => {
      // Si el texto ya no corresponde al equipo elegido, se limpia la
      // selección para que el formulario no envíe un equipo distinto del
      // que se muestra.
      const elegido = equipos.find((equipo) => equipo.codigo === codigoEquipo.value);

      if (!elegido || campoEquipo.value.trim().toLowerCase() !== elegido.texto) {
        codigoEquipo.value = '';
      }

      pintarLista(campoEquipo.value.trim().toLowerCase());
    });

    campoEquipo.addEventListener('keydown', (evento) => {
      if (evento.key === 'Escape') {
        cerrarLista();
        return;
      }

      // Con la lista abierta, Enter elige la primera coincidencia en lugar
      // de enviar el formulario.
      if (evento.key === 'Enter'
          && !listaEquipos.classList.contains('d-none')
          && coincidencias.length > 0) {
        evento.preventDefault();
        seleccionarEquipo(coincidencias[0]);
      }
    });

    document.addEventListener('click', (evento) => {
      if (!campoEquipo.contains(evento.target)
          && !listaEquipos.contains(evento.target)) {
        cerrarLista();
      }
    });
  }

  const valorAdquisicion = document.getElementById('Depreciacion_ValorAdquisicion');
  const fechaAdquisicion = document.getElementById('Depreciacion_FechaAdquisicion');
  const fechaInicio = document.getElementById('Depreciacion_FechaInicioDepreciacion');
  const fechaFinal = document.getElementById('Depreciacion_FechaFinalDepreciacion');
  const aniosVidaUtil = document.getElementById('Depreciacion_AniosVidaUtil');
  const valorDepreciacionAnual = document.getElementById('Depreciacion_ValorDepreciacionAnual');
  const porcentajeResidual = document.getElementById('Depreciacion_PorcentajeResidual');
  const valorResidual = document.getElementById('Depreciacion_ValorResidual');

  if (!valorAdquisicion
      || !fechaInicio
      || !fechaFinal
      || !aniosVidaUtil
      || !valorDepreciacionAnual
      || !porcentajeResidual
      || !valorResidual) {
    return;
  }

  function sumarAnios(fecha, anios) {
    const resultado = new Date(fecha.getTime());
    const diaOriginal = resultado.getDate();

    resultado.setFullYear(resultado.getFullYear() + anios);

    // Si la fecha original era 29 de febrero, el servidor ajusta al último
    // día de febrero; replicamos ese comportamiento en el navegador.
    if (resultado.getDate() !== diaOriginal) {
      resultado.setDate(0);
    }

    return resultado;
  }

  /**
   * Interpreta un importe escrito a mano. Acepta «10,000.50» (coma de
   * miles), «10.000,50» (punto de miles) y «10000.5», para que la coma no
   * se confunda con el separador decimal en español.
   */
  function parseNumero(texto) {
    if (typeof texto !== 'string') {
      return NaN;
    }

    const limpio = texto.replace(/[\s\u00A0]/g, '');

    if (!limpio) {
      return NaN;
    }

    const punto = limpio.lastIndexOf('.');
    const coma = limpio.lastIndexOf(',');
    let normalizado;

    if (punto >= 0 && coma >= 0) {
      // El último separador que aparece es el decimal; el resto agrupa miles.
      const puntoDecimal = punto > coma;
      normalizado = limpio
        .split(puntoDecimal ? ',' : '.').join('')
        .replace(puntoDecimal ? '.' : ',', '.');
    } else if (punto >= 0 || coma >= 0) {
      const separador = punto >= 0 ? '.' : ',';
      const partes = limpio.split(separador);
      const agrupaMiles = partes.length > 2 || (partes.length === 2 && partes[1].length === 3);

      normalizado = agrupaMiles
        ? partes.join('')
        : limpio.replace(separador, '.');
    } else {
      normalizado = limpio;
    }

    const numero = Number(normalizado);
    return Number.isFinite(numero) ? numero : NaN;
  }

  /** Formatea como moneda: «10,000.00». */
  function formatearNumero(valor) {
    if (!Number.isFinite(valor)) {
      return '';
    }

    return valor.toLocaleString('en-US', {
      minimumFractionDigits: 2,
      maximumFractionDigits: 2
    });
  }

  /** Importe sin ceros sobrantes: «10,000» o «10,000.5». */
  function formatearImporte(valor) {
    if (!Number.isFinite(valor)) {
      return '';
    }

    return valor.toLocaleString('en-US', {
      minimumFractionDigits: 0,
      maximumFractionDigits: 2
    });
  }

  function calcularDepreciacion() {
    const valor = parseNumero(valorAdquisicion.value);
    const anios = parseInt(aniosVidaUtil.value, 10);
    const porcentaje = parseNumero(porcentajeResidual.value);

    if (!Number.isFinite(valor)
        || valor < 0
        || !Number.isFinite(anios)
        || anios <= 0
        || valor <= 0
        || !Number.isFinite(porcentaje)
        || porcentaje < 0
        || porcentaje > 100) {
      valorDepreciacionAnual.value = '';
      valorResidual.value = '';
      return;
    }

    // Residual = costo × % de residual, igual que en el servidor.
    const residual = Math.round(valor * porcentaje) / 100;

    valorResidual.value = formatearNumero(residual);

    // Con residual igual al costo no queda nada por depreciar.
    if (valor - residual <= 0) {
      valorDepreciacionAnual.value = '';
      return;
    }

    // Anual = (costo − residual) ÷ años.
    const anual = Math.round((valor - residual) / anios * 100) / 100;

    valorDepreciacionAnual.value = formatearNumero(anual);
  }

  function calcularAniosVidaUtil() {
    aniosVidaUtil.value = '';

    if (!fechaInicio.value || !fechaFinal.value) {
      return;
    }

    const inicio = new Date(fechaInicio.value + 'T00:00:00');
    const final = new Date(fechaFinal.value + 'T00:00:00');

    if (Number.isNaN(inicio.getTime()) || Number.isNaN(final.getTime())) {
      return;
    }

    // Años completos transcurridos (piso), igual que el cálculo del servidor.
    let anios = final.getFullYear() - inicio.getFullYear();

    if (sumarAnios(inicio, anios) > final) {
      anios--;
    }

    aniosVidaUtil.value = String(Math.max(anios, 0));
  }

  /**
   * Al enfocar el campo se muestra el número crudo para editarlo; al salir
   * se muestra con separadores de miles («10,000»).
   */
  function mostrarValorCrudo(campo) {
    const numero = parseNumero(campo.value);

    if (Number.isFinite(numero)) {
      campo.value = String(numero);
    }
  }

  function mostrarValorFormateado(campo) {
    const numero = parseNumero(campo.value);

    if (Number.isFinite(numero)) {
      campo.value = formatearImporte(numero);
    }
  }

  valorAdquisicion.addEventListener('input', calcularDepreciacion);
  valorAdquisicion.addEventListener('change', calcularDepreciacion);

  // El residual depende del porcentaje capturado, de él depende el anual.
  porcentajeResidual.addEventListener('input', calcularDepreciacion);
  porcentajeResidual.addEventListener('change', calcularDepreciacion);

  // La vida útil cambia con las fechas y de ella depende el anual.
  [fechaInicio, fechaFinal]
    .forEach(function (elemento) {
      elemento.addEventListener('input', function () {
        calcularAniosVidaUtil();
        calcularDepreciacion();
      });

      elemento.addEventListener('change', function () {
        calcularAniosVidaUtil();
        calcularDepreciacion();
      });
    });

  /**
   * Al elegir la fecha de adquisición se copia como fecha de inicio de
   * depreciación (la asignación programática no dispara eventos, por eso se
   * recalcula aquí). El usuario puede ajustarla después: el servidor guarda
   * lo que se envíe.
   */
  function sincronizarFechaInicioConAdquisicion() {
    if (!fechaAdquisicion || !fechaAdquisicion.value) {
      return;
    }

    fechaInicio.value = fechaAdquisicion.value;
    calcularAniosVidaUtil();
    calcularDepreciacion();
  }

  if (fechaAdquisicion) {
    fechaAdquisicion.addEventListener('change', sincronizarFechaInicioConAdquisicion);
    fechaAdquisicion.addEventListener('input', sincronizarFechaInicioConAdquisicion);
  }

  valorAdquisicion.addEventListener('focus', function () {
    mostrarValorCrudo(valorAdquisicion);
  });

  valorAdquisicion.addEventListener('blur', function () {
    mostrarValorFormateado(valorAdquisicion);
  });

  mostrarValorFormateado(valorAdquisicion);

  calcularAniosVidaUtil();
  calcularDepreciacion();
})();
