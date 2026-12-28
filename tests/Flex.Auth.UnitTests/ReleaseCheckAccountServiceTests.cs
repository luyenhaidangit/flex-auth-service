using Flex.Auth.Models.Users;
using Flex.Auth.Repositories.Interfaces;
using Flex.Auth.Services;
using Flex.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Flex.Auth.UnitTests;

public class ReleaseCheckAccountServiceTests
{
    private const string TestPassword = "Test-Only-Release-Check-1";
    private readonly PasswordHasher<User> _hasher = new();
    private readonly FakeUserRepository _repository = new();
    private readonly CapturingLogger _logger = new();

    [Fact]
    public async Task EnsureAccountAsync_WhenPasswordMissing_DoesNothing()
    {
        await CreateService(password: "").EnsureAccountAsync();

        Assert.Null(_repository.User);
        Assert.Equal(0, _repository.Reads);
    }

    [Fact]
    public async Task EnsureAccountAsync_WhenAccountMissing_CreatesItWithoutRole()
    {
        await CreateService().EnsureAccountAsync();

        var user = Assert.IsType<User>(_repository.User);
        Assert.Equal("release-check", user.UserName);
        Assert.Equal("RELEASE-CHECK", user.NormalizedUserName);
        Assert.True(Matches(user, TestPassword));
        Assert.Equal(0, _repository.RoleCalls);
    }

    [Fact]
    public async Task EnsureAccountAsync_WhenPasswordMatches_WritesNothing()
    {
        await CreateService().EnsureAccountAsync();

        await CreateService().EnsureAccountAsync();

        Assert.Equal(1, _repository.Creates);
        Assert.Equal(0, _repository.Updates);
    }

    [Fact]
    public async Task EnsureAccountAsync_WhenPasswordChanged_UpdatesHash()
    {
        await CreateService().EnsureAccountAsync();

        await CreateService(password: TestPassword + "-new").EnsureAccountAsync();

        Assert.Equal(1, _repository.Updates);
        Assert.True(Matches(_repository.User!, TestPassword + "-new"));
    }

    [Fact]
    public async Task EnsureAccountAsync_NeverLogsPasswordOrHash()
    {
        await CreateService().EnsureAccountAsync();
        var firstHash = _repository.User!.PasswordHash!;
        await CreateService(password: TestPassword + "-new").EnsureAccountAsync();

        Assert.NotEmpty(_logger.Messages);
        Assert.DoesNotContain(_logger.Messages, message => message.Contains(TestPassword)
            || message.Contains(firstHash) || message.Contains(_repository.User.PasswordHash!));
    }

    private bool Matches(User user, string password) =>
        _hasher.VerifyHashedPassword(user, user.PasswordHash!, password) != PasswordVerificationResult.Failed;

    private ReleaseCheckAccountService CreateService(string password = TestPassword) =>
        new(_repository, _hasher, Options.Create(new ReleaseCheckOptions { Password = password }), _logger);

    private sealed class FakeUserRepository : IUserRepository
    {
        public User? User { get; private set; }
        public int Reads { get; private set; }
        public int Creates { get; private set; }
        public int Updates { get; private set; }
        public int RoleCalls { get; private set; }

        public Task<User?> GetByUserNameAsync(string userName, CancellationToken ct = default)
        {
            Reads++;
            return Task.FromResult(User);
        }

        public Task<long> CreateAsync(User user, CancellationToken ct = default)
        {
            Creates++;
            User = user;
            return Task.FromResult(1L);
        }

        public Task UpdatePasswordHashAsync(long userId, string passwordHash, CancellationToken ct = default)
        {
            Updates++;
            User!.PasswordHash = passwordHash;
            return Task.CompletedTask;
        }

        public Task<long?> CreateInRoleAsync(User user, string roleName, CancellationToken ct = default)
        {
            RoleCalls++;
            return Task.FromResult<long?>(1);
        }

        public Task<bool> ExistsByUserNameAsync(string userName, CancellationToken ct = default) =>
            throw new NotSupportedException();

        public Task<bool> AnyInRoleAsync(string roleName, CancellationToken ct = default) =>
            throw new NotSupportedException();

        public Task<IEnumerable<User>> GetAllAsync(CancellationToken ct = default) =>
            throw new NotSupportedException();
    }

    private sealed class CapturingLogger : ILogger<ReleaseCheckAccountService>
    {
        public List<string> Messages { get; } = new();

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter) => Messages.Add(formatter(state, exception));
    }
}
