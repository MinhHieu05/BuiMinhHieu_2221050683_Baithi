using System.ComponentModel.DataAnnotations;

namespace QuanlyNN.Models;

public class Major
{
    public int Id { get; set; }

    [Required, RegularExpression(@"^\d{2}$", ErrorMessage = "Mã ngành dùng trong mã sinh viên phải gồm đúng 2 chữ số.")]
    [Display(Name = "Mã ngành (2 số)")]
    public string Code { get; set; } = string.Empty;

    [Required, StringLength(150)]
    [Display(Name = "Tên ngành")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Khoa")]
    public int DepartmentId { get; set; }
    public Department? Department { get; set; }

    [Display(Name = "Đang hoạt động")]
    public bool IsActive { get; set; } = true;

    public ICollection<Student> Students { get; set; } = new List<Student>();
}
