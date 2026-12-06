# Configuración y operación del acceso de Investigación

Para el acceso con contraseña individual en Development y producción, usa [Acceso local de Research](../README.md#acceso-local-de-research). Esta guía documenta LoginControl y el acceso histórico de pruebas.

La implementación conserva el flujo original: ticket → cookie/state → authorize central en navegador → code/state → exchange entre backends → sesión Research. Las sesiones de pruebas en Development se describen a continuación. El acceso institucional sigue el contrato de LoginControl.

## Estado inicial

El acceso está deshabilitado por defecto (`LoginControl:Enabled=false`) y las APIs privadas permanecen cerradas. Se retiraron credenciales/JWT heredados de appsettings.json y dependencias no utilizadas. Configurar conexión propia y persistencia de claves antes de ejecutar. No hay migración ni seed automáticos al arrancar.

## Base de datos existente

Aplicar SOLO `Docs/DataBase/Migrations/20261113_research_logincontrol_tables.sql`, con el propietario autorizado del esquema access. No repetir si ya se crearon las tres tablas; comparar su estructura. Si se crearon con otra cuenta, revisar y aplicar el script opcional de permisos `20261113_research_logincontrol_grants.sql` al rol real de conexión, sin cambiar propietarios. El script es aditivo y valida precondiciones. No ejecutarlo a través de un endpoint público.

`install_tecnm_research_db.sql` es un instalador de desarrollo DESTRUCTIVO preexistente: recrea la base y contiene datos demo. Solo para una base nueva/descartable; ahora incluye las tres tablas antes de RESET ROLE para preservar propietario. Nunca utilizar ese instalador para actualizar una base existente.

El esquema de Research usa is_active en tablas y vistas. El instalador y el mapeo de EF Core en AppDbContext.Authentication.cs usan ese nombre. Si una base creada con un instalador anterior aún tiene isactive, comprueba su esquema antes de actualizarla y conserva sus datos.

## Acceso de pruebas sin LoginControl

1. Si la base de Research ya tiene las tablas de autenticación, aplica `Docs/DataBase/Migrations/20261130_research_test_login.sql` sobre tu base de desarrollo. Para una instalación nueva, el instalador ya incluye el cambio. La cuenta de conexión necesita poder consultar los catálogos de acceso y crear el usuario y su asignación en `access.users` y `access.users_roles`.
2. Define las variables siguientes en el **proceso del backend**. Mantén los valores de usuario y contraseña fuera del repositorio y de las variables `VITE_*`.

   | Variable | Valor |
   | --- | --- |
   | `ASPNETCORE_ENVIRONMENT` | `Development` (el perfil ResearchHttps ya lo configura). |
   | `LoginControl__Enabled` | `false` mientras el portal central no esté habilitado. |
   | `ResearchTestLogin__Enabled` | `true`. |
   | `ResearchTestLogin__Username` | Usuario que tú elijas. |
   | `ResearchTestLogin__Password` | Contraseña que tú elijas, de 12 a 256 caracteres. |

3. Reinicia el backend y abre `https://localhost:5085/auth/login` con el frontend ejecutándose por HTTPS. Aparece **Ingresar para pruebas**. El primer acceso correcto crea una identidad propia de pruebas con el rol activo `administrator`. Su sesión tiene todos los permisos activos del catálogo. PostgreSQL conserva la identidad para auditoría y la sesión revocable. Las credenciales permanecen en el entorno del backend. Los endpoints de negocio siguen aplicando sus reglas, incluidos los roles específicos donde los exija el flujo.
4. Para retirar el acceso, deshabilita `ResearchTestLogin__Enabled` y reinicia. Mientras esté deshabilitado, sus cookies no autentican. Para invalidar las sesiones antes de volver a habilitarlo o al rotar credenciales, usa **Cerrar mis sesiones de Investigación** mientras tengas acceso a esa cuenta.

El backend expone GET `/api/v1/session/options` para que Vue conozca los modos disponibles y POST `/api/v1/session/test-login` para autenticar con usuario y contraseña. El POST requiere HTTPS, origen permitido y CSRF, y aplica el límite de intentos por IP de la sesión. Fuera de Development, habilitar la opción produce un error de configuración de arranque.

## Registro central

Solicitar al superadministrador de LoginControl:

- ModuleId de Investigación por ambiente.
- API key privada del módulo.
- PortalUrl, AuthorizeUrl (`/api/modules/authorize`) y ExchangeUrl (`/api/modules/exchange`).
- Registrar la URL pública EXACTA `https://<origen-research>/api/v1/session/logincontrol` y asignar los usuarios autorizados.

No usar la clave JWT central ni incorporar API key en Vue. El canje no devuelve permisos, sesión central o vencimiento; los roles permanecen en Research.

## Configuración del backend

ASP.NET lee variables de entorno, configuración del host o user-secrets de Development. No carga archivos .env por sí solo; Docker puede usar env_file. Ejemplo de claves (valores reales fuera de git):

| Clave | Valor a configurar |
| --- | --- |
| ConnectionStrings__DefaultConnection | Conexión PostgreSQL de Research, con su credencial propia. |
| LoginControl__Enabled | true al completar registro/configuración. |
| LoginControl__ModuleId | UUID entregado por LoginControl. |
| LoginControl__ApiKey | Clave entregada; solo secreto del servidor. |
| LoginControl__PortalUrl | Origen HTTPS central, terminado en /. |
| LoginControl__AuthorizeUrl | URL HTTPS central de authorize. |
| LoginControl__ExchangeUrl | URL HTTPS central de exchange. |
| ResearchAccess__PublicOrigin | Origen HTTPS del frontend, sin rutas/query. |
| ResearchAccess__DataProtectionKeysPath | Directorio privado, persistente y fuera del webroot; compartido entre réplicas de Research del mismo ambiente. |
| AllowedHosts | Hosts públicos permitidos separados por punto y coma. |
| ReverseProxy__KnownProxies__0 | IP del proxy confiable, solo si existe. |
| Cors__AllowedOrigins__0 | Únicamente si se usa frontend de otro origen HTTPS. Preferir mismo origen. |

Las opciones completas no secretas están en Docs/Specs/Authentication/configuration.example.json. Valores locales por defecto: absoluto 60 minutos, inactividad 30 minutos, precisión de registro de actividad hasta 60 segundos y correlación 120 segundos. No hay refresh automático. No compartir claves de Data Protection entre ambientes o con LoginControl. Proteger key ring con permisos del usuario de servicio y controles del almacenamiento.

Se rechazan peticiones no HTTPS a APIs, aunque falte puerto de redirección. X-Forwarded-* se ignora cuando no hay proxies configurados; no confiar en todos los emisores por listas vacías. La API devuelve 401/403 JSON, no HTML del portal.

## HTTPS local y frontend

1. Configurar backend con certificado local y URL HTTPS (ejemplo puerto 7185), además de su conexión/secretos de Development.
2. Exportar/configurar `RESEARCH_HTTPS_CERT` y `RESEARCH_HTTPS_KEY` como rutas de certificado/clave TLS del frontend; mantenerlos fuera de git.
3. `RESEARCH_BACKEND_URL=https://localhost:7185`, `ResearchAccess:PublicOrigin=https://localhost:5085`, AllowedHosts=localhost.
4. Vite verifica certificados upstream. Solo para loopback local con certificado de desarrollo se permite `RESEARCH_DEV_SELF_SIGNED=1`; en producción se verifica TLS.
5. Ejecutar `npm ci` y `npm run dev` en el frontend; confiar el certificado en el navegador y registrar callback HTTPS local en el ambiente central de pruebas.

El frontend no utiliza localStorage/sessionStorage para autenticar y no tiene formulario de contraseña. Las vistas antiguas de Residencias se conservaron en disco, pero no se enrutan ni se presentan como funcionalidades de Research. El panel inicial y la consulta de plantillas usan identidad/contratos de Research.

## Primer ingreso y administración inicial

Un usuario central autorizado se crea localmente activo y sin roles; ve «Pendiente de permisos». No se crea Researchers/Students ni se asigna administrator/viewer automáticamente. Para habilitar trabajo, vincular/asignar un rol existente mediante el procedimiento administrativo autorizado del proyecto. El alcance no incluye CRUDs nuevos de catálogos/usuarios.

La pareja estable es identity_provider=tecnm-logincontrol y external_subject=UUID central canónico. Para usuarios previos, revisar/vincular explícitamente conservando su Id; no apropiarse de una cuenta por coincidencia de correo. No utilizar identidades demo como usuarios institucionales.

## Cierre, disponibilidad y monitoreo

- Logout actual y logout-all afectan únicamente Research. Una cookie anterior deja de autenticar tras revocación de su fila.
- El cierre central o la desasignación de módulo no invalida sesiones Research ya creadas; se aplican los límites locales. No hay endpoint central de introspección/eventos en el contrato actual.
- Caída central: los ingresos nuevos fallan de forma controlada; las sesiones locales válidas continúan operando. Caída de DB local: 503, sin confiar en claims cacheados ni borrar una cookie como si fuera logout confirmado.
- Un canje con resultado perdido no se repite; volver al portal para nuevo intento.
- /api/health comprueba proceso; /api/health/ready comprueba acceso a las tablas técnicas y un roundtrip de Data Protection. Son endpoints anónimos sin configuración sensible.
- Métricas System.Diagnostics.Metrics en `TecNM.Research.Authentication`: intentos, sesiones creadas, duración/resultado de canje y rate limiting. Active_sessions es una muestra de DB en cada limpieza (15 minutos por defecto), no conteo instantáneo.
- Logs y eventos no incluyen tickets, códigos, state, cookies, API keys ni respuestas completas centrales. Configurar también proxy/APM para no registrarlos.
- Límites por IP/etapa: 10/minuto; me/csrf 120/minuto. Ajustar con métricas para NAT del campus. En varias réplicas aplicar presupuesto agregado en gateway/almacén compartido: el limitador de proceso no representa cuota global.

## Pruebas y entrega

Desde raíz: `dotnet build TecNM.Research.slnx -m:1 --disable-build-servers`, `bash scripts/research/test-auth.sh`, `npm --prefix TecNM_Research_Frontend_v1 test`, `npm --prefix TecNM_Research_Frontend_v1 run build`.

El script usa Docker/PostgreSQL 17 descartable, carga el instalador dentro de ese contenedor y elimina solo su contenedor al finalizar. No usa la conexión de producción. Alternativamente, inicializar una base aislada y proporcionar RESEARCH_TEST_DATABASE; las pruebas rechazan nombres que no terminen en _isolated.

La prueba con el portal institucional real exige credenciales, registro del módulo y usuario de pruebas. No se declara completada por compilar o usar proveedor simulado. Revisar Verification.md para evidencia y pendientes.


### Probar con el correo de un usuario existente

Además de las variables del administrador de arranque, configura `ResearchTestLogin__EnableUserAccounts=true` en la terminal del backend y reinicia el proceso en Development con LoginControl apagado. Usa `https://localhost` para entrar desde el mismo equipo. El formulario de pruebas admite el correo de una cuenta activa con un rol no administrador y la contraseña `Temporal-2026`. Para otro usuario, cierra primero la sesión actual o abre una ventana privada. En Gestión → Usuarios el administrador puede crear cuentas, editar perfiles y roles delegables, restablecer el acceso de pruebas y activar o desactivar. Esta función usa las tablas vigentes de usuarios, roles y sesiones.


Si el ingreso devuelve `401 invalid_credentials`, abre Gestión → Usuarios con la cuenta administradora y consulta **Acceso de pruebas** en la ficha. Esta comprobación administrativa distingue una cuenta inactiva, un correo duplicado y un correo inválido. Si el acceso está habilitado, abre `/auth/login` en una sesión separada y usa el correo guardado y `Temporal-2026`, sin punto final. Un rol sin acceso a Gestión puede entrar por Inicio.
