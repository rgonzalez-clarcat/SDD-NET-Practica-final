# Investigación técnica: eliminación de propiedades

## Decisión 1: Validar el identificador como UUID en el slice

- **Decisión**: Mantener la ruta sin una restricción `:guid` y recibir el identificador como texto, validándolo con FluentValidation siguiendo el patrón de `GetPropertyById`. Un texto que no cumpla el formato UUID canónico se responde con `400 Bad Request` y detalles de validación.
- **Justificación**: Una restricción de ruta convertiría potencialmente un formato inválido en un fallo de coincidencia de ruta (`404`), contrario al requisito. El proyecto ya implementa la conversión y validación separadas para la consulta por ID.
- **Alternativas consideradas**:
  - Usar `{id:guid}` y enlazarlo directamente como `Guid`: descartado porque no garantiza el `400` especificado para entradas mal formadas.
  - Analizar el ID dentro del endpoint sin un validador: descartado porque duplicaría el patrón de validación y errores existente.

## Decisión 2: Usar un borrado atómico por clave y traducir filas afectadas a resultado

- **Decisión**: En el handler, ejecutar una operación EF Core de borrado por ID que informe el número de filas afectadas. Una fila afectada representa el ganador (`204`); cero filas representa ausencia o eliminación previa (`404`). No convertir errores de conexión u otros errores de persistencia en `404`.
- **Justificación**: La decisión del resultado se basa en el propio borrado en la base de datos, no solo en una lectura previa vulnerable a carreras. En dos operaciones concurrentes sobre el mismo ID, el borrado atómico permite que solo una observe la fila.
- **Alternativas consideradas**:
  - Leer la entidad y devolver éxito después de `SaveChangesAsync` sin manejar el resultado concurrente: descartado porque una lectura inicial compartida no resuelve la carrera.
  - Usar una eliminación seguida de un segundo chequeo para decidir `404`: descartado porque añade consultas y amplía la ventana de carrera.
  - Capturar específicamente una excepción de concurrencia del borrado rastreado: opción viable, pero se prefiere el conteo explícito de filas afectadas para expresar directamente el resultado de cada solicitud.
- **Referencia**: [Microsoft Learn — Manejo de conflictos de concurrencia en EF Core](https://learn.microsoft.com/en-us/ef/core/saving/concurrency).

## Decisión 3: Eliminar solo archivos propios y exclusivamente referenciados

- **Decisión**: Considerar candidato a limpieza únicamente un `ImageUrl` local que corresponda a un único archivo dentro de `wwwroot/assets/properties`, con la ruta resuelta confinada a ese directorio. Antes del borrado de la propiedad, comprobar que el URL solo está referenciado por esa propiedad. Tras confirmar que la fila de propiedad se eliminó, borrar el archivo candidato. No intentar eliminar URLs absolutas, rutas fuera del directorio administrado ni recursos con más de una referencia.
- **Justificación**: `CreatePropertyImageStorage` guarda las imágenes subidas en `wwwroot/assets/properties` con nombre aleatorio, mientras que la entidad permite `ImageUrl` externo. La comprobación de referencias conserva los recursos compartidos. El confinamiento de la ruta evita tratar entradas arbitrarias como rutas de archivos locales.
- **Alternativas consideradas**:
  - Borrar cualquier valor de `ImageUrl` como archivo local: descartado porque puede ser URL externa o recurso ajeno.
  - Borrar el recurso incluso si otras propiedades lo referencian: descartado explícitamente por la spec.
  - Borrar el archivo antes de eliminar la fila: descartado porque un fallo posterior de base de datos dejaría una propiedad existente sin su imagen.
- **Manejo del fallo de archivo**: La transacción de EF Core cubre cambios en base de datos, pero no puede abarcar atómicamente el sistema de archivos. Si la fila se eliminó y la limpieza exclusiva del archivo falla, registrar el error estructuradamente y devolver `500` sin afirmar éxito; la propiedad ya no existirá y una consulta posterior reflejará el estado remoto real. No se elimina una imagen compartida o externa ni se recupera mediante un mecanismo fuera del alcance.
- **Referencia**: [Microsoft Learn — Transacciones en EF Core](https://learn.microsoft.com/en-us/ef/core/saving/transactions).

## Decisión 4: Integrar la llamada mediante el cliente tipado Refit

- **Decisión**: Añadir al `IPropertiesApi` una operación `DELETE /api/properties/{id}` sin contenido de respuesta y llamarla desde los componentes de propiedades existentes. Tratar `ApiException` con `404` de forma diferenciada; los demás errores HTTP y de red producen feedback sin éxito falso.
- **Justificación**: La interfaz ya centraliza las operaciones de listado, detalle, alta y actualización mediante Refit e `IHttpClientFactory`. Mantener esta integración evita clientes HTTP ad hoc en componentes Razor.
- **Alternativas consideradas**:
  - Crear un cliente HTTP o servicio de eliminación independiente: descartado por duplicar el cliente ya registrado.
  - Implementar la petición directamente en el componente: descartado por contradecir la arquitectura frontend existente.
- **Referencia**: [Repositorio oficial de Refit](https://github.com/reactiveui/refit), más el patrón local existente en `IPropertiesApi`.

## Decisión 5: Centralizar confirmaciones en un control reutilizable

- **Decisión**: Implementar un único control reutilizable de confirmación en `Components/Shared/ConfirmationDialog.razor` y usarlo en todos los flujos de confirmación de la aplicación, incluidos listado y detalle de propiedades. El control presenta el mensaje y las acciones de confirmar/cancelar; cada vista conserva la responsabilidad de continuar o cancelar su propia operación. Bloquear la acción mientras la solicitud está en curso. En el listado, tras `204`, refrescar la página actual y mostrar éxito; ante `404`, mostrar el error y refrescar. En detalle, ante `204`, navegar al listado con `/?propertyDeleted=true` para que la vista de listado muestre la confirmación; ante `404`, presentar el error con una acción de cierre y navegar solo cuando se cierre. Para otros errores, conservar la pantalla actual y los datos visibles.
- **Justificación**: La spec define resultados distintos por origen de la acción y exige un único control común. La búsqueda en componentes de la aplicación encontró el diálogo de reconexión, pero no otros diálogos de confirmación; el diálogo de reconexión no se modificará porque no confirma acciones. La separación permite centralizar la presentación sin mover la lógica de eliminación a un componente UI compartido.
- **Alternativas consideradas**:
  - Crear un diálogo independiente en cada vista: descartado porque duplicaría presentación y comportamiento, contrario a la spec.
  - Reutilizar el diálogo de reconexión: descartado porque tiene un propósito y ciclo de vida diferentes.
  - Añadir un servicio global de notificaciones: descartado porque no existe en el frontend y excedería lo necesario para este flujo.
  - Navegar inmediatamente después del `404` del detalle: descartado porque impediría a la persona leer y cerrar el mensaje según la aclaración aprobada.
  - Usar la confirmación del navegador como único feedback posterior: descartado porque no cubre los estados de error ni la confirmación persistente tras navegar.

## Decisión 6: Mantener el control de confirmación accesible y configurable por acción

- **Decisión**: El control común recibirá el texto específico de la acción y expondrá acciones explícitas para confirmar y cancelar. Debe conservar semántica de diálogo, foco y navegación por teclado de acuerdo con las convenciones de accesibilidad del proyecto, sin añadir dependencias de interfaz.
- **Justificación**: El control se reutilizará en distintas áreas y acciones; los mensajes y resultados específicos pertenecen a cada flujo, mientras que la presentación y la interacción de confirmación se mantienen comunes.
- **Alternativas consideradas**:
  - Incluir en el control reglas de negocio o llamadas a API: descartado porque acoplaría una pieza de presentación a operaciones concretas.
  - Instalar una biblioteca de diálogos: descartado porque no es necesaria para cumplir el requisito y el proyecto usa componentes Razor y CSS propio.

## Resultado de investigación

No quedan decisiones funcionales pendientes. Las decisiones técnicas quedan sujetas a los patrones reales del repositorio y no cambian los requisitos aprobados.
