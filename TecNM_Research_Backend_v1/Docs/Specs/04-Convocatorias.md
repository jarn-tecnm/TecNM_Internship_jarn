# Convocatorias y requisitos

Estado: especificación propuesta para implementación; reglas extraídas del SQL se identifican expresamente. No certifica una funcionalidad ejecutada.

## Alcance y datos

- `calls.c_calls`.
- `calls.calls_document_requirements`.
- `calls.calls_requirements`.

Los campos exactos, nulabilidad, límites y referencias están en [90-Diccionario-esquema.md](90-Diccionario-esquema.md). Se aplican [00-General.md](00-General.md) y [01-Identidad-permisos.md](01-Identidad-permisos.md).

## Permisos

administrator administra convocatorias y requisitos; público consulta solo la proyección publicada. Rol administrativo concreto pendiente de confirmar; no inferirlo del permiso reference_data.manage.

## Contratos de recursos

Todas las rutas se anteponen con `/api/v1`. Los nombres JSON son camelCase. Solo se implementan los métodos enumerados; la existencia de una tabla no autoriza un CRUD.

### `/calls`

Persistencia: `calls.c_calls`.

| Método | Ruta | Entrada | Respuesta correcta |
|---|---|---|---|
| GET | `/calls` | Consulta paginada y filtros por sus FK | 200 PageResponse de resumen |
| GET | `/calls/{id}` | id y padre | 200 detalle |
| POST | `/calls` | Create indicado abajo | 201 detalle y Location |
| PUT | `/calls/{id}` | Update indicado abajo | 200 detalle |
| DELETE | `/calls/{id}` | Sin cuerpo | 204, eliminación lógica si no tiene dependencias vigentes |
| PATCH | `/calls/{id}/restore` | Sin cuerpo | 204, inactivo y oculto |

Create: `code`, `name`, `description`, `organizationId`, `callTypeId`, `opensAt`, `closesAt`. Los identificadores de padre incluidos en la ruta se omiten del cuerpo. Campo NOT NULL sin DEFAULT en el diccionario = requerido; NULL = opcional; DEFAULT = puede omitirse al crear. Update usa los mismos campos editables, exige todos los requeridos y admite null solo en los opcionales; no mueve el padre. `notes` y `displayOrder` se admiten en recursos editables, salvo restricciones de historial.

Detalle interno: campos persistidos del recurso en camelCase, excepto secretos, rutas físicas, `storageKey` y snapshot crudo; incluye `id`, referencias, auditoría y estado. Resumen: `id`, nombre/título/descripción identificadora, FK y estado; excluye textos extensos, snapshot y notas. Las respuestas históricas conservan referencias a versiones originales.

### `/calls/{callId}/requirements`

Persistencia: `calls.calls_requirements`.

| Método | Ruta | Entrada | Respuesta correcta |
|---|---|---|---|
| GET | `/calls/{callId}/requirements` | Consulta paginada y filtros por sus FK | 200 PageResponse de resumen |
| GET | `/calls/{callId}/requirements/{id}` | id y padre | 200 detalle |
| POST | `/calls/{callId}/requirements` | Create indicado abajo | 201 detalle y Location |
| PUT | `/calls/{callId}/requirements/{id}` | Update indicado abajo | 200 detalle |
| DELETE | `/calls/{callId}/requirements/{id}` | Sin cuerpo | 204, eliminación lógica si no tiene dependencias vigentes |
| PATCH | `/calls/{callId}/requirements/{id}/restore` | Sin cuerpo | 204, inactivo y oculto |

Create: `title`, `description`, `isRequired`. Los identificadores de padre incluidos en la ruta se omiten del cuerpo. Campo NOT NULL sin DEFAULT en el diccionario = requerido; NULL = opcional; DEFAULT = puede omitirse al crear. Update usa los mismos campos editables, exige todos los requeridos y admite null solo en los opcionales; no mueve el padre. `notes` y `displayOrder` se admiten en recursos editables, salvo restricciones de historial.

Detalle interno: campos persistidos del recurso en camelCase, excepto secretos, rutas físicas, `storageKey` y snapshot crudo; incluye `id`, referencias, auditoría y estado. Resumen: `id`, nombre/título/descripción identificadora, FK y estado; excluye textos extensos, snapshot y notas. Las respuestas históricas conservan referencias a versiones originales.

### `/calls/{callId}/document-requirements`

Persistencia: `calls.calls_document_requirements`.

| Método | Ruta | Entrada | Respuesta correcta |
|---|---|---|---|
| GET | `/calls/{callId}/document-requirements` | Consulta paginada y filtros por sus FK | 200 PageResponse de resumen |
| GET | `/calls/{callId}/document-requirements/{id}` | id y padre | 200 detalle |
| POST | `/calls/{callId}/document-requirements` | Create indicado abajo | 201 detalle y Location |
| PUT | `/calls/{callId}/document-requirements/{id}` | Update indicado abajo | 200 detalle |
| DELETE | `/calls/{callId}/document-requirements/{id}` | Sin cuerpo | 204, eliminación lógica si no tiene dependencias vigentes |
| PATCH | `/calls/{callId}/document-requirements/{id}/restore` | Sin cuerpo | 204, inactivo y oculto |

Create: `documentTypeId`, `title`, `workflowStage`, `isRequired`. Los identificadores de padre incluidos en la ruta se omiten del cuerpo. Campo NOT NULL sin DEFAULT en el diccionario = requerido; NULL = opcional; DEFAULT = puede omitirse al crear. Update usa los mismos campos editables, exige todos los requeridos y admite null solo en los opcionales; no mueve el padre. `notes` y `displayOrder` se admiten en recursos editables, salvo restricciones de historial.

Detalle interno: campos persistidos del recurso en camelCase, excepto secretos, rutas físicas, `storageKey` y snapshot crudo; incluye `id`, referencias, auditoría y estado. Resumen: `id`, nombre/título/descripción identificadora, FK y estado; excluye textos extensos, snapshot y notas. Las respuestas históricas conservan referencias a versiones originales.

## Reglas de negocio

1. Código normalizado y único incluso entre eliminadas; opensAt < closesAt. Ventana abierta: opensAt <= ahora UTC < closesAt.
2. Consulta pública solo activa, visible, no eliminada y con organización/tipo válidos para publicación. Detalle público filtra también requisitos inactivos/ocultos y omite notes.
3. Alta conserva comportamiento actual: activa y oculta; publicación explícita por PATCH visibility.
4. Los requisitos se congelan al existir postulaciones vigentes. Bloquear la convocatoria tanto para modificar requisitos como para crear la primera postulación; una comprobación separada no evita carreras.
5. No cambiar organización/tipo ni eliminar convocatoria con postulaciones vigentes. Tipos se inicializan por seed; no crear ni ampliar CRUD de call-types.
6. workflowStage admite application, submission, academic_authorization, progress y closure. isRequired determina obligatoriedad documental, no una validación automática de requisitos narrativos.

## Operaciones adicionales

| Método | Ruta | Entrada | Salida |
|---|---|---|---|
| GET | `/calls/open` | PageQuery, organizationId, callTypeId, statusId | 200 lista pública |
| GET | `/calls/options` | Sin cuerpo | 200 OptionResponse de abiertas |
| GET | `/public/calls/{id}` | id | 200 convocatoria y requisitos publicables |
| PATCH | `/calls/{id}/active` | {isActive: boolean} | 204 |
| PATCH | `/calls/{id}/visibility` | {isVisible: boolean} | 204 |
| PATCH | `/calls/{callId}/requirements/{id}/active` o `/visibility` | Boolean de la operación | 204 |
| PATCH | `/calls/{callId}/document-requirements/{id}/active` o `/visibility` | Boolean de la operación | 204 |

Detalle privado existente devuelve `{call, requirements, documentRequirements}`; conservarlo. Listado admite statusId 1=inactiva, 2=programada, 3=abierta, 4=cerrada. El estado de recepción es calculado, no catálogo persistido. Las rutas públicas nuevas son propuesta; `/calls/{id}` actual debe protegerse antes de usarse para administración.

## Criterios de aceptación

| Caso | Acción | Resultado |
|---|---|---|
| 04-AC01 | Consultar en el instante exacto de cierre | No aparece abierta |
| 04-AC02 | Crear convocatoria válida | 201, activa y oculta |
| 04-AC03 | Modificar requisitos después de postular | 409 |
| 04-AC04 | Consultar convocatoria oculta desde ruta pública | 404 |
| 04-AC05 | Dos operaciones simultáneas: primer registro y edición de requisitos | Orden serializado, no se modifica tras postulación |

Para cada ruta anidada: un id de otro padre devuelve 404; usuario sin credenciales devuelve 401 en rutas privadas; actor autenticado sin permiso devuelve 403; entrada inválida devuelve 400; conflicto de integridad o transición devuelve 409. No debe existir escritura parcial después de un rechazo. Verificación manual por Swagger y consultas PostgreSQL; automatización pausada.
