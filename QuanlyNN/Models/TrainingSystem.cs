using System.ComponentModel.DataAnnotations;

namespace QuanlyNN.Models;

public class TrainingSystem
{
    public int Id { get; set; }

    [Required, RegularExpression(@"^\d{2}$", ErrorMessage = "Mã hệ đào tạo phải gồm đúng 2 chữ số.")]
    [Display(Name = "Mã hệ (2 số)")]
    public string Code { get; set; } = string.Empty;

    [Required, StringLength(100)]
    [Display(Name = "Tên hệ đào tạo")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Đang hoạt động")]
    public bool IsActive { get; set; } = true;

    public ICollection<Student> Students { get; set; } = new List<Student>();
}
