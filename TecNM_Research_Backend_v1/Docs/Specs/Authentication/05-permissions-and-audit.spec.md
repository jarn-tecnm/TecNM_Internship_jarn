# AUTH-05 · Autorización y auditoría

## Fuentes de permisos

LoginControl autoriza entrada al módulo, no sus acciones internas. Resolver permisos desde `access.users_roles` → `access.c_roles` → `access.roles_permissions` → `access.c_permissions`. En cada nivel exigir IsActive=true y DeletedAt=null. IsVisible es presentación, no autorización. Unión exacta de códigos; sin coincidencia por prefijo, sin jerarquía implícita y sin fallback de roles del frontend.

Me, logout, logout-all y csrf no necesitan un permiso de negocio. Usuario sin roles puede ver pendiente de permisos; no listados académicos. El rol central no se recibe en el canje y no se debe inferir. El rol local `administrator` solo existe si está asignado localmente y activo.

Consultar cuenta/sesión al autenticar y permisos al autorizar; memoizar por solicitud, sin caché intersolicitud en esta primera versión. Cambios locales se aplican en la siguiente solicitud. No agregar CRUD de c_roles/c_permissions como parte de login ni crear endpoints para editar roles desde el propio usuario.

## Protección de APIs actuales

FallbackPolicy exige autenticación. AllowAnonymous solo para health, start, callback y csrf, y para una ruta pública de consulta cuando exista una spec que delimite su DTO y filtros. El login no convierte automáticamente calls/open o descargas en públicas.

| Recurso existente | Política inicial de integración |
| --- | --- |
| Calls, requisitos y document-requirements de gestión | Rol local administrator activo para lecturas de gestión y mutaciones. |
| Call-types y document-types existentes | Administrator activo; no crear funcionalidades de catálogo nuevas. |
| Document-templates, versiones y descargas | Administrator activo hasta que otra spec habilite consulta con DTO/filtros públicos específicos. |
| Documents: carga | Usuario con projects.edit y perfil investigador activo; UploadedBy se obtiene del actor. Administrator activo puede operar conforme a las reglas del recurso. |
| Documents: listado/metadatos/descarga | Administrator activo o autor local del documento; filtrar listado y comprobar recurso antes de entregar bytes. |
| Documents: references | Administrator activo, pues incluye referencias de otros procesos. |
| Documents: PUT/DELETE | Mantener rechazo de inmutabilidad del dominio después de comprobar autenticación/autorización. |
| Nuevos endpoints de proyectos/revisión | Política de su spec de módulo; denegados hasta existir regla explícita. |

Esta es una base conservadora para activar autenticación sin dejar APIs de gestión abiertas. No equivale a la matriz final de todo el sistema. Compartir documentos con colaboradores y consulta pública requiere evaluar sus relaciones de proyecto en specs específicas; `projects.read` no concede acceso a todos los archivos.

Un recurso ajeno de documentos responde 404 de manera uniforme para evitar enumeración; falta general de permiso de operación responde 403. No confiar en actorId, uploadedBy o roles del cuerpo/query/headers. Evitar IDOR en metadatos y stream, no solo en el menú.

## Códigos existentes, sin semillas nuevas

El SQL revisado contiene roles administrator, researcher, student, committee_member, academic_authority y viewer; permisos projects.edit, projects.read, projects.submit, reviews.write, academic.authorize, reports.export y reference_data.manage. Su presencia en SQL demo no garantiza que estén en producción. Validar existencia/estado en el inventario de despliegue; no importar usuarios demo ni asignaciones masivas.

Las políticas administrativas anteriores pueden comprobar rol activo sin agregar permisos nuevos. Los permisos de dominio usan las relaciones existentes y las restricciones de propiedad. No equiparar administrator con bypass de reglas contables, documentos inmutables o filtros de negocio.

## Actor y eventos

Reemplazar el registro de ICurrentActor en producción por HttpCurrentActor: Id local long de NameIdentifier solo si ResearchSession validó sesión/cuenta. Prohibido Development:ActorUserId como fallback de autenticación. Las mutaciones protegidas fallan si no hay actor; nunca toman un actor enviado por cliente.

Eventos: login_started, login_rejected, exchange_failed, identity_created, identity_conflict, session_created, session_revoked, session_expired, permission_denied. Guardar UTC, correlationId propio, resultado, Id local cuando exista y categoría de error. No registrar state/code/ticket, API key, cookie o payload de identidad completo. No duplicar mensajes de expiración por cada petición; evento idempotente por sesión.

Auditoría de negocio CreatedBy/UpdatedBy/DeletedBy usa el Id local y conserva sus FKs. Los eventos anónimos no inventan un usuario administrativo. El almacén de eventos se define en 07.

## Aceptación

AUTH-A21: revocar un rol elimina su efecto en la siguiente petición. AUTH-A22: el frontend no puede conceder permisos. AUTH-A23: un usuario no descarga documentos ajenos conociendo su Id. AUTH-A24: CreatedBy corresponde al usuario local autenticado.
