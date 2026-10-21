using System.Data;
using SIBEA.Core.Abstractions;
using SIBEA.Core.Models;

namespace SIBEA.Core.Data;

public sealed class BookmarkRepository : RepositoryBase, IBookmarkRepository
{
    public BookmarkRepository(IDbConnectionFactory factory) : base(factory) { }

    public Task<IReadOnlyList<BeasiswaTersimpanItem>> GetByUserAsync(int userId, CancellationToken ct = default) =>
        WithConnectionAsync<IReadOnlyList<BeasiswaTersimpanItem>>(async conn =>
        {
            var sql = BeasiswaRepository.SelectBeasiswa.Replace("SELECT b.BeasiswaId", "SELECT t.TanggalSimpan, b.BeasiswaId") + """

                INNER JOIN dbo.BeasiswaTersimpan t ON t.BeasiswaId = b.BeasiswaId
                WHERE t.UserId = @userId
                ORDER BY b.TanggalTutup, b.Nama;
                """;
            await using var cmd = Cmd(conn, sql).P("@userId", SqlDbType.Int, userId);
            var hasil = new List<BeasiswaTersimpanItem>();
            await using (var r = await cmd.ExecuteReaderAsync(ct))
            {
                while (await r.ReadAsync(ct))
                {
                    hasil.Add(new BeasiswaTersimpanItem
                    {
                        Beasiswa = BeasiswaRepository.MapBeasiswa(r),
                        TanggalSimpan = r.Date("TanggalSimpan")
                    });
                }
            }
            await BeasiswaRepository.LoadPersyaratanAsync(conn, hasil.Select(h => h.Beasiswa).ToList(), ct);
            return hasil;
        }, ct);

    public Task<IReadOnlySet<int>> GetIdsByUserAsync(int userId, CancellationToken ct = default) =>
        WithConnectionAsync<IReadOnlySet<int>>(async conn =>
        {
            await using var cmd = Cmd(conn, "SELECT BeasiswaId FROM dbo.BeasiswaTersimpan WHERE UserId = @userId;")
                .P("@userId", SqlDbType.Int, userId);
            var set = new HashSet<int>();
            await using var r = await cmd.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct)) set.Add(r.GetInt32(0));
            return set;
        }, ct);

    public Task AddAsync(int userId, int beasiswaId, CancellationToken ct = default) =>
        WithConnectionAsync(async conn =>
        {
            const string sql = """
                IF NOT EXISTS (SELECT 1 FROM dbo.BeasiswaTersimpan WHERE UserId = @userId AND BeasiswaId = @beasiswaId)
                    INSERT INTO dbo.BeasiswaTersimpan (UserId, BeasiswaId) VALUES (@userId, @beasiswaId);
                """;
            await using var cmd = Cmd(conn, sql)
                .P("@userId", SqlDbType.Int, userId)
                .P("@beasiswaId", SqlDbType.Int, beasiswaId);
            await cmd.ExecuteNonQueryAsync(ct);
        }, ct);

    public Task RemoveAsync(int userId, int beasiswaId, CancellationToken ct = default) =>
        WithConnectionAsync(async conn =>
        {
            await using var cmd = Cmd(conn, "DELETE FROM dbo.BeasiswaTersimpan WHERE UserId = @userId AND BeasiswaId = @beasiswaId;")
                .P("@userId", SqlDbType.Int, userId)
                .P("@beasiswaId", SqlDbType.Int, beasiswaId);
            await cmd.ExecuteNonQueryAsync(ct);
        }, ct);

    public Task<IReadOnlyList<JumlahPerBeasiswa>> GetPalingBanyakDisimpanAsync(int jumlah, CancellationToken ct = default) =>
        WithConnectionAsync<IReadOnlyList<JumlahPerBeasiswa>>(async conn =>
        {
            // Hanya angka agregat; tidak ada data pribadi mahasiswa yang dikembalikan (NFR-04).
            const string sql = """
                SELECT TOP (@take) b.BeasiswaId, b.Nama, COUNT(1) AS Jumlah
                FROM dbo.BeasiswaTersimpan t
                INNER JOIN dbo.Beasiswa b ON b.BeasiswaId = t.BeasiswaId
                GROUP BY b.BeasiswaId, b.Nama
                ORDER BY Jumlah DESC, b.Nama;
                """;
            await using var cmd = Cmd(conn, sql).P("@take", SqlDbType.Int, jumlah);
            var list = new List<JumlahPerBeasiswa>();
            await using var r = await cmd.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct))
                list.Add(new JumlahPerBeasiswa(r.Int("BeasiswaId"), r.Str("Nama"), r.Int("Jumlah")));
            return list;
        }, ct);
}
