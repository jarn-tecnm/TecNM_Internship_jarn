# Objetivos, hitos, actividades y evidencias

Estado: especificación propuesta para implementación; reglas extraídas del SQL se identifican expresamente. No certifica una funcionalidad ejecutada.

## Alcance y datos

- `research.objectives`.
- `research.milestones`.
- `research.activities`.
- `research.projects_status_history`.
- `research.objectives_status_history`.
- `research.objectives_status_history_documents`.
- `research.milestones_status_history`.
- `research.milestones_status_history_documents`.
- `research.activities_status_history`.
- `research.activities_status_history_documents`.

Los campos exactos, nulabilidad, límites y referencias están en [90-Diccionario-esquema.md](90-Diccionario-esquema.md). Se aplican [00-General.md](00-General.md) y [01-Identidad-permisos.md](01-Identidad-permisos.md).

## Permisos

Responsable del proyecto o administrador para escritura; lectura según pertenencia y permiso projects.read.

## Contratos de recursos

Todas las rutas se anteponen con `/api/v1`. Los nombres JSON son camelCase. Solo se implementan los métodos enumerados; la existencia de una tabla no autoriza un CRUD.

### `/projects/{projectId}/objectives`

Persistencia: `research.objectives`.

| Método | Ruta | Entrada | Respuesta correcta |
|---|---|---|---|
| GET | `/projects/{projectId}/objectives` | Consulta paginada y filtros por sus FK | 200 PageResponse de resumen |
| GET | `/projects/{projectId}/objectives/{id}` | id y padre | 200 detalle |
| POST | `/projects/{projectId}/objectives` | Create indicado abajo | 201 detalle y Location |
| PUT | `/projects/{projectId}/objectives/{id}` | Update indicado abajo | 200 detalle |
| DELETE | `/projects/{projectId}/objectives/{id}` | Sin cuerpo | 204, eliminación lógica si no tiene dependencias vigentes |
| PATCH | `/projects/{projectId}/objectives/{id}/restore` | Sin cuerpo | 204, inactivo y oculto |

Create: `objectiveType`, `description`. Los identificadores de padre incluidos en la ruta se omiten del cuerpo. Campo NOT NULL sin DEFAULT en el diccionario = requerido; NULL = opcional; DEFAULT = puede omitirse al crear. Update usa los mismos campos editables, exige todos los requeridos y admite null solo en los opcionales; no mueve el padre. `notes` y `displayOrder` se admiten en recursos editables, salvo restricciones de historial.

Detalle interno: campos persistidos del recurso en camelCase, excepto secretos, rutas físicas, `storageKey` y snapshot crudo; incluye `id`, referencias, auditoría y estado. Resumen: `id`, nombre/título/descripción identificadora, FK y estado; excluye textos extensos, snapshot y notas. Las respuestas históricas conservan referencias a versiones originales.

### `/objectives/{objectiveId}/milestones`

Persistencia: `research.milestones`.

| Método | Ruta | Entrada | Respuesta correcta |
|---|---|---|---|
| GET | `/objectives/{objectiveId}/milestones` | Consulta paginada y filtros por sus FK | 200 PageResponse de resumen |
| GET | `/objectives/{objectiveId}/milestones/{id}` | id y padre | 200 detalle |
| POST | `/objectives/{objectiveId}/milestones` | Create indicado abajo | 201 detalle y Location |
| PUT | `/objectives/{objectiveId}/milestones/{id}` | Update indicado abajo | 200 detalle |
| DELETE | `/objectives/{objectiveId}/milestones/{id}` | Sin cuerpo | 204, eliminación lógica si no tiene dependencias vigentes |
| PATCH | `/objectives/{objectiveId}/milestones/{id}/restore` | Sin cuerpo | 204, inactivo y oculto |

Create: `title`, `description`, `dueOn`. Los identificadores de padre incluidos en la ruta se omiten del cuerpo. Campo NOT NULL sin DEFAULT en el diccionario = requerido; NULL = opcional; DEFAULT = puede omitirse al crear. Update usa los mismos campos editables, exige todos los requeridos y admite null solo en los opcionales; no mueve el padre. `notes` y `displayOrder` se admiten en recursos editables, salvo restricciones de historial.

Detalle interno: campos persistidos del recurso en camelCase, excepto secretos, rutas físicas, `storageKey` y snapshot crudo; incluye `id`, referencias, auditoría y estado. Resumen: `id`, nombre/título/descripción identificadora, FK y estado; excluye textos extensos, snapshot y notas. Las respuestas históricas conservan referencias a versiones originales.

### `/milestones/{milestoneId}/activities`

Persistencia: `research.activities`.

| Método | Ruta | Entrada | Respuesta correcta |
|---|---|---|---|
| GET | `/milestones/{milestoneId}/activities` | Consulta paginada y filtros por sus FK | 200 PageResponse de resumen |
| GET | `/milestones/{milestoneId}/activities/{id}` | id y padre | 200 detalle |
| POST | `/milestones/{milestoneId}/activities` | Create indicado abajo | 201 detalle y Location |
| PUT | `/milestones/{milestoneId}/activities/{id}` | Update indicado abajo | 200 detalle |
| DELETE | `/milestones/{milestoneId}/activities/{id}` | Sin cuerpo | 204, eliminación lógica si no tiene dependencias vigentes |
| PATCH | `/milestones/{milestoneId}/activities/{id}/restore` | Sin cuerpo | 204, inactivo y oculto |

Create: `title`, `description`, `startsOn`, `endsOn`, `responsibleParticipantId`. Los identificadores de padre incluidos en la ruta se omiten del cuerpo. Campo NOT NULL sin DEFAULT en el diccionario = requerido; NULL = opcional; DEFAULT = puede omitirse al crear. Update usa los mismos campos editables, exige todos los requeridos y admite null solo en los opcionales; no mueve el padre. `notes` y `displayOrder` se admiten en recursos editables, salvo restricciones de historial.

Detalle interno: campos persistidos del recurso en camelCase, excepto secretos, rutas físicas, `storageKey` y snapshot crudo; incluye `id`, referencias, auditoría y estado. Resumen: `id`, nombre/título/descripción identificadora, FK y estado; excluye textos extensos, snapshot y notas. Las respuestas históricas conservan referencias a versiones originales.

### `/projects/{projectId}/status-history`

Persistencia: `research.projects_status_history`.

| Método | Ruta | Entrada | Respuesta correcta |
|---|---|---|---|
| GET | `/projects/{projectId}/status-history` | Consulta paginada y filtros por sus FK | 200 PageResponse de resumen |
| GET | `/projects/{projectId}/status-history/{id}` | id y padre | 200 detalle |
| POST | `/projects/{projectId}/status-history` | Create indicado abajo | 201 detalle y Location |

Create: `statusId`, `reason`. Los identificadores de padre incluidos en la ruta se omiten del cuerpo. Campo NOT NULL sin DEFAULT en el diccionario = requerido; NULL = opcional; DEFAULT = puede omitirse al crear. Update usa los mismos campos editables, exige todos los requeridos y admite null solo en los opcionales; no mueve el padre. `notes` y `displayOrder` se admiten en recursos editables, salvo restricciones de historial.

Detalle interno: campos persistidos del recurso en camelCase, excepto secretos, rutas físicas, `storageKey` y snapshot crudo; incluye `id`, referencias, auditoría y estado. Resumen: `id`, nombre/título/descripción identificadora, FK y estado; excluye textos extensos, snapshot y notas. Las respuestas históricas conservan referencias a versiones originales.

### `/objectives/{objectiveId}/status-history`

Persistencia: `research.objectives_status_history`.

| Método | Ruta | Entrada | Respuesta correcta |
|---|---|---|---|
| GET | `/objectives/{objectiveId}/status-history` | Consulta paginada y filtros por sus FK | 200 PageResponse de resumen |
| GET | `/objectives/{objectiveId}/status-history/{id}` | id y padre | 200 detalle |
| POST | `/objectives/{objectiveId}/status-history` | Create indicado abajo | 201 detalle y Location |

Create: `statusId`, `completionPercentage`, `reason`. Los identificadores de padre incluidos en la ruta se omiten del cuerpo. Campo NOT NULL sin DEFAULT en el diccionario = requerido; NULL = opcional; DEFAULT = puede omitirse al crear. Update usa los mismos campos editables, exige todos los requeridos y admite null solo en los opcionales; no mueve el padre. `notes` y `displayOrder` se admiten en recursos editables, salvo restricciones de historial.

Detalle interno: campos persistidos del recurso en camelCase, excepto secretos, rutas físicas, `storageKey` y snapshot crudo; incluye `id`, referencias, auditoría y estado. Resumen: `id`, nombre/título/descripción identificadora, FK y estado; excluye textos extensos, snapshot y notas. Las respuestas históricas conservan referencias a versiones originales.

### `/milestones/{milestoneId}/status-history`

Persistencia: `research.milestones_status_history`.

| Método | Ruta | Entrada | Respuesta correcta |
|---|---|---|---|
| GET | `/milestones/{milestoneId}/status-history` | Consulta paginada y filtros por sus FK | 200 PageResponse de resumen |
| GET | `/milestones/{milestoneId}/status-history/{id}` | id y padre | 200 detalle |
| POST | `/milestones/{milestoneId}/status-history` | Create indicado abajo | 201 detalle y Location |

Create: `statusId`, `completionPercentage`, `reason`. Los identificadores de padre incluidos en la ruta se omiten del cuerpo. Campo NOT NULL sin DEFAULT en el diccionario = requerido; NULL = opcional; DEFAULT = puede omitirse al crear. Update usa los mismos campos editables, exige todos los requeridos y admite null solo en los opcionales; no mueve el padre. `notes` y `displayOrder` se admiten en recursos editables, salvo restricciones de historial.

Detalle interno: campos persistidos del recurso en camelCase, excepto secretos, rutas físicas, `storageKey` y snapshot crudo; incluye `id`, referencias, auditoría y estado. Resumen: `id`, nombre/título/descripción identificadora, FK y estado; excluye textos extensos, snapshot y notas. Las respuestas históricas conservan referencias a versiones originales.

### `/activities/{activityId}/status-history`

Persistencia: `research.activities_status_history`.

| Método | Ruta | Entrada | Respuesta correcta |
|---|---|---|---|
| GET | `/activities/{activityId}/status-history` | Consulta paginada y filtros por sus FK | 200 PageResponse de resumen |
| GET | `/activities/{activityId}/status-history/{id}` | id y padre | 200 detalle |
| POST | `/activities/{activityId}/status-history` | Create indicado abajo | 201 detalle y Location |

Create: `statusId`, `completionPercentage`, `reason`. Los identificadores de padre incluidos en la ruta se omiten del cuerpo. Campo NOT NULL sin DEFAULT en el diccionario = requerido; NULL = opcional; DEFAULT = puede omitirse al crear. Update usa los mismos campos editables, exige todos los requeridos y admite null solo en los opcionales; no mueve el padre. `notes` y `displayOrder` se admiten en recursos editables, salvo restricciones de historial.

Detalle interno: campos persistidos del recurso en camelCase, excepto secretos, rutas físicas, `storageKey` y snapshot crudo; incluye `id`, referencias, auditoría y estado. Resumen: `id`, nombre/título/descripción identificadora, FK y estado; excluye textos extensos, snapshot y notas. Las respuestas históricas conservan referencias a versiones originales.

## Reglas de negocio

1. Jerarquía exacta SQL: projects → objectives → milestones → activities. No crear tasks ni sustituir activities por un nombre heredado.
2. SQL: objectiveType general/specific. Porcentajes históricos 0–100; fechas consistentes y responsable de actividad pertenece al mismo proyecto.
3. SQL: tablas *_status_history son append-only; no editar, eliminar, activar ni restaurar sus filas. actor y fecha en servidor; reason obligatorio.
4. Estado actual por changedAt DESC,id DESC. *_current_status son vistas de lectura; no crear tablas ni escribir en ellas.
5. Evidencia pertenece a la fila del historial de objetivo/hito/actividad, no a una nueva entidad report. No hay tabla de evidencia de projects_status_history; documentos del proyecto cubren contexto general.
6. Propuesta: validar fechas dentro del proyecto y orden cronológico de historia en la API. No prometer cálculo automático de progresos que el SQL no implementa; D04 define fórmula.
7. No eliminar objetivos/hitos/actividades con historial, evidencias o hijos vigentes; propuesta de preservación, 409. No reasignar padres.
8. Transiciones permitidas y requisitos de cierre académico pendientes D05; hasta acordarlos no generar una máquina de estados a partir de nombres del catálogo.

## Lectura del plan y evidencias

GET `/projects/{id}/work-plan`: 200 `{projectId, objectives:[{id, objectiveType, description, currentStatus, milestones:[{id,title,dueOn,currentStatus,activities:[{id,title,startsOn,endsOn,responsibleParticipantId,currentStatus}]}]}]}`. Para planes grandes, usar las colecciones paginadas.

GET `/{projects|objectives|milestones|activities}/{id}/current-status`: 200 último estado o null sin historia. Esta consulta no es catálogo.

Asociaciones versionadas: `/objectives/status-history/{historyId}/documents`, `/milestones/status-history/{historyId}/documents`, `/activities/status-history/{historyId}/documents`, contrato V. POST historial admite opcionalmente `documents:[{documentId,title}]` y crea historia más relaciones en una transacción; tipo se deriva del archivo. El historial es inmutable pero sus documentos versionados siguen las reglas documentales y permisos del proceso. No se cambia lo fijado en un envío.

## Restricciones adicionales verificadas en índices

SQL: como máximo un objetivo general activo y no eliminado por proyecto. El alta de un segundo general activo devuelve 409. Esto no implica que la base exija al menos uno al guardar borrador; la completitud al enviar se define en D03.

## Criterios de aceptación

| Caso | Acción | Resultado |
|---|---|---|
| 09-AC01 | Crear hito con padre inexistente | 404 |
| 09-AC02 | Crear actividad cuyo responsable participa en otro proyecto | 409 |
| 09-AC03 | Registrar avance 101 | 400 |
| 09-AC04 | Agregar dos historias con igual changedAt | Actual resuelto por id DESC |
| 09-AC05 | Modificar historia existente | No existe endpoint; intento rechazado |
| 09-AC06 | Vincular evidencia a historial de otro proyecto | 404/403, no se guarda asociación |

Para cada ruta anidada: un id de otro padre devuelve 404; usuario sin credenciales devuelve 401 en rutas privadas; actor autenticado sin permiso devuelve 403; entrada inválida devuelve 400; conflicto de integridad o transición devuelve 409. No debe existir escritura parcial después de un rechazo. Verificación manual por Swagger y consultas PostgreSQL; automatización pausada.
