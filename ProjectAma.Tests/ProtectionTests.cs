using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace ProjectAma.Tests;

// The same site with low limits, so a test can reach them.
public class LimitedSiteFactory : SiteFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("Limits:SignUpsPerHour", "2");
        builder.UseSetting("Limits:LoginsPerTenMinutes", "3");
    }
}

public class ProtectionTests(LimitedSiteFactory site) : IClassFixture<LimitedSiteFactory>
{
    private HttpClient NewClient() => site.CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        AllowAutoRedirect = false
    });

    private Task<HttpResponseMessage> RegisterAsync() =>
        WebTests.PostAsync(NewClient(), "/Account/Register", "/Account/Register", new()
        {
            ["Email"] = $"{Guid.NewGuid():N}@example.com",
            ["Password"] = "Test1234",
            ["ConfirmPassword"] = "Test1234"
        });

    [Fact]
    public async Task SignUpsStopAtTheLimitAndThePageStillOpens()
    {
        Assert.Equal(HttpStatusCode.Redirect, (await RegisterAsync()).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await RegisterAsync()).StatusCode);

        var refused = await RegisterAsync();
        Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);
        Assert.Contains("Too many tries", await refused.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, (await NewClient().GetAsync("/Account/Register")).StatusCode);
    }

    [Fact]
    public async Task LoginTriesStopAtTheLimitEvenForDifferentAccounts()
    {
        async Task<HttpStatusCode> TryAsync(int number) =>
            (await WebTests.PostAsync(NewClient(), "/Account/Login", "/Account/Login", new()
            {
                ["Email"] = $"nobody{number}@example.com", ["Password"] = "Wrong1234"
            })).StatusCode;

        for (var i = 0; i < 3; i++)
            Assert.Equal(HttpStatusCode.OK, await TryAsync(i));

        Assert.Equal(HttpStatusCode.TooManyRequests, await TryAsync(4));
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/Account/Login")]
    [InlineData("/no-such-page")]
    [InlineData("/js/site.js")]
    public async Task EveryAnswerCarriesTheBrowserProtections(string url)
    {
        var headers = (await NewClient().GetAsync(url)).Headers;
        var policy = headers.GetValues("Content-Security-Policy").Single();

        Assert.Contains("script-src 'self';", policy.Replace(" http://localhost:* https://localhost:* ws://localhost:* wss://localhost:*", ""));
        Assert.Contains("frame-ancestors 'none'", policy);
        Assert.Equal("nosniff", headers.GetValues("X-Content-Type-Options").Single());
    }

    // The policy above refuses scripts that stand in the HTML, so no page may have one.
    [Fact]
    public async Task NoPageHasAScriptInItsHtml()
    {
        foreach (var url in new[] { "/", "/Account/Login", "/Account/Register" })
            Assert.DoesNotContain("<script>", await NewClient().GetStringAsync(url));
    }

    [Fact]
    public async Task CookiesAreOnlySentOverHttps()
    {
        var response = await NewClient().GetAsync("/Account/Login");

        Assert.All(response.Headers.GetValues("Set-Cookie").Where(c => c.Contains("Antiforgery")),
            cookie => Assert.Contains("secure", cookie));
    }

    [Theory]
    [InlineData("/Home/StatusCode/7", HttpStatusCode.NotFound)]
    [InlineData("/Home/StatusCode/200", HttpStatusCode.NotFound)]
    [InlineData("/Home/StatusCode/99999", HttpStatusCode.NotFound)]
    [InlineData("/Home/StatusCode/403", HttpStatusCode.Forbidden)]
    public async Task TheErrorPageOnlyAcceptsErrorCodes(string url, HttpStatusCode expected) =>
        Assert.Equal(expected, (await NewClient().GetAsync(url)).StatusCode);
}
