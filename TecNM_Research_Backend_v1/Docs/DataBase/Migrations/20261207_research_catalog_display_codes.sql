-- Aplicar en bases existentes antes de actualizar el backend.
-- Los códigos que identifican reglas, roles y permisos conservan su clave interna.
BEGIN;
ALTER TABLE access.c_roles ADD COLUMN IF NOT EXISTS display_code varchar(80);
ALTER TABLE access.c_permissions ADD COLUMN IF NOT EXISTS display_code varchar(80);
ALTER TABLE reviews.c_review_statuses ADD COLUMN IF NOT EXISTS display_code varchar(80);
ALTER TABLE reviews.c_academic_authorization_statuses ADD COLUMN IF NOT EXISTS display_code varchar(80);
ALTER TABLE files.c_document_types ADD COLUMN IF NOT EXISTS display_code varchar(80);

CREATE OR REPLACE FUNCTION files.guard_document_version() RETURNS TRIGGER LANGUAGE plpgsql AS $$
DECLARE editable text[] := ARRAY['is_current','is_active','is_visible','display_order','updated_by','updated_at','deleted_by','deleted_at','notes'];
BEGIN
 IF TG_TABLE_NAME='c_document_templates' THEN editable := editable || ARRAY['code','name']; END IF;
 IF TG_OP='DELETE' THEN RAISE EXCEPTION 'No se eliminan versiones documentales';END IF;
 IF (to_jsonb(NEW)-editable) IS DISTINCT FROM
    (to_jsonb(OLD)-editable) THEN
  RAISE EXCEPTION 'Inserte una nueva versión para cambiar el documento';END IF;RETURN NEW;END $$;

COMMIT;
