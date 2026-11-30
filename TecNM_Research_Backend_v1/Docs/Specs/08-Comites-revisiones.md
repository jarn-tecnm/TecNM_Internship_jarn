# Comités, dictámenes y decisión académica

Estado: especificación propuesta para implementación; reglas extraídas del SQL se identifican expresamente. No certifica una funcionalidad ejecutada.

## Alcance y datos

- `reviews.committees`.
- `reviews.committees_members`.
- `reviews.projects_reviews`.
- `reviews.academic_authorizations_history`.

Los campos exactos, nulabilidad, límites y referencias están en [90-Diccionario-esquema.md](90-Diccionario-esquema.md). Se aplican [00-General.md](00-General.md) y [01-Identidad-permisos.md](01-Identidad-permisos.md).

## Permisos

administrator configura comités y asigna revisiones; reviews.write + identidad de integrante para dictamen; academic.authorize + rol academic_authority para decisiones. Lectura del expediente por responsable, revisor asignado o autoridad; jamás pública.

## Contratos de recursos

Todas las rutas se anteponen con `/api/v1`. Los nombres JSON son camelCase. Solo se implementan los métodos enumerados; la existencia de una tabla no autoriza un CRUD.

### `/committees`

Persistencia: `reviews.committees`.

| Método | Ruta | Entrada | Respuesta correcta |
|---|---|---|---|
| GET | `/committees` | Consulta paginada y filtros por sus FK | 200 PageResponse de resumen |
| GET | `/committees/{id}` | id y padre | 200 detalle |
| POST | `/committees` | Create indicado abajo | 201 detalle y Location |
| PUT | `/committees/{id}` | Update indicado abajo | 200 detalle |
| DELETE | `/committees/{id}` | Sin cuerpo | 204, eliminación lógica si no tiene dependencias vigentes |
| PATCH | `/committees/{id}/restore` | Sin cuerpo | 204, inactivo y oculto |

Create: `name`, `academicProgramId`, `startsOn`, `endsOn`. Los identificadores de padre incluidos en la ruta se omiten del cuerpo. Campo NOT NULL sin DEFAULT en el diccionario = requerido; NULL = opcional; DEFAULT = puede omitirse al crear. Update usa los mismos campos editables, exige todos los requeridos y admite null solo en los opcionales; no mueve el padre. `notes` y `displayOrder` se admiten en recursos editables, salvo restricciones de historial.

Detalle interno: campos persistidos del recurso en camelCase, excepto secretos, rutas físicas, `storageKey` y snapshot crudo; incluye `id`, referencias, auditoría y estado. Resumen: `id`, nombre/título/descripción identificadora, FK y estado; excluye textos extensos, snapshot y notas. Las respuestas históricas conservan referencias a versiones originales.

### `/committees/{committeeId}/members`

Persistencia: `reviews.committees_members`.

| Método | Ruta | Entrada | Respuesta correcta |
|---|---|---|---|
| GET | `/committees/{committeeId}/members` | Consulta paginada y filtros por sus FK | 200 PageResponse de resumen |
| GET | `/committees/{committeeId}/members/{id}` | id y padre | 200 detalle |
| POST | `/committees/{committeeId}/members` | Create indicado abajo | 201 detalle y Location |
| PUT | `/committees/{committeeId}/members/{id}` | Update indicado abajo | 200 detalle |

Create: `userId`, `committeeRoleId`, `startsOn`, `endsOn`. Los identificadores de padre incluidos en la ruta se omiten del cuerpo. Campo NOT NULL sin DEFAULT en el diccionario = requerido; NULL = opcional; DEFAULT = puede omitirse al crear. Update usa los mismos campos editables, exige todos los requeridos y admite null solo en los opcionales; no mueve el padre. `notes` y `displayOrder` se admiten en recursos editables, salvo restricciones de historial.

Detalle interno: campos persistidos del recurso en camelCase, excepto secretos, rutas físicas, `storageKey` y snapshot crudo; incluye `id`, referencias, auditoría y estado. Resumen: `id`, nombre/título/descripción identificadora, FK y estado; excluye textos extensos, snapshot y notas. Las respuestas históricas conservan referencias a versiones originales.

### `/submissions/{submissionId}/reviews`

Persistencia: `reviews.projects_reviews`.

| Método | Ruta | Entrada | Respuesta correcta |
|---|---|---|---|
| GET | `/submissions/{submissionId}/reviews` | Consulta paginada y filtros por sus FK | 200 PageResponse de resumen |
| GET | `/submissions/{submissionId}/reviews/{id}` | id y padre | 200 detalle |
| POST | `/submissions/{submissionId}/reviews` | Create indicado abajo | 201 detalle y Location |

Create: `committeeMemberId`. Los identificadores de padre incluidos en la ruta se omiten del cuerpo. Campo NOT NULL sin DEFAULT en el diccionario = requerido; NULL = opcional; DEFAULT = puede omitirse al crear. Update usa los mismos campos editables, exige todos los requeridos y admite null solo en los opcionales; no mueve el padre. `notes` y `displayOrder` se admiten en recursos editables, salvo restricciones de historial.

Detalle interno: campos persistidos del recurso en camelCase, excepto secretos, rutas físicas, `storageKey` y snapshot crudo; incluye `id`, referencias, auditoría y estado. Resumen: `id`, nombre/título/descripción identificadora, FK y estado; excluye textos extensos, snapshot y notas. Las respuestas históricas conservan referencias a versiones originales.

### `/submissions/{submissionId}/academic-decisions`

Persistencia: `reviews.academic_authorizations_history`.

| Método | Ruta | Entrada | Respuesta correcta |
|---|---|---|---|
| GET | `/submissions/{submissionId}/academic-decisions` | Consulta paginada y filtros por sus FK | 200 PageResponse de resumen |
| GET | `/submissions/{submissionId}/academic-decisions/{id}` | id y padre | 200 detalle |
| POST | `/submissions/{submissionId}/academic-decisions` | Create indicado abajo | 201 detalle y Location |

Create: `statusId`, `decidedAt`, `rationale`, `documentId`. Los identificadores de padre incluidos en la ruta se omiten del cuerpo. Campo NOT NULL sin DEFAULT en el diccionario = requerido; NULL = opcional; DEFAULT = puede omitirse al crear. Update usa los mismos campos editables, exige todos los requeridos y admite null solo en los opcionales; no mueve el padre. `notes` y `displayOrder` se admiten en recursos editables, salvo restricciones de historial.

Detalle interno: campos persistidos del recurso en camelCase, excepto secretos, rutas físicas, `storageKey` y snapshot crudo; incluye `id`, referencias, auditoría y estado. Resumen: `id`, nombre/título/descripción identificadora, FK y estado; excluye textos extensos, snapshot y notas. Las respuestas históricas conservan referencias a versiones originales.

## Reglas de negocio

1. SQL: membresías conservan identidad de comité, usuario, rol e inicio. Cerrar endsOn e insertar otra para cambiar rol; no borrar vínculos usados en dictámenes.
2. Crear revisión asigna committeeMemberId; comité se deriva del envío y estado inicial pending. Un dictamen por integrante y envío; miembro vigente del comité del envío.
3. SQL: dictamen completed requiere outcomeId, assessment no vacío y reviewedAt no anterior al envío. Pendiente/en proceso no admite outcome ni reviewedAt; completed es inmutable.
4. SQL: envío debe estar in_process para crear o editar revisión. Solo usuario de la membresía asignada y con reviews.write puede redactar/finalizar.
5. SQL: decisión académica se inserta en academic_authorizations_history, no se copia en envío. Vigente por decidedAt DESC, id DESC para ese envío.
6. SQL: decide usuario con rol activo academic_authority, usuario activo, estado académico activo, rationale no vacío y documento del mismo proyecto tipo academic_authorization. Fecha no anterior al envío ni a la última decisión.
7. SQL: no se exige dictamen favorable ni dictamen previo para la decisión de Subdirección Académica. No implementar quórum, votación o aprobación automática.
8. Propuesta: authorizedBy siempre actor; decidedAt ahora servidor. No exponer autorizaciones retroactivas hasta definir política D06. Cada rectificación agrega fila con documento y motivos.
9. No asumir que administrador tiene potestad académica: el trigger exige rol academic_authority incluso si tiene academic.authorize.

## Acciones específicas

| Método | Ruta | Body | Salida |
|---|---|---|---|
| PUT | `/reviews/{id}` | assessment | 200 borrador; identidad inmutable |
| PATCH | `/reviews/{id}/status` | statusId de pending o in_progress | 204 si revisión abierta |
| POST | `/reviews/{id}/complete` | outcomeId, assessment | 200 dictamen completed con reviewedAt servidor |
| GET | `/submissions/{id}/academic-decisions/current` | Sin cuerpo | 200 decisión vigente o null |

POST reviews usa únicamente `{committeeMemberId}`. POST academic-decisions usa `{statusId, rationale, documentId}`; `decidedAt` del diccionario es asignado por servidor y no campo editable. Respuesta 201 fila histórica con actor y fecha. Consultar historial no lo convierte en recurso editable. Asignaciones y cierre de envío no cambian automáticamente el estado del proyecto; esa relación requiere D05.

Para listar expedientes por integrante asignado o autoridad académica, consultar los [contratos de bandejas](13-Lecturas-para-interfaz.md#bandejas).

## Restricciones adicionales verificadas en índices

SQL: un usuario activo por comité y un integrante activo por rol de comité. No asignar dos presidentes, secretarios o jefes de carrera activos al mismo comité. Cerrar o desactivar correctamente el periodo anterior antes de sustituirlo; conservar las referencias de dictámenes. Estas restricciones no se sustituyen por una regla inventada de quórum.

## Criterios de aceptación

| Caso | Acción | Resultado |
|---|---|---|
| 08-AC01 | Finalizar sin assessment o resultado | 400 |
| 08-AC02 | Editar dictamen completed | 409 |
| 08-AC03 | Revisar como integrante de otro comité | 409 o 403 antes de persistir |
| 08-AC04 | Decidir sin dictámenes previos con autoridad válida y documento | 201 |
| 08-AC05 | Administrador sin rol academic_authority intenta decidir | 403 |
| 08-AC06 | Rectificar decisión académica | Se inserta otra fila; actual por fecha e id |

Para cada ruta anidada: un id de otro padre devuelve 404; usuario sin credenciales devuelve 401 en rutas privadas; actor autenticado sin permiso devuelve 403; entrada inválida devuelve 400; conflicto de integridad o transición devuelve 409. No debe existir escritura parcial después de un rechazo. Verificación manual por Swagger y consultas PostgreSQL; automatización pausada.
