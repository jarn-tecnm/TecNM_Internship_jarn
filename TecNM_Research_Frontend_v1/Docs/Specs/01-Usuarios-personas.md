# Usuarios de referencia y perfiles académicos

Contratos: [01. Identidad y permisos](../../../TecNM_Research_Backend_v1/Docs/Specs/01-Identidad-permisos.md) y [02. Personas](../../../TecNM_Research_Backend_v1/Docs/Specs/02-Personas.md).

| Pantalla Vue | Lecturas y acciones |
|---|---|
| `/gestion/usuarios` y `/gestion/usuarios/:id` | Buscar usuarios locales mediante GET `/users` y consultar GET `/users/{id}`. Mostrar nombre y datos necesarios para distinguir cuentas. Si se aprueba la gestión de asignaciones (D02), listar, agregar y dar de baja relaciones mediante `/users/{id}/roles`. |
| `/investigadores` y `/investigadores/:id` | Administración lista mediante GET `/researchers`. Administración y el titular consultan GET `/researchers/{id}`. Mostrar identidad, adscripciones, formación académica, experiencia y líneas en secciones con paginación independiente. |
| `/estudiantes` y `/estudiantes/:id` | Administración lista mediante GET `/students`. Administración y el titular consultan GET `/students/{id}`. Mostrar identificación académica, programa, matrícula y datos de contacto permitidos por el detalle. |

En el acceso al perfil propio, navegar al perfil local autorizado mediante GET `/profiles/me`, según el [contrato de lectura](../../../TecNM_Research_Backend_v1/Docs/Specs/13-Lecturas-para-interfaz.md). Si falta el perfil, explicar que requiere alta o vinculación institucional. Las altas y ediciones se presentan a usuarios autorizados según [02](../../../TecNM_Research_Backend_v1/Docs/Specs/02-Personas.md). Usar los campos de cada Create/Update. Cuando se permita el alta, seleccionar el usuario de referencia mediante una lectura autorizada. Adscripciones, grados, experiencias y líneas usan sus respectivas subcolecciones bajo `/researchers/{researcherId}`. Enviar edición de línea como alta o baja de la relación según el contrato. Las bajas lógicas y restauraciones se ofrecen donde están contratadas.

La administración de asignaciones, cuando se habilite, muestra roles existentes, usuario afectado y estado actual. Permitir solo acciones admitidas por la API para ese administrador. La sincronización externa opera fuera de la interfaz.

## Aceptación

- Una persona consulta su perfil y los datos permitidos. Abrir el perfil ajeno sin ámbito muestra acceso restringido o recurso no disponible.
- Intentar vincular un usuario que ya tiene perfil o registrar una relación duplicada conserva el formulario y explica el conflicto. Los registros históricos conservan referencias.
- Una cuenta que acaba de ingresar y carece de roles ve el estado de permisos pendientes en rutas internas. Cuando se habilite la asignación de roles, comprobar su efecto al volver a consultar la sesión y la denegación de autoescalamiento.
