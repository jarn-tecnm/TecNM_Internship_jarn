# TecNM Research — frontend

Vue 3 Composition API, Pinia, Router y Axios. Leer [Docs/Specs/README.md](Docs/Specs/README.md), la especificación del módulo y la [guía de implementación](Docs/Specs/10-Implementacion-y-aceptacion.md).

- Usar LoginControl para acceso institucional. Mostrar siempre el formulario de cuenta local en el login. Mostrar Inicio general junto al formulario local. La API solicita la verificación por correo cuando corresponde. Mantener credenciales y tokens fuera del almacenamiento del navegador.
- Store en memoria, identidad y permisos exactos de /api/v1/session/me. Guards de UX; servidor aplica autorización.
- Todas las peticiones por services/api.js; cookies same-origin y X-CSRF-TOKEN para mutaciones.
- No convertir 403 o 503 en bucles de login. Logout espera revocación confirmada.
- Aplicar la [homologación visual con Residencias](Docs/Specs/11-Homologacion-visual.md) en pantallas nuevas y existentes.
- Usar componentes comunes, useConfirm y CSS centralizado existente. No window.confirm ni estilos inline.
- Quitar listeners/timers al desmontar, descartar respuestas antiguas tras logout.
- No presentar funciones de Residencias como implementadas en Investigación.
- npm ci; npm run build; npm test. No afirmar que hay login real sin prueba con el portal.
