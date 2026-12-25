using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanlyNN.Data;
using QuanlyNN.Models;

namespace QuanlyNN.Controllers;

[Authorize]
public class DashboardController(SchoolContext context, UserManager<ApplicationUser> userManager) : Controller
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        if (User.IsInRole("Admin"))
        {
            var activeStudents = context.Students.AsNoTracking();
            var standards = context.LanguageStandards.AsNoTracking().Where(item => item.IsActive);
            var studentsWithStandards = activeStudents.Where(student =>
                standards.Any(standard =>
                    standard.MajorId == student.MajorId &&
                    standard.TrainingSystemId == student.TrainingSystemId));
            var passedStudents = studentsWithStandards.Where(student =>
                !standards.Any(standard =>
                    standard.MajorId == student.MajorId &&
                    standard.TrainingSystemId == student.TrainingSystemId &&
                    !context.LanguageResults.Any(result =>
                        result.StudentId == student.Id &&
                        result.LanguageId == standard.LanguageId &&
                        result.IsVerified &&
                        (!standard.MinimumScore.HasValue ||
                         (result.Score.HasValue && result.Score.Value >= standard.MinimumScore.Value)) &&
                        (!standard.RequiredLevelRank.HasValue ||
                         (result.AchievedLevelRank.HasValue && result.AchievedLevelRank.Value >= standard.RequiredLevelRank.Value)) &&
                        (!standard.ValidityMonths.HasValue ||
                         result.ExamDate.AddMonths(standard.ValidityMonths.Value) >= DateTime.UtcNow.Date) &&
                        (!result.ExpiresAt.HasValue || result.ExpiresAt.Value >= DateTime.UtcNow.Date))));

            var viewModel = new DashboardViewModel
            {
                IsAdmin = true,
                StudentCount = await activeStudents.CountAsync(cancellationToken),
                DepartmentCount = await context.Departments.CountAsync(item => item.IsActive, cancellationToken),
                MajorCount = await context.Majors.CountAsync(item => item.IsActive, cancellationToken),
                PassedCount = await passedStudents.CountAsync(cancellationToken)
            };
            viewModel.NotPassedCount = viewModel.StudentCount - viewModel.PassedCount;
            return View(viewModel);
        }

        var user = await userManager.GetUserAsync(User);
        if (user?.StudentId is not int studentId)
        {
            return View(new DashboardViewModel { IsAdmin = false });
        }

        var studentProfile = await context.Students.AsNoTracking()
            .Include(item => item.MajorEntity).ThenInclude(item => item!.Department)
            .Include(item => item.TrainingSystem)
            .SingleOrDefaultAsync(item => item.Id == studentId, cancellationToken);
        if (studentProfile is null)
        {
            return View(new DashboardViewModel { IsAdmin = false });
        }

        var studentStandards = await context.LanguageStandards.AsNoTracking()
            .Include(item => item.Language)
            .Where(item => item.IsActive &&
                           item.MajorId == studentProfile.MajorId &&
                           item.TrainingSystemId == studentProfile.TrainingSystemId)
            .OrderBy(item => item.Language!.Name)
            .ToListAsync(cancellationToken);
        var results = await context.LanguageResults.AsNoTracking()
            .Include(item => item.Language)
            .Include(item => item.CertificateType)
            .Where(item => item.StudentId == studentId)
            .OrderByDescending(item => item.ExamDate)
            .ToListAsync(cancellationToken);

        bool? meetsStandard = studentStandards.Count == 0 ? null : studentStandards.All(standard =>
            results.Any(result => IsPassingResult(standard, result)));
        return View(new DashboardViewModel
        {
            Student = studentProfile,
            Results = results,
            Standards = studentStandards,
            MeetsStandard = meetsStandard
        });
    }

    private static bool IsPassingResult(LanguageStandard standard, LanguageResult result) =>
        result.LanguageId == standard.LanguageId &&
        result.IsVerified &&
        (!standard.MinimumScore.HasValue ||
         (result.Score.HasValue && result.Score.Value >= standard.MinimumScore.Value)) &&
        (!standard.RequiredLevelRank.HasValue ||
         (result.AchievedLevelRank.HasValue && result.AchievedLevelRank.Value >= standard.RequiredLevelRank.Value)) &&
        (!standard.ValidityMonths.HasValue ||
         result.ExamDate.AddMonths(standard.ValidityMonths.Value) >= DateTime.UtcNow.Date) &&
        (!result.ExpiresAt.HasValue || result.ExpiresAt.Value >= DateTime.UtcNow.Date);
}
