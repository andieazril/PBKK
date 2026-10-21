using System.Globalization;

namespace SIBEA.Core.Models;

/// <summary>Daftar nilai baku yang dipakai form, filter, validasi, dan database.</summary>
public static class ReferensiData
{
    public static readonly IReadOnlyList<string> Jenjang = ["D3", "D4", "S1", "S2"];

    public static readonly IReadOnlyList<string> JenisBeasiswa = ["Penuh", "Parsial"];

    public static readonly IReadOnlyList<string> Bidang =
    [
        "Teknologi",
        "Sains",
        "Kesehatan",
        "Ekonomi dan Bisnis",
        "Sosial dan Humaniora",
        "Pendidikan",
        "Hukum",
        "Pertanian",
        "Seni dan Desain"
    ];

    public static readonly IReadOnlyList<string> KategoriPenyelenggara =
        ["Pemerintah", "Swasta", "Kampus", "Yayasan", "Internasional"];

    /// <summary>Rentang penghasilan orang tua. Hanya rentang yang disimpan, bukan angka pasti (PRD §17).</summary>
    public static readonly IReadOnlyDictionary<int, string> RentangPenghasilan = new Dictionary<int, string>
    {
        [1] = "< Rp1 juta / bulan",
        [2] = "Rp1–3 juta / bulan",
        [3] = "Rp3–5 juta / bulan",
        [4] = "Rp5–10 juta / bulan",
        [5] = "> Rp10 juta / bulan"
    };

    /// <summary>Tanda "semua bidang" pada persyaratan Bidang.</summary>
    public const string SemuaBidang = "*";

    public const char PemisahDaftar = ';';

    /// <summary>Format angka Indonesia (koma desimal) tanpa bergantung pada data ICU.</summary>
    public static readonly NumberFormatInfo FormatAngka = new()
    {
        NumberDecimalSeparator = ",",
        NumberGroupSeparator = "."
    };

    public static string NamaKriteria(Kriteria k) => k switch
    {
        Kriteria.IPK => "IPK",
        Kriteria.Semester => "Semester",
        Kriteria.Jenjang => "Jenjang",
        Kriteria.Bidang => "Bidang studi",
        Kriteria.Penghasilan => "Penghasilan orang tua",
        Kriteria.Prestasi => "Prestasi/organisasi",
        _ => k.ToString()
    };

    public static string KodeKriteria(Kriteria k) => k.ToString().ToUpperInvariant();

    public static bool TryParseKriteria(string? kode, out Kriteria kriteria) =>
        Enum.TryParse(kode, ignoreCase: true, out kriteria) && Enum.IsDefined(kriteria);

    public static IReadOnlyList<string> PecahDaftar(string? nilai) =>
        (nilai ?? string.Empty).Split(PemisahDaftar, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}

/// <summary>Operator persyaratan yang disimpan di kolom PersyaratanBeasiswa.Operator.</summary>
public static class OperatorPersyaratan
{
    public const string Gte = ">=";
    public const string Lte = "<=";
    public const string Between = "BETWEEN";
    public const string In = "IN";
    public const string Contains = "CONTAINS";
    public const string Ada = "ADA";

    public static IReadOnlyList<string> UntukKriteria(Kriteria k) => k switch
    {
        Kriteria.IPK => [Gte],
        Kriteria.Semester => [Between, Gte, Lte],
        Kriteria.Jenjang => [In],
        Kriteria.Bidang => [In],
        Kriteria.Penghasilan => [Lte],
        Kriteria.Prestasi => [Ada, Contains],
        _ => []
    };

    /// <summary>Petunjuk format kolom Nilai untuk form admin.</summary>
    public static string PetunjukNilai(Kriteria k, string op) => (k, op) switch
    {
        (Kriteria.IPK, _) => "Angka 0–4, mis. 3.00",
        (Kriteria.Semester, Between) => "Rentang, mis. 3-6",
        (Kriteria.Semester, _) => "Bilangan bulat, mis. 3",
        (Kriteria.Jenjang, _) => "Pisahkan dengan ;  mis. D3;S1",
        (Kriteria.Bidang, _) => "Pisahkan dengan ;  mis. Teknologi;Sains  (* = semua)",
        (Kriteria.Penghasilan, _) => "Kode rentang maksimum 1–5 (1 = < Rp1 jt … 5 = > Rp10 jt)",
        (Kriteria.Prestasi, Contains) => "Kata kunci, pisahkan dengan ;  mis. olimpiade;lomba",
        (Kriteria.Prestasi, _) => "Kosongkan (cukup memiliki prestasi/organisasi)",
        _ => string.Empty
    };
}
