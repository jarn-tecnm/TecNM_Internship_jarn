# AUTH-10 · Implementación, dependencias y documentación

## Organización propuesta

Conservar Features/ y Common/ actuales. Namespace `TecNM.Research`. Sin Repository genérico, Mediator obligatorio, microservicios nuevos o capa de abstracción por cada método. Código corto, nombres explícitos y comentarios que expliquen las decisiones de seguridad para el estudiante.

| Archivo objetivo | Responsabilidad |
| --- | --- |
| Features/Authentication/LoginControlAccess.cs | Controller del receptor y servicio coordinador de ticket/state/code. Dividir solo si supera una responsabilidad comprensible. |
| Features/Authentication/LoginControlClient.cs | DTOs externos, HttpClient tipado, validación de respuesta y errores de proveedor. |
| Features/Authentication/LocalIdentity.cs | Buscar/aprovisionar/sincronizar la pareja externa. |
| Features/Authentication/LocalSessions.cs | Controller me/csrf/logout/logout-all y servicio de sesiones. |
| Features/Authentication/SessionNavigation.cs | start y validación de destino/cookie de retorno. |
| Features/Authentication/AuthenticationRegistration.cs | AddAuthenticationModule, Options, cookie/antiforgery, HttpClient y servicios. |
| Common/HttpCurrentActor.cs | Id local autenticado para auditoría. |
| Common/ResearchAuthorization.cs | Políticas de permisos y rol local activo; no matriz del cliente. |
| Features/Authentication/AuthEvents.cs | Eventos de seguridad con datos mínimos. |
| Features/Authentication/AuthenticationCleanup.cs | Limpieza por lotes con scope EF y cancelación. |
| Entities/Data parciales | Entidades/mapeos técnicos nuevos después de migración/scaffold, sin editar lógica en generados. |

Los nombres son propuesta de archivos, no declaraciones de existencia. DTOs pequeños pueden quedar junto al servicio. Separar coordinador de acceso, sesión local y cliente externo ayuda a probar sus fronteras sin producir docenas de slices mínimas.

## Orden de implementación

| Paso | Dependencia | Resultado verificable |
| --- | --- | --- |
| 1 | Paquete de specs | Alinear AGENTS.md y confirmar configuración de ambiente, módulo/callback y política de primer ingreso. |
| 2 | Inventario DB actual | Script aditivo, entidades/mapeos y pruebas de restricciones. |
| 3 | Configuración privada | Cliente central y dobles HTTP; errores, timeout y no redirect/retry. |
| 4 | 2+3 | Receptor/correlación, consumo atómico y pruebas negativas/concurrentes. |
| 5 | 2+4 | Identidad y aprovisionamiento sin roles, conflictos y auditoría. |
| 6 | 5 | Sesión cookie, me, CSRF, logout/logout-all, vencimiento y revocación. |
| 7 | 6 | HttpCurrentActor, políticas y cobertura de APIs existentes; bloquear rutas sin política. |
| 8 | 6+7 | Store, guards, navegación y mensajes Vue. |
| 9 | 8 | Proxy HTTPS, Data Protection compartida, limpieza, métricas y límites. |
| 10 | Todos | Suite 09 y recorrido real de pruebas con LoginControl. |

Antes de permitir tráfico de producción, 6 y 7 deben desplegarse juntos: no habilitar cookie y dejar endpoints de escritura sin autorización/CSRF.

## Ajustes que se deben integrar en AGENTS.md de Research

No reemplazar el archivo entero con instrucciones de Residencias. Integrar estas reglas como corrección de secciones contradictorias:

1. Proyecto: sistema de investigación TecNM; backend REST ASP.NET Core .NET 10/EF Core/PostgreSQL según csproj; frontend Vue 3 separado.
2. Vertical slices en Features/, con controller, servicio y DTOs juntos cuando sea legible; sin Repository obligatorio ni estructura src/ ficticia.
3. LoginControl autentica mediante ticket/state/code y API key de backend; Research mantiene sesión local. Prohibidos credenciales locales, API key en frontend, JWT central compartido y PKCE en este contrato original.
4. Specs de autenticación: Docs/Specs/Authentication/README.md; no usar specs de residencias de la raíz como contrato de Research.
5. DB-first: Entities y AppDbContext generados no contienen lógica manual; usar parciales y registro existente. No forzar BaseEntity sobre clases scaffold. Tablas técnicas de seguridad tienen contrato específico de AUTH-07.
6. ICurrentActor viene exclusivamente de sesión local validada en tráfico real. DevelopmentActor no es una autorización ni bypass habilitado por environment.
7. Roles y permisos exactos, desde DB; la UI no decide seguridad y el acceso central no implica administrador local.
8. Cookies HttpOnly/Secure, antiforgery en mutaciones y rutas backend 401/403 JSON; recepción correlacionada sin logs de query.
9. No crear CRUDs de catálogos ni seeds de usuarios reales. Usar roles existentes y registrar cualquier dato de inicialización requerido mediante procedimiento separado revisable.
10. Verificar build/pruebas reales antes de afirmar implementación, y no ejecutar scripts contra bases reales como comprobación rutinaria.

En AGENTS.md frontend sustituir reglas heredadas de JWT/sessionStorage y permisos de Residencias por AUTH-06. Conservar las convenciones de estilo/componentes vigentes y las instrucciones del usuario.

## Program.cs y API.md

Registrar AuthenticationModule y HttpContextAccessor; configurar trusted forwarded headers antes de HTTPS, CORS de origen exacto si aplica, Authentication antes de Authorization, rate limiting en orden compatible con usuario/IP, y MapControllers. Usar ProblemDetails y handler existentes. No tomar el orden textual de este párrafo como receta sin revisar middleware por endpoint.

AddResearchSharedServices no puede volver a registrar DevelopmentActor después de HttpCurrentActor. Cambiar el registro en origen, no depender del orden accidental de DI. Actualizar Docs/API.md con contratos 04 y alcance local del logout. Mantener API CRUD y paginación existentes fuera de los cambios de seguridad necesarios.

## Hecho y pendiente

Entregar las specs no equivale a implementar; hacer commit/push/deploy solo con instrucción que lo solicite. Las modificaciones de runtime, SQL y frontend se realizan en una tarea posterior. Registrar fuente central y su commit para detectar cambios de contrato antes de desplegar.
