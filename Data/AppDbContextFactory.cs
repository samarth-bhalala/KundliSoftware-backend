using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace KundliSoftware.Data;
public sealed class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(Environment.GetEnvironmentVariable("ConnectionStrings__Default") ?? "Server=(localdb)\\mssqllocaldb;Database=KundliSoftware;Trusted_Connection=True;TrustServerCertificate=True").Options;
        return new AppDbContext(options);
    }
}