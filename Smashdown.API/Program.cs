
using Smashdown.API;
using Smashdown.API.Database;
using Smashdown.API.Infrastructure;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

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

app.MapHub<SmashDownHub>("/signalr");

app.Run();
