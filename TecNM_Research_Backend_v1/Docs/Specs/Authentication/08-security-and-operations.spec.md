# AUTH-08 · Seguridad, configuración y operación

## Configuración

Usar Options con ValidateOnStart; nombres y valores no secretos en configuration.example.json. API key mediante `LoginControl__ApiKey` en secreto de despliegue/variable de entorno, nunca en appsettings versionado o `VITE_*`. Se requiere conexión PostgreSQL propia y configuración Data Protection separada.

Validaciones: ModuleId UUID no vacío; ApiKey 64 hex; PortalUrl, AuthorizeUrl y ExchangeUrl absolutas HTTPS, sin userinfo/fragment/query; AuthorizeUrl/ExchangeUrl mismo origen central autorizado, rutas exactas convenidas. PublicOrigin es solo esquema+host+puerto permitido. CallbackUrl debe ser PublicOrigin + ruta fija `/api/v1/session/logincontrol` y coincidir con alta central. No construir URLs desde Host/X-Forwarded-* no confiables.

Si Enabled=true y configuración falta o es contradictoria: fallar arranque con mensaje saneado. Enabled=false: receptor/start responden 503 y APIs protegidas siguen cerradas; no DevelopmentActor automático. Health de proceso no revela configuración; readiness comprueba base y claves locales, sin canjear códigos ni exigir disponibilidad instantánea del proveedor central.

## Cookies, CSRF y datos

Cookie sesión __Host requiere HTTPS, Path=/ y sin Domain. Cookie de intento usa __Secure por Path específico. SameSite=Lax permite regreso GET entre sitios; no protege todas las operaciones mutativas. Implementar ASP.NET Antiforgery y Origin exacto para POST/PUT/PATCH/DELETE de APIs con cookie, incluido multipart de documentos. Request token solo en header; no aceptar como sustituto un simple booleano, un state del login o API key.

GET callback queda exento de antiforgery de formulario y protegido por su correlación. GET me/csrf no muta datos de negocio. No usar GET para logout. Set-Cookie no aparece en logs ni en trazas. Cache-Control=no-store en sesión, errores y receptor; descargas privadas con cabeceras adecuadas y sin CDN pública.

HTTPS obligatorio en producción y pruebas funcionales. Data Protection: persistir key ring fuera del contenedor efímero y protegerlo con permisos/gestión de secretos; mismo ApplicationName `TecNM.Research` y anillo compartido entre instancias del mismo entorno. Ambientes distintos tienen cookies, datos y claves aislados. No compartir key ring de LoginControl ni copiar claves JWT centrales.

## Proxy y CORS

Publicar SPA y `/api` en un mismo origen. Proxy preserva Origin y no registra query de callback. Confiar ForwardedHeaders únicamente de KnownProxies/KnownNetworks configurados antes de HTTPS/cookies; habilitar HSTS en producción y validar certificados upstream. La configuración local de LoginControl que deshabilita validación de un certificado autofirmado no se copia a producción Research.

Reemplazar AllowAll por política de origen exacto si realmente hay otro origen frontend; usar AllowCredentials sin comodines y conservar CSRF. CORS no aplica a HttpClient entre backends ni sustituye autenticación. Dominios distintos funcionan sin compartir cookies mediante el flujo original.

## Resiliencia y capacidad

- Timeouts finitos de canje (10s), sin retries automáticos/redirects, cuerpo máximo 64 KiB.
- Rate limits iniciales propuestos: callback/start 10 inicios/minuto/IP; me/csrf 120/minuto/IP; logout/logout-all 10/minuto/usuario o IP anónima. 429 y Retry-After; no bloquear por correo ni usuario recibido sin verificar. Distinguir las dos etapas del callback y dimensionar límites con pruebas para no cortar un único flujo legítimo.
- Identificar IP solo tras proxy confiable. En campus con NAT ajustar el límite con métricas; evitar bloqueo colectivo arbitrario. Varias instancias requieren cuota en gateway/almacén compartido o presupuesto agregado documentado.
- Validación de sesión y permisos local por solicitud; sin llamada central en cada operación de negocio. No conceder acceso si la base local está indisponible; responder 503, sin confundir con 401.
- Persistencia compartida en PostgreSQL para sesiones/intentos; sin afinidad obligatoria a instancia. Data Protection compartida dentro de Research.
- No mantener transacción DB abierta durante llamada de red. Bloqueos/actualizaciones condicionales breves. Limpiar vencidos por lotes, métricas y planes de consulta antes de introducir Redis.

## Observabilidad y errores

Medir duración/resultados de canje, errores por categoría, sesiones activas, revocaciones, rechazos de correlación, 429 y conflictos de identidad. Sin etiquetas de alta cardinalidad como correo/code/state. CorrelationId propio en ProblemDetails y logs; no copiar uno del usuario sin validar.

APIs locales usan ProblemDetails camelCase con code y traceId; no stack, SQL, configuración o body central. Códigos: authentication_required (401), permission_denied (403), csrf_invalid (403), logincontrol_unavailable (503), session_store_unavailable (503), integration_error (502), invalid_request (400). Errores del receptor se presentan conforme a 02; no devolver JSON sensible en URL.

## Despliegue y rollback

Registrar módulo por ambiente, instalar migración aditiva, validar configuración privada/key ring, construir ambas áreas, desplegar, probar con usuario sin rol y con usuario habilitado. Las pruebas no cambian catálogos/usuarios reales. Rotar API key coordinadamente: el contrato central invalida la anterior y códigos pendientes, sin periodo de solapamiento. Avisar breve indisponibilidad de nuevos ingresos, actualizar secreto y repetir desde portal; sesiones Research existentes no cambian.

Rollback de aplicación: no borrar tablas de sesión con datos; deshabilitar acceso y revocar sesiones si el incidente exige cierre, preservando eventos. No restaurar claves/cookies filtradas como solución. Probar pérdida de nodo y restauración de key ring.

## Aceptación

AUTH-A33: ningún secreto llega a Vue/logs. AUTH-A34: dos instancias validan la misma sesión y revocación. AUTH-A35: una caída central bloquea nuevos canjes, no operaciones locales ya autorizadas. AUTH-A36: una caída local falla cerrada con 503.
