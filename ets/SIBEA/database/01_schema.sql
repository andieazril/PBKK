/* =====================================================================
   SIBEA - Sistem Pencarian dan Rekomendasi Beasiswa
   01_schema.sql : membuat database SIBEA_DB beserta tabel dan constraint
   Jalankan di SQL Server Management Studio / sqlcmd sebagai sysadmin.
   PERINGATAN: skrip ini MENGHAPUS tabel SIBEA yang sudah ada.
   ===================================================================== */

IF DB_ID(N'SIBEA_DB') IS NULL
    CREATE DATABASE SIBEA_DB;
GO

USE SIBEA_DB;
GO

/* ---------- Hapus tabel lama (urutan sesuai foreign key) ---------- */
IF OBJECT_ID(N'dbo.BeasiswaTersimpan', N'U') IS NOT NULL DROP TABLE dbo.BeasiswaTersimpan;
IF OBJECT_ID(N'dbo.PersyaratanBeasiswa', N'U') IS NOT NULL DROP TABLE dbo.PersyaratanBeasiswa;
IF OBJECT_ID(N'dbo.Beasiswa', N'U') IS NOT NULL DROP TABLE dbo.Beasiswa;
IF OBJECT_ID(N'dbo.Penyelenggara', N'U') IS NOT NULL DROP TABLE dbo.Penyelenggara;
IF OBJECT_ID(N'dbo.ProfilMahasiswa', N'U') IS NOT NULL DROP TABLE dbo.ProfilMahasiswa;
IF OBJECT_ID(N'dbo.Users', N'U') IS NOT NULL DROP TABLE dbo.Users;
GO

/* ---------- Users ---------- */
CREATE TABLE dbo.Users
(
    UserId        INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
    Username      NVARCHAR(50)  NOT NULL CONSTRAINT UQ_Users_Username UNIQUE,
    PasswordHash  NVARCHAR(256) NOT NULL,                       -- PBKDF2, bukan teks biasa
    Nama          NVARCHAR(100) NOT NULL,
    Role          NVARCHAR(20)  NOT NULL CONSTRAINT CK_Users_Role CHECK (Role IN (N'Mahasiswa', N'Admin')),
    IsActive      BIT           NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT (1),
    CreatedAt     DATETIME2(0)  NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT (SYSDATETIME()),
    CONSTRAINT CK_Users_Username_Len CHECK (LEN(Username) >= 3)
);
GO

/* ---------- ProfilMahasiswa (1-1 dengan Users) ---------- */
CREATE TABLE dbo.ProfilMahasiswa
(
    ProfilId            INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ProfilMahasiswa PRIMARY KEY,
    UserId              INT           NOT NULL,
    NIM                 NVARCHAR(20)  NOT NULL,
    ProgramStudi        NVARCHAR(100) NOT NULL,
    Bidang              NVARCHAR(50)  NULL,                     -- rumpun bidang studi, NULL = belum diketahui
    Jenjang             NVARCHAR(5)   NOT NULL,
    Semester            TINYINT       NOT NULL,
    IPK                 DECIMAL(3,2)  NOT NULL,
    RentangPenghasilan  TINYINT       NULL,                     -- kode 1-5, hanya rentang (bukan angka pasti)
    Prestasi            NVARCHAR(500) NULL,
    UpdatedAt           DATETIME2(0)  NOT NULL CONSTRAINT DF_Profil_UpdatedAt DEFAULT (SYSDATETIME()),
    CONSTRAINT UQ_Profil_UserId UNIQUE (UserId),
    CONSTRAINT UQ_Profil_NIM UNIQUE (NIM),
    CONSTRAINT FK_Profil_Users FOREIGN KEY (UserId) REFERENCES dbo.Users (UserId) ON DELETE CASCADE,
    CONSTRAINT CK_Profil_Jenjang CHECK (Jenjang IN (N'D3', N'D4', N'S1', N'S2')),
    CONSTRAINT CK_Profil_Semester CHECK (Semester BETWEEN 1 AND 14),
    CONSTRAINT CK_Profil_IPK CHECK (IPK BETWEEN 0.00 AND 4.00),
    CONSTRAINT CK_Profil_Penghasilan CHECK (RentangPenghasilan IS NULL OR RentangPenghasilan BETWEEN 1 AND 5)
);
GO

/* ---------- Penyelenggara ---------- */
CREATE TABLE dbo.Penyelenggara
(
    PenyelenggaraId  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Penyelenggara PRIMARY KEY,
    Nama             NVARCHAR(150) NOT NULL CONSTRAINT UQ_Penyelenggara_Nama UNIQUE,
    Kategori         NVARCHAR(30)  NOT NULL,
    CONSTRAINT CK_Penyelenggara_Kategori CHECK (Kategori IN (N'Pemerintah', N'Swasta', N'Kampus', N'Yayasan', N'Internasional'))
);
GO

/* ---------- Beasiswa ---------- */
CREATE TABLE dbo.Beasiswa
(
    BeasiswaId       INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Beasiswa PRIMARY KEY,
    Nama             NVARCHAR(200)  NOT NULL,
    PenyelenggaraId  INT            NOT NULL,
    Jenjang          NVARCHAR(20)   NOT NULL,                   -- daftar dipisah ';' mis. D3;S1
    Jenis            NVARCHAR(10)   NOT NULL,
    Deskripsi        NVARCHAR(2000) NULL,
    Benefit          NVARCHAR(1000) NOT NULL,
    TanggalBuka      DATE           NULL,
    TanggalTutup     DATE           NOT NULL,
    TautanResmi      NVARCHAR(500)  NOT NULL,
    IsActive         BIT            NOT NULL CONSTRAINT DF_Beasiswa_IsActive DEFAULT (1),
    CreatedAt        DATETIME2(0)   NOT NULL CONSTRAINT DF_Beasiswa_CreatedAt DEFAULT (SYSDATETIME()),
    UpdatedAt        DATETIME2(0)   NOT NULL CONSTRAINT DF_Beasiswa_UpdatedAt DEFAULT (SYSDATETIME()),
    CONSTRAINT FK_Beasiswa_Penyelenggara FOREIGN KEY (PenyelenggaraId)
        REFERENCES dbo.Penyelenggara (PenyelenggaraId),             -- NO ACTION: penyelenggara tak bisa dihapus bila masih dipakai
    CONSTRAINT UQ_Beasiswa_Nama_Penyelenggara UNIQUE (Nama, PenyelenggaraId),
    CONSTRAINT CK_Beasiswa_Jenis CHECK (Jenis IN (N'Penuh', N'Parsial')),
    CONSTRAINT CK_Beasiswa_Tanggal CHECK (TanggalBuka IS NULL OR TanggalBuka <= TanggalTutup),
    CONSTRAINT CK_Beasiswa_Tautan CHECK (TautanResmi LIKE N'http://%' OR TautanResmi LIKE N'https://%')
);
GO

CREATE INDEX IX_Beasiswa_Active_Tutup ON dbo.Beasiswa (IsActive, TanggalTutup) INCLUDE (Nama, PenyelenggaraId);
CREATE INDEX IX_Beasiswa_Penyelenggara ON dbo.Beasiswa (PenyelenggaraId);
GO

/* ---------- PersyaratanBeasiswa ---------- */
CREATE TABLE dbo.PersyaratanBeasiswa
(
    PersyaratanId  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PersyaratanBeasiswa PRIMARY KEY,
    BeasiswaId     INT           NOT NULL,
    Kriteria       NVARCHAR(20)  NOT NULL,
    Operator       NVARCHAR(10)  NOT NULL,
    Nilai          NVARCHAR(200) NOT NULL CONSTRAINT DF_Persyaratan_Nilai DEFAULT (N''),
    IsWajib        BIT           NOT NULL CONSTRAINT DF_Persyaratan_IsWajib DEFAULT (0),
    Bobot          TINYINT       NOT NULL,
    CONSTRAINT FK_Persyaratan_Beasiswa FOREIGN KEY (BeasiswaId) REFERENCES dbo.Beasiswa (BeasiswaId) ON DELETE CASCADE,
    CONSTRAINT UQ_Persyaratan_Beasiswa_Kriteria UNIQUE (BeasiswaId, Kriteria),
    CONSTRAINT CK_Persyaratan_Kriteria CHECK (Kriteria IN (N'IPK', N'SEMESTER', N'JENJANG', N'BIDANG', N'PENGHASILAN', N'PRESTASI')),
    CONSTRAINT CK_Persyaratan_Operator CHECK (Operator IN (N'>=', N'<=', N'BETWEEN', N'IN', N'CONTAINS', N'ADA')),
    CONSTRAINT CK_Persyaratan_Bobot CHECK (Bobot BETWEEN 1 AND 100)
);
GO

/* ---------- BeasiswaTersimpan (bookmark, many-to-many) ---------- */
CREATE TABLE dbo.BeasiswaTersimpan
(
    UserId         INT          NOT NULL,
    BeasiswaId     INT          NOT NULL,
    TanggalSimpan  DATETIME2(0) NOT NULL CONSTRAINT DF_Tersimpan_Tanggal DEFAULT (SYSDATETIME()),
    CONSTRAINT PK_BeasiswaTersimpan PRIMARY KEY (UserId, BeasiswaId),
    CONSTRAINT FK_Tersimpan_Users FOREIGN KEY (UserId) REFERENCES dbo.Users (UserId) ON DELETE CASCADE,
    CONSTRAINT FK_Tersimpan_Beasiswa FOREIGN KEY (BeasiswaId) REFERENCES dbo.Beasiswa (BeasiswaId) ON DELETE CASCADE
);
GO

CREATE INDEX IX_Tersimpan_Beasiswa ON dbo.BeasiswaTersimpan (BeasiswaId);
GO

PRINT N'Schema SIBEA_DB berhasil dibuat.';
