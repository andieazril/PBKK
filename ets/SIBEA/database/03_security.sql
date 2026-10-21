/* =====================================================================
   SIBEA - 03_security.sql (opsional, disarankan untuk lab/produksi)
   Membuat login khusus aplikasi dengan hak minimum (least privilege, NFR-03):
   hanya SELECT/INSERT/UPDATE/DELETE pada tabel SIBEA, tanpa hak DDL.

   1. Ganti <GANTI_PASSWORD_KUAT> dengan password yang kuat.
   2. Jalankan skrip ini sebagai sysadmin.
   3. Ubah connection string di appsettings.json menjadi:
      Server=...;Database=SIBEA_DB;User Id=sibea_app;Password=...;TrustServerCertificate=True;Encrypt=True
   ===================================================================== */

USE master;
GO

IF NOT EXISTS (SELECT 1 FROM sys.server_principals WHERE name = N'sibea_app')
    CREATE LOGIN sibea_app WITH PASSWORD = N'<GANTI_PASSWORD_KUAT>', CHECK_POLICY = ON;
GO

USE SIBEA_DB;
GO

IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N'sibea_app')
    CREATE USER sibea_app FOR LOGIN sibea_app;
GO

IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N'sibea_app_role' AND type = 'R')
    CREATE ROLE sibea_app_role;
GO

GRANT SELECT, INSERT, UPDATE         ON dbo.Users               TO sibea_app_role;   -- tanpa DELETE akun
GRANT SELECT, INSERT, UPDATE         ON dbo.ProfilMahasiswa     TO sibea_app_role;
GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.Penyelenggara       TO sibea_app_role;
GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.Beasiswa            TO sibea_app_role;
GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.PersyaratanBeasiswa TO sibea_app_role;
GRANT SELECT, INSERT, DELETE         ON dbo.BeasiswaTersimpan   TO sibea_app_role;
GO

ALTER ROLE sibea_app_role ADD MEMBER sibea_app;
GO

PRINT N'Login sibea_app dengan hak minimum berhasil dibuat.';
