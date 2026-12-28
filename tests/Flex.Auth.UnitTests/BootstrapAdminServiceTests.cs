using Flex.Auth.Models.Users;
using Flex.Auth.Repositories.Interfaces;
using Flex.Auth.Services;
using Flex.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Flex.Auth.UnitTests;

public class BootstrapAdminServiceTests
{
    private const string TestPassword = "Test-Only-P@ssw0rd-12345";

    [Fact]
    public async Task EnsureAdminAsync_WhenPasswordMissing_CreatesNothing()
    {
        var repository = new FakeUserRepository();
        var service = CreateService(repository, password: "");

        await service.EnsureAdminAsync();

        Assert.Empty(repository.CreatedUsers);
        Assert.Equal(0, repository.AnyInRoleCalls);
    }

    [Fact]
    public async Task EnsureAdminAsync_WhenAdminAlreadyExists_DoesNotCreateOrOverwrite()
    {
        var repository = new FakeUserRepository { AdminExists = true };
        var service = CreateService(repository);

        await service.EnsureAdminAsync();
        await service.EnsureAdminAsync();

        Assert.Empty(repository.CreatedUsers);
    }

    [Fact]
    public async Task EnsureAdminAsync_WhenNoAdmin_CreatesExactlyOneHashedAdmin()
    {
        var repository = new FakeUserRepository();
        var service = CreateService(repository);

        await service.EnsureAdminAsync();

        var created = Assert.Single(repository.CreatedUsers);
        Assert.Equal("admin-test", created.User.UserName);
        Assert.Equal("ADMIN-TEST", created.User.NormalizedUserName);
        Assert.Equal(BootstrapAdminOptions.AdminRoleName, created.RoleName);
        Assert.NotEqual(TestPassword, created.User.PasswordHash);
        var verify = new PasswordHasher<User>()
            .VerifyHashedPassword(created.User, created.User.PasswordHash!, TestPassword);
        Assert.NotEqual(PasswordVerificationResult.Failed, verify);
    }

    [Fact]
    public async Task EnsureAdminAsync_NeverLogsPasswordOrHash()
    {
        var repository = new FakeUserRepository();
        var logger = new CapturingLogger();
        var service = CreateService(repository, logger: logger);

        await service.EnsureAdminAsync();
        repository.AdminExists = true;
        await service.EnsureAdminAsync();

        Assert.NotEmpty(logger.Messages);
        var hash = repository.CreatedUsers.Single().User.PasswordHash!;
        Assert.DoesNotContain(logger.Messages, m => m.Contains(TestPassword) || m.Contains(hash));
    }

    private static BootstrapAdminService CreateService(
        FakeUserRepository repository, string password = TestPassword, ILogger<BootstrapAdminService>? logger = null)
    {
        var options = Options.Create(new BootstrapAdminOptions
        {
            UserName = "admin-test",
            Email = "admin-test@example.test",
            Password = password,
        });

        return new BootstrapAdminService(
            repository, new PasswordHasher<User>(), options, logger ?? new CapturingLogger());
    }

    private sealed class FakeUserRepository : IUserRepository
    {
        public bool AdminExists { get; set; }
        public int AnyInRoleCalls { get; private set; }
        public List<(User User, string RoleName)> CreatedUsers { get; } = new();

        public Task<bool> AnyInRoleAsync(string roleName, CancellationToken ct = default)
        {
            AnyInRoleCalls++;
            return Task.FromResult(AdminExists);
        }

        public Task<long?> CreateInRoleAsync(User user, string roleName, CancellationToken ct = default)
        {
            CreatedUsers.Add((user, roleName));
            AdminExists = true;
            return Task.FromResult<long?>(CreatedUsers.Count);
        }

        public Task<bool> ExistsByUserNameAsync(string userName, CancellationToken ct = default) =>
            Task.FromResult(CreatedUsers.Any(c => c.User.UserName == userName));

        public Task<User?> GetByUserNameAsync(string userName, CancellationToken ct = default) =>
            throw new NotSupportedException();

        public Task<long> CreateAsync(User user, CancellationToken ct = default) =>
            throw new NotSupportedException();

        public Task UpdatePasswordHashAsync(long userId, string passwordHash, CancellationToken ct = default) =>
            throw new NotSupportedException();

        public Task<IEnumerable<User>> GetAllAsync(CancellationToken ct = default) =>
            throw new NotSupportedException();
    }

    private sealed class CapturingLogger : ILogger<BootstrapAdminService>
    {
        public List<string> Messages { get; } = new();

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter) => Messages.Add(formatter(state, exception));
    }
}
