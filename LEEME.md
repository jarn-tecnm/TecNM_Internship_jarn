# Entrega: acceso Research con LoginControl

Implementación del flujo original del profesor. No utiliza PKCE para módulos.

## Contenido
- archivos/: los 76 archivos nuevos o modificados con sus rutas originales.
- research-logincontrol.patch: diferencia completa para aplicar con Git.
- MANIFEST.json: versión base, commits locales y SHA-256 de cada archivo.

## Cómo integrarlo (recomendado)
1. Respalda o confirma tus cambios locales y abre una terminal en la raíz de TecNM_Internship_jarn.
2. Crea una rama: `git switch -c feat/research-logincontrol` (elige otro nombre si ya existe).
3. Desde la raíz del repositorio ejecuta, usando la ruta real del patch:

   git apply --check /ruta/research-logincontrol.patch
   git apply /ruta/research-logincontrol.patch

4. Si --check falla, detente y revisa los cambios posteriores a la versión base; no fuerces la aplicación. El patch se preparó sobre el commit 462139b43a6607c9e66af8b0ce664ea38a168319.
5. Revisa `git diff` y registra los cambios en un commit.

Alternativa sin patch: copiar el contenido de archivos/ en la raíz del repositorio, conservando rutas. Revisa antes cada archivo que ya hayas modificado; la copia puede reemplazarlo.

## Configuración y base de datos
Lee archivos/TecNM_Research_Backend_v1/Docs/AuthenticationSetup.md.
La aplicación tiene LoginControl deshabilitado por defecto hasta configurar sus valores reales.
Para una base EXISTENTE utiliza únicamente la migración aditiva indicada en esa guía, revisando si las tablas ya existen. NO ejecutes install_tecnm_research_db.sql: es el instalador destructivo de desarrollo que recrea la base.
No se ejecutó ninguna migración sobre tu base de datos.
Configura conexión PostgreSQL, ModuleId/API key, URLs, callback central, HTTPS y persistencia de claves. El primer ingreso no asigna roles automáticamente.
El proyecto actual utiliza .NET 10. El frontend utiliza Vue 3.

## Validación realizada
- Backend y proyecto de pruebas: compilación sin errores ni advertencias.
- 50 pruebas backend aprobadas con PostgreSQL 17.11 real aislado y LoginControl simulado.
- 7 pruebas frontend aprobadas; compilación de producción aprobada.
- El patch se verificó contra la versión base.
Consulta Docs/Specs/Authentication/Verification.md para los límites y pendientes.

## Pendiente para operar
Prueba de navegador con LoginControl institucional real, credenciales y despliegue. El contrato central actual no permite cierre global ni revocación central instantánea de las sesiones Research.
Los cambios no están publicados en GitHub. Este ZIP permite recuperar e integrar el trabajo sin depender de esa publicación.
