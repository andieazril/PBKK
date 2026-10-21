using System.Data;
using SIBEA.Core.Abstractions;
using SIBEA.Core.Models;

namespace SIBEA.Core.Data;

/// <summary>Semua query profil dibatasi UserId pemilik (NFR-04).</summary>
public sealed class ProfilRepository : RepositoryBase, IProfilRepository
{
    public ProfilRepository(IDbConnectionFactory factory) : base(factory) { }

    public Task<ProfilMahasiswa?> GetByUserIdAsync(int userId, CancellationToken ct = default) =>
        WithConnectionAsync(async conn =>
        {
            const string sql = """
                SELECT ProfilId, UserId, NIM, ProgramStudi, Bidang, Jenjang, Semester, IPK,
                       RentangPenghasilan, Prestasi, UpdatedAt
                FROM dbo.ProfilMahasiswa
                WHERE UserId = @userId;
                """;
            await using var cmd = Cmd(conn, sql).P("@userId", SqlDbType.Int, userId);
            await using var r = await cmd.ExecuteReaderAsync(ct);
            if (!await r.ReadAsync(ct)) return null;
            return new ProfilMahasiswa
            {
                ProfilId = r.Int("ProfilId"),
                UserId = r.Int("UserId"),
                NIM = r.Str("NIM"),
                ProgramStudi = r.Str("ProgramStudi"),
                Bidang = r.StrOrNull("Bidang"),
                Jenjang = r.Str("Jenjang"),
                Semester = r.Int("Semester"),
                IPK = r.Dec("IPK"),
                RentangPenghasilan = r.IntOrNull("RentangPenghasilan"),
                Prestasi = r.StrOrNull("Prestasi"),
                UpdatedAt = r.Date("UpdatedAt")
            };
        }, ct);

    public Task<bool> NimDipakaiAsync(string nim, int kecualiUserId, CancellationToken ct = default) =>
        WithConnectionAsync(async conn =>
        {
            await using var cmd = Cmd(conn, "SELECT COUNT(1) FROM dbo.ProfilMahasiswa WHERE NIM = @nim AND UserId <> @userId;")
                .P("@nim", SqlDbType.NVarChar, nim, 20)
                .P("@userId", SqlDbType.Int, kecualiUserId);
            return Convert.ToInt32(await cmd.ExecuteScalarAsync(ct)) > 0;
        }, ct);

    public Task UpsertAsync(ProfilMahasiswa profil, CancellationToken ct = default) =>
        InTransactionAsync(async (conn, tx) =>
        {
            const string sql = """
                UPDATE dbo.ProfilMahasiswa WITH (UPDLOCK, SERIALIZABLE)
                SET NIM = @nim, ProgramStudi = @prodi, Bidang = @bidang, Jenjang = @jenjang,
                    Semester = @semester, IPK = @ipk, RentangPenghasilan = @penghasilan,
                    Prestasi = @prestasi, UpdatedAt = SYSDATETIME()
                WHERE UserId = @userId;

                IF @@ROWCOUNT = 0
                    INSERT INTO dbo.ProfilMahasiswa
                        (UserId, NIM, ProgramStudi, Bidang, Jenjang, Semester, IPK, RentangPenghasilan, Prestasi)
                    VALUES (@userId, @nim, @prodi, @bidang, @jenjang, @semester, @ipk, @penghasilan, @prestasi);
                """;
            await using var cmd = Cmd(conn, sql, tx)
                .P("@userId", SqlDbType.Int, profil.UserId)
                .P("@nim", SqlDbType.NVarChar, profil.NIM, 20)
                .P("@prodi", SqlDbType.NVarChar, profil.ProgramStudi, 100)
                .P("@bidang", SqlDbType.NVarChar, profil.Bidang, 50)
                .P("@jenjang", SqlDbType.NVarChar, profil.Jenjang, 5)
                .P("@semester", SqlDbType.TinyInt, (byte)profil.Semester)
                .P("@penghasilan", SqlDbType.TinyInt, profil.RentangPenghasilan is int r ? (byte)r : null)
                .P("@prestasi", SqlDbType.NVarChar, profil.Prestasi, 500);
            var ipk = cmd.Parameters.Add("@ipk", SqlDbType.Decimal);
            ipk.Precision = 3;
            ipk.Scale = 2;
            ipk.Value = profil.IPK;
            await cmd.ExecuteNonQueryAsync(ct);
            return 0;
        }, ct);
}
