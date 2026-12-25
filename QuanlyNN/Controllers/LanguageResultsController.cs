using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using QuanlyNN.Data;
using QuanlyNN.Models;

namespace QuanlyNN.Controllers;

[Authorize(Roles = "Admin")]
public class LanguageResultsController(SchoolContext context) : Controller
{
    public async Task<IActionResult> Index(string? search, int? studentId, int page = 1, int pageSize = 10, CancellationToken cancellationToken = default)
    {
        (page, pageSize) = PagedResult<LanguageResult>.Normalize(page, pageSize);
        var query = context.LanguageResults.AsNoTracking()
            .Include(item => item.Student)
            .Include(item => item.Language)
            .Include(item => item.CertificateType)
            .AsQueryable();
        if (studentId.HasValue)
        {
            query = query.Where(item => item.StudentId == studentId.Value);
        }
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(item =>
                item.Student!.StudentCode.Contains(term) ||
                item.Student.FullName.Contains(term) ||
                item.Language!.Name.Contains(term) ||
                (item.ReferenceNumber != null && item.ReferenceNumber.Contains(term)));
        }

        ViewBag.Search = search;
        ViewBag.StudentId = studentId;
        return View(await PagedResult<LanguageResult>.CreateAsync(
            query.OrderByDescending(item => item.ExamDate), page, pageSize, cancellationToken));
    }

    public async Task<IActionResult> Create(int? studentId, CancellationToken cancellationToken)
    {
        await PopulateLists(cancellationToken, studentId);
        return View(new LanguageResult
        {
            StudentId = studentId ?? 0,
            ExamDate = DateTime.Today
        });
    }

    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var result = await context.LanguageResults.FindAsync([id], cancellationToken);
        if (result is null)
        {
            return NotFound();
        }
        await PopulateLists(cancellationToken, result.StudentId, result.LanguageId, result.CertificateTypeId);
        return View(result);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(LanguageResult input, CancellationToken cancellationToken)
    {
        if (input.ExamDate == default)
        {
            ModelState.AddModelError(nameof(input.ExamDate), "Vui lòng nhập ngày thi hoặc ngày cấp.");
        }
        if (!await context.Students.AnyAsync(item => item.Id == input.StudentId, cancellationToken))
        {
            ModelState.AddModelError(nameof(input.StudentId), "Sinh viên không tồn tại.");
        }
        if (!await context.Languages.AnyAsync(item => item.Id == input.LanguageId && item.IsActive, cancellationToken))
        {
            ModelState.AddModelError(nameof(input.LanguageId), "Ngoại ngữ không tồn tại hoặc đã ngừng hoạt động.");
        }
        if (input.CertificateTypeId.HasValue &&
            !await context.CertificateTypes.AnyAsync(item => item.Id == input.CertificateTypeId && item.IsActive, cancellationToken))
        {
            ModelState.AddModelError(nameof(input.CertificateTypeId), "Loại chứng chỉ không tồn tại hoặc đã ngừng hoạt động.");
        }
        if (!ModelState.IsValid)
        {
            await PopulateLists(cancellationToken, input.StudentId, input.LanguageId, input.CertificateTypeId);
            return View(input);
        }

        if (input.Id == 0)
        {
            context.LanguageResults.Add(input);
        }
        else
        {
            var existing = await context.LanguageResults.FindAsync([input.Id], cancellationToken);
            if (existing is null)
            {
                return NotFound();
            }
            existing.StudentId = input.StudentId;
            existing.LanguageId = input.LanguageId;
            existing.CertificateTypeId = input.CertificateTypeId;
            existing.ReferenceNumber = input.ReferenceNumber?.Trim();
            existing.ExamDate = input.ExamDate;
            existing.Score = input.Score;
            existing.AchievedLevelRank = input.AchievedLevelRank;
            existing.ExpiresAt = input.ExpiresAt;
            existing.IsVerified = input.IsVerified;
            existing.Notes = input.Notes?.Trim();
        }

        await context.SaveChangesAsync(cancellationToken);
        TempData["SuccessMessage"] = "Đã lưu kết quả ngoại ngữ.";
        return RedirectToAction(nameof(Index), new { studentId = input.StudentId });
    }

    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var result = await context.LanguageResults.AsNoTracking()
            .Include(item => item.Student).Include(item => item.Language).Include(item => item.CertificateType)
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        return result is null ? NotFound() : View(result);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken)
    {
        var result = await context.LanguageResults.FindAsync([id], cancellationToken);
        if (result is null)
        {
            return NotFound();
        }
        context.LanguageResults.Remove(result);
        await context.SaveChangesAsync(cancellationToken);
        TempData["SuccessMessage"] = "Đã xóa kết quả ngoại ngữ.";
        return RedirectToAction(nameof(Index), new { studentId = result.StudentId });
    }

    private async Task PopulateLists(CancellationToken cancellationToken, int? studentId = null, int? languageId = null, int? certificateTypeId = null)
    {
        ViewBag.Students = new SelectList(await context.Students.AsNoTracking().OrderBy(item => item.StudentCode).ToListAsync(cancellationToken), nameof(Student.Id), nameof(Student.StudentCode), studentId);
        ViewBag.Languages = new SelectList(await context.Languages.AsNoTracking().Where(item => item.IsActive).OrderBy(item => item.Name).ToListAsync(cancellationToken), nameof(Language.Id), nameof(Language.Name), languageId);
        ViewBag.CertificateTypes = new SelectList(await context.CertificateTypes.AsNoTracking().Where(item => item.IsActive).OrderBy(item => item.Name).ToListAsync(cancellationToken), nameof(CertificateType.Id), nameof(CertificateType.Name), certificateTypeId);
    }
}
