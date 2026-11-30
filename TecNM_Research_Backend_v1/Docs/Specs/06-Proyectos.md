# Proyectos y participantes

Estado: especificación propuesta para implementación; reglas extraídas del SQL se identifican expresamente. No certifica una funcionalidad ejecutada.

## Alcance y datos

- `research.projects`.
- `research.projects_researchers`.
- `research.projects_leads`.
- `research.projects_students`.
- `research.projects_research_lines`.
- `research.projects_documents`.

Los campos exactos, nulabilidad, límites y referencias están en [90-Diccionario-esquema.md](90-Diccionario-esquema.md). Se aplican [00-General.md](00-General.md) y [01-Identidad-permisos.md](01-Identidad-permisos.md).

## Permisos

Responsable del proyecto o administrador para escritura; lectura según pertenencia y permiso projects.read.

## Contratos de recursos

Todas las rutas se anteponen con `/api/v1`. Los nombres JSON son camelCase. Solo se implementan los métodos enumerados; la existencia de una tabla no autoriza un CRUD.

### `/projects`

Persistencia: `research.projects`.

| Método | Ruta | Entrada | Respuesta correcta |
|---|---|---|---|
| GET | `/projects` | Consulta paginada y filtros por sus FK | 200 PageResponse de resumen |
| GET | `/projects/{id}` | id y padre | 200 detalle |
| POST | `/projects` | Create indicado abajo | 201 detalle y Location |
| PUT | `/projects/{id}` | Update indicado abajo | 200 detalle |
| DELETE | `/projects/{id}` | Sin cuerpo | 204, eliminación lógica si no tiene dependencias vigentes |
| PATCH | `/projects/{id}/restore` | Sin cuerpo | 204, inactivo y oculto |

Create: `referenceCode`, `title`, `organizationId`, `isManagedInPlatform`, `currencyId`, `abstract`, `problemStatement`, `justification`, `theoreticalFramework`, `methodology`, `expectedResults`, `bibliographicReferences`, `startsOn`, `endsOn`. Los identificadores de padre incluidos en la ruta se omiten del cuerpo. Campo NOT NULL sin DEFAULT en el diccionario = requerido; NULL = opcional; DEFAULT = puede omitirse al crear. Update usa los mismos campos editables, exige todos los requeridos y admite null solo en los opcionales; no mueve el padre. `notes` y `displayOrder` se admiten en recursos editables, salvo restricciones de historial.

Detalle interno: campos persistidos del recurso en camelCase, excepto secretos, rutas físicas, `storageKey` y snapshot crudo; incluye `id`, referencias, auditoría y estado. Resumen: `id`, nombre/título/descripción identificadora, FK y estado; excluye textos extensos, snapshot y notas. Las respuestas históricas conservan referencias a versiones originales.

### `/projects/{projectId}/researchers`

Persistencia: `research.projects_researchers`.

| Método | Ruta | Entrada | Respuesta correcta |
|---|---|---|---|
| GET | `/projects/{projectId}/researchers` | Consulta paginada y filtros por sus FK | 200 PageResponse de resumen |
| GET | `/projects/{projectId}/researchers/{id}` | id y padre | 200 detalle |
| POST | `/projects/{projectId}/researchers` | Create indicado abajo | 201 detalle y Location |
| PUT | `/projects/{projectId}/researchers/{id}` | Update indicado abajo | 200 detalle |

Create: `researcherId`, `researcherRoleId`, `contribution`, `startsOn`, `endsOn`. Los identificadores de padre incluidos en la ruta se omiten del cuerpo. Campo NOT NULL sin DEFAULT en el diccionario = requerido; NULL = opcional; DEFAULT = puede omitirse al crear. Update usa los mismos campos editables, exige todos los requeridos y admite null solo en los opcionales; no mueve el padre. `notes` y `displayOrder` se admiten en recursos editables, salvo restricciones de historial.

Detalle interno: campos persistidos del recurso en camelCase, excepto secretos, rutas físicas, `storageKey` y snapshot crudo; incluye `id`, referencias, auditoría y estado. Resumen: `id`, nombre/título/descripción identificadora, FK y estado; excluye textos extensos, snapshot y notas. Las respuestas históricas conservan referencias a versiones originales.

### `/projects/{projectId}/students`

Persistencia: `research.projects_students`.

| Método | Ruta | Entrada | Respuesta correcta |
|---|---|---|---|
| GET | `/projects/{projectId}/students` | Consulta paginada y filtros por sus FK | 200 PageResponse de resumen |
| GET | `/projects/{projectId}/students/{id}` | id y padre | 200 detalle |
| POST | `/projects/{projectId}/students` | Create indicado abajo | 201 detalle y Location |
| PUT | `/projects/{projectId}/students/{id}` | Update indicado abajo | 200 detalle |

Create: `studentId`, `activities`, `startsOn`, `endsOn`. Los identificadores de padre incluidos en la ruta se omiten del cuerpo. Campo NOT NULL sin DEFAULT en el diccionario = requerido; NULL = opcional; DEFAULT = puede omitirse al crear. Update usa los mismos campos editables, exige todos los requeridos y admite null solo en los opcionales; no mueve el padre. `notes` y `displayOrder` se admiten en recursos editables, salvo restricciones de historial.

Detalle interno: campos persistidos del recurso en camelCase, excepto secretos, rutas físicas, `storageKey` y snapshot crudo; incluye `id`, referencias, auditoría y estado. Resumen: `id`, nombre/título/descripción identificadora, FK y estado; excluye textos extensos, snapshot y notas. Las respuestas históricas conservan referencias a versiones originales.

### `/projects/{projectId}/research-lines`

Persistencia: `research.projects_research_lines`.

| Método | Ruta | Entrada | Respuesta correcta |
|---|---|---|---|
| GET | `/projects/{projectId}/research-lines` | Consulta paginada y filtros por sus FK | 200 PageResponse de resumen |
| GET | `/projects/{projectId}/research-lines/{id}` | id y padre | 200 detalle |
| POST | `/projects/{projectId}/research-lines` | Create indicado abajo | 201 detalle y Location |
| DELETE | `/projects/{projectId}/research-lines/{id}` | Sin cuerpo | 204, eliminación lógica si no tiene dependencias vigentes |
| PATCH | `/projects/{projectId}/research-lines/{id}/restore` | Sin cuerpo | 204, inactivo y oculto |

Create: `researchLineId`. Los identificadores de padre incluidos en la ruta se omiten del cuerpo. Campo NOT NULL sin DEFAULT en el diccionario = requerido; NULL = opcional; DEFAULT = puede omitirse al crear. Update usa los mismos campos editables, exige todos los requeridos y admite null solo en los opcionales; no mueve el padre. `notes` y `displayOrder` se admiten en recursos editables, salvo restricciones de historial.

Detalle interno: campos persistidos del recurso en camelCase, excepto secretos, rutas físicas, `storageKey` y snapshot crudo; incluye `id`, referencias, auditoría y estado. Resumen: `id`, nombre/título/descripción identificadora, FK y estado; excluye textos extensos, snapshot y notas. Las respuestas históricas conservan referencias a versiones originales.

### `/projects/{projectId}/lead-history`

Persistencia: `research.projects_leads`.

| Método | Ruta | Entrada | Respuesta correcta |
|---|---|---|---|
| GET | `/projects/{projectId}/lead-history` | Consulta paginada y filtros por sus FK | 200 PageResponse de resumen |
| GET | `/projects/{projectId}/lead-history/{id}` | id y padre | 200 detalle |

Create: `startsAt`, `endsAt`, `isCurrent`, `changeReason`. Los identificadores de padre incluidos en la ruta se omiten del cuerpo. Campo NOT NULL sin DEFAULT en el diccionario = requerido; NULL = opcional; DEFAULT = puede omitirse al crear. Update usa los mismos campos editables, exige todos los requeridos y admite null solo en los opcionales; no mueve el padre. `notes` y `displayOrder` se admiten en recursos editables, salvo restricciones de historial.

Detalle interno: campos persistidos del recurso en camelCase, excepto secretos, rutas físicas, `storageKey` y snapshot crudo; incluye `id`, referencias, auditoría y estado. Resumen: `id`, nombre/título/descripción identificadora, FK y estado; excluye textos extensos, snapshot y notas. Las respuestas históricas conservan referencias a versiones originales.

## Reglas de negocio

1. SQL: proyecto admite cualquier organización; isManagedInPlatform=false representa antecedente y permite productos sin protocolo, plan o revisión interna. No inferir modalidad por organización.
2. SQL: exactamente un responsable vigente para cada proyecto activo, relacionado exclusivamente mediante projects_researchers. Alta de proyecto, participación y responsable en una sola transacción.
3. POST projects agrega initialLead al Create: {researcherId, researcherRoleId, startsOn, startsAt, changeReason}. projectId y projectResearcherId se generan; no solicitar ids de filas aún inexistentes.
4. SQL: cambiar responsable cierra periodo anterior e inserta nuevo antes del commit; impedir desactivar/dar de baja al responsable sin reemplazo. Historia no se elimina.
5. referenceCode único; endsOn >= startsOn. Campos narrativos opcionales al guardar borrador; completitud exigible al enviar según decisión D03.
6. No mover relaciones a otro proyecto. Cerrar participación con endsOn y preservar historia; comprobar que responsables de actividades sigan siendo participantes válidos.
7. Propuesta: bloquear fila proyecto durante edición y envío para captura coherente. Ediciones posteriores no alteran snapshot existente.
8. Eliminar lógicamente solo si no existen envíos u otras dependencias históricas que deban conservarse; restaurar inactivo y oculto; activar exige responsable válido.

## Acciones adicionales

| Método | Ruta | Entrada | Salida |
|---|---|---|---|
| POST | `/projects/{projectId}/lead-changes` | projectResearcherId, changeReason; startsAt fijado por servidor | 201 nueva fila de lead-history |
| PATCH | `/projects/{id}/active` | {isActive} | 204, valida responsable al activar |
| PATCH | `/projects/{id}/visibility` | {isVisible} | 204, no concede publicación documental por sí sola |

Listado privado: organizationId, researcherId, studentId, academicGroupId, researchLineId, isManagedInPlatform, statusId, search. `GET /projects/{id}` incluye resumen de responsable, estado actual y progreso; relaciones grandes usan sus rutas paginadas. Los porcentajes agregados no se aceptan en PUT general; fórmula pendiente D04. Asociaciones documentales: `/projects/{projectId}/documents`, contrato V de 00-General.md.

## Criterios de aceptación

| Caso | Acción | Resultado |
|---|---|---|
| 06-AC01 | Crear proyecto activo sin initialLead | 400 y rollback total |
| 06-AC02 | Crear proyecto, participación y responsable válidos | 201 y exactamente un responsable vigente |
| 06-AC03 | Cambiar responsable | Se cierra el anterior y se conserva historial |
| 06-AC04 | Reasignar una actividad a participante de otro proyecto | 409 |
| 06-AC05 | Crear antecedente y asociar un producto sin envío | Permitido |
| 06-AC06 | Cambiar propuesta después de un envío | El snapshot del envío no cambia |

Para cada ruta anidada: un id de otro padre devuelve 404; usuario sin credenciales devuelve 401 en rutas privadas; actor autenticado sin permiso devuelve 403; entrada inválida devuelve 400; conflicto de integridad o transición devuelve 409. No debe existir escritura parcial después de un rechazo. Verificación manual por Swagger y consultas PostgreSQL; automatización pausada.
