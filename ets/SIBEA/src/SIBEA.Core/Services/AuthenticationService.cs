using SIBEA.Core.Abstractions;
using SIBEA.Core.Exceptions;
using SIBEA.Core.Models;
using SIBEA.Core.Security;
using SIBEA.Core.Validation;

namespace SIBEA.Core.Services;

public sealed class AuthenticationService
{
    private const string PesanGagal = "Username atau password salah.";

    private readonly IUserRepository _users;
    private readonly IPasswordHasher _hasher;
    private readonly ISessionContext _session;
    private readonly Lazy<string> _dummyHash;

    public AuthenticationService(IUserRepository users, IPasswordHasher hasher, ISessionContext session)
    {
        _users = users;
        _hasher = hasher;
        _session = session;
        _dummyHash = new Lazy<string>(() => _hasher.Hash(Guid.NewGuid().ToString()));
    }

    public async Task<SessionUser> LoginAsync(string? username, string? password, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
            throw new AutentikasiGagalException("Username dan password wajib diisi.");

        var user = await _users.GetByUsernameAsync(username.Trim(), ct);

        // Tetap menjalankan verifikasi hash walau user tidak ada agar waktu respons serupa.
        bool cocok = _hasher.Verify(password, user?.PasswordHash ?? _dummyHash.Value);
        if (user is null || !cocok) throw new AutentikasiGagalException(PesanGagal);
        if (!user.IsActive) throw new AutentikasiGagalException("Akun Anda nonaktif. Hubungi admin kemahasiswaan.");

        var sessionUser = new SessionUser(user.UserId, user.Username, user.Nama, user.Role);
        _session.SignIn(sessionUser);
        return sessionUser;
    }

    /// <summary>Registrasi mandiri hanya membuat akun berperan Mahasiswa.</summary>
    public async Task RegisterAsync(RegistrasiInput input, CancellationToken ct = default)
    {
        var errors = Validators.ValidasiRegistrasi(input);
        if (errors.Count > 0) throw new ValidasiException(errors);

        var username = input.Username!.Trim();
        if (await _users.UsernameExistsAsync(username, ct))
            throw new ValidasiException("Username", "Username sudah digunakan.");

        try
        {
            await _users.CreateAsync(new User
            {
                Username = username,
                Nama = input.Nama!.Trim(),
                PasswordHash = _hasher.Hash(input.Password!),
                Role = UserRole.Mahasiswa,
                IsActive = true
            }, ct);
        }
        catch (DataSudahAdaException)
        {
            throw new ValidasiException("Username", "Username sudah digunakan.");
        }
    }

    public void Logout() => _session.SignOut();

    public async Task ChangePasswordAsync(string? passwordLama, string? passwordBaru, string? konfirmasi, CancellationToken ct = default)
    {
        var sesi = _session.RequireUser();
        var errors = new Dictionary<string, string>();
        if (string.IsNullOrEmpty(passwordLama)) errors["PasswordLama"] = "Password lama wajib diisi.";
        if (Validators.ValidasiPasswordBaru(passwordBaru) is { } p) errors["PasswordBaru"] = p;
        if (passwordBaru != konfirmasi) errors["KonfirmasiPassword"] = "Konfirmasi password tidak sama.";
        if (errors.Count > 0) throw new ValidasiException(errors);

        var user = await _users.GetByIdAsync(sesi.UserId, ct) ?? throw new DataTidakDitemukanException();
        if (!_hasher.Verify(passwordLama!, user.PasswordHash))
            throw new ValidasiException("PasswordLama", "Password lama salah.");

        await _users.UpdatePasswordAsync(user.UserId, _hasher.Hash(passwordBaru!), ct);
    }
}
