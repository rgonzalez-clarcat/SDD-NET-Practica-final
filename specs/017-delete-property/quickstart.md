# Guía de validación: eliminación de propiedades

## Objetivo

Validar el contrato público de eliminación y los flujos desde listado y detalle, incluyendo errores, concurrencia, confirmación y tratamiento de imágenes.

## Prerrequisitos

- SDK indicado por `global.json`.
- Base de datos PostgreSQL disponible y configuración local del backend válida.
- Una propiedad de prueba existente con UUID canónico; registrar su UUID como `$propertyId`.
- Para verificar imágenes, disponer de propiedades de prueba con imagen local exclusiva, imagen local compartida y URL externa.
- El diálogo de reconexión de la aplicación no forma parte de estos casos porque no solicita confirmar una acción.

## Preparación

Desde la raíz del repositorio, ejecutar backend y frontend en terminales separadas:

```powershell
dotnet run --project app/backend/src/RealtorApi/RealtorApi.csproj
dotnet run --project app/frontend/src/RealtorWeb/RealtorWeb.csproj
```

Los perfiles HTTP del repositorio usan `http://localhost:5023` para la API y `http://localhost:5025` para la aplicación web.

## Validación automatizada unitaria

Ejecutar los proyectos de pruebas existentes:

```powershell
dotnet test app/backend/tests/RealtorApiTests/RealtorApiTests.csproj
dotnet test app/frontend/test/RealtorWeb/RealtorWebTests.csproj
```

Resultado esperado: las pruebas unitarias completan sin fallos. La cobertura de casos de esta feature se detallará en `tasks.md`; esta guía no afirma que las pruebas ya hayan sido ejecutadas.

## Escenario 1: eliminación correcta y respuesta vacía

Con una propiedad existente:

```powershell
$api = "http://localhost:5023"
$propertyId = "<UUID-canónico-existente>"
$response = Invoke-WebRequest -Method Delete -Uri "$api/api/properties/$propertyId"
$response.StatusCode
$response.RawContentLength
```

Resultado esperado: estado `204` y contenido vacío. Consultar después `GET /api/properties/{id}` debe producir `404`; actualizar el listado no debe mostrar esa propiedad y las demás propiedades deben permanecer.

## Escenario 2: formato inválido y propiedad inexistente

```powershell
try {
    Invoke-WebRequest -Method Delete -Uri "$api/api/properties/no-es-uuid"
} catch {
    [int]$_.Exception.Response.StatusCode
}

$missingId = "00000000-0000-4000-8000-000000000001"
try {
    Invoke-WebRequest -Method Delete -Uri "$api/api/properties/$missingId"
} catch {
    [int]$_.Exception.Response.StatusCode
}
```

Resultado esperado: `400` para el texto mal formado y `404` para el UUID válido inexistente. No se altera el catálogo.

## Escenario 3: repetición y concurrencia del mismo UUID

Para repetición secuencial, eliminar una propiedad una vez y repetir la misma petición: se esperan `204` y después `404`.

Para concurrencia, preparar una propiedad nueva de prueba y lanzar dos peticiones simultáneas desde PowerShell:

```powershell
$uri = "$api/api/properties/<UUID-canónico-de-prueba>"
$jobs = 1..2 | ForEach-Object {
    Start-Job -ArgumentList $uri -ScriptBlock {
        param($target)
        try {
            $response = Invoke-WebRequest -Method Delete -Uri $target
            [int]$response.StatusCode
        } catch {
            if ($_.Exception.Response) {
                [int]$_.Exception.Response.StatusCode
            } else {
                throw
            }
        }
    }
}
Wait-Job $jobs | Out-Null
$statuses = Receive-Job $jobs
Remove-Job $jobs
$statuses | Sort-Object
```

Resultado esperado: códigos `204` y `404`; no hay dos borrados exitosos ni efectos sobre otras propiedades.

## Escenario 4: confirmación y cancelación desde el listado

1. Abrir `http://localhost:5025/` y localizar una propiedad de prueba.
2. Activar Eliminar y observar el control común de confirmación usado por la aplicación.
3. Cancelar; revisar en las herramientas de red que no se envió `DELETE` y comprobar que la tarjeta continúa disponible.
4. Repetir y confirmar.

Resultado esperado: el control presenta el mensaje específico de eliminación y las acciones de confirmar/cancelar; cancelar no envía la solicitud. No se puede iniciar una segunda solicitud durante el envío; tras `204` la tarjeta desaparece y se muestra confirmación.

## Escenario 5: errores desde el listado

1. Mantener el listado abierto y hacer que otra sesión elimine la propiedad antes de confirmar la acción pendiente.
2. Confirmar la eliminación desde el listado.

Resultado esperado: el `404` se comunica y el listado se refresca para quitar la propiedad obsoleta. Para errores HTTP distintos de `404` o pérdida de conexión, la vista actual permanece y no aparece una confirmación de éxito.

## Escenario 6: éxito y `404` desde detalle

1. Abrir el detalle de una propiedad de prueba.
2. Activar Eliminar y cancelar; comprobar que no se solicita el endpoint y se conserva el detalle.
3. Repetir y confirmar para una propiedad disponible.

Resultado esperado: tras `204`, se navega al listado y se ve una confirmación de éxito.

Para el `404`, eliminar la propiedad desde otra sesión antes de confirmar en el detalle. Resultado esperado: el error se mantiene visible en el detalle; solo al cerrarlo se navega al listado. Un error distinto o de red mantiene la vista actual.

Comprobar que el detalle utiliza el mismo control de confirmación reutilizable que el listado; no debe presentar una implementación visual distinta.

## Escenario 7: imágenes propias, compartidas y externas

Eliminar propiedades preparadas para cada caso y verificar los archivos/URLs:

- Imagen local exclusiva bajo `/assets/properties/`: se elimina junto con la propiedad.
- Imagen compartida por varias propiedades: se conserva.
- URL externa o recurso ajeno al directorio administrado: se conserva.

## Referencias

- Contrato: [`contracts/property-delete.contract.yaml`](contracts/property-delete.contract.yaml)
- Modelo y transiciones: [`data-model.md`](data-model.md)
- Decisiones técnicas: [`research.md`](research.md)
- Requisitos y criterios de aceptación: [`spec.md`](spec.md)

## Evidencia de validación

Validación realizada el 2026-12-07T15:10:45+01:00:

- Compilación correcta de `RealtorApi.csproj` y `RealtorWeb.csproj`.
- Suite backend: 45 pruebas superadas, 0 fallidas.
- Suite frontend: 1 prueba superada, 0 fallidas.
- OpenAPI v1 regenerado y declarado válido por Redocly; el documento publicado contiene `DELETE /api/properties/{id}` con respuestas `204`, `400`, `404` y `500`.
- Validación HTTP manual con backend y frontend iniciados:
  - identificador inválido: `400`;
  - UUID válido inexistente: `404`;
  - detalle de una propiedad eliminada: `404`;
  - frontend disponible: `200`.
- Durante la ejecución manual, el flujo de interfaz registró una eliminación real completada con `204` y la actualización posterior del listado.
- Revalidación posterior a la corrección del botón: el botón `Eliminar` de una tarjeta abre el control modal de confirmación y el listado sigue interactivo; el control se presentó como un overlay fijo y los botones tienen manejo explícito del evento.
- La regeneración mediante `generate-openapi-v1.ps1` completó la compilación y Redocly, pero terminó con un fallo posterior de `Set-StrictMode` al recuperar una variable del paso NSwag; no impidió la generación ni la publicación del contrato v1.
