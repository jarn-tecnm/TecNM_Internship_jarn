# AUTH-04 · Sesión y endpoints locales

## Autenticación

Registrar esquema Cookie `ResearchSession` con ASP.NET Core Data Protection y cookie `__Host-Research.Session`: HttpOnly, Secure, SameSite=Lax, Path=/, sin Domain, IsPersistent=false. El ticket protegido contiene NameIdentifier=Id local, session_id=UUID local y esquema; no API keys, correos centrales, códigos, roles cacheados o JWT central. La cookie es de navegador, pero su ticket y fila expiran en servidor.

`access.user_sessions` hace revocable el acceso. No confiar únicamente en el ticket cifrado. En cada solicitud autenticada: validar cookie, fila de sesión, usuario activo/no borrado, RevokedAt=null, now<AbsoluteExpiresAt y now<IdleExpiresAt. Si falla: RejectPrincipal, borrar cookie y 401 cuando corresponda.

Duraciones locales propuestas: absoluto 60 minutos y ventana de actividad 30 minutos desde la última actividad registrada. No SlidingExpiration del middleware que extienda el ticket más allá del absoluto. Renovar IdleExpiresAt en servidor como máximo una escritura por minuto, usando actualización condicional monotónica y `min(now+30min,AbsoluteExpiresAt)`; nunca desrevocar o revivir una fila vencida durante un update concurrente. Esta agregación tiene granularidad de hasta 60 segundos respecto de la última petición real: la UI utiliza el vencimiento informado por el servidor, no promete 30 minutos exactos desde cada clic. Usar actualización por petición si se exige precisión exacta, documentando el costo.

El ticket expira en AbsoluteExpiresAt. Reloj servidor UTC mediante TimeProvider para pruebas. GET me informa vencimientos; consultar me y peticiones de negocio cuentan como actividad. El frontend no debe hacer polling para mantener sesión artificialmente.

No hay renovación central automática o refresh token. Al vencer Research, portal central y nuevo lanzamiento. La cookie central no se lee ni copia desde Research.

## Contratos HTTP

| Método/ruta | Acceso | Respuesta |
| --- | --- | --- |
| GET /api/v1/session/start?returnUrl=... | Anónimo o autenticado | 302 según regla de destino; nunca obtiene códigos desde el backend. |
| GET /api/v1/session/logincontrol | Anónimo, correlacionado en segunda llegada | Especificación 02; navegación, no JSON. |
| GET /api/v1/session/me | Sesión local | 200 DTO o 401. |
| GET /api/v1/session/csrf | Público, mismo origen | 200 `{requestToken}` y cookie antiforgery HttpOnly. |
| POST /api/v1/session/logout | Mismo origen + antiforgery | 204 idempotente; revoca sesión actual si existe. |
| POST /api/v1/session/logout-all | Sesión local + mismo origen + antiforgery | 204: todas las sesiones de ese usuario en Research. |

No existe POST de correo/contraseña. No se expone sesión como JWT al cliente. API protegida devuelve 401/403 JSON, nunca 302 al portal. Configurar explícitamente esos eventos del middleware.

### Start y destino

Validar returnUrl como ruta relativa local de frontend, máximo 1024 caracteres, sin esquema, host, `//`, backslash, controles o destinos `/api`, callback, login/logout. Interpretar con una única normalización y allowlist de rutas conocidas. No aceptar returnUrl como URL absoluta aunque coincida aparentemente con el origen. Ausente: `/dashboard`.

Con sesión válida: 302 al destino; sin sesión: guardar destino en cookie temporal protegida `__Host-Research.Return`, HttpOnly/Secure/SameSite=Lax/Path=/, 10 minutos y redirigir a PortalUrl fija. La persona selecciona Investigación en el portal. El receptor copia el destino a su intento y lo consume al completar ingreso. Solo se garantiza un destino de retorno pendiente por navegador: el último start válido prevalece; las correlaciones de acceso sí son independientes por pestaña. Informar esta limitación y no modificar el protocolo central para simular retorno automático.

### Me

```json
{
  "user": {
    "id": 25,
    "givenName": "Ana María",
    "familyName": "García López",
    "email": "ana.ejemplo@monclova.tecnm.mx",
    "roles": ["researcher"],
    "permissions": ["projects.read", "projects.edit"]
  },
  "session": {
    "expiresAt": "2026-11-13T19:00:00Z",
    "idleExpiresAt": "2026-11-13T18:30:00Z"
  },
  "accessStatus": "ready"
}
```

IDs locales long se representan con el mismo contrato numérico existente. Si se habilita capacidad de IDs > Number.MAX_SAFE_INTEGER, migrar contratos relacionados a strings de manera coordinada; no convertir solo el login. accessStatus=`pending_permissions` cuando no hay roles activos; `ready` cuando existe al menos uno. No equivale a permiso universal: las políticas siguen verificando cada operación. Arrays deduplicados/ordenados por code. No incluir identidad externa completa, hashes, session_id o secretos. Cache-Control=no-store en todas las rutas de sesión, incluido csrf.

### Logout

Validar antiforgery antes de mutar. Token emitido por GET csrf con ASP.NET Antiforgery; enviarlo en `X-CSRF-TOKEN`, nunca en URL. Exigir Origin exacto en POST. Obtener token nuevo después de cambiar identidad. Un anónimo puede pedir token para logout idempotente; no cambiar sesiones ajenas.

Logout actual: revocar fila desde ticket válido (aunque la fila ya esté vencida), cancelar los intentos pending/exchanging que se puedan comprobar mediante las cookies de correlación recibidas, confirmar transacción y borrar cookies de autenticación, destino e intentos del navegador con los Paths correctos. El callback no puede crear sesión si el intento fue cancelado antes de su commit. Anónimo o cookie corrupta: cancelar únicamente intentos correlacionados comprobables, borrar las cookies conocidas y 204 con CSRF/origen válidos; no inventar fila ni usar un Id del cuerpo.

Para la carrera callback/logout, serializar ambas operaciones sobre el intento y comprobar el hash del valor de cookie; el Id del nombre por sí solo no autoriza cambios. Si el intento ya produjo una sesión, logout revoca también esa sesión identificada por source_attempt_id. Así el orden transaccional determina cierre/creación; el navegador que completa logout no conserva una sesión nueva válida de ese intento. La cancelación nunca consume intentos de terceros por un Id proporcionado en JSON/query.

Logout-all: obtener userId de la sesión, revocar filas activas de ese usuario en Research, invalidar sus intentos autenticados vinculables, borrar cookie actual y 204. Los intentos anónimos sin identidad se manejan por correlación/TTL. No afecta LoginControl u otros módulos. Un código central ya emitido puede permitir un ingreso posterior: no prometer que logout-all cancela códigos centrales.

Si falla la escritura de revocación, 503; no afirmar cierre exitoso ni borrar la cookie antes de poder reintentar. No devolver 204 si solo se ocultó el menú. La UI conserva acción de reintentar.

## Aceptación

AUTH-A17: cookie robada de una sesión revocada deja de autenticar. AUTH-A18: 30 minutos inactivos o 60 absolutos invalidan servidor. AUTH-A19: logout-all solo afecta sesiones Research del actor. AUTH-A20: sesiones/proveedor centrales no se manipulan desde Research.
