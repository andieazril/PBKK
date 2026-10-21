using SIBEA.Core.Abstractions;
using SIBEA.Core.Exceptions;
using SIBEA.Core.Models;
using SIBEA.Core.Rekomendasi;
using SIBEA.Core.Validation;

namespace SIBEA.Core.Services;

/// <summary>Profil hanya dapat dibaca dan diubah oleh pemiliknya (NFR-04).</summary>
public sealed class ProfilService
{
    private readonly IProfilRepository _repo;
    private readonly ISessionContext _session;

    public ProfilService(IProfilRepository repo, ISessionContext session)
    {
        _repo = repo;
        _session = session;
    }

    public Task<ProfilMahasiswa?> GetProfilSayaAsync(CancellationToken ct = default)
    {
        var user = _session.RequireRole(UserRole.Mahasiswa);
        return _repo.GetByUserIdAsync(user.UserId, ct);
    }

    public async Task<ProfilMahasiswa> SimpanProfilSayaAsync(ProfilInput input, CancellationToken ct = default)
    {
        var user = _session.RequireRole(UserRole.Mahasiswa);
        var profil = Validators.ValidasiProfil(input).GetOrThrow();
        profil.UserId = user.UserId; // UserId selalu dari sesi, bukan dari input.

        if (await _repo.NimDipakaiAsync(profil.NIM, user.UserId, ct))
            throw new ValidasiException("Nim", "NIM sudah terdaftar pada akun lain.");

        try
        {
            await _repo.UpsertAsync(profil, ct);
        }
        catch (DataSudahAdaException)
        {
            throw new ValidasiException("Nim", "NIM sudah terdaftar pada akun lain.");
        }

        return await _repo.GetByUserIdAsync(user.UserId, ct) ?? profil;
    }
}

public sealed class BeasiswaService
{
    private readonly IBeasiswaRepository _repo;
    private readonly IPenyelenggaraRepository _penyelenggara;
    private readonly ISessionContext _session;
    private readonly IClock _clock;

    public BeasiswaService(IBeasiswaRepository repo, IPenyelenggaraRepository penyelenggara, ISessionContext session, IClock clock)
    {
        _repo = repo;
        _penyelenggara = penyelenggara;
        _session = session;
        _clock = clock;
    }

    public Task<IReadOnlyList<Beasiswa>> CariAsync(BeasiswaFilter filter, CancellationToken ct = default)
    {
        _session.RequireUser();
        return _repo.SearchAsync(filter, _clock.Today, ct);
    }

    public async Task<Beasiswa> GetDetailAsync(int beasiswaId, CancellationToken ct = default)
    {
        var user = _session.RequireUser();
        var b = await _repo.GetByIdAsync(beasiswaId, ct);
        // Mahasiswa tidak dapat membuka beasiswa nonaktif.
        if (b is null || (!b.IsActive && !user.IsAdmin)) throw new DataTidakDitemukanException("Beasiswa tidak ditemukan atau sudah dinonaktifkan.");
        return b;
    }

    public Task<IReadOnlyList<Penyelenggara>> GetPenyelenggaraAsync(CancellationToken ct = default)
    {
        _session.RequireUser();
        return _penyelenggara.GetAllAsync(ct);
    }

    public Task<IReadOnlyList<Beasiswa>> GetTenggatTerdekatAsync(int jumlah, CancellationToken ct = default)
    {
        _session.RequireUser();
        return _repo.GetTenggatTerdekatAsync(_clock.Today, jumlah, ct);
    }
}

public sealed record HasilRekomendasi(
    IReadOnlyList<HasilKecocokan> Items,
    ProfilMahasiswa? Profil,
    IReadOnlyList<string> KolomBelumDiisi)
{
    public bool ProfilBelumAda => Profil is null;
    public bool ProfilBelumLengkap => Profil is null || KolomBelumDiisi.Count > 0;
}

public sealed class RekomendasiService
{
    private readonly IBeasiswaRepository _beasiswa;
    private readonly IProfilRepository _profil;
    private readonly ISessionContext _session;
    private readonly RekomendasiEngine _engine;
    private readonly IClock _clock;

    public RekomendasiService(IBeasiswaRepository beasiswa, IProfilRepository profil, ISessionContext session,
        RekomendasiEngine engine, IClock clock)
    {
        _beasiswa = beasiswa;
        _profil = profil;
        _session = session;
        _engine = engine;
        _clock = clock;
    }

    public RekomendasiOptions Options => _engine.Options;

    public async Task<HasilRekomendasi> GetRekomendasiAsync(CancellationToken ct = default)
    {
        var user = _session.RequireRole(UserRole.Mahasiswa);
        var profil = await _profil.GetByUserIdAsync(user.UserId, ct);
        var daftar = await _beasiswa.GetAktifBelumTutupAsync(_clock.Today, ct);
        var items = profil is null ? [] : _engine.Rekomendasikan(profil, daftar, _clock.Today);
        return new HasilRekomendasi(items, profil, profil?.KolomBelumDiisi() ?? []);
    }

    /// <summary>Evaluasi untuk daftar hasil pencarian / tersimpan. Profil dibaca sekali.</summary>
    public async Task<IReadOnlyDictionary<int, HasilKecocokan>> EvaluasiAsync(IEnumerable<Beasiswa> daftar, CancellationToken ct = default)
    {
        var user = _session.RequireRole(UserRole.Mahasiswa);
        var profil = await _profil.GetByUserIdAsync(user.UserId, ct);
        var hariIni = _clock.Today;
        return daftar.ToDictionary(b => b.BeasiswaId, b => _engine.Evaluasi(profil, b, hariIni));
    }

    public async Task<(HasilKecocokan Hasil, ProfilMahasiswa? Profil)> EvaluasiSatuAsync(Beasiswa beasiswa, CancellationToken ct = default)
    {
        var user = _session.RequireRole(UserRole.Mahasiswa);
        var profil = await _profil.GetByUserIdAsync(user.UserId, ct);
        return (_engine.Evaluasi(profil, beasiswa, _clock.Today), profil);
    }
}

public sealed class BookmarkService
{
    private readonly IBookmarkRepository _repo;
    private readonly IBeasiswaRepository _beasiswa;
    private readonly ISessionContext _session;

    public BookmarkService(IBookmarkRepository repo, IBeasiswaRepository beasiswa, ISessionContext session)
    {
        _repo = repo;
        _beasiswa = beasiswa;
        _session = session;
    }

    public Task<IReadOnlyList<BeasiswaTersimpanItem>> GetTersimpanAsync(CancellationToken ct = default)
    {
        var user = _session.RequireRole(UserRole.Mahasiswa);
        return _repo.GetByUserAsync(user.UserId, ct);
    }

    public Task<IReadOnlySet<int>> GetIdTersimpanAsync(CancellationToken ct = default)
    {
        var user = _session.RequireRole(UserRole.Mahasiswa);
        return _repo.GetIdsByUserAsync(user.UserId, ct);
    }

    public async Task SimpanAsync(int beasiswaId, CancellationToken ct = default)
    {
        var user = _session.RequireRole(UserRole.Mahasiswa);
        var b = await _beasiswa.GetByIdAsync(beasiswaId, ct);
        if (b is null || !b.IsActive) throw new DataTidakDitemukanException("Beasiswa tidak ditemukan atau sudah dinonaktifkan.");
        try
        {
            await _repo.AddAsync(user.UserId, beasiswaId, ct);
        }
        catch (DataSudahAdaException)
        {
            // Sudah tersimpan (misal klik ganda) — anggap berhasil.
        }
    }

    public Task HapusAsync(int beasiswaId, CancellationToken ct = default)
    {
        var user = _session.RequireRole(UserRole.Mahasiswa);
        return _repo.RemoveAsync(user.UserId, beasiswaId, ct);
    }
}

/// <summary>Operasi data master; setiap metode memeriksa peran Admin.</summary>
public sealed class AdminBeasiswaService
{
    private readonly IBeasiswaRepository _beasiswa;
    private readonly IPenyelenggaraRepository _penyelenggara;
    private readonly ISessionContext _session;

    public AdminBeasiswaService(IBeasiswaRepository beasiswa, IPenyelenggaraRepository penyelenggara, ISessionContext session)
    {
        _beasiswa = beasiswa;
        _penyelenggara = penyelenggara;
        _session = session;
    }

    public Task<IReadOnlyList<Beasiswa>> GetSemuaAsync(string? kata, CancellationToken ct = default)
    {
        _session.RequireRole(UserRole.Admin);
        return _beasiswa.GetAllForAdminAsync(kata, ct);
    }

    public async Task<int> SimpanBeasiswaAsync(BeasiswaInput input, CancellationToken ct = default)
    {
        _session.RequireRole(UserRole.Admin);
        var b = Validators.ValidasiBeasiswa(input).GetOrThrow();
        try
        {
            if (b.BeasiswaId == 0) return await _beasiswa.InsertAsync(b, ct);
            await _beasiswa.UpdateAsync(b, ct);
            return b.BeasiswaId;
        }
        catch (DataSudahAdaException)
        {
            throw new ValidasiException("Nama", "Beasiswa dengan nama ini sudah ada untuk penyelenggara yang sama.");
        }
    }

    public Task SetAktifAsync(int beasiswaId, bool aktif, CancellationToken ct = default)
    {
        _session.RequireRole(UserRole.Admin);
        return _beasiswa.SetActiveAsync(beasiswaId, aktif, ct);
    }

    public Task HapusBeasiswaAsync(int beasiswaId, CancellationToken ct = default)
    {
        _session.RequireRole(UserRole.Admin);
        return _beasiswa.DeleteAsync(beasiswaId, ct);
    }

    public Task<IReadOnlyList<Penyelenggara>> GetPenyelenggaraAsync(CancellationToken ct = default)
    {
        _session.RequireRole(UserRole.Admin);
        return _penyelenggara.GetAllAsync(ct);
    }

    public async Task SimpanPenyelenggaraAsync(PenyelenggaraInput input, CancellationToken ct = default)
    {
        _session.RequireRole(UserRole.Admin);
        var p = Validators.ValidasiPenyelenggara(input).GetOrThrow();
        try
        {
            if (p.PenyelenggaraId == 0) await _penyelenggara.InsertAsync(p, ct);
            else await _penyelenggara.UpdateAsync(p, ct);
        }
        catch (DataSudahAdaException)
        {
            throw new ValidasiException("PenyelenggaraNama", "Nama penyelenggara sudah ada.");
        }
    }

    public async Task HapusPenyelenggaraAsync(int penyelenggaraId, CancellationToken ct = default)
    {
        _session.RequireRole(UserRole.Admin);
        try
        {
            await _penyelenggara.DeleteAsync(penyelenggaraId, ct);
        }
        catch (DataMasihDipakaiException ex)
        {
            throw new DataMasihDipakaiException("Penyelenggara masih memiliki beasiswa. Hapus atau pindahkan beasiswanya terlebih dahulu.", ex);
        }
    }
}

public sealed record DashboardMahasiswa(
    int TotalAktif,
    int CocokUntukSaya,
    int Tersimpan,
    int TenggatDekat,
    IReadOnlyList<HasilKecocokan> RekomendasiTeratas,
    IReadOnlyList<Beasiswa> TenggatTerdekat,
    bool ProfilBelumAda,
    IReadOnlyList<string> KolomBelumDiisi);

public sealed record DashboardAdmin(
    StatistikAdmin Statistik,
    IReadOnlyList<Beasiswa> TenggatTerdekat,
    IReadOnlyList<JumlahPerBeasiswa> PalingBanyakDisimpan);

/// <summary>Semua angka dashboard dihitung dari database dan engine, bukan angka statis (FR-13).</summary>
public sealed class DashboardService
{
    private readonly IBeasiswaRepository _beasiswa;
    private readonly IProfilRepository _profil;
    private readonly IBookmarkRepository _bookmark;
    private readonly ISessionContext _session;
    private readonly RekomendasiEngine _engine;
    private readonly IClock _clock;

    public DashboardService(IBeasiswaRepository beasiswa, IProfilRepository profil, IBookmarkRepository bookmark,
        ISessionContext session, RekomendasiEngine engine, IClock clock)
    {
        _beasiswa = beasiswa;
        _profil = profil;
        _bookmark = bookmark;
        _session = session;
        _engine = engine;
        _clock = clock;
    }

    public async Task<DashboardMahasiswa> GetDashboardMahasiswaAsync(CancellationToken ct = default)
    {
        var user = _session.RequireRole(UserRole.Mahasiswa);
        var hariIni = _clock.Today;

        var aktif = await _beasiswa.GetAktifBelumTutupAsync(hariIni, ct);
        var profil = await _profil.GetByUserIdAsync(user.UserId, ct);
        var tersimpan = await _bookmark.GetIdsByUserAsync(user.UserId, ct);

        var rekomendasi = profil is null ? [] : _engine.Rekomendasikan(profil, aktif, hariIni);
        int batas = _engine.Options.HariTenggatDekat;
        int tenggatDekat = aktif.Count(b => b.SisaHari(hariIni) <= batas);

        var terdekat = aktif.OrderBy(b => b.TanggalTutup).ThenBy(b => b.Nama).Take(5).ToList();

        return new DashboardMahasiswa(
            aktif.Count,
            rekomendasi.Count,
            tersimpan.Count,
            tenggatDekat,
            rekomendasi.Take(5).ToList(),
            terdekat,
            profil is null,
            profil?.KolomBelumDiisi() ?? []);
    }

    public async Task<DashboardAdmin> GetDashboardAdminAsync(CancellationToken ct = default)
    {
        _session.RequireRole(UserRole.Admin);
        var hariIni = _clock.Today;
        var statistik = await _beasiswa.GetStatistikAdminAsync(hariIni, _engine.Options.HariTenggatDekat, ct);
        var terdekat = await _beasiswa.GetTenggatTerdekatAsync(hariIni, 5, ct);
        var populer = await _bookmark.GetPalingBanyakDisimpanAsync(5, ct);
        return new DashboardAdmin(statistik, terdekat, populer);
    }
}
