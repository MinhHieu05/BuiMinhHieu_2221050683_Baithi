namespace QuanlyNN.Models;

public class StudentImportDraft
{
    public Guid Id { get; set; }
    public required string CreatedByUserId { get; set; }
    public required string PayloadJson { get; set; }
    public DateTime ExpiresAt { get; set; }
}

public sealed class StudentImportPreviewRow
{
    public int RowNumber { get; set; }
    public int EnrollmentYear { get; set; }
    public string DepartmentCode { get; set; } = string.Empty;
    public string MajorCode { get; set; } = string.Empty;
    public string TrainingSystemCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public DateTime? DateOfBirth { get; set; }
    public string? Gender { get; set; }
    public string? ClassName { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public List<string> Errors { get; set; } = [];
    public bool IsValid => Errors.Count == 0;
}

public sealed class StudentImportPreviewViewModel
{
    public Guid DraftId { get; init; }
    public required IReadOnlyList<StudentImportPreviewRow> Rows { get; init; }
}
