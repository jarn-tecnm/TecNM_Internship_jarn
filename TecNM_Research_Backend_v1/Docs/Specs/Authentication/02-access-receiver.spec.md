# AUTH-02 · Receptor y correlación

## Endpoint

`GET /api/v1/session/logincontrol`, AllowAnonymous, navegación HTML; no endpoint JSON del cliente Vue. Es la URL fija registrada centralmente. Headers en todos sus resultados: `Cache-Control: no-store`, `Referrer-Policy: no-referrer`; proxy y aplicación no registran query, Cookie o Authorization. No cargar recursos externos ni renderizar parámetros recibidos.

Combinaciones admitidas, exactamente una ocurrencia de cada parámetro:

| Query | Acción |
| --- | --- |
| Solo ticket de 64 hex | Primera llegada. |
| Solo code de 64 hex y state de 64 hex | Segunda llegada. |
| Ninguno, duplicados, vacíos, mezcla ticket/code/state, parámetros desconocidos | 400; no canje. |

Los límites se comprueban antes de acceder a base/proveedor. Los valores se conservan exactamente; no recortar, transformar o decodificar dos veces. La comparación de estado es exacta.

## Primera llegada

1. Generar state con 32 bytes de RandomNumberGenerator en hex minúsculo. No usar fecha, usuario, correo o GUID como state.
2. Crear `access.login_attempts`: Id UUID aleatorio, SHA-256(state), CreatedAt/ExpiresAt UTC, Status=pending, destino interno validado opcional de navegación previa. No persistir ticket.
3. Cookie por intento `__Secure-Research.Login.<attemptIdN>`: valor state, HttpOnly, Secure, SameSite=Lax, Path=/api/v1/session, sin Domain, MaxAge=120 segundos. Este Path permite que callback y logout reciban la correlación para cancelarla. La fila se confirma antes de emitir redirección/cookie. No usar prefijo __Host con este Path.
4. Redirigir 302 a URL central fija de authorize con ticket/state codificados por QueryHelpers. No aceptar hostname, moduleId o callback del cliente.

Cada pestaña tiene una fila y cookie propias. Limitar inicios por IP conforme a 08 y retirar cookies de intentos vencidos cuyos nombres/valores correspondan a filas locales, sin crear sesiones ni confiar en datos arbitrarios. No agregar un índice global de intentos en una sola cookie que se sobrescriba entre pestañas. No guardar state en sessionStorage/localStorage. Los nombres por intento y TTL breve evitan que un flujo nuevo invalide el de otra pestaña; probar el tamaño total de headers bajo los límites configurados.

## Segunda llegada

1. Buscar hash de state y fila pending vigente; obtener Id de intento.
2. Exigir cookie de ese Id y coincidencia exacta con state. Si falta o difiere, no consumir un intento legítimo ni borrar su cookie por una solicitud no correlacionada; responder 400.
3. Mediante actualización condicional atómica pasar pending → exchanging si no venció. Exigir una fila afectada. Esto consume el intento local antes del canje y evita dos POST externos.
4. Eliminar cookie usando el mismo nombre/Path. Ejecutar canje una vez, fuera de transacción local abierta.
5. Validar DTO, resolver usuario y crear sesión dentro de transacción local breve. Exigir que el intento siga exchanging y no haya sido cancelado por logout; la transición exchanging → succeeded y la sesión se confirman juntas. Si otro proceso lo canceló, rollback local y no cookie. Ante rechazo/fallo, failed. No devolver identidad al navegador antes de confirmar.
6. Emitir cookie de sesión solo después de commit. Redirigir 303 al destino local o `/dashboard`. Sin permisos locales, destino `/auth/pending`.

No existe atomicidad distribuida entre canje central y base local: si el canje se consume y falla la escritura local, exigir nuevo lanzamiento. Si el proceso cae con exchanging, la limpieza lo marca failed por vencimiento; nunca vuelve a pending.

## Sesión preexistente

- Si no hay sesión local: crear una nueva.
- Si la identidad coincide: crear nueva sesión y revocar la anterior de ese navegador en la misma transacción; no cerrar otros dispositivos.
- Si difiere: no reemplazarla; marcar intento fallido y responder account_switch_required. Mantener sesión anterior y ofrecer logout local explícito antes de regresar al portal.
- Un callback inválido no elimina una sesión local válida. Los errores no autentican ni elevan permisos.

## Presentación de errores

Parámetros malformados: 400 con HTML mínimo saneado y enlace fijo a `/auth/error?reason=invalid_request`; no reflejar valores. Errores de flujo después de validación: 303 a `/auth/error?reason=<enum>`; enums permitidos: invalid_attempt, access_denied, provider_unavailable, integration_error, local_account_disabled, identity_conflict, account_switch_required. No usar mensajes centrales crudos o URLs de entrada.

Navegar al portal para un nuevo lanzamiento. No repetir canje automáticamente ni entrar en bucles de redirección. La cookie de destino de entrada directa dura 10 minutos y se consume una sola vez en el ingreso correcto; no altera el contrato de callback.

## Aceptación

AUTH-A09: un callback sin correlación no llama al proveedor. AUTH-A10: dos callbacks del mismo intento causan un canje máximo. AUTH-A11: dos pestañas no se pisan. AUTH-A12: las URLs finales y logs no contienen ticket, code o state.
