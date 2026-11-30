# Cuerpos académicos

Contrato: [03. Cuerpos académicos](../../../TecNM_Research_Backend_v1/Docs/Specs/03-Cuerpos-academicos.md).

- `/cuerpos-academicos`: listado administrativo paginado de GET `/academic-groups`, con búsqueda y filtros admitidos. Mostrar identificación, organización, nivel actual y estado cuando figuren en el DTO.
- `/cuerpos-academicos/:id`: ficha administrativa, integrantes con periodos y liderazgo e historial de consolidación. Consultar por separado GET `/academic-groups/{id}/members` y GET `/academic-groups/{id}/level-history`. Diferenciar integrantes vigentes e históricos por sus periodos y presentar el nivel vigente según la respuesta del servidor.
- Administración: alta, edición, baja y restauración del cuerpo según contrato; añadir o editar integrantes y cerrar el periodo mediante el campo de fin acordado. Mostrar investigador, rol y fechas en el formulario. Agregar consolidación como nueva entrada del historial con los campos que admite la API.
- En el detalle privado del proyecto, el responsable puede consultar y vincular cuerpos por `/projects/{projectId}/academic-groups` y utilizar las acciones de baja o restauración de la relación según el contrato. Un lector autorizado consulta los vínculos.

## Aceptación

- Registrar un integrante, cerrar su periodo y comprobar que aparece en el historial después de recargar. Una superposición rechazada conserva datos y refresca la lista para resolver el conflicto.
- Registrar un nivel de consolidación y comprobar que se conserva el nivel anterior en el historial. Verificar denegación de escrituras desde una cuenta de consulta.
- Desvincular un cuerpo de un proyecto conserva el cuerpo y sus integrantes.
