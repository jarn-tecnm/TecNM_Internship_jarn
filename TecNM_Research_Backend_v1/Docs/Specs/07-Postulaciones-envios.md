# Postulaciones y envíos

Estado: especificación propuesta para implementación; reglas extraídas del SQL se identifican expresamente. No certifica una funcionalidad ejecutada.

## Alcance y datos

- `research.projects_applications`.
- `research.projects_applications_documents`.
- `reviews.projects_submissions`.
- `reviews.submissions_documents`.

Los campos exactos, nulabilidad, límites y referencias están en [90-Diccionario-esquema.md](90-Diccionario-esquema.md). Se aplican [00-General.md](00-General.md) y [01-Identidad-permisos.md](01-Identidad-permisos.md).

## Permisos

projects.submit más ser responsable vigente o administrador para postular/enviar; responsable/participantes autorizados consultan sus envíos. Comité solo sus asignaciones; autoridad académica consulta el envío requerido para decidir.

## Contratos de recursos

Todas las rutas se anteponen con `/api/v1`. Los nombres JSON son camelCase. Solo se implementan los métodos enumerados; la existencia de una tabla no autoriza un CRUD.

### `/projects/{projectId}/applications`

Persistencia: `research.projects_applications`.

| Método | Ruta | Entrada | Respuesta correcta |
|---|---|---|---|
| GET | `/projects/{projectId}/applications` | Consulta paginada y filtros por sus FK | 200 PageResponse de resumen |
| GET | `/projects/{projectId}/applications/{id}` | id y padre | 200 detalle |
| POST | `/projects/{projectId}/applications` | Create indicado abajo | 201 detalle y Location |
| PUT | `/projects/{projectId}/applications/{id}` | Update indicado abajo | 200 detalle |

Create: `callId`, `applicationNumber`, `requestedAmount`. Los identificadores de padre incluidos en la ruta se omiten del cuerpo. Campo NOT NULL sin DEFAULT en el diccionario = requerido; NULL = opcional; DEFAULT = puede omitirse al crear. Update usa los mismos campos editables, exige todos los requeridos y admite null solo en los opcionales; no mueve el padre. `notes` y `displayOrder` se admiten en recursos editables, salvo restricciones de historial.

Detalle interno: campos persistidos del recurso en camelCase, excepto secretos, rutas físicas, `storageKey` y snapshot crudo; incluye `id`, referencias, auditoría y estado. Resumen: `id`, nombre/título/descripción identificadora, FK y estado; excluye textos extensos, snapshot y notas. Las respuestas históricas conservan referencias a versiones originales.

### `/projects/{projectId}/submissions`

Persistencia: `reviews.projects_submissions`.

| Método | Ruta | Entrada | Respuesta correcta |
|---|---|---|---|
| GET | `/projects/{projectId}/submissions` | Consulta paginada y filtros por sus FK | 200 PageResponse de resumen |
| GET | `/projects/{projectId}/submissions/{id}` | id y padre | 200 detalle |
| POST | `/projects/{projectId}/submissions` | Create indicado abajo | 201 detalle y Location |

Create: `committeeId`, `applicationId`. Los identificadores de padre incluidos en la ruta se omiten del cuerpo. Campo NOT NULL sin DEFAULT en el diccionario = requerido; NULL = opcional; DEFAULT = puede omitirse al crear. Update usa los mismos campos editables, exige todos los requeridos y admite null solo en los opcionales; no mueve el padre. `notes` y `displayOrder` se admiten en recursos editables, salvo restricciones de historial.

Detalle interno: campos persistidos del recurso en camelCase, excepto secretos, rutas físicas, `storageKey` y snapshot crudo; incluye `id`, referencias, auditoría y estado. Resumen: `id`, nombre/título/descripción identificadora, FK y estado; excluye textos extensos, snapshot y notas. Las respuestas históricas conservan referencias a versiones originales.

### `/submissions/{submissionId}/documents`

Persistencia: `reviews.submissions_documents`.

| Método | Ruta | Entrada | Respuesta correcta |
|---|---|---|---|
| GET | `/submissions/{submissionId}/documents` | Consulta paginada y filtros por sus FK | 200 PageResponse de resumen |
| GET | `/submissions/{submissionId}/documents/{id}` | id y padre | 200 detalle |

Solo lectura por estas rutas; no hay contrato Create/Update genérico.

Detalle interno: campos persistidos del recurso en camelCase, excepto secretos, rutas físicas, `storageKey` y snapshot crudo; incluye `id`, referencias, auditoría y estado. Resumen: `id`, nombre/título/descripción identificadora, FK y estado; excluye textos extensos, snapshot y notas. Las respuestas históricas conservan referencias a versiones originales.

## Reglas de negocio

1. Postulación enlaza proyecto y convocatoria; envío representa una versión de propuesta a un comité. No confundir applicationId con submissionId.
2. SQL: applicationId opcional en envío, pero si se proporciona debe pertenecer al mismo proyecto. Envíos solo para isManagedInPlatform=true.
3. Propuesta: alta de postulación solo con convocatoria abierta; appliedAt se fija en servidor; no admitir cambio de proyecto ni cambio de convocatoria después del envío.
4. SQL: comité vigente a submittedAt y responsable vigente obligatorios. snapshot se captura en DB y manifiesto submissions_documents se genera por trigger en la misma transacción. No recibirlos del cliente ni duplicar inserciones desde API.
5. VersionNumber lo asigna servidor bajo bloqueo de proyecto usando el máximo histórico más uno; serializar propuesta, documentos y envío por ese proyecto.
6. SQL: processingStatus solo in_process, completed, withdrawn; cerrado no se reabre. Solo ese estado y auditoría de actualización pueden cambiar en un envío existente.
7. Nueva corrección de propuesta crea nuevo envío. No editar, eliminar o restaurar el contenido histórico.
8. Requisitos documentales activos/obligatorios se validan por workflowStage antes de concluir la etapa. El esquema no almacena evidencia de cumplimiento de requisitos narrativos; no inventar booleanos de cumplimiento.

## Acciones y respuestas

POST `/projects/{projectId}/submissions`: body `{committeeId, applicationId?}`; respuesta 201 `{id, projectId, committeeId, applicationId, versionNumber, submittedBy, submittedAt, processingStatus}` con Location. En detalle agregar decisión académica actual (o null), revisiones autorizadas y enlace al snapshot filtrado.

PATCH `/submissions/{id}/processing-status`: `{processingStatus}`; 204; solo administrador en ámbito del proyecto. El responsable puede retirar su envío mediante el valor withdrawn mientras esté in_process; completed se reserva a administración. Esta política es propuesta D02.

GET `/submissions/{id}/snapshot`: 200 proyección de datos congelados; filtrar rutas de almacenamiento, email y otros datos no autorizados. GET documentos del envío retorna referencias a versiones fijadas. La [descarga mediante el manifiesto](13-Lecturas-para-interfaz.md#descarga-del-manifiesto) aplica el ámbito del expediente. Asociación documental de postulación: `/applications/{applicationId}/documents`, contrato V. PUT applications deja de permitirse después de que la postulación esté fijada por un envío (409).

## Restricciones adicionales verificadas en índices

SQL: solo un envío in_process por proyecto no eliminado. Crear una nueva versión mientras exista uno en proceso devuelve 409; completar/retirar el anterior antes del siguiente. Existe unicidad de postulación activa por (project_id,call_id). La prueba de concurrencia debe esperar una creación y un conflicto si ambas peticiones intentan abrir un envío; no dos versiones simultáneas en proceso.

## Criterios de aceptación

| Caso | Acción | Resultado |
|---|---|---|
| 07-AC01 | Postular cuando ahora = closesAt | 409 |
| 07-AC02 | Enviar un antecedente externo | 409 |
| 07-AC03 | Usar postulación de otro proyecto | 409 |
| 07-AC04 | Enviar y luego sustituir documento actual | Manifiesto conserva la versión original |
| 07-AC05 | Cerrar y volver a in_process | 409 |
| 07-AC06 | Enviar dos versiones simultáneas | Números únicos y snapshots coherentes |

Para cada ruta anidada: un id de otro padre devuelve 404; usuario sin credenciales devuelve 401 en rutas privadas; actor autenticado sin permiso devuelve 403; entrada inválida devuelve 400; conflicto de integridad o transición devuelve 409. No debe existir escritura parcial después de un rechazo. Verificación manual por Swagger y consultas PostgreSQL; automatización pausada.
