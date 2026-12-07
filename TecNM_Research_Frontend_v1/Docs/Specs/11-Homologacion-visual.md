# Homologación visual con Residencias

Investigación y Residencias forman parte de la plataforma TecNM Monclova. El directorio de [Estudiantes de Residencias](../../../RTecNM_V2_Frontend/src/views/students/StudentsView.vue) y el de [Empresas](../../../RTecNM_V2_Frontend/src/views/companies/CompaniesView.vue) son las referencias para listados. Aplicar los patrones a Investigación con sus rutas, permisos y contratos de API.

| Elemento | Patrón |
|---|---|
| Identidad | Usar Montserrat, los logotipos institucionales y los tokens de `tecnm-theme.css`. Usar las clases de `main.css` para controles, superficies y navegación. |
| Cabecera | Situar título y subtítulo contextual en `tecnm-actions-bar`, con las acciones principales alineadas en `tecnm-page-actions`. La tarjeta de contenido queda debajo y aprovecha el ancho del contenedor institucional. |
| Listados | Usar `TecnmTableToolbar` para búsqueda y filtros. Colocar las filas alternadas en `tecnm-table-responsive` con encabezado fijo, desplazamiento dentro del contenedor y `TecnmPagination` debajo. Mantener visibles los estados de carga, vacío y error. Ordenar por columna cuando el contrato permita ordenar la colección completa. |
| Acciones | Usar las variantes institucionales primaria, secundaria, positiva y de peligro según su efecto. Usar el tamaño compacto para acciones por fila. Abrir la ficha desde su enlace. Confirmar las acciones de riesgo antes de enviarlas. |
| Formularios | Usar etiquetas, `tecnm-form-control`, `tecnm-form-grid` y acciones al final. Abrir altas y ediciones breves en el diálogo institucional. Usar página propia para el alta del proyecto. Editar la propuesta en su ficha y mantener en contexto la captura de archivos y trámites. Conservar datos ante errores recuperables y confirmar el descarte de cambios. |
| Estados y fechas | Usar `TecnmBadge` con etiqueta textual para activación, visibilidad, vigencia y estados de trámite. Mostrar fechas como `DD/NombreMes/YYYY`. En instantes de Investigación, conservar hora y zona CDMX. |
| Navegación | Usar barra azul institucional, enlaces activos y grupos desplegables en escritorio. En pantallas estrechas, abrir el menú con un botón y expandir los grupos dentro de la lista. Conservar el acceso público de Investigación y mostrar los enlaces privados según permisos. |

## Criterios de aceptación

- En los listados de Estudiantes y Proyectos de Investigación, comprobar que la cabecera y la tarjeta de tabla siguen el patrón de Residencias. La búsqueda, los filtros, los enlaces al expediente y el paginador conservan sus resultados.
- En una pantalla estrecha, abrir el menú, identificar la ruta activa y desplazar una tabla ancha dentro de su contenedor. La cabecera y acciones se adaptan al espacio.
- Abrir un alta breve con teclado, comprobar foco y cierre, y regresar al control que abrió el diálogo. Probar la cancelación de una edición modificada y la confirmación de una baja.
- Comprobar las etiquetas de estado y el formato de fecha. Verificar el acceso público y los enlaces de trabajo con la sesión de pruebas.

Mostrar una etiqueta encima del buscador en los filtros. Las acciones reutilizan íconos Lucide con nombre accesible y ayuda al pasar el puntero. Las fechas con hora muestran primero la fecha y después la hora con la indicación CDMX. Una fecha de calendario ocupa un renglón.
