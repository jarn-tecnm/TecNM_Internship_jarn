# AUTH-09 · Plan de aceptación y evidencia

Estado: plan de aceptación; ver Verification.md para pruebas ejecutadas y comprobaciones externas pendientes. Un build no certifica login ni una spec prueba comportamiento desplegado. Ejecutar con PostgreSQL aislado y proveedor HTTP simulado; la integración final usa ambiente central de pruebas con identidades autorizadas. Nunca correr migraciones o limpieza sobre una base real como prueba.

## Casos obligatorios

| ID | Escenario y resultado verificable |
| --- | --- |
| T01 | Ticket válido: fila pending + cookie segura, 302 al authorize configurado, sin canje de backend. |
| T02 | Ticket/code/state malformados, query duplicada, mezcla de etapas, parámetros desconocidos: 400 y cero llamadas centrales. |
| T03 | Code/state válido con cookie correspondiente: un POST de canje, un usuario resuelto, una sesión y URL final limpia. |
| T04 | Cookie ausente/state cambiado: rechazo sin canje y sin consumir el intento legítimo. |
| T05 | Intento vencido: rechazo, sin reanimarlo ni extender su TTL. |
| T06 | Dos callbacks concurrentes del mismo state: un canje máximo, una sesión máximo. |
| T07 | Dos pestañas con intentos distintos: cookies independientes, callbacks completan sin sobrescribirse. |
| T08 | Ticket de otra persona: LoginControl lo rechaza; Research no acepta identidad sin code confirmado. |
| T09 | Central responde 400 por code usado/vencido/de otro módulo: no sesión, nuevo lanzamiento requerido. |
| T10 | Central 401 por API key: error de integración, alerta saneada, no formulario de contraseña. |
| T11 | Central 403/409/429/500: aplicar matriz de 01, sin retries automáticos del POST. |
| T12 | Timeout o pérdida de respuesta después de consumir code: estado fallido/desconocido, sin sesión; nuevo intento. |
| T13 | Central 200 con JSON inválido, más de 64 KiB, Id vacío, nombres fuera de longitud o sin correos: no sesión. |
| T14 | Central responde 302 a host controlado por atacante: HttpClient no sigue ni envía API key al destino. |
| T15 | Nuevo usuario: pareja canónica, Id long local, sin roles ni Researchers/Students; acceso pending_permissions. |
| T16 | Dos ingresos concurrentes de identidad nueva: un usuario por índice; sesiones de intentos distintos pueden coexistir. |
| T17 | Mismo UUID y correo cambiado: mismo Id, roles conservados; solo datos permitidos sincronizados. |
| T18 | Email coincide con cuenta de otro proveedor: identity_conflict, no apropiación/mezcla automática. |
| T19 | Usuario local inactivo/borrado: rechazo y sin nueva cuenta o reactivación. |
| T20 | Sesión previa de otra identidad: no reemplazo silencioso, conservar sesión anterior. |
| T21 | Sesión previa de misma identidad: nuevo sid, revocar anterior del navegador; no cerrar otros dispositivos. |
| T22 | Cookie ausente/alterada, sid inexistente o fila revocada: me 401, no redirección HTML desde API. |
| T23 | Límites idle/absoluto con reloj simulado: acceso rechazado en servidor; actividad no extiende absoluto. |
| T24 | Logout válido: fila revocada y cookie borrada; reutilizar cookie anterior falla. |
| T25 | Logout repetido/anónimo con CSRF válido: 204 sin mutar sesiones ajenas. |
| T26 | Logout sin Origin, Origin ajeno o antiforgery incorrecto: 403 y no revocación. |
| T27 | Logout-all: solo sesiones locales del actor, otras personas/central intactas. |
| T28 | DB falla al revocar: 503, sin afirmar cierre ni borrar prematuramente la cookie. |
| T29 | Desactivar rol, vínculo o permiso local: siguiente petición pierde autorización, sin depender del store Vue. |
| T30 | Usuario sin rol llama API de gestión: 403. Cuenta oculta activa no se bloquea por IsVisible. |
| T31 | Documento ajeno por Id: 404 sin entregar stream, listado no revela metadatos ajenos. |
| T32 | Mutaciones reciben actorId/roles manipulados: servidor los ignora/rechaza y registra actor local real. |
| T33 | Start con destino externo, //, backslash, controles, doble codificación o ruta callback: rechazar; sin open redirect. |
| T34 | Entrada directa válida: guardar ruta; portal → selección de Investigación → volver a destino. |
| T35 | Reload Vue: sesión por me, sin token en storage; 403 no inicia bucle, 503 permite reintentar. |
| T36 | Dos instancias con key ring/DB compartidos: cookie/correlación funcionan al alternar nodo; revocación visible. |
| T37 | Reinicio con key ring persistido conserva cookies; pérdida de key ring rechaza cookie sin bypass. |
| T38 | Limpieza: no elimina FKs vigentes, bounded batches y retenciones; terminales no vuelven a pending. |
| T39 | Escanear logs de app/proxy/APM: sin code/ticket/state/cookies/API key ni respuesta completa de identidad. |
| T40 | Caída central con sesión local activa: APIs locales autorizadas siguen; ingreso nuevo falla controlado. |
| T41 | DB local caída: 503; no validar con claims cacheados ni DevelopmentActor. |
| T42 | Desactivar asignación central: bloquea siguiente ingreso/canje; sesión local anterior continúa según límites declarados. |
| T43 | Cerrar central: no prometer cierre local; probar comportamiento declarado y ausencia de botón global engañoso. |
| T44 | Migración aditiva/scaffold: conserva usuarios, roles, documentos, perfiles e implementación parcial. |
| T45 | CSRF de formulario multipart/API mutativa: token requerido aunque exista cookie de sesión. |
| T46 | JSON me exacto: sin hashes/central tokens/session_id, roles exactos deduplicados; pending sin roles. |
| T47 | Alta/cambio de identidad renueva request token CSRF; respuestas viejas de me no restauran sesión tras logout. |
| T48 | Rate limit bajo NAT/carga y entre instancias: no cortar un flujo de dos callbacks legítimo, 429 coherente. |
| T49 | Logout concurrente con canje: si cancela el intento antes del commit, callback no crea sesión; si sesión ya fue confirmada, revocación opera según el orden transaccional y el alcance de sesiones conocidas. |

## Trazabilidad

| Aceptación | Pruebas |
| --- | --- |
| A01–A08 | T01, T03, T08–T14, T40, T42–T43 |
| A09–A12 | T02, T04–T07, T39 |
| A13–A16 | T15–T19 |
| A17–A20 | T20–T28, T42–T43, T49 |
| A21–A24 | T29–T32, T45 |
| A25–A28 | T33–T35, T46–T47 |
| A29–A32 | T06, T16, T36–T38, T44 |
| A33–A36 | T10, T14, T36, T39–T41, T48 |

## Evidencia de salida requerida

1. Restore/build y pruebas backend desde `.csproj` real; build frontend según su package.json/lockfile actual.
2. Resultados de integración DB/HTTP, concurrencia con contextos separados y reloj simulado; no mocks que aceptan cualquier state.
3. Captura saneada de navegación y cookies por nombre/atributos, sin sus valores.
4. Prueba conjunta desde portal real de pruebas: usuario autorizado, usuario sin asignación, cuenta local desactivada y cuenta sin roles.
5. Registro de migración verificada, configuración sin secretos, revisión de headers proxy y logs.
6. Lista de fallos/pendientes honestos. La liberación se bloquea si T03/T04/T06/T19/T24/T26/T31/T39 fallan.

No requiere comparar benchmarks artificiales con OIDC/PKCE. Medir el flujo elegido: latencia de canje, DB y comportamiento de fallos. Establecer objetivo de capacidad con número real de usuarios concurrentes antes de aprobar producción.
