# Identidad, usuarios locales y permisos

## Alcance y estado

Existentes: ICurrentActor y DevelopmentActor en Common/ApiSupport.cs; tablas access.users, c_roles, c_permissions, users_roles, roles_permissions. Faltante: autenticación de la macroplataforma, autorización de endpoints y filtros por recurso. Program.cs no configura UseAuthentication/UseAuthorization. Un paquete JWT instalado no equivale a integración activa.

La macroplataforma inicia sesión. Esta API valida la credencial que entregue mediante contrato aún pendiente D01. No aceptar userId ni roles de un encabezado libre o body como autenticación. No crear `/auth/login`, contraseñas ni recuperación de cuentas. DevelopmentActor solo Development; operaciones privadas en producción requieren identidad validada y usuario local activo.

## Contratos propuestos

| Método | Ruta bajo /api/v1 | Entrada | Respuesta |
|---|---|---|---|
| GET | `/me` | Credencial validada | 200 {id,givenName,familyName,email,roles,permissions,researcherId,studentId} |
| GET | `/users` | PageQuery, search | 200 lista administrativa; datos mínimos para selección |
| GET | `/users/{id}` | id | 200 perfil de referencia; propio o administrador |
| POST | `/integration/users/sync` | identityProvider, externalSubject, email, givenName, familyName | 200 {id,created,updated} |
| GET | `/users/{id}/roles` | id | 200 relaciones de roles existentes |
| POST | `/users/{id}/roles` | {roleId} | 201 relación |
| DELETE | `/users/{id}/roles/{id}` | usuario y relación | 204 baja lógica de asignación |

Sync solo cliente de servicio autenticado y autorizado, no usuario final; mecanismo exacto pendiente D01. Upsert por (identity_provider,external_subject), no por email; nunca otorga roles incluidos por el cliente ni reemplaza el sujeto al actualizar. Las asignaciones no administran definiciones de catálogos: no CRUD de roles, permisos ni roles_permissions en esta fase; estos últimos se inicializan por script. La administración de asignaciones es propuesta y exige impedir autoescalamiento. No sincronizar masivamente de un módulo externo sin contrato acordado.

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
3. GET /me sin credencial: 401; con credencial inválida: 401; sin permisos: 403 en ruta protegida.
4. Repetir sync del mismo sujeto: mismo id sin duplicados; email compartido no fusiona sujetos.
5. Modificar el body para atribuir auditoría a otro usuario no afecta actor persistido.
6. Revocar membresía/rol impide operaciones siguientes; el historial conserva actor anterior.
7. Académica requiere rol academic_authority aunque administrator posea permiso academic.authorize en datos DEMO.

No implementar formato de token, issuer, audience o claves mediante valores inventados; D01 bloquea solo integración productiva, no la documentación ni el diseño de módulos.
