using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using QuanlyNN.Data;
using QuanlyNN.Models;
using QuanlyNN.Services;

namespace QuanlyNN.Controllers;

[Authorize(Roles = "Admin")]
public class StudentsController(SchoolContext context, StudentCodeGenerator codeGenerator) : Controller
{
    public async Task<IActionResult> Index(
        string? search,
        int page = 1,
        int pageSize = 10,
        int? departmentId = null,
        CancellationToken cancellationToken = default)
    {
        (page, pageSize) = PagedResult<Student>.Normalize(page, pageSize);
        var query = context.Students.AsNoTracking()
            .Include(student => student.MajorEntity)
                .ThenInclude(major => major!.Department)
            .Include(student => student.TrainingSystem)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(student =>
                student.StudentCode.Contains(term) ||
                student.FullName.Contains(term) ||
                (student.ClassName != null && student.ClassName.Contains(term)) ||
                (student.Email != null && student.Email.Contains(term)) ||
                student.MajorEntity!.Name.Contains(term) ||
                student.MajorEntity.Department!.Name.Contains(term));
        }

        if (departmentId.HasValue)
        {
            query = query.Where(student => student.MajorEntity!.DepartmentId == departmentId.Value);
        }

        ViewBag.Search = search;
        ViewBag.DepartmentId = departmentId;
        ViewBag.Departments = new SelectList(
            await context.Departments.AsNoTracking().Where(item => item.IsActive).OrderBy(item => item.Name).ToListAsync(cancellationToken),
            nameof(Department.Id), nameof(Department.Name), departmentId);
        return View(await PagedResult<Student>.CreateAsync(
            query.OrderBy(student => student.StudentCode), page, pageSize, cancellationToken));
    }

    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var student = await context.Students.AsNoTracking()
            .Include(item => item.MajorEntity).ThenInclude(item => item!.Department)
            .Include(item => item.TrainingSystem)
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        return student is null ? NotFound() : View(student);
    }

    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        await PopulateLists(cancellationToken);
        return View(new StudentFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(StudentFormViewModel input, CancellationToken cancellationToken)
    {
        await ValidateReferences(input, cancellationToken);
        if (!ModelState.IsValid)
        {
            await PopulateLists(cancellationToken, input.DepartmentId, input.MajorId, input.TrainingSystemId);
            return View(input);
        }

        var code = await codeGenerator.AllocateAsync(
            input.EnrollmentYear, input.TrainingSystemId, input.MajorId, cancellationToken);
        var student = new Student
        {
            StudentCode = code,
            EnrollmentYear = input.EnrollmentYear,
            MajorId = input.MajorId,
            TrainingSystemId = input.TrainingSystemId,
            FullName = input.FullName.Trim(),
            DateOfBirth = input.DateOfBirth,
            ClassName = input.ClassName?.Trim(),
            Email = input.Email?.Trim(),
            Phone = input.Phone?.Trim(),
            Gender = input.Gender,
            CreatedAt = DateTime.UtcNow
        };
        context.Students.Add(student);
        await context.SaveChangesAsync(cancellationToken);
        TempData["SuccessMessage"] = $"Đã thêm sinh viên với mã {student.StudentCode}.";
        return RedirectToAction(nameof(Details), new { id = student.Id });
    }

    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var student = await context.Students.AsNoTracking()
            .Include(item => item.MajorEntity)
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (student is null)
        {
            return NotFound();
        }

        await PopulateLists(cancellationToken, student.MajorEntity!.DepartmentId, student.MajorId, student.TrainingSystemId);
        return View(new StudentFormViewModel
        {
            Id = student.Id,
            EnrollmentYear = student.EnrollmentYear,
            DepartmentId = student.MajorEntity.DepartmentId,
            MajorId = student.MajorId,
            TrainingSystemId = student.TrainingSystemId,
            FullName = student.FullName,
            DateOfBirth = student.DateOfBirth,
            ClassName = student.ClassName,
            Email = student.Email,
            Phone = student.Phone,
            Gender = student.Gender
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, StudentFormViewModel input, CancellationToken cancellationToken)
    {
        if (input.Id != id)
        {
            return NotFound();
        }

        var student = await context.Students.FindAsync([id], cancellationToken);
        if (student is null)
        {
            return NotFound();
        }

        await ValidateReferences(input, cancellationToken);
        if (!ModelState.IsValid)
        {
            await PopulateLists(cancellationToken, input.DepartmentId, input.MajorId, input.TrainingSystemId);
            return View(input);
        }

        student.EnrollmentYear = input.EnrollmentYear;
        student.MajorId = input.MajorId;
        student.TrainingSystemId = input.TrainingSystemId;
        student.FullName = input.FullName.Trim();
        student.DateOfBirth = input.DateOfBirth;
        student.ClassName = input.ClassName?.Trim();
        student.Email = input.Email?.Trim();
        student.Phone = input.Phone?.Trim();
        student.Gender = input.Gender;
        await context.SaveChangesAsync(cancellationToken);
        TempData["SuccessMessage"] = "Đã cập nhật thông tin sinh viên. Mã sinh viên được giữ nguyên.";
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var student = await context.Students.AsNoTracking()
            .Include(item => item.MajorEntity)
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        return student is null ? NotFound() : View(student);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken)
    {
        var student = await context.Students.FindAsync([id], cancellationToken);
        if (student is null)
        {
            return NotFound();
        }

        context.Students.Remove(student);
        await context.SaveChangesAsync(cancellationToken);
        TempData["SuccessMessage"] = "Đã xóa hồ sơ sinh viên. Mã đã cấp sẽ không được tái sử dụng.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> MajorsByDepartment(int departmentId, CancellationToken cancellationToken)
    {
        var majors = await context.Majors.AsNoTracking()
            .Where(item => item.DepartmentId == departmentId && item.IsActive)
            .OrderBy(item => item.Name)
            .Select(item => new { id = item.Id, name = item.Name })
            .ToListAsync(cancellationToken);
        return Json(majors);
    }

    private async Task ValidateReferences(StudentFormViewModel input, CancellationToken cancellationToken)
    {
        var majorExists = await context.Majors.AnyAsync(item =>
            item.Id == input.MajorId && item.DepartmentId == input.DepartmentId && item.IsActive, cancellationToken);
        var systemExists = await context.TrainingSystems.AnyAsync(item =>
            item.Id == input.TrainingSystemId && item.IsActive, cancellationToken);
        if (!majorExists)
        {
            ModelState.AddModelError(nameof(input.MajorId), "Ngành học không thuộc khoa đã chọn hoặc đã ngừng hoạt động.");
        }
        if (!systemExists)
        {
            ModelState.AddModelError(nameof(input.TrainingSystemId), "Hệ đào tạo không tồn tại hoặc đã ngừng hoạt động.");
        }
    }

    private async Task PopulateLists(
        CancellationToken cancellationToken,
        int? departmentId = null,
        int? majorId = null,
        int? trainingSystemId = null)
    {
        var departments = await context.Departments.AsNoTracking()
            .Where(item => item.IsActive).OrderBy(item => item.Name).ToListAsync(cancellationToken);
        ViewBag.Departments = new SelectList(departments, nameof(Department.Id), nameof(Department.Name), departmentId);
        ViewBag.Majors = new SelectList(
            await context.Majors.AsNoTracking().Where(item => item.IsActive && (!departmentId.HasValue || item.DepartmentId == departmentId))
                .OrderBy(item => item.Name).ToListAsync(cancellationToken),
            nameof(Major.Id), nameof(Major.Name), majorId);
        ViewBag.TrainingSystems = new SelectList(
            await context.TrainingSystems.AsNoTracking().Where(item => item.IsActive).OrderBy(item => item.Name).ToListAsync(cancellationToken),
            nameof(TrainingSystem.Id), nameof(TrainingSystem.Name), trainingSystemId);
    }
}
