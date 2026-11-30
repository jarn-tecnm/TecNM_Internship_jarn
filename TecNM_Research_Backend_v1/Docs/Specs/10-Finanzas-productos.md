# Presupuesto, financiamiento, gastos y productos

Estado: especificación propuesta para implementación; reglas extraídas del SQL se identifican expresamente. No certifica una funcionalidad ejecutada.

## Alcance y datos

- `research.projects_budget_items`.
- `research.projects_budget_documents`.
- `research.projects_funding`.
- `research.projects_funding_documents`.
- `research.projects_expenses`.
- `research.projects_expenses_documents`.
- `research.research_outputs`.
- `research.research_outputs_researchers`.
- `research.research_outputs_documents`.

Los campos exactos, nulabilidad, límites y referencias están en [90-Diccionario-esquema.md](90-Diccionario-esquema.md). Se aplican [00-General.md](00-General.md) y [01-Identidad-permisos.md](01-Identidad-permisos.md).

## Permisos

Responsable del proyecto o administrador para escritura; lectura según pertenencia y permiso projects.read.

## Contratos de recursos

Todas las rutas se anteponen con `/api/v1`. Los nombres JSON son camelCase. Solo se implementan los métodos enumerados; la existencia de una tabla no autoriza un CRUD.

### `/projects/{projectId}/budget-items`

Persistencia: `research.projects_budget_items`.

| Método | Ruta | Entrada | Respuesta correcta |
|---|---|---|---|
| GET | `/projects/{projectId}/budget-items` | Consulta paginada y filtros por sus FK | 200 PageResponse de resumen |
| GET | `/projects/{projectId}/budget-items/{id}` | id y padre | 200 detalle |
| POST | `/projects/{projectId}/budget-items` | Create indicado abajo | 201 detalle y Location |
| PUT | `/projects/{projectId}/budget-items/{id}` | Update indicado abajo | 200 detalle |
| DELETE | `/projects/{projectId}/budget-items/{id}` | Sin cuerpo | 204, eliminación lógica si no tiene dependencias vigentes |
| PATCH | `/projects/{projectId}/budget-items/{id}/restore` | Sin cuerpo | 204, inactivo y oculto |

Create: `budgetCategoryId`, `description`, `quantity`, `unitCost`. Los identificadores de padre incluidos en la ruta se omiten del cuerpo. Campo NOT NULL sin DEFAULT en el diccionario = requerido; NULL = opcional; DEFAULT = puede omitirse al crear. Update usa los mismos campos editables, exige todos los requeridos y admite null solo en los opcionales; no mueve el padre. `notes` y `displayOrder` se admiten en recursos editables, salvo restricciones de historial.

Detalle interno: campos persistidos del recurso en camelCase, excepto secretos, rutas físicas, `storageKey` y snapshot crudo; incluye `id`, referencias, auditoría y estado. Resumen: `id`, nombre/título/descripción identificadora, FK y estado; excluye textos extensos, snapshot y notas. Las respuestas históricas conservan referencias a versiones originales.

### `/projects/{projectId}/funding`

Persistencia: `research.projects_funding`.

| Método | Ruta | Entrada | Respuesta correcta |
|---|---|---|---|
| GET | `/projects/{projectId}/funding` | Consulta paginada y filtros por sus FK | 200 PageResponse de resumen |
| GET | `/projects/{projectId}/funding/{id}` | id y padre | 200 detalle |
| POST | `/projects/{projectId}/funding` | Create indicado abajo | 201 detalle y Location |
| PUT | `/projects/{projectId}/funding/{id}` | Update indicado abajo | 200 detalle |
| DELETE | `/projects/{projectId}/funding/{id}` | Sin cuerpo | 204, eliminación lógica si no tiene dependencias vigentes |
| PATCH | `/projects/{projectId}/funding/{id}/restore` | Sin cuerpo | 204, inactivo y oculto |

Create: `fundingSourceId`, `applicationId`, `referenceNumber`, `requestedAmount`, `approvedAmount`, `receivedAmount`, `awardedOn`. Los identificadores de padre incluidos en la ruta se omiten del cuerpo. Campo NOT NULL sin DEFAULT en el diccionario = requerido; NULL = opcional; DEFAULT = puede omitirse al crear. Update usa los mismos campos editables, exige todos los requeridos y admite null solo en los opcionales; no mueve el padre. `notes` y `displayOrder` se admiten en recursos editables, salvo restricciones de historial.

Detalle interno: campos persistidos del recurso en camelCase, excepto secretos, rutas físicas, `storageKey` y snapshot crudo; incluye `id`, referencias, auditoría y estado. Resumen: `id`, nombre/título/descripción identificadora, FK y estado; excluye textos extensos, snapshot y notas. Las respuestas históricas conservan referencias a versiones originales.

### `/budget-items/{budgetItemId}/expenses`

Persistencia: `research.projects_expenses`.

| Método | Ruta | Entrada | Respuesta correcta |
|---|---|---|---|
| GET | `/budget-items/{budgetItemId}/expenses` | Consulta paginada y filtros por sus FK | 200 PageResponse de resumen |
| GET | `/budget-items/{budgetItemId}/expenses/{id}` | id y padre | 200 detalle |
| POST | `/budget-items/{budgetItemId}/expenses` | Create indicado abajo | 201 detalle y Location |
| PUT | `/budget-items/{budgetItemId}/expenses/{id}` | Update indicado abajo | 200 detalle |
| DELETE | `/budget-items/{budgetItemId}/expenses/{id}` | Sin cuerpo | 204, eliminación lógica si no tiene dependencias vigentes |
| PATCH | `/budget-items/{budgetItemId}/expenses/{id}/restore` | Sin cuerpo | 204, inactivo y oculto |

Create: `fundingId`, `description`, `spentOn`, `amount`, `supplierName`, `receiptNumber`. Los identificadores de padre incluidos en la ruta se omiten del cuerpo. Campo NOT NULL sin DEFAULT en el diccionario = requerido; NULL = opcional; DEFAULT = puede omitirse al crear. Update usa los mismos campos editables, exige todos los requeridos y admite null solo en los opcionales; no mueve el padre. `notes` y `displayOrder` se admiten en recursos editables, salvo restricciones de historial.

Detalle interno: campos persistidos del recurso en camelCase, excepto secretos, rutas físicas, `storageKey` y snapshot crudo; incluye `id`, referencias, auditoría y estado. Resumen: `id`, nombre/título/descripción identificadora, FK y estado; excluye textos extensos, snapshot y notas. Las respuestas históricas conservan referencias a versiones originales.

### `/projects/{projectId}/outputs`

Persistencia: `research.research_outputs`.

| Método | Ruta | Entrada | Respuesta correcta |
|---|---|---|---|
| GET | `/projects/{projectId}/outputs` | Consulta paginada y filtros por sus FK | 200 PageResponse de resumen |
| GET | `/projects/{projectId}/outputs/{id}` | id y padre | 200 detalle |
| POST | `/projects/{projectId}/outputs` | Create indicado abajo | 201 detalle y Location |
| PUT | `/projects/{projectId}/outputs/{id}` | Update indicado abajo | 200 detalle |
| DELETE | `/projects/{projectId}/outputs/{id}` | Sin cuerpo | 204, eliminación lógica si no tiene dependencias vigentes |
| PATCH | `/projects/{projectId}/outputs/{id}/restore` | Sin cuerpo | 204, inactivo y oculto |

Create: `outputTypeId`, `title`, `description`, `producedOn`, `doi`, `externalUrl`, `bibliographicCitation`. Los identificadores de padre incluidos en la ruta se omiten del cuerpo. Campo NOT NULL sin DEFAULT en el diccionario = requerido; NULL = opcional; DEFAULT = puede omitirse al crear. Update usa los mismos campos editables, exige todos los requeridos y admite null solo en los opcionales; no mueve el padre. `notes` y `displayOrder` se admiten en recursos editables, salvo restricciones de historial.

Detalle interno: campos persistidos del recurso en camelCase, excepto secretos, rutas físicas, `storageKey` y snapshot crudo; incluye `id`, referencias, auditoría y estado. Resumen: `id`, nombre/título/descripción identificadora, FK y estado; excluye textos extensos, snapshot y notas. Las respuestas históricas conservan referencias a versiones originales.

### `/outputs/{outputId}/authors`

Persistencia: `research.research_outputs_researchers`.

| Método | Ruta | Entrada | Respuesta correcta |
|---|---|---|---|
| GET | `/outputs/{outputId}/authors` | Consulta paginada y filtros por sus FK | 200 PageResponse de resumen |
| GET | `/outputs/{outputId}/authors/{id}` | id y padre | 200 detalle |
| POST | `/outputs/{outputId}/authors` | Create indicado abajo | 201 detalle y Location |
| PUT | `/outputs/{outputId}/authors/{id}` | Update indicado abajo | 200 detalle |
| DELETE | `/outputs/{outputId}/authors/{id}` | Sin cuerpo | 204, eliminación lógica si no tiene dependencias vigentes |
| PATCH | `/outputs/{outputId}/authors/{id}/restore` | Sin cuerpo | 204, inactivo y oculto |

Create: `researcherId`, `authorOrder`, `isCorrespondingAuthor`, `contribution`. Los identificadores de padre incluidos en la ruta se omiten del cuerpo. Campo NOT NULL sin DEFAULT en el diccionario = requerido; NULL = opcional; DEFAULT = puede omitirse al crear. Update usa los mismos campos editables, exige todos los requeridos y admite null solo en los opcionales; no mueve el padre. `notes` y `displayOrder` se admiten en recursos editables, salvo restricciones de historial.

Detalle interno: campos persistidos del recurso en camelCase, excepto secretos, rutas físicas, `storageKey` y snapshot crudo; incluye `id`, referencias, auditoría y estado. Resumen: `id`, nombre/título/descripción identificadora, FK y estado; excluye textos extensos, snapshot y notas. Las respuestas históricas conservan referencias a versiones originales.

## Reglas de negocio

1. SQL: quantity >0, unitCost >=0; totalAmount generado por round(quantity*unitCost,2). Usar decimal, no double y no aceptar totalAmount del cliente.
2. SQL: requested/approved/received >=0; amount del gasto >0. No imponer approved<=requested ni received<=approved sin acuerdo D07, el esquema no las establece.
3. SQL: applicationId de financiamiento opcional y del mismo proyecto. fundingId del gasto opcional y del mismo proyecto de la partida.
4. Moneda en projects.currencyId; no sumar monedas diferentes ni inventar conversiones. Resúmenes agrupados por moneda.
5. Propuesta: no eliminar partidas con gastos, ni fuentes asignadas con gastos vigentes, ni productos con documentos/autorías vigentes; evitar ocultar montos ya ejecutados sin trazabilidad.
6. Productos siempre bajo research.projects; antecedentes externos se registran con isManagedInPlatform=false, sin una segunda tabla de proyectos externos.
7. SQL: autoría enlaza investigador, orden positivo y corresponsalía. No exigir pertenencia al equipo para un coautor externo sin un requisito confirmado.
8. URL externa debe ser http/https, no se descarga desde servidor. DOI y cita se conservan sin generar bibliografía automática.

## Resúmenes y documentos

GET `/projects/{id}/financial-summary`: 200 `{projectId,currencyId,budgetTotal,requestedTotal,approvedTotal,receivedTotal,expensesTotal}`; sumar cada colección por separado antes de combinar para evitar multiplicar filas en joins. Solo registros no eliminados, con indicación separada de inactivos si se incluyen. No declarar excedentes prohibidos mientras D07 esté pendiente.

Contrato V en `/budget-items/{id}/documents`, `/funding/{id}/documents`, `/expenses/{id}/documents`, `/outputs/{id}/documents`. Cada ruta fija propietario y comprueba proyecto. Productos filtran outputTypeId, producedFrom, producedTo; autorías conservan authorOrder y contribution. Información financiera requiere lectura privada; no aparece en consulta pública.

## Restricciones adicionales verificadas en índices

SQL: un investigador activo no se duplica como autor del mismo producto; authorOrder también es único entre autores activos de ese producto. Reordenar autores debe realizarse sin dejar duplicados intermedios y en transacción. La base no limita a un solo isCorrespondingAuthor=true; no inventar esa restricción.

## Criterios de aceptación

| Caso | Acción | Resultado |
|---|---|---|
| 10-AC01 | Partida cantidad 2.5 y unitCost 10.01 | totalAmount 25.03 según round PostgreSQL |
| 10-AC02 | Gasto con financiamiento de otro proyecto | 409 |
| 10-AC03 | Financiamiento con applicationId ajena | 409 |
| 10-AC04 | Registrar producto de antecedente externo | 201 sin revisión interna obligatoria |
| 10-AC05 | Agregar orden de autor cero | 400 |
| 10-AC06 | Consultar totales de proyectos con distinta moneda | Grupos separados por currencyId |

Para cada ruta anidada: un id de otro padre devuelve 404; usuario sin credenciales devuelve 401 en rutas privadas; actor autenticado sin permiso devuelve 403; entrada inválida devuelve 400; conflicto de integridad o transición devuelve 409. No debe existir escritura parcial después de un rechazo. Verificación manual por Swagger y consultas PostgreSQL; automatización pausada.
