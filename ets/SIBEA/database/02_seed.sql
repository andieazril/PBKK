/* =====================================================================
   SIBEA - 02_seed.sql : data contoh untuk pengembangan dan pengujian.
   SEMUA DATA BEASISWA DI BAWAH INI FIKTIF (bukan informasi resmi).
   Tanggal dibuat relatif terhadap hari ini agar status tenggat selalu relevan.

   Akun contoh:
     admin      / Admin123!       (Admin)
     mahasiswa1 / Mahasiswa123!   (Mahasiswa, profil lengkap: IPK 3,50, smt 5, Teknik Informatika)
     mahasiswa2 / Mahasiswa123!   (Mahasiswa, belum mengisi profil)
     nonaktif   / Mahasiswa123!   (akun nonaktif, untuk uji login)
   SEGERA GANTI password akun ini sebelum dipakai di luar lingkungan uji.
   ===================================================================== */

USE SIBEA_DB;
GO

SET NOCOUNT ON;

DELETE FROM dbo.BeasiswaTersimpan;
DELETE FROM dbo.PersyaratanBeasiswa;
DELETE FROM dbo.Beasiswa;
DELETE FROM dbo.Penyelenggara;
DELETE FROM dbo.ProfilMahasiswa;
DELETE FROM dbo.Users;
GO

DECLARE @Today DATE = CAST(GETDATE() AS DATE);

/* ---------- Users (hash PBKDF2-SHA256, 100.000 iterasi) ---------- */
DECLARE @HashAdmin NVARCHAR(256) = N'PBKDF2-SHA256$100000$8aJTLlI0XbQIR5y19iAgUQ==$Ka+5Z053GZaWS0KkYMsoLXLfW16LD40csadJpOQEInY=';
DECLARE @HashMhs   NVARCHAR(256) = N'PBKDF2-SHA256$100000$pvA9tFCtZ9JopDNxDCejPA==$AHZMFl5k+rX3dxF7Gqhr7DSnBX51zmJSsOGqpRpTg5A=';

INSERT INTO dbo.Users (Username, PasswordHash, Nama, Role, IsActive) VALUES
 (N'admin',      @HashAdmin, N'Staf Kemahasiswaan', N'Admin',     1),
 (N'mahasiswa1', @HashMhs,   N'Rina Pratiwi',       N'Mahasiswa', 1),
 (N'mahasiswa2', @HashMhs,   N'Budi Santoso',       N'Mahasiswa', 1),
 (N'nonaktif',   @HashMhs,   N'Akun Nonaktif',      N'Mahasiswa', 0);

DECLARE @UidRina INT = (SELECT UserId FROM dbo.Users WHERE Username = N'mahasiswa1');

INSERT INTO dbo.ProfilMahasiswa (UserId, NIM, ProgramStudi, Bidang, Jenjang, Semester, IPK, RentangPenghasilan, Prestasi)
VALUES (@UidRina, N'5025221001', N'Teknik Informatika', N'Teknologi', N'S1', 5, 3.50, 3,
        N'Juara 2 lomba pemrograman nasional, Ketua himpunan mahasiswa');

/* ---------- Penyelenggara ---------- */
INSERT INTO dbo.Penyelenggara (Nama, Kategori) VALUES
 (N'Kementerian Pendidikan (contoh)',  N'Pemerintah'),
 (N'Yayasan Cendekia Nusantara',       N'Yayasan'),
 (N'PT Teknologi Maju Bersama',        N'Swasta'),
 (N'Direktorat Kemahasiswaan Kampus',  N'Kampus'),
 (N'Global Study Foundation',          N'Internasional');

DECLARE @PKem INT = (SELECT PenyelenggaraId FROM dbo.Penyelenggara WHERE Nama = N'Kementerian Pendidikan (contoh)');
DECLARE @PYay INT = (SELECT PenyelenggaraId FROM dbo.Penyelenggara WHERE Nama = N'Yayasan Cendekia Nusantara');
DECLARE @PTek INT = (SELECT PenyelenggaraId FROM dbo.Penyelenggara WHERE Nama = N'PT Teknologi Maju Bersama');
DECLARE @PKam INT = (SELECT PenyelenggaraId FROM dbo.Penyelenggara WHERE Nama = N'Direktorat Kemahasiswaan Kampus');
DECLARE @PGlo INT = (SELECT PenyelenggaraId FROM dbo.Penyelenggara WHERE Nama = N'Global Study Foundation');

/* ---------- Beasiswa ---------- */
INSERT INTO dbo.Beasiswa (Nama, PenyelenggaraId, Jenjang, Jenis, Deskripsi, Benefit, TanggalBuka, TanggalTutup, TautanResmi, IsActive) VALUES
 (N'Beasiswa Talenta Digital', @PTek, N'S1', N'Penuh',
  N'Program untuk mahasiswa bidang teknologi yang berminat pada pengembangan perangkat lunak.',
  N'Biaya kuliah penuh, uang saku Rp2.000.000/bulan, kesempatan magang.',
  DATEADD(DAY, -20, @Today), DATEADD(DAY, 25, @Today), N'https://example.org/talenta-digital', 1),

 (N'Beasiswa Prestasi Nusantara', @PYay, N'D3;D4;S1', N'Parsial',
  N'Beasiswa bagi mahasiswa berprestasi akademik dan non-akademik dari seluruh bidang studi.',
  N'Bantuan biaya pendidikan Rp6.000.000 per semester.',
  DATEADD(DAY, -10, @Today), DATEADD(DAY, 5, @Today), N'https://example.org/prestasi-nusantara', 1),

 (N'Bantuan Pendidikan Afirmasi', @PKem, N'D3;D4;S1', N'Penuh',
  N'Bantuan bagi mahasiswa dari keluarga dengan kemampuan ekonomi terbatas.',
  N'Pembebasan biaya kuliah dan bantuan biaya hidup.',
  DATEADD(DAY, -30, @Today), DATEADD(DAY, 40, @Today), N'https://example.org/afirmasi', 1),

 (N'Beasiswa Riset Pascasarjana', @PGlo, N'S2', N'Penuh',
  N'Pendanaan studi magister untuk riset di bidang sains dan teknologi.',
  N'Biaya kuliah, tunjangan riset, dan biaya konferensi.',
  DATEADD(DAY, -5, @Today), DATEADD(DAY, 60, @Today), N'https://example.org/riset-pascasarjana', 1),

 (N'Beasiswa Kepemimpinan Kampus', @PKam, N'S1', N'Parsial',
  N'Untuk mahasiswa aktif organisasi yang menunjukkan jiwa kepemimpinan.',
  N'Potongan UKT 50% selama 2 semester dan pelatihan kepemimpinan.',
  DATEADD(DAY, -15, @Today), DATEADD(DAY, 12, @Today), N'https://example.org/kepemimpinan', 1),

 (N'Beasiswa Tenaga Kesehatan Masa Depan', @PYay, N'D3;S1', N'Parsial',
  N'Khusus mahasiswa bidang kesehatan.',
  N'Bantuan Rp4.000.000 per semester.',
  DATEADD(DAY, -25, @Today), DATEADD(DAY, 30, @Today), N'https://example.org/kesehatan', 1),

 (N'Beasiswa Semester Awal', @PKam, N'D3;D4;S1', N'Parsial',
  N'Untuk mahasiswa tahun pertama.',
  N'Bantuan biaya buku dan perlengkapan.',
  DATEADD(DAY, -40, @Today), DATEADD(DAY, -3, @Today), N'https://example.org/semester-awal', 1),   -- tenggat sudah lewat

 (N'Beasiswa Inovasi Teknologi (arsip)', @PTek, N'S1', N'Penuh',
  N'Program lama yang sudah tidak dibuka.',
  N'Biaya kuliah penuh.',
  NULL, DATEADD(DAY, 90, @Today), N'https://example.org/inovasi-arsip', 0);                         -- nonaktif

DECLARE @BTal INT = (SELECT BeasiswaId FROM dbo.Beasiswa WHERE Nama = N'Beasiswa Talenta Digital');
DECLARE @BPre INT = (SELECT BeasiswaId FROM dbo.Beasiswa WHERE Nama = N'Beasiswa Prestasi Nusantara');
DECLARE @BAfi INT = (SELECT BeasiswaId FROM dbo.Beasiswa WHERE Nama = N'Bantuan Pendidikan Afirmasi');
DECLARE @BRis INT = (SELECT BeasiswaId FROM dbo.Beasiswa WHERE Nama = N'Beasiswa Riset Pascasarjana');
DECLARE @BKep INT = (SELECT BeasiswaId FROM dbo.Beasiswa WHERE Nama = N'Beasiswa Kepemimpinan Kampus');
DECLARE @BKes INT = (SELECT BeasiswaId FROM dbo.Beasiswa WHERE Nama = N'Beasiswa Tenaga Kesehatan Masa Depan');
DECLARE @BSem INT = (SELECT BeasiswaId FROM dbo.Beasiswa WHERE Nama = N'Beasiswa Semester Awal');
DECLARE @BIno INT = (SELECT BeasiswaId FROM dbo.Beasiswa WHERE Nama = N'Beasiswa Inovasi Teknologi (arsip)');

/* ---------- Persyaratan ----------
   Kriteria : IPK | SEMESTER | JENJANG | BIDANG | PENGHASILAN | PRESTASI
   Operator : >= | <= | BETWEEN | IN | CONTAINS | ADA
   Nilai    : angka memakai titik (3.00); daftar dipisah ';'
   ------------------------------------------------------------------ */
INSERT INTO dbo.PersyaratanBeasiswa (BeasiswaId, Kriteria, Operator, Nilai, IsWajib, Bobot) VALUES
 -- Contoh PRD §8.2 "Beasiswa X": IPK >= 3,0; semester 3–6; bidang Teknologi
 (@BTal, N'IPK',         N'>=',       N'3.00',              1, 40),
 (@BTal, N'SEMESTER',    N'BETWEEN',  N'3-6',               1, 30),
 (@BTal, N'BIDANG',      N'IN',       N'Teknologi',         1, 30),

 (@BPre, N'IPK',         N'>=',       N'3.25',              1, 40),
 (@BPre, N'JENJANG',     N'IN',       N'D3;D4;S1',          1, 20),
 (@BPre, N'PRESTASI',    N'CONTAINS', N'olimpiade;medali', 0, 40),

 (@BAfi, N'IPK',         N'>=',       N'2.75',              1, 20),
 (@BAfi, N'PENGHASILAN', N'<=',       N'2',                 1, 50),
 (@BAfi, N'SEMESTER',    N'<=',       N'8',                 0, 30),

 (@BRis, N'JENJANG',     N'IN',       N'S2',                1, 30),
 (@BRis, N'IPK',         N'>=',       N'3.30',              1, 40),
 (@BRis, N'BIDANG',      N'IN',       N'Sains;Teknologi',   0, 30),

 (@BKep, N'IPK',         N'>=',       N'3.00',              1, 30),
 (@BKep, N'SEMESTER',    N'BETWEEN',  N'3-6',               0, 20),
 (@BKep, N'PRESTASI',    N'CONTAINS', N'ketua;organisasi;himpunan;BEM', 0, 30),
 (@BKep, N'PENGHASILAN', N'<=',       N'2',                 0, 20),

 (@BKes, N'BIDANG',      N'IN',       N'Kesehatan',         1, 50),
 (@BKes, N'IPK',         N'>=',       N'3.00',              1, 50),

 (@BSem, N'SEMESTER',    N'BETWEEN',  N'1-2',               1, 60),
 (@BSem, N'IPK',         N'>=',       N'2.50',              0, 40),

 (@BIno, N'IPK',         N'>=',       N'3.50',              1, 100);

/* ---------- Bookmark contoh ---------- */
INSERT INTO dbo.BeasiswaTersimpan (UserId, BeasiswaId) VALUES (@UidRina, @BTal), (@UidRina, @BPre);

PRINT N'Data contoh SIBEA berhasil dimasukkan.';
GO
