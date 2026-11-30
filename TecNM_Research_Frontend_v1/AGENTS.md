# TecNM Research — frontend

Vue 3 Composition API, Pinia, Router y Axios. Leer ../TecNM_Research_Backend_v1/Docs/Specs/Authentication/06-frontend.spec.md.

- Acceso solo mediante LoginControl; sin formulario de contraseña, tokens en storage o API key en Vue.
- Store en memoria, identidad y permisos exactos de /api/v1/session/me. Guards de UX; servidor aplica autorización.
- Todas las peticiones por services/api.js; cookies same-origin y X-CSRF-TOKEN para mutaciones.
- No convertir 403 o 503 en bucles de login. Logout espera revocación confirmada.
- Usar componentes comunes, useConfirm y CSS centralizado existente. No window.confirm ni estilos inline.
- Quitar listeners/timers al desmontar, descartar respuestas antiguas tras logout.
- No presentar funciones de Residencias como implementadas en Investigación.
- npm ci; npm run build; npm test. No afirmar que hay login real sin prueba con el portal.
