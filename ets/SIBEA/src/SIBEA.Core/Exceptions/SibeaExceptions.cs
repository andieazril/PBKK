namespace SIBEA.Core.Exceptions;

/// <summary>Dasar semua exception yang pesannya aman ditampilkan ke pengguna.</summary>
public class SibeaException : Exception
{
    public SibeaException(string message, Exception? inner = null) : base(message, inner) { }
}

/// <summary>Input tidak valid. <see cref="Errors"/> dipetakan ke nama properti form.</summary>
public sealed class ValidasiException : SibeaException
{
    public IReadOnlyDictionary<string, string> Errors { get; }

    public ValidasiException(IReadOnlyDictionary<string, string> errors)
        : base(errors.Count == 1 ? errors.Values.First() : "Periksa kembali isian yang ditandai.")
    {
        Errors = errors;
    }

    public ValidasiException(string field, string message)
        : this(new Dictionary<string, string> { [field] = message }) { }
}

public sealed class AutentikasiGagalException : SibeaException
{
    public AutentikasiGagalException(string message) : base(message) { }
}

/// <summary>Otorisasi ditolak di lapisan service (bukan sekadar menu disembunyikan).</summary>
public sealed class AksesDitolakException : SibeaException
{
    public AksesDitolakException(string message = "Akses ditolak. Anda tidak memiliki izin untuk aksi ini.") : base(message) { }
}

public sealed class DataTidakDitemukanException : SibeaException
{
    public DataTidakDitemukanException(string message = "Data tidak ditemukan atau sudah dihapus.") : base(message) { }
}

public sealed class DataSudahAdaException : SibeaException
{
    public DataSudahAdaException(string message = "Data yang sama sudah ada.", Exception? inner = null) : base(message, inner) { }
}

public sealed class DataMasihDipakaiException : SibeaException
{
    public DataMasihDipakaiException(string message = "Data masih digunakan oleh data lain.", Exception? inner = null) : base(message, inner) { }
}

public sealed class DatabaseTidakTersediaException : SibeaException
{
    public DatabaseTidakTersediaException(Exception? inner = null)
        : base("Tidak dapat terhubung ke database. Pastikan SQL Server berjalan dan connection string di appsettings.json benar, lalu coba lagi.", inner) { }
}
