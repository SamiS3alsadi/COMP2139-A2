using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.UI.Services;
using Serilog;
using TicketingApp.Data;
using TicketingApp.Models;
using TicketingApp.Services;

var builder = WebApplication.CreateBuilder(args);

// =======================
// SERILOG CONFIGURATION
// =======================
builder.Host.UseSerilog((context, configuration) =>
{
    configuration
        .ReadFrom.Configuration(context.Configuration)
        .WriteTo.Console()
        .WriteTo.File("Logs/log-.txt", rollingInterval: RollingInterval.Day);
});

// =======================
// DATABASE (PostgreSQL)
// =======================
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection"))
);

// =======================
// IDENTITY (Users + Roles, email confirmation ON)
// =======================
builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        // Require confirmed email before login
        options.SignIn.RequireConfirmedAccount = true;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

// Tell cookies to use the Identity area pages
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath        = "/Identity/Account/Login";
    options.LogoutPath       = "/Identity/Account/Logout";
    options.AccessDeniedPath = "/Identity/Account/AccessDenied";
});

// Email sender (used for confirmation + reset password links)
builder.Services.AddTransient<IEmailSender, EmailSender>();

// =======================
// MVC + Razor Pages
// =======================
builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();

var app = builder.Build();

// =======================
// MIDDLEWARE PIPELINE
// =======================
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error/500");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// Custom 404 / 500 handling
app.UseStatusCodePagesWithReExecute("/Error/{0}");

app.UseAuthentication();
app.UseAuthorization();

// =======================
// ROUTES
// =======================
// Default now goes to Home1/Index (since your controller is Home1Controller)
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home1}/{action=Index}/{id?}");

// Needed for Identity UI (/Identity/Account/...)
app.MapRazorPages();

// =======================
// SEED ROLES + DEFAULT ADMIN
// =======================
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;

    var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

    await RoleSeeder.SeedAsync(roleManager, userManager);
}

await app.RunAsync();