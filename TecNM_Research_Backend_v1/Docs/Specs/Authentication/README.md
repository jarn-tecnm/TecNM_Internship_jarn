# Especificaciones de acceso de Investigación con LoginControl

Fecha: 13 de noviembre de 2026. Versión del paquete: 1.0. Estado: contrato original incorporado al proyecto e implementado localmente; consultar [evidencia y límites](Verification.md).

Destino de estos archivos: `TecNM_Research_Backend_v1/Docs/Specs/Authentication/`. La especificación Vue de la tabla se mantiene en la documentación del frontend. Las specs describen el contrato; el código y la migración se encuentran en el proyecto. La aplicación no migra bases de datos al arrancar.

## Contrato elegido

Se conserva el flujo original del profesor: portal central → ticket → receptor de Investigación → cookie/state → autorización central con navegador → code/state → canje entre backends con API key → sesión local. No se agrega PKCE ni se convierte LoginControl en servidor OIDC para módulos. El OIDC que LoginControl ya utiliza con Google/Microsoft permanece bajo responsabilidad central.

## Índice y orden de lectura

| Archivo | Contenido |
| --- | --- |
| [00-scope-and-decisions.spec.md](00-scope-and-decisions.spec.md) | Alcance, hechos, decisiones propuestas y límites. |
| [01-logincontrol-contract.spec.md](01-logincontrol-contract.spec.md) | Contrato externo exacto y registro del módulo. |
| [02-access-receiver.spec.md](02-access-receiver.spec.md) | Receptor, correlación, concurrencia y errores. |
| [03-local-identity.spec.md](03-local-identity.spec.md) | Vinculación, aprovisionamiento y datos del usuario. |
| [04-local-sessions.spec.md](04-local-sessions.spec.md) | Cookie local, endpoints, vencimiento y logout. |
| [05-permissions-and-audit.spec.md](05-permissions-and-audit.spec.md) | Permisos, protección de APIs y actor de auditoría. |
| [Autenticación del frontend](../../../../TecNM_Research_Frontend_v1/Docs/Specs/00-Autenticacion.md) | Vue 3, estados, navegación y recuperación. |
| [07-persistence.spec.md](07-persistence.spec.md) | Modelo de solicitudes y sesiones; migración DB-first. |
| [08-security-and-operations.spec.md](08-security-and-operations.spec.md) | Configuración, CSRF, despliegue y observabilidad. |
| [09-acceptance-tests.spec.md](09-acceptance-tests.spec.md) | Pruebas funcionales, negativas y concurrentes. |
| [10-implementation-and-agents.spec.md](10-implementation-and-agents.spec.md) | Slices, dependencias, AGENTS.md e integración. |
| [11-central-limitations.spec.md](11-central-limitations.spec.md) | Revocación global y funcionalidades bloqueadas por contrato. |
| [configuration.example.json](configuration.example.json) | Configuración no secreta de referencia. |

Para probar los módulos antes de habilitar LoginControl, consultar [acceso de pruebas en Development](../../AuthenticationSetup.md#acceso-de-pruebas-sin-logincontrol).

## Fuentes y trazabilidad

- LoginControl: commit `9ff993ceb908e532c73ba34957e31053b74d5cf3`.
- Investigación: commit `462139b43a6607c9e66af8b0ce664ea38a168319`.
- [Guía central](https://github.com/RubenTecNM/TecNM_LoginControl/blob/9ff993ceb908e532c73ba34957e31053b74d5cf3/module-integration.md).
- [Servicio central de intercambio](https://github.com/RubenTecNM/TecNM_LoginControl/blob/9ff993ceb908e532c73ba34957e31053b74d5cf3/backend/Modules/ModuleAccess/ModuleExchangeService.cs).
- [Contrato central de módulos](https://github.com/RubenTecNM/TecNM_LoginControl/blob/9ff993ceb908e532c73ba34957e31053b74d5cf3/specs/module-access.spec.md).
- [Usuario local](https://github.com/jarn-tecnm/TecNM_Internship_jarn/blob/462139b43a6607c9e66af8b0ce664ea38a168319/TecNM_Research_Backend_v1/Entities/Users.cs).
- [Mapeos locales](https://github.com/jarn-tecnm/TecNM_Internship_jarn/blob/462139b43a6607c9e66af8b0ce664ea38a168319/TecNM_Research_Backend_v1/Data/AppDbContext.cs).
- El SQL y las entidades del repositorio son la base documental revisada, no evidencia del esquema de una base desplegada. Comprobar drift antes de migrar.

## Qué significa funcionamiento completo en este paquete

Ingreso desde el portal, vinculación de identidad, sesión local revocable, consulta de usuario, autorización local, auditoría, vencimiento, cierre local, recuperación de errores y despliegue verificable. No significa cierre global ni revocación central instantánea: LoginControl no ofrece esos contratos hoy. Véase 11.

Las duraciones, rutas nuevas y política de primer ingreso son decisiones propuestas para Research, no propiedades inferidas del código central. Se fijan para permitir implementar y probar sin inventar decisiones durante la programación; pueden modificarse de forma coherente antes de implementar.

- [Acceso con cuenta y contraseña de Investigación](05-local-password.spec.md)
