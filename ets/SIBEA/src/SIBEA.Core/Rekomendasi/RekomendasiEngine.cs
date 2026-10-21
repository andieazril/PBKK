using System.Globalization;
using SIBEA.Core.Models;

namespace SIBEA.Core.Rekomendasi;

/// <summary>
/// Logika skor rule-based (PRD §8). Murni tanpa akses database sehingga dapat diuji unit (NFR-08).
/// </summary>
public sealed class RekomendasiEngine
{
    private readonly RekomendasiOptions _options;

    public RekomendasiEngine(RekomendasiOptions? options = null)
    {
        _options = options ?? new RekomendasiOptions();
    }

    public RekomendasiOptions Options => _options;

    /// <summary>Mengevaluasi satu beasiswa terhadap profil (profil boleh null = belum diisi).</summary>
    public HasilKecocokan Evaluasi(ProfilMahasiswa? profil, Beasiswa beasiswa, DateTime hariIni)
    {
        var hasil = beasiswa.Persyaratan
            .OrderByDescending(p => p.IsWajib)
            .ThenBy(p => p.Kriteria)
            .Select(p => EvaluasiKriteria(profil, p))
            .ToList();

        int totalBobot = hasil.Sum(h => Math.Max(0, h.Bobot));
        int bobotTerpenuhi = hasil.Where(h => h.Status == StatusKriteria.Terpenuhi).Sum(h => Math.Max(0, h.Bobot));

        // Skor = bobot kriteria terpenuhi ÷ total bobot × 100. Tanpa persyaratan berarti terbuka untuk semua.
        int skor = totalBobot == 0
            ? 100
            : (int)Math.Round(bobotTerpenuhi * 100.0 / totalBobot, MidpointRounding.AwayFromZero);

        // Hanya kriteria wajib yang jelas TIDAK terpenuhi yang menggugurkan.
        // Data yang belum diketahui tidak menggugurkan, tetapi ditandai agar pengguna melengkapi profil.
        bool lolosWajib = !hasil.Any(h => h.IsWajib && h.Status == StatusKriteria.TidakTerpenuhi);

        int sisaHari = beasiswa.SisaHari(hariIni);

        return new HasilKecocokan
        {
            Beasiswa = beasiswa,
            Kriteria = hasil,
            Skor = skor,
            Label = TentukanLabel(skor, lolosWajib),
            MemenuhiSyaratWajib = lolosWajib,
            SisaHari = sisaHari,
            TenggatDekat = sisaHari >= 0 && sisaHari <= _options.HariTenggatDekat
        };
    }

    /// <summary>Daftar rekomendasi: hanya yang layak, urut skor tertinggi lalu tenggat terdekat.</summary>
    public IReadOnlyList<HasilKecocokan> Rekomendasikan(ProfilMahasiswa? profil, IEnumerable<Beasiswa> daftar, DateTime hariIni) =>
        daftar.Select(b => Evaluasi(profil, b, hariIni))
              .Where(h => h.LayakDirekomendasikan)
              .OrderByDescending(h => h.Skor)
              .ThenBy(h => h.SisaHari)
              .ThenBy(h => h.Beasiswa.Nama, StringComparer.OrdinalIgnoreCase)
              .ToList();

    public LabelKecocokan TentukanLabel(int skor, bool lolosWajib)
    {
        if (!lolosWajib) return LabelKecocokan.TidakMemenuhiSyarat;
        if (skor >= _options.BatasSangatCocok) return LabelKecocokan.SangatCocok;
        if (skor >= _options.BatasCocok) return LabelKecocokan.Cocok;
        return LabelKecocokan.KurangCocok;
    }

    public HasilKriteria EvaluasiKriteria(ProfilMahasiswa? profil, PersyaratanBeasiswa p)
    {
        string syarat = PersyaratanFormatter.Deskripsi(p);

        if (profil is null)
            return Buat(p, StatusKriteria.BelumDiketahui, syarat, "Profil belum diisi.");

        try
        {
            return p.Kriteria switch
            {
                Kriteria.IPK => EvaluasiIpk(profil, p, syarat),
                Kriteria.Semester => EvaluasiSemester(profil, p, syarat),
                Kriteria.Jenjang => EvaluasiJenjang(profil, p, syarat),
                Kriteria.Bidang => EvaluasiBidang(profil, p, syarat),
                Kriteria.Penghasilan => EvaluasiPenghasilan(profil, p, syarat),
                Kriteria.Prestasi => EvaluasiPrestasi(profil, p, syarat),
                _ => Buat(p, StatusKriteria.BelumDiketahui, syarat, "Kriteria tidak dikenal.")
            };
        }
        catch (FormatException)
        {
            return Buat(p, StatusKriteria.BelumDiketahui, syarat, "Format persyaratan tidak valid; hubungi admin.");
        }
    }

    private static HasilKriteria EvaluasiIpk(ProfilMahasiswa profil, PersyaratanBeasiswa p, string syarat)
    {
        decimal min = ParseDecimal(p.Nilai);
        bool ok = profil.IPK >= min;
        var ipk = profil.IPK.ToString("0.00", ReferensiData.FormatAngka);
        return Buat(p, ok, syarat, ok ? $"IPK Anda {ipk} memenuhi batas minimum." : $"IPK Anda {ipk} di bawah batas minimum.");
    }

    private static HasilKriteria EvaluasiSemester(ProfilMahasiswa profil, PersyaratanBeasiswa p, string syarat)
    {
        if (profil.Semester <= 0)
            return Buat(p, StatusKriteria.BelumDiketahui, syarat, "Semester belum diisi.");

        int s = profil.Semester;
        bool ok;
        switch (p.Operator)
        {
            case OperatorPersyaratan.Between:
                var (min, max) = ParseRentang(p.Nilai);
                ok = s >= min && s <= max;
                break;
            case OperatorPersyaratan.Lte:
                ok = s <= ParseInt(p.Nilai);
                break;
            default:
                ok = s >= ParseInt(p.Nilai);
                break;
        }
        return Buat(p, ok, syarat, $"Anda berada di semester {s}.");
    }

    private static HasilKriteria EvaluasiJenjang(ProfilMahasiswa profil, PersyaratanBeasiswa p, string syarat)
    {
        if (string.IsNullOrWhiteSpace(profil.Jenjang))
            return Buat(p, StatusKriteria.BelumDiketahui, syarat, "Jenjang belum diisi.");

        bool ok = ReferensiData.PecahDaftar(p.Nilai).Contains(profil.Jenjang, StringComparer.OrdinalIgnoreCase);
        return Buat(p, ok, syarat, $"Jenjang Anda {profil.Jenjang}.");
    }

    private static HasilKriteria EvaluasiBidang(ProfilMahasiswa profil, PersyaratanBeasiswa p, string syarat)
    {
        var daftar = ReferensiData.PecahDaftar(p.Nilai);
        if (daftar.Contains(ReferensiData.SemuaBidang))
            return Buat(p, StatusKriteria.Terpenuhi, syarat, "Terbuka untuk semua bidang.");

        bool cocokBidang = !string.IsNullOrWhiteSpace(profil.Bidang)
                           && daftar.Contains(profil.Bidang.Trim(), StringComparer.OrdinalIgnoreCase);

        bool cocokProdi = !string.IsNullOrWhiteSpace(profil.ProgramStudi)
                          && daftar.Any(d => profil.ProgramStudi.Contains(d, StringComparison.OrdinalIgnoreCase));

        if (cocokBidang || cocokProdi)
            return Buat(p, StatusKriteria.Terpenuhi, syarat,
                $"Program studi {profil.ProgramStudi}" + (string.IsNullOrWhiteSpace(profil.Bidang) ? "." : $" (bidang {profil.Bidang})."));

        if (string.IsNullOrWhiteSpace(profil.Bidang))
            return Buat(p, StatusKriteria.BelumDiketahui, syarat, "Bidang studi belum diisi di profil.");

        return Buat(p, StatusKriteria.TidakTerpenuhi, syarat, $"Bidang studi Anda {profil.Bidang}.");
    }

    private static HasilKriteria EvaluasiPenghasilan(ProfilMahasiswa profil, PersyaratanBeasiswa p, string syarat)
    {
        if (profil.RentangPenghasilan is not int kode)
            return Buat(p, StatusKriteria.BelumDiketahui, syarat, "Rentang penghasilan orang tua belum diisi.");

        int maks = ParseInt(p.Nilai);
        bool ok = kode <= maks;
        var label = ReferensiData.RentangPenghasilan.TryGetValue(kode, out var l) ? l : kode.ToString();
        return Buat(p, ok, syarat, $"Rentang penghasilan Anda {label}.");
    }

    private static HasilKriteria EvaluasiPrestasi(ProfilMahasiswa profil, PersyaratanBeasiswa p, string syarat)
    {
        if (string.IsNullOrWhiteSpace(profil.Prestasi))
            return Buat(p, StatusKriteria.TidakTerpenuhi, syarat, "Belum ada prestasi/organisasi di profil.");

        if (p.Operator == OperatorPersyaratan.Contains)
        {
            var kataKunci = ReferensiData.PecahDaftar(p.Nilai);
            var cocok = kataKunci.Where(k => profil.Prestasi.Contains(k, StringComparison.OrdinalIgnoreCase)).ToList();
            return cocok.Count > 0
                ? Buat(p, StatusKriteria.Terpenuhi, syarat, $"Ditemukan di profil: {string.Join(", ", cocok)}.")
                : Buat(p, StatusKriteria.TidakTerpenuhi, syarat, "Prestasi di profil tidak memuat kata kunci yang diminta.");
        }

        return Buat(p, StatusKriteria.Terpenuhi, syarat, "Profil memuat prestasi/organisasi.");
    }

    // ---------- helper ----------

    private static HasilKriteria Buat(PersyaratanBeasiswa p, bool ok, string syarat, string keterangan) =>
        Buat(p, ok ? StatusKriteria.Terpenuhi : StatusKriteria.TidakTerpenuhi, syarat, keterangan);

    private static HasilKriteria Buat(PersyaratanBeasiswa p, StatusKriteria status, string syarat, string keterangan) =>
        new() { Persyaratan = p, Status = status, DeskripsiSyarat = syarat, Keterangan = keterangan };

    internal static decimal ParseDecimal(string? s)
    {
        var norm = (s ?? string.Empty).Trim().Replace(',', '.');
        return decimal.TryParse(norm, NumberStyles.Number, CultureInfo.InvariantCulture, out var d)
            ? d
            : throw new FormatException($"Bukan angka: '{s}'");
    }

    internal static int ParseInt(string? s) =>
        int.TryParse((s ?? string.Empty).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var i)
            ? i
            : throw new FormatException($"Bukan bilangan bulat: '{s}'");

    internal static (int Min, int Max) ParseRentang(string? s)
    {
        var parts = (s ?? string.Empty).Split(new[] { '-', '–' }, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 2) throw new FormatException($"Rentang tidak valid: '{s}'");
        int a = ParseInt(parts[0]), b = ParseInt(parts[1]);
        return a <= b ? (a, b) : throw new FormatException($"Rentang terbalik: '{s}'");
    }
}
