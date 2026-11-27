/*
 AUTOS WEB - Preparación de base de datos para AA01.
 Este script crea únicamente la base vacía. Las tablas de ASP.NET Core Identity
 se crean con la migración InicialIdentity incluida en CapaDatos/Migraciones.
 Es seguro ejecutarlo más de una vez: no elimina ni reemplaza bases existentes.
*/
IF DB_ID(N'AUTOSWEB') IS NULL
BEGIN
    CREATE DATABASE [AUTOSWEB];
END;
GO

PRINT N'Base AUTOSWEB lista. Ahora ejecuta Update-Database desde la Consola del Administrador de Paquetes.';
GO
