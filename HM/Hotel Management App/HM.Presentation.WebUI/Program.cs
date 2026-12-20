using AspNetCoreRateLimit;
using HM.Application;
using HM.Infrastructure;
using HM.Presentation.WebUI.StartupConfig;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructureDependencyInjection(builder.Configuration);
builder.Services.AddApplicationDependencyInjection();

builder.Services.AddControllersWithViews();
builder.EnableRateLimiter();
builder.Services.AddSerilog(opts => opts.WriteTo.Console());

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    // Unhandled exceptions show the developer exception page, which ASP.NET Core adds in Development.
    app.ApplyMigrations();
}
else
{
    // Everywhere else, a failed request shows the error page instead of an empty 500 response.
    app.UseExceptionHandler("/Home/Error");
}

app.UseHsts();

app.UseIpRateLimiting();

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
        "default",
        "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


await app.RunAsync();

public partial class Program
{
}