# Especificaciones de Investigación

Esta carpeta reúne los contratos REST de Investigación. Los contratos de negocio se prepararon inicialmente el 13 de noviembre de 2026 a partir del backend y del SQL de referencia. Las pantallas y flujos se documentan en [Frontend](../../../TecNM_Research_Frontend_v1/Docs/Specs/README.md). Los cambios en estas especificaciones no implican que el código correspondiente esté disponible.

## Cómo leer y ejecutar el trabajo después

Consultar [la verificación del backend](VERIFICACION.md#backend-de-research) para la configuración actual. El inventario conserva la revisión inicial del proyecto. Para implementar una entrega, seguir PLAN-IMPLEMENTACION y la especificación correspondiente. El diccionario reproduce nombres reales del SQL; no reemplaza reglas ni autoriza CRUD automáticamente.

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
| [13-Lecturas-para-interfaz.md](13-Lecturas-para-interfaz.md) | Propuestas de lecturas para selectores, perfil propio, bandejas y descargas de expedientes |
| [Especificaciones del frontend](../../../TecNM_Research_Frontend_v1/Docs/Specs/README.md) | Rutas Vue, pantallas, acciones, permisos y aceptación de los módulos de negocio |
| [Authentication/README.md](Authentication/README.md) | Contrato de LoginControl, sesión local y autenticación de Vue |
| [90-Diccionario-esquema.md](90-Diccionario-esquema.md) | Columnas, tipos, nulabilidad, FK, checks y vistas del adjunto |
| [DECISIONES.md](DECISIONES.md) | Propuestas y requisitos aún no confirmados, con efecto delimitado |
| [PLAN-IMPLEMENTACION.md](PLAN-IMPLEMENTACION.md) | Orden, dependencias y recorrido manual integral |
| [VERIFICACION.md](VERIFICACION.md) | Comprobaciones del paquete documental y límites de la revisión |

AGENTS.md del proyecto fue reemplazado para reflejar investigación, Vue 3 y Vertical Slice sencillo. RTecNM_V2_Backend sigue siendo referencia de patrones, sin copiar sus requisitos de residencias.

Los catálogos se inicializan; no se diseñan nuevos CRUD de ellos. Los CRUD existentes de tipos y plantillas quedan inventariados y no se eliminan. Las reglas propuestas están identificadas para revisión y no se presentan como decisiones ya tomadas. Consultar la evidencia específica de cada entrega. La integración real con LoginControl requiere validación en el entorno institucional.

- [14. Referencias legibles y usuarios](14-Referencias-y-usuarios.md)

- [15. Gestión de catálogos](15-Gestion-catalogos.md)
