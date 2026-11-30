# Consulta pública, auditoría, exportaciones y operación

## Alcance

Consulta y descarga de investigación, historial de cambios y condiciones de operación para Vue 3. Falta implementación de estos contratos; existen audit_logs, almacenamiento local y Swagger en Development. No se propone tabla reports ni gestión de catálogos.

## Endpoints propuestos

| Método | Ruta bajo /api/v1 | Entrada | Respuesta y permiso |
|---|---|---|---|
| GET | `/public/projects` | PageQuery sin includeDeleted; organizationId, researchLineId, year, search | 200 lista pública |
| GET | `/public/projects/{id}` | id | 200 detalle público o 404 |
| GET | `/public/outputs` | PageQuery; outputTypeId, researcherId, year | 200 productos publicables |
| GET | `/public/outputs/{id}` | id | 200 producto publicable o 404 |
| GET | `/public/projects/{projectId}/documents/{id}/download` | relación del proyecto | 200 binario autorizado o 404 |
| GET | `/audit-logs` | PageQuery; projectId, entitySchema, entityTable, entityId, actorUserId, from, to | 200, administrator |
| GET | `/projects/{id}/summary` | id | 200 resumen privado con permisos del proyecto |
| GET | `/exports/projects` | filtros equivalentes a listado privado; format=xlsx o pdf | 200 archivo, reports.export + ámbito de lectura |
| GET | `/health/live` | Sin cuerpo | 200 {status} |
| GET | `/health/ready` | Sin cuerpo | 200/503 según BD y almacenamiento, sin secretos |

Público: proyecto activo, visible y no eliminado; producto y documento también autorizados en relación al proyecto. D08 determina si además se exige autorización académica; sin esa decisión no publicar automáticamente expedientes por tener isVisible=true. No exponer borradores, snapshot, email, matrícula, auditoría, notas internas, finanzas ni dictámenes. No publicar descargas por simple id global de files.documents. La salida pública usa DTO específico con id, referenceCode, title, abstract, organizationName, startsOn, endsOn y autores/nombres permitidos; producto añade title, description, producedOn, doi, externalUrl y bibliographicCitation.

Resumen privado: projectId, estado actual, decisión actual por último envío identificado, responsable, totales de participantes/plan/productos y finanzas autorizadas. No equiparar estado del proyecto, estado de procesamiento, resultado de revisión y decisión académica.

Exportación aplica idénticos filtros de autorización y privacidad; no se habilita un acceso adicional al exportar. Lista de columnas: referencia, título, organización, fechas, modalidad, estado y responsable; finanzas solo en una exportación expresamente autorizada. Fijar límite propuesto 10,000 filas con 400 si se excede y pedir filtros. Escapar texto que empiece por =,+,-,@ en XLSX cuando no sea una celda numérica; no evaluar fórmulas de usuario.

## Auditoría

SQL access.audit_logs: actor_user_id nullable, action, entity_schema, entity_table, entity_id nullable, project_id nullable, occurred_at, request_id nullable, details JSONB. No endpoints POST/PUT/DELETE: solo la API agrega eventos. Registrar altas, modificaciones, bajas/restauraciones, envíos, dictámenes, decisiones, cambios de responsable y asociaciones documentales con actor real y correlación. Metadatos JSON mínimos, sin binarios, credenciales ni copia indiscriminada de perfiles. Propuesta: evento de mutación y cambios de negocio en misma transacción; un fallo no puede dejar una mutación sensible sin auditoría.

## Integración Vue y operación

Contratos camelCase estables, errores ProblemDetails, filtros y paginación del backend. Usar GET `/api/v1/session/me` para la navegación y acciones en Vue. La API aplica autorización por recurso. La publicación autenticada comparte origen HTTPS con la API según [Authentication](Authentication/README.md). La interfaz de consulta y auditoría se describe en [Frontend](../../../TecNM_Research_Frontend_v1/Docs/Specs/09-Consulta-reportes-auditoria.md). Credenciales/conexiones por configuración de entorno; no registrar claves. HTTPS y proxy configurables; no asumir Linux o IIS como requisito confirmado. Storage:Root fuera de wwwroot, volumen persistente; respaldo coordinado DB y archivos y comprobación de restauración.

Swagger solo Development; health no publica configuración. Ajustar límites de proxy, Kestrel y multipart para archivos válidos de 30 MiB. Registrar errores con requestId. Datos DEMO referencian archivos ficticios; descargar uno ausente da 404 comprensible, no 500.

## Aceptación manual

| Caso | Resultado |
|---|---|
| Abrir proyecto oculto por URL pública | 404 |
| Consultar expediente público | Sin email, notas, auditoría, snapshot o finanzas |
| Exportar como usuario sin reports.export | 403 |
| Filtro de proyecto ajeno en listado/exportación | No revela filas no autorizadas |
| Fallo de transacción | Sin evento falso de éxito ni escritura parcial |
| Reiniciar API con volumen persistente | Documentos previamente guardados siguen disponibles |
| BD no disponible | readiness 503 sin conexión/SQL en respuesta |
