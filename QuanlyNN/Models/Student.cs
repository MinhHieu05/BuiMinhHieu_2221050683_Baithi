using System.ComponentModel.DataAnnotations;

namespace QuanlyNN.Models;

public class Student
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập mã sinh viên.")]
    [StringLength(20, ErrorMessage = "Mã sinh viên không được vượt quá 20 ký tự.")]
    [Display(Name = "Mã sinh viên")]
    public string StudentCode { get; set; } = string.Empty;

    [Range(2000, 2099)]
    [Display(Name = "Năm nhập học")]
    public int EnrollmentYear { get; set; }

    [Display(Name = "Ngành học")]
    public int MajorId { get; set; }
    public Major? MajorEntity { get; set; }

    [Display(Name = "Hệ đào tạo")]
    public int TrainingSystemId { get; set; }
    public TrainingSystem? TrainingSystem { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập họ và tên.")]
    [StringLength(100, ErrorMessage = "Họ và tên không được vượt quá 100 ký tự.")]
    [Display(Name = "Họ và tên")]
    public string FullName { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    [Display(Name = "Ngày sinh")]
    public DateTime? DateOfBirth { get; set; }

    [StringLength(30)]
    [Display(Name = "Lớp")]
    public string? ClassName { get; set; }

    [EmailAddress(ErrorMessage = "Email không đúng định dạng.")]
    [StringLength(254)]
    [Display(Name = "Email")]
    public string? Email { get; set; }

    [Phone(ErrorMessage = "Số điện thoại không đúng định dạng.")]
    [StringLength(25)]
    [Display(Name = "Số điện thoại")]
    public string? Phone { get; set; }

    [StringLength(20)]
    [Display(Name = "Giới tính")]
    public string? Gender { get; set; }

    public DateTime CreatedAt { get; set; }

    public ICollection<LanguageResult> LanguageResults { get; set; } = new List<LanguageResult>();
}
