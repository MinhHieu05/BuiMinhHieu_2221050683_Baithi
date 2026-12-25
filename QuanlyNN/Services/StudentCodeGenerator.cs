using Microsoft.EntityFrameworkCore;
using QuanlyNN.Data;

namespace QuanlyNN.Services;

public class StudentCodeGenerator(SchoolContext context)
{
    public async Task<string> AllocateAsync(
        int enrollmentYear,
        int trainingSystemId,
        int majorId,
        CancellationToken cancellationToken = default)
    {
        if (enrollmentYear is < 2000 or > 2099)
        {
            throw new ArgumentOutOfRangeException(nameof(enrollmentYear), "Năm nhập học phải nằm trong khoảng 2000–2099.");
        }

        var codes = await context.Majors.AsNoTracking()
            .Where(major => major.Id == majorId && major.IsActive)
            .Select(major => new
            {
                MajorCode = major.Code,
                TrainingCode = context.TrainingSystems
                    .Where(system => system.Id == trainingSystemId && system.IsActive)
                    .Select(system => system.Code)
                    .FirstOrDefault()
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (codes is null || codes.TrainingCode is null)
        {
            throw new InvalidOperationException("Ngành học hoặc hệ đào tạo không tồn tại hoặc đã ngừng hoạt động.");
        }

        if (codes.MajorCode.Length != 2 || !codes.MajorCode.All(char.IsAsciiDigit) ||
            codes.TrainingCode.Length != 2 || !codes.TrainingCode.All(char.IsAsciiDigit))
        {
            throw new InvalidOperationException("Mã ngành và mã hệ đào tạo phải gồm đúng 2 chữ số để cấp mã sinh viên.");
        }

        var sequence = await context.Database.SqlQuery<int>($"""
            INSERT INTO "StudentCodeCounters" ("EnrollmentYear", "TrainingSystemId", "MajorId", "LastSequence")
            VALUES ({enrollmentYear}, {trainingSystemId}, {majorId}, 1)
            ON CONFLICT ("EnrollmentYear", "TrainingSystemId", "MajorId")
            DO UPDATE SET "LastSequence" = "StudentCodeCounters"."LastSequence" + 1
            WHERE "StudentCodeCounters"."LastSequence" < 9999
            RETURNING "LastSequence" AS "Value"
            """).SingleOrDefaultAsync(cancellationToken);

        if (sequence is < 1 or > 9999)
        {
            throw new InvalidOperationException("Đã hết dãy số sinh viên 4 chữ số cho tổ hợp năm, hệ đào tạo và ngành học này.");
        }

        return $"{enrollmentYear % 100:00}{codes.TrainingCode}{codes.MajorCode}{sequence:0000}";
    }
}
