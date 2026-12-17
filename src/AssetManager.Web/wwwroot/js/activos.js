(function () {
  'use strict';

  const form = document.getElementById('formActivo');
  if (!form) {
    return;
  }

  const codigoInventario = document.getElementById('Activo_CodigoInventario');
  const barcodeContenedor = document.getElementById('codigoBarraContenedor');
  const barcodeImagen = document.getElementById('codigoBarraImagen');
  const barcodeVacio = document.getElementById('codigoBarraVacio');
  const barcodeTexto = document.getElementById('codigoBarraTexto');
  const barcodeUrl = barcodeContenedor ? barcodeContenedor.dataset.url : '';
  const textoVacio = barcodeVacio
    ? barcodeVacio.textContent
    : 'El código de barras se genera automáticamente desde el código de inventario.';

  const imagenesInput = document.getElementById('Imagenes');
  const quitarImagenes = document.getElementById('QuitarImagenes');
  const facturaInput = document.getElementById('FacturaPdf');
  const quitarFactura = document.getElementById('QuitarFactura');
  const imagenError = document.getElementById('imagenError');
  const validacionImagenes = document.querySelector('[data-valmsg-for="Imagenes"]');
  const btnImprimir = document.getElementById('btnImprimir');
  const btnSalir = document.getElementById('btnSalir');

  const maxImagenes = 5;
  const tamanoMaximoImagen = 5 * 1024 * 1024;
  let temporizadorCodigo;
  let imagenesUrl = [];

  function actualizarCodigoBarra(valor) {
    if (!barcodeImagen || !barcodeVacio) {
      return;
    }

    const codigo = (valor || '').trim();

    if (!codigo) {
      barcodeImagen.hidden = true;
      barcodeImagen.removeAttribute('src');
      barcodeVacio.textContent = textoVacio;
      barcodeVacio.hidden = false;
      if (barcodeTexto) {
        barcodeTexto.textContent = '';
      }
      return;
    }

    barcodeImagen.onload = function () {
      barcodeImagen.hidden = false;
      barcodeVacio.hidden = true;
    };

    barcodeImagen.onerror = function () {
      barcodeImagen.hidden = true;
      barcodeVacio.textContent = 'No se pudo generar el código de barras. Verifique el código de inventario.';
      barcodeVacio.hidden = false;
    };

    barcodeImagen.src = barcodeUrl
      + '?codigo=' + encodeURIComponent(codigo)
      + '&v=' + Date.now();

    if (barcodeTexto) {
      barcodeTexto.textContent = codigo;
    }
  }

  if (codigoInventario) {
    codigoInventario.addEventListener('input', function () {
      clearTimeout(temporizadorCodigo);
      temporizadorCodigo = setTimeout(function () {
        actualizarCodigoBarra(codigoInventario.value);
      }, 250);
    });

    actualizarCodigoBarra(codigoInventario.value);
  }

  function limpiarUrlsImagenes() {
    imagenesUrl.forEach(function (url) {
      URL.revokeObjectURL(url);
    });
    imagenesUrl = [];
  }

  function limpiarErrorImagenes() {
    if (imagenError) {
      imagenError.textContent = '';
    }

    if (validacionImagenes) {
      validacionImagenes.textContent = '';
    }
  }

  function mostrarErrorImagenes(mensaje) {
    if (imagenError) {
      imagenError.textContent = mensaje;
    }
  }

  /**
   * Guarda las imágenes elegidas como URLs para la hoja de impresión. No hay
   * vista previa en pantalla: solo se conserva lo necesario para la ficha.
   */
  function registrarImagenesElegidas(archivos) {
    limpiarUrlsImagenes();

    if (!archivos) {
      return;
    }

    archivos.forEach(function (archivo) {
      imagenesUrl.push(URL.createObjectURL(archivo));
    });
  }

  if (imagenesInput) {
    imagenesInput.addEventListener('change', function () {
      const archivos = Array.from(imagenesInput.files || []);

      limpiarErrorImagenes();

      if (archivos.length === 0) {
        registrarImagenesElegidas(null);
        return;
      }

      if (archivos.length > maxImagenes) {
        imagenesInput.value = '';
        mostrarErrorImagenes('Seleccione máximo 5 imágenes.');
        registrarImagenesElegidas(null);
        return;
      }

      const archivoInvalido = archivos.find(function (archivo) {
        return !/\.(png|jpe?g|webp)$/i.test(archivo.name)
          || archivo.size > tamanoMaximoImagen;
      });

      if (archivoInvalido) {
        imagenesInput.value = '';
        mostrarErrorImagenes('Cada imagen debe ser PNG, JPG o WEBP y pesar máximo 5 MB.');
        registrarImagenesElegidas(null);
        return;
      }

      registrarImagenesElegidas(archivos);

      // Elegir archivos nuevos deja la casilla «Quitar» lista para otra vez.
      if (quitarImagenes) {
        quitarImagenes.checked = false;
      }
    });
  }

  /** La casilla «Quitar» vacía la selección del campo de imágenes. */
  if (quitarImagenes && imagenesInput) {
    quitarImagenes.addEventListener('change', function () {
      if (!quitarImagenes.checked) {
        return;
      }

      imagenesInput.value = '';
      registrarImagenesElegidas(null);
      limpiarErrorImagenes();
    });
  }

  /** La casilla «Quitar» vacía la selección del campo de factura. */
  if (quitarFactura && facturaInput) {
    quitarFactura.addEventListener('change', function () {
      if (quitarFactura.checked) {
        facturaInput.value = '';
      }
    });

    facturaInput.addEventListener('change', function () {
      if (facturaInput.files && facturaInput.files.length > 0 && quitarFactura.checked) {
        quitarFactura.checked = false;
      }
    });
  }

  /**
   * Rellena la hoja de impresión (#fichaImpresion) con lo que hay en el
   * formulario en este momento, de modo que sirva tanto en "Nuevo activo"
   * (datos capturados) como en "Editar" (datos guardados).
   */
  function prepararFicha() {
    const ficha = document.getElementById('fichaImpresion');
    if (!ficha) {
      return;
    }

    const ahora = new Date();
    const fecha = ahora.toLocaleDateString('es-HN', {
      day: '2-digit',
      month: '2-digit',
      year: 'numeric'
    });
    const hora = ahora.toLocaleTimeString('es-HN', {
      hour: '2-digit',
      minute: '2-digit'
    });
    const sello = fecha + ' ' + hora;

    const fechaImpresion = document.getElementById('fichaFechaImpresion');
    const fechaPie = document.getElementById('fichaFechaPie');

    if (fechaImpresion) {
      fechaImpresion.textContent = sello;
    }

    if (fechaPie) {
      fechaPie.textContent = sello;
    }

    // Valores del formulario -> campos de la ficha.
    ficha.querySelectorAll('[data-campo]').forEach(function (destino) {
      const nombre = 'Activo_' + destino.dataset.campo;
      const control = document.getElementById(nombre);

      if (!control) {
        return;
      }

      let valor = formatearCampo(control);

      // El selector de departamento guarda solo el nombre; la cuenta vive en
      // la opción elegida y se agrega para la ficha ("101-02 / Enfermería").
      if (destino.dataset.campo === 'CentroCostosDepartamento'
          && control.tagName === 'SELECT') {
        const opcion = control.selectedOptions[0];
        const cuenta = opcion ? opcion.dataset.cuenta : '';

        if (valor !== '—' && cuenta) {
          valor = cuenta + ' / ' + valor;
        }
      }

      destino.textContent = valor;
    });

    prepararFichaImagenes(ficha);
    prepararFichaBarra(ficha);
  }

  /** Convierte el valor del control a texto legible en el papel. */
  function formatearCampo(control) {
    const valor = (control.value || '').trim();

    if (!valor) {
      return '—';
    }

    if (control.type === 'date') {
      const partes = valor.split('-');
      if (partes.length === 3) {
        return partes[2] + '/' + partes[1] + '/' + partes[0];
      }
    }

    return valor;
  }

  /** Copia las imágenes del formulario (existentes y elegidas) a la ficha. */
  function prepararFichaImagenes(ficha) {
    const destino = document.getElementById('fichaImagenes');
    if (!destino) {
      return;
    }

    destino.innerHTML = '';

    const originales = [];

    const actuales = document.getElementById('imagenesActuales');
    if (actuales) {
      actuales.querySelectorAll('img').forEach(function (img) {
        originales.push({ src: img.getAttribute('src'), alt: img.alt });
      });
    }

    imagenesUrl.forEach(function (url, indice) {
      originales.push({ src: url, alt: 'Imagen ' + (indice + 1) });
    });

    if (originales.length === 0) {
      const vacio = document.createElement('p');
      vacio.className = 'ficha-imagenes-vacio';
      vacio.textContent = 'Sin imágenes registradas.';
      destino.appendChild(vacio);
      return;
    }

    originales.forEach(function (datos) {
      const imagen = document.createElement('img');
      imagen.src = datos.src;
      imagen.alt = datos.alt || 'Imagen del activo';
      imagen.className = 'ficha-imagen';
      destino.appendChild(imagen);
    });
  }

  /** Copia el código de barras generado a la ficha. */
  function prepararFichaBarra(ficha) {
    const destino = document.getElementById('fichaBarra');
    const vacio = document.getElementById('fichaBarraVacio');
    const texto = document.getElementById('fichaBarraTexto');

    if (!destino) {
      return;
    }

    const disponible = barcodeImagen && barcodeImagen.src && !barcodeImagen.hidden;

    if (disponible) {
      destino.src = barcodeImagen.src;
      destino.hidden = false;

      if (vacio) {
        vacio.hidden = true;
      }

      if (texto) {
        texto.textContent = barcodeTexto ? barcodeTexto.textContent : '';
      }

      return;
    }

    destino.hidden = true;
    destino.removeAttribute('src');

    if (vacio) {
      vacio.hidden = false;
    }

    if (texto) {
      texto.textContent = '';
    }
  }

  if (btnImprimir) {
    btnImprimir.addEventListener('click', async function () {
      if (barcodeImagen && barcodeImagen.src && !barcodeImagen.complete) {
        await new Promise(function (resolve) {
          const listo = function () {
            barcodeImagen.removeEventListener('load', listo);
            barcodeImagen.removeEventListener('error', listo);
            resolve();
          };

          barcodeImagen.addEventListener('load', listo);
          barcodeImagen.addEventListener('error', listo);
        });
      }

      prepararFicha();

      // El encabezado del navegador usa el título del documento: durante la
      // impresión se cambia por uno limpio y luego se restaura.
      const tituloOriginal = document.title;
      document.title = 'Ficha de activo';

      try {
        window.print();
      } finally {
        document.title = tituloOriginal;
      }
    });
  }

  let formularioModificado = false;

  form.addEventListener('input', function () {
    formularioModificado = true;
  });

  form.addEventListener('change', function () {
    formularioModificado = true;
  });

  if (btnSalir) {
    btnSalir.addEventListener('click', function (evento) {
      if (formularioModificado && !window.confirm('¿Salir sin guardar los cambios?')) {
        evento.preventDefault();
      }
    });
  }
})();
