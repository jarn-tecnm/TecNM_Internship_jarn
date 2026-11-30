# Consulta pública, reportes y auditoría

Contrato: [12. Consulta, auditoría y operación](../../../TecNM_Research_Backend_v1/Docs/Specs/12-Consulta-auditoria-despliegue.md).

| Pantalla Vue | Lecturas y acciones |
|---|---|
| `/consulta/proyectos` | GET `/public/projects`, filtros por organización, línea, año y búsqueda. Mostrar título, identificación y datos expresamente autorizados en el resumen público. |
| `/consulta/proyectos/:id` | GET `/public/projects/{id}`. Mostrar únicamente el detalle de la proyección pública y sus relaciones documentales publicadas. Descargar con GET `/public/projects/{projectId}/documents/{id}/download`, donde `id` corresponde a la relación documental. |
| `/consulta/productos` y `/consulta/productos/:id` | GET `/public/outputs` y GET `/public/outputs/{id}`. Filtrar por tipo, investigador y año cuando estén disponibles. Presentar los datos publicados del producto y su referencia a proyecto si la API la incluye. |
| `/proyectos/:id` | Mostrar resumen privado de GET `/projects/{id}/summary` cuando exista, con las secciones que el servidor autorice para la sesión. |
| `/gestion/reportes` | Exportación privada desde GET `/exports/projects`, con filtros del listado interno y selector XLSX/PDF. Requiere `reports.export` y ámbito de lectura. Mostrar progreso, resultado de descarga o error. Aplicar los filtros a la exportación completa que realiza el servidor. |
| `/gestion/auditoria` | Visor administrativo paginado de GET `/audit-logs`. Filtros por proyecto, entidad, actor y rango temporal. Mostrar acción, entidad, actor y fecha, con detalle de cambios autorizado y saneado. Presentar valores como texto. |

La publicación respeta D08. La búsqueda y el detalle público permanecen disponibles sin sesión; los recursos retirados devuelven 404. Mantener fuera del DTO y de la interfaz públicos los datos de contacto privados, notas, expedientes congelados, finanzas y auditoría. En espacios privados, mostrar el error de una descarga o exportación a partir de la respuesta autorizada. La comprobación de salud corresponde a operación.

## Aceptación

- Un visitante puede filtrar proyectos y productos y descargar un documento publicado. Ocultar el proyecto o la relación documental invalida el acceso directo público.
- Verificar que el JSON público y la página carecen de información interna. El enlace público no usa un ID de archivo para omitir la autorización de la relación.
- El archivo exportado respeta filtros y ámbito. Revocar `reports.export` impide descargar. El visor registra acciones confirmadas y rechaza usuarios ajenos al ámbito administrativo.
