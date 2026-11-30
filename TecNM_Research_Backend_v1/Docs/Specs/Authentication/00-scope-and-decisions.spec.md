# AUTH-00 · Alcance y decisiones

## Hechos comprobados

1. El `.csproj` actual de Research usa .NET 10, EF Core y Npgsql. No se debe planificar una migración desde .NET 8 como requisito de login.
2. `Program.cs` no configura autenticación; `SharedServicesRegistration` registra `DevelopmentActor`.
3. `access.users` usa Id `long`, IdentityProvider y ExternalSubject; la pareja tiene índice único. Los identificadores centrales son UUID y no se sustituyen por el Id local.
4. Existen `access.c_roles`, `c_permissions`, `users_roles` y `roles_permissions`; no se crean CRUDs de catálogos en este alcance.
5. La guía central entrega identidad básica, sin permisos, JWT central, identificador de sesión central o vencimiento central.
6. `AGENTS.md` del backend conserva referencias a Residencias, Razor, `src/` y contratos distintos. Las instrucciones explícitas del usuario y el código actual de Research prevalecen para este trabajo.

## Decisiones normativas propuestas para Research

| Tema | Decisión |
| --- | --- |
| URL de recepción | `GET /api/v1/session/logincontrol` en el origen público de Research. |
| Autenticación local | Cookie protegida por ASP.NET Core Data Protection, con referencia a una sesión revocable en PostgreSQL. |
| Duración absoluta local | 60 minutos desde el canje exitoso. |
| Inactividad local | 30 minutos; la actividad puede mover este límite, nunca el absoluto. |
| Correlación | 32 bytes criptográficos, 64 caracteres hexadecimales, cookie propia y registro por intento; 120 segundos. |
| Identidad externa | IdentityProvider=`tecnm-logincontrol`; ExternalSubject=UUID central en formato D minúsculo. |
| Primer ingreso | Aprovisionar usuario local activo sin roles; mostrar cuenta pendiente de permisos. No crear perfil de investigador/estudiante automáticamente. |
| Correo primario | Microsoft si está presente; de lo contrario Google. No vincular cuentas por correo. |
| Sesión previa de otra identidad | Rechazar el reemplazo silencioso; solicitar cerrar Research e iniciar de nuevo desde el portal. |
| Cierre | Local al módulo; permitir cerrar sesión actual y todas las sesiones propias de Research. |
| Entrada directa | Guardar destino interno y enviar al portal; el usuario selecciona Investigación. El contrato central no retorna destinos arbitrarios. |
| Publicación | Frontend y `/api` bajo un mismo origen HTTPS mediante proxy. |

Estas duraciones locales son independientes de la hora central: el canje no entrega su vencimiento. Una sesión Research puede durar más que el tiempo restante de la sesión central. No afirmar sincronización entre ambas.

## Incluido

Receptor, cliente de canje, identidad local, cookie, persistencia de sesión, CSRF, me, logout, logout-all local, validación de roles/permisos actuales, actor local, UI de acceso y errores, operación, pruebas y ajustes documentales.

## Excluido

Contraseñas locales, recuperación de contraseñas, Google/Microsoft en Research, API keys en Vue, compartir cookies entre dominios, compartir secretos JWT centrales, PKCE para módulos, refresh tokens locales, CRUD de catálogos, asignación automática de administrador, administración completa de usuarios, permisos de negocio nuevos sin spec, cierre global y revocación central inmediata.

## Criterios

- AUTH-A01: ingreso desde el portal sin solicitar credenciales en Research.
- AUTH-A02: una identidad central solo corresponde a un usuario local.
- AUTH-A03: identidad autenticada no implica permiso de negocio.
- AUTH-A04: logout y vencimiento locales se cumplen en servidor.
- AUTH-A05: límites centrales aparecen en interfaz/documentación y no se presentan como funciones disponibles.
