using System.Net;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ProjectAma.core.Interfaces;
using ProjectAma.Infrastructure.Data;
using ProjectAma.Infrastructure.Data.Seed;

namespace ProjectAma.Tests;

public class FakeCoach : IAiCoach
{
    public bool IsEnabled => true;

    public async IAsyncEnumerable<string> AskAsync(AiQuestion question,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        yield return $"{question.Mode} for ";
        await Task.Yield();
        yield return question.Title;
    }
}

// Starts the real site, with SQLite instead of SQL Server and a fake coach instead of Claude.
public class SiteFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("Database:PrepareOnStartup", "false");
        builder.UseSetting("Claude:RequestsPerHour", "2");
        builder.UseSetting("Limits:SignUpsPerHour", "1000"); // the tests register many users from one address

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.AddDbContext<AppDbContext>(options => options.UseSqlite(_connection));

            services.RemoveAll<IAiCoach>();
            services.AddSingleton<IAiCoach, FakeCoach>();
        });
    }

    public async Task InitializeAsync()
    {
        await _connection.OpenAsync();
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);
        await db.Database.EnsureCreatedAsync();
        await DbSeeder.SeedAsync(db);
    }

    Task IAsyncLifetime.DisposeAsync() => _connection.DisposeAsync().AsTask();
}

public partial class WebTests(SiteFactory site) : IClassFixture<SiteFactory>
{
    private const string Password = "Test1234";

    [GeneratedRegex("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"")]
    private static partial Regex TokenPattern();

    private HttpClient NewClient() => site.CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        AllowAutoRedirect = false
    });

    internal static async Task<HttpResponseMessage> PostAsync(HttpClient client, string tokenPage, string url,
                                                             Dictionary<string, string> fields)
    {
        var html = await client.GetStringAsync(tokenPage);
        fields["__RequestVerificationToken"] = TokenPattern().Match(html).Groups[1].Value;
        return await client.PostAsync(url, new FormUrlEncodedContent(fields));
    }

    private async Task<HttpClient> LoggedInClientAsync()
    {
        var client = NewClient();
        var response = await PostAsync(client, "/Account/Register", "/Account/Register", new()
        {
            ["Email"] = $"{Guid.NewGuid():N}@example.com",
            ["Password"] = Password,
            ["ConfirmPassword"] = Password
        });

        Assert.Equal("/", response.Headers.Location?.ToString());
        return client;
    }

    [Theory]
    [InlineData("/Plan")]
    [InlineData("/Questions")]
    [InlineData("/Questions/Details/1")]
    [InlineData("/Revision")]
    [InlineData("/Companies")]
    [InlineData("/Topics")]
    [InlineData("/Settings")]
    [InlineData("/Settings/Export")]
    [InlineData("/Import")]
    public async Task VisitorsAreSentToLogin(string url)
    {
        var response = await NewClient().GetAsync(url);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Account/Login", response.Headers.Location!.AbsolutePath);
    }

    [Theory]
    [InlineData("Starter", "Greet by Name")]
    [InlineData("Interview", "Largest Element in an Array")]
    [InlineData("Pro", "First Missing Positive")]
    public async Task VisitorsCanSeeEveryLevelBeforeRegistering(string level, string firstQuestion)
    {
        var html = await NewClient().GetStringAsync($"/?level={level}");

        Assert.Contains(firstQuestion, html);
        Assert.Contains($"/Account/Register?level={level}", html);
        Assert.Contains("og:image\" content=\"https://localhost/preview/home.png", html);
    }

    [Fact]
    public async Task TheChosenLevelDecidesTheFirstPlan()
    {
        var client = NewClient();
        await PostAsync(client, "/Account/Register?level=Pro", "/Account/Register", new()
        {
            ["Level"] = "Pro",
            ["Email"] = $"{Guid.NewGuid():N}@example.com",
            ["Password"] = Password,
            ["ConfirmPassword"] = Password
        });

        Assert.Contains("/ 126", await client.GetStringAsync("/"));
    }

    [Fact]
    public async Task EveryPageOpensForALoggedInUser()
    {
        var client = await LoggedInClientAsync();

        foreach (var url in new[]
        {
            "/", "/Plan", "/Plan?week=13", "/Questions", "/Questions?search=tree&status=unsolved&page=2",
            "/Questions/Add", "/Questions/Details/1", "/Revision", "/Companies", "/Companies?search=Sum",
            "/Companies/Details/1", "/Topics", "/Topics/Details/1", "/Settings", "/Settings/Password",
            "/Settings/Delete", "/Settings/Export", "/Import", "/health"
        })
        {
            var response = await client.GetAsync(url);
            Assert.True(response.IsSuccessStatusCode, $"{url} gave {(int)response.StatusCode}");
        }

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/Questions/Details/999999")).StatusCode);
    }

    [Fact]
    public async Task ATickNeedsTheAntiforgeryToken()
    {
        var client = await LoggedInClientAsync();
        var fields = new Dictionary<string, string> { ["id"] = "1", ["stage"] = "4", ["on"] = "true" };

        var without = await client.PostAsync("/Progress/Stage", new FormUrlEncodedContent(fields));
        Assert.Equal(HttpStatusCode.BadRequest, without.StatusCode);

        var with = await PostAsync(client, "/Settings", "/Progress/Stage", fields);
        Assert.Contains("\"solved\":true", await with.Content.ReadAsStringAsync());

        fields["stage"] = "3"; // two boxes at once is not a real box
        Assert.Equal(HttpStatusCode.BadRequest, (await PostAsync(client, "/Settings", "/Progress/Stage", fields)).StatusCode);
    }

    [Theory]
    [InlineData("/Plan", "/Plan")]
    [InlineData("https://bad.example", "/")]
    [InlineData("//bad.example", "/")]
    public async Task LoginOnlyReturnsToThisSite(string returnUrl, string expected)
    {
        var client = await LoggedInClientAsync();
        var email = Regex.Match(await client.GetStringAsync("/Settings"), "[0-9a-f]{32}@example.com").Value;
        await PostAsync(client, "/Settings", "/Account/Logout", []);

        var response = await PostAsync(client, "/Account/Login", "/Account/Login", new()
        {
            ["Email"] = email, ["Password"] = Password, ["ReturnUrl"] = returnUrl
        });

        Assert.Equal(expected, response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task AiAnswersAndStopsAtTheHourlyLimit()
    {
        var client = await LoggedInClientAsync();
        var fields = new Dictionary<string, string> { ["QuestionId"] = "1", ["Mode"] = "Hint" };

        var first = await PostAsync(client, "/Settings", "/Ai/Ask", fields);
        Assert.StartsWith("Hint for ", await first.Content.ReadAsStringAsync());

        fields["Mode"] = "Review"; // a review without code
        Assert.Equal(HttpStatusCode.BadRequest, (await PostAsync(client, "/Settings", "/Ai/Ask", fields)).StatusCode);

        Assert.Equal(HttpStatusCode.TooManyRequests, (await PostAsync(client, "/Settings", "/Ai/Ask", fields)).StatusCode);
    }
}
