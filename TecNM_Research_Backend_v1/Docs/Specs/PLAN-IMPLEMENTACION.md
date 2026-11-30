# Orden de implementación y dependencias

Secuencia para completar los módulos de Investigación. En cada paso de negocio, implementar y comprobar la API antes de conectar la pantalla correspondiente de [Frontend](../../../TecNM_Research_Frontend_v1/Docs/Specs/README.md). El paso 13 valida el recorrido integral y el despliegue.

| Orden | Entrega | Dependencias | Condición para darla por terminada |
|---|---|---|---|
| 0 | Conciliar esquema real, SQL adjunto, SQL de repo y mapeos EF | Copia no destructiva de esquema real | is_active, activities y progresos coinciden; scaffolding preserva extensiones y compila |
| 1 | Configuración transversal y contexto de identidad | 0; D01/D02 para integración definitiva | DTO, errores y paginación uniformes; sesión LoginControl y actor local de acuerdo con Authentication; política productiva definida |
| 2 | Inicialización separada de datos de referencia | 0; D09 | Seed repetible, sin usuarios/proyectos DEMO ni DROP; FK por código; no endpoints administrativos nuevos |
| 3 | Usuarios de referencia, investigadores y estudiantes | 1–2 | Perfiles únicos, CV/adscripciones y validación de pertenencia |
| 4 | Documentos y consulta de referencias existentes | 1–3 | Carga/descarga autorizada, metadata inmutable, límite coherente y conteos correctos |
| 5 | Convocatorias y requisitos existentes | 1–2,4 | Lectura pública filtrada, ventanas y requisitos congelados sin carreras |
| 6 | Cuerpos académicos | 2–3 | Membresías/liderazgos sin solapamiento, consolidación histórica |
| 7 | Proyectos y equipo, documentos y vinculación de cuerpos | 1–6 | Alta atómica con responsable único; cambio de responsable sin destruir historia |
| 8 | Plan de trabajo y seguimiento | 4,7; D04/D05 | Objetivos/hitos/actividades, estados y evidencias consistentes |
| 9 | Presupuesto, financiamiento, gastos y productos | 2–4,7; D07 | Integridad entre proyecto/partida/fondos; productos internos y antecedentes; totales por moneda |
| 10 | Comités, postulaciones, envíos y dictámenes | 3–9; D03/D05/D06 | Captura coherente de propuesta/plan/presupuesto; documentos fijados; dictamen final inmutable |
| 11 | Resoluciones académicas | 4,7,10; D06 | Autoridad válida decide con documento, sin exigir aprobación previa de comité |
| 12 | Consulta pública, exportaciones y auditoría visible | 1,7–11; D08 | Datos mínimos publicados; filtros de seguridad y trazabilidad en operaciones |
| 13 | Integración Vue 3 y despliegue | Contratos anteriores; D01/D10 | Flujos completos desde la UI y configuración de operación validada |

La escritura de eventos de auditoría se implementa junto con cada mutación; el visor se entrega en el paso 12. La autorización por recurso se incorpora desde el primer endpoint; el paso 1 prepara la infraestructura y no permite dejar endpoints abiertos hasta el final. El paso 10 comprende varios procesos de dos especificaciones y puede dividirse: comités primero, postulación, envío, asignación, dictamen.

## Secuencia de trabajo por entrega

1. Leer AGENTS, regla general, inventario, contrato del módulo y decisiones que afecten la entrega.
2. Comparar implementación real contra contrato. No reescribir CRUD existente si solo faltan filtros/permisos.
3. Implementar el módulo agrupando archivos sencillos y separando transacciones complejas cuando ayude a entenderlas.
4. Compilar y verificar el contrato REST con PostgreSQL. Conectar la vista cuando su API y lecturas auxiliares estén disponibles y ejecutar los criterios de aceptación de la interfaz.
5. Revisar diff, actualizar estado del inventario y registrar comprobaciones realmente ejecutadas.

Incorporar las [lecturas auxiliares](13-Lecturas-para-interfaz.md) junto con cada entrega que las use: perfil propio en personas, lectores de referencia con sus formularios, bandejas con comités y resoluciones, y descarga por manifiesto con envíos.

## Recorrido manual integral de aceptación futura

| Paso | Acción | Comprobación |
|---|---|---|
| A | Preparar datos de referencia y usuario/rol real | No login local, actor correcto, referencias válidas |
| B | Crear perfil y cuerpo con membresía | Datos privados restringidos e historial conservado |
| C | Crear convocatoria, requisitos y proyecto con equipo/lead | Visibilidad explícita y exactamente un responsable |
| D | Capturar plan, presupuesto y documentos | Padres correctos, montos exactos, versiones vigentes únicas |
| E | Postular y enviar a comité | Ventana válida, requisitos satisfechos, snapshot/manifiesto fijados |
| F | Cambiar propuesta y documento después del envío | Consulta del envío anterior conserva contenido y archivos originales |
| G | Asignar y finalizar dictamen | Solo integrante asignado; completado no editable |
| H | Decidir académicamente con oficio | Rol academic_authority; resolución incluso sin dictamen favorable; rectificación en nueva fila |
| I | Registrar avance/evidencia, fondos, gasto y producto | Integridad, historial y autorías; nada se cruza de proyecto |
| J | Publicar y consultar desde Vue/público | Sin expedientes, finanzas ni datos personales; descargas autorizadas |
| K | Repetir acciones con usuario ajeno y datos inválidos | 401/403/404/409 apropiados, sin escrituras parciales |
| L | Reiniciar y restaurar respaldo en entorno de ensayo | BD y binarios coherentes; health y registro de errores útiles |

## Instrucción de ejemplo para la siguiente fase

“Implementa la entrega indicada en PLAN-IMPLEMENTACION.md siguiendo AGENTS.md, 00-General.md y las especificaciones de módulo. Usa INVENTARIO.md para identificar código existente. No crees CRUD de catálogos ni proyectos de pruebas. Conserva nombres SQL y extensiones separadas del scaffold. Compila, verifica criterios manuales disponibles y actualiza inventario con evidencia y pendientes; no declares integraciones que no pudiste ejecutar.”
