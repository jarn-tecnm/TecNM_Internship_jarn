# Especificaciones del frontend de Investigación

Aplican a `TecNM_Research_Frontend_v1` y complementan los contratos REST de Investigación. Las rutas de interfaz, distribución de pantallas y mensajes de estos documentos son decisiones de diseño para la implementación. Los nombres de campos, permisos y reglas de negocio provienen de los contratos enlazados. Las decisiones institucionales abiertas se registran en [DECISIONES](../../../TecNM_Research_Backend_v1/Docs/Specs/DECISIONES.md).

| Especificación | Alcance |
|---|---|
| [Autenticación](00-Autenticacion.md) | LoginControl, acceso de pruebas, sesión, CSRF y cierre |
| [00. Comportamiento común](00-General.md) | Navegación, sesión, formularios, errores, selección y verificación |
| [01. Usuarios y personas](01-Usuarios-personas.md) | Usuarios de referencia, asignación de roles, investigadores y estudiantes |
| [02. Cuerpos académicos](02-Cuerpos-academicos.md) | Integrantes, periodos, liderazgo, consolidación y vinculación |
| [03. Convocatorias](03-Convocatorias.md) | Consulta pública, gestión y requisitos |
| [04. Documentos](04-Documentos.md) | Carga, descarga, archivos de cada proceso y plantillas |
| [05. Proyectos y seguimiento](05-Proyectos-seguimiento.md) | Alta, equipo, responsable, objetivos, hitos, actividades e historial |
| [06. Postulaciones y envíos](06-Postulaciones-envios.md) | Registro, expedientes congelados, manifiesto y versiones |
| [07. Comités y resoluciones](07-Comites-resoluciones.md) | Asignaciones, dictámenes y decisión académica |
| [08. Finanzas y productos](08-Finanzas-productos.md) | Partidas, financiamiento, gastos, productos y autores |
| [09. Consulta, reportes y auditoría](09-Consulta-reportes-auditoria.md) | Directorio público, descargas, exportaciones y visor de auditoría |
| [10. Implementación y aceptación](10-Implementacion-y-aceptacion.md) | Orden de entregas, rutas REST, políticas y pruebas integradas |
| [11. Homologación visual](11-Homologacion-visual.md) | Estándar compartido con Residencias para navegación, cabeceras, tablas y formularios |
| [12. Referencias y usuarios](12-Referencias-y-usuarios.md) | Etiquetas y folios visibles, gestión de usuarios y acceso local |

La [especificación de autenticación del frontend](00-Autenticacion.md) rige el acceso institucional, las rutas de sesión y sus estados. Para mantener las pantallas use la guía de implementación, la especificación de homologación y el [plan](../../../TecNM_Research_Backend_v1/Docs/Specs/PLAN-IMPLEMENTACION.md).
