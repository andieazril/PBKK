using System.Data;
using Microsoft.Data.SqlClient;
using SIBEA.Core.Abstractions;
using SIBEA.Core.Models;

namespace SIBEA.Core.Data;

public sealed class UserRepository : RepositoryBase, IUserRepository
{
    private const string SelectUser =
        "SELECT UserId, Username, PasswordHash, Nama, Role, IsActive, CreatedAt FROM dbo.Users ";

    public UserRepository(IDbConnectionFactory factory) : base(factory) { }

    public Task<User?> GetByUsernameAsync(string username, CancellationToken ct = default) =>
        WithConnectionAsync(async conn =>
        {
            await using var cmd = Cmd(conn, SelectUser + "WHERE Username = @username;")
                .P("@username", SqlDbType.NVarChar, username, 50);
            await using var r = await cmd.ExecuteReaderAsync(ct);
            return await r.ReadAsync(ct) ? Map(r) : null;
        }, ct);

    public Task<User?> GetByIdAsync(int userId, CancellationToken ct = default) =>
        WithConnectionAsync(async conn =>
        {
            await using var cmd = Cmd(conn, SelectUser + "WHERE UserId = @id;")
                .P("@id", SqlDbType.Int, userId);
            await using var r = await cmd.ExecuteReaderAsync(ct);
            return await r.ReadAsync(ct) ? Map(r) : null;
        }, ct);

    public Task<bool> UsernameExistsAsync(string username, CancellationToken ct = default) =>
        WithConnectionAsync(async conn =>
        {
            await using var cmd = Cmd(conn, "SELECT COUNT(1) FROM dbo.Users WHERE Username = @username;")
                .P("@username", SqlDbType.NVarChar, username, 50);
            return Convert.ToInt32(await cmd.ExecuteScalarAsync(ct)) > 0;
        }, ct);

    public Task<int> CreateAsync(User user, CancellationToken ct = default) =>
        WithConnectionAsync(async conn =>
        {
            const string sql = """
                INSERT INTO dbo.Users (Username, PasswordHash, Nama, Role, IsActive)
                OUTPUT INSERTED.UserId
                VALUES (@username, @hash, @nama, @role, @active);
                """;
            await using var cmd = Cmd(conn, sql)
                .P("@username", SqlDbType.NVarChar, user.Username, 50)
                .P("@hash", SqlDbType.NVarChar, user.PasswordHash, 256)
                .P("@nama", SqlDbType.NVarChar, user.Nama, 100)
                .P("@role", SqlDbType.NVarChar, user.Role.ToString(), 20)
                .P("@active", SqlDbType.Bit, user.IsActive);
            return Convert.ToInt32(await cmd.ExecuteScalarAsync(ct));
        }, ct);

    public Task UpdatePasswordAsync(int userId, string passwordHash, CancellationToken ct = default) =>
        WithConnectionAsync(async conn =>
        {
            await using var cmd = Cmd(conn, "UPDATE dbo.Users SET PasswordHash = @hash WHERE UserId = @id;")
                .P("@hash", SqlDbType.NVarChar, passwordHash, 256)
                .P("@id", SqlDbType.Int, userId);
            await cmd.ExecuteNonQueryAsync(ct);
        }, ct);

    private static User Map(SqlDataReader r) => new()
    {
        UserId = r.Int("UserId"),
        Username = r.Str("Username"),
        PasswordHash = r.Str("PasswordHash"),
        Nama = r.Str("Nama"),
        Role = Enum.TryParse<UserRole>(r.Str("Role"), true, out var role) ? role : UserRole.Mahasiswa,
        IsActive = r.Bool("IsActive"),
        CreatedAt = r.Date("CreatedAt")
    };
}
