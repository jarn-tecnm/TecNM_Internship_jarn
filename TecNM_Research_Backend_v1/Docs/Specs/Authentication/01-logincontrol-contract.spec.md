# AUTH-01 · Contrato de LoginControl

## Alta del módulo, fuera de Research

Un superadmin central registra nombre y URL HTTPS exacta de recepción, activa el módulo y asigna los usuarios autorizados. Research recibe ModuleId (UUID), API key (64 caracteres hexadecimales), origen central, URL de autorización y URL de canje. El catálogo central guarda hash de API key y la muestra una vez al emitirla/rotarla.

No solicitar el rol central `superadmin` para usuarios de Research. Incluso ese tipo necesita una asignación de entrada. Altas masivas centrales afectan solo usuarios existentes en ese momento.

## Secuencia obligatoria

1. En el portal, el navegador llama `POST /api/modules/{moduleId}/launch` con cookie central y Origin autorizado. El portal obtiene `{url}` y navega a Research con `ticket`.
2. Research recibe `?ticket=...`, prepara la correlación y redirige el navegador a `/api/modules/authorize?ticket=...&state=...`.
3. LoginControl valida cookie, usuario del ticket, permiso actual y expiración. Consume el ticket y redirige a la URL registrada con `code` y el mismo `state`.
4. Research comprueba la correlación, consume su intento y envía un POST de canje desde su backend.
5. Solo un canje exitoso con identidad válida puede originar usuario/sesión local.

Ticket y code son opacos de 64 caracteres hexadecimales, con vigencia central de 60 segundos cada uno y un solo uso. Nunca interpretar como JWT ni intercambiarlos. La recepción no incluye API key, identidad, headers personalizados o body enviados por el portal.

## Canje

```http
POST /api/modules/exchange
Authorization: Bearer API_KEY_DEL_MODULO
Content-Type: application/json
Accept: application/json

{"moduleId":"22222222-2222-4222-8222-222222222222","code":"CODIGO_TEMPORAL"}
```

Los valores son marcadores ficticios; `CODIGO_TEMPORAL` no es un código válido. ModuleId procede de configuración, nunca del navegador. No enviar cookie central, userId o claves de firma. API key es credencial de aplicación, no token de usuario.

Respuesta 200 camelCase:

```json
{
  "user": {
    "id": "11111111-1111-4111-8111-111111111111",
    "firstNames": "Ana María",
    "paternalLastName": "García",
    "maternalLastName": "López",
    "googleEmail": "ana.ejemplo@itsmva.edu.mx",
    "microsoftEmail": "ana.ejemplo@monclova.tecnm.mx"
  }
}
```

Apellido materno y ambos correos pueden ser null; debe existir al menos un correo. No exigir que se entreguen claims, JWT, userType, roles, expiración o sessionId. Ignorar campos adicionales desconocidos; exigir estructura, tipos y valores esenciales válidos.

## Errores y transporte

| Resultado central | Conducta Research |
| --- | --- |
| 400 | Rechazar intento: código inválido/usado/vencido/cruzado; volver al portal para uno nuevo. |
| 401 | Error de credencial del módulo; registrar alerta técnica sin secreto, no pedir contraseña al usuario. |
| 403 | Acceso central denegado; no crear sesión. |
| 409 | Conflicto; nuevo intento desde portal, sin canje automático repetido. |
| 429 | Mostrar espera; respetar Retry-After para futuros intentos, no repetir el mismo canje automáticamente. |
| 5xx/timeout/red | Indisponibilidad o resultado desconocido; no crear sesión ni reusar código. |
| 200 inválido | Error de contrato/proveedor; no crear sesión. |

HttpClient tipado: TLS validado, redirects automáticos deshabilitados, timeout total de 10 segundos y máximo de respuesta 64 KiB. Los 3xx no se siguen, especialmente para evitar filtrar Authorization. No agregar políticas de retry al POST de canje. Cancelación del usuario o timeout posterior al consumo exige nuevo código. No ampliar CORS por llamadas entre servidores.

## Aceptación

AUTH-A06: solicitudes/respuestas capturadas en pruebas coinciden con este contrato; los secretos solo salen hacia la URL central configurada. AUTH-A07: ningún rechazo o fallo crea sesión. AUTH-A08: la redirección de autorización la sigue el navegador, no HttpClient.
