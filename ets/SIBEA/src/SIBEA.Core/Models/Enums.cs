namespace SIBEA.Core.Models;

/// <summary>Peran pengguna aplikasi (PRD §4).</summary>
public enum UserRole
{
    Mahasiswa,
    Admin
}

/// <summary>Kriteria pencocokan persyaratan beasiswa (PRD §8.1).</summary>
public enum Kriteria
{
    IPK,
    Semester,
    Jenjang,
    Bidang,
    Penghasilan,
    Prestasi
}

/// <summary>Status satu kriteria setelah dibandingkan dengan profil mahasiswa.</summary>
public enum StatusKriteria
{
    Terpenuhi,
    TidakTerpenuhi,
    BelumDiketahui
}

/// <summary>Label kecocokan (PRD §8.2).</summary>
public enum LabelKecocokan
{
    SangatCocok,
    Cocok,
    KurangCocok,
    TidakMemenuhiSyarat
}
