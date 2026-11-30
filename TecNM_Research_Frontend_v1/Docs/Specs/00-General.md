# Comportamiento común del frontend

Aplicar la [especificación de homologación visual](11-Homologacion-visual.md) para el diseño y la interacción.

## Navegación y acceso

Vue 3 con Composition API, Vue Router, Pinia para la sesión y el cliente HTTP de `src/services/api.js`. Organizar vistas y componentes por módulo. Usar el diseño institucional y los controles comunes existentes para tablas, paginación, confirmación y selección. Mostrar textos de interfaz en español de México.

- Público: convocatorias, proyectos y productos publicados, con navegación directa sin sesión. Las pantallas públicas consultan exclusivamente las proyecciones públicas.
- Interno: `/dashboard` como inicio. Mostrar accesos a las pantallas disponibles según sesión, permisos exactos y ámbito conocido. Una ruta interna directa aplica las mismas comprobaciones que el menú. Las vistas administrativas se agrupan bajo `/gestion`.
- Consumir `GET /api/v1/session/me` según [autenticación](00-Autenticacion.md). Aplicar la [matriz de acceso](../../../TecNM_Research_Backend_v1/Docs/Specs/01-Identidad-permisos.md) y la política del módulo. Si ambas exigen rol y permiso, comprobar ambos. La API decide el acceso al recurso y cada mutación.
- Una cuenta pendiente de permisos conserva acceso a las rutas públicas. Peticiones privadas con 401 siguen el flujo de sesión. Las mutaciones incluyen CSRF y requieren confirmación del servidor.

En los demás documentos de esta carpeta, las rutas de pantalla corresponden a Vue. Las rutas que aparecen acompañadas de métodos HTTP son relativas a `/api/v1`.

## Listados, formularios y estados

1. Usar la paginación y filtros definidos en [00-General del backend](../../../TecNM_Research_Backend_v1/Docs/Specs/00-General.md). Mantener filtros, búsqueda y página en la URL cuando sean compartibles y carezcan de datos personales. Regresar a la primera página al cambiar filtros, descartar respuestas de consultas anteriores y distinguir «Sin registros» de «Sin resultados». Si una baja deja la página vacía, recargar la última página válida.
2. Tomar campos, requeridos, formatos y longitudes del contrato del módulo. Controles etiquetados, errores por campo y aviso general cuando corresponda. Conservar datos ingresados ante errores recuperables. Avisar al abandonar un formulario modificado. Mostrar fechas sin alterar el día y presentar instantes con zona identificable. Mantener precisión decimal en importes.
3. Enviar una sola solicitud mientras la acción está pendiente. Confirmar bajas, retiros, finalizaciones y decisiones con nombre del recurso y consecuencia visible. Usar la respuesta 201/200 para mostrar el detalle actualizado y volver a consultar tras 204. Si se pierde la respuesta de una mutación, consultar el estado antes de ofrecer un reintento manual.
4. Mostrar carga inicial, guardado, vacío, error y reintento. 400: asociar errores del servidor con campos. 403: conservar sesión y mostrar acceso restringido. 404: recurso no disponible. 409: explicar el conflicto comunicado por la API y recargar datos relacionados. 413: informar el límite del archivo. Red/5xx: informar indisponibilidad con reintento explícito.
5. Navegación por teclado, foco visible y retorno del foco al cerrar un diálogo. Llevar el foco al error de formulario o al encabezado tras un cambio de vista. Comunicar estados con texto, incluso cuando se utilicen colores. Archivos y datos sensibles permanecen fuera del almacenamiento del navegador.

## Selectores y dependencias

Mostrar nombre o código institucional de una referencia y enviar su ID al guardar. Obtener opciones desde lecturas autorizadas del API, limitadas al ámbito y a valores seleccionables. En detalle histórico, conservar la etiqueta de referencias que ya no se pueden seleccionar. Reusar las lecturas existentes de tipos de convocatoria, tipos documentales y otros recursos. Consultar las [dependencias de selectores](10-Implementacion-y-aceptacion.md#contratos-de-integración-para-vue) cuando una lectura esté limitada a administración. Para personas, devolver solo la identificación mínima que necesita el formulario. La inicialización se rige por [11](../../../TecNM_Research_Backend_v1/Docs/Specs/11-Inicializacion-catalogos.md).

Usar las lecturas acotadas de [13](../../../TecNM_Research_Backend_v1/Docs/Specs/13-Lecturas-para-interfaz.md) cuando se implementen los selectores, enlaces y bandejas que dependen de ellas. Las decisiones D02–D10 conservan el estado indicado en [DECISIONES](../../../TecNM_Research_Backend_v1/Docs/Specs/DECISIONES.md).

## Aceptación transversal

- Probar cada pantalla con usuario autorizado, usuario sin permiso y acceso directo por URL. Para recursos privados, probar una cuenta con el mismo rol y sin relación con el registro.
- Verificar teclado, dispositivo estrecho, recarga con filtros, respuestas fuera de orden y doble clic. Comprobar que 403/409 y una interrupción de red conservan el formulario cuando corresponde y que una mutación incierta no se reenvía automáticamente.
- Validar cada flujo de pantalla con su API y datos de ensayo. Registrar la evidencia por módulo, incluida cualquier dependencia pendiente.
