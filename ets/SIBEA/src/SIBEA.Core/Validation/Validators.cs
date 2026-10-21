using System.Globalization;
using System.Text.RegularExpressions;
using SIBEA.Core.Models;
using SIBEA.Core.Rekomendasi;

namespace SIBEA.Core.Validation;

/// <summary>Aturan validasi form (FR-15). Kunci error = nama properti di ViewModel.</summary>
public static partial class Validators
{
    [GeneratedRegex(@"^[A-Za-z0-9._]{3,50}$")]
    private static partial Regex UsernameRegex();

    [GeneratedRegex(@"^[A-Za-z0-9]{5,20}$")]
    private static partial Regex NimRegex();

    // ---------- Akun ----------

    public static string? ValidasiUsername(string? username)
    {
        if (string.IsNullOrWhiteSpace(username)) return "Username wajib diisi.";
        if (!UsernameRegex().IsMatch(username.Trim()))
            return "Username 3–50 karakter: huruf, angka, titik, atau garis bawah.";
        return null;
    }

    public static string? ValidasiPasswordBaru(string? password)
    {
        if (string.IsNullOrEmpty(password)) return "Password wajib diisi.";
        if (password.Length < 8) return "Password minimal 8 karakter.";
        if (password.Length > 128) return "Password maksimal 128 karakter.";
        if (!password.Any(char.IsLetter) || !password.Any(char.IsDigit))
            return "Password harus mengandung huruf dan angka.";
        return null;
    }

    public static IReadOnlyDictionary<string, string> ValidasiRegistrasi(RegistrasiInput input)
    {
        var e = new Dictionary<string, string>();
        if (string.IsNullOrWhiteSpace(input.Nama)) e["Nama"] = "Nama wajib diisi.";
        else if (input.Nama.Trim().Length > 100) e["Nama"] = "Nama maksimal 100 karakter.";

        if (ValidasiUsername(input.Username) is { } u) e["Username"] = u;
        if (ValidasiPasswordBaru(input.Password) is { } p) e["Password"] = p;
        if (input.Password != input.KonfirmasiPassword) e["KonfirmasiPassword"] = "Konfirmasi password tidak sama.";
        return e;
    }

    // ---------- Profil ----------

    public static HasilValidasi<ProfilMahasiswa> ValidasiProfil(ProfilInput input)
    {
        var e = new Dictionary<string, string>();
        var profil = new ProfilMahasiswa();

        var nim = input.Nim?.Trim();
        if (string.IsNullOrEmpty(nim)) e["Nim"] = "NIM wajib diisi.";
        else if (!NimRegex().IsMatch(nim)) e["Nim"] = "NIM 5–20 karakter berupa huruf/angka.";
        else profil.NIM = nim;

        var prodi = input.ProgramStudi?.Trim();
        if (string.IsNullOrEmpty(prodi)) e["ProgramStudi"] = "Program studi wajib diisi.";
        else if (prodi.Length > 100) e["ProgramStudi"] = "Program studi maksimal 100 karakter.";
        else profil.ProgramStudi = prodi;

        if (!string.IsNullOrWhiteSpace(input.Bidang))
        {
            if (!ReferensiData.Bidang.Contains(input.Bidang)) e["Bidang"] = "Pilih bidang dari daftar.";
            else profil.Bidang = input.Bidang;
        }

        if (string.IsNullOrWhiteSpace(input.Jenjang)) e["Jenjang"] = "Jenjang wajib dipilih.";
        else if (!ReferensiData.Jenjang.Contains(input.Jenjang)) e["Jenjang"] = "Jenjang tidak dikenal.";
        else profil.Jenjang = input.Jenjang;

        if (string.IsNullOrWhiteSpace(input.Semester)) e["Semester"] = "Semester wajib diisi.";
        else if (!int.TryParse(input.Semester.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int sem) || sem < 1 || sem > 14)
            e["Semester"] = "Semester harus bilangan bulat positif (1–14).";
        else profil.Semester = sem;

        if (string.IsNullOrWhiteSpace(input.Ipk)) e["Ipk"] = "IPK wajib diisi.";
        else if (!TryParseIpk(input.Ipk, out decimal ipk)) e["Ipk"] = "IPK harus angka 0,00–4,00 dengan maksimal 2 desimal.";
        else profil.IPK = ipk;

        if (input.RentangPenghasilan is int r)
        {
            if (!ReferensiData.RentangPenghasilan.ContainsKey(r)) e["RentangPenghasilan"] = "Rentang penghasilan tidak dikenal.";
            else profil.RentangPenghasilan = r;
        }

        var prestasi = input.Prestasi?.Trim();
        if (!string.IsNullOrEmpty(prestasi))
        {
            if (prestasi.Length > 500) e["Prestasi"] = "Prestasi/organisasi maksimal 500 karakter.";
            else profil.Prestasi = prestasi;
        }

        return new HasilValidasi<ProfilMahasiswa>(e, profil);
    }

    /// <summary>Menerima "3,5", "3.50", dst. Rentang 0–4, maksimal 2 desimal.</summary>
    public static bool TryParseIpk(string? text, out decimal ipk)
    {
        ipk = 0;
        var norm = (text ?? string.Empty).Trim().Replace(',', '.');
        if (!decimal.TryParse(norm, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var d)) return false;
        if (d < 0m || d > 4m) return false;
        if (decimal.Round(d, 2) != d) return false;
        ipk = d;
        return true;
    }

    // ---------- Penyelenggara ----------

    public static HasilValidasi<Penyelenggara> ValidasiPenyelenggara(PenyelenggaraInput input)
    {
        var e = new Dictionary<string, string>();
        var nama = input.Nama?.Trim();
        if (string.IsNullOrEmpty(nama)) e["PenyelenggaraNama"] = "Nama penyelenggara wajib diisi.";
        else if (nama.Length > 150) e["PenyelenggaraNama"] = "Nama penyelenggara maksimal 150 karakter.";

        if (string.IsNullOrWhiteSpace(input.Kategori) || !ReferensiData.KategoriPenyelenggara.Contains(input.Kategori))
            e["PenyelenggaraKategori"] = "Pilih kategori penyelenggara.";

        return new HasilValidasi<Penyelenggara>(e, new Penyelenggara
        {
            PenyelenggaraId = input.PenyelenggaraId,
            Nama = nama ?? string.Empty,
            Kategori = input.Kategori ?? string.Empty
        });
    }

    // ---------- Beasiswa ----------

    public static HasilValidasi<Beasiswa> ValidasiBeasiswa(BeasiswaInput input)
    {
        var e = new Dictionary<string, string>();

        var nama = input.Nama?.Trim();
        if (string.IsNullOrEmpty(nama)) e["Nama"] = "Nama beasiswa wajib diisi.";
        else if (nama.Length > 200) e["Nama"] = "Nama beasiswa maksimal 200 karakter.";

        if (input.PenyelenggaraId is null or <= 0) e["PenyelenggaraId"] = "Penyelenggara wajib dipilih.";

        var jenjang = input.Jenjang.Where(j => ReferensiData.Jenjang.Contains(j)).Distinct().ToList();
        if (jenjang.Count == 0) e["Jenjang"] = "Pilih minimal satu jenjang.";

        if (string.IsNullOrWhiteSpace(input.Jenis) || !ReferensiData.JenisBeasiswa.Contains(input.Jenis))
            e["Jenis"] = "Pilih jenis beasiswa (Penuh/Parsial).";

        var benefit = input.Benefit?.Trim();
        if (string.IsNullOrEmpty(benefit)) e["Benefit"] = "Benefit wajib diisi.";
        else if (benefit.Length > 1000) e["Benefit"] = "Benefit maksimal 1000 karakter.";

        var deskripsi = input.Deskripsi?.Trim();
        if (deskripsi is { Length: > 2000 }) e["Deskripsi"] = "Deskripsi maksimal 2000 karakter.";

        if (input.TanggalTutup is null) e["TanggalTutup"] = "Tanggal tutup (tenggat) wajib diisi.";
        if (input.TanggalBuka is { } buka && input.TanggalTutup is { } tutup && buka.Date > tutup.Date)
            e["TanggalBuka"] = "Tanggal buka tidak boleh setelah tanggal tutup.";

        var url = input.TautanResmi?.Trim();
        if (string.IsNullOrEmpty(url)) e["TautanResmi"] = "Tautan resmi wajib diisi.";
        else if (url.Length > 500 || !Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
                 (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            e["TautanResmi"] = "Tautan harus URL lengkap diawali http:// atau https://.";

        var persyaratan = new List<PersyaratanBeasiswa>();
        var pesanSyarat = new List<string>();
        var sudahAda = new HashSet<Kriteria>();
        for (int i = 0; i < input.Persyaratan.Count; i++)
        {
            var (hasil, pesan) = ValidasiPersyaratan(input.Persyaratan[i]);
            if (pesan is not null) { pesanSyarat.Add($"Persyaratan #{i + 1}: {pesan}"); continue; }
            if (!sudahAda.Add(hasil!.Kriteria))
            {
                pesanSyarat.Add($"Persyaratan #{i + 1}: kriteria {ReferensiData.NamaKriteria(hasil.Kriteria)} sudah dipakai.");
                continue;
            }
            persyaratan.Add(hasil);
        }
        if (pesanSyarat.Count > 0) e["Persyaratan"] = string.Join(Environment.NewLine, pesanSyarat);

        var b = new Beasiswa
        {
            BeasiswaId = input.BeasiswaId,
            Nama = nama ?? string.Empty,
            PenyelenggaraId = input.PenyelenggaraId ?? 0,
            Jenjang = string.Join(ReferensiData.PemisahDaftar, ReferensiData.Jenjang.Where(jenjang.Contains)),
            Jenis = input.Jenis ?? string.Empty,
            Deskripsi = string.IsNullOrEmpty(deskripsi) ? null : deskripsi,
            Benefit = benefit ?? string.Empty,
            TanggalBuka = input.TanggalBuka?.Date,
            TanggalTutup = input.TanggalTutup?.Date ?? default,
            TautanResmi = url ?? string.Empty,
            IsActive = input.IsActive,
            Persyaratan = persyaratan
        };
        return new HasilValidasi<Beasiswa>(e, b);
    }

    /// <summary>Validasi satu baris persyaratan; mengembalikan pesan error atau persyaratan bersih.</summary>
    public static (PersyaratanBeasiswa? Hasil, string? Pesan) ValidasiPersyaratan(PersyaratanInput input)
    {
        if (input.Kriteria is not Kriteria k) return (null, "kriteria wajib dipilih.");

        var op = input.Operator?.Trim().ToUpperInvariant() ?? string.Empty;
        if (!OperatorPersyaratan.UntukKriteria(k).Contains(op))
            return (null, $"operator '{input.Operator}' tidak berlaku untuk {ReferensiData.NamaKriteria(k)}.");

        if (!int.TryParse(input.Bobot?.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int bobot) || bobot < 1 || bobot > 100)
            return (null, "bobot harus bilangan bulat 1–100.");

        var nilai = input.Nilai?.Trim() ?? string.Empty;
        string? pesan = null;
        string nilaiBersih = nilai;

        switch (k)
        {
            case Kriteria.IPK:
                if (!TryParseIpk(nilai, out var ipk)) pesan = "nilai IPK harus 0–4.";
                else nilaiBersih = ipk.ToString("0.00", CultureInfo.InvariantCulture);
                break;
            case Kriteria.Semester when op == OperatorPersyaratan.Between:
                try
                {
                    var (min, max) = RekomendasiEngine.ParseRentang(nilai);
                    if (min < 1 || max > 14) pesan = "rentang semester harus di antara 1–14.";
                    else nilaiBersih = $"{min}-{max}";
                }
                catch (FormatException) { pesan = "rentang semester harus berformat min-max, mis. 3-6."; }
                break;
            case Kriteria.Semester:
                if (!int.TryParse(nilai, out var sem) || sem < 1 || sem > 14) pesan = "semester harus 1–14.";
                break;
            case Kriteria.Jenjang:
            {
                var list = ReferensiData.PecahDaftar(nilai);
                if (list.Count == 0 || list.Any(j => !ReferensiData.Jenjang.Contains(j, StringComparer.OrdinalIgnoreCase)))
                    pesan = $"jenjang harus dari: {string.Join(", ", ReferensiData.Jenjang)}.";
                else nilaiBersih = string.Join(ReferensiData.PemisahDaftar, list.Select(j => j.ToUpperInvariant()));
                break;
            }
            case Kriteria.Bidang:
            {
                var list = ReferensiData.PecahDaftar(nilai);
                if (list.Count == 0) pesan = "isi minimal satu bidang atau * untuk semua.";
                else nilaiBersih = string.Join(ReferensiData.PemisahDaftar, list);
                break;
            }
            case Kriteria.Penghasilan:
                if (!int.TryParse(nilai, out var kode) || !ReferensiData.RentangPenghasilan.ContainsKey(kode))
                    pesan = "kode rentang penghasilan harus 1–5.";
                break;
            case Kriteria.Prestasi when op == OperatorPersyaratan.Contains:
                if (ReferensiData.PecahDaftar(nilai).Count == 0) pesan = "isi minimal satu kata kunci prestasi.";
                break;
            case Kriteria.Prestasi:
                nilaiBersih = string.Empty;
                break;
        }

        if (nilaiBersih.Length > 200) pesan = "nilai maksimal 200 karakter.";
        if (pesan is not null) return (null, pesan);

        return (new PersyaratanBeasiswa
        {
            Kriteria = k,
            Operator = op,
            Nilai = nilaiBersih,
            IsWajib = input.IsWajib,
            Bobot = bobot
        }, null);
    }
}
