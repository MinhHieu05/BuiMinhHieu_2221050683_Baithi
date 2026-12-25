using System.ComponentModel.DataAnnotations;

namespace QuanlyNN.Models;

public class LanguageResult
{
    public int Id { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn sinh viên.")]
    public int StudentId { get; set; }
    public Student? Student { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn ngoại ngữ.")]
    public int LanguageId { get; set; }
    public Language? Language { get; set; }
    public int? CertificateTypeId { get; set; }
    public CertificateType? CertificateType { get; set; }

    [StringLength(80)]
    [Display(Name = "Số chứng chỉ / mã lần thi")]
    public string? ReferenceNumber { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Ngày thi / cấp")]
    [Required, DataType(DataType.Date)]
    public DateTime ExamDate { get; set; }

    [Range(0, 1000)]
    [Display(Name = "Điểm")]
    public decimal? Score { get; set; }

    [Range(1, 10)]
    [Display(Name = "Cấp độ đạt (1–10)")]
    public int? AchievedLevelRank { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Ngày hết hạn")]
    public DateTime? ExpiresAt { get; set; }

    [Display(Name = "Đã xác minh")]
    public bool IsVerified { get; set; }

    [StringLength(500)]
    [Display(Name = "Ghi chú")]
    public string? Notes { get; set; }
}
