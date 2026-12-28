using Flex.Auth.Extensions;
using Flex.Auth.Services;
using Flex.Infrastructures.Logging;
using Serilog;

var builder = WebApplication.CreateBuilder(args);
var configuration = builder.Configuration;

builder.AddAppConfigurations();

SeriLogger.Configure(builder);
Log.Information($"Start {builder.Environment.ApplicationName} up");

try
{
    builder.Services.AddConfigurationSettings(configuration);
    builder.Services.AddInfrastructure(configuration);

    var app = builder.Build();
    app.UseInfrastructure();

    // Admin đầu tiên từ cấu hình BootstrapAdmin; lỗi chỉ được log, dịch vụ vẫn khởi động để phục vụ đăng nhập.
    try
    {
        await using var scope = app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<BootstrapAdminService>().EnsureAdminAsync();
    }
    catch (Exception ex)
    {
        Log.Error(ex, "BootstrapAdmin failed: {Message}", ex.Message);
    }

    // Tài khoản kiểm tra sau triển khai; lỗi chỉ được log như trên.
    try
    {
        await using var scope = app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ReleaseCheckAccountService>().EnsureAccountAsync();
    }
    catch (Exception ex)
    {
        Log.Error(ex, "ReleaseCheck failed: {Message}", ex.Message);
    }

    app.Run();
}

catch (Exception ex)
{
    string type = ex.GetType().Name;
    if (type.Equals("StopTheHostException", StringComparison.Ordinal)) throw;

    Log.Fatal(ex, $"Unhandled exception: {ex.Message}");
}
finally
{
    Log.Information($"Shutdown {builder.Environment.ApplicationName} complete");
    Log.CloseAndFlush();
}