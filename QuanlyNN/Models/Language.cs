using System.ComponentModel.DataAnnotations;

namespace QuanlyNN.Models;

public class Language
{
    public int Id { get; set; }

    [Required, StringLength(20)]
    [Display(Name = "Mã ngoại ngữ")]
    public string Code { get; set; } = string.Empty;

    [Required, StringLength(80)]
    [Display(Name = "Ngoại ngữ")]
    public string Name { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
    public ICollection<LanguageStandard> Standards { get; set; } = new List<LanguageStandard>();
    public ICollection<LanguageResult> Results { get; set; } = new List<LanguageResult>();
}
