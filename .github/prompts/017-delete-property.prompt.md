---
name: 017-delete-property
agent: agent
---

Sigue exactamente el proceso, las reglas y el flujo interactivo definidos en:

.github\prompts\speckit-specify-prompt-interactive.prompt.md

Utiliza ese prompt como procedimiento principal para generar la nueva especificación.

La solicitud que debes procesar mediante ese flujo es la siguiente:

Como operador del catálogo Realtor, quiero eliminar una propiedad existente mediante su identificador, para retirar del sistema aquellos inmuebles que ya no deben publicarse ni estar disponibles para consulta. El nombre de la spec sera 017-delete-property.

Aún no existe un endpoint para realizar esta operación y debe crearse un endpoint `DELETE /api/properties/{id}`. El endpoint deberá seguir la arquitectura de vertical slices y las convenciones existentes en el proyecto.

Tanto en el detalle de la propiedad como en el elemento del listado, se debe agregar un botón para eliminar el inmueble representado. Al usar este botón, el usuario debe confirmar la acción antes de proceder con la eliminación.

La eliminación debe ser física (no lógica) y debe eliminar todos los datos asociados al inmueble, incluyendo la imagen que lo representa.

La acción de eliminación debe:

Solicitar una confirmación antes de proceder.
Mostrar una confirmación cuando la eliminación se complete correctamente.
Mostrar un mensaje de error comprensible cuando la eliminación no pueda realizarse.
Evitar que múltiples clics generen solicitudes duplicadas.
Después de una eliminación exitosa:

- Si estamos en el listado, refrescar el listado y mostrar el mensaje de confirmación.
- Si estamos en el detalle, redirigir al listado y mostrar el mensaje de confirmación.
  Para otros errores del servidor o una pérdida de conexión, mantener la pantalla actual y mostrar un mensaje de error comprensible.

La implementación debe reutilizar los componentes, estilos, servicios HTTP, modelos, sistema de diseño y patrones de manejo de errores que ya existen en app\frontend\src\RealtorWeb\RealtorWeb.csproj.

La especificación debe enfocarse en el comportamiento esperado y en los criterios de aceptación, sin definir todavía detalles internos de implementación.
