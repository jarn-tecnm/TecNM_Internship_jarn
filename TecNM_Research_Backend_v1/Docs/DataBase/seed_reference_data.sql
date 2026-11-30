-- Ejecutar explícitamente sobre el esquema de Research.
-- Los valores existentes conservan sus IDs, nombres y estado.
-- Cargar organizaciones, programas y asignaciones institucionales por separado (D02/D09).
BEGIN;
SET LOCAL lock_timeout = '5s';

INSERT INTO academic.c_academic_fields (code, name)
VALUES ('engineering', 'Ingeniería y tecnología')
ON CONFLICT (code) DO NOTHING;

INSERT INTO academic.c_degree_levels (code, name)
VALUES ('bachelor', 'Licenciatura'),
       ('master', 'Maestría'),
       ('doctorate', 'Doctorado')
ON CONFLICT (code) DO NOTHING;

INSERT INTO academic.c_organization_types (code, name)
VALUES ('university', 'Universidad')
ON CONFLICT (code) DO NOTHING;

INSERT INTO access.c_permissions (code, name)
VALUES ('projects.edit', 'Editar proyectos'),
       ('projects.read', 'Consultar proyectos'),
       ('projects.submit', 'Enviar a revisión'),
       ('reviews.write', 'Registrar revisiones'),
       ('academic.authorize', 'Autorizar proyectos'),
       ('reports.export', 'Exportar Excel y PDF'),
       ('reference_data.manage', 'Administrar catálogos')
ON CONFLICT (code) DO NOTHING;

INSERT INTO access.c_roles (code, name)
VALUES ('administrator', 'Administrador'),
       ('researcher', 'Investigador'),
       ('student', 'Estudiante'),
       ('committee_member', 'Integrante de comité'),
       ('academic_authority', 'Subdirección Académica'),
       ('viewer', 'Consulta autorizada')
ON CONFLICT (code) DO NOTHING;

INSERT INTO calls.c_call_types (code, name)
VALUES ('internal', 'Financiamiento institucional')
ON CONFLICT (code) DO NOTHING;

INSERT INTO files.c_document_types (code, name)
VALUES ('protocol', 'Protocolo'),
       ('rights_assignment', 'Carta de cesión de derechos'),
       ('academic_authorization', 'Autorización académica'),
       ('evidence', 'Evidencia'),
       ('budget_support', 'Soporte de presupuesto'),
       ('funding_agreement', 'Convenio de financiamiento'),
       ('receipt', 'Comprobante de gasto'),
       ('research_output', 'Producto de investigación')
ON CONFLICT (code) DO NOTHING;

INSERT INTO research.c_activity_statuses (code, name)
VALUES ('pending', 'Pendiente'),
       ('in_progress', 'En proceso'),
       ('completed', 'Completada')
ON CONFLICT (code) DO NOTHING;

INSERT INTO research.c_budget_categories (code, name)
VALUES ('materials', 'Materiales y suministros')
ON CONFLICT (code) DO NOTHING;

INSERT INTO research.c_currencies (code, name)
VALUES ('MXN', 'Peso mexicano'),
       ('USD', 'Dólar estadounidense')
ON CONFLICT (code) DO NOTHING;

INSERT INTO research.c_funding_sources (code, name)
VALUES ('institutional', 'Recursos institucionales')
ON CONFLICT (code) DO NOTHING;

INSERT INTO research.c_milestone_statuses (code, name)
VALUES ('pending', 'Pendiente'),
       ('in_progress', 'En proceso'),
       ('completed', 'Completado')
ON CONFLICT (code) DO NOTHING;

INSERT INTO research.c_objective_statuses (code, name)
VALUES ('pending', 'Pendiente'),
       ('in_progress', 'En proceso'),
       ('completed', 'Cumplido')
ON CONFLICT (code) DO NOTHING;

INSERT INTO research.c_project_statuses (code, name)
VALUES ('draft', 'Borrador'),
       ('under_review', 'En revisión'),
       ('authorized', 'Autorizado'),
       ('in_progress', 'En ejecución'),
       ('completed', 'Concluido'),
       ('cancelled', 'Cancelado')
ON CONFLICT (code) DO NOTHING;

INSERT INTO research.c_research_outputs_types (code, name)
VALUES ('article', 'Artículo'),
       ('software', 'Software'),
       ('prototype', 'Prototipo'),
       ('book', 'Libro')
ON CONFLICT (code) DO NOTHING;

INSERT INTO research.c_researchers_roles (code, name)
VALUES ('researcher', 'Investigador participante'),
       ('collaborator', 'Colaborador'),
       ('advisor', 'Asesor')
ON CONFLICT (code) DO NOTHING;

INSERT INTO reviews.c_academic_authorization_statuses (code, name)
VALUES ('authorized', 'Autorizado'),
       ('changes_requested', 'Requiere correcciones'),
       ('rejected', 'Rechazado'),
       ('revoked', 'Revocado')
ON CONFLICT (code) DO NOTHING;

INSERT INTO reviews.c_committee_roles (code, name)
VALUES ('president', 'Presidente'),
       ('secretary', 'Secretario'),
       ('program_head', 'Jefe de carrera')
ON CONFLICT (code) DO NOTHING;

INSERT INTO reviews.c_review_outcomes (code, name)
VALUES ('approved', 'Aprobado'),
       ('approved_with_minor_changes', 'Aprobado con cambios menores'),
       ('not_approved', 'No aprobado')
ON CONFLICT (code) DO NOTHING;

INSERT INTO reviews.c_review_statuses (code, name)
VALUES ('pending', 'Pendiente'),
       ('in_progress', 'En proceso'),
       ('completed', 'Finalizada')
ON CONFLICT (code) DO NOTHING;

INSERT INTO academic.c_academic_group_levels (code, name, display_order)
VALUES ('caef', 'En formación', 1),
       ('caec', 'En consolidación', 2),
       ('cac', 'Consolidado', 3)
ON CONFLICT (code) DO NOTHING;

INSERT INTO academic.c_research_lines (code, name, academic_field_id)
SELECT 'educational_technology', 'Tecnología educativa', id
FROM academic.c_academic_fields
WHERE code = 'engineering'
ON CONFLICT (code) DO NOTHING;

COMMIT;
