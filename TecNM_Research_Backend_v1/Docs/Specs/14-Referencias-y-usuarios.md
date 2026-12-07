# Etiquetas de referencia y administración de cuentas locales

Las API conservan los identificadores en operaciones y agregan etiquetas, nombres o folios a las proyecciones autorizadas. `GET /api/v1/reference-data/{catalog}/labels?ids=1&ids=2` resuelve hasta cien referencias por consulta para usuarios con roles. Puede devolver la etiqueta de un elemento histórico. La lectura de roles requiere administración. Las opciones públicas de catálogos se limitan a elementos activos y visibles de organizaciones, líneas, tipos de convocatoria y tipos de producto. Las opciones públicas de autores salen de productos publicados.

## Usuarios

| Operación | Contrato |
|---|---|
| `GET /api/v1/users` y `GET /api/v1/users/{id}` | Agregan correo y roles vigentes con sus nombres. Se conservan los controles de directorio y perfil propio. |
| `GET /api/v1/users/capabilities` | Expone a administración la disponibilidad del alta/restablecimiento local y de la edición de roles. |
| `POST /api/v1/users` | Alta administrativa local con nombre, apellidos, correo único, estado y roles delegables. Disponible en pruebas de usuarios. |
| `PUT /api/v1/users/{id}` | Edita nombre, apellidos, correo y estado. Con `roleIds` presente, reemplaza las asignaciones vigentes delegables. Sin `roleIds`, conserva los roles. |
| `PATCH /api/v1/users/{id}/active` | Activa o desactiva. La desactivación revoca las sesiones locales. |
| `POST /api/v1/users/{id}/reset-password` | Registra el restablecimiento y revoca sesiones de pruebas. Disponible en pruebas de usuarios. |

Administración de cuenta propia o de otras cuentas administradoras se rige por el procedimiento institucional. Las cuentas nuevas reciben una identidad local independiente. Para identidades ya vinculadas, LoginControl vuelve a sincronizar sus datos de perfil cuando se reanuda el ingreso central.

## Acceso temporal

Las cuentas activas con correo único pueden usar el acceso local con contraseña registrada en Research. La administración puede enviar un enlace de contraseña.

La contraseña de pruebas es una regla fija del modo local. No hay una contraseña distinta por usuario ni un cambio de esquema para esta funcionalidad. El restablecimiento aplica la misma regla y obliga a volver a ingresar. Al apagar este modo, sus sesiones dejan de ser utilizables.
