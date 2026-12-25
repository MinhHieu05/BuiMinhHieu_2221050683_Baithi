using System.ComponentModel.DataAnnotations;

namespace QuanlyNN.Models;

public class LanguageStandard
{
    public int Id { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn ngành học.")]
    public int MajorId { get; set; }
    public Major? Major { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn hệ đào tạo.")]
    public int TrainingSystemId { get; set; }
    public TrainingSystem? TrainingSystem { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn ngoại ngữ.")]
    public int LanguageId { get; set; }
    public Language? Language { get; set; }

    [StringLength(100)]
    [Display(Name = "Tên chuẩn")]
    public string? Name { get; set; }

    [Range(0, 1000)]
    [Display(Name = "Điểm tối thiểu")]
    public decimal? MinimumScore { get; set; }

    [Range(1, 10)]
    [Display(Name = "Cấp độ tối thiểu (1–10)")]
    public int? RequiredLevelRank { get; set; }

    [Range(1, 240)]
    [Display(Name = "Hiệu lực tối đa (tháng)")]
    public int? ValidityMonths { get; set; }

    public bool IsActive { get; set; } = true;
}
