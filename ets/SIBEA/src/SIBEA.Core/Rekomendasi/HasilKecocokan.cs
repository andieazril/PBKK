using SIBEA.Core.Models;

namespace SIBEA.Core.Rekomendasi;

/// <summary>Hasil evaluasi satu persyaratan terhadap profil.</summary>
public sealed class HasilKriteria
{
    public required PersyaratanBeasiswa Persyaratan { get; init; }
    public required StatusKriteria Status { get; init; }

    /// <summary>Kalimat persyaratan, mis. "IPK minimal 3,00".</summary>
    public required string DeskripsiSyarat { get; init; }

    /// <summary>Penjelasan terhadap data profil, mis. "IPK Anda 3,50".</summary>
    public required string Keterangan { get; init; }

    public string NamaKriteria => ReferensiData.NamaKriteria(Persyaratan.Kriteria);
    public bool IsWajib => Persyaratan.IsWajib;
    public int Bobot => Persyaratan.Bobot;
    public string JenisTeks => Persyaratan.IsWajib ? "Wajib" : "Pendukung";

    public string Ikon => Status switch
    {
        StatusKriteria.Terpenuhi => "✓",
        StatusKriteria.TidakTerpenuhi => "✗",
        _ => "?"
    };

    public string StatusTeks => Status switch
    {
        StatusKriteria.Terpenuhi => "Terpenuhi",
        StatusKriteria.TidakTerpenuhi => "Belum terpenuhi",
        _ => "Belum diketahui"
    };
}

/// <summary>Hasil evaluasi satu beasiswa terhadap profil mahasiswa.</summary>
public sealed class HasilKecocokan
{
    public required Beasiswa Beasiswa { get; init; }
    public required IReadOnlyList<HasilKriteria> Kriteria { get; init; }
    public required int Skor { get; init; }
    public required LabelKecocokan Label { get; init; }
    public required bool MemenuhiSyaratWajib { get; init; }
    public required int SisaHari { get; init; }
    public required bool TenggatDekat { get; init; }

    public bool TenggatLewat => SisaHari < 0;

    /// <summary>Ada kriteria yang tidak dapat dinilai karena data profil belum diisi.</summary>
    public bool AdaDataBelumDiketahui => Kriteria.Any(k => k.Status == StatusKriteria.BelumDiketahui);

    /// <summary>Muncul di halaman Rekomendasi: aktif, lolos semua syarat wajib, belum lewat tenggat (PRD §8.2, FR-12).</summary>
    public bool LayakDirekomendasikan => Beasiswa.IsActive && MemenuhiSyaratWajib && !TenggatLewat;

    public IEnumerable<HasilKriteria> Terpenuhi => Kriteria.Where(k => k.Status == StatusKriteria.Terpenuhi);
    public IEnumerable<HasilKriteria> TidakTerpenuhi => Kriteria.Where(k => k.Status == StatusKriteria.TidakTerpenuhi);
    public IEnumerable<HasilKriteria> BelumDiketahui => Kriteria.Where(k => k.Status == StatusKriteria.BelumDiketahui);

    public string LabelTeks => Label switch
    {
        LabelKecocokan.SangatCocok => "Sangat Cocok",
        LabelKecocokan.Cocok => "Cocok",
        LabelKecocokan.KurangCocok => "Kurang Cocok",
        _ => "Tidak Memenuhi Syarat"
    };

    public string SkorTeks => MemenuhiSyaratWajib ? Skor.ToString() : "—";

    /// <summary>Ringkasan alasan untuk daftar (PRD US-03).</summary>
    public string RingkasanAlasan
    {
        get
        {
            if (Kriteria.Count == 0) return "Tidak ada persyaratan khusus.";
            var bagian = new List<string>
            {
                $"{Terpenuhi.Count()} dari {Kriteria.Count} kriteria terpenuhi"
            };
            var belum = TidakTerpenuhi.Select(k => k.NamaKriteria).ToList();
            if (belum.Count > 0) bagian.Add("belum: " + string.Join(", ", belum));
            var unknown = BelumDiketahui.Select(k => k.NamaKriteria).ToList();
            if (unknown.Count > 0) bagian.Add("perlu dilengkapi: " + string.Join(", ", unknown));
            return string.Join(" · ", bagian);
        }
    }
}
