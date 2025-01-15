
using Smashdown.API.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

if (!builder.Environment.IsDevelopment())
{
    builder.WebHost.UseUrls(urls: "http://0.0.0.0:80");
}

var app = builder.Build();

app.UseDefaultFiles();

var staticFileOptions = StaticFileCachePolicy.CreateStaticFileOptions();
app.UseStaticFiles(staticFileOptions);


app.Run();
