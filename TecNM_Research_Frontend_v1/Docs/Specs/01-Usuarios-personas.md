# Usuarios de referencia y perfiles académicos

Contratos: [01. Identidad y permisos](../../../TecNM_Research_Backend_v1/Docs/Specs/01-Identidad-permisos.md) y [02. Personas](../../../TecNM_Research_Backend_v1/Docs/Specs/02-Personas.md).

| Pantalla Vue | Lecturas y acciones |
|---|---|
| `/gestion/usuarios` y `/gestion/usuarios/:id` | Buscar usuarios locales mediante GET `/users` y consultar GET `/users/{id}`. Mostrar nombre y datos necesarios para distinguir cuentas. Si se aprueba la gestión de asignaciones (D02), listar, agregar y dar de baja relaciones mediante `/users/{id}/roles`. |
| `/investigadores` y `/investigadores/:id` | Administración lista mediante GET `/researchers`. Administración y el titular consultan GET `/researchers/{id}`. Mostrar identidad, adscripciones, formación académica, experiencia y líneas en secciones con paginación independiente. |
| `/estudiantes` y `/estudiantes/:id` | Administración lista mediante GET `/students`. Administración y el titular consultan GET `/students/{id}`. Mostrar identificación académica, programa, matrícula y datos de contacto permitidos por el detalle. |

En el acceso al perfil propio, navegar al perfil local autorizado mediante GET `/profiles/me`, según el [contrato de lectura](../../../TecNM_Research_Backend_v1/Docs/Specs/13-Lecturas-para-interfaz.md). Si falta el perfil, explicar que requiere alta o vinculación institucional. Las altas y ediciones se presentan a usuarios autorizados según [02](../../../TecNM_Research_Backend_v1/Docs/Specs/02-Personas.md). Usar los campos de cada Create/Update. Cuando se permita el alta, seleccionar el usuario de referencia mediante una lectura autorizada. Adscripciones, grados, experiencias y líneas usan sus respectivas subcolecciones bajo `/researchers/{researcherId}`. En las pantallas de autoservicio, las acciones se habilitan para el perfil propio. La API verifica el ámbito de las operaciones.

La administración de asignaciones, cuando se habilite, muestra roles existentes, usuario afectado y estado actual. Permitir solo acciones admitidas por la API para ese administrador. La sincronización externa opera fuera de la interfaz.

## Mi perfil de investigador

| Sección | Acciones |
|---|---|
| Adscripciones | Agregar, desactivar y volver a activar. Mostrar el nombre de la organización, las fechas y el estado. Las adscripciones inactivas siguen visibles y se pueden reactivar desde la tabla o el detalle. |
| Formación académica | Agregar un grado y editar sus datos para corregir un registro. |
| Experiencia | Agregar una experiencia y editar sus datos para corregir un registro. |
| Líneas de investigación | Buscar por nombre de línea o campo académico y filtrar el listado por campo. Al vincular, elegir opcionalmente un campo y buscar la línea por nombre o código. Al cambiar de campo se borra la selección anterior. La baja elimina la relación del listado habitual con confirmación. |

## Aceptación

- Una persona consulta su perfil y los datos permitidos. Abrir el perfil ajeno sin ámbito muestra acceso restringido o recurso no disponible.
- Intentar vincular un usuario que ya tiene perfil o registrar una relación duplicada conserva el formulario y explica el conflicto. Los registros históricos conservan referencias.
- Una cuenta que acaba de ingresar y carece de roles ve el estado de permisos pendientes en rutas internas. Cuando se habilite la asignación de roles, comprobar su efecto al volver a consultar la sesión y la denegación de autoescalamiento.

- Desde una sesión investigadora, completar las cuatro operaciones en el perfil propio. Verificar que los botones de autoservicio no se habilitan para un perfil ajeno y que la API rechaza su modificación.
