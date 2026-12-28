using Flex.Auth.Models.Users;
using Flex.Auth.Repositories.Interfaces;
using Flex.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Flex.Auth.Services
{
    /// <summary>
    /// Tạo tài khoản release-check (không vai trò) khi khởi động và giữ mật khẩu khớp Secret. Chạy lại an toàn.
    /// </summary>
    public class ReleaseCheckAccountService
    {
        private readonly IUserRepository _userRepository;
        private readonly IPasswordHasher<User> _passwordHasher;
        private readonly ReleaseCheckOptions _options;
        private readonly ILogger<ReleaseCheckAccountService> _logger;

        public ReleaseCheckAccountService(
            IUserRepository userRepository,
            IPasswordHasher<User> passwordHasher,
            IOptions<ReleaseCheckOptions> options,
            ILogger<ReleaseCheckAccountService> logger)
        {
            _userRepository = userRepository;
            _passwordHasher = passwordHasher;
            _options = options.Value;
            _logger = logger;
        }

        public async Task EnsureAccountAsync(CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(_options.Password))
            {
                _logger.LogInformation("ReleaseCheck: no password configured, skipping");
                return;
            }

            var user = await _userRepository.GetByUserNameAsync(ReleaseCheckOptions.UserName, ct);
            if (user is null)
            {
                user = new User
                {
                    UserName = ReleaseCheckOptions.UserName,
                    NormalizedUserName = ReleaseCheckOptions.UserName.ToUpperInvariant(),
                    FullName = ReleaseCheckOptions.UserName,
                    LockoutEnabled = true,
                    SecurityStamp = Guid.NewGuid().ToString(),
                    ConcurrencyStamp = Guid.NewGuid().ToString(),
                };
                user.PasswordHash = _passwordHasher.HashPassword(user, _options.Password);
                await _userRepository.CreateAsync(user, ct);
                _logger.LogInformation("ReleaseCheck: created account {UserName}", ReleaseCheckOptions.UserName);
                return;
            }

            if (user.PasswordHash is not null
                && _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, _options.Password) != PasswordVerificationResult.Failed)
            {
                return;
            }

            await _userRepository.UpdatePasswordHashAsync(user.Id, _passwordHasher.HashPassword(user, _options.Password), ct);
            _logger.LogInformation("ReleaseCheck: updated password of account {UserName}", ReleaseCheckOptions.UserName);
        }
    }
}
