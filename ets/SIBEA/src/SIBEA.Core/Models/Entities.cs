namespace SIBEA.Core.Models;

public sealed class User
{
    public int UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Nama { get; set; } = string.Empty;
    public UserRole Role { get; set; } = UserRole.Mahasiswa;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
}

/// <summary>Identitas pengguna yang sedang login. Tidak memuat hash password.</summary>
public sealed record SessionUser(int UserId, string Username, string Nama, UserRole Role)
{
    public bool IsAdmin => Role == UserRole.Admin;
    public bool IsMahasiswa => Role == UserRole.Mahasiswa;
    public string RoleTampil => Role == UserRole.Admin ? "Admin / Staf Kemahasiswaan" : "Mahasiswa";
}

public sealed class ProfilMahasiswa
{
    public int ProfilId { get; set; }
    public int UserId { get; set; }
    public string NIM { get; set; } = string.Empty;
    public string ProgramStudi { get; set; } = string.Empty;

    /// <summary>Rumpun bidang studi (mis. Teknologi). Opsional; null = belum diketahui.</summary>
    public string? Bidang { get; set; }

    public string Jenjang { get; set; } = string.Empty;
    public int Semester { get; set; }
    public decimal IPK { get; set; }

    /// <summary>Kode rentang penghasilan orang tua 1–5 (lihat <see cref="ReferensiData.RentangPenghasilan"/>). Null = belum diketahui.</summary>
    public int? RentangPenghasilan { get; set; }

    /// <summary>Daftar singkat prestasi/organisasi, dipisah koma.</summary>
    public string? Prestasi { get; set; }

    public DateTime UpdatedAt { get; set; }

    /// <summary>Kolom opsional yang memengaruhi skor tetapi belum diisi.</summary>
    public IReadOnlyList<string> KolomBelumDiisi()
    {
        var list = new List<string>();
        if (string.IsNullOrWhiteSpace(Bidang)) list.Add("Bidang studi");
        if (RentangPenghasilan is null) list.Add("Rentang penghasilan orang tua");
        return list;
    }
}

public sealed class Penyelenggara
{
    public int PenyelenggaraId { get; set; }
    public string Nama { get; set; } = string.Empty;
    public string Kategori { get; set; } = string.Empty;
    public int JumlahBeasiswa { get; set; }

    public override string ToString() => Nama;
}

public sealed class PersyaratanBeasiswa
{
    public int PersyaratanId { get; set; }
    public int BeasiswaId { get; set; }
    public Kriteria Kriteria { get; set; }
    public string Operator { get; set; } = OperatorPersyaratan.Gte;
    public string Nilai { get; set; } = string.Empty;
    public bool IsWajib { get; set; }
    public int Bobot { get; set; }
}

public sealed class Beasiswa
{
    public int BeasiswaId { get; set; }
    public string Nama { get; set; } = string.Empty;
    public int PenyelenggaraId { get; set; }
    public string PenyelenggaraNama { get; set; } = string.Empty;
    public string PenyelenggaraKategori { get; set; } = string.Empty;

    /// <summary>Jenjang yang dituju, dipisah titik koma (mis. "D3;S1").</summary>
    public string Jenjang { get; set; } = string.Empty;

    /// <summary>Penuh atau Parsial.</summary>
    public string Jenis { get; set; } = string.Empty;

    public string? Deskripsi { get; set; }
    public string Benefit { get; set; } = string.Empty;
    public DateTime? TanggalBuka { get; set; }
    public DateTime TanggalTutup { get; set; }
    public string TautanResmi { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    public List<PersyaratanBeasiswa> Persyaratan { get; set; } = new();

    public IReadOnlyList<string> DaftarJenjang =>
        Jenjang.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    public string JenjangTampil => string.Join(", ", DaftarJenjang);

    public int SisaHari(DateTime hariIni) => (TanggalTutup.Date - hariIni.Date).Days;
}

public sealed class BeasiswaTersimpanItem
{
    public required Beasiswa Beasiswa { get; init; }
    public DateTime TanggalSimpan { get; init; }
}

public sealed record JumlahPerBeasiswa(int BeasiswaId, string Nama, int Jumlah);

public sealed record StatistikAdmin(
    int BeasiswaAktif,
    int BeasiswaNonaktif,
    int BeasiswaDitutup,
    int Penyelenggara,
    int Mahasiswa,
    int TenggatDekat);
