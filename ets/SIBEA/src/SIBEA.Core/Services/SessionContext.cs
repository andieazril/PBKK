using SIBEA.Core.Abstractions;
using SIBEA.Core.Exceptions;
using SIBEA.Core.Models;

namespace SIBEA.Core.Services;

public sealed class SessionContext : ISessionContext
{
    public SessionUser? CurrentUser { get; private set; }
    public bool IsAuthenticated => CurrentUser is not null;
    public event EventHandler? Changed;

    public void SignIn(SessionUser user)
    {
        CurrentUser = user;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void SignOut()
    {
        CurrentUser = null;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}

/// <summary>Pemeriksaan otorisasi di lapisan service (PRD §17: hak akses bukan hanya di UI).</summary>
public static class SessionGuard
{
    public static SessionUser RequireUser(this ISessionContext session) =>
        session.CurrentUser ?? throw new AksesDitolakException("Sesi berakhir. Silakan masuk kembali.");

    public static SessionUser RequireRole(this ISessionContext session, UserRole role)
    {
        var user = session.RequireUser();
        if (user.Role != role)
            throw new AksesDitolakException(role == UserRole.Admin
                ? "Akses ditolak. Fitur ini hanya untuk admin."
                : "Akses ditolak. Fitur ini hanya untuk mahasiswa.");
        return user;
    }
}
