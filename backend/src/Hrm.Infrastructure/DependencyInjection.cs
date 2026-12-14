using Hrm.Application.Abstractions;
using Hrm.Infrastructure.Persistence;
using Hrm.Infrastructure.Analytics;
using Hrm.Infrastructure.Demo;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Hrm.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("HrmDatabase")
            ?? throw new InvalidOperationException(
                "Thiếu ConnectionStrings:HrmDatabase cho SQL Server.");

        services.AddDbContext<HrmDbContext>(options =>
        {
            options.ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning));
            options.UseSqlServer(
                connectionString,
                sql => sql.MigrationsAssembly(typeof(HrmDbContext).Assembly.FullName)
                    .EnableRetryOnFailure(5));
        });
        services.AddScoped<IHrmDbContext>(provider =>
            provider.GetRequiredService<HrmDbContext>());
        services.AddScoped<DemoScenarioSeeder>();
        services.AddHttpClient<IAiAssistantProvider, GroqAiAssistantProvider>(client =>
        {
            client.BaseAddress = new Uri("https://api.groq.com/openai/v1/");
            client.Timeout = TimeSpan.FromSeconds(25);
        });
        return services;
    }
}
