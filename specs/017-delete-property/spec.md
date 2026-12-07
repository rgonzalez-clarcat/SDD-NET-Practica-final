# Especificación de eliminación de propiedades

**Rama de funcionalidad**: `017-delete-property`

**Creado**: 2026-12-07

**Estado**: Implementada

**Entrada**: Solicitud del usuario y `.github/prompts/017-delete-property.prompt.md`

## Aclaraciones

### Sesión 2026-12-07

- Pregunta: ¿Qué debe ocurrir si `imageUrl` apunta a un recurso cuya propiedad exclusiva no está clara? → Respuesta: Eliminar solo imágenes propias; conservar recursos externos o compartidos.
- Pregunta: ¿Cómo debe mostrarse el error `404 Not Found` al eliminar desde el detalle antes de redirigir al listado? → Respuesta: Mantener el error en el detalle y esperar a que la persona lo cierre antes de redirigir.

## Ciclo de estado del spec

- Estado inicial: **Borrador**
- Transiciones permitidas: **Borrador -> Aprobada -> En implementación -> Implementada**
- No se debe cerrar en **Implementada** sin completar las tareas de `tasks.md` y registrar evidencia de validación en `quickstart.md`.

## Trazabilidad de estado

- 2026-12-07 Borrador - Especificación creada mediante el flujo `/speckit.specify`.
- 2026-12-07 Aprobada - La especificación quedó aprobada antes de iniciar la planificación.

## Escenarios de usuario y pruebas

### Historia de usuario 1 - Eliminar una propiedad existente (Prioridad: P1)

Como persona operadora del catálogo, quiero retirar una propiedad existente mediante su identificador para que deje de estar publicada y disponible para consulta.

**Por qué esta prioridad**: La eliminación física de una propiedad es el resultado principal de la iniciativa.

**Prueba independiente**: Eliminar una propiedad existente y comprobar la respuesta de éxito, su ausencia en el listado y el detalle, y la conservación del resto del catálogo.

**Escenarios de aceptación**:

1. **Dado** que existe una propiedad con un identificador válido, **cuando** se solicita su eliminación, **entonces** el sistema responde `204 No Content` sin cuerpo y la propiedad deja de estar disponible en el catálogo.
2. **Dado** que no existe una propiedad con el identificador solicitado, **cuando** se solicita su eliminación, **entonces** el sistema responde `404 Not Found` y no modifica el catálogo ni los recursos asociados.
3. **Dado** que el identificador tiene un formato inválido, **cuando** se solicita la eliminación, **entonces** el sistema responde `400 Bad Request`.
4. **Dado** que el catálogo contiene otras propiedades, **cuando** se elimina una propiedad, **entonces** las demás permanecen disponibles y sin modificaciones.

### Historia de usuario 2 - Eliminar desde el listado (Prioridad: P1)

Como persona operadora que consulta el listado, quiero eliminar una propiedad desde su tarjeta para retirarla sin abandonar el catálogo.

**Por qué esta prioridad**: Permite gestionar propiedades desde la vista principal.

**Prueba independiente**: Iniciar una eliminación desde una tarjeta, confirmar y comprobar que la propiedad desaparece del listado y se informa el resultado.

**Escenarios de aceptación**:

1. **Dado** que se muestra una propiedad en el listado, **cuando** la persona activa Eliminar, confirma mediante el control común de confirmación y la eliminación tiene éxito, **entonces** la propiedad deja de aparecer en la vista y se muestra un mensaje de éxito.
2. **Dado** que se muestra la confirmación, **cuando** la persona cancela, **entonces** no se envía la solicitud y la propiedad permanece disponible.
3. **Dado** que la eliminación falla por un error distinto de `404 Not Found` o por pérdida de conexión, **cuando** el sistema procesa el fallo, **entonces** la vista actual se conserva y se muestra un mensaje comprensible de error.
4. **Dado** que otra solicitud ya eliminó la propiedad, **cuando** la persona confirma su eliminación desde el listado y el endpoint responde `404 Not Found`, **entonces** se muestra el error correspondiente y se refresca el listado para retirar la propiedad.

### Historia de usuario 3 - Eliminar desde el detalle (Prioridad: P2)

Como persona operadora que consulta el detalle de una propiedad, quiero eliminarla desde esa vista con confirmación para evitar una eliminación accidental.

**Por qué esta prioridad**: La acción debe estar disponible también durante la consulta de detalle, manteniendo el mismo control y feedback que en el listado.

**Prueba independiente**: Iniciar la eliminación desde el detalle, cancelar y luego confirmar; comprobar que cancelar no cambia el estado y que el éxito conduce al listado.

**Escenarios de aceptación**:

1. **Dado** que se muestra el detalle de una propiedad, **cuando** la persona confirma su eliminación mediante el control común de confirmación y la eliminación tiene éxito, **entonces** la propiedad deja de estar disponible, la interfaz navega al listado y muestra un mensaje de éxito.
2. **Dado** que se muestra el detalle de una propiedad, **cuando** la persona cancela la confirmación, **entonces** no se envía la solicitud y el detalle continúa disponible.
3. **Dado** que la eliminación falla por un error distinto de `404 Not Found` o por pérdida de conexión, **cuando** se presenta el fallo, **entonces** la interfaz permanece en la pantalla actual y muestra un mensaje comprensible.
4. **Dado** que otra solicitud ya eliminó la propiedad, **cuando** la persona confirma su eliminación desde el detalle y el endpoint responde `404 Not Found`, **entonces** se muestra el error correspondiente en el detalle y se redirige al listado cuando la persona cierra el mensaje.

### Casos límite

- Una segunda solicitud para una propiedad ya eliminada responde `404 Not Found` y no produce cambios ni efectos secundarios.
- Si dos solicitudes de eliminación del mismo identificador se procesan concurrentemente, solo una elimina la propiedad y responde `204 No Content`; la otra responde `404 Not Found`.
- Si la propiedad tiene un `imageUrl`, solo se elimina la imagen si es un recurso gestionado exclusivamente por esa propiedad; no se deben eliminar recursos externos, compartidos o ajenos.
- Una respuesta de error del servidor o una pérdida de conexión no debe generar una confirmación de éxito. La interfaz mantiene la pantalla actual y comunica el error; si el resultado remoto es incierto, una consulta posterior debe reflejar el estado real.
- Mientras una solicitud de eliminación está en curso, la interfaz no permite iniciar otra solicitud para la misma acción.
- Si la eliminación iniciada desde el listado recibe `404 Not Found` porque otra solicitud ya eliminó la propiedad, la interfaz muestra el error correspondiente y refresca el listado.
- Si la eliminación iniciada desde el detalle recibe `404 Not Found` porque otra solicitud ya eliminó la propiedad, la interfaz muestra el error correspondiente en el detalle y espera a que la persona lo cierre antes de redirigir al listado.
- Después de eliminar una propiedad, consultar su detalle responde `404 Not Found`.

## Requisitos

### Requisitos funcionales

- **RF-001**: El backend debe permitir eliminar físicamente una propiedad mediante `DELETE /api/properties/{id}`, siguiendo la arquitectura de vertical slices y las convenciones existentes.
- **RF-002**: Cuando la eliminación se completa, el endpoint debe responder `204 No Content` y no incluir contenido en el cuerpo.
- **RF-003**: Si no existe una propiedad con el identificador solicitado, el endpoint debe responder `404 Not Found` sin modificar el catálogo ni producir efectos secundarios.
- **RF-004**: Si el identificador no tiene un formato válido, el endpoint debe responder `400 Bad Request`.
- **RF-005**: Después de una eliminación exitosa, la propiedad no debe aparecer en consultas posteriores del listado ni del detalle por identificador.
- **RF-006**: Eliminar una propiedad no debe modificar ni eliminar otras propiedades del catálogo.
- **RF-007**: El endpoint debe ser público y no requerir autenticación, de forma coherente con los endpoints existentes.
- **RF-008**: La eliminación física debe incluir los datos asociados a la propiedad y la imagen que la representa cuando sea un recurso gestionado exclusivamente por esa propiedad; no debe afectar recursos externos, compartidos o ajenos.
- **RF-009**: La interfaz debe ofrecer una acción para eliminar desde el listado y desde el detalle de la propiedad.
- **RF-010**: Antes de enviar la eliminación, la interfaz debe solicitar confirmación explícita. Cancelar debe dejar la propiedad disponible y no enviar ninguna solicitud.
- **RF-011**: La interfaz debe invocar el endpoint mediante el cliente tipado Refit existente.
- **RF-012**: Tras el éxito desde el listado, la propiedad debe retirarse de la vista actual y mostrarse una confirmación. Tras el éxito desde el detalle, la interfaz debe navegar al listado y mostrar una confirmación.
- **RF-013**: La interfaz debe evitar que se envíen solicitudes duplicadas mientras una eliminación está en curso y no debe permitir seguir operando sobre una propiedad eliminada después de confirmar el éxito.
- **RF-014**: Si ocurre un error del servidor distinto de `404 Not Found` o se pierde la conexión, la interfaz debe permanecer en la pantalla actual, mostrar un mensaje comprensible y conservar un estado consistente sin presentar un éxito falso.
- **RF-015**: La solución debe reutilizar los componentes, estilos, servicios HTTP, modelos, sistema de diseño y patrones de manejo de errores existentes en la aplicación frontend.
- **RF-016**: Si la eliminación devuelve `404 Not Found` porque otra solicitud ya eliminó la propiedad, la interfaz debe mostrar el error correspondiente. Si la acción se inició desde el detalle, debe mantener el mensaje en esa pantalla hasta que la persona lo cierre y luego redirigir al listado; si se inició desde el listado, debe refrescarlo para retirar la propiedad.
- **RF-017**: Todas las solicitudes de confirmación de la aplicación deben utilizar un único control reutilizable común. Las confirmaciones de eliminación desde el listado y el detalle deben usarlo.
- **RF-018**: El control común debe presentar el mensaje específico de la acción y permitir confirmar o cancelar. Confirmar continúa la acción solicitada; cancelar no la ejecuta ni produce efectos secundarios.

## Entidades clave

- **Propiedad**: Inmueble del catálogo, identificado de forma única y consultable desde el listado y el detalle.
- **Imagen asociada**: Imagen que representa una propiedad y que se elimina junto con ella cuando es un recurso gestionado exclusivamente por esa propiedad.
- **Resultado de eliminación**: Resultado observable de la operación: éxito sin contenido, propiedad inexistente, identificador inválido o error que la interfaz comunica a la persona usuaria.
- **Control común de confirmación**: Interfaz reutilizable de la aplicación que presenta el contexto de una acción y permite confirmarla o cancelarla.

## Fuera de alcance

- Eliminación lógica, recuperación o restauración de propiedades.
- Eliminación masiva de varias propiedades.
- Cambios en la autenticación o autorización de otros endpoints.
- Eliminación de imágenes u otros recursos que no pertenezcan a la propiedad eliminada.
- Modificación del diálogo de reconexión, que no solicita confirmación de acciones.
- Cambios generales en el diseño visual o en el catálogo que no sean necesarios para este flujo.

## Criterios de éxito

### Resultados medibles

- **CE-001**: En el 100 % de las eliminaciones exitosas verificadas, la propiedad deja de aparecer tanto en el listado como en el detalle, y las demás propiedades permanecen sin cambios.
- **CE-002**: En el 100 % de las solicitudes verificadas, una propiedad inexistente o ya eliminada produce `404 Not Found`, y un identificador inválido produce `400 Bad Request`.
- **CE-003**: En el 100 % de los casos de cancelación, no se envía una solicitud de eliminación y la propiedad permanece disponible.
- **CE-004**: En el 100 % de las eliminaciones confirmadas desde la interfaz, se informa el resultado; los éxitos retiran la propiedad de la vista y los errores muestran un mensaje comprensible sin ocultar la pantalla actual.
- **CE-005**: Ante clics repetidos durante una solicitud en curso, se realiza como máximo una solicitud de eliminación para esa acción.
- **CE-006**: En todos los casos verificados de una propiedad con imagen gestionada exclusivamente por ella, la imagen se elimina junto con la propiedad y no se afectan recursos externos, compartidos o de otras propiedades.
- **CE-007**: En el 100 % de las eliminaciones que responden `404 Not Found` por una propiedad ya eliminada, se muestra el error correspondiente; desde el detalle el mensaje permanece hasta que la persona lo cierra y después se redirige al listado, mientras que desde el listado se refresca la vista.
- **CE-008**: Las confirmaciones de eliminación desde el listado y el detalle usan el mismo control reutilizable de la aplicación; confirmar ejecuta la solicitud y cancelar no la envía.

## Suposiciones

- El identificador de propiedad corresponde al formato UUID utilizado por el catálogo.
- Los endpoints existentes de listado y detalle reflejan las eliminaciones completadas y devuelven `404 Not Found` para el detalle de una propiedad eliminada.
- La imagen indicada por `imageUrl` se elimina solo cuando es un recurso gestionado exclusivamente por esa propiedad; recursos externos o compartidos se conservan.
- El frontend conserva los patrones existentes para mensajes de éxito y error y para la navegación entre listado y detalle.
