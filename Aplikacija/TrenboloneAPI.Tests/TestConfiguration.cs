using Microsoft.Extensions.Configuration;

namespace TrenboloneAPI.Tests;

public static class TestConfiguration
{
    public static string ConnectionString =>
        new ConfigurationBuilder()
            .AddUserSecrets(typeof(TestConfiguration).Assembly)
            .AddEnvironmentVariables()
            .Build()
            .GetConnectionString("IspitCS")
        ?? throw new InvalidOperationException("ConnectionStrings:IspitCS nije podesen za testove.");
}
