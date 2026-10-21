using SIBEA.Core.Models;

namespace SIBEA.Core.Rekomendasi;

/// <summary>Konfigurasi skor; dibaca dari bagian "Rekomendasi" di appsettings.json (PRD §8.2).</summary>
public sealed class RekomendasiOptions
{
    public int BatasSangatCocok { get; set; } = 80;
    public int BatasCocok { get; set; } = 60;
    public int HariTenggatDekat { get; set; } = 7;

    /// <summary>Bobot bawaan per kriteria saat admin menambah persyaratan baru.</summary>
    public Dictionary<string, int> BobotDefault { get; set; } = new(StringComparer.OrdinalIgnoreCase)
    {
        ["IPK"] = 30,
        ["SEMESTER"] = 15,
        ["JENJANG"] = 15,
        ["BIDANG"] = 20,
        ["PENGHASILAN"] = 10,
        ["PRESTASI"] = 10
    };

    public int BobotUntuk(Kriteria k) =>
        BobotDefault.TryGetValue(ReferensiData.KodeKriteria(k), out var b) && b is >= 1 and <= 100 ? b : 10;
}
