# Convocatorias y requisitos

Contrato: [04. Convocatorias](../04-Convocatorias.md).

| Pantalla Vue | Comportamiento |
|---|---|
| `/convocatorias` | Consulta pública paginada con GET `/calls/open`. Mostrar nombre, organización, tipo y ventana de postulación según DTO. Filtros por texto, organización, tipo y estado cuando la API los acepte. |
| `/convocatorias/:id` | GET `/public/calls/{id}`. Mostrar descripción pública, fechas, requisitos generales y documentos requeridos por etapa a partir de la proyección pública. |
| `/gestion/convocatorias` | Listado privado GET `/calls`. Alta, edición y baja lógica en el ámbito otorgado. Mostrar estado, activación y visibilidad con sus etiquetas propias. |
| `/gestion/convocatorias/:id` | Editar datos de convocatoria y administrar `/calls/{callId}/requirements` y `/calls/{callId}/document-requirements` en secciones independientes. Mostrar texto del requisito o tipo documental, etapa, obligatoriedad y demás campos del DTO. |

Validar fechas y cantidades según contrato. Usar acciones explícitas para activar, desactivar, mostrar, ocultar o restaurar, cuando la ruta las admita. Si una convocatoria o requisito está bloqueado por el flujo de postulación, mostrar el conflicto informado por la API y recargar. La selección de una convocatoria desde una postulación usa GET `/calls/options`.

## Aceptación

- Crear convocatoria, agregar requisitos de ambos tipos y verificar su consulta desde administración. La consulta pública presenta únicamente los campos y requisitos publicados.
- Ocultar una convocatoria y comprobar que el enlace público directo ya no la muestra. Restaurar una convocatoria eliminada conserva su estado inactivo y oculto.
- Simular un cambio de ventana o requisitos durante la edición y comprobar el tratamiento del rechazo del servidor.
