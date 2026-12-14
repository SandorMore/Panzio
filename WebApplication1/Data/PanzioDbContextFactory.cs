using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace WebApplication1.Data;

public sealed class PanzioDbContextFactory : IDesignTimeDbContextFactory<panzioDbContext>
{
    public panzioDbContext CreateDbContext(string[] args)
    {
        var contentRoot = Directory.GetCurrentDirectory();
        if (!File.Exists(Path.Combine(contentRoot, "appsettings.json")))
            contentRoot = Path.Combine(contentRoot, "WebApplication1");

        var configuration = new ConfigurationBuilder()
            .SetBasePath(contentRoot)
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddUserSecrets<WebApplication1.Program>(optional: true)
            .AddEnvironmentVariables()
            .Build();

        var options = new DbContextOptionsBuilder<panzioDbContext>()
            .UseSqlite(configuration.GetConnectionString("DefaultDatabase") ?? "Data Source=PanzioDb.db")
            .Options;

        return new panzioDbContext(options);
    }
}
