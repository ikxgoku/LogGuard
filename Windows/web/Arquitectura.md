# LogGuard · Interfaz web y agente local

## Qué funciona hoy

En la web, **Seguridad de mi PC** analiza archivos que eliges. **Iniciar auditoría** muestra datos ficticios. En la aplicación de Windows, **Analizar mi PC** ya consulta las últimas 24 horas del registro de Seguridad a petición tuya, si tienes permiso de lectura.

## Cómo funcionaría el agente

La aplicación de Windows incluiría una copia de la interfaz web mediante WebView2, un componente que muestra páginas dentro de una ventana de escritorio. Un módulo local de la aplicación haría las comprobaciones sin abrir un puerto ni instalar un servicio permanente.

1. **Autorizas una revisión.** Una ventana de la aplicación indica qué se leerá. Puedes aceptar una vez o cancelar. Para revisar un proyecto, eliges su carpeta en el selector de Windows. LogGuard no pide contraseñas, PIN ni códigos.
2. **El agente trabaja automáticamente** con tus permisos actuales y en modo de solo lectura. Puedes cancelar y descartar los datos en cualquier momento. Cada nueva ejecución requiere permiso.
3. **La interfaz recibe solo un resumen JSON** y genera el plan sin ejecutar cambios. Al salir del modo descarta el resumen.

| Modo | Lectura local | Resumen |
| --- | --- | --- |
| Seguridad de mi PC | Eventos de Windows 4624 y 4625 mediante el lector actual | Intervalo, recuentos de accesos y fallos, alertas agrupadas y límites de cobertura |
| Auditoría local | Puertos en escucha según Windows, firewall, proxy, DNS, entradas de inicio y carpeta autorizada | Categoría, estado, explicación y pasos recomendados |
| Cuentas y accesos | Sin intervención del agente | Revisión guiada independiente |

Un puerto en escucha no demuestra que sea accesible desde internet. El agente consultaría únicamente el equipo local. Si una lectura falla, se marcaría como **No evaluada**, con el motivo. El verde solo se aplicaría a comprobaciones realizadas.

## Datos y permisos

El [JSON de ejemplo](auditoria-ejemplo.json) usa `version` 1, `modo` igual a `auditoria_local` y `origen` igual a `simulacion`. Cada elemento de `hallazgos` incluye `categoria`, `nivel`, `titulo`, `detalle` y `recomendaciones`.

- **Privacidad.** El agente procesaría los datos en memoria y produciría textos predefinidos, sin registros originales, IP, usuarios, rutas ni valores de secretos.
- **Canal local.** Solo la página principal empaquetada podría solicitar o cancelar una revisión. Se bloquearían páginas externas y mensajes de otros orígenes. Los enlaces oficiales se abrirían en el navegador normal.
- **Validación.** El agente rechazaría comandos, direcciones y rutas enviadas por la página. La interfaz validaría el tamaño, el formato y la correspondencia del resultado con la solicitud activa. Un archivo externo nunca bastaría para certificar un análisis real.
