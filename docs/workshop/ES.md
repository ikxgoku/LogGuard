# ¿Qué acceso investigarías primero?

[English](README.md) · [Volver a LogGuard](../../README.es.md)

**Una práctica de cinco minutos para aprender a leer registros.** Usa solo el ejemplo ficticio incluido. No necesitas una cuenta real, permisos de administrador ni acceso a los equipos de una escuela o empresa.

![Cinco fallos y un acceso. Seis intentos ficticios desde 192.0.2.15 para la cuenta demo terminan en un inicio de sesión correcto.](LogGuard-ES.png)

## 1. Haz una predicción

A las 10:03:45 UTC falla el quinto intento de acceso. A las 10:04:10 la misma cuenta inicia sesión desde el mismo origen. Antes de abrir LogGuard, piensa en una explicación cotidiana y en un motivo para investigar.

## 2. Compara tres casos

[Descarga y extrae el ZIP de la web](https://github.com/ikxgoku/LogGuard/releases/download/v0.3.1/LogGuard-Web-0.3.1.zip). Abre **LogGuard-Modos.html → Abrir modo PC → Ver ejemplo**. Escribe cada dirección en el filtro **Origen**. Cuando haya coincidencias, pulsa **Ver eventos** para examinar las horas y las cuentas.

| Filtro | Pregunta |
| --- | --- |
| `192.0.2.15` | ¿Cuántos segundos pasan entre el último fallo y el acceso correcto? |
| `198.51.100.8` | ¿Qué cuenta se usó en los accesos correctos? |
| `203.0.113.77` | Si no hay coincidencias, ¿qué puedes concluir? |

<details><summary>Ver respuestas</summary>

- **25 segundos**. La cuenta `demo` acumula cinco fallos y un éxito desde el mismo origen. El riesgo es alto. Puede que la persona recordara su contraseña o que alguien más lograra entrar.
- **omar**. Los fallos son de `luz`. Hay un acceso correcto de `luz` desde otra dirección que termina en `.9`. La alerta de `.8` sigue en riesgo medio. Puedes comprobarlo en los [registros del ejemplo](../../samples/mixed.log).
- **Solo que los datos cargados no tienen eventos con esa dirección**. Podrían faltar registros. Revisa el período y la cobertura.

</details>

## 3. Decide qué comprobar

Compara tu predicción con la de otra persona. ¿Qué le preguntarías al titular de la cuenta sin pedirle su contraseña? ¿Qué registros autorizados o detalles de la sesión te ayudarían a decidir?

[Descargar la imagen de la práctica](LogGuard-ES.png) · [Sugerir mejoras con datos ficticios](https://github.com/ikxgoku/LogGuard/issues/new/choose)
