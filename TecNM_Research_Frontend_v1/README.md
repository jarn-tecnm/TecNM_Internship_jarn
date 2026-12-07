# Frontend de Investigación · TecNM Monclova

Aplicación Vue 3, Vite, Pinia y Vue Router para capturar, tramitar y consultar proyectos de Investigación. Consume la API de Research con Axios a través de \`/api\` en el mismo origen.

- [Especificaciones de interfaz](Docs/Specs/README.md)
- [Orden de implementación y criterios de aceptación](Docs/Specs/10-Implementacion-y-aceptacion.md)
- [Configuración HTTPS y acceso de pruebas](../TecNM_Research_Backend_v1/Docs/AuthenticationSetup.md)

## Desarrollo local

Arranca la API de Investigación con el perfil `ResearchHttp`. Instala dependencias con `npm ci`, ejecuta `npm run dev` y abre `http://localhost:5085/auth/login`. Vite apunta al backend en `http://127.0.0.1:5186`. Si cambias ese puerto, copia `.env.example` a `.env.local` y ajusta `RESEARCH_BACKEND_URL`. Las variables de terminal tienen prioridad. Reinicia Vite si editas el archivo.

Para configurar las cuentas, el correo y el código de acceso, consulta la [guía de acceso local del backend](../TecNM_Research_Backend_v1/README.md#acceso-local-de-research).

Usa \`npm test\` para las pruebas del cliente y \`npm run build\` para verificar la compilación de producción. Para ver qué pantallas están conectadas actualmente, consulta [el enrutador](src/router/index.js).

El inicio público está en `/convocatorias`. Después de iniciar sesión, `/dashboard` muestra los accesos según el rol y los permisos de la cuenta.

Las acciones de asignación de roles y registro de estados se habilitan respectivamente con `VITE_RESEARCH_MANAGE_ROLE_ASSIGNMENTS=true` y `VITE_RESEARCH_ENABLE_STATUS_CHANGES=true`. Configura las opciones correspondientes del backend, `ResearchAccess__ManageRoleAssignments` y `ResearchWorkflow__EnableStatusChanges`, en el mismo entorno. Vite lee sus valores al arrancar o compilar, por lo que requieren reiniciar el servidor de desarrollo o recompilar la aplicación.

Para verificar dictámenes y resoluciones, usa un integrante asignado con `reviews.write` y una autoridad con rol `academic_authority`, permiso `academic.authorize` y ámbito sobre el proyecto. El administrador de pruebas cubre las operaciones administrativas. Los selectores de los directorios reservados a administración necesitan lecturas autorizadas adicionales para los flujos de cuentas investigadoras. La API controla la publicación de proyectos y productos mediante `ResearchPublication__Enabled`.

## Gestión de catálogos

Con una sesión de administrador, abre **Gestión → Catálogos**. Selecciona un catálogo para agregar registros, cambiar nombres y desactivar opciones. Para consultar la bitácora de esas operaciones, abre **Gestión → Auditoría**. Consulta las [reglas y endpoints de catálogos](../TecNM_Research_Backend_v1/Docs/Specs/15-Gestion-catalogos.md).
