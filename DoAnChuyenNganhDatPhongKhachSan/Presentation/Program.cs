using Infrastructure.Data;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true)
    .AddEnvironmentVariables();
// ===== SERVICES =====

// 2. DbContext
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// 3. AUTHENTICATION - TWO SEPARATE COOKIE SCHEMES
builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = "CustomerScheme";
    options.DefaultSignOutScheme = "CustomerScheme";
})
    .AddCookie("CustomerScheme", options =>
    {
        options.Cookie.Name = "LuxHotel_Customer";
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/Login";
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.SlidingExpiration = true;
    })
    .AddCookie("AdminScheme", options =>
    {
        options.Cookie.Name = "LuxHotel_Admin";
        options.LoginPath = "/Admin/AdminAuth/Login";
        options.LogoutPath = "/Admin/AdminAuth/Logout";
        options.AccessDeniedPath = "/Admin/AdminAuth/Login";
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.SlidingExpiration = true;
    });

// 4. AUTHORIZATION - Policies
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("CustomerOnly", policy =>
        policy.RequireClaim(System.Security.Claims.ClaimTypes.Role, "Customer"));

    options.AddPolicy("AdminOnly", policy =>
        policy.AddAuthenticationSchemes("AdminScheme")
              .RequireClaim(System.Security.Claims.ClaimTypes.Role, "Admin"));
});

// 5. SESSION
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(24);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.Name = "LuxHotelSession";
});

// 6. MVC
builder.Services.AddControllersWithViews();

// ===== BUILD APP =====
var app = builder.Build();

// ===== MIDDLEWARE PIPELINE =====
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// ✅ Thứ tự đúng
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
