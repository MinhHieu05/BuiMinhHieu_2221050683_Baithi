using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanlyNN.Models;

namespace QuanlyNN.Controllers;

[Authorize(Roles = "Admin")]
public class RolesController(RoleManager<IdentityRole> roleManager, UserManager<ApplicationUser> userManager) : Controller
{
    public async Task<IActionResult> Index(string? search, int page = 1, int pageSize = 10, CancellationToken cancellationToken = default)
    {
        (page, pageSize) = PagedResult<RoleRowViewModel>.Normalize(page, pageSize);
        var query = roleManager.Roles.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(role => role.Name!.Contains(term));
        }
        var total = await query.CountAsync(cancellationToken);
        var roles = await query.OrderBy(role => role.Name)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(role => new { role.Id, role.Name })
            .ToListAsync(cancellationToken);
        var rows = new List<RoleRowViewModel>(roles.Count);
        foreach (var role in roles)
        {
            rows.Add(new RoleRowViewModel
            {
                Id = role.Id,
                Name = role.Name!,
                UserCount = (await userManager.GetUsersInRoleAsync(role.Name!)).Count,
                IsSystemRole = role.Name is "Admin" or "User"
            });
        }
        ViewBag.Search = search;
        return View(new PagedResult<RoleRowViewModel>
        {
            Items = rows, Page = page, PageSize = pageSize, TotalCount = total
        });
    }

    public IActionResult Create() => View("Edit", new RoleFormViewModel());

    public async Task<IActionResult> Edit(string id)
    {
        var role = await roleManager.FindByIdAsync(id);
        if (role is null)
        {
            return NotFound();
        }
        if (role.Name is "Admin" or "User")
        {
            TempData["ErrorMessage"] = "Không đổi tên hai role hệ thống.";
            return RedirectToAction(nameof(Index));
        }
        return View(new RoleFormViewModel { Id = role.Id, Name = role.Name! });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(RoleFormViewModel input)
    {
        var name = input.Name.Trim();
        if (name.Equals("Admin", StringComparison.OrdinalIgnoreCase) || name.Equals("User", StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(nameof(input.Name), "Tên Admin và User được dành riêng cho role hệ thống.");
        }
        if (await roleManager.RoleExistsAsync(name) &&
            (input.Id is null || (await roleManager.FindByIdAsync(input.Id))?.Name != name))
        {
            ModelState.AddModelError(nameof(input.Name), "Role này đã tồn tại.");
        }
        if (!ModelState.IsValid)
        {
            return View("Edit", input);
        }

        IdentityResult result;
        if (input.Id is null)
        {
            result = await roleManager.CreateAsync(new IdentityRole(name));
        }
        else
        {
            var role = await roleManager.FindByIdAsync(input.Id);
            if (role is null)
            {
                return NotFound();
            }
            if (role.Name is "Admin" or "User")
            {
                return Forbid();
            }
            role.Name = name;
            result = await roleManager.UpdateAsync(role);
        }
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error.Description);
            return View("Edit", input);
        }
        TempData["SuccessMessage"] = "Đã lưu role.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(string id)
    {
        var role = await roleManager.FindByIdAsync(id);
        if (role is null) return NotFound();
        if (role.Name is "Admin" or "User") return Forbid();
        return View(new RoleFormViewModel { Id = role.Id, Name = role.Name! });
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(string id)
    {
        var role = await roleManager.FindByIdAsync(id);
        if (role is null) return NotFound();
        if (role.Name is "Admin" or "User") return Forbid();
        if ((await userManager.GetUsersInRoleAsync(role.Name!)).Count > 0)
        {
            TempData["ErrorMessage"] = "Không thể xóa role đang được gán cho tài khoản.";
            return RedirectToAction(nameof(Index));
        }
        var result = await roleManager.DeleteAsync(role);
        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = string.Join("; ", result.Errors.Select(error => error.Description));
            return RedirectToAction(nameof(Index));
        }
        TempData["SuccessMessage"] = "Đã xóa role.";
        return RedirectToAction(nameof(Index));
    }
}
