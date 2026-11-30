# Proyectos, equipo y seguimiento

Contratos: [06. Proyectos](../../../TecNM_Research_Backend_v1/Docs/Specs/06-Proyectos.md) y [09. Seguimiento](../../../TecNM_Research_Backend_v1/Docs/Specs/09-Plan-seguimiento.md).

| Pantalla Vue | Lecturas y acciones |
|---|---|
| `/proyectos` | GET `/projects`. Buscar por texto y filtrar por organización, investigador, estudiante, cuerpo, línea, modo de gestión y estado según el contrato y ámbito. Mostrar código, título, responsable y estado según DTO. |
| `/proyectos/nuevo` | POST `/projects`. Capturar identificación, fechas, clasificación, modo de gestión, propuesta y responsable inicial con los campos del Create. Enviar `initialLead` en la misma solicitud. Abrir el detalle solo cuando se confirme el alta. |
| `/proyectos/:id` | GET `/projects/{id}`. Separar ficha, equipo, documentos, plan, finanzas, productos y postulaciones/envíos en secciones. Cada sección se carga según acceso y paginación propios. La edición de la propuesta usa PUT y respeta los campos del Update. |

La ficha muestra modo de gestión, estado y avance devueltos por la API. Exponer acciones de activación y visibilidad con confirmación y según ámbito; una marca de visibilidad por sí sola no concede acceso público (D08). Las acciones de baja y restauración siguen el contrato. El borrador admite los campos narrativos opcionales. La postulación y el envío aplican el contrato y las decisiones de completitud D03.

Equipo: consultar y mantener investigadores, estudiantes, líneas y vínculos con cuerpos en sus subcolecciones. Para periodos usar la fecha de fin admitida por el contrato. Mostrar historial de responsable de GET `/projects/{projectId}/lead-history`. Para el cambio, seleccionar una membresía elegible del proyecto, solicitar motivo y enviar POST `/projects/{projectId}/lead-changes`. Al confirmar, actualizar ficha, equipo e historial.

## Plan y seguimiento

Usar GET `/projects/{id}/work-plan` según [09](../../../TecNM_Research_Backend_v1/Docs/Specs/09-Plan-seguimiento.md), y cargar colecciones paginadas por padre: objetivos bajo proyecto, hitos bajo objetivo y actividades bajo hito. Mostrar título, fechas, estado y porcentaje devuelto cuando aplique. Para el estado actual de cada nivel usar el resumen o su ruta `current-status`; distinguir ausencia de historial de un estado registrado. Distinguir objetivo general y específicos. Implementar alta, edición, baja y restauración según el contrato de cada colección.

En cada nivel con historial, presentar la colección `status-history` con fecha, actor, estado, avance y observaciones devueltos por la API. Registrar un cambio con POST de historial y mostrar el resultado confirmado. Adjuntar evidencias mediante las rutas de historial que define 09 y el contrato V. Mantener histórico de solo lectura. Las transiciones, el cierre y los porcentajes agregados dependen de D04/D05. La pantalla presenta los valores y transiciones que admita el servidor.

## Aceptación

- Crear un proyecto con responsable y comprobar que el resultado de un alta fallida no deja un proyecto visible sin responsable. Cambiar de responsable y verificar que se conserva el anterior.
- El participante autorizado puede consultar el proyecto. Las acciones de edición se limitan al responsable o administrador autorizado, y un tercero no accede por URL directa.
- Agregar objetivo, hito, actividad, avance y evidencia. Cambiar de padre durante la navegación actualiza las opciones y la API rechaza relaciones cruzadas. El histórico sigue disponible después de registrar avances adicionales.
