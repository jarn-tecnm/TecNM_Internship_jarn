-- Ejecutar sobre la base de Research que ya tenga las tablas de autenticación.
BEGIN;
SET LOCAL lock_timeout = '5s';

ALTER TABLE access.user_sessions ALTER COLUMN source_attempt_id DROP NOT NULL;
COMMENT ON COLUMN access.user_sessions.source_attempt_id IS
    'NULL para el acceso de pruebas en Development. Las sesiones de LoginControl conservan un intento exitoso único.';

COMMIT;
