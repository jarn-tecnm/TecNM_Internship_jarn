# TecNM Research — backend

Sistema REST de proyectos de investigación. ASP.NET Core .NET 10, EF Core DB-first y PostgreSQL. Frontend Vue 3 separado en TecNM_Research_Frontend_v1.

- Leer Docs/Specs/Authentication/README.md antes de cambiar autenticación.
- Organizar por Features/; agrupar controller, servicio y DTOs cuando sea legible. No agregar Repository, Mediator o interfaces que dupliquen EF sin una necesidad concreta.
- LoginControl autentica con ticket/state/code. Research canjea desde su backend y crea una cookie local revocable. El acceso por contraseña individual y código por correo se define en Docs/Specs/Authentication/05-local-password.spec.md. Los dos accesos están disponibles sin interruptores. LoginControl conserva su contrato HTTPS y la verificación por correo protege ambos medios cuando la cuenta tiene permisos privilegiados.
- Secrets fuera de git y de VITE_*. Cookies HttpOnly/Secure en HTTPS. HTTP se limita al loopback en Development; CSRF en mutaciones; APIs devuelven 401/403 JSON.
- Mantener Entities/AppDbContext generados sin lógica manual. Extensiones de autenticación en Data/AppDbContext.Authentication.cs; las tablas técnicas de seguridad no requieren campos de presentación ni BaseEntity.
- ICurrentActor solo procede de ResearchSession validada. DevelopmentActor no es un bypass.
- Roles y permisos exactos desde la base de datos. El usuario nuevo de LoginControl ingresa sin roles.
- La gestión de catálogos se limita al alta, la edición de código visible, nombre y orden, y la desactivación, con auditoría. No cargar usuarios demo en producción. Cambios SQL aditivos y explícitos, nunca al arrancar.
- Mantener paginación, DTOs y reglas de dominio existentes; autorizar también recursos/descargas.
- Probar con PostgreSQL aislado y proveedor simulado. Registrar evidencia real y límites; build no demuestra login funcional.

Comandos desde raíz: dotnet build TecNM_Research_Backend_v1/TecNM.Research.csproj; dotnet test TecNM_Research_Backend_v1.Tests/TecNM.Research.Tests.csproj.
