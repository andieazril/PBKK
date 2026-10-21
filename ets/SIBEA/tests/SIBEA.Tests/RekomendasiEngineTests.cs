using SIBEA.Core.Models;
using SIBEA.Core.Rekomendasi;

namespace SIBEA.Tests;

public class RekomendasiEngineTests
{
    private static readonly DateTime HariIni = new(2026, 10, 19);
    private readonly RekomendasiEngine _engine = new();

    private static ProfilMahasiswa ProfilContoh() => new()
    {
        UserId = 1,
        NIM = "5025221001",
        ProgramStudi = "Teknik Informatika",
        Bidang = "Teknologi",
        Jenjang = "S1",
        Semester = 5,
        IPK = 3.50m,
        RentangPenghasilan = 3,
        Prestasi = "Juara 2 lomba pemrograman, Ketua himpunan"
    };

    private static PersyaratanBeasiswa P(Kriteria k, string op, string nilai, bool wajib, int bobot) =>
        new() { Kriteria = k, Operator = op, Nilai = nilai, IsWajib = wajib, Bobot = bobot };

    private static Beasiswa B(string nama, int tutupDalamHari, params PersyaratanBeasiswa[] syarat) => new()
    {
        BeasiswaId = Math.Abs(nama.GetHashCode()),
        Nama = nama,
        Jenjang = "S1",
        Jenis = "Penuh",
        TanggalTutup = HariIni.AddDays(tutupDalamHari),
        TautanResmi = "https://example.org",
        IsActive = true,
        Persyaratan = syarat.ToList()
    };

    [Fact]
    public void ContohPrd_SemuaKriteriaWajibTerpenuhi_Skor100_SangatCocok()
    {
        // PRD §8.2: IPK 3,5, semester 5, Teknik Informatika vs IPK ≥ 3,0, semester 3–6, bidang Teknologi.
        var b = B("Beasiswa X", 30,
            P(Kriteria.IPK, ">=", "3.00", true, 40),
            P(Kriteria.Semester, "BETWEEN", "3-6", true, 30),
            P(Kriteria.Bidang, "IN", "Teknologi", true, 30));

        var h = _engine.Evaluasi(ProfilContoh(), b, HariIni);

        Assert.Equal(100, h.Skor);
        Assert.Equal(LabelKecocokan.SangatCocok, h.Label);
        Assert.True(h.MemenuhiSyaratWajib);
        Assert.True(h.LayakDirekomendasikan);
        Assert.All(h.Kriteria, k => Assert.Equal(StatusKriteria.Terpenuhi, k.Status));
    }

    [Fact]
    public void KriteriaPendukungGagal_MengurangiSkor_TidakMenggugurkan()
    {
        var b = B("Beasiswa Y", 30,
            P(Kriteria.IPK, ">=", "3.00", true, 60),
            P(Kriteria.Penghasilan, "<=", "2", false, 40)); // profil = 3 → gagal

        var h = _engine.Evaluasi(ProfilContoh(), b, HariIni);

        Assert.Equal(60, h.Skor);
        Assert.Equal(LabelKecocokan.Cocok, h.Label);
        Assert.True(h.MemenuhiSyaratWajib);
        Assert.Single(h.TidakTerpenuhi);
    }

    [Fact]
    public void KriteriaWajibGagal_TidakMemenuhiSyarat_TidakDirekomendasikan()
    {
        var b = B("Beasiswa Z", 30,
            P(Kriteria.IPK, ">=", "3.75", true, 50),
            P(Kriteria.Jenjang, "IN", "S1", true, 50));

        var h = _engine.Evaluasi(ProfilContoh(), b, HariIni);

        Assert.False(h.MemenuhiSyaratWajib);
        Assert.Equal(LabelKecocokan.TidakMemenuhiSyarat, h.Label);
        Assert.False(h.LayakDirekomendasikan);
        Assert.Empty(_engine.Rekomendasikan(ProfilContoh(), [b], HariIni));
    }

    [Theory]
    [InlineData(80, LabelKecocokan.SangatCocok)]
    [InlineData(79, LabelKecocokan.Cocok)]
    [InlineData(60, LabelKecocokan.Cocok)]
    [InlineData(59, LabelKecocokan.KurangCocok)]
    [InlineData(0, LabelKecocokan.KurangCocok)]
    public void BatasLabel_SesuaiPrd(int skor, LabelKecocokan diharapkan)
    {
        Assert.Equal(diharapkan, _engine.TentukanLabel(skor, lolosWajib: true));
    }

    [Fact]
    public void TenggatSudahLewat_TidakDirekomendasikan()
    {
        var b = B("Lewat", -1, P(Kriteria.IPK, ">=", "2.00", true, 100));
        var h = _engine.Evaluasi(ProfilContoh(), b, HariIni);

        Assert.True(h.TenggatLewat);
        Assert.False(h.LayakDirekomendasikan);
    }

    [Fact]
    public void TenggatDalam7Hari_DitandaiDekat()
    {
        var dekat = _engine.Evaluasi(ProfilContoh(), B("Dekat", 7), HariIni);
        var jauh = _engine.Evaluasi(ProfilContoh(), B("Jauh", 8), HariIni);
        var hariIni = _engine.Evaluasi(ProfilContoh(), B("HariIni", 0), HariIni);

        Assert.True(dekat.TenggatDekat);
        Assert.False(jauh.TenggatDekat);
        Assert.True(hariIni.TenggatDekat);
        Assert.True(hariIni.LayakDirekomendasikan);
    }

    [Fact]
    public void BeasiswaNonaktif_TidakDirekomendasikan()
    {
        var b = B("Nonaktif", 30);
        b.IsActive = false;
        Assert.False(_engine.Evaluasi(ProfilContoh(), b, HariIni).LayakDirekomendasikan);
    }

    [Fact]
    public void ProfilNull_SemuaBelumDiketahui_TidakGugur()
    {
        var b = B("A", 30, P(Kriteria.IPK, ">=", "3.00", true, 100));
        var h = _engine.Evaluasi(null, b, HariIni);

        Assert.Equal(StatusKriteria.BelumDiketahui, h.Kriteria[0].Status);
        Assert.True(h.MemenuhiSyaratWajib);
        Assert.True(h.AdaDataBelumDiketahui);
        Assert.Equal(0, h.Skor);
    }

    [Fact]
    public void PenghasilanBelumDiisi_BelumDiketahui()
    {
        var profil = ProfilContoh();
        profil.RentangPenghasilan = null;
        var b = B("A", 30,
            P(Kriteria.IPK, ">=", "3.00", true, 50),
            P(Kriteria.Penghasilan, "<=", "3", true, 50));

        var h = _engine.Evaluasi(profil, b, HariIni);

        Assert.Equal(StatusKriteria.BelumDiketahui, h.Kriteria.Single(k => k.Persyaratan.Kriteria == Kriteria.Penghasilan).Status);
        Assert.True(h.MemenuhiSyaratWajib);
        Assert.Equal(50, h.Skor);
    }

    [Fact]
    public void TanpaPersyaratan_Skor100()
    {
        var h = _engine.Evaluasi(ProfilContoh(), B("Terbuka", 30), HariIni);
        Assert.Equal(100, h.Skor);
        Assert.Equal(LabelKecocokan.SangatCocok, h.Label);
    }

    [Fact]
    public void Bidang_Wildcard_DanCocokDenganNamaProdi()
    {
        var profil = ProfilContoh();
        profil.Bidang = null;

        var semua = _engine.EvaluasiKriteria(profil, P(Kriteria.Bidang, "IN", "*", true, 10));
        var prodi = _engine.EvaluasiKriteria(profil, P(Kriteria.Bidang, "IN", "Informatika;Elektro", true, 10));
        var unknown = _engine.EvaluasiKriteria(profil, P(Kriteria.Bidang, "IN", "Kesehatan", true, 10));

        Assert.Equal(StatusKriteria.Terpenuhi, semua.Status);
        Assert.Equal(StatusKriteria.Terpenuhi, prodi.Status);
        Assert.Equal(StatusKriteria.BelumDiketahui, unknown.Status);
    }

    [Fact]
    public void Prestasi_Contains_TidakCaseSensitive()
    {
        var h = _engine.EvaluasiKriteria(ProfilContoh(), P(Kriteria.Prestasi, "CONTAINS", "OLIMPIADE;ketua", false, 10));
        Assert.Equal(StatusKriteria.Terpenuhi, h.Status);
    }

    [Fact]
    public void Semester_OperatorLteDanGte()
    {
        Assert.Equal(StatusKriteria.Terpenuhi, _engine.EvaluasiKriteria(ProfilContoh(), P(Kriteria.Semester, "<=", "8", true, 1)).Status);
        Assert.Equal(StatusKriteria.TidakTerpenuhi, _engine.EvaluasiKriteria(ProfilContoh(), P(Kriteria.Semester, ">=", "6", true, 1)).Status);
    }

    [Fact]
    public void NilaiPersyaratanRusak_DitandaiBelumDiketahui_BukanCrash()
    {
        var h = _engine.EvaluasiKriteria(ProfilContoh(), P(Kriteria.IPK, ">=", "abc", true, 10));
        Assert.Equal(StatusKriteria.BelumDiketahui, h.Status);
    }

    [Fact]
    public void Rekomendasikan_UrutSkorTertinggiLaluTenggatTerdekat()
    {
        var a = B("A", 20, P(Kriteria.IPK, ">=", "3.00", true, 50), P(Kriteria.Penghasilan, "<=", "1", false, 50)); // 50
        var b = B("B", 25, P(Kriteria.IPK, ">=", "3.00", true, 100));                                              // 100
        var c = B("C", 10, P(Kriteria.IPK, ">=", "3.00", true, 100));                                              // 100, lebih dekat
        var gugur = B("D", 5, P(Kriteria.Jenjang, "IN", "S2", true, 100));

        var hasil = _engine.Rekomendasikan(ProfilContoh(), [a, b, c, gugur], HariIni);

        Assert.Equal(new[] { "C", "B", "A" }, hasil.Select(h => h.Beasiswa.Nama).ToArray());
    }

    [Fact]
    public void BobotDapatDikonfigurasi()
    {
        var engine = new RekomendasiEngine(new RekomendasiOptions { BatasSangatCocok = 90, BatasCocok = 50 });
        Assert.Equal(LabelKecocokan.Cocok, engine.TentukanLabel(85, true));
        Assert.Equal(LabelKecocokan.KurangCocok, engine.TentukanLabel(49, true));
    }

    [Fact]
    public void RingkasanAlasan_MenyebutKriteriaBelumTerpenuhi()
    {
        var b = B("A", 30,
            P(Kriteria.IPK, ">=", "3.00", true, 50),
            P(Kriteria.Penghasilan, "<=", "1", false, 50));
        var h = _engine.Evaluasi(ProfilContoh(), b, HariIni);

        Assert.Contains("1 dari 2 kriteria terpenuhi", h.RingkasanAlasan);
        Assert.Contains("Penghasilan orang tua", h.RingkasanAlasan);
    }
}
