
var builder = WebApplication.CreateBuilder(args);

if (!builder.Environment.IsDevelopment())
{
    builder.WebHost.UseUrls("http://0.0.0.0:80");
}

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

app.Run();
