
using HealthChecks.UI.Client;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Smashdown.API;
using Smashdown.API.Database;
using Smashdown.API.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);

var environmentName = builder.Environment.EnvironmentName;
builder.Configuration
    .AddJsonFile("commonsettings.json", optional: true, true)
    .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
    .AddJsonFile($"commonsettings.{environmentName}.json", optional: true, true)
    .AddJsonFile($"appsettings.{environmentName}.json", optional: true, reloadOnChange: true)
    .AddJsonFile("secrets/commonsettings.secrets.json", optional: true, true)
    .AddJsonFile("secrets/appsettings.secrets.json", optional: true, true);

builder.Configuration.AddEnvironmentVariables();

// Add custom
builder.Services
    .AddHealthChecks()
    .AddCheck("self", () => HealthCheckResult.Healthy())
    .AddSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        name: "SmashDownDB-check",
        tags: new[] { "SmashDownDB" }
    );

builder.Services.AddSignalR();

builder.Services.AddDbContext<DatabaseContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"))
);

if (!builder.Environment.IsDevelopment())
{
    builder.WebHost.UseUrls(urls: "http://0.0.0.0:80");
}

var app = builder.Build();

using (var serviceScope = app.Services.CreateScope())
{
    var context = serviceScope.ServiceProvider.GetRequiredService<DatabaseContext>();
    context.Database.Migrate();
}

app.UseDefaultFiles();

var staticFileOptions = StaticFileCachePolicy.CreateStaticFileOptions();
app.UseStaticFiles(staticFileOptions);

// Expose SignalR hub
app.MapHub<SmashDownHub>("/signalr");

// Expose health endpoint
app.MapHealthChecks("/health", new HealthCheckOptions()
{
    Predicate = _ => true,
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
});

// Expose kubernetes ready endpoint
app.MapHealthChecks("/health/ready", new HealthCheckOptions()
{
    Predicate = check => check.Tags.Contains("ready"),
});

// Expose kubernetes liveness endpoint
app.MapHealthChecks("/health/live", new HealthCheckOptions()
{
    Predicate = check => check.Name.Contains("self")
});

app.Run();
