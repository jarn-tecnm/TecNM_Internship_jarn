# Comités, dictámenes y resoluciones

Contratos: [08. Comités y revisiones](../../../TecNM_Research_Backend_v1/Docs/Specs/08-Comites-revisiones.md) y [07. Envíos](../../../TecNM_Research_Backend_v1/Docs/Specs/07-Postulaciones-envios.md).

| Pantalla Vue | Lecturas y acciones |
|---|---|
| `/gestion/comites` y `/gestion/comites/:id` | Administración lista y mantiene `/committees`. Consultar e incorporar integrantes mediante `/committees/{committeeId}/members`, editar periodos admitidos y conservar historial. Mostrar organización, vigencia y rol según DTO. |
| `/gestion/envios/:id/asignaciones` | Desde un expediente autorizado, listar GET `/submissions/{submissionId}/reviews`. Asignar por POST con `committeeMemberId` elegible del comité del envío. No repetir una asignación existente. |
| `/revisiones` y `/revisiones/:submissionId/:reviewId` | Bandeja de expedientes asignados y espacio de trabajo del integrante autorizado. Cargar el dictamen propio mediante GET `/submissions/{submissionId}/reviews/{id}` y el expediente congelado mediante GET `/submissions/{id}/snapshot`, incluidos los archivos de su manifiesto. Guardar valoración por PUT `/reviews/{id}`, cambiar estado abierto por PATCH `/reviews/{id}/status` y finalizar mediante POST `/reviews/{id}/complete` con resultado y valoración. |
| `/resoluciones` y `/resoluciones/:projectId/:submissionId` | Bandeja de expedientes autorizados para resolución y detalle. Cargar la tramitación mediante GET `/projects/{projectId}/submissions/{id}` y mostrar revisiones visibles, decisión vigente e historial de `/submissions/{submissionId}/academic-decisions`. Registrar decisión o rectificación por POST con `statusId`, `rationale` y `documentId` del documento exigido por el contrato. |

Las bandejas consumen GET `/reviews/assigned` y GET `/submissions/for-decision`, con el filtrado de servidor definido en [13](../../../TecNM_Research_Backend_v1/Docs/Specs/13-Lecturas-para-interfaz.md). El dictamen requiere `reviews.write`, la membresía asignada y un envío en proceso. Confirmar finalización y mostrar el dictamen final de solo lectura. Para decisión, exigir rol `academic_authority` y permiso `academic.authorize`. El documento debe ser del tipo de autorización académica. Presentar la decisión como acción independiente del dictamen. La fecha y el actor los devuelve el servidor. Una rectificación se agrega al historial conforme a D06.

## Aceptación

- Administración asigna a integrante elegible. Otro integrante del mismo comité no puede consultar ni editar el dictamen por enlace directo.
- Guardar borrador, finalizar y regresar al detalle. Una segunda finalización o edición rechazada no cambia el dictamen original.
- Una autoridad autorizada registra decisión sin dictamen favorable y registra una rectificación con su oficio. Ambas entradas quedan en historial. Una cuenta administrativa sin rol académico recibe denegación al intentar decidir.
