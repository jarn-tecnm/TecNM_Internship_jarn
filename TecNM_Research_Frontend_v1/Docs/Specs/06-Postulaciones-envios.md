# Postulaciones, envíos y versiones

Contratos: [07. Postulaciones y envíos](../../../TecNM_Research_Backend_v1/Docs/Specs/07-Postulaciones-envios.md) y [04. Convocatorias](../../../TecNM_Research_Backend_v1/Docs/Specs/04-Convocatorias.md).

## Postulación

En `/proyectos/:id/postulaciones`, consultar `/projects/{projectId}/applications`. Un responsable vigente o administrador con `projects.submit` registra una postulación: selecciona convocatoria abierta, captura número e importe solicitado conforme al contrato, y adjunta archivos desde `/applications/{applicationId}/documents`. Mostrar los requisitos por etapa y el tipo requerido. El servidor valida los documentos obligatorios y el periodo; la lectura de requisitos narrativos orienta al usuario. Una postulación fijada por un envío queda en consulta. Ante conflicto por duplicado, cierre de ventana o cambios concurrentes, conservar captura y recargar convocatoria, requisitos y postulaciones.

## Envío y consulta del expediente

- En `/proyectos/:id/envios`, listar versiones de GET `/projects/{projectId}/submissions`. Mostrar número, fecha, comité, postulación si existe y estado de tramitación. El envío se ofrece para proyectos gestionados, con acceso de escritura definido en [07](../../../TecNM_Research_Backend_v1/Docs/Specs/07-Postulaciones-envios.md).
- En la confirmación mostrar comité vigente, postulación opcional del mismo proyecto y advertir que se fijan propuesta y documentos. POST `/projects/{projectId}/submissions` con `committeeId` y `applicationId` cuando aplique. Mostrar la versión que asigna la API. Si hay un envío en proceso, mostrar el existente y explicar el bloqueo. Las acciones para retirar o completar por PATCH `/submissions/{id}/processing-status` siguen D02.
- En `/proyectos/:id/envios/:envioId`, leer detalle del envío bajo su proyecto y cargar GET `/submissions/{id}/snapshot` y GET `/submissions/{submissionId}/documents`. Presentar la propuesta congelada, el manifiesto y las revisiones/decisiones que devuelva la API al actor. La [descarga por manifiesto](../../../TecNM_Research_Backend_v1/Docs/Specs/13-Lecturas-para-interfaz.md) recupera la versión fijada por el envío. Las correcciones a la propuesta se realizan en el proyecto y un nuevo envío crea otra versión cuando el flujo lo permita.

## Aceptación

- Registrar una postulación válida y recibir errores recuperables cuando vence el plazo o falta un documento obligatorio. Al fijarse en un envío, deja de ser editable.
- Enviar una vez aun si se repite el clic. Verificar que el historial diferencia tramitación y decisión académica. Editar luego la propuesta y cambiar un archivo vigente, y comprobar que el envío conserva el contenido original.
- Desde una cuenta sin acceso al expediente, abrir sus enlaces directos y comprobar que la API tampoco entrega snapshot, manifiesto o binarios.
