using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using QuanlyNN.Data;
using QuanlyNN.Models;

namespace QuanlyNN.Controllers;

[Authorize(Roles = "Admin")]
public class LanguageStandardsController(SchoolContext context) : Controller
{
    public async Task<IActionResult> Index(string? search, int page = 1, int pageSize = 10, CancellationToken cancellationToken = default)
    {
        (page, pageSize) = PagedResult<LanguageStandard>.Normalize(page, pageSize);
        var query = context.LanguageStandards.AsNoTracking()
            .Include(item => item.Major)
            .Include(item => item.TrainingSystem)
            .Include(item => item.Language)
            .AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(item =>
                item.Major!.Name.Contains(term) ||
                item.TrainingSystem!.Name.Contains(term) ||
                item.Language!.Name.Contains(term) ||
                (item.Name != null && item.Name.Contains(term)));
        }

        ViewBag.Search = search;
        return View(await PagedResult<LanguageStandard>.CreateAsync(
            query.OrderBy(item => item.Major!.Name).ThenBy(item => item.Language!.Name),
            page, pageSize, cancellationToken));
    }

    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        await PopulateLists(cancellationToken);
        return View(new LanguageStandard());
    }

    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var standard = await context.LanguageStandards.FindAsync([id], cancellationToken);
        if (standard is null)
        {
            return NotFound();
        }
        await PopulateLists(cancellationToken);
        return View(standard);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(LanguageStandard standard, CancellationToken cancellationToken)
    {
        if (!standard.MinimumScore.HasValue && !standard.RequiredLevelRank.HasValue)
        {
            ModelState.AddModelError(string.Empty, "Cần cấu hình ít nhất một ngưỡng điểm hoặc cấp độ.");
        }
        var referencesExist = await context.Majors.AnyAsync(item => item.Id == standard.MajorId && item.IsActive, cancellationToken) &&
                              await context.TrainingSystems.AnyAsync(item => item.Id == standard.TrainingSystemId && item.IsActive, cancellationToken) &&
                              await context.Languages.AnyAsync(item => item.Id == standard.LanguageId && item.IsActive, cancellationToken);
        if (!referencesExist)
        {
            ModelState.AddModelError(string.Empty, "Ngành, hệ đào tạo và ngoại ngữ phải là các danh mục đang hoạt động.");
        }
        if (ModelState.IsValid && await context.LanguageStandards.AnyAsync(item =>
                item.MajorId == standard.MajorId &&
                item.TrainingSystemId == standard.TrainingSystemId &&
                item.LanguageId == standard.LanguageId &&
                item.Id != standard.Id, cancellationToken))
        {
            ModelState.AddModelError(string.Empty, "Đã có chuẩn cho tổ hợp ngành, hệ đào tạo và ngoại ngữ này.");
        }
        if (!ModelState.IsValid)
        {
            await PopulateLists(cancellationToken);
            return View(standard);
        }

        if (standard.Id == 0)
        {
            context.LanguageStandards.Add(standard);
        }
        else
        {
            var existing = await context.LanguageStandards.FindAsync([standard.Id], cancellationToken);
            if (existing is null)
            {
                return NotFound();
            }
            existing.MajorId = standard.MajorId;
            existing.TrainingSystemId = standard.TrainingSystemId;
            existing.LanguageId = standard.LanguageId;
            existing.Name = standard.Name?.Trim();
            existing.MinimumScore = standard.MinimumScore;
            existing.RequiredLevelRank = standard.RequiredLevelRank;
            existing.ValidityMonths = standard.ValidityMonths;
            existing.IsActive = standard.IsActive;
        }
        await context.SaveChangesAsync(cancellationToken);
        TempData["SuccessMessage"] = "Đã lưu chuẩn đầu ra ngoại ngữ.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var standard = await context.LanguageStandards.AsNoTracking()
            .Include(item => item.Major).Include(item => item.TrainingSystem).Include(item => item.Language)
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        return standard is null ? NotFound() : View(standard);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken)
    {
        var standard = await context.LanguageStandards.FindAsync([id], cancellationToken);
        if (standard is null)
        {
            return NotFound();
        }
        standard.IsActive = false;
        await context.SaveChangesAsync(cancellationToken);
        TempData["SuccessMessage"] = "Đã ngừng áp dụng chuẩn đầu ra.";
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateLists(CancellationToken cancellationToken)
    {
        ViewBag.Majors = new SelectList(await context.Majors.AsNoTracking().Where(item => item.IsActive).OrderBy(item => item.Name).ToListAsync(cancellationToken), nameof(Major.Id), nameof(Major.Name));
        ViewBag.TrainingSystems = new SelectList(await context.TrainingSystems.AsNoTracking().Where(item => item.IsActive).OrderBy(item => item.Name).ToListAsync(cancellationToken), nameof(TrainingSystem.Id), nameof(TrainingSystem.Name));
        ViewBag.Languages = new SelectList(await context.Languages.AsNoTracking().Where(item => item.IsActive).OrderBy(item => item.Name).ToListAsync(cancellationToken), nameof(Language.Id), nameof(Language.Name));
    }
}
