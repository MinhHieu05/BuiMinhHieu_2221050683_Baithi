using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace QuanlyNN.Data;

public class SchoolContextFactory : IDesignTimeDbContextFactory<SchoolContext>
{
    public SchoolContext CreateDbContext(string[] args)
    {
        SQLitePCL.raw.SetProvider(new SQLitePCL.SQLite3Provider_sqlite3());
        var options = new DbContextOptionsBuilder<SchoolContext>()
            .UseSqlite("Data Source=quanlynn.design.db")
            .Options;
        return new SchoolContext(options);
    }
}
