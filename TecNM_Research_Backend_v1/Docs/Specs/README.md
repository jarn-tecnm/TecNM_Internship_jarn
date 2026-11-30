# Especificaciones del backend de investigación

Preparadas el 13/noviembre/2026 a partir del código actualizado de TecNM_Research_Backend_v1 y el SQL adjunto más reciente. Alcance: documentación para todos los módulos del backend, sin implementación de aplicación ni nuevas funcionalidades de administración de catálogos. Vue 3 se considera consumidor del contrato; no se crea frontend en esta fase.

## Cómo leer y ejecutar el trabajo después

Comenzar por INVENTARIO, reglas generales y decisiones. Para implementar una entrega, seguir PLAN-IMPLEMENTACION y la especificación correspondiente. El diccionario reproduce nombres reales del SQL; no reemplaza reglas ni autoriza CRUD automáticamente.

| Archivo | Contenido |
|---|---|
| [INVENTARIO.md](INVENTARIO.md) | Estado existente, parcial y faltante; diferencias SQL/EF y cobertura de las 76 tablas |
| [00-General.md](00-General.md) | Arquitectura, DTO, paginación, errores, auditoría y contrato documental común |
| [01-Identidad-permisos.md](01-Identidad-permisos.md) | Macroplataforma, usuarios de referencia, roles y acceso por recurso |
| [02-Personas.md](02-Personas.md) | Investigadores, estudiantes y CV |
| [03-Cuerpos-academicos.md](03-Cuerpos-academicos.md) | Afiliaciones, liderazgo, consolidación y proyectos |
| [04-Convocatorias.md](04-Convocatorias.md) | Convocatorias y requisitos |
| [05-Documentos.md](05-Documentos.md) | Carga, descarga, inmutabilidad y alcance de plantillas |
| [06-Proyectos.md](06-Proyectos.md) | Proyecto, equipo, responsable y documentos |
| [07-Postulaciones-envios.md](07-Postulaciones-envios.md) | Postulación, snapshot, manifiesto y versiones de envío |
| [08-Comites-revisiones.md](08-Comites-revisiones.md) | Comité, dictamen y decisión académica independiente |
| [09-Plan-seguimiento.md](09-Plan-seguimiento.md) | Objetivos, hitos, actividades, estados y evidencias |
| [10-Finanzas-productos.md](10-Finanzas-productos.md) | Presupuesto, fondos, gastos, productos y autoría |
| [11-Inicializacion-catalogos.md](11-Inicializacion-catalogos.md) | Valores observados y diseño del seed futuro, sin SQL ejecutable |
| [12-Consulta-auditoria-despliegue.md](12-Consulta-auditoria-despliegue.md) | Consulta/descarga pública, exportación, auditoría y operación |
| [90-Diccionario-esquema.md](90-Diccionario-esquema.md) | Columnas, tipos, nulabilidad, FK, checks y vistas del adjunto |
| [DECISIONES.md](DECISIONES.md) | Propuestas y requisitos aún no confirmados, con efecto delimitado |
| [PLAN-IMPLEMENTACION.md](PLAN-IMPLEMENTACION.md) | Orden, dependencias y recorrido manual integral |
| [VERIFICACION.md](VERIFICACION.md) | Comprobaciones del paquete documental y límites de la revisión |

AGENTS.md del proyecto fue reemplazado para reflejar investigación, Vue 3 y Vertical Slice sencillo. RTecNM_V2_Backend sigue siendo referencia de patrones, sin copiar sus requisitos de residencias.

Los catálogos se inicializan; no se diseñan nuevos CRUD de ellos. Los CRUD existentes de tipos y plantillas quedan inventariados y no se eliminan. Las reglas propuestas están identificadas para revisión y no se presentan como decisiones ya tomadas. Las pruebas automatizadas continúan en pausa.
