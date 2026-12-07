# Plan de implementación: eliminación de propiedades

**Rama**: `feat/017-delete-property` | **Fecha**: 2026-12-07 | **Especificación**: `specs/017-delete-property/spec.md`

**Entrada**: Especificación funcional aprobada de eliminación de propiedades.

## Resumen

Añadir la eliminación física de una propiedad por identificador mediante `DELETE /api/properties/{id}` y exponer la acción confirmada desde las vistas de listado y detalle de `RealtorWeb`. Ambas vistas utilizarán un único control reutilizable de confirmación, disponible para el resto de la aplicación. El backend seguirá el patrón de vertical slices, EF Core y ProblemDetails; el frontend reutilizará el cliente Refit `IPropertiesApi`, los estados y estilos existentes.

La operación responderá `204 No Content` cuando se elimine la fila, `404 Not Found` si no existe o ya fue eliminada y `400 Bad Request` si el identificador no cumple el formato UUID canónico. La imagen solo se borrará cuando sea un archivo local administrado por la aplicación y se compruebe que ninguna otra propiedad lo referencia. Los recursos externos o compartidos se conservarán.

## Contexto técnico

**Lenguaje y versión**: C# con .NET 11 (`net11.0`; SDK fijado por `global.json`).

**Dependencias principales**: ASP.NET Core Minimal APIs; arquitectura de vertical slices con `ISlice`, handlers y FluentValidation; EF Core/Npgsql; Blazor Web App con Razor Components; Refit con `IHttpClientFactory`; CSS propio centralizado en `wwwroot/app.css`.

**Almacenamiento**: PostgreSQL mediante EF Core. Las imágenes propias creadas por la aplicación se publican bajo `wwwroot/assets/properties`; `ImageUrl` también puede referirse a recursos externos.

**Pruebas**: xUnit en `app/backend/tests/RealtorApiTests` y `app/frontend/test/RealtorWeb`. La constitución limita las pruebas automatizadas a pruebas unitarias, salvo justificación expresa. La guía incluye además verificaciones manuales HTTP y de interfaz.

**Plataforma objetivo**: API ASP.NET Core y aplicación Blazor Web App interactiva en servidor, consumida desde navegadores.

**Tipo de proyecto**: Aplicación web existente con frontend y backend dentro de una solución compartida.

**Objetivos de comportamiento**: Como máximo una solicitud por acción confirmada mientras está pendiente; ante dos eliminaciones concurrentes del mismo UUID, una debe completar con `204` y la otra observar `404`.

**Restricciones**:
- El endpoint debe seguir siendo público, sin autenticación, en coherencia con las operaciones de propiedades existentes.
- La eliminación es física; no se agrega restauración ni eliminación masiva.
- El identificador se validará como UUID canónico y un formato inválido debe producir `400`, no un `404` causado por una restricción de ruta.
- No borrar URLs externas ni archivos locales referenciados por más de una propiedad.
- Todas las confirmaciones de acciones deben utilizar el control común reutilizable; el diálogo de reconexión existente no es un diálogo de confirmación y queda fuera de este cambio.
- Reutilizar errores ProblemDetails, cliente Refit, navegación, componentes y sistema CSS existentes.
- La transacción de base de datos no puede abarcar atómicamente el sistema de archivos. Se documenta el tratamiento de ese fallo en `research.md`.

**Alcance**: Un nuevo slice backend de eliminación, un control común reutilizable de confirmación y los cambios asociados al cliente API y a los flujos de listado/detalle en `app/frontend/src/RealtorWeb`. No se requieren cambios de esquema de base de datos.

## Verificación de constitución

### Antes de la fase 0

- **Principio I — Solución única y compartida**: APROBADO. Se extiende la solución Realtor existente.
- **Principio II — Spec-Driven Development**: APROBADO. La especificación `specs/017-delete-property/spec.md` está aprobada y sus aclaraciones materiales están resueltas.
- **Principio III — Arquitectura canónica**: APROBADO. Se conserva Minimal API, vertical slice y Blazor Razor Components; no se introducen controllers ni soluciones paralelas.
- **Principio IV — Stack tecnológico obligatorio**: APROBADO. Se utilizan .NET 11, EF Core/Npgsql, Refit y CSS propio.
- **Principio V — Calidad de dominio y contratos**: APROBADO. Se separa la decisión del handler del mapeo HTTP, se conservan ProblemDetails y logging estructurado, y se respetan las pruebas unitarias.
- **Principio VI — Idioma y documentación**: APROBADO. Los artefactos generados están en español.
- **Principio VII — Gobernanza y divergencias**: APROBADO. No se propone modificar scripts upstream ni reglas de gobernanza.
- **Principio IX — Calidad y verificabilidad**: APROBADO. La especificación aprobada define resultados y casos límite verificables.

### Después de la fase 1

- **Revalidación**: APROBADO. El modelo y los contratos representan la eliminación física, los códigos HTTP, la propiedad de imágenes y los estados UI descritos en la spec. Las decisiones técnicas no amplían el alcance funcional.

## Estructura del proyecto

### Documentación de esta iniciativa

```text
specs/017-delete-property/
├── spec.md
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
└── contracts/
    └── property-delete.contract.yaml
```

`tasks.md` se generará en la fase posterior `/speckit.tasks`; no forma parte de este plan.

### Código fuente previsto (sin implementar en esta fase)

```text
app/
├── backend/
│   ├── src/RealtorApi/
│   │   ├── Features/Properties/DeleteProperty/
│   │   ├── Features/Properties/CreateProperty/CreatePropertyImageStorage.cs
│   │   └── Infrastructure/Persistence/AppDbContext.cs
│   └── tests/RealtorApiTests/
└── frontend/
    ├── src/RealtorWeb/
    │   ├── Features/Properties/List/
    │   ├── Features/Properties/Detail/
    │   ├── Components/Shared/ConfirmationDialog.razor
    │   ├── Services/Api/Properties/IPropertiesApi.cs
    │   └── wwwroot/app.css
    └── test/RealtorWeb/
```

**Decisión de estructura**: El endpoint se organizará como un caso de uso independiente en `Features/Properties/DeleteProperty`, siguiendo los slices existentes (`GetPropertyById`, `UpdateProperty`). El control común de confirmación vivirá en `Components/Shared/ConfirmationDialog.razor` y se usará desde listado y detalle; no se duplicará la lógica visual en cada vista. La UI conservará el cliente Refit único; no se crea un proyecto ni un servicio global nuevo.

## Complejidad y excepciones

No se identifican violaciones de constitución ni se requieren proyectos, frameworks, tablas o migraciones adicionales.
