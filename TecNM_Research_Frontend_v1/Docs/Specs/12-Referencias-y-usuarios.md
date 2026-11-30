# Referencias legibles y administración de usuarios

## Presentación

- Mostrar nombre o descripción en catálogos de roles, programas, tipos de documento, plantillas y demás referencias. Usar el ID internamente para las operaciones y los filtros.
- Mostrar folio, matrícula o código de referencia ya existente para entidades de operación. Cuando no exista, usar un nombre o título. El enlace «Ver detalle» identifica registros cuya primera columna esté vacía.
- Una referencia histórica conserva su etiqueta aunque ya no se pueda seleccionar. Si la etiqueta no está disponible, mostrar «Referencia no disponible» u omitir el dato secundario. La administración explícita de catálogos puede documentar una excepción.
- Los filtros y selectores muestran texto. Los valores de los campos y los parámetros técnicos pueden seguir siendo numéricos.

## Usuarios

En **Gestión → Usuarios**, administración puede buscar por nombre o correo y consultar nombre, apellidos, correo, roles y estado. En detalle se puede editar el perfil, cambiar los roles delegables y activar o desactivar. El cambio de roles depende de los permisos y de la capacidad que comunica el backend. Un usuario puede tener varios roles asignados.

Con el acceso local de pruebas habilitado, aparecen **Agregar usuario** y **Restablecer contraseña**. En este modo, los usuarios activos con correo único pueden usar ese correo en el mismo formulario de ingreso y la contraseña fija `Temporal-2026`. El restablecimiento cierra las sesiones de pruebas de la cuenta. La cuenta administradora de arranque conserva su acceso por variables de entorno y se excluye del restablecimiento con contraseña compartida.

## Aceptación

- Revisar que los listados, detalles y selectores muestren etiquetas y que proyectos y estudiantes conserven su folio o matrícula.
- Dar de alta una cuenta con un rol delegable, editar nombre, correo y roles, entrar con el correo nuevo y verificar los permisos del rol.
- Restablecer la contraseña, comprobar que termina la sesión de pruebas anterior y volver a ingresar con la contraseña fija.
- Desactivar y comprobar que el acceso se rechaza. Reactivar y comprobar el ingreso. Probar también un usuario que ya existía.
- Consultar el [contrato del backend](../../../TecNM_Research_Backend_v1/Docs/Specs/14-Referencias-y-usuarios.md) y la [configuración local](../../../TecNM_Research_Backend_v1/Docs/AuthenticationSetup.md).
