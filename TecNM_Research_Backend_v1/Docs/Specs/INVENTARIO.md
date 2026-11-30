# Inventario del backend y diferencias verificadas

Revisión estática: 13/noviembre/2026. Repositorio `jarn-tecnm/TecNM_Internship_jarn`, rama main, commit `462139b43a6607c9e66af8b0ce664ea38a168319`. Fuente de esquema prioritaria: adjunto `install_tecnm_research_db(1).sql` (SHA-256 `24bacd0e6db4e2658da07458cb779925c189fa773fd5fce6ad0bcd95d707e7ab`).

No se ejecutó el SQL: su instalación borra la base de desarrollo. No se dispuso de dotnet en este entorno; no se compiló ni se verificaron endpoints contra PostgreSQL. Los estados siguientes significan presencia y revisión de código, no funcionalidad certificada.

## Resumen por módulo

| Módulo | Estado observado | Qué falta | Especificación |
|---|---|---|---|
| Identidad e integración | Parcial: tablas, entidades e ICurrentActor/DevelopmentActor | Validación de identidad, permisos, sincronización y ámbito de recurso | [01](01-Identidad-permisos.md) |
| Personas y perfiles | Faltante API; existen entidades | Perfiles, adscripciones, formación, experiencia y líneas | [02](02-Personas.md) |
| Cuerpos académicos | Faltante API; existen entidades y triggers | Membresías, liderazgo, grados y vinculación a proyectos | [03](03-Cuerpos-academicos.md) |
| Convocatorias | Parcial: controladores/servicios y CRUD de requisitos | Seguridad, lectura pública segura, concurrencia con postulación y verificación | [04](04-Convocatorias.md) |
| Documentos | Parcial: carga, descarga, almacenamiento y versiones de plantillas | Autorización por propietario, relaciones documentales de procesos y ajustes de límites/conteos | [05](05-Documentos.md) |
| Proyectos y participantes | Faltante API; existen entidades/triggers | Registro transaccional con responsable, equipo, plan y documentos | [06](06-Proyectos.md) |
| Postulaciones y envíos | Faltante API; modelo/snapshot/manifiesto en SQL | Flujos, validación de requisitos, versiones y cierre | [07](07-Postulaciones-envios.md) |
| Comités y revisiones | Faltante API; reglas SQL presentes | Membresías, asignación, borrador/finalización y decisiones académicas | [08](08-Comites-revisiones.md) |
| Plan y seguimiento | Faltante API; entidades/historias/vistas presentes | Objetivos, hitos, actividades, avances y evidencias | [09](09-Plan-seguimiento.md) |
| Finanzas y productos | Faltante API; existen entidades/restricciones | Presupuesto, fondos, gastos, comprobantes, productos y coautores | [10](10-Finanzas-productos.md) |
| Catálogos | Datos iniciales mezclados con DEMO; 2 CRUD y plantillas existentes | Solo especificar inicialización idempotente; administración nueva excluida | [11](11-Inicializacion-catalogos.md) |
| Consulta y operación | Parcial infraestructura; no API de consulta/auditoría/exportación | Proyección pública, seguridad de descargas, eventos, resúmenes, exportación y despliegue | [12](12-Consulta-auditoria-despliegue.md) |

## API realmente encontrada

| Archivo en Features | Ruta base | Acciones HTTP declaradas | Evaluación |
|---|---|---|---|
| `Calls.cs` | `api/v1/calls` | 10 | Código existente, falta seguridad e integración/verificación |
| `CallTypes.cs` | `api/v1/call-types` | 9 | Catálogo existente; no ampliar en este alcance |
| `CallRequirements.cs` | `api/v1/calls/{callId:long:min(1)}/requirements` | 8 | Código existente, falta seguridad e integración/verificación |
| `CallDocumentRequirements.cs` | `api/v1/calls/{callId:long:min(1)}/document-requirements` | 8 | Código existente, falta seguridad e integración/verificación |
| `Documents.cs` | `api/v1/documents` | 7 | Código existente, falta seguridad e integración/verificación |
| `DocumentTypes.cs` | `api/v1/document-types` | 9 | Catálogo existente; no ampliar en este alcance |
| `Templates.cs` | `api/v1/document-templates` | 11 | Catálogo existente; no ampliar en este alcance |

Controladores y servicios están en el mismo archivo; registro por AddCallsModule y AddDocumentsModule. Servicios acceden directamente a AppDbContext. Calls conserva ICallsService. Common centraliza paginación, proyección, errores y auditoría por parciales. No hay un API controller por cada entidad.

## Diferencias de esquema que afectan implementación

| Hallazgo | Evidencia | Consecuencia / trabajo futuro |
|---|---|---|
| Nombre de actividad actualizado | Adjunto y entidades tienen activities; SQL en repo mantiene tasks | Sincronizar esquema de referencia antes de regenerar; rutas nuevas usan activities |
| Columna de activación incompatible | Adjunto: is_active; AppDbContext: HasColumnName("IsActive") en 80 mapeos incluyendo vistas | Regenerar desde BD real confirmada o corregir mapeo en fase posterior; no aplicar convención ciega |
| SQL viejo usa IsActive sin comillas | PostgreSQL pliega ese identificador a isactive; EF declara IsActive con mayúsculas | El nombre real depende de cómo se creó la BD; comprobar information_schema, no suponer equivalencia con is_active |
| Progreso de actividades renombrado | Adjunto/entidad: activities_progress_percentage; SQL repo: tasks_progress_percentage | Unificar contrato y BD antes de programar seguimiento |
| current_status son vistas | Cuatro CREATE VIEW en adjunto y ToView en contexto | Solo lectura; no tablas nuevas ni CRUD |
| Historias y archivos son inmutables | Triggers preserve_history | No generalizar DELETE/PUT a todas las tablas |
| El envío es una instantánea | capture_project_snapshot y pin_submission_documents | No tomar contenido mutable para revisar un envío anterior |
| La decisión académica es independiente | validate_academic_decision no exige dictamen del comité | No añadir aprobación previa ni quórum como regla inventada |
| Conteo de AcademicSubmissions incorrecto | Documents.cs usa ProjectsApplicationsDocuments.Count para ese campo | Calcular por manifiestos submissions_documents y relaciones de proyectos, dentro del ámbito autorizado |
| Tamaño multipart requiere coherencia | Program global 30 MiB, acción 32 MiB, archivo hasta 30 MiB | Asegurar margen de cabeceras/formulario en Kestrel, formulario y proxy |
| AGENTS heredado | Describe residencias, Razor y repositorios obligatorios | Reemplazado por instrucciones del sistema de investigación y Vue 3 |

No se modificó AppDbContext, ninguna entidad, servicio, controlador, SQL ni configuración. No se ejecutó scaffolding.

## Cobertura de las tablas del adjunto

“Solo modelo” significa que la entidad no tiene funcionalidad API implementada. Las reglas SQL pueden estar definidas, pero su instalación en la BD del usuario no se ha comprobado.

| Tabla exacta | Estado funcional | Documento responsable |
|---|---|---|
| `access.users` | Solo modelo; API faltante | [01-Identidad-permisos.md](01-Identidad-permisos.md) |
| `access.c_roles` | Catálogo: inicialización; CRUD nuevo excluido | [11-Inicializacion-catalogos.md](11-Inicializacion-catalogos.md) |
| `access.c_permissions` | Catálogo: inicialización; CRUD nuevo excluido | [11-Inicializacion-catalogos.md](11-Inicializacion-catalogos.md) |
| `access.users_roles` | Solo modelo; API faltante | [01-Identidad-permisos.md](01-Identidad-permisos.md) |
| `access.roles_permissions` | Solo modelo; API faltante | [01-Identidad-permisos.md](01-Identidad-permisos.md) |
| `academic.c_organization_types` | Catálogo: inicialización; CRUD nuevo excluido | [11-Inicializacion-catalogos.md](11-Inicializacion-catalogos.md) |
| `academic.c_organizations` | Catálogo: inicialización; CRUD nuevo excluido | [11-Inicializacion-catalogos.md](11-Inicializacion-catalogos.md) |
| `academic.c_academic_programs` | Catálogo: inicialización; CRUD nuevo excluido | [11-Inicializacion-catalogos.md](11-Inicializacion-catalogos.md) |
| `academic.c_academic_fields` | Catálogo: inicialización; CRUD nuevo excluido | [11-Inicializacion-catalogos.md](11-Inicializacion-catalogos.md) |
| `academic.c_research_lines` | Catálogo: inicialización; CRUD nuevo excluido | [11-Inicializacion-catalogos.md](11-Inicializacion-catalogos.md) |
| `academic.c_degree_levels` | Catálogo: inicialización; CRUD nuevo excluido | [11-Inicializacion-catalogos.md](11-Inicializacion-catalogos.md) |
| `academic.researchers` | Solo modelo; API faltante | [02-Personas.md](02-Personas.md) |
| `academic.researchers_organizations` | Solo modelo; API faltante | [02-Personas.md](02-Personas.md) |
| `academic.researchers_degrees` | Solo modelo; API faltante | [02-Personas.md](02-Personas.md) |
| `academic.researchers_experiences` | Solo modelo; API faltante | [02-Personas.md](02-Personas.md) |
| `academic.researchers_research_lines` | Solo modelo; API faltante | [02-Personas.md](02-Personas.md) |
| `academic.students` | Solo modelo; API faltante | [02-Personas.md](02-Personas.md) |
| `calls.c_call_types` | CRUD de catálogo existente; no ampliar | [11-Inicializacion-catalogos.md](11-Inicializacion-catalogos.md) |
| `calls.c_calls` | API parcial existente | [04-Convocatorias.md](04-Convocatorias.md) |
| `files.c_document_templates` | API existente; ampliación administrativa diferida | [05-Documentos.md](05-Documentos.md) |
| `files.c_document_types` | CRUD de catálogo existente; no ampliar | [11-Inicializacion-catalogos.md](11-Inicializacion-catalogos.md) |
| `files.documents` | API parcial existente | [05-Documentos.md](05-Documentos.md) |
| `calls.calls_document_requirements` | API parcial existente | [04-Convocatorias.md](04-Convocatorias.md) |
| `calls.calls_requirements` | API parcial existente | [04-Convocatorias.md](04-Convocatorias.md) |
| `research.c_currencies` | Catálogo: inicialización; CRUD nuevo excluido | [11-Inicializacion-catalogos.md](11-Inicializacion-catalogos.md) |
| `research.c_budget_categories` | Catálogo: inicialización; CRUD nuevo excluido | [11-Inicializacion-catalogos.md](11-Inicializacion-catalogos.md) |
| `research.c_funding_sources` | Catálogo: inicialización; CRUD nuevo excluido | [11-Inicializacion-catalogos.md](11-Inicializacion-catalogos.md) |
| `research.c_researchers_roles` | Catálogo: inicialización; CRUD nuevo excluido | [11-Inicializacion-catalogos.md](11-Inicializacion-catalogos.md) |
| `research.c_project_statuses` | Catálogo: inicialización; CRUD nuevo excluido | [11-Inicializacion-catalogos.md](11-Inicializacion-catalogos.md) |
| `research.c_objective_statuses` | Catálogo: inicialización; CRUD nuevo excluido | [11-Inicializacion-catalogos.md](11-Inicializacion-catalogos.md) |
| `research.c_milestone_statuses` | Catálogo: inicialización; CRUD nuevo excluido | [11-Inicializacion-catalogos.md](11-Inicializacion-catalogos.md) |
| `research.c_research_outputs_types` | Catálogo: inicialización; CRUD nuevo excluido | [11-Inicializacion-catalogos.md](11-Inicializacion-catalogos.md) |
| `research.c_activity_statuses` | Catálogo: inicialización; CRUD nuevo excluido | [11-Inicializacion-catalogos.md](11-Inicializacion-catalogos.md) |
| `research.projects` | Solo modelo; API faltante | [06-Proyectos.md](06-Proyectos.md) |
| `research.projects_researchers` | Solo modelo; API faltante | [06-Proyectos.md](06-Proyectos.md) |
| `research.projects_leads` | Solo modelo; API faltante | [06-Proyectos.md](06-Proyectos.md) |
| `research.projects_students` | Solo modelo; API faltante | [06-Proyectos.md](06-Proyectos.md) |
| `research.projects_research_lines` | Solo modelo; API faltante | [06-Proyectos.md](06-Proyectos.md) |
| `research.objectives` | Solo modelo; API faltante | [09-Plan-seguimiento.md](09-Plan-seguimiento.md) |
| `research.milestones` | Solo modelo; API faltante | [09-Plan-seguimiento.md](09-Plan-seguimiento.md) |
| `research.activities` | Solo modelo; API faltante | [09-Plan-seguimiento.md](09-Plan-seguimiento.md) |
| `research.projects_status_history` | Solo modelo; API faltante | [09-Plan-seguimiento.md](09-Plan-seguimiento.md) |
| `research.objectives_status_history` | Solo modelo; API faltante | [09-Plan-seguimiento.md](09-Plan-seguimiento.md) |
| `research.objectives_status_history_documents` | Solo modelo; API faltante | [09-Plan-seguimiento.md](09-Plan-seguimiento.md) |
| `research.milestones_status_history` | Solo modelo; API faltante | [09-Plan-seguimiento.md](09-Plan-seguimiento.md) |
| `research.milestones_status_history_documents` | Solo modelo; API faltante | [09-Plan-seguimiento.md](09-Plan-seguimiento.md) |
| `research.activities_status_history` | Solo modelo; API faltante | [09-Plan-seguimiento.md](09-Plan-seguimiento.md) |
| `research.activities_status_history_documents` | Solo modelo; API faltante | [09-Plan-seguimiento.md](09-Plan-seguimiento.md) |
| `research.projects_documents` | Solo modelo; API faltante | [06-Proyectos.md](06-Proyectos.md) |
| `research.projects_applications` | Solo modelo; API faltante | [07-Postulaciones-envios.md](07-Postulaciones-envios.md) |
| `research.projects_applications_documents` | Solo modelo; API faltante | [07-Postulaciones-envios.md](07-Postulaciones-envios.md) |
| `research.projects_budget_items` | Solo modelo; API faltante | [10-Finanzas-productos.md](10-Finanzas-productos.md) |
| `research.projects_budget_documents` | Solo modelo; API faltante | [10-Finanzas-productos.md](10-Finanzas-productos.md) |
| `research.projects_funding` | Solo modelo; API faltante | [10-Finanzas-productos.md](10-Finanzas-productos.md) |
| `research.projects_funding_documents` | Solo modelo; API faltante | [10-Finanzas-productos.md](10-Finanzas-productos.md) |
| `research.projects_expenses` | Solo modelo; API faltante | [10-Finanzas-productos.md](10-Finanzas-productos.md) |
| `research.projects_expenses_documents` | Solo modelo; API faltante | [10-Finanzas-productos.md](10-Finanzas-productos.md) |
| `research.research_outputs` | Solo modelo; API faltante | [10-Finanzas-productos.md](10-Finanzas-productos.md) |
| `research.research_outputs_researchers` | Solo modelo; API faltante | [10-Finanzas-productos.md](10-Finanzas-productos.md) |
| `research.research_outputs_documents` | Solo modelo; API faltante | [10-Finanzas-productos.md](10-Finanzas-productos.md) |
| `reviews.c_committee_roles` | Catálogo: inicialización; CRUD nuevo excluido | [11-Inicializacion-catalogos.md](11-Inicializacion-catalogos.md) |
| `reviews.c_review_outcomes` | Catálogo: inicialización; CRUD nuevo excluido | [11-Inicializacion-catalogos.md](11-Inicializacion-catalogos.md) |
| `reviews.c_academic_authorization_statuses` | Catálogo: inicialización; CRUD nuevo excluido | [11-Inicializacion-catalogos.md](11-Inicializacion-catalogos.md) |
| `reviews.c_review_statuses` | Catálogo: inicialización; CRUD nuevo excluido | [11-Inicializacion-catalogos.md](11-Inicializacion-catalogos.md) |
| `reviews.committees` | Solo modelo; API faltante | [08-Comites-revisiones.md](08-Comites-revisiones.md) |
| `reviews.committees_members` | Solo modelo; API faltante | [08-Comites-revisiones.md](08-Comites-revisiones.md) |
| `reviews.projects_submissions` | Solo modelo; API faltante | [07-Postulaciones-envios.md](07-Postulaciones-envios.md) |
| `reviews.submissions_documents` | Solo modelo; API faltante | [07-Postulaciones-envios.md](07-Postulaciones-envios.md) |
| `reviews.projects_reviews` | Solo modelo; API faltante | [08-Comites-revisiones.md](08-Comites-revisiones.md) |
| `reviews.academic_authorizations_history` | Solo modelo; API faltante | [08-Comites-revisiones.md](08-Comites-revisiones.md) |
| `access.audit_logs` | Solo modelo; API faltante | [12-Consulta-auditoria-despliegue.md](12-Consulta-auditoria-despliegue.md) |
| `academic.c_academic_group_levels` | Catálogo: inicialización; CRUD nuevo excluido | [11-Inicializacion-catalogos.md](11-Inicializacion-catalogos.md) |
| `academic.academic_groups` | Solo modelo; API faltante | [03-Cuerpos-academicos.md](03-Cuerpos-academicos.md) |
| `academic.academic_groups_researchers` | Solo modelo; API faltante | [03-Cuerpos-academicos.md](03-Cuerpos-academicos.md) |
| `academic.academic_groups_status_history` | Solo modelo; API faltante | [03-Cuerpos-academicos.md](03-Cuerpos-academicos.md) |
| `research.projects_academic_groups` | Solo modelo; API faltante | [03-Cuerpos-academicos.md](03-Cuerpos-academicos.md) |

Cobertura: 76 tablas y 4 vistas de estado. Catálogos de referencia: 24, excluyendo convocatorias y plantillas como excepciones operativas.

Tablas presentes solo en SQL del repositorio: `research.c_task_statuses`, `research.tasks`, `research.tasks_status_history`, `research.tasks_status_history_documents`.

Tablas presentes solo en SQL adjunto: `research.activities`, `research.activities_status_history`, `research.activities_status_history_documents`, `research.c_activity_statuses`.
