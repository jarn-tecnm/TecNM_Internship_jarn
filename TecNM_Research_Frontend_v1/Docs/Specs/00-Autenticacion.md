# Autenticación y sesión de Research

Aplica a `TecNM_Research_Frontend_v1`. El acceso institucional se realiza mediante LoginControl. En Development, el formulario de pruebas descrito en [Configuración de acceso](../../../TecNM_Research_Backend_v1/Docs/AuthenticationSetup.md#acceso-de-pruebas-sin-logincontrol) depende de las opciones devueltas por el backend. Reutilizar layout, componentes y estilos del proyecto; no copiar pantallas de Residencias ni sus permisos.

## Rutas

| Ruta frontend | Función |
| --- | --- |
| /auth/login | Explicar acceso institucional; botón Continuar en LoginControl que navega a session/start. |
| /auth/pending | Cuenta autenticada sin roles locales: nombre, mensaje y cierre local. No revelar catálogo de usuarios. |
| /auth/error?reason=enum | Error con texto local saneado, reintento y regreso al portal. |
| /dashboard | Entrada interna si la sesión y permisos de la vista lo permiten. |
| /forbidden | Usuario autenticado sin permiso para la acción. |

El callback pertenece al backend y Nginx debe enviarlo a `/api`, nunca resolverlo como fallback de SPA. La URL registrada no apunta a LoginView.vue.

## Opciones de acceso y retorno

- GET `/api/v1/session/options` devuelve `loginControlEnabled` y `testLoginEnabled`. Mostrar el botón institucional o el formulario de pruebas según el resultado. El formulario de pruebas recibe usuario y contraseña, envía POST `/api/v1/session/test-login` con CSRF y consulta `/session/me` tras el 204. Limpiar la contraseña al finalizar el intento.
- Si no se pueden cargar las opciones, mostrar reintento. Si ambos modos están deshabilitados, informar que el inicio de sesión no está disponible.
- En el ingreso institucional, la lista de retorno del servidor admite actualmente `/dashboard` y `/document-templates` como entradas principales. Para nuevas vistas, usar el destino de retorno que acepte el backend. Cuando la ruta no esté autorizada por esa lista, volver al inicio tras autenticar. Mantener la validación de destino interno y documentar cualquier ampliación con el backend.
- `/session/me` devuelve `user` con roles y permisos, `session` con vencimientos y `accessStatus`. El texto del inicio debe distinguir el acceso de prueba cuando el origen pueda determinarse sin deducirlo de un rol.

## Store de sesión

Estados: unknown, loading, anonymous, authenticated, pending_permissions, unavailable. Cargar GET me al iniciar una ruta protegida y al regresar a la pestaña visible, con deduplicación de solicitudes simultáneas. No mostrar contenido protegido mientras está unknown/loading. Cancelar/descartar respuestas antiguas al hacer logout o cambiar identidad.

Guardar usuario, roles y permisos en memoria; no authToken/authUser en sessionStorage/localStorage. El servidor es fuente de verdad. Eliminar la lógica heredada de `/v1/auth/login`, roles de residencias y permisos de respaldo. En una migración del frontend, borrar sus claves antiguas conocidas; ningún token antiguo autentica el esquema ResearchSession.

apiClient usa `/api`, cookies same-origin y `X-CSRF-TOKEN` en POST/PUT/PATCH/DELETE. Obtener token por GET session/csrf, conservar solo en memoria, renovarlo después de autenticación o logout. No usar Authorization: Bearer con valores recuperados del navegador. Las navegaciones a start/callback son de página completa, no Axios.

Los guards verifican sesión y permisos declarados por cada ruta; son experiencia de usuario, no barrera de seguridad. Sin rol: pending. Sin permiso con sesión: forbidden. No iniciar autorización automáticamente por cada llamada de un componente.

## 401, 403 y fallos

- 401 en me/API: invalidar estado en memoria, detener nuevas mutaciones y mostrar sesión vencida o navegar una sola vez a login. Guardar la ruta interna validada. Evitar bucles y múltiples ventanas.
- 403: mantener sesión, mostrar falta de permisos; no iniciar login repetidamente.
- 404 de recurso ajeno: mensaje de recurso no disponible sin afirmar su existencia.
- 503/red: estado unavailable, reintento manual y sin borrar una sesión presuntamente válida. No presentar como contraseña incorrecta.
- No reenviar automáticamente POST de negocio después del ingreso: puede haber sido procesado. Proteger texto no enviado con mecanismo de borrador aprobado para su módulo, sin guardar documentos/datos sensibles indiscriminadamente.

## Vencimiento y actividad

Usar expiresAt/idleExpiresAt del servidor para aviso; comprobar de nuevo en visibilitychange. El reloj del cliente solo guía la UI; servidor decide. Sin polling/heartbeat para mantener la sesión. Temporizador no marca logout global. Si otras peticiones extienden el idle, consultar me antes de mostrar un vencimiento exclusivamente deducido del cliente.

Logout: confirmar respuesta del POST antes de anunciar éxito; limpiar store y token CSRF al 204. En error mantener reintento y no afirmar que la sesión fue revocada. Logout-all se etiqueta «Cerrar mis sesiones de Investigación» con confirmación; nunca «Cerrar toda la plataforma».

## Mensajes

| Situación | Texto base |
| --- | --- |
| Entrada | «Ingresa desde el portal institucional para acceder a Investigación». |
| Cuenta sin rol | «Tu identidad fue verificada. Falta asignar tus permisos en Investigación». |
| Código o correlación inválida | «No fue posible completar este acceso. Vuelve al portal e inténtalo nuevamente». |
| Cuenta local bloqueada | «Tu cuenta de Investigación no está habilitada. Contacta a la administración». |
| Servicio caído | «El servicio de acceso no está disponible temporalmente». |
| Cambio de cuenta | «Hay otra cuenta abierta en Investigación. Cierra esa sesión antes de continuar». |

No renderizar mensajes remotos como HTML. Incluir indicador de carga y botones accesibles, foco en error, sin colores como único significado.

## Aceptación

AUTH-A25: recargar conserva sesión vía cookie/me, no almacenamiento de tokens. AUTH-A26: sin sesión no se muestran datos internos. AUTH-A27: un 403 no genera bucle de login. AUTH-A28: logout comunica alcance local y maneja error de servidor.
