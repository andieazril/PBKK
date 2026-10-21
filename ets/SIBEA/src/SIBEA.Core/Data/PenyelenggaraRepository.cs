using System.Data;
using SIBEA.Core.Abstractions;
using SIBEA.Core.Exceptions;
using SIBEA.Core.Models;

namespace SIBEA.Core.Data;

public sealed class PenyelenggaraRepository : RepositoryBase, IPenyelenggaraRepository
{
    public PenyelenggaraRepository(IDbConnectionFactory factory) : base(factory) { }

    public Task<IReadOnlyList<Penyelenggara>> GetAllAsync(CancellationToken ct = default) =>
        WithConnectionAsync<IReadOnlyList<Penyelenggara>>(async conn =>
        {
            const string sql = """
                SELECT p.PenyelenggaraId, p.Nama, p.Kategori,
                       (SELECT COUNT(1) FROM dbo.Beasiswa b WHERE b.PenyelenggaraId = p.PenyelenggaraId) AS JumlahBeasiswa
                FROM dbo.Penyelenggara p
                ORDER BY p.Nama;
                """;
            await using var cmd = Cmd(conn, sql);
            await using var r = await cmd.ExecuteReaderAsync(ct);
            var list = new List<Penyelenggara>();
            while (await r.ReadAsync(ct))
            {
                list.Add(new Penyelenggara
                {
                    PenyelenggaraId = r.Int("PenyelenggaraId"),
                    Nama = r.Str("Nama"),
                    Kategori = r.Str("Kategori"),
                    JumlahBeasiswa = r.Int("JumlahBeasiswa")
                });
            }
            return list;
        }, ct);

    public Task<int> InsertAsync(Penyelenggara p, CancellationToken ct = default) =>
        WithConnectionAsync(async conn =>
        {
            await using var cmd = Cmd(conn, """
                INSERT INTO dbo.Penyelenggara (Nama, Kategori) OUTPUT INSERTED.PenyelenggaraId VALUES (@nama, @kategori);
                """)
                .P("@nama", SqlDbType.NVarChar, p.Nama, 150)
                .P("@kategori", SqlDbType.NVarChar, p.Kategori, 30);
            return Convert.ToInt32(await cmd.ExecuteScalarAsync(ct));
        }, ct);

    public Task UpdateAsync(Penyelenggara p, CancellationToken ct = default) =>
        WithConnectionAsync(async conn =>
        {
            await using var cmd = Cmd(conn, "UPDATE dbo.Penyelenggara SET Nama = @nama, Kategori = @kategori WHERE PenyelenggaraId = @id;")
                .P("@nama", SqlDbType.NVarChar, p.Nama, 150)
                .P("@kategori", SqlDbType.NVarChar, p.Kategori, 30)
                .P("@id", SqlDbType.Int, p.PenyelenggaraId);
            if (await cmd.ExecuteNonQueryAsync(ct) == 0) throw new DataTidakDitemukanException();
        }, ct);

    public Task DeleteAsync(int penyelenggaraId, CancellationToken ct = default) =>
        WithConnectionAsync(async conn =>
        {
            await using var cmd = Cmd(conn, "DELETE FROM dbo.Penyelenggara WHERE PenyelenggaraId = @id;")
                .P("@id", SqlDbType.Int, penyelenggaraId);
            if (await cmd.ExecuteNonQueryAsync(ct) == 0) throw new DataTidakDitemukanException();
        }, ct);
}
