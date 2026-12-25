using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace QuanlyNN.Data;

public class SchoolContextFactory : IDesignTimeDbContextFactory<SchoolContext>
{
    public SchoolContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<SchoolContext>()
            .UseSqlite("Data Source=quanlynn.design.db")
            .Options;
        return new SchoolContext(options);
    }
}
