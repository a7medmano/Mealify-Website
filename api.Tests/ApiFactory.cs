using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Mealify.Api.Tests;

/// <summary>
/// Hosts the real API in process against a throwaway SQLite file. One factory per test, so a row a
/// test wrote can never be the reason another test passes.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databasePath =
        Path.Combine(Path.GetTempPath(), $"mealify-tests-{Guid.NewGuid():N}.db");

    /// <summary>
    /// The API reads its connection string while the builder is being configured, before any factory
    /// hook can run, so it is set as a process environment variable here.
    /// </summary>
    public ApiFactory()
    {
        Environment.SetEnvironmentVariable("DATABASE_URL", null);
        Environment.SetEnvironmentVariable("ConnectionStrings__Default", $"Data Source={_databasePath}");
        Environment.SetEnvironmentVariable("CORS_ORIGINS", "https://mealify-ng.onrender.com");
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && File.Exists(_databasePath)) File.Delete(_databasePath);
    }
}
