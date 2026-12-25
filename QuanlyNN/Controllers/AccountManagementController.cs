using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using QuanlyNN.Data;
using QuanlyNN.Models;

namespace QuanlyNN.Controllers;

[Authorize(Roles = "Admin")]
public class AccountManagementController(
    SchoolContext context,
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole> roleManager) : Controller
{
    public async Task<IActionResult> Index(string? search, int page = 1, int pageSize = 10, CancellationToken cancellationToken = default)
    {
        (page, pageSize) = PagedResult<AccountRowViewModel>.Normalize(page, pageSize);
        var users = context.Users.AsNoTracking().Include(item => item.Student).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            users = users.Where(item =>
                item.Email!.Contains(term) ||
                (item.Student != null &&
                 (item.Student.StudentCode.Contains(term) || item.Student.FullName.Contains(term))));
        }

        var total = await users.CountAsync(cancellationToken);
        var data = await users.OrderBy(item => item.Email)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(item => new AccountRowViewModel
            {
                Id = item.Id,
                Email = item.Email!,
                StudentCode = item.Student == null ? null : item.Student.StudentCode,
                StudentName = item.Student == null ? null : item.Student.FullName,
                Locked = item.LockoutEnd.HasValue && item.LockoutEnd.Value > DateTimeOffset.UtcNow
            }).ToListAsync(cancellationToken);

        ViewBag.Search = search;
        return View(new PagedResult<AccountRowViewModel>
        {
            Items = data, Page = page, PageSize = pageSize, TotalCount = total
        });
    }

    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        await PopulateStudents(cancellationToken);
        return View(new CreateAccountViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateAccountViewModel input, CancellationToken cancellationToken)
    {
        if (input.StudentId.HasValue)
        {
            var student = await context.Students.SingleOrDefaultAsync(item => item.Id == input.StudentId, cancellationToken);
            if (student is null)
            {
                ModelState.AddModelError(nameof(input.StudentId), "Sinh viên không tồn tại.");
            }
            else if (await context.Users.AnyAsync(item => item.StudentId == input.StudentId, cancellationToken))
            {
                ModelState.AddModelError(nameof(input.StudentId), "Sinh viên đã được liên kết với một tài khoản.");
            }
        }
        if (!ModelState.IsValid)
        {
            await PopulateStudents(cancellationToken);
            return View(input);
        }

        var email = input.Email.Trim();
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            StudentId = input.StudentId,
            EmailConfirmed = false
        };
        var created = await userManager.CreateAsync(user, input.Password);
        if (!created.Succeeded)
        {
            AddIdentityErrors(created);
            await PopulateStudents(cancellationToken);
            return View(input);
        }

        var assigned = await userManager.AddToRoleAsync(user, "User");
        if (!assigned.Succeeded)
        {
            var rollback = await userManager.DeleteAsync(user);
            AddIdentityErrors(assigned);
            if (!rollback.Succeeded)
            {
                throw new InvalidOperationException($"Không thể thu hồi tài khoản tạo dở: {string.Join("; ", rollback.Errors.Select(error => error.Description))}");
            }
            await PopulateStudents(cancellationToken);
            return View(input);
        }

        TempData["SuccessMessage"] = "Đã tạo tài khoản. Có thể gán thêm role Admin từ trang phân quyền.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Details(string id)
    {
        var user = await context.Users.AsNoTracking().Include(item => item.Student)
            .SingleOrDefaultAsync(item => item.Id == id);
        if (user is null)
        {
            return NotFound();
        }

        return View(new AccountDetailsViewModel
        {
            Id = user.Id,
            Email = user.Email!,
            StudentCode = user.Student?.StudentCode,
            StudentName = user.Student?.FullName,
            StudentClass = user.Student?.ClassName,
            Roles = (await userManager.GetRolesAsync(user)).ToList(),
            LockoutEnd = user.LockoutEnd
        });
    }

    public async Task<IActionResult> Roles(string id)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null)
        {
            return NotFound();
        }
        return View(new UserRoleViewModel
        {
            UserId = user.Id,
            Email = user.Email!,
            SelectedRoles = (await userManager.GetRolesAsync(user)).ToList(),
            AvailableRoles = await roleManager.Roles.OrderBy(role => role.Name).Select(role => role.Name!).ToListAsync()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Roles(UserRoleViewModel input)
    {
        var user = await userManager.FindByIdAsync(input.UserId);
        if (user is null)
        {
            return NotFound();
        }

        var existingRoles = (await userManager.GetRolesAsync(user)).ToList();
        var availableRoles = await roleManager.Roles.Select(role => role.Name!).ToListAsync();
        if (input.SelectedRoles.Except(availableRoles, StringComparer.OrdinalIgnoreCase).Any())
        {
            ModelState.AddModelError(string.Empty, "Danh sách role gửi lên có giá trị không hợp lệ.");
        }

        var currentUserId = userManager.GetUserId(User);
        var wasAdmin = existingRoles.Contains("Admin", StringComparer.OrdinalIgnoreCase);
        var willBeAdmin = input.SelectedRoles.Contains("Admin", StringComparer.OrdinalIgnoreCase);
        if (wasAdmin && !willBeAdmin)
        {
            if (user.Id == currentUserId)
            {
                ModelState.AddModelError(string.Empty, "Không thể tự thu hồi quyền Admin của tài khoản đang đăng nhập.");
            }
            else if (await userManager.GetUsersInRoleAsync("Admin") is { Count: <= 1 })
            {
                ModelState.AddModelError(string.Empty, "Không thể thu hồi quyền Admin cuối cùng.");
            }
        }
        if (!ModelState.IsValid)
        {
            input.AvailableRoles = availableRoles;
            input.SelectedRoles = existingRoles;
            input.Email = user.Email!;
            return View(input);
        }

        await using var transaction = await context.Database.BeginTransactionAsync();
        var removed = await userManager.RemoveFromRolesAsync(user, existingRoles.Except(input.SelectedRoles, StringComparer.OrdinalIgnoreCase));
        if (!removed.Succeeded)
        {
            AddIdentityErrors(removed);
        }
        else
        {
            var added = await userManager.AddToRolesAsync(user, input.SelectedRoles.Except(existingRoles, StringComparer.OrdinalIgnoreCase));
            if (!added.Succeeded)
            {
                AddIdentityErrors(added);
            }
        }
        if (!ModelState.IsValid)
        {
            await transaction.RollbackAsync();
            input.AvailableRoles = availableRoles;
            input.SelectedRoles = (await userManager.GetRolesAsync(user)).ToList();
            input.Email = user.Email!;
            return View(input);
        }
        await transaction.CommitAsync();

        TempData["SuccessMessage"] = "Đã cập nhật role.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleLockout(string id)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null)
        {
            return NotFound();
        }
        if (user.Id == userManager.GetUserId(User))
        {
            TempData["ErrorMessage"] = "Không thể tự khóa tài khoản đang đăng nhập.";
            return RedirectToAction(nameof(Index));
        }

        var roles = await userManager.GetRolesAsync(user);
        if (roles.Contains("Admin") && await userManager.GetUsersInRoleAsync("Admin") is { Count: <= 1 })
        {
            TempData["ErrorMessage"] = "Không thể khóa tài khoản Admin cuối cùng.";
            return RedirectToAction(nameof(Index));
        }

        var locked = user.LockoutEnd.HasValue && user.LockoutEnd.Value > DateTimeOffset.UtcNow;
        user.LockoutEnabled = true;
        user.LockoutEnd = locked ? null : DateTimeOffset.UtcNow.AddYears(10);
        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            AddIdentityErrors(result);
            TempData["ErrorMessage"] = string.Join("; ", result.Errors.Select(error => error.Description));
        }
        else
        {
            TempData["SuccessMessage"] = locked ? "Đã mở khóa tài khoản." : "Đã khóa tài khoản.";
        }
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateStudents(CancellationToken cancellationToken)
    {
        ViewBag.Students = new SelectList(
            await context.Students.AsNoTracking().Where(student => !context.Users.Any(user => user.StudentId == student.Id))
                .OrderBy(student => student.StudentCode).ToListAsync(cancellationToken),
            nameof(Student.Id), nameof(Student.StudentCode));
    }

    private void AddIdentityErrors(IdentityResult result)
    {
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error.Description);
        }
    }
}
