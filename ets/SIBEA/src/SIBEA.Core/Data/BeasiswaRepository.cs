using System.Data;
using System.Text;
using Microsoft.Data.SqlClient;
using SIBEA.Core.Abstractions;
using SIBEA.Core.Exceptions;
using SIBEA.Core.Models;

namespace SIBEA.Core.Data;

public sealed class BeasiswaRepository : RepositoryBase, IBeasiswaRepository
{
    internal const string SelectBeasiswa = """
        SELECT b.BeasiswaId, b.Nama, b.PenyelenggaraId, p.Nama AS PenyelenggaraNama, p.Kategori AS PenyelenggaraKategori,
               b.Jenjang, b.Jenis, b.Deskripsi, b.Benefit, b.TanggalBuka, b.TanggalTutup, b.TautanResmi, b.IsActive
        FROM dbo.Beasiswa b
        INNER JOIN dbo.Penyelenggara p ON p.PenyelenggaraId = b.PenyelenggaraId
        """;

    public BeasiswaRepository(IDbConnectionFactory factory) : base(factory) { }

    public Task<IReadOnlyList<Beasiswa>> SearchAsync(BeasiswaFilter filter, DateTime hariIni, CancellationToken ct = default) =>
        WithConnectionAsync<IReadOnlyList<Beasiswa>>(async conn =>
        {
            // Kolom dibandingkan dengan collation CI_AI sehingga pencarian tidak case-sensitive (FR-06).
            const string sql = SelectBeasiswa + """

                WHERE b.IsActive = 1
                  AND (@kata IS NULL
                       OR b.Nama COLLATE Latin1_General_CI_AI LIKE @kata ESCAPE '\'
                       OR p.Nama COLLATE Latin1_General_CI_AI LIKE @kata ESCAPE '\')
                  AND (@jenjang IS NULL OR ';' + b.Jenjang + ';' LIKE '%;' + @jenjang + ';%')
                  AND (@jenis IS NULL OR b.Jenis = @jenis)
                  AND (@penyelenggaraId IS NULL OR b.PenyelenggaraId = @penyelenggaraId)
                  AND (@termasukTutup = 1 OR b.TanggalTutup >= @hariIni)
                  AND (@batasTanggal IS NULL OR (b.TanggalTutup >= @hariIni AND b.TanggalTutup <= @batasTanggal))
                ORDER BY b.TanggalTutup, b.Nama;
                """;

            string? kata = string.IsNullOrWhiteSpace(filter.Kata)
                ? null
                : "%" + SqlCommandExtensions.EscapeLike(filter.Kata.Trim()) + "%";

            await using var cmd = Cmd(conn, sql)
                .P("@kata", SqlDbType.NVarChar, kata, 210)
                .P("@jenjang", SqlDbType.NVarChar, filter.Jenjang, 5)
                .P("@jenis", SqlDbType.NVarChar, filter.Jenis, 10)
                .P("@penyelenggaraId", SqlDbType.Int, filter.PenyelenggaraId)
                .P("@termasukTutup", SqlDbType.Bit, filter.TermasukSudahTutup)
                .P("@hariIni", SqlDbType.Date, hariIni.Date)
                .P("@batasTanggal", SqlDbType.Date, filter.TenggatMaksHari is int h ? hariIni.Date.AddDays(h) : null);

            var list = await ReadBeasiswaListAsync(cmd, ct);
            await LoadPersyaratanAsync(conn, list, ct);
            return list;
        }, ct);

    public Task<IReadOnlyList<Beasiswa>> GetAktifBelumTutupAsync(DateTime hariIni, CancellationToken ct = default) =>
        WithConnectionAsync<IReadOnlyList<Beasiswa>>(async conn =>
        {
            await using var cmd = Cmd(conn, SelectBeasiswa + "\nWHERE b.IsActive = 1 AND b.TanggalTutup >= @hariIni ORDER BY b.TanggalTutup;")
                .P("@hariIni", SqlDbType.Date, hariIni.Date);
            var list = await ReadBeasiswaListAsync(cmd, ct);
            await LoadPersyaratanAsync(conn, list, ct);
            return list;
        }, ct);

    public Task<Beasiswa?> GetByIdAsync(int beasiswaId, CancellationToken ct = default) =>
        WithConnectionAsync(async conn =>
        {
            await using var cmd = Cmd(conn, SelectBeasiswa + "\nWHERE b.BeasiswaId = @id;")
                .P("@id", SqlDbType.Int, beasiswaId);
            var list = await ReadBeasiswaListAsync(cmd, ct);
            await LoadPersyaratanAsync(conn, list, ct);
            return list.FirstOrDefault();
        }, ct);

    public Task<IReadOnlyList<Beasiswa>> GetAllForAdminAsync(string? kata, CancellationToken ct = default) =>
        WithConnectionAsync<IReadOnlyList<Beasiswa>>(async conn =>
        {
            const string sql = SelectBeasiswa + """

                WHERE (@kata IS NULL
                       OR b.Nama COLLATE Latin1_General_CI_AI LIKE @kata ESCAPE '\'
                       OR p.Nama COLLATE Latin1_General_CI_AI LIKE @kata ESCAPE '\')
                ORDER BY b.IsActive DESC, b.TanggalTutup DESC, b.Nama;
                """;
            string? pola = string.IsNullOrWhiteSpace(kata) ? null : "%" + SqlCommandExtensions.EscapeLike(kata.Trim()) + "%";
            await using var cmd = Cmd(conn, sql).P("@kata", SqlDbType.NVarChar, pola, 210);
            var list = await ReadBeasiswaListAsync(cmd, ct);
            await LoadPersyaratanAsync(conn, list, ct);
            return list;
        }, ct);

    public Task<IReadOnlyList<Beasiswa>> GetTenggatTerdekatAsync(DateTime hariIni, int jumlah, CancellationToken ct = default) =>
        WithConnectionAsync<IReadOnlyList<Beasiswa>>(async conn =>
        {
            var sql = SelectBeasiswa.Replace("SELECT b.BeasiswaId", "SELECT TOP (@take) b.BeasiswaId")
                      + "\nWHERE b.IsActive = 1 AND b.TanggalTutup >= @hariIni ORDER BY b.TanggalTutup, b.Nama;";
            await using var cmd = Cmd(conn, sql)
                .P("@take", SqlDbType.Int, jumlah)
                .P("@hariIni", SqlDbType.Date, hariIni.Date);
            return await ReadBeasiswaListAsync(cmd, ct);
        }, ct);

    public Task<int> InsertAsync(Beasiswa b, CancellationToken ct = default) =>
        InTransactionAsync(async (conn, tx) =>
        {
            const string sql = """
                INSERT INTO dbo.Beasiswa
                    (Nama, PenyelenggaraId, Jenjang, Jenis, Deskripsi, Benefit, TanggalBuka, TanggalTutup, TautanResmi, IsActive)
                OUTPUT INSERTED.BeasiswaId
                VALUES (@nama, @penyelenggaraId, @jenjang, @jenis, @deskripsi, @benefit, @buka, @tutup, @tautan, @aktif);
                """;
            await using var cmd = BindBeasiswa(Cmd(conn, sql, tx), b);
            int id = Convert.ToInt32(await cmd.ExecuteScalarAsync(ct));
            await InsertPersyaratanAsync(conn, tx, id, b.Persyaratan, ct);
            return id;
        }, ct);

    public Task UpdateAsync(Beasiswa b, CancellationToken ct = default) =>
        InTransactionAsync(async (conn, tx) =>
        {
            const string sql = """
                UPDATE dbo.Beasiswa
                SET Nama = @nama, PenyelenggaraId = @penyelenggaraId, Jenjang = @jenjang, Jenis = @jenis,
                    Deskripsi = @deskripsi, Benefit = @benefit, TanggalBuka = @buka, TanggalTutup = @tutup,
                    TautanResmi = @tautan, IsActive = @aktif, UpdatedAt = SYSDATETIME()
                WHERE BeasiswaId = @id;
                """;
            await using (var cmd = BindBeasiswa(Cmd(conn, sql, tx), b).P("@id", SqlDbType.Int, b.BeasiswaId))
            {
                if (await cmd.ExecuteNonQueryAsync(ct) == 0) throw new DataTidakDitemukanException();
            }

            await using (var del = Cmd(conn, "DELETE FROM dbo.PersyaratanBeasiswa WHERE BeasiswaId = @id;", tx)
                       .P("@id", SqlDbType.Int, b.BeasiswaId))
            {
                await del.ExecuteNonQueryAsync(ct);
            }

            await InsertPersyaratanAsync(conn, tx, b.BeasiswaId, b.Persyaratan, ct);
            return 0;
        }, ct);

    public Task SetActiveAsync(int beasiswaId, bool isActive, CancellationToken ct = default) =>
        WithConnectionAsync(async conn =>
        {
            await using var cmd = Cmd(conn, "UPDATE dbo.Beasiswa SET IsActive = @aktif, UpdatedAt = SYSDATETIME() WHERE BeasiswaId = @id;")
                .P("@aktif", SqlDbType.Bit, isActive)
                .P("@id", SqlDbType.Int, beasiswaId);
            if (await cmd.ExecuteNonQueryAsync(ct) == 0) throw new DataTidakDitemukanException();
        }, ct);

    public Task DeleteAsync(int beasiswaId, CancellationToken ct = default) =>
        WithConnectionAsync(async conn =>
        {
            // Persyaratan dan bookmark ikut terhapus melalui ON DELETE CASCADE.
            await using var cmd = Cmd(conn, "DELETE FROM dbo.Beasiswa WHERE BeasiswaId = @id;")
                .P("@id", SqlDbType.Int, beasiswaId);
            if (await cmd.ExecuteNonQueryAsync(ct) == 0) throw new DataTidakDitemukanException();
        }, ct);

    public Task<StatistikAdmin> GetStatistikAdminAsync(DateTime hariIni, int hariTenggatDekat, CancellationToken ct = default) =>
        WithConnectionAsync(async conn =>
        {
            const string sql = """
                SELECT
                    (SELECT COUNT(1) FROM dbo.Beasiswa WHERE IsActive = 1 AND TanggalTutup >= @hariIni) AS Aktif,
                    (SELECT COUNT(1) FROM dbo.Beasiswa WHERE IsActive = 0) AS Nonaktif,
                    (SELECT COUNT(1) FROM dbo.Beasiswa WHERE IsActive = 1 AND TanggalTutup < @hariIni) AS Ditutup,
                    (SELECT COUNT(1) FROM dbo.Penyelenggara) AS Penyelenggara,
                    (SELECT COUNT(1) FROM dbo.Users WHERE Role = N'Mahasiswa' AND IsActive = 1) AS Mahasiswa,
                    (SELECT COUNT(1) FROM dbo.Beasiswa
                      WHERE IsActive = 1 AND TanggalTutup >= @hariIni AND TanggalTutup <= @batas) AS TenggatDekat;
                """;
            await using var cmd = Cmd(conn, sql)
                .P("@hariIni", SqlDbType.Date, hariIni.Date)
                .P("@batas", SqlDbType.Date, hariIni.Date.AddDays(hariTenggatDekat));
            await using var r = await cmd.ExecuteReaderAsync(ct);
            await r.ReadAsync(ct);
            return new StatistikAdmin(r.Int("Aktif"), r.Int("Nonaktif"), r.Int("Ditutup"),
                r.Int("Penyelenggara"), r.Int("Mahasiswa"), r.Int("TenggatDekat"));
        }, ct);

    // ---------- helper ----------

    internal static async Task<List<Beasiswa>> ReadBeasiswaListAsync(SqlCommand cmd, CancellationToken ct)
    {
        var list = new List<Beasiswa>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add(MapBeasiswa(r));
        return list;
    }

    internal static Beasiswa MapBeasiswa(SqlDataReader r) => new()
    {
        BeasiswaId = r.Int("BeasiswaId"),
        Nama = r.Str("Nama"),
        PenyelenggaraId = r.Int("PenyelenggaraId"),
        PenyelenggaraNama = r.Str("PenyelenggaraNama"),
        PenyelenggaraKategori = r.Str("PenyelenggaraKategori"),
        Jenjang = r.Str("Jenjang"),
        Jenis = r.Str("Jenis"),
        Deskripsi = r.StrOrNull("Deskripsi"),
        Benefit = r.Str("Benefit"),
        TanggalBuka = r.DateOrNull("TanggalBuka"),
        TanggalTutup = r.Date("TanggalTutup"),
        TautanResmi = r.Str("TautanResmi"),
        IsActive = r.Bool("IsActive")
    };

    /// <summary>Memuat persyaratan untuk sekumpulan beasiswa memakai daftar parameter (@id0, @id1, ...).</summary>
    internal static async Task LoadPersyaratanAsync(SqlConnection conn, IReadOnlyList<Beasiswa> daftar, CancellationToken ct)
    {
        if (daftar.Count == 0) return;
        var byId = daftar.ToDictionary(b => b.BeasiswaId);

        foreach (var chunk in byId.Keys.Chunk(1000))
        {
            var sb = new StringBuilder("""
                SELECT PersyaratanId, BeasiswaId, Kriteria, Operator, Nilai, IsWajib, Bobot
                FROM dbo.PersyaratanBeasiswa WHERE BeasiswaId IN (
                """);
            await using var cmd = new SqlCommand { Connection = conn };
            for (int i = 0; i < chunk.Length; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append("@id").Append(i);
                cmd.P("@id" + i, SqlDbType.Int, chunk[i]);
            }
            sb.Append(") ORDER BY BeasiswaId, IsWajib DESC, PersyaratanId;");
            cmd.CommandText = sb.ToString();

            await using var r = await cmd.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct))
            {
                if (!ReferensiData.TryParseKriteria(r.Str("Kriteria"), out var kriteria)) continue;
                var p = new PersyaratanBeasiswa
                {
                    PersyaratanId = r.Int("PersyaratanId"),
                    BeasiswaId = r.Int("BeasiswaId"),
                    Kriteria = kriteria,
                    Operator = r.Str("Operator"),
                    Nilai = r.Str("Nilai"),
                    IsWajib = r.Bool("IsWajib"),
                    Bobot = r.Int("Bobot")
                };
                if (byId.TryGetValue(p.BeasiswaId, out var b)) b.Persyaratan.Add(p);
            }
        }
    }

    private static SqlCommand BindBeasiswa(SqlCommand cmd, Beasiswa b) => cmd
        .P("@nama", SqlDbType.NVarChar, b.Nama, 200)
        .P("@penyelenggaraId", SqlDbType.Int, b.PenyelenggaraId)
        .P("@jenjang", SqlDbType.NVarChar, b.Jenjang, 20)
        .P("@jenis", SqlDbType.NVarChar, b.Jenis, 10)
        .P("@deskripsi", SqlDbType.NVarChar, b.Deskripsi, 2000)
        .P("@benefit", SqlDbType.NVarChar, b.Benefit, 1000)
        .P("@buka", SqlDbType.Date, b.TanggalBuka)
        .P("@tutup", SqlDbType.Date, b.TanggalTutup.Date)
        .P("@tautan", SqlDbType.NVarChar, b.TautanResmi, 500)
        .P("@aktif", SqlDbType.Bit, b.IsActive);

    private static async Task InsertPersyaratanAsync(SqlConnection conn, SqlTransaction tx, int beasiswaId,
        IEnumerable<PersyaratanBeasiswa> daftar, CancellationToken ct)
    {
        const string sql = """
            INSERT INTO dbo.PersyaratanBeasiswa (BeasiswaId, Kriteria, Operator, Nilai, IsWajib, Bobot)
            VALUES (@beasiswaId, @kriteria, @operator, @nilai, @wajib, @bobot);
            """;
        foreach (var p in daftar)
        {
            await using var cmd = Cmd(conn, sql, tx)
                .P("@beasiswaId", SqlDbType.Int, beasiswaId)
                .P("@kriteria", SqlDbType.NVarChar, ReferensiData.KodeKriteria(p.Kriteria), 20)
                .P("@operator", SqlDbType.NVarChar, p.Operator, 10)
                .P("@nilai", SqlDbType.NVarChar, p.Nilai, 200)
                .P("@wajib", SqlDbType.Bit, p.IsWajib)
                .P("@bobot", SqlDbType.TinyInt, (byte)p.Bobot);
            await cmd.ExecuteNonQueryAsync(ct);
        }
    }
}
