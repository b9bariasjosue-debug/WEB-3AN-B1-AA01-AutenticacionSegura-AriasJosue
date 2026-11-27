# Guía breve para explicar AUTOS WEB

## Objetivo
AUTOS WEB implementa el módulo de identidad de un sistema automotriz: registro, inicio y cierre de sesión, recuperación por correo, perfil propio y autorización por roles. No implementa el sitio institucional ni el CRUD de mantenimientos porque están fuera del alcance de AA01.

## Arquitectura de tres capas

### CapaDatos
- `Entidades/Usuario.cs`: extiende `IdentityUser` con nombre completo, estado y fecha de registro.
- `Contexto/ContextoAutenticacion.cs`: es el `DbContext` de ASP.NET Core Identity y define los nombres en español de las tablas.
- `Migraciones`: contiene las migraciones EF Core que se generan desde Visual Studio.

### CapaNegocio
- `UsuarioServicio`: contiene las reglas de registro como Cliente, login, logout, recuperación, restablecimiento y cambio de contraseña; también consulta el perfil y verifica si la cuenta sigue activa.
- `AdministradorServicio`: lista las cuentas, calcula el resumen del panel, cambia roles y habilita/deshabilita usuarios. Impide que se modifique la propia cuenta y que desaparezca el último administrador activo.
- `EmailServicio`: implementa `IEmailServicio` y envía el mensaje real por SMTP. La contraseña de aplicación de Gmail se lee desde User Secrets.
- `InicializadorSistema`: crea los roles base y el administrador inicial configurado por secretos.
- `Modelos`: validan la información que entra y sale de las vistas mediante Data Annotations.

### CapaVista
- `CuentaController`: recibe los formularios de registro, login y recuperación; llama a `UsuarioServicio` y decide a qué vista o sección navegar.
- `PerfilController`: permite consultar solo el perfil propio y cambiar la contraseña actual.
- `AdministradorController`: sus acciones están protegidas con `[Authorize(Roles = "Administrador")]` y delegan la gestión a `AdministradorServicio`.
- `InicioController`: protege el área personal para cualquier usuario autenticado, tanto Cliente como Administrador, según la matriz de permisos AA01.
- `Views`: formularios y páginas HTML/Razor.
- `wwwroot/css/estilos.css`: estilos visuales; `wwwroot/js/autosweb.js`: muestra/oculta campos de contraseña.

## Flujos principales

1. **Registro:** la vista envía el formulario → `CuentaController` valida el modelo → `UsuarioServicio` crea el usuario con Identity → se asigna únicamente el rol Cliente → Identity almacena el hash, nunca la contraseña legible.
2. **Login:** el controlador llama al servicio → Identity verifica el hash y aplica el bloqueo → se emite una cookie protegida → se navega al área según el rol.
3. **Recuperación:** Identity genera un token temporal → se codifica para transportarlo en el enlace → `EmailServicio` lo envía por SMTP real → el formulario de restablecimiento usa `ResetPasswordAsync`, que invalida el token después del uso.
4. **Perfil:** el servicio obtiene el usuario desde la identidad autenticada; nunca recibe un ID de usuario libre desde la vista para consultar el perfil de otra persona.
5. **Administración:** solo un Administrador puede entrar; el servicio cambia rol/estado y evita que se desactive el último administrador activo.
6. **Cuenta desactivada:** el login la rechaza y la validación de cookie vuelve a revisar el estado; si está desactivada, revoca la sesión.

## Decisiones de seguridad
- ASP.NET Core Identity gestiona PBKDF2, sal, iteraciones, normalización de correo, roles y tokens.
- La política de contraseña exige mínimo 8 caracteres, mayúscula, minúscula, número y símbolo.
- Cinco intentos fallidos provocan bloqueo durante cinco minutos.
- Formularios POST incorporan antiforgery.
- Cookies: `HttpOnly`, `Secure`, `SameSite=Lax`.
- Tokens de recuperación: vencimiento de una hora y un solo uso.
- Las claves SMTP y la contraseña del administrador se configuran en User Secrets; nunca se versionan.

## Alcance del administrador
La administración incluida en AA01 es un listado de cuentas, modificación de roles Cliente/Administrador y habilitar/deshabilitar cuentas. No se elimina físicamente una cuenta y no se agrega CRUD de vehículos, mantenimientos ni órdenes de trabajo.
