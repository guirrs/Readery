using DotNetEnv;
using Microsoft.EntityFrameworkCore;
using ReaderyMVC.Data;

var builder = WebApplication.CreateBuilder(args);

var caminhoEnv = Path.Combine(builder.Environment.ContentRootPath, ".env");
if (File.Exists(caminhoEnv))
{
    Env.Load(caminhoEnv);
}

var connectionString = Environment.GetEnvironmentVariable("CONEXAOPADRAO");

// Add services to the container.
builder.Services.AddControllersWithViews();

builder.Services.AddDbContext<ReaderyMVC.Data.AppDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddSession();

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

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
