# Gestión de catálogos de Research

El administrador abre **Gestión → Catálogos**. La pantalla agrupa los 24 catálogos académicos, de convocatorias y documentos, de proyectos y seguimiento, de evaluación y de acceso. Los selectores ordinarios siguen mostrando el nombre. Las convocatorias y las plantillas se gestionan en sus pantallas de operación y de versionado.

## Operaciones

| Método y ruta | Resultado |
|---|---|
| `GET /api/v1/catalogs` | Lista los catálogos gestionados y los campos adicionales de alta. |
| `GET /api/v1/catalogs/{catalog}` | Lista paginada. Admite `search` por nombre o código e `isActive` para filtrar por estado. |
| `GET /api/v1/catalogs/{catalog}/{id}` | Consulta un registro activo o inactivo por su identificador. |
| `POST /api/v1/catalogs/{catalog}` | Agrega un registro activo con nombre y código único sin distinguir mayúsculas. Si corresponde, valida el registro relacionado o el código de país. |
| `PUT /api/v1/catalogs/{catalog}/{id}/name` | Cambia únicamente `name`. El contrato rechaza campos adicionales. |
| `PATCH /api/v1/catalogs/{catalog}/{id}/deactivate` | Desactiva el registro. Las referencias históricas conservan su ID y nombre. |

Para dar de alta una organización, se requiere un tipo activo y un código de país de dos letras. Los programas requieren organización y las líneas de investigación requieren campo académico. Un tipo documental admite una plantilla activa y vigente como relación opcional. Las monedas usan un código de tres letras.

Los registros que identifican al administrador, los estados `pending` y `completed` de los dictámenes y el tipo `academic_authorization` de los oficios se pueden renombrar. Permanecen activos porque el inicio de sesión y los flujos de dictamen y resolución dependen de esos códigos. Agregar un permiso, rol o estado al catálogo conserva las reglas de autorización y transición de la aplicación.

Cada alta, cambio efectivo de nombre y desactivación se guarda en `access.audit_logs`, con la cuenta autora, fecha, tabla, registro, identificador de solicitud y detalle del cambio. La operación y la escritura de auditoría se confirman en la misma transacción. El administrador puede localizar los eventos en **Gestión → Auditoría**, usando los filtros de esquema y tabla. Los endpoints anteriores de tipos documentales y de convocatoria conservan sus contratos y también registran sus cambios.

Se usan tablas existentes. La cuenta PostgreSQL del backend necesita lectura, inserción y actualización en los catálogos y permiso de inserción en `access.audit_logs`.
