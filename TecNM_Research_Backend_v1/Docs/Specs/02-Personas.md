# Personas y perfiles académicos

Estado: especificación propuesta para implementación; reglas extraídas del SQL se identifican expresamente. No certifica una funcionalidad ejecutada.

## Alcance y datos

- `academic.researchers`.
- `academic.researchers_organizations`.
- `academic.researchers_degrees`.
- `academic.researchers_experiences`.
- `academic.researchers_research_lines`.
- `academic.students`.

Los campos exactos, nulabilidad, límites y referencias están en [90-Diccionario-esquema.md](90-Diccionario-esquema.md). Se aplican [00-General.md](00-General.md) y [01-Identidad-permisos.md](01-Identidad-permisos.md).

## Permisos

Propio perfil o administrator; projects.read no autoriza consultar email, matrícula o datos privados de todos los usuarios.

## Contratos de recursos

Todas las rutas se anteponen con `/api/v1`. Los nombres JSON son camelCase. Solo se implementan los métodos enumerados; la existencia de una tabla no autoriza un CRUD.

### `/researchers`

Persistencia: `academic.researchers`.

| Método | Ruta | Entrada | Respuesta correcta |
|---|---|---|---|
| GET | `/researchers` | Consulta paginada y filtros por sus FK | 200 PageResponse de resumen |
| GET | `/researchers/{id}` | id y padre | 200 detalle |
| POST | `/researchers` | Create indicado abajo | 201 detalle y Location |
| PUT | `/researchers/{id}` | Update indicado abajo | 200 detalle |
| DELETE | `/researchers/{id}` | Sin cuerpo | 204, eliminación lógica si no tiene dependencias vigentes |
| PATCH | `/researchers/{id}/restore` | Sin cuerpo | 204, inactivo y oculto |

Create: `userId`, `orcid`, `professionalSummary`, `researchInterests`. Los identificadores de padre incluidos en la ruta se omiten del cuerpo. Campo NOT NULL sin DEFAULT en el diccionario = requerido; NULL = opcional; DEFAULT = puede omitirse al crear. Update usa los mismos campos editables, exige todos los requeridos y admite null solo en los opcionales; no mueve el padre. `notes` y `displayOrder` se admiten en recursos editables, salvo restricciones de historial.

Detalle interno: campos persistidos del recurso en camelCase, excepto secretos, rutas físicas, `storageKey` y snapshot crudo; incluye `id`, referencias, auditoría y estado. Resumen: `id`, nombre/título/descripción identificadora, FK y estado; excluye textos extensos, snapshot y notas. Las respuestas históricas conservan referencias a versiones originales.

### `/students`

Persistencia: `academic.students`.

| Método | Ruta | Entrada | Respuesta correcta |
|---|---|---|---|
| GET | `/students` | Consulta paginada y filtros por sus FK | 200 PageResponse de resumen |
| GET | `/students/{id}` | id y padre | 200 detalle |
| POST | `/students` | Create indicado abajo | 201 detalle y Location |
| PUT | `/students/{id}` | Update indicado abajo | 200 detalle |
| DELETE | `/students/{id}` | Sin cuerpo | 204, eliminación lógica si no tiene dependencias vigentes |
| PATCH | `/students/{id}/restore` | Sin cuerpo | 204, inactivo y oculto |

Create: `userId`, `academicProgramId`, `studentNumber`, `semester`. Los identificadores de padre incluidos en la ruta se omiten del cuerpo. Campo NOT NULL sin DEFAULT en el diccionario = requerido; NULL = opcional; DEFAULT = puede omitirse al crear. Update usa los mismos campos editables, exige todos los requeridos y admite null solo en los opcionales; no mueve el padre. `notes` y `displayOrder` se admiten en recursos editables, salvo restricciones de historial.

Detalle interno: campos persistidos del recurso en camelCase, excepto secretos, rutas físicas, `storageKey` y snapshot crudo; incluye `id`, referencias, auditoría y estado. Resumen: `id`, nombre/título/descripción identificadora, FK y estado; excluye textos extensos, snapshot y notas. Las respuestas históricas conservan referencias a versiones originales.

### `/researchers/{researcherId}/organizations`

Persistencia: `academic.researchers_organizations`.

| Método | Ruta | Entrada | Respuesta correcta |
|---|---|---|---|
| GET | `/researchers/{researcherId}/organizations` | Consulta paginada y filtros por sus FK | 200 PageResponse de resumen |
| GET | `/researchers/{researcherId}/organizations/{id}` | id y padre | 200 detalle |
| POST | `/researchers/{researcherId}/organizations` | Create indicado abajo | 201 detalle y Location |
| PUT | `/researchers/{researcherId}/organizations/{id}` | Update indicado abajo | 200 detalle |
| DELETE | `/researchers/{researcherId}/organizations/{id}` | Sin cuerpo | 204, eliminación lógica si no tiene dependencias vigentes |
| PATCH | `/researchers/{researcherId}/organizations/{id}/restore` | Sin cuerpo | 204, inactivo y oculto |

Create: `organizationId`, `employeeNumber`, `startsOn`, `endsOn`. Los identificadores de padre incluidos en la ruta se omiten del cuerpo. Campo NOT NULL sin DEFAULT en el diccionario = requerido; NULL = opcional; DEFAULT = puede omitirse al crear. Update usa los mismos campos editables, exige todos los requeridos y admite null solo en los opcionales; no mueve el padre. `notes` y `displayOrder` se admiten en recursos editables, salvo restricciones de historial.

Detalle interno: campos persistidos del recurso en camelCase, excepto secretos, rutas físicas, `storageKey` y snapshot crudo; incluye `id`, referencias, auditoría y estado. Resumen: `id`, nombre/título/descripción identificadora, FK y estado; excluye textos extensos, snapshot y notas. Las respuestas históricas conservan referencias a versiones originales.

### `/researchers/{researcherId}/degrees`

Persistencia: `academic.researchers_degrees`.

| Método | Ruta | Entrada | Respuesta correcta |
|---|---|---|---|
| GET | `/researchers/{researcherId}/degrees` | Consulta paginada y filtros por sus FK | 200 PageResponse de resumen |
| GET | `/researchers/{researcherId}/degrees/{id}` | id y padre | 200 detalle |
| POST | `/researchers/{researcherId}/degrees` | Create indicado abajo | 201 detalle y Location |
| PUT | `/researchers/{researcherId}/degrees/{id}` | Update indicado abajo | 200 detalle |
| DELETE | `/researchers/{researcherId}/degrees/{id}` | Sin cuerpo | 204, eliminación lógica si no tiene dependencias vigentes |
| PATCH | `/researchers/{researcherId}/degrees/{id}/restore` | Sin cuerpo | 204, inactivo y oculto |

Create: `degreeLevelId`, `degreeTitle`, `institutionName`, `graduationYear`, `professionalLicense`. Los identificadores de padre incluidos en la ruta se omiten del cuerpo. Campo NOT NULL sin DEFAULT en el diccionario = requerido; NULL = opcional; DEFAULT = puede omitirse al crear. Update usa los mismos campos editables, exige todos los requeridos y admite null solo en los opcionales; no mueve el padre. `notes` y `displayOrder` se admiten en recursos editables, salvo restricciones de historial.

Detalle interno: campos persistidos del recurso en camelCase, excepto secretos, rutas físicas, `storageKey` y snapshot crudo; incluye `id`, referencias, auditoría y estado. Resumen: `id`, nombre/título/descripción identificadora, FK y estado; excluye textos extensos, snapshot y notas. Las respuestas históricas conservan referencias a versiones originales.

### `/researchers/{researcherId}/experiences`

Persistencia: `academic.researchers_experiences`.

| Método | Ruta | Entrada | Respuesta correcta |
|---|---|---|---|
| GET | `/researchers/{researcherId}/experiences` | Consulta paginada y filtros por sus FK | 200 PageResponse de resumen |
| GET | `/researchers/{researcherId}/experiences/{id}` | id y padre | 200 detalle |
| POST | `/researchers/{researcherId}/experiences` | Create indicado abajo | 201 detalle y Location |
| PUT | `/researchers/{researcherId}/experiences/{id}` | Update indicado abajo | 200 detalle |
| DELETE | `/researchers/{researcherId}/experiences/{id}` | Sin cuerpo | 204, eliminación lógica si no tiene dependencias vigentes |
| PATCH | `/researchers/{researcherId}/experiences/{id}/restore` | Sin cuerpo | 204, inactivo y oculto |

Create: `organizationName`, `positionTitle`, `description`, `startsOn`, `endsOn`. Los identificadores de padre incluidos en la ruta se omiten del cuerpo. Campo NOT NULL sin DEFAULT en el diccionario = requerido; NULL = opcional; DEFAULT = puede omitirse al crear. Update usa los mismos campos editables, exige todos los requeridos y admite null solo en los opcionales; no mueve el padre. `notes` y `displayOrder` se admiten en recursos editables, salvo restricciones de historial.

Detalle interno: campos persistidos del recurso en camelCase, excepto secretos, rutas físicas, `storageKey` y snapshot crudo; incluye `id`, referencias, auditoría y estado. Resumen: `id`, nombre/título/descripción identificadora, FK y estado; excluye textos extensos, snapshot y notas. Las respuestas históricas conservan referencias a versiones originales.

### `/researchers/{researcherId}/research-lines`

Persistencia: `academic.researchers_research_lines`.

| Método | Ruta | Entrada | Respuesta correcta |
|---|---|---|---|
| GET | `/researchers/{researcherId}/research-lines` | Consulta paginada y filtros por sus FK | 200 PageResponse de resumen |
| GET | `/researchers/{researcherId}/research-lines/{id}` | id y padre | 200 detalle |
| POST | `/researchers/{researcherId}/research-lines` | Create indicado abajo | 201 detalle y Location |
| DELETE | `/researchers/{researcherId}/research-lines/{id}` | Sin cuerpo | 204, eliminación lógica si no tiene dependencias vigentes |
| PATCH | `/researchers/{researcherId}/research-lines/{id}/restore` | Sin cuerpo | 204, inactivo y oculto |

Create: `researchLineId`. Los identificadores de padre incluidos en la ruta se omiten del cuerpo. Campo NOT NULL sin DEFAULT en el diccionario = requerido; NULL = opcional; DEFAULT = puede omitirse al crear. Update usa los mismos campos editables, exige todos los requeridos y admite null solo en los opcionales; no mueve el padre. `notes` y `displayOrder` se admiten en recursos editables, salvo restricciones de historial.

Detalle interno: campos persistidos del recurso en camelCase, excepto secretos, rutas físicas, `storageKey` y snapshot crudo; incluye `id`, referencias, auditoría y estado. Resumen: `id`, nombre/título/descripción identificadora, FK y estado; excluye textos extensos, snapshot y notas. Las respuestas históricas conservan referencias a versiones originales.

## Reglas de negocio

1. SQL: researchers y students referencian access.users; conservar la identidad externa en users, sin contraseñas locales. Un perfil de cada clase por usuario según índices del esquema.
2. SQL: adscripciones N:M con periodos; endsOn no anterior a startsOn. No confundir organización de perfil con organización propietaria de proyecto.
3. Propuesta: el propio investigador edita su CV; el estudiante edita su perfil; administración puede corregir ambos. userId es inmutable tras alta.
4. ORCID opcional y único; no crear perfiles nuevos para el mismo usuario al sincronizar. Respetar longitud 19 y validar formato antes de guardar.
5. No eliminar perfil con participaciones o autorías vigentes; desactivar cuando corresponda. Referencias a catálogos existentes, sin endpoints para administrarlos.



## Criterios de aceptación

| Caso | Acción | Resultado |
|---|---|---|
| 02-AC01 | Crear dos investigadores para un mismo usuario | 409, solo un perfil |
| 02-AC02 | Actualizar CV propio y consultar el detalle | 200 y datos persistidos |
| 02-AC03 | Usar programa académico inexistente | 400, ningún estudiante creado |
| 02-AC04 | Crear adscripción con fecha final anterior al inicio | 400 |
| 02-AC05 | Intentar editar CV ajeno sin permiso | 403 |

Para cada ruta anidada: un id de otro padre devuelve 404; usuario sin credenciales devuelve 401 en rutas privadas; actor autenticado sin permiso devuelve 403; entrada inválida devuelve 400; conflicto de integridad o transición devuelve 409. No debe existir escritura parcial después de un rechazo. Verificación manual por Swagger y consultas PostgreSQL; automatización pausada.
