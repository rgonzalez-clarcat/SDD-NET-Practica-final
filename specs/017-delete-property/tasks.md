# Tareas: eliminación de propiedades

**Entrada**: `specs/017-delete-property/`  
**Documentos de diseño**: `spec.md`, `plan.md`, `research.md`, `data-model.md`, `contracts/property-delete.contract.yaml` y `quickstart.md`

**Pruebas**: Se incluyen pruebas unitarias enfocadas en validación y clasificación segura de imágenes. No se agregan pruebas de integración; las verificaciones de extremo a extremo descritas en `quickstart.md` son manuales.

## Fase 1: Preparación

**Propósito**: Confirmar el entorno y los proyectos existentes antes de modificar la solución compartida.

- [X] T001 Confirmar SDK y proyectos existentes para .NET 11 revisando `global.json`, `app/backend/src/RealtorApi/RealtorApi.csproj`, `app/frontend/src/RealtorWeb/RealtorWeb.csproj`, `app/backend/tests/RealtorApiTests/RealtorApiTests.csproj` y `app/frontend/test/RealtorWeb/RealtorWebTests.csproj`

---

## Fase 2: Fundamentos compartidos

**Propósito**: Preparar los contratos y la presentación comunes que necesitan los flujos de listado y detalle.

- [X] T002 [P] Añadir a `IPropertiesApi` la operación Refit `DELETE /api/properties/{id}` sin contenido de respuesta en `app/frontend/src/RealtorWeb/Services/Api/Properties/IPropertiesApi.cs`
- [X] T003 [P] Crear el control accesible y reutilizable de confirmación con mensaje específico, confirmar y cancelar en `app/frontend/src/RealtorWeb/Components/Shared/ConfirmationDialog.razor` y sus estilos en `app/frontend/src/RealtorWeb/wwwroot/app.css`

**Punto de control**: Las historias de interfaz pueden consumir el método Refit y montar el mismo control común. No se requieren cambios de esquema ni migraciones.

---

## Fase 3: Historia de usuario 1 — Eliminar una propiedad existente (Prioridad: P1)

**Objetivo**: Implementar la eliminación física pública por identificador con respuestas HTTP correctas, concurrencia segura y limpieza únicamente de imágenes locales propias y exclusivas.

**Prueba independiente**: Con los escenarios de `specs/017-delete-property/quickstart.md`, comprobar `204` sin cuerpo, `400` para UUID inválido, `404` para UUID válido inexistente o ya eliminado, ausencia posterior de la propiedad y conservación del resto del catálogo. Confirmar también que solo se borra una imagen local exclusiva y que se conservan las compartidas, externas o ajenas.

### Pruebas unitarias enfocadas

- [X] T004 [P] [US1] Añadir pruebas unitarias para UUID canónico e inválido del validador de eliminación en `app/backend/tests/RealtorApiTests/Features/Properties/DeleteProperty/DeletePropertyValidatorTests.cs`
- [X] T005 [P] [US1] Añadir pruebas unitarias de clasificación y confinamiento de rutas de imágenes locales, compartidas, externas y ajenas en `app/backend/tests/RealtorApiTests/Features/Properties/DeleteProperty/DeletePropertyImageStorageTests.cs`

### Implementación

- [X] T006 [P] [US1] Crear el comando de eliminación y validar el UUID canónico con FluentValidation en `app/backend/src/RealtorApi/Features/Properties/DeleteProperty/DeletePropertyCommand.cs` y `app/backend/src/RealtorApi/Features/Properties/DeleteProperty/DeletePropertyValidator.cs`
- [X] T007 [P] [US1] Implementar la resolución segura de archivos bajo `wwwroot/assets/properties`, sin aceptar URLs externas ni rutas fuera del directorio administrado, en `app/backend/src/RealtorApi/Features/Properties/DeleteProperty/DeletePropertyImageStorage.cs`
- [X] T008 [US1] Implementar el handler con borrado atómico por identificador, resultado `404` cuando no se afecta ninguna fila, limpieza posterior solo de la imagen exclusiva y logging estructurado de fallos en `app/backend/src/RealtorApi/Features/Properties/DeleteProperty/DeletePropertyHandler.cs`
- [X] T009 [US1] Mapear `DELETE /api/properties/{id}` como slice Minimal API público, incluyendo `400` ValidationProblemDetails, `404` ProblemDetails, `204` vacío y registro del endpoint, en `app/backend/src/RealtorApi/Features/Properties/DeleteProperty/DeletePropertySlice.cs`

**Punto de control**: La API puede validarse por separado de las vistas; dos solicitudes concurrentes del mismo ID deben producir una eliminación exitosa y una respuesta `404`, sin modificar otras propiedades.

---

## Fase 4: Historia de usuario 2 — Eliminar desde el listado (Prioridad: P1)

**Objetivo**: Permitir iniciar y confirmar la eliminación desde cada tarjeta, con feedback en el listado, protección ante solicitudes duplicadas y tratamiento específico de `404`.

**Prueba independiente**: En `quickstart.md`, iniciar desde una tarjeta, cancelar y confirmar que no se envía `DELETE`; luego confirmar la eliminación y verificar que la tarjeta desaparece y se informa el éxito. Verificar también el error comprensible sin ocultar la vista ante otros fallos, bloqueo durante la solicitud y actualización del listado después de un `404`.

- [X] T010 [P] [US2] Añadir a cada tarjeta la acción Eliminar y sus parámetros de callback/estado en `app/frontend/src/RealtorWeb/Features/Properties/List/PropertyCard.razor`
- [X] T011 [P] [US2] Implementar en el listado la confirmación, llamada Refit, bloqueo de solicitudes duplicadas, feedback de éxito y manejo de errores; ante `404`, mostrar el error y recargar la página actual en `app/frontend/src/RealtorWeb/Features/Properties/List/PropertyList.razor.cs`
- [X] T012 [US2] Integrar las tarjetas, el control común de confirmación y los mensajes de resultado, incluida la confirmación recibida mediante `/?propertyDeleted=true`, en `app/frontend/src/RealtorWeb/Features/Properties/List/PropertyList.razor` y `app/frontend/src/RealtorWeb/Features/Properties/List/PropertyList.razor.cs`

**Punto de control**: El flujo desde listado se prueba sin navegar al detalle; cancelar no hace llamadas y un `404` refresca el listado después de presentar el error.

---

## Fase 5: Historia de usuario 3 — Eliminar desde el detalle (Prioridad: P2)

**Objetivo**: Ofrecer la eliminación confirmada desde el detalle, reutilizando el control común y preservando el comportamiento aprobado para éxito, errores y `404`.

**Prueba independiente**: En `quickstart.md`, comprobar que cancelar conserva el detalle y no envía solicitud; el éxito navega al listado con confirmación; los errores distintos de `404` mantienen la vista; y un `404` permanece visible en el detalle hasta que se cierra, momento en que se navega al listado.

- [X] T013 [US3] Implementar la acción y confirmación de eliminación, el bloqueo en curso, la llamada Refit, el feedback de éxito y la transición de error `404` al cerrar el mensaje en `app/frontend/src/RealtorWeb/Features/Properties/Detail/PropertyDetail.razor`, `app/frontend/src/RealtorWeb/Features/Properties/Detail/PropertyDetail.razor.cs` y `app/frontend/src/RealtorWeb/Features/Properties/Detail/PropertyDetailState.razor`

**Punto de control**: El detalle usa el mismo `ConfirmationDialog.razor` del listado; ante `404`, no navega hasta que la persona cierre el error.

---

## Fase 6: Pulido y validación transversal

**Propósito**: Mantener publicado el contrato OpenAPI y validar el comportamiento completo sin ampliar el alcance.

- [X] T014 Regenerar y validar OpenAPI v1 para el nuevo endpoint ejecutando `support/scripts/generate-openapi-v1.ps1` y versionando `app/backend/src/RealtorApi/wwwroot/openapi/v1.json`
- [X] T015 Ejecutar y corregir las pruebas unitarias existentes de backend y frontend en `app/backend/tests/RealtorApiTests/RealtorApiTests.csproj` y `app/frontend/test/RealtorWeb/RealtorWebTests.csproj`
- [X] T016 Ejecutar los escenarios manuales de API, listado, detalle, concurrencia y limpieza de imágenes descritos en `specs/017-delete-property/quickstart.md`, y registrar la evidencia de validación en ese archivo

---

## Dependencias y orden de ejecución

### Dependencias entre fases

- Preparación (Fase 1): sin dependencias.
- Fundamentos (Fase 2): depende de T001 y debe completarse antes de las historias.
- Historia 1 (Fase 3): depende de la preparación y los fundamentos; las pruebas unitarias T004 y T005 son independientes y preceden a sus implementaciones T006 y T007. T008 requiere T006 y T007; T009 requiere T008.
- Historia 2 (Fase 4): requiere T002, T003 y el endpoint de T009. T010 y T011 son independientes; T012 integra ambos cambios.
- Historia 3 (Fase 5): requiere T002, T003 y T009. Puede desarrollarse en paralelo con la Historia 2 una vez terminados esos requisitos; modifica los archivos de detalle y usa el control común.
- Pulido (Fase 6): T014 requiere T009; T015 y T016 requieren las historias que validan. Completar las validaciones antes de cerrar la iniciativa.

### Oportunidades de paralelismo

- En Fundamentos, T002 y T003 modifican archivos distintos.
- En Historia 1, T004 y T005 cubren unidades independientes; T006 y T007 implementan archivos distintos y no dependen entre sí una vez preparados sus tests.
- En Historia 2, T010 (tarjeta) y T011 (lógica del listado) pueden trabajarse en paralelo; T012 integra ambos.
- Las Historias 2 y 3 pueden trabajarse en paralelo tras completar T009 y los fundamentos: sus vistas y code-behind son distintos y ambas usan el contrato API y el control compartido.

## Estrategia de implementación

### MVP

Entregar primero la Historia 1: completar la eliminación por API y verificar independientemente los códigos de respuesta, la ausencia posterior de la propiedad, la conservación de las demás propiedades y la política segura de imágenes.

### Entrega incremental

1. Completar preparación y fundamentos compartidos.
2. Implementar y validar la Historia 1.
3. Implementar la Historia 2 y validar listado, cancelación, éxito, errores y `404`.
4. Implementar la Historia 3 y validar cancelación, éxito, errores y cierre diferido del `404`.
5. Regenerar OpenAPI, ejecutar los proyectos unitarios existentes y completar las comprobaciones manuales de `quickstart.md`.

## Notas de alcance

- No crear migraciones ni cambios de esquema de base de datos.
- No borrar URLs externas, archivos ajenos ni imágenes locales con referencias compartidas.
- No añadir pruebas de integración ni modificar el diálogo de reconexión.
- Mantener .NET 11, Minimal API por vertical slice, EF Core/Npgsql, Blazor, Refit y los estilos en `app.css`.
