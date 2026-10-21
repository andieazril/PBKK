# SIBEA — Sistem Pencarian dan Rekomendasi Beasiswa

Aplikasi desktop WPF (C#, .NET 8, MVVM) + SQL Server, dibangun sesuai PRD SIBEA.

## Prasyarat

- Windows 10/11
- Visual Studio 2022 (workload **.NET desktop development**) atau .NET 8 SDK
- SQL Server 2019+ / SQL Server Express + SQL Server Management Studio (SSMS)

## Instalasi

1. **Buat database** — buka SSMS, jalankan berurutan:
   1. `database/01_schema.sql` — membuat `SIBEA_DB`, tabel, PK/FK, constraint, indeks.
   2. `database/02_seed.sql` — data contoh (fiktif).
   3. `database/03_security.sql` — *opsional*, login `sibea_app` dengan hak minimum (ganti password-nya dulu).
2. **Atur koneksi** — edit `src/SIBEA.App/appsettings.json`:
   ```json
   "SibeaDb": "Server=localhost\\SQLEXPRESS;Database=SIBEA_DB;Trusted_Connection=True;Encrypt=True;TrustServerCertificate=True"
   ```
   Sesuaikan `Server=` dengan instance Anda (mis. `localhost`, `(localdb)\\MSSQLLocalDB`).
3. **Jalankan** — buka `SIBEA.sln`, set `SIBEA.App` sebagai startup project, tekan F5.
   Atau dari terminal: `dotnet run --project src/SIBEA.App`.
4. **Uji unit** — `dotnet test` (atau Test Explorer di Visual Studio).

### Akun contoh (dari seed)

| Username | Password | Peran | Keterangan |
|---|---|---|---|
| `admin` | `Admin123!` | Admin | Kelola beasiswa & penyelenggara |
| `mahasiswa1` | `Mahasiswa123!` | Mahasiswa | Profil lengkap (contoh PRD §8.2) |
| `mahasiswa2` | `Mahasiswa123!` | Mahasiswa | Belum mengisi profil |
| `nonaktif` | `Mahasiswa123!` | Mahasiswa | Akun nonaktif (uji login ditolak) |

## Struktur

```
SIBEA.sln
database/                  Skrip SQL Server (schema, seed, security)
src/SIBEA.Core/            Logika non-UI (dapat diuji tanpa WPF)
  Models/                  Entitas, enum, data referensi, filter
  Rekomendasi/             RekomendasiEngine (skor rule-based), formatter, opsi
  Validation/              Aturan validasi form (FR-15)
  Security/                Hash password PBKDF2-SHA256
  Data/                    Repository ADO.NET (Microsoft.Data.SqlClient), query berparameter
  Services/                Auth, Profil, Beasiswa, Rekomendasi, Bookmark, Admin, Dashboard + otorisasi peran
src/SIBEA.App/             WPF (View, ViewModel, tema, navigasi)
  Themes/                  Light.xaml, Dark.xaml (token warna), Styles.xaml (komponen)
  ViewModels/  Views/      Satu pasang per halaman PRD §6
  Services/                Navigasi, toast, dialog, tema, logging, penanganan error
tests/SIBEA.Tests/         xUnit: skor & label, tenggat, validasi, hash, otorisasi
```

## Pemetaan ke PRD

| PRD | Implementasi |
|---|---|
| FR-01/02 Login, logout | `AuthenticationService`, `LoginViewModel`, `ShellViewModel.Logout` (sesi dibersihkan) |
| FR-03 Hak akses | Menu per peran + `SessionGuard.RequireRole` di setiap service + cek di `NavigationService` |
| FR-04 Profil | `ProfilService`, `ProfilView` (data hanya milik pemilik, UserId dari sesi) |
| FR-05/06/07 Daftar, cari, filter | `BeasiswaRepository.SearchAsync` (LIKE berparameter, collation CI_AI), filter jenjang/jenis/penyelenggara/tenggat, urut tenggat/nama/skor, paginasi 10 |
| FR-08/09 Rekomendasi + alasan | `RekomendasiEngine` — wajib = gugur; skor = bobot terpenuhi ÷ total bobot × 100; label ≥80 / 60–79 / <60; data kosong = "belum diketahui" |
| FR-10 Detail | `DetailBeasiswaView` — persyaratan dengan ikon ✓ ✗ ? + teks (bukan warna saja) |
| FR-11/12 Bookmark, tenggat | `BookmarkService`; badge ≤ 7 hari; yang lewat tidak direkomendasikan |
| FR-13 Dashboard | `DashboardService` — semua angka dari database/engine |
| FR-14 Kelola beasiswa | `AdminBeasiswaService`, `KelolaBeasiswaView` (tambah/ubah/nonaktifkan/hapus + editor persyaratan, CRUD penyelenggara, konfirmasi hapus) |
| FR-16 Tema | `ThemeService` — disimpan per pengguna di `%LocalAppData%\SIBEA\settings.json` |
| FR-17/18 Notifikasi & error | Toast; `ErrorHandler`; handler global; state error halaman dengan tombol "Coba lagi" |
| NFR-02 async | Semua akses data `async/await` |
| NFR-03 keamanan | Query berparameter, PBKDF2 100.000 iterasi + salt, skrip login least-privilege |
| NFR-07 integritas | PK, FK (cascade/no action), UNIQUE, CHECK, transaksi pada simpan beasiswa/profil |
| NFR-09 logging | `%LocalAppData%\SIBEA\logs\` tanpa password/connection string |

## Format persyaratan (untuk admin)

| Kriteria | Operator | Contoh nilai |
|---|---|---|
| IPK | `>=` | `3.00` |
| Semester | `BETWEEN`, `>=`, `<=` | `3-6`, `3` |
| Jenjang | `IN` | `D3;S1` |
| Bidang | `IN` | `Teknologi;Sains` atau `*` (semua) |
| Penghasilan | `<=` | kode rentang `1`–`5` |
| Prestasi | `ADA`, `CONTAINS` | (kosong), `olimpiade;lomba` |

Bobot bawaan per kriteria dan ambang label dapat diubah di bagian `Rekomendasi` pada `appsettings.json`.