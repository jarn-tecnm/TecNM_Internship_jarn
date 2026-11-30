# Reglas generales del backend

Versión de trabajo: 13/noviembre/2026. Este paquete define el backend completo; no implementa código. Las pruebas automatizadas quedan en pausa. Las reglas marcadas SQL son obligaciones verificadas en el script adjunto. Las propuestas son decisiones de diseño sugeridas, no requisitos previamente confirmados.

## Alcance y fuentes

API REST para registrar, tramitar, consultar y descargar información de investigación del TecNM Monclova, integrada con una macroplataforma. Frontend Vue 3 separado. No login local, contraseñas, Razor ni módulos de residencias. No crear administración de catálogos; su carga inicial se define en 11-Inicializacion-catalogos.md. No borrar los CRUD existentes de catálogos en esta etapa documental.

Orden para resolver diferencias: instrucción explícita vigente del usuario; SQL adjunto para nombres y restricciones; especificaciones para comportamiento propuesto; código para estado realmente implementado. Si una regla funcional contradice un trigger, registrar discrepancia y resolver antes de implementar esa operación. No modificar la BD silenciosamente para hacer pasar una funcionalidad.

Tecnología observada: .NET 10, ASP.NET Core Web API, EF Core 10 y Npgsql. PostgreSQL 16+ según instalador; versión efectiva por confirmar. No volver a .NET 8 por recuerdos del proyecto. Vertical Slice por feature: controlador, solicitudes, respuestas y servicio juntos para CRUD sencillo; separar procesos complejos cuando facilite comprensión. EF directamente desde servicio; no repositorio, MediatR, CQRS ni interfaz por clase obligatorios. Common, Data, Entities e Infrastructure se conservan.

## Contrato HTTP común

Prefijo `/api/v1`. JSON camelCase y mensajes es-MX. IDs long positivos. Fechas date como YYYY-MM-DD (DateOnly); instantes ISO 8601 con zona, guardados UTC. El servidor asigna tiempos y actor de auditoría. No permitir sobreescritura por body de createdBy, updatedBy, deletedBy, uploadedBy, submittedBy, authorizedBy, changedBy.

| Operación | Resultado |
|---|---|
| GET colección | 200 PageResponse |
| GET detalle | 200 DTO o 404 |
| POST recurso | 201 DTO + Location que resuelve el recurso |
| PUT editable | 200 DTO actualizado |
| PATCH estado/baja/restauración | 204 |
| Validación de entrada | 400 ValidationProblemDetails o ProblemDetails |
| Sin identidad válida | 401 |
| Identidad sin permiso | 403 |
| Registro inexistente o ajeno al padre | 404 |
| Duplicado, relación o transición incompatible | 409 ProblemDetails |
| Archivo demasiado grande | 413 |
| Fallo inesperado | 500 ProblemDetails sin SQL ni secretos |

Paginación real de Common/ApiSupport.cs: pageNumber=1, pageSize=20 (1–100), search máximo 250, includeDeleted=false. Respuesta `{items,totalCount,pageNumber,pageSize,totalPages,hasPreviousPage,hasNextPage}`. Filtros por FK explícitos de cada módulo y orden estable; por defecto displayOrder,id donde existan, historial por fecha DESC,id DESC. includeDeleted solo administración y nunca público. Proyección LINQ Expression antes de materialización; Where sobre entidad antes de Select. AsNoTracking en lectura. No serializar navegaciones EF.

Valores numéricos corresponden a precisión del DDL; decimal para dinero, cantidad y porcentaje. Validar longitud, trim, no vacíos, FK y nulabilidad del diccionario. No crear campos de DTO solo porque aparecen en entidad. Propietario de ruta se obtiene de ruta, se valida y no se mueve por PUT. Los DTO públicos son listas explícitas de campos.

## Eliminación y estados

Recursos editables con baja lógica: establecer deletedAt/deletedBy y desactivar/ocultar. Restaurar borra deletedAt/deletedBy pero deja inactivo y oculto. Activación y visibilidad son acciones separadas y explícitas; no toggles. No añadir estas operaciones a historiales, archivos, envíos o relaciones que el trigger obliga a cerrar por periodo. No eliminación física por API.

SQL: archivos, auditoría, historias de estado, decisiones y consolidación son append-only. Relaciones con periodo conservan identidad histórica. Estados actuales proceden de historias o vistas, no de tablas *_current_status. No introducir copia de decisión actual en envío.

## Contrato V: asociaciones documentales versionadas

Aplica exactamente a las rutas *_documents enumeradas en módulos, excepto reviews.submissions_documents (solo trigger).

| Método | Ruta relativa a colección del propietario | Solicitud | Respuesta |
|---|---|---|---|
| GET | colección | PageQuery; documentTypeId opcional | 200 versiones autorizadas |
| GET | colección/{id} | id y propietario | 200 relación y metadata segura de archivo |
| POST | colección | {documentId,title} | 201 relación nueva y Location |
| PATCH | colección/{id}/current | Sin cuerpo | 204 selección de versión histórica accesible |
| PATCH | colección/{id}/visibility | {isVisible} | 204 si el proceso permite publicar |

El servidor deriva documentTypeId del archivo y propietario de ruta; asigna versionNumber=max+1 para propietario+título normalizado+tipo. No aceptar isCurrent ni versionNumber del cliente. Transacción: bloquear propietario/grupo, desmarcar anterior y agregar nueva vigente. Es obligatorio exactamente un vigente si quedan versiones no eliminadas, según trigger diferido. FK compuesta verifica correspondencia archivo/tipo. No existe PUT de contenido ni DELETE de versiones. Una relación ocultada no destruye archivo ni cambia manifiesto de envío. POST devuelve `{id,ownerId,documentId,documentTypeId,title,versionNumber,isCurrent,isVisible,originalFileName,mediaType,sizeBytes,sha256}`; sustituir ownerId por projectId/applicationId/etc. según tabla, no almacenar ownerId genérico.

## Transacciones y concurrencia

Alta de proyecto y cambio de responsable son transacciones con comprobaciones diferidas al commit. Ediciones de propuesta, documentos y envíos deben bloquear el mismo proyecto. Mutación de convocatoria/requisitos y postulación deben bloquear la misma convocatoria. Versiones documentales se serializan por grupo; conservar patrón de bloqueo usado en Templates.cs. Historial de decisión se serializa por envío. Respetar orden de locks coherente (proyecto, convocatoria si aplica, envío, colección documental) para reducir deadlocks; ante serialización/deadlock devolver conflicto reintentable sin escritura parcial.

No duplicar snapshots/manifiestos que ya generan triggers. Manejar errores al SaveChanges y al Commit: 23505/23503→409, 23514→400, P0001→409; no publicar texto SQL completo. No convertir todos los DbUpdateException en éxito ni todos en 400.

## Verificación durante implementación

Compilar después de cada módulo cuando exista SDK compatible; Swagger y PostgreSQL para criterios manuales. No crear proyectos de pruebas por ahora. El inventario es revisión estática, no evidencia de compilación o funcionamiento. Entrega futura enumera archivos modificados, verificación realizada y limitaciones reales. Cambiar especificación y código juntos si cambian requisitos.
