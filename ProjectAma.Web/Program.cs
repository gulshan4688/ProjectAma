using System.Threading.RateLimiting;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ProjectAma.core.Interfaces;
using ProjectAma.Infrastructure.Ai;
using ProjectAma.Infrastructure.Data;
using ProjectAma.Infrastructure.Data.Seed;
using ProjectAma.Infrastructure.Identity;
using ProjectAma.Infrastructure.Services;
using ProjectAma.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// ---------- Services (dependency injection) ----------

builder.Services.AddControllersWithViews();

// Like the login cookie: over https the browser never sends it on an open connection.
builder.Services.AddAntiforgery(options => options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest);

// EnableRetryOnFailure: a cloud database can drop a connection for a moment. EF Core then tries again.
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"),
        sql => sql.EnableRetryOnFailure()));

builder.Services.AddIdentity<AppUser, IdentityRole>(options =>
{
    options.User.RequireUniqueEmail = true;
    options.Password.RequiredLength = 8;
    options.Password.RequireNonAlphanumeric = false;
})
.AddEntityFrameworkStores<AppDbContext>()
.AddDefaultTokenProviders();

// The keys that encrypt the login cookie live in the database, so a restart doesn't log everyone out.
builder.Services.AddDataProtection()
    .SetApplicationName("ProjectAma")
    .PersistKeysToDbContext<AppDbContext>();

builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IUserClock, UserClock>();

builder.Services.AddScoped<SettingsService>();
builder.Services.AddScoped<ProgressService>();
builder.Services.AddScoped<PlanService>();
builder.Services.AddScoped<RevisionService>();
builder.Services.AddScoped<DashboardService>();
builder.Services.AddScoped<QuestionService>();
builder.Services.AddScoped<CompanyService>();
builder.Services.AddScoped<TopicBankService>();
builder.Services.AddScoped<BackupService>();
builder.Services.AddScoped<AccountDataService>();
builder.Services.AddSingleton<IAiCoach, ClaudeCoach>();

// AI calls cost money: each user gets a fixed number an hour.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancellationToken) =>
    {
        // site.js shows this text. Forms get no text here, so they end on the site's own error page.
        if (context.HttpContext.Request.Path.StartsWithSegments("/Ai"))
            await context.HttpContext.Response.WriteAsync(
                "You have used all AI answers for this hour. Try again later.", cancellationToken);
    };

    options.AddAccountLimits(builder.Configuration);

    options.AddPolicy("ai", context => RateLimitPartition.GetFixedWindowLimiter(
        context.User.Identity?.IsAuthenticated == true ? context.User.GetUserId() : "anonymous",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = builder.Configuration.GetValue("Claude:RequestsPerHour", 20),
            Window = TimeSpan.FromHours(1)
        }));
});

builder.Services.AddHealthChecks().AddDbContextCheck<AppDbContext>();

var app = builder.Build();

// ---------- Database: apply new migrations, then fill it on the first run ----------

if (app.Configuration.GetValue("Database:PrepareOnStartup", true))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    await DbSeeder.SeedAsync(db);
}

// ---------- The request pipeline: every request passes through these, in this order ----------

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseSecurityHeaders();
app.UseStatusCodePagesWithReExecute("/Home/StatusCode/{0}");
app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication(); // who are you?
app.UseAuthorization();  // are you allowed?
app.UseRateLimiter();    // after authentication, because the AI limit is per user

app.MapStaticAssets();
app.MapHealthChecks("/health");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();

// Lets the integration tests start the whole app.
public partial class Program;
