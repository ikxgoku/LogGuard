# LogGuard

[English](README.md) · [Descargar web en ZIP](https://github.com/ikxgoku/LogGuard/releases/download/v0.3.1/LogGuard-Web-0.3.1.zip) · [Windows 0.2](https://github.com/ikxgoku/LogGuard/releases/tag/v0.3.1) · [Práctica de cinco minutos](docs/workshop/ES.md)

[![Checks](https://github.com/ikxgoku/LogGuard/actions/workflows/checks.yml/badge.svg?branch=main)](https://github.com/ikxgoku/LogGuard/actions/workflows/checks.yml) [Licencia MIT](LICENSE) · [Contribuir](CONTRIBUTING.md)

**Cinco intentos fallidos. El sexto tuvo éxito. ¿Reconoces ese acceso?**

LogGuard ordena los inicios de sesión de Windows y los accesos SSH de Linux en una línea de tiempo. Puedes probarlo sin conexión con 19 eventos ficticios, sin subir archivos ni escribir contraseñas.

![Ejemplo de LogGuard con 19 eventos. Una alerta alta muestra cinco fallos y un acceso posterior. También hay una alerta media.](docs/example-es.png)

## Prueba el ejemplo

1. [Descarga el ZIP de la web](https://github.com/ikxgoku/LogGuard/releases/download/v0.3.1/LogGuard-Web-0.3.1.zip), haz clic derecho y selecciona **Extraer todo**. Abre **LogGuard-Modos.html** con doble clic. Solo necesitas un navegador moderno.
2. Pulsa **Abrir modo PC → Ver ejemplo**. Verás una alerta alta y otra media.
3. Filtra por la IP de origen `192.0.2.15`. El sexto intento de la cuenta ficticia `demo` tuvo éxito a las **10:04:10 UTC**. Cambia el filtro a `198.51.100.8` y compara los resultados.

¿Por qué la segunda alerta es media? En [mixed.log](samples/mixed.log), los accesos correctos corresponden a otra cuenta o vienen de otro origen. Puedes [revisar las tres muestras](samples).

Para llevar el ejemplo a clase, usa la [práctica de cinco minutos](docs/workshop/ES.md) con tres preguntas, una ilustración y las respuestas.

## Cómo se calcula el riesgo

LogGuard agrupa los eventos por cuenta, origen y equipo de destino cuando está disponible. Cinco fallos en cinco minutos generan una alerta media. Si la misma combinación registra un acceso correcto en los cinco minutos posteriores al último fallo, el riesgo sube a alto. Un acceso correcto reinicia el recuento.

Una contraseña antigua guardada en una aplicación también puede provocar una alerta. Comprueba si reconoces la hora y la cuenta. La ausencia de alertas depende de los registros disponibles. El filtro de IP busca coincidencias en los datos que has cargado.

| Edición | Qué puedes hacer |
| --- | --- |
| [Web 0.3.1](Windows/web/README.md) | Abrir un XML de Seguridad de Windows, registros de OpenSSH con fecha y zona horaria o un [CSV sencillo](samples/suspicious.log) de hasta 32 MB. Guardar los resultados filtrados en JSON. |
| [Windows 0.2](Windows/README.md) | [Descargar la versión de prueba sin firma digital](https://github.com/ikxgoku/LogGuard/releases/download/v0.3.1/LogGuard-Windows-0.2.zip) o compilar la aplicación en español. Mantén activas las protecciones de Windows. Consultar bajo demanda los eventos locales 4624 y 4625 de las últimas 24 horas con tus permisos actuales. |
| [Lanzador en Python](LEEME.txt) | Ejecutar `python Revisar.py` con Python 3.10 o posterior en Windows o Linux. Tras tu confirmación, guarda un informe HTML privado. |
| [Reglas TCP](auditoria_tcp) | Validar el archivo de ejemplo con `python auditoria_tcp/comprobar.py`. Este prototipo solo comprueba el formato de las reglas. |

**Cuentas y accesos** te guía para que revises las sesiones y los permisos en el servicio oficial. La **auditoría web es una simulación** con [hallazgos ficticios](Windows/web/auditoria-ejemplo.json). No inspecciona tu equipo.

## Privacidad

Usa solo registros propios o autorizados. Los dos HTML independientes procesan los datos en tu navegador. La política de seguridad bloquea las conexiones de la aplicación. Puedes [comprobarlo paso a paso](Windows/web/Privacy-ES.md).

**Guarda los informes en una carpeta privada sin sincronización.** Pueden incluir cuentas, direcciones IP, equipos y horas. Evita publicar registros reales o capturas con datos personales. Consulta [SECURITY.md](SECURITY.md).

## Participa

Prueba los dos filtros del ejemplo. Si alguna alerta te resulta confusa, [cuéntanos qué frase cambiarías](https://github.com/ikxgoku/LogGuard/issues/new/choose). También puedes aportar ejemplos inventados de otros formatos. Aceptamos comentarios en español e inglés.
