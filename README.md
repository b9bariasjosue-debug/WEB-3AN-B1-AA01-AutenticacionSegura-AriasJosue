# AUTOS WEB — Módulo integral de autenticación y seguridad (AA01)

Aplicación ASP.NET Core MVC con SQL Server y ASP.NET Core Identity. Está organizada en tres proyectos: **CapaDatos**, **CapaNegocio** y **CapaVista**. La interfaz utiliza vistas Razor con HTML convencional, CSS propio y JavaScript mínimo para mostrar u ocultar contraseñas.

> Alcance: este proyecto implementa exclusivamente el módulo de identidad solicitado en AA01. No incluye sitio institucional, CRUD de mantenimientos, vehículos, órdenes de trabajo ni módulos ajenos a la actividad. La gestión administrativa se limita a listar usuarios, modificar sus roles y habilitar/deshabilitar sus cuentas.

## 1. Requisitos

- Visual Studio 2026 con SDK .NET 10.
- SQL Server instalado y servicio del motor iniciado.
- SQL Server Management Studio (opcional, para revisar la base de datos).
- HTTPS de desarrollo habilitado (`dotnet dev-certs https --trust`).

Paquetes Entity Framework Core / Identity: versión **10.0.15** en los proyectos correspondientes.

## 2. Arquitectura y responsabilidades

| Proyecto | Responsabilidad |
|---|---|
| `CapaDatos` | Entidad `Usuario`, `ContextoAutenticacion` basado en `IdentityDbContext` y tablas Identity. |
| `CapaNegocio` | Servicios de registro, login, recuperación, perfil, cambio de contraseña, roles, estados y correo. Modelos de entrada/salida. |
| `CapaVista` | Controladores MVC delgados, vistas Razor, CSS, JavaScript, navegación y validaciones visibles. |

Los controladores no acceden directamente al DbContext ni implementan reglas de negocio. La seguridad del acceso administrativo se aplica en servidor con `[Authorize(Roles = "Administrador")]`.

## 3. Abrir la solución

1. Extrae el ZIP.
2. Abre `AUTOSWEB.sln` en Visual Studio 2026.
3. Establece `CapaVista` como proyecto de inicio.
4. Espera a que Visual Studio restaure los paquetes NuGet.
5. Comprueba en `CapaVista/appsettings.json` que la cadena `ConexionSQL` apunte a tu instancia. Para la instancia predeterminada que se conectó en el equipo de desarrollo se usa `Server=localhost`. Para una instancia nombrada, usa por ejemplo `Server=localhost\\NOMBRE_INSTANCIA`.

## 4. Crear la base de datos y las tablas

En SSMS puedes ejecutar `Scripts/PrepararBaseDatos.sql` para crear la base vacía `AUTOSWEB` (si ya existe, el script no la reemplaza).

Luego, en Visual Studio abre **Herramientas > Administrador de paquetes NuGet > Consola del Administrador de paquetes**. Selecciona `CapaDatos` en Proyecto predeterminado y ejecuta estos comandos, en este orden:

```powershell
Add-Migration InicialIdentity -Project CapaDatos -StartupProject CapaVista -OutputDir Migraciones
Update-Database -Project CapaDatos -StartupProject CapaVista
```

El primer comando genera la migración inicial y su snapshot usando EF Core 10.0.15; el segundo crea las tablas. Conserva todos los archivos .cs generados en `CapaDatos/Migraciones` y súbelos a GitHub. La clase `FabricaContextoAutenticacion` permite a EF Core crear el contexto de diseño sin ejecutar el inicializador de administrador antes de que existan las tablas.

Tablas: `Usuarios`, `Roles`, `UsuariosRoles`, `UsuariosReclamaciones`, `RolesReclamaciones`, `UsuariosAccesos` y `UsuariosTokens`.

## 5. Configurar el administrador inicial (sin contraseñas en archivos)

Abre una terminal en la carpeta `CapaVista` o usa la consola de Visual Studio. Los valores se guardan con User Secrets y no se incluyen en el repositorio.

```powershell
dotnet user-secrets set "AdminInicial:Correo" "admin@autosweb.local" --project CapaVista
dotnet user-secrets set "AdminInicial:Contrasena" "CAMBIA_ESTA_CLAVE_FUERTE_2026!" --project CapaVista
```

Sustituye la contraseña por una propia, larga y única. Al iniciar la aplicación, `InicializadorSistema` crea los roles `Cliente` y `Administrador` y crea/asigna el administrador si las credenciales están configuradas. Si no configuras estos secretos, la aplicación inicia sin crear un administrador.

El registro público siempre asigna el rol **Cliente**. Nunca se permite elegir `Administrador` desde el formulario público.

## 6. Configurar Gmail SMTP para recuperación real

El correo de recuperación es obligatorio para demostrar AA01. No basta con mostrar un enlace en pantalla. En la cuenta Gmail remitente, habilita la verificación en dos pasos y genera una **contraseña de aplicación**. No uses la contraseña normal de Gmail.

```powershell
dotnet user-secrets set "Correo:Usuario" "tu-cuenta@gmail.com" --project CapaVista
dotnet user-secrets set "Correo:Clave" "CONTRASENA_DE_APLICACION" --project CapaVista
dotnet user-secrets set "Correo:Servidor" "smtp.gmail.com" --project CapaVista
dotnet user-secrets set "Correo:Puerto" "587" --project CapaVista
```

`appsettings.json` solo contiene servidor, puerto y nombre de remitente; no contiene claves. No publiques User Secrets, contraseñas, tokens ni variables de entorno.

## 7. Ejecutar

1. Comprueba que SQL Server esté en ejecución.
2. Comprueba que la migración haya terminado con éxito.
3. Configura User Secrets del administrador y del correo.
4. Ejecuta con F5 usando el perfil `CapaVista` (HTTPS).
5. La ruta inicial abre el login.

## 8. Funcionalidades incluidas

- Registro con nombre completo, correo único, contraseña y confirmación; validación en servidor; rol Cliente automático.
- Inicio/cierre de sesión con cookie Identity, opción Recordarme y mensajes genéricos ante credenciales incorrectas.
- Bloqueo temporal tras 5 intentos fallidos durante 5 minutos.
- Hash de contraseñas y gestión de tokens mediante ASP.NET Core Identity; no se implementan algoritmos criptográficos propios.
- Recuperación por correo SMTP real, token con vencimiento configurado en 1 hora y uso único mediante el restablecimiento Identity.
- Perfil propio y cambio de contraseña validando la contraseña actual.
- Roles `Cliente` y `Administrador`; autorización de servidor para páginas administrativas.
- Panel administrador con conteos y listado de usuarios; cambio de rol y habilitar/deshabilitar cuenta.
- Protección para no modificar el propio rol/estado ni desactivar o degradar al último administrador activo.
- Revocación de sesión al detectar que una cuenta autenticada fue desactivada.
- Cookies `HttpOnly`, `Secure` y `SameSite=Lax`; formularios POST con antiforgery.
- Botones Mostrar/Ocultar en los campos de contraseña.

## 9. Casos de prueba AA01

| N.º | Prueba | Resultado esperado |
|---:|---|---|
| 1 | Registrar cliente válido | Usuario persistido con rol Cliente. |
| 2 | Correo duplicado / contraseña inválida | Registro rechazado por validación. |
| 3 | Login válido y logout | Accede al área permitida; el logout invalida la cookie. |
| 4 | Repetir contraseña incorrecta | Mensaje genérico y bloqueo temporal por política Identity. |
| 5 | Solicitar recuperación | Llega correo real al buzón con enlace de recuperación. |
| 6 | Token válido | Se cambia la contraseña y permite iniciar sesión con ella. |
| 7 | Token inválido/vencido/reutilizado | El cambio se rechaza. |
| 8 | Cliente intenta URL administrativa | Acceso denegado desde el servidor. |
| 9 | Administrador cambia rol o estado | Cambio aplicado y permisos actualizados. |
| 10 | Cliente intenta asignarse Administrador | No existe acción pública para autoasignación; endpoint admin protegido. |
| 11 | Contraseña actual errónea | No cambia la contraseña. |
| 12 | Actualizar / abrir otra pestaña | Mantiene la sesión en el mismo perfil del navegador. |
| 13 | Ventana incógnito | No hereda la cookie del perfil normal. |
| 14 | Recordarme y logout | Cookie persistente según configuración; logout impide el acceso posterior. |

## 10. Usuarios ficticios de prueba

- Administrador de pruebas: configura un correo ficticio en `AdminInicial:Correo` y una contraseña robusta en `AdminInicial:Contrasena` mediante User Secrets. La cuenta se crea al iniciar el sistema después de aplicar las migraciones.
- Cliente de pruebas: registra desde el formulario un usuario ficticio, por ejemplo `cliente.prueba@autosweb.local`, con una contraseña que tú definas. El sistema le asigna el rol Cliente automáticamente.
- No se incluyen contraseñas de prueba dentro del código ni del repositorio.

## 11. Desarrollo local y despliegue

Los enlaces de recuperación generados con `localhost` solo funcionan desde el mismo equipo donde se ejecuta la aplicación. Para un despliegue real configura un dominio HTTPS público, certificado válido, cadena de conexión de producción y secretos SMTP en variables de entorno o almacén de secretos del servidor. No reutilices contraseñas de desarrollo.

## 12. Organización para GitHub

Crea un repositorio nuevo exclusivo para AA01. Ejemplo de nombre para tercero A nocturno:

`WEB-3AN-B1-AA01-AutenticacionSegura-AriasErik`

No reutilices el repositorio AD01. Incluye los archivos de migración generados por EF Core y nunca publiques User Secrets.

## 13. Alcance del paquete

El ZIP contiene exclusivamente el código y los documentos técnicos de ejecución del módulo AA01. No incluye el PDF separado de registro de uso de IA/prompts, porque se entregará aparte si se solicita. No se agregan CRUD de automóviles, mantenimientos, inventario ni órdenes de trabajo.

## 14. Verificación en Visual Studio

Este paquete se entrega como código fuente. La compilación definitiva y las pruebas de integración deben ejecutarse en el equipo con SDK .NET 10, paquetes NuGet restaurados, SQL Server local, migración aplicada y secretos configurados. Revisa la ventana Lista de errores y la Consola de salida si tu instalación tiene diferencias de versión o instancia SQL.
