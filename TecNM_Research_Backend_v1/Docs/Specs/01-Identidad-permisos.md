# Identidad, usuarios locales y permisos

## Alcance y estado

La sesión de Investigación usa LoginControl y una sesión local revocable. El contrato aplicable para autenticación, aprovisionamiento de la identidad local, roles y permisos de la sesión, CSRF y logout está en [Authentication](Authentication/README.md). La sesión se consulta mediante `GET /api/v1/session/me`. La validación con el portal institucional real sigue pendiente (D01).

Este documento define los alcances de negocio y las operaciones administrativas propuestas. Los perfiles de investigador y estudiante se mantienen por separado según [02](02-Personas.md). Para localizar el perfil propio sin depender de un listado administrativo, consultar [13](13-Lecturas-para-interfaz.md).

## Contratos propuestos

| Método | Ruta bajo /api/v1 | Entrada | Respuesta |
|---|---|---|---|
| GET | `/users` | PageQuery, search | 200 lista administrativa; datos mínimos para selección |
| GET | `/users/{id}` | id | 200 perfil de referencia; propio o administrador |
| GET | `/users/{id}/roles` | id | 200 relaciones de roles existentes |
| POST | `/users/{id}/roles` | {roleId} | 201 relación |
| DELETE | `/users/{id}/roles/{id}` | usuario y relación | 204 baja lógica de asignación |

Las asignaciones no administran definiciones de rol ni permiso. La administración de asignaciones es propuesta bajo D02 y exige impedir el autoescalamiento. Cualquier sincronización adicional de usuarios requiere un acuerdo de integración propio.

## Política por recurso (propuesta conservadora)

| Actor/permiso | Lectura | Escritura |
|---|---|---|
| Público | Proyecciones expresamente publicadas | Ninguna |
| researcher + projects.read | Proyectos en que participa, CV propio | Con projects.edit: propuesta y seguimiento de proyectos donde es responsable vigente |
| student | Perfil propio y proyectos donde participa, según projects.read | Perfil propio; no presupuestos ni dictámenes |
| committee_member | Expedientes de envíos asignados a su membresía | reviews.write y membresía exacta para su dictamen |
| academic_authority | Expedientes para resolución | academic.authorize y rol activo para decisión formal |
| viewer + projects.read | Lectura interna cuyo ámbito se determine | Ninguna |
| administrator | Administración y consulta interna | Gestión operativa; no sustituye rol académico requerido por DB |

Los permisos son necesarios pero no sustituyen pertenencia, autoría ni rol que exige el trigger. projects.submit se exige además para postular/enviar; reports.export para exportación privada. reference_data.manage existe en seed pero no habilita nuevos CRUD de catálogos. No inventar permisos nuevos sin actualizar el seed y esta matriz. D02 debe definir alcance institucional de viewer/administración; hasta entonces limitar consulta al recurso autorizado y no publicar expedientes.

## Reglas y aceptación

1. Usuario local inactivo/eliminado no puede escribir aunque su credencial externa sea válida.
2. Solo relaciones usuario-rol y rol-permiso activas/no eliminadas y catálogos activos otorgan permisos. Invalidación tras revocar rol en siguiente petición o plazo de caché explícito; inicialmente consultar por petición.
3. GET `/api/v1/session/me` sin sesión válida devuelve 401. Una sesión válida sin roles informa `pending_permissions`. Una operación de negocio sin el permiso exigido se rechaza.
4. Modificar el body para atribuir auditoría a otro usuario no afecta actor persistido.
5. Revocar membresía/rol impide operaciones siguientes; el historial conserva actor anterior.
6. Académica requiere rol academic_authority aunque administrator posea permiso academic.authorize en datos DEMO.
