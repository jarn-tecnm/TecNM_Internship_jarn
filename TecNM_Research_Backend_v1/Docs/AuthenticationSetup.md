# Configuración y operación del acceso de Investigación

Para el acceso con contraseña individual en Development y producción, usa [Acceso local de Research](../README.md#acceso-local-de-research). Esta guía documenta LoginControl y el acceso histórico de pruebas.

La implementación conserva el flujo original: ticket → cookie/state → authorize central en navegador → code/state → exchange entre backends → sesión Research. Las sesiones de pruebas en Development se describen a continuación. El acceso institucional sigue el contrato de LoginControl.

## Estado inicial

El acceso local y el acceso general están disponibles sin interruptores. Inicio general requiere los datos de conexión y el origen HTTPS registrado. Las APIs privadas requieren una sesión. Se retiraron credenciales/JWT heredados de appsettings.json y dependencias no utilizadas. Configurar conexión propia y persistencia de claves antes de ejecutar. No hay migración ni seed automáticos al arrancar.

## Base de datos existente

Aplicar SOLO `Docs/DataBase/Migrations/20261113_research_logincontrol_tables.sql`, con el propietario autorizado del esquema access. No repetir si ya se crearon las tres tablas; comparar su estructura. Si se crearon con otra cuenta, revisar y aplicar el script opcional de permisos `20261113_research_logincontrol_grants.sql` al rol real de conexión, sin cambiar propietarios. El script es aditivo y valida precondiciones. No ejecutarlo a través de un endpoint público.

`install_tecnm_research_db.sql` es un instalador de desarrollo DESTRUCTIVO preexistente: recrea la base y contiene datos demo. Solo para una base nueva/descartable; ahora incluye las tres tablas antes de RESET ROLE para preservar propietario. Nunca utilizar ese instalador para actualizar una base existente.

El esquema de Research usa is_active en tablas y vistas. El instalador y el mapeo de EF Core en AppDbContext.Authentication.cs usan ese nombre. Si una base creada con un instalador anterior aún tiene isactive, comprueba su esquema antes de actualizarla y conserva sus datos.

## Acceso local en Development

Inicia el backend con `dotnet run --launch-profile ResearchHttp` y el frontend con `npm run dev`. Abre `http://localhost:5085/auth/login`. El perfil usa HTTP de loopback y admite cuentas individuales con credenciales guardadas en Research. El acceso general aparece en el formulario y requiere el portal y el origen HTTPS registrado para completar el flujo.

Si SMTP falla o aún carece de configuración, Development guarda el cuerpo del mensaje en el directorio de datos local del usuario. En Windows, busca `%LOCALAPPDATA%\TecNM\Research\correos-desarrollo`. Usa el código más reciente dentro de su vigencia. El archivo puede incluir un código o un enlace de contraseña. Producción responde con error si falla el envío.

Consulta [Acceso local de Research](../README.md#acceso-local-de-research) para configurar SMTP y dar de alta al primer administrador.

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

El servidor exige HTTPS fuera de Development local. X-Forwarded-* se ignora cuando no hay proxies configurados; no confiar en todos los emisores por listas vacías. La API devuelve 401/403 JSON, no HTML del portal.

## Transporte por entorno

Desarrollo usa HTTP en loopback. El navegador abre el frontend en `http://localhost:5085` y Vite reenvía la API a `http://127.0.0.1:5186`. Para verificar el intercambio institucional con el portal real, registra un origen HTTPS de un ambiente institucional de integración.

## Primer ingreso y administración inicial

Un usuario central autorizado se crea localmente activo y sin roles; ve «Pendiente de permisos». No se crea Researchers/Students ni se asigna administrator/viewer automáticamente. Para habilitar trabajo, vincular/asignar un rol existente mediante el procedimiento administrativo autorizado del proyecto. Gestión incluye usuarios con roles delegables y catálogos.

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
