# Cuerpos académicos

Estado: especificación propuesta para implementación; reglas extraídas del SQL se identifican expresamente. No certifica una funcionalidad ejecutada.

## Alcance y datos

- `academic.academic_groups`.
- `academic.academic_groups_researchers`.
- `academic.academic_groups_status_history`.
- `research.projects_academic_groups`.

Los campos exactos, nulabilidad, límites y referencias están en [90-Diccionario-esquema.md](90-Diccionario-esquema.md). Se aplican [00-General.md](00-General.md) y [01-Identidad-permisos.md](01-Identidad-permisos.md).

## Permisos

administrator gestiona cuerpos y membresías; responsable vincula cuerpos a su proyecto; projects.read consulta según ámbito.

## Contratos de recursos

Todas las rutas se anteponen con `/api/v1`. Los nombres JSON son camelCase. Solo se implementan los métodos enumerados; la existencia de una tabla no autoriza un CRUD.

### `/academic-groups`

Persistencia: `academic.academic_groups`.

| Método | Ruta | Entrada | Respuesta correcta |
|---|---|---|---|
| GET | `/academic-groups` | Consulta paginada y filtros por sus FK | 200 PageResponse de resumen |
| GET | `/academic-groups/{id}` | id y padre | 200 detalle |
| POST | `/academic-groups` | Create indicado abajo | 201 detalle y Location |
| PUT | `/academic-groups/{id}` | Update indicado abajo | 200 detalle |
| DELETE | `/academic-groups/{id}` | Sin cuerpo | 204, eliminación lógica si no tiene dependencias vigentes |
| PATCH | `/academic-groups/{id}/restore` | Sin cuerpo | 204, inactivo y oculto |

Create: `code`, `name`, `organizationId`, `description`. Los identificadores de padre incluidos en la ruta se omiten del cuerpo. Campo NOT NULL sin DEFAULT en el diccionario = requerido; NULL = opcional; DEFAULT = puede omitirse al crear. Update usa los mismos campos editables, exige todos los requeridos y admite null solo en los opcionales; no mueve el padre. `notes` y `displayOrder` se admiten en recursos editables, salvo restricciones de historial.

Detalle interno: campos persistidos del recurso en camelCase, excepto secretos, rutas físicas, `storageKey` y snapshot crudo; incluye `id`, referencias, auditoría y estado. Resumen: `id`, nombre/título/descripción identificadora, FK y estado; excluye textos extensos, snapshot y notas. Las respuestas históricas conservan referencias a versiones originales.

### `/academic-groups/{groupId}/members`

Persistencia: `academic.academic_groups_researchers`.

| Método | Ruta | Entrada | Respuesta correcta |
|---|---|---|---|
| GET | `/academic-groups/{groupId}/members` | Consulta paginada y filtros por sus FK | 200 PageResponse de resumen |
| GET | `/academic-groups/{groupId}/members/{id}` | id y padre | 200 detalle |
| POST | `/academic-groups/{groupId}/members` | Create indicado abajo | 201 detalle y Location |
| PUT | `/academic-groups/{groupId}/members/{id}` | Update indicado abajo | 200 detalle |

Create: `researcherId`, `startsOn`, `endsOn`, `isLeader`. Los identificadores de padre incluidos en la ruta se omiten del cuerpo. Campo NOT NULL sin DEFAULT en el diccionario = requerido; NULL = opcional; DEFAULT = puede omitirse al crear. Update usa los mismos campos editables, exige todos los requeridos y admite null solo en los opcionales; no mueve el padre. `notes` y `displayOrder` se admiten en recursos editables, salvo restricciones de historial.

Detalle interno: campos persistidos del recurso en camelCase, excepto secretos, rutas físicas, `storageKey` y snapshot crudo; incluye `id`, referencias, auditoría y estado. Resumen: `id`, nombre/título/descripción identificadora, FK y estado; excluye textos extensos, snapshot y notas. Las respuestas históricas conservan referencias a versiones originales.

### `/academic-groups/{groupId}/level-history`

Persistencia: `academic.academic_groups_status_history`.

| Método | Ruta | Entrada | Respuesta correcta |
|---|---|---|---|
| GET | `/academic-groups/{groupId}/level-history` | Consulta paginada y filtros por sus FK | 200 PageResponse de resumen |
| GET | `/academic-groups/{groupId}/level-history/{id}` | id y padre | 200 detalle |
| POST | `/academic-groups/{groupId}/level-history` | Create indicado abajo | 201 detalle y Location |

Create: `levelId`, `reason`. Los identificadores de padre incluidos en la ruta se omiten del cuerpo. Campo NOT NULL sin DEFAULT en el diccionario = requerido; NULL = opcional; DEFAULT = puede omitirse al crear. Update usa los mismos campos editables, exige todos los requeridos y admite null solo en los opcionales; no mueve el padre. `notes` y `displayOrder` se admiten en recursos editables, salvo restricciones de historial.

Detalle interno: campos persistidos del recurso en camelCase, excepto secretos, rutas físicas, `storageKey` y snapshot crudo; incluye `id`, referencias, auditoría y estado. Resumen: `id`, nombre/título/descripción identificadora, FK y estado; excluye textos extensos, snapshot y notas. Las respuestas históricas conservan referencias a versiones originales.

### `/projects/{projectId}/academic-groups`

Persistencia: `research.projects_academic_groups`.

| Método | Ruta | Entrada | Respuesta correcta |
|---|---|---|---|
| GET | `/projects/{projectId}/academic-groups` | Consulta paginada y filtros por sus FK | 200 PageResponse de resumen |
| GET | `/projects/{projectId}/academic-groups/{id}` | id y padre | 200 detalle |
| POST | `/projects/{projectId}/academic-groups` | Create indicado abajo | 201 detalle y Location |
| DELETE | `/projects/{projectId}/academic-groups/{id}` | Sin cuerpo | 204, eliminación lógica si no tiene dependencias vigentes |
| PATCH | `/projects/{projectId}/academic-groups/{id}/restore` | Sin cuerpo | 204, inactivo y oculto |

Create: `academicGroupId`. Los identificadores de padre incluidos en la ruta se omiten del cuerpo. Campo NOT NULL sin DEFAULT en el diccionario = requerido; NULL = opcional; DEFAULT = puede omitirse al crear. Update usa los mismos campos editables, exige todos los requeridos y admite null solo en los opcionales; no mueve el padre. `notes` y `displayOrder` se admiten en recursos editables, salvo restricciones de historial.

Detalle interno: campos persistidos del recurso en camelCase, excepto secretos, rutas físicas, `storageKey` y snapshot crudo; incluye `id`, referencias, auditoría y estado. Resumen: `id`, nombre/título/descripción identificadora, FK y estado; excluye textos extensos, snapshot y notas. Las respuestas históricas conservan referencias a versiones originales.

## Reglas de negocio

1. SQL: pertenencia y vinculación de cuerpos a proyectos son opcionales; un proyecto no requiere cuerpo académico.
2. SQL: afiliaciones no se borran; terminar el periodo mediante endsOn. No modificar cuerpo, investigador ni inicio de una afiliación histórica.
3. SQL: periodos inclusivos de un investigador en el mismo cuerpo no se solapan. Tampoco se solapan liderazgos del cuerpo; serializar por cuerpo.
4. SQL: grado de consolidación se registra insertando en historial con nivel activo y fecha no menor que la anterior. No actualizar ni borrar historial.
5. Propuesta: código y nombre obligatorios; no eliminar cuerpos con afiliaciones o proyectos vigentes. No administrar c_academic_group_levels.



## Criterios de aceptación

| Caso | Acción | Resultado |
|---|---|---|
| 03-AC01 | Crear proyecto sin cuerpo académico | Alta permitida |
| 03-AC02 | Agregar dos membresías solapadas del mismo investigador | 409 |
| 03-AC03 | Asignar dos líderes con periodos superpuestos | 409 |
| 03-AC04 | Cerrar periodo y agregar uno posterior | Ambos registros permanecen |
| 03-AC05 | Insertar un grado con fecha anterior al último | 409 |

Para cada ruta anidada: un id de otro padre devuelve 404; usuario sin credenciales devuelve 401 en rutas privadas; actor autenticado sin permiso devuelve 403; entrada inválida devuelve 400; conflicto de integridad o transición devuelve 409. No debe existir escritura parcial después de un rechazo. Verificación manual por Swagger y consultas PostgreSQL; automatización pausada.
