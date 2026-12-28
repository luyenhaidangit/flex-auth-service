using Flex.Domain.Entities;
using Flex.Auth.Repositories.Interfaces;
using Flex.Infrastructures.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Flex.Auth.Repositories
{
    public class UserRepository : IUserRepository
    {
        private readonly IdentityDbContext _context;

        public UserRepository(IdentityDbContext context)
        {
            _context = context;
        }

        public Task<User?> GetByUserNameAsync(string userName, CancellationToken ct = default)
        {
            var normalizedUserName = userName.ToUpperInvariant();
            var result = _context.Users.AsNoTracking()
                .FirstOrDefaultAsync(u => u.NormalizedUserName == normalizedUserName, ct);
            return result;
        }

        public async Task<bool> ExistsByUserNameAsync(string userName, CancellationToken ct = default)
        {
            var count = await _context.Users.AsNoTracking()
                .Where(u => u.UserName!.ToLower() == userName.ToLower())
                .CountAsync(ct);

            return count > 0;
        }

        public async Task<long> CreateAsync(User user, CancellationToken ct = default)
        {
            await _context.Users.AddAsync(user, ct);
            await _context.SaveChangesAsync(ct);
            return user.Id;
        }

        public async Task UpdatePasswordHashAsync(long userId, string passwordHash, CancellationToken ct = default)
        {
            var user = await _context.Users.FirstAsync(u => u.Id == userId, ct);
            user.PasswordHash = passwordHash;
            await _context.SaveChangesAsync(ct);
        }

        public async Task<bool> AnyInRoleAsync(string roleName, CancellationToken ct = default)
        {
            var normalizedRoleName = roleName.ToUpperInvariant();
            var exists = await (
                from ur in _context.UserRoles.AsNoTracking()
                join r in _context.Roles.AsNoTracking() on ur.RoleId equals r.Id
                where r.NormalizedName == normalizedRoleName
                select ur.UserId).AnyAsync(ct);

            return exists;
        }

        public async Task<long?> CreateInRoleAsync(User user, string roleName, CancellationToken ct = default)
        {
            var normalizedRoleName = roleName.ToUpperInvariant();
            var role = await _context.Roles.AsNoTracking()
                .FirstOrDefaultAsync(r => r.NormalizedName == normalizedRoleName, ct);
            if (role is null)
            {
                return null;
            }

            // Một transaction để lỗi giữa chừng không để lại người dùng không có vai trò.
            await using var transaction = await _context.Database.BeginTransactionAsync(ct);
            await _context.Users.AddAsync(user, ct);
            await _context.SaveChangesAsync(ct);
            await _context.UserRoles.AddAsync(new UserRole { UserId = user.Id, RoleId = role.Id }, ct);
            await _context.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            return user.Id;
        }

        public async Task<IEnumerable<User>> GetAllAsync(CancellationToken ct = default)
        {
            return await _context.Users
                .AsNoTracking()
                .OrderBy(u => u.UserName)
                .ToListAsync(ct);
        }
    }
}
