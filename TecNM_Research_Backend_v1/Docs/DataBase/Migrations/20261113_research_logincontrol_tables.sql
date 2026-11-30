/*
  TecNM Research — tablas locales para integración con LoginControl
  Fecha: 2026-11-13
  Referencia: Docs/Specs/Authentication/07-persistence.spec.md (AUTH-07).

  EJECUCIÓN
  1. Seleccionar la base existente de Investigación en pgAdmin/DBeaver/psql.
  2. Ejecutar ESTE ARCHIVO COMPLETO con una cuenta autorizada para crear objetos
     en el esquema access y referencias a access.users.
  3. Con psql: psql --dbname=NOMBRE_BASE --set=ON_ERROR_STOP=1 --file=20261113_research_logincontrol_tables.sql
     La conexión/contraseña se configura fuera de este archivo.

  Requiere PostgreSQL 13+ y access.users(id bigint PRIMARY KEY/UNIQUE).
  gen_random_uuid() está incluido en PostgreSQL 13+; no requiere uuid-ossp.
  Documentación: https://www.postgresql.org/docs/15/functions-uuid.html

  Es una migración ADITIVA DE UNA SOLA APLICACIÓN:
  - No borra ni modifica las tablas/usuarios/catálogos actuales.
  - Si falta access.users o existe cualquiera de las tres tablas nuevas, aborta.
    Esto evita ocultar un esquema parcial/incompatible con IF NOT EXISTS.
  - No crea usuarios, contraseñas, API keys, permisos ni datos de demostración.
  - Todo el DDL queda en una transacción. Si ocurre un error, hacer ROLLBACK
    antes de corregir y ejecutar de nuevo; no continuar con fragmentos sueltos.
  - No implementa login, limpieza, CSRF, TTL automático ni logout global:
    esas rutinas corresponden al backend y a su contrato con LoginControl.

  Ids de solicitudes/sesiones son UUID técnicos locales; user_id conserva bigint.
  Tablas de seguridad: sin is_visible/display_order/soft-delete de negocio.
  Los timestamps tienen zona horaria; enviar/mostrar UTC desde la aplicación.
*/

BEGIN;

SET LOCAL lock_timeout = '5s';
SET LOCAL statement_timeout = '60s';

-- Coordina dos ejecuciones simultáneas de esta misma migración.
SELECT pg_advisory_xact_lock(741025, 20261113);

DO $preconditions$
BEGIN
    IF current_setting('server_version_num')::integer < 130000 THEN
        RAISE EXCEPTION 'Esta migración requiere PostgreSQL 13 o posterior.';
    END IF;

    IF to_regclass('access.users') IS NULL THEN
        RAISE EXCEPTION 'Falta access.users. Ejecuta primero el esquema base de Investigación.';
    END IF;

    IF NOT EXISTS (
        SELECT 1
        FROM pg_attribute
        WHERE attrelid = to_regclass('access.users')
          AND attname = 'id'
          AND atttypid = 'bigint'::regtype
          AND attnum > 0
          AND NOT attisdropped
    ) THEN
        RAISE EXCEPTION 'access.users.id debe existir y ser bigint. Revisa el esquema antes de continuar.';
    END IF;

    IF to_regclass('access.login_attempts') IS NOT NULL
       OR to_regclass('access.user_sessions') IS NOT NULL
       OR to_regclass('access.auth_events') IS NOT NULL THEN
        RAISE EXCEPTION 'Alguna tabla de autenticación ya existe. La migración no sobrescribe objetos; revisa si ya fue aplicada.';
    END IF;
END;
$preconditions$ LANGUAGE plpgsql;

-- ============================================================================
-- 1. INTENTOS DE ACCESO Y CORRELACIÓN DEL NAVEGADOR
-- ============================================================================

CREATE TABLE access.login_attempts (
    id                  uuid         NOT NULL DEFAULT gen_random_uuid(),
    state_hash          bytea        NOT NULL,
    status              varchar(16)  NOT NULL DEFAULT 'pending',
    created_at          timestamptz  NOT NULL DEFAULT CURRENT_TIMESTAMP,
    expires_at          timestamptz  NOT NULL DEFAULT (CURRENT_TIMESTAMP + INTERVAL '120 seconds'),
    consumed_at         timestamptz  NULL,
    completed_at        timestamptz  NULL,
    return_path         varchar(1024) NULL,
    initiating_user_id  bigint       NULL,
    resolved_user_id    bigint       NULL,
    failure_code        varchar(64)  NULL,
    correlation_id      uuid         NOT NULL DEFAULT gen_random_uuid(),

    CONSTRAINT login_attempts_pkey PRIMARY KEY (id),
    CONSTRAINT login_attempts_state_hash_key UNIQUE (state_hash),
    CONSTRAINT login_attempts_initiating_user_fkey
        FOREIGN KEY (initiating_user_id) REFERENCES access.users (id)
        ON UPDATE NO ACTION ON DELETE RESTRICT,
    CONSTRAINT login_attempts_resolved_user_fkey
        FOREIGN KEY (resolved_user_id) REFERENCES access.users (id)
        ON UPDATE NO ACTION ON DELETE RESTRICT,

    CONSTRAINT login_attempts_id_not_empty
        CHECK (id <> '00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT login_attempts_correlation_not_empty
        CHECK (correlation_id <> '00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT login_attempts_state_hash_length
        CHECK (octet_length(state_hash) = 32),
    CONSTRAINT login_attempts_status_valid
        CHECK (status IN ('pending', 'exchanging', 'succeeded', 'failed')),
    CONSTRAINT login_attempts_expiration_valid
        CHECK (isfinite(created_at) AND isfinite(expires_at) AND expires_at > created_at),
    CONSTRAINT login_attempts_consumed_valid
        CHECK (consumed_at IS NULL OR
               (isfinite(consumed_at) AND consumed_at >= created_at AND consumed_at < expires_at)),
    CONSTRAINT login_attempts_completed_valid
        CHECK (completed_at IS NULL OR
               (isfinite(completed_at) AND completed_at >= created_at
                AND (consumed_at IS NULL OR completed_at >= consumed_at))),
    CONSTRAINT login_attempts_failure_code_valid
        CHECK (failure_code IS NULL OR failure_code ~ '^[a-z][a-z0-9_]{0,63}$'),
    CONSTRAINT login_attempts_return_path_shape
        CHECK (return_path IS NULL OR
               (left(return_path, 1) = '/'
                AND left(return_path, 2) <> '//'
                AND position(chr(92) IN return_path) = 0
                AND return_path !~ '[[:cntrl:]]')),
    CONSTRAINT login_attempts_state_consistent
        CHECK (
            (status = 'pending'
             AND consumed_at IS NULL AND completed_at IS NULL
             AND resolved_user_id IS NULL AND failure_code IS NULL)
            OR
            (status = 'exchanging'
             AND consumed_at IS NOT NULL AND completed_at IS NULL
             AND resolved_user_id IS NULL AND failure_code IS NULL)
            OR
            (status = 'succeeded'
             AND consumed_at IS NOT NULL AND completed_at IS NOT NULL
             AND resolved_user_id IS NOT NULL AND failure_code IS NULL)
            OR
            (status = 'failed'
             AND completed_at IS NOT NULL AND failure_code IS NOT NULL)
        )
);

CREATE INDEX login_attempts_expires_at_idx
    ON access.login_attempts (expires_at);

CREATE INDEX login_attempts_initiating_user_idx
    ON access.login_attempts (initiating_user_id)
    WHERE initiating_user_id IS NOT NULL;

CREATE INDEX login_attempts_resolved_user_idx
    ON access.login_attempts (resolved_user_id)
    WHERE resolved_user_id IS NOT NULL;

COMMENT ON TABLE access.login_attempts IS
    'Correlación local del ingreso original de LoginControl. No almacena ticket/code ni state en claro.';
COMMENT ON COLUMN access.login_attempts.state_hash IS
    'SHA-256 de los bytes UTF-8 del state hexadecimal exacto de 64 caracteres; 32 bytes de salida. Mismo algoritmo al crear y buscar.';
COMMENT ON COLUMN access.login_attempts.consumed_at IS
    'Inicio del canje local. Se establece atómicamente al pasar pending a exchanging; no equivale al canje central confirmado.';
COMMENT ON COLUMN access.login_attempts.resolved_user_id IS
    'Id local resuelto tras respuesta central comprobada; no es el UUID central.';
COMMENT ON COLUMN access.login_attempts.return_path IS
    'Ruta interna validada por backend. El CHECK solo valida forma básica; no sustituye allowlist, normalización y protección contra open redirect.';
COMMENT ON COLUMN access.login_attempts.correlation_id IS
    'Id de diagnóstico propio. No usar state, ticket o code como identificador de logs.';
COMMENT ON COLUMN access.login_attempts.expires_at IS
    'TTL local por defecto de 120 segundos. El servidor debe rechazar vencidos; PostgreSQL no elimina filas automáticamente.';

-- ============================================================================
-- 2. SESIONES LOCALES REVOCABLES DE INVESTIGACIÓN
-- ============================================================================

CREATE TABLE access.user_sessions (
    id                   uuid        NOT NULL DEFAULT gen_random_uuid(),
    user_id              bigint      NOT NULL,
    created_at           timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
    absolute_expires_at  timestamptz NOT NULL DEFAULT (CURRENT_TIMESTAMP + INTERVAL '60 minutes'),
    idle_expires_at      timestamptz NOT NULL DEFAULT (CURRENT_TIMESTAMP + INTERVAL '30 minutes'),
    last_seen_at         timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
    revoked_at           timestamptz NULL,
    revoked_reason       varchar(64) NULL,
    source_attempt_id    uuid        NOT NULL,

    CONSTRAINT user_sessions_pkey PRIMARY KEY (id),
    CONSTRAINT user_sessions_source_attempt_key UNIQUE (source_attempt_id),
    CONSTRAINT user_sessions_user_fkey
        FOREIGN KEY (user_id) REFERENCES access.users (id)
        ON UPDATE NO ACTION ON DELETE RESTRICT,
    CONSTRAINT user_sessions_source_attempt_fkey
        FOREIGN KEY (source_attempt_id) REFERENCES access.login_attempts (id)
        ON UPDATE NO ACTION ON DELETE RESTRICT,
    CONSTRAINT user_sessions_id_not_empty
        CHECK (id <> '00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT user_sessions_times_valid
        CHECK (isfinite(created_at) AND isfinite(absolute_expires_at)
               AND isfinite(idle_expires_at) AND isfinite(last_seen_at)
               AND absolute_expires_at > created_at
               AND idle_expires_at > created_at
               AND idle_expires_at <= absolute_expires_at
               AND last_seen_at >= created_at
               AND last_seen_at < idle_expires_at),
    CONSTRAINT user_sessions_revocation_consistent
        CHECK (
            (revoked_at IS NULL AND revoked_reason IS NULL)
            OR
            (revoked_at IS NOT NULL AND revoked_reason IS NOT NULL
             AND isfinite(revoked_at) AND revoked_at >= created_at
             AND revoked_reason ~ '^[a-z][a-z0-9_]{0,63}$')
        )
);

CREATE INDEX user_sessions_user_revoked_idx
    ON access.user_sessions (user_id, revoked_at);

CREATE INDEX user_sessions_absolute_expires_idx
    ON access.user_sessions (absolute_expires_at);

CREATE INDEX user_sessions_revoked_at_idx
    ON access.user_sessions (revoked_at)
    WHERE revoked_at IS NOT NULL;

COMMENT ON TABLE access.user_sessions IS
    'Sesiones revocables de Research. La cookie protegida ASP.NET referencia id; no se comparte la cookie/JWT de LoginControl.';
COMMENT ON COLUMN access.user_sessions.id IS
    'UUID local nuevo por ingreso. No entregar sin protección como cookie de autenticación.';
COMMENT ON COLUMN access.user_sessions.source_attempt_id IS
    'Una sesión por intento. La aplicación debe verificar, en la misma transacción, estado succeeded y resolved_user_id = user_id.';
COMMENT ON COLUMN access.user_sessions.absolute_expires_at IS
    'Límite absoluto local. No se extiende por actividad y no representa el vencimiento central, que el canje no entrega.';
COMMENT ON COLUMN access.user_sessions.idle_expires_at IS
    'Límite por inactividad local; su renovación no puede exceder el absoluto ni reactivar una sesión revocada/vencida.';
COMMENT ON COLUMN access.user_sessions.revoked_reason IS
    'Código interno: p. ej. logout, logout_all, local_account_disabled o replaced. No guardar texto de usuario ni datos personales.';

-- ============================================================================
-- 3. EVENTOS DE SEGURIDAD SIN SECRETOS NI PAYLOADS DE IDENTIDAD
-- ============================================================================

CREATE TABLE access.auth_events (
    id              bigint      GENERATED BY DEFAULT AS IDENTITY,
    occurred_at     timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
    event_type      varchar(64) NOT NULL,
    result          varchar(32) NOT NULL,
    user_id         bigint      NULL,
    session_id      uuid        NULL,
    correlation_id  uuid        NOT NULL DEFAULT gen_random_uuid(),
    error_code      varchar(64) NULL,

    CONSTRAINT auth_events_pkey PRIMARY KEY (id),
    CONSTRAINT auth_events_user_fkey
        FOREIGN KEY (user_id) REFERENCES access.users (id)
        ON UPDATE NO ACTION ON DELETE RESTRICT,
    CONSTRAINT auth_events_occurred_at_valid
        CHECK (isfinite(occurred_at)),
    CONSTRAINT auth_events_type_valid
        CHECK (event_type ~ '^[a-z][a-z0-9_]{0,63}$'),
    CONSTRAINT auth_events_result_valid
        CHECK (result IN ('info', 'success', 'failure', 'denied', 'unavailable')),
    CONSTRAINT auth_events_error_code_valid
        CHECK (error_code IS NULL OR error_code ~ '^[a-z][a-z0-9_]{0,63}$'),
    CONSTRAINT auth_events_session_not_empty
        CHECK (session_id IS NULL OR session_id <> '00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT auth_events_correlation_not_empty
        CHECK (correlation_id <> '00000000-0000-0000-0000-000000000000'::uuid)
);

CREATE INDEX auth_events_occurred_at_idx
    ON access.auth_events (occurred_at);

CREATE INDEX auth_events_user_occurred_idx
    ON access.auth_events (user_id, occurred_at DESC)
    WHERE user_id IS NOT NULL;

CREATE INDEX auth_events_session_idx
    ON access.auth_events (session_id)
    WHERE session_id IS NOT NULL;

CREATE INDEX auth_events_correlation_idx
    ON access.auth_events (correlation_id);

COMMENT ON TABLE access.auth_events IS
    'Eventos mínimos de autenticación: sin API keys, state/code/ticket, cookies, correos ni payload JSON libre. Retención mediante rutina separada.';
COMMENT ON COLUMN access.auth_events.event_type IS
    'Código interno: login_started, login_rejected, exchange_failed, identity_created, identity_conflict, session_created, session_revoked, session_expired o permission_denied.';
COMMENT ON COLUMN access.auth_events.result IS
    'info: inicio/información; success: éxito; failure: fallo; denied: rechazo de acceso; unavailable: dependencia no disponible.';
COMMENT ON COLUMN access.auth_events.user_id IS
    'Usuario local conocido; NULL antes de comprobar identidad. No inventar un actor administrativo para eventos anónimos.';
COMMENT ON COLUMN access.auth_events.session_id IS
    'Referencia diagnóstica SIN FK a user_sessions para permitir retenciones independientes. No es una credencial.';
COMMENT ON COLUMN access.auth_events.correlation_id IS
    'Reutilizar el correlation_id del intento cuando corresponda; el DEFAULT solo sirve para eventos sin intento previo.';

/*
  REGLAS QUE DEBE APLICAR EL BACKEND (los CHECK validan filas, no el historial):
  - Generar state con 32 bytes criptográficos, codificar en 64 hex y guardar
    únicamente SHA-256 del texto exacto en state_hash.
  - pending -> exchanging con UPDATE condicional y una sola fila afectada;
    comprobar cookie, state y expires_at antes del canje entre backends.
  - succeeded/failed son terminales; consumed_at y revoked_at no se revierten.
  - Crear sesión y marcar succeeded en una transacción local breve; validar
    que resolved_user_id sea el mismo user_id de la sesión.
  - No mantener transacciones abiertas mientras se llama a LoginControl.
  - Autenticar únicamente si la cuenta está activa/no borrada, y la sesión
    no está revocada ni vencida por ninguno de sus dos límites.
  - Ejecutar retención por lotes; borrar primero sesiones y luego intentos
    referenciados, sin borrar usuarios. Los eventos tienen retención propia.
  - Creación/revocación y su evento deben confirmarse en la misma transacción.
  - Asignar permisos de DB mínimos mediante el procedimiento del despliegue:
    este archivo no cambia roles, propietarios, GRANTs ni credenciales.
*/

COMMIT;

-- Comprobación de inventario: solo lectura.
SELECT table_schema, table_name
FROM information_schema.tables
WHERE table_schema = 'access'
  AND table_name IN ('login_attempts', 'user_sessions', 'auth_events')
ORDER BY table_name;
