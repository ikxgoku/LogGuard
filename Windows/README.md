# LogGuard 0.2

LogGuard ayuda a revisar dos situaciones distintas. **Seguridad de mi PC** busca patrones en los inicios de sesión del equipo. **Cuentas y accesos** te guía para comprobar quién puede entrar en un servicio y qué permisos conserva. El menú **Modos** permite terminar una revisión y elegir otra. Los resultados se mantienen separados.

## Revisar mis cuentas

1. Elige **Revisar mis cuentas**. Hay cuatro categorías con 21 comprobaciones en total. Google y Gmail tiene seis. Banca en línea, Redes sociales y Otro servicio tienen cinco cada una.
2. Abre el servicio oficial y asegúrate de revisar la cuenta correcta. Comprueba el dispositivo, el navegador, la hora y la ubicación aproximada de las sesiones que muestre el proveedor. Un teléfono puede tener varias sesiones y una VPN o una red móvil puede cambiar la ciudad.
3. Revisa, según el servicio, los métodos de recuperación, el reenvío y los filtros de Gmail, el acceso delegado, las personas autorizadas, los permisos de terceros y la verificación en dos pasos. En banca abre tú mismo la aplicación oficial. Si un dato no está disponible, elige **Tengo dudas**.
4. Marca cada respuesta y abre **Resumen**. Una sesión que no reconoces tiene prioridad sobre una duda. La guía propone pasos como cerrar la sesión desde el servicio, revocar una aplicación, cambiar la contraseña o contactar al banco por un canal oficial. Tú decides qué hacer en cada servicio.
5. Puedes alternar entre categorías. **Nueva revisión** reinicia solo la categoría actual tras confirmar. Úsala antes de revisar una segunda cuenta del mismo tipo. **Modos** descarta todas las respuestas.

| Estado | Significado |
| --- | --- |
| Sin revisar o Revisión incompleta | Faltan respuestas y todavía no hay alertas. |
| Sin alertas declaradas | Todas las comprobaciones se marcaron en orden. No garantiza la seguridad de la cuenta. |
| Revisar | Declaraste una duda o falta protección adicional. |
| Alerta crítica | Indicaste un acceso, dato o permiso que no reconoces. Verifícalo cuanto antes con el proveedor. |

## Diseño y privacidad

- El menú de escritorio en `src/Modes.cs` abre una ventana a la vez. La ventana del equipo conserva el motor de análisis, el visor y los informes de PC. La ventana de cuentas usa una instancia de `AccountReview` por categoría. Su estado consiste en opciones y la posición del paso actual. No hay campos de credenciales ni identificadores de cuenta.
- `cuentas.json` contiene preguntas, instrucciones y recomendaciones. Se incorpora en la compilación de escritorio y en la web. `src/AccountReview.cs` y `web/modes.js` evalúan las respuestas en memoria. Nunca combinan respuestas con registros de Windows, IP o informes. El modo de cuentas no guarda archivos, cookies ni datos en el almacenamiento del navegador.
- LogGuard no lee directamente las sesiones de los servicios ni modifica permisos. En esta versión la revisión es guiada. En Windows, los botones de Google y Gmail abren páginas oficiales HTTPS en el navegador solo cuando los pulsas. Esas páginas usan su propia conexión y su propia sesión. La web de LogGuard no recibe credenciales, PIN, códigos, cookies de los proveedores ni datos bancarios. El análisis local y la guía funcionan sin conexión una vez descargados. Consultar el servicio sí puede requerir internet.
- Si en el futuro un proveedor ofrece una API oficial adecuada, una integración opcional podría usar OAuth 2.0 con autorización en el navegador del sistema, código de autorización con PKCE, permisos mínimos de lectura y revocación desde el proveedor. Se limitaría al modo de cuentas, con consentimiento para cada proveedor y tokens en memoria durante la revisión. OAuth por sí solo no da acceso a todos los dispositivos, sesiones o reglas. Las comprobaciones sin API compatible seguirán siendo guiadas. Para banca se mantiene la revisión en la aplicación oficial.

## Abrir modo PC en Windows

1. [Descarga la versión de prueba](https://github.com/ikxgoku/LogGuard/releases/download/v0.3.1/LogGuard-Windows-0.2.zip), extrae el ZIP y abre `LogGuard.exe`. Si prefieres compilarla, sigue las instrucciones de abajo y abre `bin\Release\LogGuard.exe`.
2. Elige **Abrir modo PC** y pulsa **Analizar mi PC** para consultar las últimas 24 horas con tus permisos actuales.
3. Revisa las alertas con las flechas. En **Ver eventos** puedes escribir una IP o una cuenta para filtrar la tabla. La búsqueda solo cambia la tabla.
4. Usa **Guardar informe** para exportar el resumen del análisis completo como TXT o JSON. Elige una carpeta privada. Las horas del TXT y la interfaz son locales. El JSON usa UTC.

**Ver ejemplo** usa 19 eventos ficticios con una alerta alta y otra media. **Abrir XML** lee una exportación local de Seguridad de hasta 64 MB. El modo XML analiza el intervalo del archivo.

## Requisitos del escritorio y límites del análisis local

- Windows 10 actualizado o Windows 11 con .NET Framework 4.7.2 o posterior. Solo la lectura directa de eventos requiere permiso para leer Seguridad.
- Versión de prueba sin firma digital. Mantén activas las protecciones de Windows. Si el equipo impide la ejecución, consulta a la persona que lo administra.
- El programa no modifica el registro, las cuentas ni las políticas de seguridad. No transmite datos. El análisis solo se ejecuta al pedirlo y se conserva en memoria hasta volver al inicio o cerrar la aplicación. Solo escribe un informe cuando lo pides.
- Windows puede limitar quién ve el registro. Si se deniega el acceso, solicita una revisión autorizada a quien administra el equipo. No se solicitan ni se almacenan credenciales.
- Se consultan los 50 000 eventos más recientes del intervalo, con identificadores 4624 y 4625. El panel avisa si se alcanza el límite. Solo se analizan eventos con equipo y cuenta, de tipos 2, 3, 7, 8, 10, 11, 12 y 13. Se separan las sesiones locales sin IP de los accesos de red. Se excluyen servicios, accesos remotos sin IP utilizable y registros incompletos. El total puede diferir del Visor de eventos. La auditoría y la retención limitan la cobertura.
- Se compara la misma cuenta (incluido el dominio cuando consta), origen y equipo. Se abre una alerta media al alcanzar 5 fallos en una ventana de 300 segundos, sin éxitos intermedios. Los fallos siguientes se agrupan mientras no haya una pausa superior a 300 segundos. Un éxito dentro de los 300 segundos posteriores al último fallo eleva la alerta a alta. Un éxito reinicia el recuento.
- Una contraseña antigua o mal escrita puede activar la regla. Una IP compartida o campos de dominio inconsistentes pueden afectar a la correlación. La alerta no identifica a una persona ni demuestra una intrusión. El resultado sin alertas tampoco garantiza la seguridad del equipo.

## Compilar y probar el código fuente

Se usa C# 5 con Windows Forms y System.Diagnostics.Eventing.Reader. Abre una consola de desarrollador de Visual Studio con el paquete de destino de .NET Framework 4.7.2. Dentro de esta carpeta ejecuta

    msbuild LogGuard.csproj /t:Rebuild /p:Configuration=Release
    msbuild LogGuard.csproj /t:Rebuild /p:Configuration=Tests
    bin\Tests\LogGuard.Tests.exe

Las 44 pruebas usan registros sintéticos y respuestas simuladas. Comprueban también las prioridades, el reinicio por categoría y los dominios permitidos. El binario de la aplicación se genera en bin\Release. El icono está incluido y su generador se conserva en tests/IconBuilder.cs. La compilación de distribución se hizo con Mono y los ensamblados de referencia de Microsoft para .NET Framework 4.7.2. La compilación de prueba carece de firma digital.

## Versión web

Desde la carpeta que contiene `LogGuard.csproj` ejecuta `python web/build.py` con Python 3. El archivo `LogGuard.html` de la carpeta superior es la plantilla del analizador original. Conserva la estructura del ZIP. El resultado es `LogGuard-Modos.html`, también en la carpeta superior. Ábrelo directamente en un navegador moderno. No requiere servidor ni instalación de Python para usarlo.

La web permite cargar manualmente archivos XML de Windows, registros SSH o CSV compatibles de hasta 32 MB, o probar el ejemplo. El navegador no consulta directamente el registro de Seguridad de Windows. Para esa función utiliza el programa de escritorio. Nunca publiques registros ni informes reales.
