using SIBEA.Core.Models;

namespace SIBEA.Core.Validation;

/// <summary>Isian mentah form profil (string apa adanya dari UI).</summary>
public sealed record ProfilInput(
    string? Nim,
    string? ProgramStudi,
    string? Bidang,
    string? Jenjang,
    string? Semester,
    string? Ipk,
    int? RentangPenghasilan,
    string? Prestasi);

public sealed record PersyaratanInput(
    Kriteria? Kriteria,
    string? Operator,
    string? Nilai,
    bool IsWajib,
    string? Bobot);

public sealed record BeasiswaInput(
    int BeasiswaId,
    string? Nama,
    int? PenyelenggaraId,
    IReadOnlyList<string> Jenjang,
    string? Jenis,
    string? Deskripsi,
    string? Benefit,
    DateTime? TanggalBuka,
    DateTime? TanggalTutup,
    string? TautanResmi,
    bool IsActive,
    IReadOnlyList<PersyaratanInput> Persyaratan);

public sealed record PenyelenggaraInput(int PenyelenggaraId, string? Nama, string? Kategori);

public sealed record RegistrasiInput(string? Nama, string? Username, string? Password, string? KonfirmasiPassword);

/// <summary>Hasil validasi: daftar error per field dan nilai bersih bila valid.</summary>
public sealed class HasilValidasi<T> where T : class
{
    public IReadOnlyDictionary<string, string> Errors { get; }
    public T? Nilai { get; }
    public bool IsValid => Errors.Count == 0 && Nilai is not null;

    public HasilValidasi(IReadOnlyDictionary<string, string> errors, T? nilai)
    {
        Errors = errors;
        Nilai = errors.Count == 0 ? nilai : null;
    }

    public T GetOrThrow() => IsValid ? Nilai! : throw new Exceptions.ValidasiException(Errors);
}
