# AUTH-11 · Límites centrales y evolución separada

## Funcionalidades completas sin cambiar LoginControl

Ingreso original con ticket/state/code; sesión local revocable; vencimiento; cierre actual o de todas las sesiones propias de Research; deshabilitación local y retiro de roles efectivo en la siguiente solicitud; destino interno después de seleccionar módulo en portal.

## Funciones que el contrato original NO permite garantizar

| Función | Dependencia central faltante | Conducta actual de Research |
| --- | --- | --- |
| Cierre de toda la plataforma desde Research | Sesión central identificable/revocable y operación autenticada para solicitar cierre. | Solo cerrar Research; enlazar portal con etiqueta de alcance real. |
| Cierre local al cerrar LoginControl | Notificación autenticada con identidad de sesión y política de alcance. | Sesión local persiste hasta logout/revocación local/vencimiento. |
| Revocación inmediata al retirar user_modules | Evento de revocación o API de comprobación con semántica/versionado. | Bloqueo en nuevos lanzamientos/canjes; sesión anterior sigue localmente. |
| Sincronizar vencimiento con sesión central | Identificador y expiración/revalidación central en contrato. | Duración local independiente de 60 minutos. |
| Renovar sin visitar portal | Endpoint de renovación/autorización definido y seguro. | Regresar al portal y seleccionar módulo; no pedir contraseña local. |
| Volver automáticamente a Research después de login central | Retorno de módulo registrado preservado por portal. | Usuario selecciona el módulo; Research conserva destino local breve. |
| Dar de alta usuarios centrales desde Research | Contrato autorizado de gestión de usuarios central. | Alta institucional fuera de Research; no suplirla con provisión local. |

No implementar endpoints inventados `/introspect`, `/global-logout`, `/refresh` o `/events` suponiendo que existen. Un botón o background job local no puede suplirlos.

## Requisitos para una ampliación futura, NO parte del paquete implementable actual

Si se acuerda cierre/revocación global: especificar emisor autenticado, módulo destinatario, eventId único, userId central, centralSessionId cuando sea por sesión, tipo de evento, fecha de emisión y vencimiento. Verificar autenticidad, destinatario, vigencia y replay; operaciones idempotentes, persistencia de entrega y reintentos. El HTTP 200 del receptor debe significar registro durable, no una promesa en memoria.

Distinguir «salir de este módulo», «salir de esta sesión central» y «cerrar todas las sesiones de esta persona». Definir límite máximo de propagación y conducta ante pérdida de comunicación. No afirmar cierre instantáneo de módulos desconectados. El contrato no se activa hasta que ambos equipos acuerden e implementen emisor y receptor y pase pruebas conjuntas.

No incorporar PKCE/OIDC ni estos cambios centrales silenciosamente en una implementación basada en el flujo del profesor. Una evolución requiere spec/version de contrato y compatibilidad con los módulos existentes.

## Aceptación de documentación y UX

La liberación actual no exige una capacidad central inexistente, pero sí exige explicar su ausencia. No etiquetar cierre local como global, no afirmar que permiso central se consulta en cada petición y no utilizar la caducidad central de una hora como si se recibiera en exchange.
