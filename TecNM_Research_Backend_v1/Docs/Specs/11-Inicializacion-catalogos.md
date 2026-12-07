# Inicialización de catálogos (especificación, no ejecutable)

Para las operaciones de administración, consulta [Gestión de catálogos](15-Gestion-catalogos.md). Este archivo especifica el futuro `Docs/DataBase/seed_reference_data.sql`; no se escribe ni ejecuta SQL nuevo en esta fase. Separar inicialización idempotente de catálogos de los datos de demostración y del instalador destructivo.

El SQL adjunto ya contiene inserts de catálogos mezclados con usuarios/proyectos/archivos ficticios. No copiar el bloque DO completo como seed productivo. Conservar códigos exactamente como aparecen; la normalización de códigos en API debe revisarse contra los valores minúsculos exigidos por triggers (academic_authority, academic_authorization, completed).

## Valores encontrados en el SQL adjunto

| Catálogo | Valores code → name observados |
|---|---|
| `access.c_roles` | administrator → Administrador; researcher → Investigador; student → Estudiante; committee_member → Integrante de comité; academic_authority → Subdirección Académica; viewer → Consulta autorizada |
| `access.c_permissions` | projects.edit → Editar proyectos; projects.read → Consultar proyectos; projects.submit → Enviar a revisión; reviews.write → Registrar revisiones; academic.authorize → Autorizar proyectos; reports.export → Exportar Excel y PDF; reference_data.manage → Administrar catálogos |
| `academic.c_organization_types` | university → Universidad |
| `academic.c_organizations` | DEMO-TECNM → Instituto Tecnológico de Monclova — DEMO; DEMO-EXT → Universidad externa — DEMO |
| `academic.c_academic_programs` | DEMO-IT → Ingeniería Informática — DEMO |
| `academic.c_academic_fields` | engineering → Ingeniería y tecnología |
| `academic.c_research_lines` | educational_technology → Tecnología educativa |
| `academic.c_degree_levels` | bachelor → Licenciatura; master → Maestría; doctorate → Doctorado |
| `calls.c_call_types` | internal → Financiamiento institucional |
| `files.c_document_types` | protocol → Protocolo; rights_assignment → Carta de cesión de derechos; academic_authorization → Autorización académica; evidence → Evidencia; budget_support → Soporte de presupuesto; funding_agreement → Convenio de financiamiento; receipt → Comprobante de gasto; research_output → Producto de investigación |
| `research.c_currencies` | MXN → Peso mexicano; USD → Dólar estadounidense |
| `research.c_budget_categories` | materials → Materiales y suministros |
| `research.c_funding_sources` | institutional → Recursos institucionales |
| `research.c_researchers_roles` | researcher → Investigador participante; collaborator → Colaborador; advisor → Asesor |
| `research.c_project_statuses` | draft → Borrador; under_review → En revisión; authorized → Autorizado; in_progress → En ejecución; completed → Concluido; cancelled → Cancelado |
| `research.c_objective_statuses` | pending → Pendiente; in_progress → En proceso; completed → Cumplido |
| `research.c_milestone_statuses` | pending → Pendiente; in_progress → En proceso; completed → Completado |
| `research.c_research_outputs_types` | article → Artículo; software → Software; prototype → Prototipo; book → Libro |
| `research.c_activity_statuses` | pending → Pendiente; in_progress → En proceso; completed → Completada |
| `reviews.c_committee_roles` | president → Presidente; secretary → Secretario; program_head → Jefe de carrera |
| `reviews.c_review_outcomes` | approved → Aprobado; approved_with_minor_changes → Aprobado con cambios menores; not_approved → No aprobado |
| `reviews.c_academic_authorization_statuses` | authorized → Autorizado; changes_requested → Requiere correcciones; rejected → Rechazado; revoked → Revocado |
| `reviews.c_review_statuses` | pending → Pendiente; in_progress → En proceso; completed → Finalizada |
| `academic.c_academic_group_levels` | caef → En formación; caec → En consolidación; cac → Consolidado |

## Diseño del seed futuro

1. Transacción única de carga por versión de seed. Insertar por code, no por id numérico. Usar ON CONFLICT(code) donde exista unicidad; resolver FK por código. Para fuentes externas definir clave estable antes de sincronizar.
2. Orden: roles/permisos; tipos de organización y organizaciones; programas y campos; líneas y grados; niveles de cuerpos; tipos de convocatoria; monedas/rubros/fuentes/roles de investigadores; estados y tipos de producto; roles de comité/resultados/estados académicos y de revisión; tipos documentales. Relaciones rol-permiso después de ambos catálogos.
3. Reejecutar no duplica ni borra filas ni cambia ids. No reactivar, publicar o sobreescribir valores editados por una institución sin una política explícita de actualización. Comprobar catálogos obligatorios al arrancar o mediante comando de instalación que informe faltantes.
4. Los roles son administrator, researcher, student, committee_member, academic_authority y viewer. Permisos iniciales observados: projects.edit, projects.read, projects.submit, reviews.write, academic.authorize, reports.export y reference_data.manage. La matriz inicial de roles_permissions debe documentarse antes de habilitar acceso real; los ejemplos no son una decisión institucional confirmada.
5. Organizaciones/programas/líneas son datos de referencia institucional: los valores DEMO no se dan por definitivos. No inventar registros institucionales ni conectar a otros módulos sin contrato.
6. Tipos documentales pueden tener template_id NULL hasta disponer de binarios reales. Una plantilla requiere archivo real, hash y versión; los metadatos ficticios del instalador no constituyen plantillas descargables. Carga inicial de plantillas por procedimiento/servicio de almacenamiento existente, no por una ruta física inventada en seed.
7. calls.c_calls es entidad operativa a pesar del prefijo c_; mantiene funcionalidades de convocatorias. files.c_document_templates tiene versionado propio; administración nueva diferida. El prefijo c_ no convierte automáticamente todo en CRUD de catálogo.
8. No usar el instalador de desarrollo para actualizar una BD con información que conservar: DROP DATABASE y CREATE ROLE son responsabilidad de instalación explícita, nunca del seed de catálogos.

## Aceptación

Ejecutar futuro seed dos veces deja los mismos ids y cantidad de catálogos; un error revierte su lote; no crea usuarios, proyectos, dictámenes ni archivos DEMO; todas las referencias resuelven; códigos requeridos por triggers permanecen exactos. La validación SQL real queda para implementación; este documento no afirma que el seed ya exista.
