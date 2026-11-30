# Archivos, versiones y plantillas

Contratos: [05. Documentos](../../../TecNM_Research_Backend_v1/Docs/Specs/05-Documentos.md) y [contrato V](../../../TecNM_Research_Backend_v1/Docs/Specs/00-General.md#contrato-v-asociaciones-documentales-versionadas).

## Carga desde un proceso

Iniciar desde la sección de archivos del propietario autorizado, por ejemplo, el proyecto o la postulación. Capturar título de la relación, tipo documental y archivo. Indicar formatos PDF, PNG, JPG/JPEG, DOCX y XLSX y límite de 30 MiB por archivo. Enviar multipart a POST `/documents` con los campos de 05 y enviar el `id` devuelto como `documentId` al asociar mediante POST a la colección del propietario. Conservar el título y el identificador devuelto mientras la vista siga activa si falló la asociación. Si su respuesta fue incierta, consultar la colección para ver si se creó la versión antes de reintentar. Informar por separado el resultado de la carga y el de la asociación.

## Consulta y descargas

- En cada colección mostrar título, tipo, versión, vigencia, visibilidad y nombre del archivo según respuesta. Una versión histórica conserva el binario original. Cambiar vigencia y visibilidad son acciones independientes mediante PATCH del contrato V cuando el proceso lo permite.
- Descargar desde la colección autorizada del propietario. Por ejemplo, GET `/projects/{projectId}/documents/{id}/download` recibe el ID de la relación. Usar el nombre seguro de `Content-Disposition` cuando esté disponible. Mostrar un error si el archivo falta o ya no está autorizado. La descarga pública usa la relación publicada. El envío usa el archivo fijado por su manifiesto y su acceso por expediente.
- `/gestion/documentos`: listado administrativo GET `/documents`, detalle y conteo de referencias autorizado en GET `/documents/{id}/references`. Presentar contenido inmutable.
- `/document-templates`: conservar el listado y descarga existentes. La consulta de versiones accesibles usa GET `/document-templates/versions/{code}`. Mostrar código, nombre y vigencia. El alcance de permisos de descarga sigue el contrato vigente.

## Aceptación

- Cargar y asociar un archivo válido, y verificar que una segunda versión conserva la primera. Un fallo de asociación con carga confirmada permite reintentar con la referencia obtenida.
- Rechazar archivo demasiado grande o inválido con mensaje en el formulario. Distinguir archivo faltante de falta de acceso mediante el resultado autorizado de la API.
- Descargar desde un envío anterior después de cambiar la versión vigente y verificar el binario fijado. Un tercero sin acceso al expediente no puede usar su enlace.
