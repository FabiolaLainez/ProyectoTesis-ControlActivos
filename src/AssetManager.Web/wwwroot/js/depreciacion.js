(function () {
  'use strict';

  const form = document.getElementById('formDepreciacion');
  if (!form) {
    return;
  }

  const valorAdquisicion = document.getElementById('Depreciacion_ValorAdquisicion');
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
