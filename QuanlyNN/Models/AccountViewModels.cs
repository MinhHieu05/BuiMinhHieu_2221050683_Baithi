using System.ComponentModel.DataAnnotations;

namespace QuanlyNN.Models;

public sealed class AccountRowViewModel
{
    public required string Id { get; init; }
    public required string Email { get; init; }
    public string? StudentCode { get; init; }
    public string? StudentName { get; init; }
    public bool Locked { get; init; }
}

public sealed class AccountDetailsViewModel
{
    public required string Id { get; init; }
    public required string Email { get; init; }
    public string? StudentCode { get; init; }
    public string? StudentName { get; init; }
    public string? StudentClass { get; init; }
    public required IReadOnlyList<string> Roles { get; init; }
    public DateTimeOffset? LockoutEnd { get; init; }
}

public sealed class CreateAccountViewModel
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, DataType(DataType.Password), MinLength(12)]
    [Display(Name = "Mật khẩu ban đầu")]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Hồ sơ sinh viên (không bắt buộc cho Admin)")]
    public int? StudentId { get; set; }
}

public sealed class UserRoleViewModel
{
    public required string UserId { get; set; }
    public required string Email { get; set; }
    public List<string> SelectedRoles { get; set; } = [];
    public List<string> AvailableRoles { get; set; } = [];
}

public sealed class RoleRowViewModel
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public int UserCount { get; init; }
    public bool IsSystemRole { get; init; }
}

public sealed class RoleFormViewModel
{
    public string? Id { get; set; }
    [Required, StringLength(50)]
    [RegularExpression(@"^[A-Za-z0-9][A-Za-z0-9 _.-]*$", ErrorMessage = "Tên role chỉ gồm chữ, số, dấu cách, dấu gạch dưới, chấm hoặc gạch ngang.")]
    public string Name { get; set; } = string.Empty;
}
