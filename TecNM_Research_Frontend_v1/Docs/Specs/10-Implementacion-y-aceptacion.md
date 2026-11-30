# Implementación y aceptación del frontend de Research

Esta guía parte del backend publicado en `8b47038` y de las rutas Vue actualmente enrutadas de acceso, inicio y plantillas. Complementa las especificaciones de pantalla con el orden de entrega y los casos que deben funcionar al conectar Vue con la API.

## Secuencia de entrega

| Orden | Entrega | Resultado verificable |
|---|---|---|
| 1 | Acceso, navegación y componentes comunes | Continuar con LoginControl o con el acceso de pruebas según las opciones del servidor. Rutas públicas y privadas navegables, menú por permisos y formularios con estados, validación y confirmaciones comunes. |
| 2 | Referencias, personas, cuerpos y convocatorias | Una persona encuentra y consulta su perfil. Administración mantiene registros y requisitos. Un visitante consulta las convocatorias publicadas. |
| 3 | Proyectos, equipo, plan y documentos | Capturar un proyecto con responsable inicial, gestionar participantes, registrar objetivos, hitos y actividades, y adjuntar una segunda versión de un archivo. |
| 4 | Presupuesto, gastos, fondos y productos | Capturar y editar partidas y fuentes, consultar totales del servidor y registrar productos con sus autorías y documentos. |
| 5 | Postulaciones, envíos, comités y resoluciones | Postular, adjuntar requisitos, enviar al comité, abrir un expediente congelado, dictaminar desde la bandeja propia y registrar una resolución con oficio. |
| 6 | Consulta pública, reportes y auditoría | Consultar y descargar recursos publicables con la política activa. Exportar con filtros y consultar auditoría con rol administrativo. |

Conectar en cada entrega sus rutas de Vue, enlaces directos y acceso desde el inicio o desde el recurso padre. En detalle de proyecto mantener secciones enlazables para equipo, plan, documentos, finanzas, productos, postulaciones y envíos. Cada sección carga su propia colección al abrirse.

## Contratos de integración para Vue

Las rutas siguientes son relativas a `/api/v1`. Desde el cliente Axios existente, cuyo `baseURL` es `/api`, se llaman con prefijo `/v1`. Los documentos por módulo detallan campos, acciones y validaciones.

| Flujo | Operaciones del backend |
|---|---|
| Acceso y sesión | GET `/session/options`, GET `/session/me`, GET `/session/csrf`, POST `/session/test-login` en Development, POST `/session/logout` y `/session/logout-all`. GET `/session/start` inicia navegación completa al portal. |
| Perfil y catálogos | GET `/profiles/me`, GET `/users/{id}`, GET `/reference-data/{catalog}/options`. Opciones existentes de tipo por GET `/call-types/options` y `/document-types/options`. |
| Personas y cuerpos | GET/POST `/researchers`, `/students` y `/academic-groups`. Cada detalle y colección anidada usa el ID de su recurso. |
| Convocatorias | GET `/calls/open` y `/public/calls/{id}` para público. Gestión con `/calls`, `/calls/{callId}/requirements` y `/calls/{callId}/document-requirements`. GET `/calls/options` para administración. |
| Proyectos y plan | GET/POST `/projects`, GET `/projects/{id}/summary`, GET `/projects/{id}/work-plan` y POST `/projects/{projectId}/lead-changes`. Las colecciones de objetivos, hitos y actividades se abren por su padre. GET `/activities/{id}/current-status` puede responder JSON `null`. |
| Carga y asociación | POST `/documents` en multipart. Después, POST `/projects/{ownerId}/documents` o la colección análoga del propietario. GET privado `/projects/{ownerId}/documents/{id}/download` descarga por relación. GET `/document-templates/versions/{code}` consulta versiones. |
| Finanzas, productos y autores | GET `/projects/{id}/financial-summary`. Partidas, fuentes y productos bajo `/projects/{projectId}`. Gastos bajo `/budget-items/{budgetItemId}/expenses` y autores bajo `/outputs/{outputId}/authors`. |
| Postulaciones y envíos | GET/POST `/projects/{projectId}/applications` y `/projects/{projectId}/submissions`. GET `/submissions/{id}/snapshot`, GET `/submissions/{submissionId}/documents/{id}/download`, PATCH `/submissions/{id}/processing-status`. |
| Dictámenes y resoluciones | GET `/reviews/assigned`, POST `/reviews/{id}/complete`, GET `/submissions/for-decision`, POST `/submissions/{submissionId}/academic-decisions` y GET `/submissions/{submissionId}/academic-decisions/current`. |
| Consulta y auditoría | GET `/public/projects`, GET `/public/outputs`, GET `/public/projects/{projectId}/documents/{id}/download`, GET `/exports/projects` y GET `/audit-logs`. |

Para selectores, distinguir las características de cada API. Los catálogos genéricos devuelven un `PageResponse` con `id`, `label` y `code`. Las opciones de tipos que ya existían devuelven una lista con `id`, `code` y `name`. Adaptar la respuesta en el cliente del módulo. Para elegir convocatorias desde una cuenta investigadora que no puede usar `/calls/options`, usar `/calls/open` y mostrar la ventana de recepción. El backend valida nuevamente los IDs al guardar.

Cuando una pantalla necesite elegir un recurso cuya colección sea administrativa, probar primero la lectura con el actor real. Actualmente los directorios de personas, cuerpos y comités tienen lecturas reservadas a administración. Un selector de comité o participante que deba usar una cuenta no administrativa requiere una lectura de opciones autorizada para ese flujo. Registrar el caso como dependencia de API y mantener la acción disponible para los roles con acceso comprobado. Evitar cargar un padrón privado o pedir al usuario que escriba un ID opaco.

## Políticas que se configuran por ambiente

| Función | Comportamiento de interfaz |
|---|---|
| Asignación de roles | La lectura administrativa de asignaciones existe. Mostrar alta y revocación solo cuando el entorno haya habilitado `ResearchAccess__ManageRoleAssignments`. No mostrar opciones para modificar la propia asignación ni para otorgar o revocar el rol administrador. |
| Registro de estados | Mostrar historial y estado actual. Habilitar «Registrar cambio» cuando se haya activado `ResearchWorkflow__EnableStatusChanges`. Los IDs de estado se consultan por catálogo y el servidor valida la operación. |
| Proyectos y productos públicos | `ResearchPublication__Enabled` viene apagado. Con la política apagada, los listados son vacíos y los detalles devuelven 404. Con política activa, presentar solo lo que devuelven los recursos públicos. Las convocatorias publicadas tienen sus propias reglas. |

El backend de referencia todavía expone opciones de autenticación, sin un endpoint de capacidades de estas políticas de negocio. En la primera implementación, usar configuración pública de la interfaz, desactivada por defecto y coordinada con el entorno del backend. La API conserva la autorización al usar el menú o enlaces directos. Un rechazo del backend se muestra sin perder el formulario ni la sesión.

## Verificación de la entrega

| Caso | Resultado observable |
|---|---|
| Acceso y sesión | Login de pruebas solo cuando se anuncia, retorno a una vista interna admitida, recarga con sesión vigente y cierre local confirmado. El ingreso institucional se verifica aparte con un portal real. |
| Separación de permisos | Comparar administración, investigador responsable, participante, revisor asignado y autoridad académica. Un usuario con el mismo rol y sin relación con el recurso tampoco obtiene el expediente por URL. La cuenta de pruebas administradora no sustituye al revisor asignado ni al rol académico. |
| Captura y envío | Alta de proyecto con responsable, planificación, presupuesto, documentos y postulación. Tras el envío, otra edición del proyecto y otra versión del archivo conservan la propuesta y el binario fijados en el manifiesto. |
| Flujos independientes | Dictamen final de solo lectura. Registrar resolución aun si falta dictamen favorable cuando el actor y el oficio sean válidos. Mostrar estado del proyecto, tramitación, dictamen y decisión por separado. |
| Carga y recuperación | Mostrar 413, carga correcta con asociación fallida, conflicto 409 y desconexión. Retener temporalmente el ID de archivo ya cargado. Consultar el estado ante respuesta incierta antes de repetir. |
| Consulta y exportación | Validar acceso anónimo a convocatorias publicadas, filtros y descargas conforme a la política. XLSX y PDF usan el ámbito del listado privado y las descargas conservan un nombre legible. |
| Navegación y accesibilidad | Validar enlaces directos, recarga, teclado, foco al abrir y cerrar diálogos y legibilidad en resolución estrecha. |

Verificar `npm test` y `npm run build`, además del recorrido en navegador contra Research con PostgreSQL de prueba. Registrar cada recorrido ejecutado y los pendientes de configuración o de API.
