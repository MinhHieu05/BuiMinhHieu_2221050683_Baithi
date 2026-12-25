using System.Globalization;
using System.Text.Json;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanlyNN.Data;
using QuanlyNN.Models;
using QuanlyNN.Services;

namespace QuanlyNN.Controllers;

[Authorize(Roles = "Admin")]
public class StudentImportsController(
    SchoolContext context,
    StudentCodeGenerator codeGenerator,
    UserManager<ApplicationUser> userManager) : Controller
{
    private static readonly string[] Headers =
    [
        "EnrollmentYear", "DepartmentCode", "MajorCode", "TrainingSystemCode",
        "FullName", "DateOfBirth", "Gender", "ClassName", "Email", "Phone"
    ];

    [HttpGet]
    public IActionResult Index() => View();

    [HttpGet]
    public IActionResult Template()
    {
        using var workbook = new XLWorkbook();
        var students = workbook.Worksheets.Add("SinhVien");
        for (var index = 0; index < Headers.Length; index++)
        {
            students.Cell(1, index + 1).Value = Headers[index];
            students.Cell(1, index + 1).Style.Font.Bold = true;
        }
        students.Cell(2, 1).Value = 2028;
        students.Cell(2, 2).Value = "KHOA_CODE";
        students.Cell(2, 3).Value = "05";
        students.Cell(2, 4).Value = "21";
        students.Cell(2, 5).Value = "Nguyễn Văn A";
        students.Cell(2, 6).Value = "2008-01-15";
        students.Cell(2, 7).Value = "Nam";
        students.Cell(2, 8).Value = "CNTT01";
        students.Cell(2, 9).Value = "sinhvien@example.edu.vn";
        students.Cell(2, 10).Value = "0900000000";
        students.SheetView.FreezeRows(1);
        students.Columns().AdjustToContents();

        var guide = workbook.Worksheets.Add("HuongDan");
        guide.Cell(1, 1).Value = "Cột";
        guide.Cell(1, 2).Value = "Ý nghĩa / định dạng";
        guide.Cell(1, 3).Value = "Bắt buộc";
        guide.Cell(1, 4).Value = "Ví dụ";
        var rows = new[]
        {
            new[] { "EnrollmentYear", "Số nguyên từ 2000 đến 2099", "Có", "2028" },
            new[] { "DepartmentCode", "Mã khoa đang hoạt động trong hệ thống", "Có", "Mã do Admin khai báo" },
            new[] { "MajorCode", "Mã ngành 2 chữ số, thuộc khoa ở cột trước", "Có", "05" },
            new[] { "TrainingSystemCode", "Mã hệ đào tạo 2 chữ số đang hoạt động", "Có", "21" },
            new[] { "FullName", "Họ tên, tối đa 100 ký tự", "Có", "Nguyễn Văn A" },
            new[] { "DateOfBirth", "Ngày theo YYYY-MM-DD", "Không", "2008-01-15" },
            new[] { "Gender", "Nam, Nữ, Khác hoặc để trống", "Không", "Nam" },
            new[] { "ClassName", "Tên lớp, tối đa 30 ký tự", "Không", "CNTT01" },
            new[] { "Email", "Email hợp lệ", "Không", "sv@example.edu.vn" },
            new[] { "Phone", "Số điện thoại", "Không", "0900000000" }
        };
        for (var row = 0; row < rows.Length; row++)
        {
            for (var column = 0; column < rows[row].Length; column++)
            {
                guide.Cell(row + 2, column + 1).Value = rows[row][column];
            }
        }
        guide.Row(1).Style.Font.Bold = true;
        guide.Columns().AdjustToContents();
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return File(stream.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "Mau_nhap_sinh_vien.xlsx");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(5_242_880)]
    public async Task<IActionResult> Preview(IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            ModelState.AddModelError("file", "Vui lòng chọn tệp Excel.");
            return View("Index");
        }
        if (!Path.GetExtension(file.FileName).Equals(".xlsx", StringComparison.OrdinalIgnoreCase) || file.Length > 5_242_880)
        {
            ModelState.AddModelError("file", "Chỉ nhận tệp .xlsx có dung lượng tối đa 5 MB.");
            return View("Index");
        }

        List<StudentImportPreviewRow> rows;
        try
        {
            await using var stream = new MemoryStream();
            await file.CopyToAsync(stream, cancellationToken);
            stream.Position = 0;
            using var workbook = new XLWorkbook(stream);
            var worksheet = workbook.Worksheets.FirstOrDefault(sheet => sheet.Name == "SinhVien");
            if (worksheet is null)
            {
                ModelState.AddModelError("file", "Không tìm thấy trang tính 'SinhVien'. Hãy dùng tệp mẫu.");
                return View("Index");
            }
            rows = ParseRows(worksheet);
        }
        catch (Exception exception) when (exception is InvalidDataException or ArgumentException)
        {
            ModelState.AddModelError("file", "Không đọc được tệp Excel. Hãy kiểm tra định dạng và tải lại tệp mẫu.");
            return View("Index");
        }

        if (rows.Count == 0)
        {
            ModelState.AddModelError("file", "Tệp không có dòng dữ liệu để nhập.");
            return View("Index");
        }
        if (rows.Count > 5000)
        {
            ModelState.AddModelError("file", "Mỗi lần nhập tối đa 5.000 dòng.");
            return View("Index");
        }

        await ValidateRows(rows, cancellationToken);
        var draft = new StudentImportDraft
        {
            Id = Guid.NewGuid(),
            CreatedByUserId = userManager.GetUserId(User)!,
            PayloadJson = JsonSerializer.Serialize(rows),
            ExpiresAt = DateTime.UtcNow.AddHours(2)
        };
        context.StudentImportDrafts.Add(draft);
        await context.SaveChangesAsync(cancellationToken);
        return RedirectToAction(nameof(PreviewDraft), new { id = draft.Id });
    }

    [HttpGet]
    public async Task<IActionResult> PreviewDraft(Guid id, CancellationToken cancellationToken)
    {
        var draft = await GetOwnedDraft(id, cancellationToken);
        if (draft is null)
        {
            return NotFound();
        }
        return View("Preview", new StudentImportPreviewViewModel
        {
            DraftId = draft.Id,
            Rows = JsonSerializer.Deserialize<List<StudentImportPreviewRow>>(draft.PayloadJson) ?? []
        });
    }

    [HttpGet]
    public async Task<IActionResult> Errors(Guid id, CancellationToken cancellationToken)
    {
        var draft = await GetOwnedDraft(id, cancellationToken);
        if (draft is null)
        {
            return NotFound();
        }
        var rows = JsonSerializer.Deserialize<List<StudentImportPreviewRow>>(draft.PayloadJson) ?? [];
        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("DongLoi");
        var columns = new[] { "Dòng", "Mã khoa", "Mã ngành", "Mã hệ", "Họ tên", "Lỗi" };
        for (var column = 0; column < columns.Length; column++)
        {
            worksheet.Cell(1, column + 1).Value = columns[column];
            worksheet.Cell(1, column + 1).Style.Font.Bold = true;
        }
        var errorRows = rows.Where(row => !row.IsValid).ToList();
        for (var index = 0; index < errorRows.Count; index++)
        {
            var row = errorRows[index];
            worksheet.Cell(index + 2, 1).Value = row.RowNumber;
            worksheet.Cell(index + 2, 2).Value = row.DepartmentCode;
            worksheet.Cell(index + 2, 3).Value = row.MajorCode;
            worksheet.Cell(index + 2, 4).Value = row.TrainingSystemCode;
            worksheet.Cell(index + 2, 5).Value = row.FullName;
            worksheet.Cell(index + 2, 6).Value = string.Join(" | ", row.Errors);
        }
        worksheet.Columns().AdjustToContents();
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return File(stream.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "Dong_loi_nhap_sinh_vien.xlsx");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirm(Guid id, CancellationToken cancellationToken)
    {
        var draft = await GetOwnedDraft(id, cancellationToken);
        if (draft is null)
        {
            return NotFound();
        }
        var rows = JsonSerializer.Deserialize<List<StudentImportPreviewRow>>(draft.PayloadJson) ?? [];
        var invalidCount = rows.Count(row => !row.IsValid);
        var validRows = rows.Where(row => row.IsValid).ToList();
        if (validRows.Count == 0)
        {
            TempData["ErrorMessage"] = "Không có dòng hợp lệ để nhập.";
            return RedirectToAction(nameof(PreviewDraft), new { id });
        }

        await ValidateRows(validRows, cancellationToken);
        if (validRows.Any(row => !row.IsValid))
        {
            draft.PayloadJson = JsonSerializer.Serialize(rows);
            await context.SaveChangesAsync(cancellationToken);
            TempData["ErrorMessage"] = "Danh mục đã thay đổi sau khi xem trước. Hãy kiểm tra lại các dòng lỗi.";
            return RedirectToAction(nameof(PreviewDraft), new { id });
        }

        var departments = await context.Departments.AsNoTracking().Where(item => item.IsActive).ToDictionaryAsync(item => item.Code, cancellationToken);
        var majors = await context.Majors.AsNoTracking().Where(item => item.IsActive).ToListAsync(cancellationToken);
        var systems = await context.TrainingSystems.AsNoTracking().Where(item => item.IsActive).ToDictionaryAsync(item => item.Code, cancellationToken);
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        foreach (var row in validRows)
        {
            var department = departments[row.DepartmentCode];
            var major = majors.Single(item => item.Code == row.MajorCode && item.DepartmentId == department.Id);
            var system = systems[row.TrainingSystemCode];
            var code = await codeGenerator.AllocateAsync(row.EnrollmentYear, system.Id, major.Id, cancellationToken);
            context.Students.Add(new Student
            {
                StudentCode = code,
                EnrollmentYear = row.EnrollmentYear,
                MajorId = major.Id,
                TrainingSystemId = system.Id,
                FullName = row.FullName,
                DateOfBirth = row.DateOfBirth,
                Gender = row.Gender,
                ClassName = row.ClassName,
                Email = row.Email,
                Phone = row.Phone,
                CreatedAt = DateTime.UtcNow
            });
        }
        await context.SaveChangesAsync(cancellationToken);
        context.StudentImportDrafts.Remove(draft);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        TempData["SuccessMessage"] = $"Đã nhập {validRows.Count} sinh viên; bỏ qua {invalidCount} dòng không hợp lệ.";
        return RedirectToAction("Index", "Students");
    }

    private async Task<StudentImportDraft?> GetOwnedDraft(Guid id, CancellationToken cancellationToken) =>
        await context.StudentImportDrafts.SingleOrDefaultAsync(draft =>
            draft.Id == id &&
            draft.CreatedByUserId == userManager.GetUserId(User) &&
            draft.ExpiresAt > DateTime.UtcNow, cancellationToken);

    private static List<StudentImportPreviewRow> ParseRows(IXLWorksheet worksheet)
    {
        var headerRow = worksheet.Row(1);
        for (var index = 0; index < Headers.Length; index++)
        {
            if (!headerRow.Cell(index + 1).GetString().Trim().Equals(Headers[index], StringComparison.Ordinal))
            {
                throw new InvalidDataException("Excel columns do not match the template.");
            }
        }

        var lastRow = worksheet.LastRowUsed()?.RowNumber() ?? 1;
        if (lastRow > 5001)
        {
            throw new InvalidDataException("A workbook has too many rows.");
        }
        var rows = new List<StudentImportPreviewRow>();
        for (var rowNumber = 2; rowNumber <= lastRow; rowNumber++)
        {
            var cells = worksheet.Row(rowNumber).Cells(1, Headers.Length).ToArray();
            if (cells.All(cell => cell.IsEmpty()))
            {
                continue;
            }

            var row = new StudentImportPreviewRow { RowNumber = rowNumber };
            foreach (var cell in cells.Where(cell => cell.HasFormula))
            {
                row.Errors.Add($"Cột {Headers[cell.Address.ColumnNumber - 1]} không nhận công thức Excel.");
            }

            var yearText = cells[0].GetString().Trim();
            if (!int.TryParse(yearText, NumberStyles.None, CultureInfo.InvariantCulture, out var year) || year is < 2000 or > 2099)
            {
                row.Errors.Add("EnrollmentYear phải là số nguyên từ 2000 đến 2099.");
            }
            else
            {
                row.EnrollmentYear = year;
            }
            row.DepartmentCode = cells[1].GetString().Trim().ToUpperInvariant();
            row.MajorCode = cells[2].GetString().Trim().ToUpperInvariant();
            row.TrainingSystemCode = cells[3].GetString().Trim().ToUpperInvariant();
            row.FullName = cells[4].GetString().Trim();
            if (string.IsNullOrWhiteSpace(row.DepartmentCode)) row.Errors.Add("DepartmentCode là bắt buộc.");
            if (string.IsNullOrWhiteSpace(row.MajorCode)) row.Errors.Add("MajorCode là bắt buộc.");
            if (string.IsNullOrWhiteSpace(row.TrainingSystemCode)) row.Errors.Add("TrainingSystemCode là bắt buộc.");
            if (string.IsNullOrWhiteSpace(row.FullName) || row.FullName.Length > 100) row.Errors.Add("FullName bắt buộc và tối đa 100 ký tự.");

            var dateText = cells[5].GetString().Trim();
            if (!string.IsNullOrWhiteSpace(dateText))
            {
                if (cells[5].DataType == XLDataType.DateTime)
                {
                    row.DateOfBirth = cells[5].GetDateTime().Date;
                }
                else if (DateTime.TryParseExact(dateText, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                {
                    row.DateOfBirth = date.Date;
                }
                else
                {
                    row.Errors.Add("DateOfBirth phải theo định dạng YYYY-MM-DD.");
                }
            }
            row.Gender = EmptyToNull(cells[6].GetString());
            if (row.Gender is not null && row.Gender is not ("Nam" or "Nữ" or "Khác")) row.Errors.Add("Gender chỉ nhận Nam, Nữ, Khác hoặc để trống.");
            row.ClassName = EmptyToNull(cells[7].GetString());
            if (row.ClassName?.Length > 30) row.Errors.Add("ClassName tối đa 30 ký tự.");
            row.Email = EmptyToNull(cells[8].GetString());
            if (row.Email is not null && !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(row.Email)) row.Errors.Add("Email không đúng định dạng.");
            row.Phone = EmptyToNull(cells[9].GetString());
            if (row.Phone?.Length > 25) row.Errors.Add("Phone tối đa 25 ký tự.");
            rows.Add(row);
        }
        return rows;
    }

    private async Task ValidateRows(List<StudentImportPreviewRow> rows, CancellationToken cancellationToken)
    {
        var departments = await context.Departments.AsNoTracking().Where(item => item.IsActive)
            .ToDictionaryAsync(item => item.Code, cancellationToken);
        var majors = await context.Majors.AsNoTracking().Where(item => item.IsActive).ToListAsync(cancellationToken);
        var systems = await context.TrainingSystems.AsNoTracking().Where(item => item.IsActive)
            .ToDictionaryAsync(item => item.Code, cancellationToken);
        foreach (var row in rows)
        {
            if (!departments.TryGetValue(row.DepartmentCode, out var department))
            {
                row.Errors.Add("DepartmentCode không tồn tại hoặc đã ngừng hoạt động.");
                continue;
            }
            if (!majors.Any(item => item.DepartmentId == department.Id && item.Code == row.MajorCode))
            {
                row.Errors.Add("MajorCode không tồn tại trong khoa đã chọn hoặc đã ngừng hoạt động.");
            }
            if (!systems.ContainsKey(row.TrainingSystemCode))
            {
                row.Errors.Add("TrainingSystemCode không tồn tại hoặc đã ngừng hoạt động.");
            }
        }
    }

    private static string? EmptyToNull(string value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
