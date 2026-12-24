using System.Threading.RateLimiting;
using DotNetEnv;
using Microsoft.EntityFrameworkCore;
using ReaderyMVC.Data;
using ReaderyMVC.Models;

Env.Load();

var builder = WebApplication.CreateBuilder(args);

string connectionString = Environment.GetEnvironmentVariable("CONEXAOPADRAO");

// Add services to the container.
builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(
        new Microsoft.AspNetCore.Mvc.AutoValidateAntiforgeryTokenAttribute());
});

builder.Services.AddRateLimiter(options => 
options.AddPolicy("login", context => RateLimitPartition.GetFixedWindowLimiter(
    context.Connection.RemoteIpAddress?.ToString() ?? "desconhecido",
    _ => new FixedWindowRateLimiterOptions
    {
        PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
    }))
);

builder.Services.AddDbContext<ReaderyMVC.Data.AppDbContext>(options => options.UseSqlServer(connectionString));

builder.Services.AddSession();

builder.Services.AddScoped<
    Microsoft.AspNetCore.Identity.IPasswordHasher<Usuario>,
    Microsoft.AspNetCore.Identity.PasswordHasher<Usuario>>();

var app = builder.Build();
app.UseSession();


// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseRateLimiter();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
