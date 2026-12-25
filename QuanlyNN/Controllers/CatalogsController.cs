using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using QuanlyNN.Data;
using QuanlyNN.Models;

namespace QuanlyNN.Controllers;

[Authorize(Roles = "Admin")]
public class CatalogsController(SchoolContext context) : Controller
{
    private static readonly string[] Kinds =
        ["departments", "majors", "training-systems", "languages", "certificate-types"];

    public async Task<IActionResult> Index(
        string kind = "departments",
        string? search = null,
        int page = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        if (!IsValidKind(kind))
        {
            return NotFound();
        }

        (page, pageSize) = PagedResult<CatalogListRow>.Normalize(page, pageSize);
        IQueryable<CatalogListRow> query = kind switch
        {
            "departments" => context.Departments.AsNoTracking().Select(item => new CatalogListRow
            {
                Id = item.Id, Code = item.Code, Name = item.Name, IsActive = item.IsActive
            }),
            "majors" => context.Majors.AsNoTracking().Select(item => new CatalogListRow
            {
                Id = item.Id, Code = item.Code, Name = item.Name,
                DepartmentName = item.Department!.Name, IsActive = item.IsActive
            }),
            "training-systems" => context.TrainingSystems.AsNoTracking().Select(item => new CatalogListRow
            {
                Id = item.Id, Code = item.Code, Name = item.Name, IsActive = item.IsActive
            }),
            "languages" => context.Languages.AsNoTracking().Select(item => new CatalogListRow
            {
                Id = item.Id, Code = item.Code, Name = item.Name, IsActive = item.IsActive
            }),
            "certificate-types" => context.CertificateTypes.AsNoTracking().Select(item => new CatalogListRow
            {
                Id = item.Id, Code = item.Code, Name = item.Name, IsActive = item.IsActive
            }),
            _ => throw new InvalidOperationException("Danh mục không hợp lệ.")
        };

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(item => item.Code.Contains(term) ||
                                        item.Name.Contains(term) ||
                                        (item.DepartmentName != null && item.DepartmentName.Contains(term)));
        }

        ViewBag.Kind = kind;
        ViewBag.Title = DisplayName(kind);
        ViewBag.Search = search;
        ViewBag.Kinds = Kinds;
        return View(await PagedResult<CatalogListRow>.CreateAsync(
            query.OrderBy(item => item.Code), page, pageSize, cancellationToken));
    }

    public async Task<IActionResult> Create(string kind, CancellationToken cancellationToken)
    {
        if (!IsValidKind(kind))
        {
            return NotFound();
        }

        await PopulateLists(kind, cancellationToken);
        return View("Edit", new CatalogEntryViewModel { Kind = kind });
    }

    public async Task<IActionResult> Edit(string kind, int id, CancellationToken cancellationToken)
    {
        if (!IsValidKind(kind))
        {
            return NotFound();
        }

        var entry = await FindEntry(kind, id, cancellationToken);
        if (entry is null)
        {
            return NotFound();
        }

        await PopulateLists(kind, cancellationToken, entry.DepartmentId);
        return View(entry);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(CatalogEntryViewModel input, CancellationToken cancellationToken)
    {
        if (!IsValidKind(input.Kind))
        {
            return NotFound();
        }

        input.Code = input.Code.Trim().ToUpperInvariant();
        input.Name = input.Name.Trim();
        ValidateEntry(input);
        if (ModelState.IsValid)
        {
            var duplicate = await IsDuplicate(input, cancellationToken);
            if (duplicate)
            {
                ModelState.AddModelError(nameof(input.Code), "Mã này đã được sử dụng.");
            }
        }

        if (input.Kind == "majors" &&
            !await context.Departments.AnyAsync(item => item.Id == input.DepartmentId && item.IsActive, cancellationToken))
        {
            ModelState.AddModelError(nameof(input.DepartmentId), "Vui lòng chọn một khoa đang hoạt động.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateLists(input.Kind, cancellationToken, input.DepartmentId);
            return View("Edit", input);
        }

        switch (input.Kind)
        {
            case "departments":
                await SaveEntity(context.Departments, input.Id, id => context.Departments.FindAsync([id], cancellationToken),
                    () => new Department(), item => { item.Code = input.Code; item.Name = input.Name; item.IsActive = input.IsActive; }, cancellationToken);
                break;
            case "majors":
                await SaveEntity(context.Majors, input.Id, id => context.Majors.FindAsync([id], cancellationToken),
                    () => new Major(), item => { item.Code = input.Code; item.Name = input.Name; item.DepartmentId = input.DepartmentId!.Value; item.IsActive = input.IsActive; }, cancellationToken);
                break;
            case "training-systems":
                await SaveEntity(context.TrainingSystems, input.Id, id => context.TrainingSystems.FindAsync([id], cancellationToken),
                    () => new TrainingSystem(), item => { item.Code = input.Code; item.Name = input.Name; item.IsActive = input.IsActive; }, cancellationToken);
                break;
            case "languages":
                await SaveEntity(context.Languages, input.Id, id => context.Languages.FindAsync([id], cancellationToken),
                    () => new Language(), item => { item.Code = input.Code; item.Name = input.Name; item.IsActive = input.IsActive; }, cancellationToken);
                break;
            case "certificate-types":
                await SaveEntity(context.CertificateTypes, input.Id, id => context.CertificateTypes.FindAsync([id], cancellationToken),
                    () => new CertificateType(), item => { item.Code = input.Code; item.Name = input.Name; item.IsActive = input.IsActive; }, cancellationToken);
                break;
        }

        TempData["SuccessMessage"] = "Đã lưu danh mục.";
        return RedirectToAction(nameof(Index), new { kind = input.Kind });
    }

    public async Task<IActionResult> Delete(string kind, int id, CancellationToken cancellationToken)
    {
        if (!IsValidKind(kind))
        {
            return NotFound();
        }

        var entry = await FindEntry(kind, id, cancellationToken);
        return entry is null ? NotFound() : View(entry);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(string kind, int id, CancellationToken cancellationToken)
    {
        var entry = await FindEntry(kind, id, cancellationToken);
        if (entry is null)
        {
            return NotFound();
        }

        entry.IsActive = false;
        await SaveEntryState(entry, cancellationToken);
        TempData["SuccessMessage"] = "Danh mục đã được ngừng hoạt động để bảo toàn các khóa ngoại.";
        return RedirectToAction(nameof(Index), new { kind });
    }

    private async Task<T> SaveEntity<T>(
        DbSet<T> set,
        int? id,
        Func<int, ValueTask<T?>> find,
        Func<T> create,
        Action<T> assign,
        CancellationToken cancellationToken) where T : class
    {
        var entity = id.HasValue ? await find(id.Value) : null;
        if (id.HasValue && entity is null)
        {
            throw new InvalidOperationException("Danh mục cần cập nhật không còn tồn tại.");
        }
        entity ??= create();
        assign(entity);
        if (id is null)
        {
            set.Add(entity);
        }
        await context.SaveChangesAsync(cancellationToken);
        return entity;
    }

    private void ValidateEntry(CatalogEntryViewModel input)
    {
        if (string.IsNullOrWhiteSpace(input.Code) || input.Code.Length > (input.Kind == "certificate-types" ? 30 : input.Kind == "departments" ? 20 : 20))
        {
            ModelState.AddModelError(nameof(input.Code), "Mã danh mục bắt buộc và không vượt quá giới hạn.");
        }
        if (string.IsNullOrWhiteSpace(input.Name) || input.Name.Length > 150)
        {
            ModelState.AddModelError(nameof(input.Name), "Tên danh mục bắt buộc và tối đa 150 ký tự.");
        }
        if (input.Kind is "majors" or "training-systems" && (input.Code.Length != 2 || !input.Code.All(char.IsAsciiDigit)))
        {
            ModelState.AddModelError(nameof(input.Code), "Mã dùng trong mã sinh viên phải gồm đúng 2 chữ số.");
        }
    }

    private Task<bool> IsDuplicate(CatalogEntryViewModel input, CancellationToken cancellationToken) =>
        input.Kind switch
        {
            "departments" => context.Departments.AnyAsync(item => item.Code == input.Code && item.Id != input.Id, cancellationToken),
            "majors" => context.Majors.AnyAsync(item => item.Code == input.Code && item.Id != input.Id, cancellationToken),
            "training-systems" => context.TrainingSystems.AnyAsync(item => item.Code == input.Code && item.Id != input.Id, cancellationToken),
            "languages" => context.Languages.AnyAsync(item => item.Code == input.Code && item.Id != input.Id, cancellationToken),
            "certificate-types" => context.CertificateTypes.AnyAsync(item => item.Code == input.Code && item.Id != input.Id, cancellationToken),
            _ => Task.FromResult(false)
        };

    private async Task<CatalogEntryViewModel?> FindEntry(string kind, int id, CancellationToken cancellationToken) =>
        kind switch
        {
            "departments" => await context.Departments.AsNoTracking().Where(item => item.Id == id)
                .Select(item => new CatalogEntryViewModel { Id = item.Id, Kind = kind, Code = item.Code, Name = item.Name, IsActive = item.IsActive }).SingleOrDefaultAsync(cancellationToken),
            "majors" => await context.Majors.AsNoTracking().Where(item => item.Id == id)
                .Select(item => new CatalogEntryViewModel { Id = item.Id, Kind = kind, Code = item.Code, Name = item.Name, DepartmentId = item.DepartmentId, IsActive = item.IsActive }).SingleOrDefaultAsync(cancellationToken),
            "training-systems" => await context.TrainingSystems.AsNoTracking().Where(item => item.Id == id)
                .Select(item => new CatalogEntryViewModel { Id = item.Id, Kind = kind, Code = item.Code, Name = item.Name, IsActive = item.IsActive }).SingleOrDefaultAsync(cancellationToken),
            "languages" => await context.Languages.AsNoTracking().Where(item => item.Id == id)
                .Select(item => new CatalogEntryViewModel { Id = item.Id, Kind = kind, Code = item.Code, Name = item.Name, IsActive = item.IsActive }).SingleOrDefaultAsync(cancellationToken),
            "certificate-types" => await context.CertificateTypes.AsNoTracking().Where(item => item.Id == id)
                .Select(item => new CatalogEntryViewModel { Id = item.Id, Kind = kind, Code = item.Code, Name = item.Name, IsActive = item.IsActive }).SingleOrDefaultAsync(cancellationToken),
            _ => null
        };

    private async Task PopulateLists(string kind, CancellationToken cancellationToken, int? selectedDepartment = null)
    {
        ViewBag.Title = DisplayName(kind);
        ViewBag.Departments = new SelectList(
            await context.Departments.AsNoTracking().Where(item => item.IsActive).OrderBy(item => item.Name).ToListAsync(cancellationToken),
            nameof(Department.Id), nameof(Department.Name), selectedDepartment);
    }

    private async Task SaveEntryState(CatalogEntryViewModel entry, CancellationToken cancellationToken)
    {
        switch (entry.Kind)
        {
            case "departments":
                var department = await context.Departments.FindAsync([entry.Id!.Value], cancellationToken);
                if (department is not null) department.IsActive = false;
                break;
            case "majors":
                var major = await context.Majors.FindAsync([entry.Id!.Value], cancellationToken);
                if (major is not null) major.IsActive = false;
                break;
            case "training-systems":
                var system = await context.TrainingSystems.FindAsync([entry.Id!.Value], cancellationToken);
                if (system is not null) system.IsActive = false;
                break;
            case "languages":
                var language = await context.Languages.FindAsync([entry.Id!.Value], cancellationToken);
                if (language is not null) language.IsActive = false;
                break;
            case "certificate-types":
                var certificate = await context.CertificateTypes.FindAsync([entry.Id!.Value], cancellationToken);
                if (certificate is not null) certificate.IsActive = false;
                break;
        }
        await context.SaveChangesAsync(cancellationToken);
    }

    private static bool IsValidKind(string kind) => Kinds.Contains(kind, StringComparer.Ordinal);
    private static string DisplayName(string kind) => kind switch
    {
        "departments" => "Khoa",
        "majors" => "Ngành học",
        "training-systems" => "Hệ đào tạo",
        "languages" => "Ngoại ngữ",
        "certificate-types" => "Loại chứng chỉ",
        _ => "Danh mục"
    };
}
