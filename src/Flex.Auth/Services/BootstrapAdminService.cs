using Flex.Auth.Models.Users;
using Flex.Auth.Repositories.Interfaces;
using Flex.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Flex.Auth.Services
{
    /// <summary>
    /// Tạo admin đầu tiên khi khởi động từ cấu hình BootstrapAdmin (mật khẩu lấy từ Secret).
    /// Chạy lại an toàn: chỉ tạo khi chưa có người dùng nào thuộc vai trò Admin, không ghi đè mật khẩu.
    /// </summary>
    public class BootstrapAdminService
    {
        private readonly IUserRepository _userRepository;
        private readonly IPasswordHasher<User> _passwordHasher;
        private readonly BootstrapAdminOptions _options;
        private readonly ILogger<BootstrapAdminService> _logger;

        public BootstrapAdminService(
            IUserRepository userRepository,
            IPasswordHasher<User> passwordHasher,
            IOptions<BootstrapAdminOptions> options,
            ILogger<BootstrapAdminService> logger)
        {
            _userRepository = userRepository;
            _passwordHasher = passwordHasher;
            _options = options.Value;
            _logger = logger;
        }

        public async Task EnsureAdminAsync(CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(_options.Password))
            {
                _logger.LogInformation("BootstrapAdmin: no password configured, skipping first admin creation");
                return;
            }

            if (string.IsNullOrWhiteSpace(_options.UserName))
            {
                _logger.LogError("BootstrapAdmin: password is configured but UserName is empty, skipping first admin creation");
                return;
            }

            if (await _userRepository.AnyInRoleAsync(BootstrapAdminOptions.AdminRoleName, ct))
            {
                _logger.LogInformation("BootstrapAdmin: an admin already exists, nothing to do");
                return;
            }

            if (await _userRepository.ExistsByUserNameAsync(_options.UserName, ct))
            {
                _logger.LogError("BootstrapAdmin: user {UserName} already exists without the admin role, skipping first admin creation", _options.UserName);
                return;
            }

            var user = new User
            {
                UserName = _options.UserName,
                NormalizedUserName = _options.UserName.ToUpperInvariant(),
                Email = _options.Email,
                NormalizedEmail = _options.Email?.ToUpperInvariant(),
                FullName = _options.UserName,
                EmailConfirmed = true,
                LockoutEnabled = true,
                SecurityStamp = Guid.NewGuid().ToString(),
                ConcurrencyStamp = Guid.NewGuid().ToString(),
            };
            user.PasswordHash = _passwordHasher.HashPassword(user, _options.Password);

            var userId = await _userRepository.CreateInRoleAsync(user, BootstrapAdminOptions.AdminRoleName, ct);
            if (userId is null)
            {
                _logger.LogError("BootstrapAdmin: role {RoleName} does not exist (it is reference data of the aspnetidentity Liquibase chain), first admin was not created", BootstrapAdminOptions.AdminRoleName);
                return;
            }

            _logger.LogInformation("BootstrapAdmin: created first admin {UserName} with id {UserId}", _options.UserName, userId);
        }
    }
}
