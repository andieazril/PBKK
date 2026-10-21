using SIBEA.Core.Models;

namespace SIBEA.Core.Abstractions;

public interface IClock
{
    DateTime Today { get; }
}

public sealed class SystemClock : IClock
{
    public DateTime Today => DateTime.Today;
}

public interface IAppLogger
{
    void Info(string message);
    void Error(string message, Exception? exception = null);
}

public interface ISessionContext
{
    SessionUser? CurrentUser { get; }
    bool IsAuthenticated { get; }
    void SignIn(SessionUser user);
    void SignOut();
    event EventHandler? Changed;
}

public interface IUserRepository
{
    Task<User?> GetByUsernameAsync(string username, CancellationToken ct = default);
    Task<User?> GetByIdAsync(int userId, CancellationToken ct = default);
    Task<bool> UsernameExistsAsync(string username, CancellationToken ct = default);
    Task<int> CreateAsync(User user, CancellationToken ct = default);
    Task UpdatePasswordAsync(int userId, string passwordHash, CancellationToken ct = default);
}

public interface IProfilRepository
{
    Task<ProfilMahasiswa?> GetByUserIdAsync(int userId, CancellationToken ct = default);
    Task<bool> NimDipakaiAsync(string nim, int kecualiUserId, CancellationToken ct = default);
    Task UpsertAsync(ProfilMahasiswa profil, CancellationToken ct = default);
}

public interface IPenyelenggaraRepository
{
    Task<IReadOnlyList<Penyelenggara>> GetAllAsync(CancellationToken ct = default);
    Task<int> InsertAsync(Penyelenggara p, CancellationToken ct = default);
    Task UpdateAsync(Penyelenggara p, CancellationToken ct = default);
    Task DeleteAsync(int penyelenggaraId, CancellationToken ct = default);
}

public interface IBeasiswaRepository
{
    /// <summary>Beasiswa aktif sesuai filter, lengkap dengan persyaratan.</summary>
    Task<IReadOnlyList<Beasiswa>> SearchAsync(BeasiswaFilter filter, DateTime hariIni, CancellationToken ct = default);

    /// <summary>Beasiswa aktif yang belum lewat tenggat, lengkap dengan persyaratan (bahan rekomendasi).</summary>
    Task<IReadOnlyList<Beasiswa>> GetAktifBelumTutupAsync(DateTime hariIni, CancellationToken ct = default);

    Task<Beasiswa?> GetByIdAsync(int beasiswaId, CancellationToken ct = default);

    /// <summary>Semua beasiswa (aktif dan nonaktif) untuk halaman admin.</summary>
    Task<IReadOnlyList<Beasiswa>> GetAllForAdminAsync(string? kata, CancellationToken ct = default);

    Task<IReadOnlyList<Beasiswa>> GetTenggatTerdekatAsync(DateTime hariIni, int jumlah, CancellationToken ct = default);

    Task<int> InsertAsync(Beasiswa beasiswa, CancellationToken ct = default);
    Task UpdateAsync(Beasiswa beasiswa, CancellationToken ct = default);
    Task SetActiveAsync(int beasiswaId, bool isActive, CancellationToken ct = default);
    Task DeleteAsync(int beasiswaId, CancellationToken ct = default);

    Task<StatistikAdmin> GetStatistikAdminAsync(DateTime hariIni, int hariTenggatDekat, CancellationToken ct = default);
}

public interface IBookmarkRepository
{
    Task<IReadOnlyList<BeasiswaTersimpanItem>> GetByUserAsync(int userId, CancellationToken ct = default);
    Task<IReadOnlySet<int>> GetIdsByUserAsync(int userId, CancellationToken ct = default);
    Task AddAsync(int userId, int beasiswaId, CancellationToken ct = default);
    Task RemoveAsync(int userId, int beasiswaId, CancellationToken ct = default);
    Task<IReadOnlyList<JumlahPerBeasiswa>> GetPalingBanyakDisimpanAsync(int jumlah, CancellationToken ct = default);
}
