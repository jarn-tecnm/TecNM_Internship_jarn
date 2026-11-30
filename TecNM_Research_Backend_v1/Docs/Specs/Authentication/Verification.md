# Evidencia de implementación — 13 de noviembre de 2026

## Implementado

- Flujo original de recepción, correlación por intento, autorización en navegador y canje único backend-backend. Sin PKCE ni cambios a LoginControl.
- HttpClient con límite de cuerpo, timeout, sin redirects/cookies/retries. Errores de red/contrato saneados.
- Pareja de identidad externa estable, provisión sin roles, rechazo de desactivados y conflictos; sin apropiación por email.
- Cookie ASP.NET protegida y sesión local revocable en PostgreSQL; me, CSRF, logout actual y logout-all local.
- Cancelación/canje concurrentes, sesiones de misma identidad y rechazo de cambio silencioso de cuenta.
- Permisos exactos actuales desde DB, actor local, políticas de gestión y restricción por propietario en documentos.
- Auditoría de seguridad, limpieza por lotes, métricas y límites por IP/etapa.
- Store Vue en memoria, guards, acceso/pending/errores, sesión vencida y confirmación de cierre local.
- HTTPS explícito; proxy confiable, key ring persistente, setup y ejemplo Nginx.
- Specs y AGENTS.md de Research alineados. Migración aditiva, permisos opcionales y actualización del instalador descartable.

## Verificaciones ejecutadas

| Verificación | Resultado |
| --- | --- |
| Build backend y proyecto de pruebas (.NET SDK 10.0.404) | Sin errores ni advertencias. |
| Integración backend con PostgreSQL 17.11 real y LoginControl HTTP simulado | 50 pruebas aprobadas. |
| Inicialización SQL completa en un servidor descartable | Tablas/constraints creadas; sin usar base del usuario. |
| Script opcional de permisos en ese servidor | Aplicado con cuenta de pruebas autorizada. |
| Pruebas frontend con Node | 7 aprobadas. |
| Build de producción frontend (Vite 8.2.2) | Aprobado. |
| Sintaxis bash de scripts/research/test-auth.sh | Aprobada. |
| git diff --check | Sin errores de whitespace. |

La prueba local de PostgreSQL se ejecutó con binarios extraídos en un directorio temporal y servidor nuevo descartable. El script portable Docker/CI quedó preparado; no se afirma que Docker se haya ejecutado en este entorno.

Casos destacados del backend: correlación ausente/alterada, parámetros duplicados, dos pestañas, callback concurrente con un solo canje, provisión concurrente, errores centrales 400/401/403/409/429/500/302, JSON/cuerpo inválido, timeout real sin retry, cuentas bloqueadas, cambios de correo, conflicto de identidad, revocación y replay de cookie, cierre de todas las sesiones locales, límites de inactividad/absoluto, CSRF y multipart, destinos externos, roles revocados, documentos ajenos, dos instancias con key ring/DB compartidos, caída del almacén de sesiones, limpieza y cierre durante/después de canje.

Las 50 pruebas no equivalen una a una a los 49 escenarios del plan. El plan incluye comprobaciones centrales/de infraestructura que no pueden certificarse con proveedor simulado.

## Pendientes externos, sin afirmar pruebas realizadas

- Registro de módulo/callback y asignación de usuario institucional en LoginControl real.
- ModuleId, API key, URLs y certificados reales; conexión y permisos de la base desplegada.
- Recorrido de navegador con proveedor central real, MFA/Google/Microsoft y cuentas institucionales autorizadas.
- Revisión visual en navegador y validación del proxy/APM de producción, especialmente logs de query/cookies.
- Ensayo de caída de nodos, restauración real del key ring y prueba de carga con capacidad acordada; la prueba de dos instancias usa TestServer independientes, no un balanceador productivo.
- Reejecución del scaffold con las opciones reales del equipo y revisión de diff. Entidades nuevas en archivos de tabla separados y mapeo parcial; no se modificó AppDbContext.cs generado.
- Cuota agregada en gateway si se despliegan múltiples réplicas; el rate limiter local no garantiza límite global.
- Administración inicial de vinculación/roles reales por procedimiento autorizado; el primer login no crea administradores.

## Límites deliberados del contrato original

No hay cierre global, revocación central instantánea, refresh central o vencimiento central comunicado al módulo. No se inventaron endpoints para ofrecerlos. Las sesiones locales pueden continuar después del cierre central; duran como máximo su límite absoluto local. Véase 11-central-limitations.spec.md.
