using System.ComponentModel.DataAnnotations;

namespace QuanlyNN.Models;

public class CertificateType
{
    public int Id { get; set; }

    [Required, StringLength(30)]
    [Display(Name = "Mã loại chứng chỉ")]
    public string Code { get; set; } = string.Empty;

    [Required, StringLength(100)]
    [Display(Name = "Loại chứng chỉ")]
    public string Name { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
    public ICollection<LanguageResult> Results { get; set; } = new List<LanguageResult>();
}
