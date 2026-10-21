using System.Data;
using Microsoft.Data.SqlClient;
using SIBEA.Core.Exceptions;

namespace SIBEA.Core.Data;

public interface IDbConnectionFactory
{
    Task<SqlConnection> OpenAsync(CancellationToken ct = default);
}

public sealed class SqlConnectionFactory : IDbConnectionFactory
{
    private readonly string _connectionString;

    public SqlConnectionFactory(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new ArgumentException("Connection string 'SibeaDb' belum diatur di appsettings.json.", nameof(connectionString));
        _connectionString = connectionString;
    }

    public async Task<SqlConnection> OpenAsync(CancellationToken ct = default)
    {
        var conn = new SqlConnection(_connectionString);
        try
        {
            await conn.OpenAsync(ct).ConfigureAwait(false);
            return conn;
        }
        catch
        {
            await conn.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }
}

/// <summary>Menerjemahkan SqlException menjadi exception domain dengan pesan ramah pengguna.</summary>
public static class SqlErrorTranslator
{
    private static readonly HashSet<int> KoneksiGagal =
        [-2, -1, 2, 53, 233, 4060, 10053, 10054, 10060, 10061, 11001, 18456, 40197, 40501, 40613];

    public static Exception Translate(SqlException ex)
    {
        if (KoneksiGagal.Contains(ex.Number)) return new DatabaseTidakTersediaException(ex);

        return ex.Number switch
        {
            2627 or 2601 => new DataSudahAdaException("Data yang sama sudah ada (melanggar keunikan).", ex),
            547 when ex.Message.Contains("CHECK", StringComparison.OrdinalIgnoreCase)
                => new SibeaException("Data tidak memenuhi aturan validasi database.", ex),
            547 => new DataMasihDipakaiException("Data masih digunakan oleh data lain sehingga tidak dapat diubah atau dihapus.", ex),
            _ => new SibeaException("Terjadi kesalahan saat mengakses database.", ex)
        };
    }
}

public abstract class RepositoryBase
{
    private readonly IDbConnectionFactory _factory;

    protected RepositoryBase(IDbConnectionFactory factory)
    {
        _factory = factory;
    }

    protected async Task<T> WithConnectionAsync<T>(Func<SqlConnection, Task<T>> work, CancellationToken ct)
    {
        try
        {
            await using var conn = await _factory.OpenAsync(ct).ConfigureAwait(false);
            return await work(conn).ConfigureAwait(false);
        }
        catch (SqlException ex)
        {
            throw SqlErrorTranslator.Translate(ex);
        }
    }

    protected Task WithConnectionAsync(Func<SqlConnection, Task> work, CancellationToken ct) =>
        WithConnectionAsync<object?>(async c => { await work(c).ConfigureAwait(false); return null; }, ct);

    /// <summary>Menjalankan pekerjaan dalam satu transaksi; rollback otomatis jika gagal (NFR-07).</summary>
    protected Task<T> InTransactionAsync<T>(Func<SqlConnection, SqlTransaction, Task<T>> work, CancellationToken ct) =>
        WithConnectionAsync(async conn =>
        {
            await using var tx = (SqlTransaction)await conn.BeginTransactionAsync(ct).ConfigureAwait(false);
            try
            {
                var result = await work(conn, tx).ConfigureAwait(false);
                await tx.CommitAsync(ct).ConfigureAwait(false);
                return result;
            }
            catch
            {
                await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(false);
                throw;
            }
        }, ct);

    protected static SqlCommand Cmd(SqlConnection conn, string sql, SqlTransaction? tx = null) =>
        new(sql, conn, tx) { CommandType = CommandType.Text, CommandTimeout = 30 };
}

/// <summary>Helper parameter bertipe agar seluruh query berparameter (NFR-03).</summary>
public static class SqlCommandExtensions
{
    public static SqlCommand P(this SqlCommand cmd, string name, SqlDbType type, object? value, int size = 0)
    {
        var p = size > 0 ? cmd.Parameters.Add(name, type, size) : cmd.Parameters.Add(name, type);
        p.Value = value ?? DBNull.Value;
        return cmd;
    }

    public static string Str(this SqlDataReader r, string col) => r.GetString(r.GetOrdinal(col));

    public static string? StrOrNull(this SqlDataReader r, string col)
    {
        int i = r.GetOrdinal(col);
        return r.IsDBNull(i) ? null : r.GetString(i);
    }

    public static int Int(this SqlDataReader r, string col) => Convert.ToInt32(r.GetValue(r.GetOrdinal(col)));

    public static int? IntOrNull(this SqlDataReader r, string col)
    {
        int i = r.GetOrdinal(col);
        return r.IsDBNull(i) ? null : Convert.ToInt32(r.GetValue(i));
    }

    public static bool Bool(this SqlDataReader r, string col) => r.GetBoolean(r.GetOrdinal(col));

    public static DateTime Date(this SqlDataReader r, string col) => r.GetDateTime(r.GetOrdinal(col));

    public static DateTime? DateOrNull(this SqlDataReader r, string col)
    {
        int i = r.GetOrdinal(col);
        return r.IsDBNull(i) ? null : r.GetDateTime(i);
    }

    public static decimal Dec(this SqlDataReader r, string col) => r.GetDecimal(r.GetOrdinal(col));

    /// <summary>Escape karakter wildcard LIKE agar input pengguna diperlakukan sebagai teks biasa.</summary>
    public static string EscapeLike(string input) =>
        input.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_").Replace("[", @"\[");
}
