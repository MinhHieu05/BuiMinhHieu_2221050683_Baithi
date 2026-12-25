namespace QuanlyNN.Models;

public class DashboardViewModel
{
    public bool IsAdmin { get; set; }
    public int StudentCount { get; set; }
    public int DepartmentCount { get; set; }
    public int MajorCount { get; set; }
    public int PassedCount { get; set; }
    public int NotPassedCount { get; set; }
    public Student? Student { get; set; }
    public IReadOnlyList<LanguageResult> Results { get; set; } = [];
    public IReadOnlyList<LanguageStandard> Standards { get; set; } = [];
    public bool? MeetsStandard { get; set; }
}
