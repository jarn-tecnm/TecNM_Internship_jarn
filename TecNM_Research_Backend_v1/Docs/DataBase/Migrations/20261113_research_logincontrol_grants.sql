-- OPCIONAL: si las tablas se crearon con una cuenta distinta del usuario de aplicación.
-- Revisar el rol antes de ejecutar. El instalador del repositorio usa tecnm_user_research;
-- si ConnectionStrings utiliza otro, sustituir explícitamente el destinatario.
-- No crea roles, no cambia contraseñas/propietarios y no concede permisos administrativos.
BEGIN;
DO $$
BEGIN
    IF to_regrole('tecnm_user_research') IS NULL THEN
        RAISE EXCEPTION 'No existe el rol esperado de la aplicación. Revisa el destinatario antes de aplicar permisos.';
    END IF;
END;
$$;
GRANT USAGE ON SCHEMA access TO tecnm_user_research;
GRANT SELECT, INSERT, UPDATE, DELETE ON access.login_attempts, access.user_sessions TO tecnm_user_research;
GRANT SELECT, INSERT, DELETE ON access.auth_events TO tecnm_user_research;
GRANT USAGE, SELECT ON SEQUENCE access.auth_events_id_seq TO tecnm_user_research;
COMMIT;
