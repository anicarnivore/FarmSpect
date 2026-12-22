using FarmSpect.Services;
using Microsoft.AspNetCore.Http;
using NUnit.Framework;

namespace FarmSpect.Tests;

[TestFixture]
public class LocalizationServiceTests
{
    private static LocalizationService CreateServiceWithLanguage(string? cookieValue)
    {
        var httpContext = new DefaultHttpContext();
        if (cookieValue is not null)
        {
            httpContext.Request.Headers.Append("Cookie", $"{LocalizationService.CookieName}={cookieValue}");
        }

        var accessor = new HttpContextAccessor { HttpContext = httpContext };
        return new LocalizationService(accessor);
    }

    [Test]
    public void T_ReturnsEnglish_WhenNoLanguageCookieIsSet()
    {
        // Arrange
        var loc = CreateServiceWithLanguage(null);

        // Act
        var result = loc.T("Admin_Title");

        // Assert
        Assert.That(result, Is.EqualTo("Admin Control Panel"));
    }

    [Test]
    public void T_ReturnsTagalog_WhenCookieIsTl()
    {
        // Arrange
        var loc = CreateServiceWithLanguage("tl");

        // Act
        var result = loc.T("Admin_Title");

        // Assert
        Assert.That(result, Is.EqualTo("Panel ng Admin"));
    }

    [Test]
    public void T_ReturnsKeyName_WhenKeyDoesNotExist()
    {
        // Arrange (edge case: unknown key)
        var loc = CreateServiceWithLanguage("tl");

        // Act
        var result = loc.T("NonExistent_Key_123");

        // Assert
        Assert.That(result, Is.EqualTo("NonExistent_Key_123"));
    }
}