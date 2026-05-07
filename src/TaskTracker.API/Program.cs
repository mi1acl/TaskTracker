using System.Text.Json.Serialization;
using FluentValidation;
using FluentValidation.AspNetCore;
using TaskTracker.API.Extensions;
using TaskTracker.API.Middleware;
using TaskTracker.API.Services;
using TaskTracker.Core.Interfaces;
using TaskTracker.Infrastructure.Data;
using TaskTracker.Infrastructure.Extensions;

var builder = WebApplication.CreateBuilder(args);

// -------------------------------------------------------------------------
// Services
// -------------------------------------------------------------------------

builder.Services.AddControllers()
    .AddJsonOptions(opts =>
        opts.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddSwaggerGen();

// FluentValidation: registers all validators in this assembly and hooks into
// the [ApiController] model validation pipeline so invalid requests return 400
// automatically before reaching the controller action.
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddValidatorsFromAssemblyContaining<Program>();

// ProblemDetails + global exception handler for unhandled exceptions.
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// Infrastructure: EF Core (SQLite) + ITaskRepository binding.
// All infrastructure details are encapsulated inside AddInfrastructure.
builder.Services.AddInfrastructure(builder.Configuration);

// Override the default 400 factory for cleaner validation error responses.
builder.Services.AddValidationErrorResponse();

// Application service
builder.Services.AddScoped<ITaskService, TaskService>();

// -------------------------------------------------------------------------
// App
// -------------------------------------------------------------------------

var app = builder.Build();

// Database initialisation — EnsureCreated is appropriate for this project:
// it creates the schema on first run without a migration workflow.
// In production you would call db.Database.MigrateAsync() instead.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.EnsureCreatedAsync();
}

// Swagger scoped to Development. In production it would be removed or
// placed behind authentication.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseExceptionHandler();   // routes unhandled exceptions to GlobalExceptionHandler
app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();

// Expose Program for WebApplicationFactory in integration tests.
public partial class Program { }
