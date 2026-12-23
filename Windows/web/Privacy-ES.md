# LogGuard Web 0.3.1 · Revisión de privacidad

Esta revisión documenta la edición web 0.3.1. Las menciones a la portada y a los ZIP anteriores describen el entorno original de pruebas. El repositorio distribuye los dos HTML independientes.

## Resultado

En el código de LogGuard Web revisado, los registros se leen y procesan en el navegador. En las pruebas con datos ficticios, Chromium solo solicitó el HTML al servidor local. Después de abrirlo, no observé solicitudes de red de la aplicación al cambiar de modo, filtrar, revisar ni generar informes. Los datos de una descarga pueden terminar en la nube si la carpeta de destino está sincronizada.

La antigua frase «Your data stays on this device» era demasiado amplia. Ahora se explica qué procesa LogGuard en el navegador. Si entras por un enlace web, el alojamiento puede recibir tu IP, la ruta, la hora, datos del navegador y las cookies aplicables al abrir la página. No hace falta entregarle los registros para usar la web. Para evitar incluso el acceso al alojamiento durante la revisión, extrae el ZIP en una carpeta local y abre el HTML sin conexión.

## Alcance

Revisé el HTML, CSS y JavaScript de ambas ediciones, la plantilla de PC, la portada de descargas, los fragmentos de los otros dos modos, los catálogos JSON que alimentan la página y las copias empaquetadas. El CSS está dentro del HTML. No hay archivos CSS separados ni bibliotecas web descargadas en tiempo de ejecución.

Archivos principales en el código fuente distribuido

- `LogGuard.html` es la plantilla del modo PC. En el servidor, el archivo homónimo es una copia de la aplicación en inglés.
- `Windows/web/modes.html`, `modes.js`, `hardening.html`, `hardening.js`, los catálogos y los diccionarios de traducción generan las dos ediciones con `build.py` y `privacy.py`.
- `LogGuard-EN.html` y `LogGuard-Modos.html` son las aplicaciones completas para usar sin conexión. Los números de línea de las tablas se aplican a ambas, salvo cuando se indica un archivo distinto. Se cuentan las líneas físicas, sin ajuste visual de texto.
- `index.html` es la portada servida por separado. No recibe los registros ni comparte estado con los tres modos.

No quedó ningún archivo HTML, CSS o JavaScript de la aplicación web disponible sin revisar. No se inspeccionó el interior del ejecutable nativo ni la infraestructura del proveedor de la vista previa, las extensiones, los servicios de sincronización o la configuración de tu PC. Las pruebas se hicieron en Chromium, con datos inventados. La edición independiente de Windows 0.2 conserva los accesos manuales a Google de su catálogo de escritorio. El código nativo que abre el navegador está en `src/Modes.cs`, líneas 122–125. El sitio web ya no usa ese catálogo.

## Salidas que se quitaron

En la versión 0.3, `web/modes.html` línea 116 incluía `<a id="serviceLink" target="_blank" rel="noopener noreferrer" hidden>`. En `web/modes.js`, líneas 125–131, se validaba el destino y la línea 128 hacía `el('serviceLink').href=u.href`. En los dos HTML publicados correspondía a las líneas 591, 604 y 904–910. No se añadían IP del registro, respuestas ni archivos a la URL.

Las seis entradas originales estaban en `web/accounts-en.json` y en el catálogo compartido en español `cuentas.json`. La web ahora usa catálogos propios sin direcciones y conserva instrucciones de revisión manual.

| Línea anterior | Valor de url | Al abrirlo |
| --- | --- | --- |
| 10 | `https://myaccount.google.com/device-activity` | Google recibía una solicitud para consultar dispositivos. |
| 17 | `https://myaccount.google.com/security` | Se solicitaba la página de seguridad para comprobar la recuperación. |
| 24 | `https://mail.google.com/mail/#settings/fwdandpop` | Gmail recibía una solicitud a /mail/. La sección de reenvío tras # la interpreta el navegador. |
| 31 | `https://mail.google.com/mail/#settings/accounts` | Gmail recibía una solicitud a /mail/. La sección de cuentas tras # tampoco viaja en la petición HTTP inicial. |
| 38 | `https://myaccount.google.com/connections` | Se solicitaba la página de aplicaciones conectadas. |
| 45 | `https://myaccount.google.com/security` | La misma página de seguridad servía para verificar el segundo factor. |

Pulsar un enlace permitía al proveedor conocer la IP de la conexión y recibir cabeceras y cookies que le correspondieran. El atributo noreferrer evitaba enviar la página de procedencia. Un navegador también podía anticipar una resolución DNS. Los enlaces se eliminaron porque una CSP de recursos no bloquea por sí sola toda navegación de nivel superior.

En la portada, la línea 28 anterior contenía `<img src="Modes.png">`. Generaba un GET al mismo alojamiento con los metadatos habituales, sin registros. La línea 30 actual contiene la imagen dentro del HTML como `data:image/png;base64,…`. La portada conserva enlaces relativos de navegación y descarga en las líneas 27, 28, 30 y 36. Al elegirlos, el navegador solicita al mismo servidor el archivo elegido. Son solicitudes de páginas, capturas, documentación o paquetes de distribución. Ningún enlace toma datos de los registros. Para el análisis sin red, abre directamente el HTML extraído.

## Casos revisados que no suben datos

| Código y líneas | Qué sucede |
| --- | --- |
| Antes 113–119 y 344, `<form id="filter">` y `e.preventDefault()` | No había destino externo y se cancelaba el envío. Se sustituyó por `<div id="filter" role="search">` en 116–122. La línea 354 actual usa `$('ip').oninput=render`. El filtro se aplica en memoria. |
| 144–148, 341–353, `await f.arrayBuffer()` y `parse($('paste').value,…)` | Se lee el archivo elegido o el texto pegado. El nombre del archivo puede aparecer en el informe. Los campos de registro e IP desactivan el corrector y el autocompletado. |
| 164, `new URL('http://['+v+']/').hostname` | Solo normaliza una dirección IPv6. El constructor de URL no abre una conexión ni consulta DNS. |
| 200–201, `new DOMParser().parseFromString(text,'application/xml')` | Se rechazan declaraciones de entidades y DOCTYPE. Se extraen campos del XML local. |
| 279–280 y 361, `el.innerHTML` y `textContent` | La plantilla de la alerta es un literal fijo. Los valores del registro se insertan como texto, también en la tabla. |
| 371–374, `a.href=URL.createObjectURL(new Blob(...))` y `a.click()` | El botón de informe de PC guarda un JSON local. Puede incluir origen, filtro, IP, usuario, equipo, horas, recuentos y nombre de archivo. No hay petición HTTP. |
| 649–651, `document.createElementNS` con `http://www.w3.org/2000/svg` | El texto identifica el espacio de nombres SVG. El icono se dibuja en el documento y no se consulta W3C. |
| 659–666 y 770–785, `URL.createObjectURL`, `link.download`, `link.click()` | Se descargan el JSON ficticio de la auditoría o el TXT con pasos y marcas. Las URL blob se revocan. En el fuente, véase `web/hardening.js` 43–52 y 155–169. |
| 319–328, 818–827, 834 y 918–925 | La aplicación vacía resultados y respuestas al volver a Modos y al recibir pagehide. Esto no elimina archivos descargados ni garantiza un borrado forense de la memoria. |

No encontré llamadas activas de la aplicación a fetch, XMLHttpRequest, WebSocket, EventSource, sendBeacon, WebRTC, analíticas, píxeles, almacenamiento persistente del navegador, cookies o servicios de terceros. No hay importaciones CSS, fuentes remotas, scripts de CDN, imágenes remotas, marcos ni trabajadores de servicio. Se usan fuentes del sistema y gráficos SVG internos. El código de pruebas separado sí contiene solicitudes ficticias para verificar el bloqueo.

### Versiones anteriores

Revisé también las primeras maquetas y las copias HTML de los ZIP disponibles. La primera demo usa las muestras incluidas. El prototipo de IP tenía un formulario local en 56–62, cancelaba su envío en 162 y analizaba IPv6 en 88. Se reemplazó ese formulario en la copia de trabajo. La plantilla de la edición Python incluye un bloque JSON inicialmente vacío. El lanzador puede rellenarlo con datos reales en un HTML local que debe mantenerse privado. Las copias que ya hayas descargado no se actualizan solas.

## Política de seguridad de contenido

La línea 3 de cada aplicación contiene la CSP completa antes de los estilos y scripts. La versión anterior ya usaba `connect-src 'none'` y `form-action 'none'`, pero aceptaba scripts y estilos incrustados sin distinguirlos. Se eliminó `unsafe-inline`. El generador calcula huellas SHA-256 de los dos bloques de JavaScript ejecutable y de los cinco bloques CSS de cada edición. Si se editan, reconstruye la web. El JSON incrustado es solo texto de datos.

- `default-src 'none'` bloquea recursos por defecto. `connect-src 'none'` bloquea las conexiones de las API de red cubiertas, incluso al mismo servidor.
- `form-action 'none'`, `base-uri 'none'`, `object-src 'none'`, `frame-src 'none'`, `worker-src 'none'` y `manifest-src 'none'` cierran vías adicionales.
- `img-src 'none'`, `font-src 'none'` y `media-src 'none'` bloquean las cargas correspondientes. Solo la portada usa `img-src data:` para su imagen incrustada.
- `script-src` y `style-src` permiten solo los bloques con las huellas indicadas. `script-src-attr 'none'` y `style-src-attr 'none'` impiden atributos de código y estilos incrustados en el marcado.
- Las líneas 4 y 5 de la aplicación piden omitir el referente y desactivar la resolución DNS anticipada. No se configura ningún destino de informes de CSP.

La política se aplica al documento que recibes. No controla las extensiones, el sistema operativo, una copia alterada junto con su política, la sincronización de archivos ni la infraestructura que entrega el HTML.

## Cómo comprobarlo en Chrome o Edge

1. Extrae el ZIP y abre LogGuard-EN.html o LogGuard-Modos.html en una carpeta local sin sincronización. Para una comprobación limpia usa un perfil sin extensiones.
2. Pulsa F12 o Ctrl + Mayús + I. Abre Red o Network y elige Todo o All. Activa Preserve log y Disable cache. Recarga. El archivo local puede aparecer como una fila file://. Si usas la vista alojada, la petición del HTML y las del entorno de vista previa son independientes del análisis.
3. Borra la lista con el icono de limpiar. Sin escribir datos reales, ejecuta el ejemplo de PC, filtra por 192.0.2.15, pulsa Enter y guarda el informe. Vuelve a Modos, marca una respuesta en Cuentas y genera el plan del tercer modo.
4. No deberían aparecer peticiones HTTP, HTTPS ni WebSocket iniciadas por la aplicación. Una URL blob: corresponde a un archivo generado localmente. Consulta la columna Initiator para separar la página de cualquier extensión o marco de vista previa.
5. Activa Offline en Red y repite las acciones con el HTML local. En Elementos o Elements busca Content-Security-Policy. También puedes abrir el archivo en un editor y leer la línea 3. Se usa una etiqueta meta, por lo que no tiene que figurar en los encabezados HTTP.

### Comprobación automatizada opcional

En el ZIP de código, desde Windows y con Python, Playwright y Chromium instalados, ejecuta

    python web/build.py
    python tests/test_web.py
    python tests/test_privacy.py

En la prueba de privacidad, las líneas 40–76 sirven el HTML de memoria, bloquean otras solicitudes y mantienen el navegador sin red. Las líneas 78–115 prueban las tres vistas y un CSV ficticio. Las líneas 119–170 generan intentos controlados sin información personal hacia un dominio reservado .invalid. Se comprueba el evento securitypolicyviolation con disposición enforce para cinco canales de conexión y una imagen. Un simple error de conexión no sería suficiente para dar esta prueba por válida.
