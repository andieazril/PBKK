namespace SIBEA.Core.Models;

public sealed class BeasiswaFilter
{
    /// <summary>Kata kunci nama beasiswa atau penyelenggara (tidak case-sensitive).</summary>
    public string? Kata { get; init; }
    public string? Jenjang { get; init; }
    public string? Jenis { get; init; }
    public int? PenyelenggaraId { get; init; }

    /// <summary>Hanya beasiswa yang tutup dalam N hari ke depan.</summary>
    public int? TenggatMaksHari { get; init; }

    /// <summary>Sertakan beasiswa yang tenggatnya sudah lewat.</summary>
    public bool TermasukSudahTutup { get; init; }
}

public enum UrutanBeasiswa
{
    TenggatTerdekat,
    NamaAZ,
    SkorTertinggi
}
