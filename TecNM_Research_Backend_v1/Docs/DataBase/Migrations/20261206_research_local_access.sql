-- Ejecutar como propietario sobre una base Research existente.
BEGIN;
SET LOCAL lock_timeout = '5s';

ALTER TABLE access.user_sessions ALTER COLUMN source_attempt_id DROP NOT NULL;
ALTER TABLE access.user_sessions
    ADD COLUMN IF NOT EXISTS password_authenticated boolean NOT NULL DEFAULT false,
    ADD COLUMN IF NOT EXISTS second_factor_verified boolean NOT NULL DEFAULT false;

CREATE TABLE IF NOT EXISTS access.local_credentials (
    id bigint PRIMARY KEY REFERENCES access.users (id) ON DELETE CASCADE,
    password_hash varchar(256) NOT NULL,
    failed_attempts integer NOT NULL DEFAULT 0 CHECK (failed_attempts >= 0),
    locked_until timestamptz,
    last_code_at timestamptz
);

CREATE TABLE IF NOT EXISTS access.local_access_challenges (
    id uuid PRIMARY KEY,
    user_id bigint NOT NULL REFERENCES access.users (id) ON DELETE CASCADE,
    purpose varchar(16) NOT NULL CHECK (purpose IN ('login', 'password')),
    email varchar(320) NOT NULL,
    proof_hash bytea NOT NULL CHECK (octet_length(proof_hash) = 32),
    code_hash bytea CHECK ((purpose = 'login') = (code_hash IS NOT NULL) AND
        (code_hash IS NULL OR octet_length(code_hash) = 32)),
    failed_attempts integer NOT NULL DEFAULT 0 CHECK (failed_attempts BETWEEN 0 AND 5),
    expires_at timestamptz NOT NULL,
    UNIQUE (user_id, purpose)
);
CREATE INDEX IF NOT EXISTS local_access_challenges_expires_ix ON access.local_access_challenges (expires_at);
CREATE INDEX IF NOT EXISTS users_login_email_ix ON access.users (lower(btrim(email))) WHERE deleted_at IS NULL;

COMMENT ON COLUMN access.user_sessions.source_attempt_id IS
    'Intento institucional si existe. NULL para acceso local por contraseña o acceso de pruebas en Development.';
COMMIT;
