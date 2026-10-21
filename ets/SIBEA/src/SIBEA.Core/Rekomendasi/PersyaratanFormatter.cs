using System.Globalization;
using SIBEA.Core.Models;

namespace SIBEA.Core.Rekomendasi;

/// <summary>Mengubah persyaratan terstruktur menjadi kalimat yang mudah dibaca.</summary>
public static class PersyaratanFormatter
{
    public static string Deskripsi(PersyaratanBeasiswa p)
    {
        var nilai = p.Nilai?.Trim() ?? string.Empty;
        return p.Kriteria switch
        {
            Kriteria.IPK => $"IPK minimal {FormatDesimal(nilai)}",
            Kriteria.Semester => p.Operator switch
            {
                OperatorPersyaratan.Between => $"Semester {nilai.Replace("-", "–")}",
                OperatorPersyaratan.Lte => $"Semester maksimal {nilai}",
                _ => $"Semester minimal {nilai}"
            },
            Kriteria.Jenjang => $"Jenjang {Gabung(nilai)}",
            Kriteria.Bidang => nilai == ReferensiData.SemuaBidang ? "Semua bidang studi" : $"Bidang studi: {Gabung(nilai)}",
            Kriteria.Penghasilan => int.TryParse(nilai, out var kode) && ReferensiData.RentangPenghasilan.TryGetValue(kode, out var label)
                ? $"Penghasilan orang tua maksimal {label}"
                : "Batas penghasilan orang tua",
            Kriteria.Prestasi => p.Operator == OperatorPersyaratan.Contains
                ? $"Memiliki prestasi/organisasi terkait: {Gabung(nilai)}"
                : "Memiliki prestasi atau pengalaman organisasi",
            _ => nilai
        };
    }

    public static string FormatDesimal(string nilai) =>
        decimal.TryParse(nilai, NumberStyles.Number, CultureInfo.InvariantCulture, out var d)
            ? d.ToString("0.00", ReferensiData.FormatAngka)
            : nilai;

    private static string Gabung(string nilai) => string.Join(", ", ReferensiData.PecahDaftar(nilai));
}

public static class TenggatFormatter
{
    public static string SisaHariTeks(int sisaHari) => sisaHari switch
    {
        < 0 => "Sudah ditutup",
        0 => "Ditutup hari ini",
        1 => "1 hari lagi",
        _ => $"{sisaHari} hari lagi"
    };
}
