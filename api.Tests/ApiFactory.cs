using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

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
        // The connection string is set per host below, not here: a process-wide variable is shared by
        // every factory in the run, so a second test class could migrate the first one's file.
        Environment.SetEnvironmentVariable("CORS_ORIGINS", "https://mealify-ng.onrender.com");
    }

    /// <summary>
    /// Gives this factory's host its own database file. Host configuration is read before the app's
    /// builder runs, and it belongs to this factory alone, so two test classes can never share a file.
    /// </summary>
    protected override IHost CreateHost(IHostBuilder builder)
    {
        builder.ConfigureHostConfiguration(configuration => configuration.AddInMemoryCollection(
            new Dictionary<string, string?> { ["ConnectionStrings:Default"] = $"Data Source={_databasePath}" }));
        return base.CreateHost(builder);
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && File.Exists(_databasePath)) File.Delete(_databasePath);
    }
}
