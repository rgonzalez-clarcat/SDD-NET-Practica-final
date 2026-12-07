# Modelo de datos y estados: eliminación de propiedades

## Propósito

Describir las entidades existentes y los estados observables que intervienen en el borrado físico de una propiedad. La iniciativa no introduce tablas ni entidades persistentes nuevas.

## Entidades

### Propiedad

Registro persistente del catálogo, representado actualmente por `RealtorApi.Domain.Properties.Property`.

**Atributos relevantes para la eliminación**:

- `Id` (`Guid`): clave única que identifica la propiedad.
- `ImageUrl` (`string?`): URL de imagen local, externa o potencialmente compartida.

**Relaciones**:

- No hay una relación de imagen normalizada en el modelo actual. La asociación con la imagen se expresa mediante `ImageUrl`.

**Reglas**:

- El borrado elimina físicamente la fila identificada.
- Un ID mal formado no identifica una propiedad y produce `400`; un UUID válido sin fila produce `404`.
- Las demás propiedades no se modifican.
- Una solicitud concurrente que pierde la carrera por el mismo ID observa que ya no hay fila y produce `404`.

### Recurso de imagen asociado

Recurso representado por `ImageUrl`; no es una entidad nueva ni necesariamente un archivo gestionado por el backend.

**Clasificación**:

- **Propio y exclusivo**: URL local de `wwwroot/assets/properties`, resuelta dentro de ese directorio y referenciada solo por la propiedad que se elimina. Se puede borrar después de confirmar el borrado de la fila.
- **Compartido**: URL referenciada por más de una propiedad. Se conserva.
- **Externo o ajeno**: URL externa o ruta fuera del directorio administrado. Se conserva.
- **Nulo**: no hay recurso que limpiar.

**Reglas**:

- No inferir propiedad exclusiva solo porque el URL parezca local.
- Si no se puede demostrar que el recurso es propio y exclusivo, conservarlo.
- Un fallo de sistema de archivos posterior al borrado de la fila no revierte la base de datos; se registra y se comunica como error del servidor, sin emitir confirmación de éxito.

### Resultado de eliminación

Resultado de una petición que el backend expone mediante el estado HTTP:

| Resultado | Condición | Respuesta |
|---|---|---|
| Eliminada | Una fila afectada y limpieza completada o no aplicable | `204 No Content`, sin cuerpo |
| No encontrada | UUID válido, pero ninguna fila eliminada | `404 Not Found` con ProblemDetails |
| Identificador inválido | No es UUID canónico | `400 Bad Request` con ValidationProblemDetails |
| Error del servidor | Persistencia o limpieza de recurso propio fallida | `500 Internal Server Error` con ProblemDetails |

Una petición con resultado de red incierto no se interpreta como éxito. Una consulta posterior al listado o detalle establece el estado real.

El mismo control reutilizable presenta la confirmación tanto desde listado como desde detalle. No contiene lógica de eliminación; las vistas determinan el resultado de confirmar o cancelar.

## Estados de interacción del frontend

| Estado | Comportamiento |
|---|---|
| Disponible | Acción de eliminar disponible y propiedad visible |
| Confirmación pendiente | El control común muestra el mensaje específico de la acción; cancelar vuelve a Disponible sin enviar la solicitud |
| Eliminación en curso | Acción deshabilitada para impedir peticiones duplicadas |
| Éxito desde listado | Actualizar la vista actual y mostrar confirmación |
| Éxito desde detalle | Navegar al listado y mostrar confirmación |
| `404` desde listado | Mostrar el error correspondiente y actualizar el listado |
| `404` desde detalle | Mantener el error en detalle hasta que se cierre; luego navegar al listado |
| Otro error o pérdida de conexión | Mantener la pantalla actual, informar el error y no mostrar éxito |

## Transiciones

```text
Disponible
  └─ activar Eliminar → Confirmación pendiente
       ├─ cancelar → Disponible (sin petición)
       └─ confirmar → Eliminación en curso
            ├─ 204 desde listado → actualizar listado + confirmación
            ├─ 204 desde detalle → navegar al listado + confirmación
            ├─ 404 desde listado → error + actualizar listado
            ├─ 404 desde detalle → error visible → cerrar → navegar al listado
            └─ otro error/red → error visible en la vista actual
```

## Fuera del modelo

No se agregan eliminación lógica, recuperación, borrado masivo, entidad de imagen, cola de limpieza, migración ni servicio global de notificaciones.
