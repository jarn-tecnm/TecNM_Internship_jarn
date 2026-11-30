# Lecturas REST para la interfaz

Contratos propuestos para cubrir dependencias de [Frontend](../../../TecNM_Research_Frontend_v1/Docs/Specs/README.md). Se entregan con su módulo. Usar el prefijo `/api/v1`, la [paginación común](00-General.md#contrato-http-común) y las reglas de acceso por recurso de cada contrato.

## Perfil propio

GET `/profiles/me` requiere sesión local válida. Responde 200 con `{researcherId, studentId}`, ambos anulables. Resolverlos mediante el ID de usuario de la sesión y devolver únicamente vínculos de perfil activos y no eliminados. El cliente usa cada ID para navegar al detalle del propio perfil. 401 sin sesión. El resultado no amplía el permiso para ver otros perfiles ni requiere extender el contrato de `/session/me`.

## Selectores

Reusar lecturas autorizadas de módulos, como GET `/calls/options`, GET `/document-types/options` y GET `/call-types/options` y los listados paginados de personas, proyectos y comités cuando su proyección y ámbito sean suficientes. Quitar de las opciones las filas no válidas para nuevas asociaciones. Si la elegibilidad depende del proyecto, convocatoria o envío, la API del módulo filtra por ese contexto y vuelve a validar al guardar. Para personas, una lectura de selección expone solo ID y nombre o identificador institucional necesario.

Para catálogos sin lectura existente, proponer GET `/reference-data/{catalog}/options`. Usar una lista fija de claves públicas de ruta y proyecciones tipadas, con estos grupos:

| Uso | Claves de catálogo previstas |
|---|---|
| Adscripción, formación y clasificación | `organizations`, `academic-programs`, `academic-fields`, `research-lines`, `degree-levels`, `academic-group-levels` |
| Proyecto y seguimiento | `currencies`, `researcher-roles`, `project-statuses`, `objective-statuses`, `milestone-statuses`, `activity-statuses` |
| Finanzas y productos | `budget-categories`, `funding-sources`, `output-types` |
| Comité, resolución y asignación de roles | `committee-roles`, `review-statuses`, `review-outcomes`, `academic-authorization-statuses`, `roles` |

Aceptar `pageNumber`, `pageSize` y `search`; responder 200 PageResponse de `{id, label, code}`, con `code` anulable si el catálogo carece de código. Orden por etiqueta e ID. El servidor asocia cada clave con catálogo y ámbito de lectura autorizado por su módulo. 404 para clave desconocida, 403 sin ámbito. Las opciones de roles corresponden solo a la gestión de asignaciones si se aprueba D02. Restringir los filtros públicos a opciones que provengan de datos publicados. La inicialización sigue [11](11-Inicializacion-catalogos.md).

## Bandejas

| Método y ruta | Acceso y selección | Respuesta |
|---|---|---|
| GET `/reviews/assigned` | Sesión con `reviews.write`. Solo revisiones de una membresía del usuario en el comité de su envío, conforme a [08](08-Comites-revisiones.md). Filtros `callId`, `statusId` y PageQuery. | 200 PageResponse de `{id, submissionId, projectId, referenceCode, title, versionNumber, submittedAt, reviewStatusId, processingStatus}`. |
| GET `/submissions/for-decision` | Rol `academic_authority` y permiso `academic.authorize`, con el ámbito que defina D02. Filtros `committeeId`, `processingStatus` y PageQuery. | 200 PageResponse de `{id, projectId, referenceCode, title, versionNumber, submittedAt, processingStatus, currentDecisionStatusId}`; último campo anulable. |

Ordenar por fecha de envío DESC e ID DESC. Aplicar ámbito antes de filtrar, contar o paginar. Obtener título y referencia de la proyección congelada del envío. El listado devuelve resúmenes; los detalles se consultan por las rutas de [07](07-Postulaciones-envios.md) y [08](08-Comites-revisiones.md). Una bandeja vacía devuelve 200 con `items: []`. Los filtros respetan el ámbito aunque incluyan un ID externo. Para la bandeja académica no filtrar por la existencia ni por el resultado del dictamen.

## Descarga del manifiesto

GET `/submissions/{submissionId}/documents/{id}/download`. `id` identifica una entrada del manifiesto del envío. Resolver la entrada bajo ese envío. Su `projectDocumentId` fija la versión de la relación con el proyecto. Obtener el `documentId` de esa relación histórica, aunque ya no sea la vigente. Autorizar al actor sobre el expediente y la entrada según [07](07-Postulaciones-envios.md) y [05](05-Documentos.md). Responder 200 binario con nombre seguro, 401 sin sesión y 404 si la entrada no pertenece al envío, no resulta accesible o falta su binario. Aplicar esta autorización también a solicitudes directas cuando el acceso al archivo proceda del manifiesto.

## Aceptación

- Dos usuarios con el mismo rol obtienen únicamente su perfil y las filas de su ámbito, incluidos los conteos. La consulta con IDs ajenos no revela nombres ni expedientes.
- Los selectores conservan paginación y devuelven valores seleccionables. La API rechaza una referencia enviada manualmente que ya no sea elegible.
- Un expediente autorizado llega a la bandeja de resolución sin requisito de dictamen previo. Una versión nueva del documento asociado al proyecto no cambia lo que descarga el enlace del manifiesto.
