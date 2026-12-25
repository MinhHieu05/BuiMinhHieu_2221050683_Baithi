using System.ComponentModel.DataAnnotations;

namespace QuanlyNN.Models;

public class Department
{
    public int Id { get; set; }

    [Required, StringLength(20)]
    [Display(Name = "Mã khoa")]
    public string Code { get; set; } = string.Empty;

    [Required, StringLength(150)]
    [Display(Name = "Tên khoa")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Đang hoạt động")]
    public bool IsActive { get; set; } = true;

    public ICollection<Major> Majors { get; set; } = new List<Major>();
}
