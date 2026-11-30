# AUTH-07 · Persistencia y migraciones

## Reutilización

Reutilizar access.users y las relaciones de permisos. No renombrar/pluralizar tablas o campos existentes ni modificar clases scaffold manualmente. El mapeo actual contiene columnas IsActive; comprobar nombres reales/quoting en PostgreSQL y corregir drift con un cambio separado y probado, no asumir que todas son snake_case.

No guardar tablas centrales modules/user_modules/auth_tokens en Research ni consultar su base directamente. La única interfaz central es HTTP. No agregar passwords locales.

## Tablas técnicas nuevas propuestas

Estas tablas representan estado de seguridad, no catálogos ni registros de negocio. Sus contratos tienen columnas específicas, sin IsVisible/DisplayOrder o soft-delete reutilizado como revocación. No heredan BaseEntity ni IAuditedRecord; documentar esta diferencia en AGENTS.md.

### access.login_attempts

| Columna | Tipo | Regla |
| --- | --- | --- |
| id | uuid PK | Aleatorio, identifica correlación local. |
| state_hash | bytea NOT NULL UNIQUE | SHA-256 de state; longitud 32. |
| status | varchar(16) NOT NULL | pending, exchanging, succeeded o failed. |
| created_at | timestamptz NOT NULL | UTC. |
| expires_at | timestamptz NOT NULL | created_at + 120 s; mayor que created_at. |
| consumed_at | timestamptz NULL | Obligatorio al pasar a exchanging; no vuelve a null. |
| completed_at | timestamptz NULL | Obligatorio en succeeded/failed. |
| return_path | varchar(1024) NULL | Solo ruta interna validada. |
| initiating_user_id | bigint NULL FK users | Si existía sesión local validada al recibir ticket; no identifica aún al usuario central. |
| resolved_user_id | bigint NULL FK users | Se establece solo tras identidad comprobada y usuario resuelto. |
| failure_code | varchar(64) NULL | Enum interno, no mensaje remoto/PII. |
| correlation_id | uuid NOT NULL | Diagnóstico propio, no state. |

Índices: state_hash único, expires_at para limpieza y initiating_user_id si se usa para cancelar intentos propios. CHECK de estados/transiciones coherentes en aplicación y restricciones de forma en DB. No almacenar ticket, code, cookie completa ni state en claro.

### access.user_sessions

| Columna | Tipo | Regla |
| --- | --- | --- |
| id | uuid PK | Nuevo por cada ingreso exitoso; referencia dentro de cookie protegida. |
| user_id | bigint NOT NULL FK users | Id local. |
| created_at | timestamptz NOT NULL | Inicio local. |
| absolute_expires_at | timestamptz NOT NULL | created_at + 60 min. |
| idle_expires_at | timestamptz NOT NULL | <= absolute_expires_at. |
| last_seen_at | timestamptz NOT NULL | Actividad registrada en servidor. |
| revoked_at | timestamptz NULL | Marca revocación; nunca se borra para restaurar sesión. |
| revoked_reason | varchar(64) NULL | logout, logout_all, local_account_disabled, replaced u otro enum documentado. |
| source_attempt_id | uuid NOT NULL UNIQUE FK login_attempts | Un intento produce como máximo una sesión. |

Índices: (user_id, revoked_at), absolute_expires_at y, si lo justifica el plan, índice de sesiones no revocadas. CHECK de duraciones y revoked_reason coherente. FKs con RESTRICT/NO ACTION; no borrar usuarios/sesiones para simular cierre. Cookie contiene Id local protegido y nunca un secreto central. No es necesario almacenar copia de cookie ni hash de ticket ASP.NET.

### access.auth_events

Registro de seguridad acotado: id bigint identity, occurred_at timestamptz, event_type varchar(64), result varchar(32), user_id bigint nullable FK, session_id uuid nullable, correlation_id uuid, error_code varchar(64) nullable. session_id es referencia diagnóstica sin FK para permitir retención independiente. Sin payload JSON libre con datos recibidos. No incluir IP o UserAgent por defecto: si se necesitan, definir propósito, retención y minimización antes de agregarlos.

No reutilizar access.audit_logs sin verificar su contrato real y obligatoriedad de campos. AuthEventsService maneja estos eventos; la auditoría de negocio sigue su mecanismo vigente. Los eventos de creación/revocación se escriben en la misma transacción local que el estado. Fallar esa escritura hace fallar la operación. Eventos de rechazo anónimo pueden ir a logging estructurado si la base no está disponible; nunca autenticar por no poder auditar.

## Migración y scaffold

1. Inventariar schema real, índices, FKs y proveedor/subject de usuarios existentes; respaldo y plan de reversión.
2. Preparar script aditivo versionado para las tres tablas; no sustituir el instalador completo en una base con datos.
3. Probar migración en copia aislada y validar datos existentes intactos.
4. Aplicar mediante procedimiento autorizado de despliegue, no al arrancar automáticamente la aplicación.
5. Regenerar entidades con las opciones DB-first utilizadas por el proyecto y revisar diff. Extensiones, handlers y mapeos manuales en archivos parciales/separados; respetar OnModelCreatingPartial y evitar mapeos duplicados.
6. Añadir nuevas tablas al instalador de bases nuevas en la implementación. No crear funcionalidades de catálogo ni semillas de usuarios/roles reales.

Este paquete define el esquema, no entrega ni ejecuta una migración SQL. Su script ejecutable se produce durante la implementación y se valida contra el esquema desplegado.

## Retención y limpieza propuesta

Cada 15 minutos, trabajo idempotente por lotes: pending/exchanging vencidos → failed; eliminar intentos sin sesión y terminados hace más de 24 horas. Las sesiones se conservan 30 días después de su cierre/vencimiento; eliminar primero sesiones y luego intentos referenciados cuando cumplan retención. Auth_events: 90 días. Sin bloqueo de tablas completas ni borrado de usuarios. Son valores operativos propuestos configurables, no requisitos institucionales confirmados.

## Aceptación

AUTH-A29: índice de identidad y source_attempt_id impiden duplicados. AUTH-A30: rotación/reinicio de aplicación no pierde estado revocable. AUTH-A31: limpieza respeta FKs y retención. AUTH-A32: scaffold no borra lógica de autenticación.
