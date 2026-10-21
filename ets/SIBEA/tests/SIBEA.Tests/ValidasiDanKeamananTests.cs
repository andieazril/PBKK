using SIBEA.Core.Abstractions;
using SIBEA.Core.Data;
using SIBEA.Core.Exceptions;
using SIBEA.Core.Models;
using SIBEA.Core.Security;
using SIBEA.Core.Services;
using SIBEA.Core.Validation;

namespace SIBEA.Tests;

public class PasswordHasherTests
{
    private readonly Pbkdf2PasswordHasher _hasher = new(iterations: 10_000);

    [Fact]
    public void HashDanVerify_PasswordBenar()
    {
        var hash = _hasher.Hash("Rahasia123");
        Assert.StartsWith("PBKDF2-SHA256$", hash);
        Assert.DoesNotContain("Rahasia123", hash);
        Assert.True(_hasher.Verify("Rahasia123", hash));
    }

    [Fact]
    public void Verify_PasswordSalah_False()
    {
        var hash = _hasher.Hash("Rahasia123");
        Assert.False(_hasher.Verify("rahasia123", hash));
    }

    [Fact]
    public void Hash_SaltAcak_HasilBerbeda()
    {
        Assert.NotEqual(_hasher.Hash("Sama12345"), _hasher.Hash("Sama12345"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("teks-biasa")]
    [InlineData("PBKDF2-SHA256$abc$xx$yy")]
    [InlineData("PBKDF2-SHA256$100000$bukan-base64$bukan-base64")]
    public void Verify_HashRusak_False(string stored)
    {
        Assert.False(_hasher.Verify("apa saja", stored));
    }

    [Theory]
    [InlineData("Admin123!", "PBKDF2-SHA256$100000$8aJTLlI0XbQIR5y19iAgUQ==$Ka+5Z053GZaWS0KkYMsoLXLfW16LD40csadJpOQEInY=")]
    [InlineData("Mahasiswa123!", "PBKDF2-SHA256$100000$pvA9tFCtZ9JopDNxDCejPA==$AHZMFl5k+rX3dxF7Gqhr7DSnBX51zmJSsOGqpRpTg5A=")]
    public void HashSeedDatabase_DapatDiverifikasi(string password, string hash)
    {
        Assert.True(new Pbkdf2PasswordHasher().Verify(password, hash));
    }
}

public class ValidatorTests
{
    private static ProfilInput ProfilValid() =>
        new("5025221001", "Teknik Informatika", "Teknologi", "S1", "5", "3,50", 3, "Juara 1");

    [Fact]
    public void ProfilValid_Lolos_DanKomaDesimalDiterima()
    {
        var h = Validators.ValidasiProfil(ProfilValid());
        Assert.True(h.IsValid);
        Assert.Equal(3.50m, h.Nilai!.IPK);
    }

    [Theory]
    [InlineData("4,01")]
    [InlineData("-1")]
    [InlineData("3.555")]
    [InlineData("abc")]
    [InlineData("")]
    public void Ipk_DiLuarRentangAtauTidakValid_Ditolak(string ipk)
    {
        var h = Validators.ValidasiProfil(ProfilValid() with { Ipk = ipk });
        Assert.False(h.IsValid);
        Assert.True(h.Errors.ContainsKey("Ipk"));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-2")]
    [InlineData("2.5")]
    [InlineData("15")]
    public void Semester_HarusBilanganBulatPositif(string semester)
    {
        var h = Validators.ValidasiProfil(ProfilValid() with { Semester = semester });
        Assert.True(h.Errors.ContainsKey("Semester"));
    }

    [Fact]
    public void KolomWajibKosong_Ditolak()
    {
        var h = Validators.ValidasiProfil(new ProfilInput("", "", null, null, "", "", null, null));
        Assert.True(h.Errors.Keys.ToHashSet().IsSupersetOf(["Nim", "ProgramStudi", "Jenjang", "Semester", "Ipk"]));
    }

    [Fact]
    public void KolomOpsional_BolehKosong()
    {
        var h = Validators.ValidasiProfil(ProfilValid() with { Bidang = null, RentangPenghasilan = null, Prestasi = null });
        Assert.True(h.IsValid);
        Assert.Equal(2, h.Nilai!.KolomBelumDiisi().Count);
    }

    private static BeasiswaInput BeasiswaValid() => new(
        0, "Beasiswa Uji", 1, ["S1"], "Penuh", null, "Biaya kuliah",
        new DateTime(2026, 10, 1), new DateTime(2026, 11, 1), "https://example.org",
        true, [new PersyaratanInput(Kriteria.IPK, ">=", "3,00", true, "40")]);

    [Fact]
    public void BeasiswaValid_Lolos_NilaiIpkDinormalisasi()
    {
        var h = Validators.ValidasiBeasiswa(BeasiswaValid());
        Assert.True(h.IsValid);
        Assert.Equal("3.00", h.Nilai!.Persyaratan[0].Nilai);
        Assert.Equal("S1", h.Nilai.Jenjang);
    }

    [Fact]
    public void Beasiswa_TanggalBukaSetelahTutup_Ditolak()
    {
        var h = Validators.ValidasiBeasiswa(BeasiswaValid() with { TanggalBuka = new DateTime(2026, 12, 1) });
        Assert.True(h.Errors.ContainsKey("TanggalBuka"));
    }

    [Theory]
    [InlineData("example.org")]
    [InlineData("javascript:alert(1)")]
    [InlineData("ftp://example.org")]
    public void Beasiswa_TautanHarusHttp(string url)
    {
        var h = Validators.ValidasiBeasiswa(BeasiswaValid() with { TautanResmi = url });
        Assert.True(h.Errors.ContainsKey("TautanResmi"));
    }

    [Fact]
    public void Persyaratan_OperatorTidakSesuai_DanKriteriaGanda_Ditolak()
    {
        var input = BeasiswaValid() with
        {
            Persyaratan =
            [
                new PersyaratanInput(Kriteria.IPK, "IN", "3", true, "10"),
                new PersyaratanInput(Kriteria.Semester, "BETWEEN", "3-6", true, "10"),
                new PersyaratanInput(Kriteria.Semester, ">=", "3", false, "10"),
                new PersyaratanInput(Kriteria.Jenjang, "IN", "S1", true, "0")
            ]
        };
        var h = Validators.ValidasiBeasiswa(input);
        var pesan = h.Errors["Persyaratan"];
        Assert.Contains("#1", pesan);
        Assert.Contains("#3", pesan);
        Assert.Contains("#4", pesan);
        Assert.DoesNotContain("#2", pesan);
    }

    [Fact]
    public void Registrasi_PasswordLemahDanKonfirmasiBeda_Ditolak()
    {
        var e = Validators.ValidasiRegistrasi(new RegistrasiInput("Budi", "b", "abc", "abd"));
        Assert.True(e.ContainsKey("Username"));
        Assert.True(e.ContainsKey("Password"));
        Assert.True(e.ContainsKey("KonfirmasiPassword"));
    }

    [Fact]
    public void EscapeLike_KarakterWildcardDiEscape()
    {
        Assert.Equal(@"50\%\_\[x]\\", SqlCommandExtensions.EscapeLike(@"50%_[x]\"));
    }
}

/// <summary>Hak akses diperiksa di service, bukan hanya di UI (PRD §16 "Hak akses").</summary>
public class OtorisasiTests
{
    private sealed class Clock : IClock { public DateTime Today => new(2026, 10, 19); }

    /// <summary>Repository palsu yang gagal bila dipanggil: membuktikan penolakan terjadi sebelum akses data.</summary>
    private sealed class RepoTerlarang : IBeasiswaRepository, IPenyelenggaraRepository, IProfilRepository, IBookmarkRepository
    {
        private static T Gagal<T>() => throw new InvalidOperationException("Repository tidak boleh dipanggil.");
        public Task<IReadOnlyList<Beasiswa>> SearchAsync(BeasiswaFilter f, DateTime h, CancellationToken ct) => Gagal<Task<IReadOnlyList<Beasiswa>>>();
        public Task<IReadOnlyList<Beasiswa>> GetAktifBelumTutupAsync(DateTime h, CancellationToken ct) => Gagal<Task<IReadOnlyList<Beasiswa>>>();
        public Task<Beasiswa?> GetByIdAsync(int id, CancellationToken ct) => Gagal<Task<Beasiswa?>>();
        public Task<IReadOnlyList<Beasiswa>> GetAllForAdminAsync(string? k, CancellationToken ct) => Gagal<Task<IReadOnlyList<Beasiswa>>>();
        public Task<IReadOnlyList<Beasiswa>> GetTenggatTerdekatAsync(DateTime h, int j, CancellationToken ct) => Gagal<Task<IReadOnlyList<Beasiswa>>>();
        public Task<int> InsertAsync(Beasiswa b, CancellationToken ct) => Gagal<Task<int>>();
        public Task UpdateAsync(Beasiswa b, CancellationToken ct) => Gagal<Task>();
        public Task SetActiveAsync(int id, bool a, CancellationToken ct) => Gagal<Task>();
        public Task DeleteAsync(int id, CancellationToken ct) => Gagal<Task>();
        public Task<StatistikAdmin> GetStatistikAdminAsync(DateTime h, int d, CancellationToken ct) => Gagal<Task<StatistikAdmin>>();
        Task<IReadOnlyList<Penyelenggara>> IPenyelenggaraRepository.GetAllAsync(CancellationToken ct) => Gagal<Task<IReadOnlyList<Penyelenggara>>>();
        public Task<int> InsertAsync(Penyelenggara p, CancellationToken ct) => Gagal<Task<int>>();
        public Task UpdateAsync(Penyelenggara p, CancellationToken ct) => Gagal<Task>();
        Task IPenyelenggaraRepository.DeleteAsync(int id, CancellationToken ct) => Gagal<Task>();
        public Task<ProfilMahasiswa?> GetByUserIdAsync(int u, CancellationToken ct) => Gagal<Task<ProfilMahasiswa?>>();
        public Task<bool> NimDipakaiAsync(string n, int u, CancellationToken ct) => Gagal<Task<bool>>();
        public Task UpsertAsync(ProfilMahasiswa p, CancellationToken ct) => Gagal<Task>();
        public Task<IReadOnlyList<BeasiswaTersimpanItem>> GetByUserAsync(int u, CancellationToken ct) => Gagal<Task<IReadOnlyList<BeasiswaTersimpanItem>>>();
        public Task<IReadOnlySet<int>> GetIdsByUserAsync(int u, CancellationToken ct) => Gagal<Task<IReadOnlySet<int>>>();
        public Task AddAsync(int u, int b, CancellationToken ct) => Gagal<Task>();
        public Task RemoveAsync(int u, int b, CancellationToken ct) => Gagal<Task>();
        public Task<IReadOnlyList<JumlahPerBeasiswa>> GetPalingBanyakDisimpanAsync(int j, CancellationToken ct) => Gagal<Task<IReadOnlyList<JumlahPerBeasiswa>>>();
    }

    private static SessionContext Sesi(UserRole? role)
    {
        var s = new SessionContext();
        if (role is UserRole r) s.SignIn(new SessionUser(7, "uji", "Pengguna Uji", r));
        return s;
    }

    [Fact]
    public async Task Mahasiswa_TidakBisaMengelolaBeasiswa()
    {
        var repo = new RepoTerlarang();
        var admin = new AdminBeasiswaService(repo, repo, Sesi(UserRole.Mahasiswa));

        await Assert.ThrowsAsync<AksesDitolakException>(() => admin.HapusBeasiswaAsync(1));
        await Assert.ThrowsAsync<AksesDitolakException>(() => admin.SetAktifAsync(1, false));
        await Assert.ThrowsAsync<AksesDitolakException>(() => admin.GetSemuaAsync(null));
    }

    [Fact]
    public async Task Admin_TidakBisaMengaksesProfilMahasiswa()
    {
        var repo = new RepoTerlarang();
        var profil = new ProfilService(repo, Sesi(UserRole.Admin));
        await Assert.ThrowsAsync<AksesDitolakException>(() => profil.GetProfilSayaAsync());
    }

    [Fact]
    public async Task BelumLogin_DitolakDiSemuaService()
    {
        var repo = new RepoTerlarang();
        var sesi = Sesi(null);
        var beasiswa = new BeasiswaService(repo, repo, sesi, new Clock());
        var bookmark = new BookmarkService(repo, repo, sesi);

        await Assert.ThrowsAsync<AksesDitolakException>(() => beasiswa.CariAsync(new BeasiswaFilter()));
        await Assert.ThrowsAsync<AksesDitolakException>(() => bookmark.SimpanAsync(1));
    }
}
