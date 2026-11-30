# Decisiones pendientes y propuestas

Este registro separa decisiones no confirmadas de las reglas que ya impone el SQL. No detiene el trabajo documental; evita programar suposiciones como requisitos institucionales. Las alternativas propuestas no están aprobadas por el simple hecho de aparecer aquí.

| ID | Falta definir | Propuesta concreta para implementar después | Efecto si sigue pendiente |
|---|---|---|---|
| D01 | Contrato de identidad y sincronización de macroplataforma | Credencial verificable por issuer/audience/clave o validación de sesión servidor a servidor; vincular por identityProvider/externalSubject; sync solo servicio | Integración productiva no se puede cerrar. No inventar JWT, URLs ni claves; desarrollo puede usar adaptador temporal exclusivamente Development |
| D02 | Alcance institucional de administrador/viewer, delegación de edición y cierre de envíos | Responsable edita su proyecto; estudiante consulta; revisor solo asignación; administración gestiona procesos; viewer limitado explícitamente | Aplicar denegación por defecto a recursos fuera del ámbito. No interpretar projects.read como acceso a toda la institución |
| D03 | Completitud de un proyecto gestionado antes del envío | Exigir problema, justificación, metodología, resultados esperados, un objetivo general, un específico y documentos obligatorios por etapa; antecedentes exentos | Diseñar validaciones separadas del borrador, pero no fijar estas obligatoriedades como confirmadas |
| D04 | Cálculo de tres porcentajes agregados de projects | Media simple de los porcentajes actuales de cada nivel, sin eliminados; vacío=0; devolver resumen calculado y decidir si persistirlo | No aceptar porcentajes agregados por PUT ni prometer recálculo automático; SQL solo limita rango |
| D05 | Matriz de estados y reglas de cierre del proyecto | Estados de proyecto mediante acción explícita y permisos; no derivar autorización de dictamen; definir qué permite cierre, cancelación y reapertura | Historial puede diseñarse, pero transiciones productivas deben cerrarse antes de habilitarlas |
| D06 | Registro retroactivo de decisiones e historial | Inicialmente actor y fecha de servidor; corrección con nueva fila, sin backdating | No exponer changedAt/decidedAt editables; si se requiere migración histórica, hacer un procedimiento separado autorizado |
| D07 | Límites financieros e institucionales | Validar no negativos y pertenencia; reportar diferencias. No prohibir automáticamente sobregiro o recibido>aprobado sin decisión | No inventar restricciones no presentes en SQL ni conversiones de moneda |
| D08 | Criterio de publicación de proyectos y documentos | Exigir habilitación explícita y documentos visibles dentro de proyecto publicable; decidir si autorización favorable es además obligatoria | Mantener rutas públicas sin revelar expedientes no expresamente publicados; no usar isVisible como permiso universal |
| D09 | Catálogos reales y sincronización con módulos externos | Semillas mínimas técnicas por código; organizaciones/programas oficiales de fuente institucional validada | No convertir DEMO en datos productivos ni prometer descargas de archivos que no existen |
| D10 | Host y límites operativos | Configuración por entorno, HTTPS, CORS específico, volumen de archivos, respaldo conjunto y margen multipart | Despliegue real requiere datos del servidor y orígenes Vue; no fijar Linux/IIS sin necesidad |

## Decisiones que sí están establecidas

.NET y PostgreSQL según proyecto actual; Vue 3 separado; Vertical Slice con archivos agrupados; código didáctico; login delegado; no administración nueva de catálogos; fase exclusivamente documental; pruebas automatizadas pausadas. El SQL actual define responsable único, historia inmutable, envíos congelados y decisión académica independiente. No requieren volver a elegir una arquitectura.
