using System.Text.Json;
using Flex.Auth.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace Flex.Auth.UnitTests;

public class VersionEndpointTests
{
    [Theory]
    [InlineData("sha-0123456789ab", "sha-0123456789ab")]
    [InlineData(null, "unknown")]
    public void GetVersion_ReturnsRunningVersion(string? appVersion, string expected)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["APP_VERSION"] = appVersion })
            .Build();
        // Action không dùng IAuthService.
        var controller = new AuthController(NullLogger<AuthController>.Instance, null!);

        var result = Assert.IsType<OkObjectResult>(controller.GetVersion(configuration));

        Assert.Equal($$"""{"version":"{{expected}}"}""", JsonSerializer.Serialize(result.Value));
    }

    [Fact]
    public void GetVersion_AllowsAnonymous()
    {
        var action = typeof(AuthController).GetMethod(nameof(AuthController.GetVersion))!;

        Assert.NotEmpty(action.GetCustomAttributes(typeof(AllowAnonymousAttribute), inherit: true));
    }
}
