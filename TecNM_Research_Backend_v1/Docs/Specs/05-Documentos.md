# Archivos, versiones y plantillas

Estado: especificación propuesta para implementación; reglas extraídas del SQL se identifican expresamente. No certifica una funcionalidad ejecutada.

## Alcance y datos

- `files.c_document_templates`.
- `files.documents`.

Los campos exactos, nulabilidad, límites y referencias están en [90-Diccionario-esquema.md](90-Diccionario-esquema.md). Se aplican [00-General.md](00-General.md) y [01-Identidad-permisos.md](01-Identidad-permisos.md).

## Permisos

Carga: usuario autenticado habilitado para editar su proceso. Listado global/referencias: administración; resto limitado al propietario/participante/revisor asignado según proceso. Descarga pública solo a través de una relación expresamente publicable.

## Contratos de recursos

Todas las rutas se anteponen con `/api/v1`. Los nombres JSON son camelCase. Solo se implementan los métodos enumerados; la existencia de una tabla no autoriza un CRUD.

### `/documents`

Persistencia: `files.documents`.

| Método | Ruta | Entrada | Respuesta correcta |
|---|---|---|---|
| GET | `/documents` | Consulta paginada y filtros por sus FK | 200 PageResponse de resumen |
| GET | `/documents/{id}` | id y padre | 200 detalle |

Solo lectura por estas rutas; no hay contrato Create/Update genérico.

Detalle interno: campos persistidos del recurso en camelCase, excepto secretos, rutas físicas, `storageKey` y snapshot crudo; incluye `id`, referencias, auditoría y estado. Resumen: `id`, nombre/título/descripción identificadora, FK y estado; excluye textos extensos, snapshot y notas. Las respuestas históricas conservan referencias a versiones originales.

### `/document-templates`

Persistencia: `files.c_document_templates`.

| Método | Ruta | Entrada | Respuesta correcta |
|---|---|---|---|
| GET | `/document-templates` | Consulta paginada y filtros por sus FK | 200 PageResponse de resumen |
| GET | `/document-templates/{id}` | id y padre | 200 detalle |

Create: `code`, `name`, `originalFileName`, `mediaType`, `sizeBytes`, `isCurrent`. Los identificadores de padre incluidos en la ruta se omiten del cuerpo. Campo NOT NULL sin DEFAULT en el diccionario = requerido; NULL = opcional; DEFAULT = puede omitirse al crear. Update usa los mismos campos editables, exige todos los requeridos y admite null solo en los opcionales; no mueve el padre. `notes` y `displayOrder` se admiten en recursos editables, salvo restricciones de historial.

Detalle interno: campos persistidos del recurso en camelCase, excepto secretos, rutas físicas, `storageKey` y snapshot crudo; incluye `id`, referencias, auditoría y estado. Resumen: `id`, nombre/título/descripción identificadora, FK y estado; excluye textos extensos, snapshot y notas. Las respuestas históricas conservan referencias a versiones originales.

## Reglas de negocio

1. SQL: files.documents es inmutable incluso para borrado lógico. PUT/DELETE de documents devuelven 409. Cambiar contenido requiere cargar otro archivo y otra versión en su propietario.
2. Carga multipart: documentTypeId, file, displayOrder opcional y notes opcional. uploadedBy proviene del actor autenticado; nombre seguro, tamaño y SHA256 se calculan en servidor; no aceptar rutas del cliente.
3. PDF, PNG, JPG/JPEG, DOCX, XLSX; verificar firma/contenido. Archivo >0 y <=30 MiB. Ajustar límite total multipart/proxy con margen para un archivo de 30 MiB; hoy hay 30 MiB global y 32 MiB por acción, brecha por resolver.
4. SQL: versiones se agrupan por propietario, título normalizado y tipo documental; una sola vigente entre no eliminadas. Numeración creciente asignada bajo bloqueo del grupo.
5. Cambiar vigencia desmarca anterior e inserta/selecciona nueva en una transacción. No actualizar contenido de versiones ya registradas; conservar las fijadas en envíos.
6. storageKey nunca se publica ni se usa como URL pública. Descarga exige acceso al contexto propietario; isVisible del archivo por sí solo no concede acceso.
7. Plantillas existentes son infraestructura documental, pero su administración se difiere por su carácter de catálogo. Conservar su código existente sin ampliarlo; definir carga inicial real en 11-Inicializacion-catalogos.md.
8. Si falla persistencia tras guardar binario, registrar huérfano para conciliación; no borrar archivos en confirmaciones de commit ambiguas. No afirmar que datos DEMO equivalen a archivos físicos.

## Contratos adicionales

| Método | Ruta | Entrada | Salida |
|---|---|---|---|
| POST | `/documents` | multipart descrito arriba | 201 DocumentResponse y Location |
| GET | `/documents/{id}/download` | id | 200 binario, Content-Disposition y nosniff; 404 si falta físico |
| GET | `/documents/{id}/references` | id | 200 contadores por propietario autorizados |
| PUT, DELETE | `/documents/{id}` | Cualquier intento de mutación | 409 |
| GET | `/document-templates/versions/{code}` | PageQuery | 200 versiones accesibles |
| GET | `/document-templates/{id}/download` | id | 200 binario si accesible |

No se solicitan nuevos endpoints de escritura para tipos ni plantillas. Los ya existentes permanecen inventariados, sin declararlos nuevos entregables. Para vinculación de archivos a procesos aplicar el contrato de asociación en 00-General.md a cada tabla *_documents, salvo submissions_documents que solo se crea por trigger.

## Criterios de aceptación

| Caso | Acción | Resultado |
|---|---|---|
| 05-AC01 | Subir archivo válido con actor activo | 201, metadata y hash calculados |
| 05-AC02 | Subir extensión PDF con contenido distinto | 400 |
| 05-AC03 | Subir archivo mayor a 30 MiB | 413 |
| 05-AC04 | PUT o DELETE sobre archivo existente | 409, permanece intacto |
| 05-AC05 | Descargar archivo de proyecto ajeno por id | 403 o 404 según ocultamiento de recurso |
| 05-AC06 | Consultar referencias de un documento de envío | Conteo desde submissions_documents y projects_documents, sin duplicar aplicaciones |

Para cada ruta anidada: un id de otro padre devuelve 404; usuario sin credenciales devuelve 401 en rutas privadas; actor autenticado sin permiso devuelve 403; entrada inválida devuelve 400; conflicto de integridad o transición devuelve 409. No debe existir escritura parcial después de un rechazo. Verificación manual por Swagger y consultas PostgreSQL; automatización pausada.
