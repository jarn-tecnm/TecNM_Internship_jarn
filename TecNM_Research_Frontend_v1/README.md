# Frontend de Investigación · TecNM Monclova

Aplicación Vue 3, Vite, Pinia y Vue Router para capturar, tramitar y consultar proyectos de Investigación. Consume la API de Research con Axios a través de \`/api\` en el mismo origen.

- [Especificaciones de interfaz](Docs/Specs/README.md)
- [Orden de implementación y criterios de aceptación](Docs/Specs/10-Implementacion-y-aceptacion.md)
- [Configuración HTTPS y acceso de pruebas](../TecNM_Research_Backend_v1/Docs/AuthenticationSetup.md)

## Desarrollo local

Con el backend HTTPS de Research en el puerto 7185, instala dependencias con \`npm ci\`. Define \`RESEARCH_HTTPS_CERT\` y \`RESEARCH_HTTPS_KEY\` en la terminal del frontend siguiendo la guía de configuración. Ejecuta \`npm run dev\` y abre \`https://localhost:5085/auth/login\`.

Usa \`npm test\` para las pruebas del cliente y \`npm run build\` para verificar la compilación de producción. Para ver qué pantallas están conectadas actualmente, consulta [el enrutador](src/router/index.js).
