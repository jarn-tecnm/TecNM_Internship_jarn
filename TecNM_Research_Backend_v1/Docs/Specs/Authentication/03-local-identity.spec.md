# AUTH-03 · Identidad y primer ingreso

## Identificador canónico

Resolver siempre `IdentityProvider="tecnm-logincontrol"` + `ExternalSubject=UUID central en formato D minúsculo`. El Id local sigue siendo long. El índice único existente garantiza una sola cuenta por identidad, incluyendo registros desactivados o eliminados lógicamente.

Nunca buscar/vincular por correo, nombres, rol enviado por Vue, parámetro userId o identificador Google/Microsoft que el contrato central no entrega.

## Validar la respuesta del canje

- Id: UUID no vacío; nombres y apellido paterno no blancos.
- FirstNames hasta 150; combinación de apellidos hasta 200; correo primario hasta 320; sin truncamientos silenciosos.
- Al menos un correo válido. Si se entregan ambos, ambos deben ser de tipo string y válidos; Google del dominio exacto `itsmva.edu.mx`, Microsoft de `monclova.tecnm.mx`. Sin subdominios, espacios internos o caracteres de control. Dominios se comparan sin distinguir mayúsculas; no transformar identificador central a partir del correo.
- MaternalLastName null/vacío se permite. No interpretar datos como HTML; JSON tipado y salida escapada.
- Google/Microsoft pueden representar a la misma persona aunque sean correos distintos: el vínculo lo determina exclusivamente el UUID central.

## Mapeo

| Local | Fuente/regla |
| --- | --- |
| IdentityProvider | Literal fijo `tecnm-logincontrol`. |
| ExternalSubject | user.id canónico. |
| GivenName | firstNames con trim exterior. |
| FamilyName | paternalLastName y maternalLastName no vacío, unidos por un espacio. |
| Email | microsoftEmail no vacío; si falta, googleEmail. Trim exterior y normalización consistente del dominio. |
| IsActive / DeletedAt | Estado local; nunca sobrescribirlos al sincronizar. |
| Roles/perfiles | Relaciones locales; nunca inferirlas del correo o del acceso central. |

No se agregan columnas para los dos correos por necesidad del login. El primario se actualiza en cada ingreso exitoso; conservar el identificador local. Los nombres son datos de identidad central; no sobreescribir información académica propia de perfiles.

## Aprovisionamiento

Dentro de una transacción local:

1. Buscar la pareja canónica sin filtrar desactivados o borrados.
2. Existente inactivo o DeletedAt no null: rechazar, sin restaurar, duplicar o modificar relaciones.
3. Existente activo: actualizar solo nombres/correo cuando cambiaron. Preservar roles y relaciones.
4. Ausente: crear activo, visible, sin roles ni perfil; CreatedBy=null para aprovisionamiento externo del propio sujeto, con evento de seguridad. Al tener Id, usarlo en eventos posteriores. No asignar administrador ni viewer automáticamente.
5. Colisión de índice por otro ingreso concurrente: rollback de la transacción fallida, limpiar tracking, recargar por la pareja y verificar estado; reintento local acotado una vez, sin segundo canje central. No capturar como éxito cualquier violación única.
6. Crear sesión y confirmar; sin rol puede consultar me/logout y ver pendiente de permisos, pero no datos de negocio.

No usar `IsVisible` como estado de seguridad. Una cuenta oculta pero activa no debe perder sesión por ese solo atributo. IsActive y DeletedAt sí son determinantes.

## Usuarios previos

Si un usuario con otro IdentityProvider comparte correo, no fusionar, sobrescribir proveedor o crear roles cruzados. Detener aprovisionamiento de ese caso con identity_conflict y solicitar vinculación administrativa controlada. Comprobar ambas variantes de correo recibido, sin asumir unicidad global del email.

La vinculación inicial se prepara como migración de datos separada: revisar correspondencia de Id local a UUID central, aprobar identidad por fuentes institucionales, actualizar pareja conservando Id, y verificar índice único, perfiles y relaciones. No reutilizar identidades `demo-platform`; no incluir usuarios reales/secretos en seeds. Los conflictos no se resuelven automáticamente.

El módulo de administración de usuarios/roles es otra funcionalidad. Para el primer administrador se permite un procedimiento operativo controlado de vinculación/asignación a un rol ya existente, con auditoría; no una puerta de bootstrap pública.

## Aceptación

AUTH-A13: dos ingresos concurrentes crean un solo usuario. AUTH-A14: cuenta bloqueada sigue bloqueada. AUTH-A15: cambios de correo no cambian Id local. AUTH-A16: nuevo usuario queda sin privilegios y no recibe Researchers/Students automáticamente.
