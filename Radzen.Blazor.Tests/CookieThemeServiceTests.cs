using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using System;
using System.Globalization;
using System.Linq;
using Xunit;

namespace Radzen.Blazor.Tests
{
    public class CookieThemeServiceTests
    {
        private static ThemeService CreateThemeService(TestContext ctx, string cookies)
        {
            ctx.JSInterop.Mode = JSRuntimeMode.Loose;
            ctx.JSInterop.Setup<string>("Radzen.getCookies").SetResult(cookies);
            ctx.Services.AddScoped<ThemeService>();

            return ctx.Services.GetRequiredService<ThemeService>();
        }

        [Theory]
        [InlineData("Theme=dark")]
        [InlineData("other=1; Theme=dark")]
        [InlineData("nameless; Theme=dark")]
        [InlineData("other=1; nameless; Theme=dark")]
        [InlineData("; Theme=dark")]
        public void CookieThemeService_AppliesThemeCookie_WhenOtherCookiesHaveNoValue(string cookies)
        {
            using var ctx = new TestContext();
            var themeService = CreateThemeService(ctx, cookies);

            using var cookieThemeService = new CookieThemeService(ctx.JSInterop.JSRuntime, themeService, Options.Create(new CookieThemeServiceOptions()));

            Assert.Equal("dark", themeService.Theme);
        }

        [Theory]
        [InlineData("")]
        [InlineData("nameless")]
        [InlineData("other=1")]
        [InlineData("Theme")]
        public void CookieThemeService_KeepsTheme_WhenNoThemeCookieValueIsPresent(string cookies)
        {
            using var ctx = new TestContext();
            var themeService = CreateThemeService(ctx, cookies);
            themeService.SetTheme("material", false);

            using var cookieThemeService = new CookieThemeService(ctx.JSInterop.JSRuntime, themeService, Options.Create(new CookieThemeServiceOptions()));

            Assert.Equal("material", themeService.Theme);
        }

        [Fact]
        public void CookieThemeService_WritesExpiryInUtc()
        {
            using var ctx = new TestContext();
            var themeService = CreateThemeService(ctx, "");
            var options = new CookieThemeServiceOptions { Duration = TimeSpan.FromHours(1) };

            using var cookieThemeService = new CookieThemeService(ctx.JSInterop.JSRuntime, themeService, Options.Create(options));

            themeService.SetTheme("dark");

            var cookie = (string)ctx.JSInterop.Invocations["Radzen.setCookie"].Single().Arguments[0]!;
            var expires = cookie.Split("; ").Single(part => part.StartsWith("expires=", StringComparison.Ordinal))["expires=".Length..];
            var expiration = DateTimeOffset.ParseExact(expires, "R", CultureInfo.InvariantCulture);

            Assert.Equal(DateTime.UtcNow.AddHours(1), expiration.UtcDateTime, TimeSpan.FromMinutes(1));
        }
    }
}
