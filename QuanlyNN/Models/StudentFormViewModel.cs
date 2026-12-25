using System.ComponentModel.DataAnnotations;

namespace QuanlyNN.Models;

public class StudentFormViewModel
{
    public int? Id { get; set; }

    [Range(2000, 2099)]
    [Display(Name = "Năm nhập học")]
    public int EnrollmentYear { get; set; } = DateTime.Today.Year;

    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn khoa.")]
    [Display(Name = "Khoa")]
    public int DepartmentId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn ngành học.")]
    [Display(Name = "Ngành học")]
    public int MajorId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn hệ đào tạo.")]
    [Display(Name = "Hệ đào tạo")]
    public int TrainingSystemId { get; set; }

    [Required, StringLength(100)]
    [Display(Name = "Họ và tên")]
    public string FullName { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    [Display(Name = "Ngày sinh")]
    public DateTime? DateOfBirth { get; set; }

    [StringLength(30)]
    [Display(Name = "Lớp")]
    public string? ClassName { get; set; }

    [EmailAddress, StringLength(254)]
    [Display(Name = "Email")]
    public string? Email { get; set; }

    [Phone, StringLength(25)]
    [Display(Name = "Số điện thoại")]
    public string? Phone { get; set; }

    [StringLength(20)]
    [Display(Name = "Giới tính")]
    public string? Gender { get; set; }
}
