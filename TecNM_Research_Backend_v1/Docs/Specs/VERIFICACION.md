# Verificación del paquete documental

Revisión del 13/noviembre/2026. Evidencia de origen: commit 462139b43a6607c9e66af8b0ce664ea38a168319 y hash del SQL en INVENTARIO.md.

| Comprobación | Resultado |
|---|---|
| Tablas CREATE TABLE del adjunto | 76; todas tienen sección en diccionario y fila en inventario |
| Vistas de estado | 4; identificadas como lectura, sin CRUD |
| Instrucciones del proyecto | AGENTS actualizado solo en TecNM_Research_Backend_v1 |
| Documentos en Docs/Specs | 19 archivos Markdown, incluidos índice, inventario, contratos, decisiones, plan y esta verificación |
| Referencias Markdown relativas | Comprobadas; destinos existentes |
| Código de aplicación/entidades/contexto/configuración/SQL | Sin cambios |
| Catálogos | Sin funcionalidades nuevas ni SQL ejecutable; especificación de seed con valores observados |
| Revisión de contratos | Recursos inmutables sin CRUD genérico; permisos, concurrencia y excepciones SQL documentados |

## Límites de esta entrega

No hay SDK dotnet disponible en el entorno usado; no se compiló. No se ejecutaron pruebas, no se conectó a la BD real y no se instaló el SQL adjunto. No se creó seed ejecutable ni se implementó frontend. Los estados del inventario describen código presente, no módulos validados en ejecución. D01–D10 identifican decisiones no confirmadas; sus propuestas se deben resolver en el momento de implementar el flujo afectado.

La discrepancia IsActive/is_active, el SQL antiguo con tasks y el conteo de AcademicSubmissions están señalados como trabajo futuro, sin corregirlos en esta fase. La siguiente entrega comienza por conciliar esquema real y mapeos, siguiendo PLAN-IMPLEMENTACION.md.

## Backend de Research

La implementación de los módulos se prueba con PostgreSQL aislado mediante `scripts/research/test-auth.sh`. El recorrido de negocio crea un perfil y un proyecto con responsable, registra el plan y presupuesto, crea una asociación documental, genera un envío y verifica que el manifiesto conserva la relación original al cambiar la versión vigente. También comprueba el ámbito de consulta y las exportaciones.

### Base de datos

- En una base existente cuyo esquema ya usa `is_active`, `research.activities` y `activities_progress_percentage`, conserva la base y sus datos. El instalador completo sirve para una base descartable y alinea esos nombres con Entity Framework.
- Las tablas y permisos de sesión del acceso existente siguen siendo necesarios. La cuenta de conexión necesita permisos de lectura y escritura sobre las tablas de negocio que utiliza cada módulo, incluido `access.audit_logs`.
- La carga de referencia independiente está en [seed_reference_data.sql](../DataBase/seed_reference_data.sql). Inserta códigos técnicos faltantes sin sobrescribir los existentes. La institución continúa a cargo de organizaciones, programas, asignaciones de permisos y archivos oficiales.

### Configuración de políticas pendientes

| Variable del backend | Uso |
|---|---|
| `ResearchAccess__ManageRoleAssignments` | D02. Habilitar tras acordar quién puede administrar asignaciones. La API bloquea cambios a la propia cuenta y al rol administrador. Para autoridad académica se exige el rol y permiso específicos más el acceso al expediente. |
| `ResearchWorkflow__EnableStatusChanges` | D05. Habilita registro de estados con los catálogos vigentes y el ámbito del proyecto. La institución debe definir la matriz de transiciones y cierre antes de habilitarla en un entorno de uso real. |
| `ResearchPublication__Enabled` | D08. Permite consultar proyecciones públicas de proyectos activos, visibles y con autorización vigente en el último envío. Revisar los indicadores de visibilidad y los documentos antes de habilitar la publicación. |
| `ResearchReports__PdfFontPath` | Ruta opcional a una fuente TrueType legible por el proceso. Se utiliza para generar los PDF de exportación. En Linux sin fuentes del sistema se debe configurar y montar una fuente. |

Las tres opciones de política se entregan deshabilitadas por defecto. Permanecen pendientes la prueba con LoginControl institucional, la configuración productiva, las decisiones de completitud y los criterios institucionales aún abiertos en [DECISIONES.md](DECISIONES.md).
