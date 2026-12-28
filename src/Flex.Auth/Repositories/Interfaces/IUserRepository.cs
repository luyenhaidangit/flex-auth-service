using Flex.Domain.Entities;

namespace Flex.Auth.Repositories.Interfaces
{
    public interface IUserRepository
    {
        Task<User?> GetByUserNameAsync(string userName, CancellationToken ct = default);
        Task<bool> ExistsByUserNameAsync(string userName, CancellationToken ct = default);
        Task<long> CreateAsync(User user, CancellationToken ct = default);
        Task UpdatePasswordHashAsync(long userId, string passwordHash, CancellationToken ct = default);
        Task<IEnumerable<User>> GetAllAsync(CancellationToken ct = default);
        Task<bool> AnyInRoleAsync(string roleName, CancellationToken ct = default);
        /// <returns>Id người dùng mới, hoặc null khi vai trò chưa tồn tại (không tạo gì).</returns>
        Task<long?> CreateInRoleAsync(User user, string roleName, CancellationToken ct = default);
    }
}
