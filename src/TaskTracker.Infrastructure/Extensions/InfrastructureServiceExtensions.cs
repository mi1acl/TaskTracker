using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TaskTracker.Core.Interfaces;
using TaskTracker.Infrastructure.Data;
using TaskTracker.Infrastructure.Repositories;

namespace TaskTracker.Infrastructure.Extensions;

/// <summary>
/// Extension method to register all Infrastructure dependencies in one call.
/// Program.cs calls <c>builder.Services.AddInfrastructure(...)</c> without
/// needing to know about EF Core, AppDbContext, or TaskRepository — those are
/// internal details of this layer.
/// </summary>
public static class InfrastructureServiceExtensions
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlite(
                configuration.GetConnectionString("DefaultConnection")
                ?? "Data Source=tasks.db"));

        services.AddScoped<ITaskRepository, TaskRepository>();

        return services;
    }
}
