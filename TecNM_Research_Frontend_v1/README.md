# Frontend de Investigación · TecNM Monclova

Aplicación Vue 3, Vite, Pinia y Vue Router para capturar, tramitar y consultar proyectos de Investigación. Consume la API de Research con Axios a través de \`/api\` en el mismo origen.

- [Especificaciones de interfaz](Docs/Specs/README.md)
- [Orden de implementación y criterios de aceptación](Docs/Specs/10-Implementacion-y-aceptacion.md)
- [Configuración HTTPS y acceso de pruebas](../TecNM_Research_Backend_v1/Docs/AuthenticationSetup.md)

## Desarrollo local

Con el backend HTTPS de Research en el puerto 7185, instala dependencias con \`npm ci\`. Define \`RESEARCH_HTTPS_CERT\` y \`RESEARCH_HTTPS_KEY\` en la terminal del frontend siguiendo la guía de configuración. Ejecuta \`npm run dev\` y abre \`https://localhost:5085/auth/login\`.

Usa \`npm test\` para las pruebas del cliente y \`npm run build\` para verificar la compilación de producción. Para ver qué pantallas están conectadas actualmente, consulta [el enrutador](src/router/index.js).

El inicio público está en `/convocatorias`. Después de iniciar sesión, `/dashboard` muestra los accesos según el rol y los permisos de la cuenta.

Las acciones de asignación de roles y registro de estados se habilitan respectivamente con `VITE_RESEARCH_MANAGE_ROLE_ASSIGNMENTS=true` y `VITE_RESEARCH_ENABLE_STATUS_CHANGES=true`. Configura las opciones correspondientes del backend, `ResearchAccess__ManageRoleAssignments` y `ResearchWorkflow__EnableStatusChanges`, en el mismo entorno. Vite lee sus valores al arrancar o compilar, por lo que requieren reiniciar el servidor de desarrollo o recompilar la aplicación.

Para verificar dictámenes y resoluciones, usa un integrante asignado con `reviews.write` y una autoridad con rol `academic_authority`, permiso `academic.authorize` y ámbito sobre el proyecto. El administrador de pruebas cubre las operaciones administrativas. Los selectores de los directorios reservados a administración necesitan lecturas autorizadas adicionales para los flujos de cuentas investigadoras. La API controla la publicación de proyectos y productos mediante `ResearchPublication__Enabled`.
