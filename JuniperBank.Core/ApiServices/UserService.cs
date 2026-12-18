using JuniperBank.Core.Contracts;
using JuniperBank.Core.Dtos;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace JuniperBank.Core.ApiServices
{
    public class UserService : IUserService
    {
        private readonly UserManager<BankUser> _userManager;
        private readonly RoleManager<IdentityRole<Guid>> _roleManager;

        public UserService(UserManager<BankUser> userManager, RoleManager<IdentityRole<Guid>> roleManager)
        {
            _userManager = userManager;
            _roleManager = roleManager;
        }

        public async Task<BankUser?> GetByIdAsync(Guid id)
        {
            var user = await _userManager.FindByIdAsync(id.ToString());

            return user != null && !user.IsDeleted ? user : null;
        }

        public async Task<BankUser?> GetByUsernameAsync(string username)
        {
            if (string.IsNullOrWhiteSpace(username))
                return null;

            var user = await _userManager.FindByNameAsync(username);

            return user != null && !user.IsDeleted ? user : null;
        }

        public async Task<IEnumerable<BankUser?>> GetByEmailAsync(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return Enumerable.Empty<BankUser?>();

            return await _userManager.Users
                .Where(u => !u.IsDeleted && u.Email == email)
                .ToListAsync();
        }

        public async Task<IEnumerable<BankUser>> GetAllAsync()
        {
            return await _userManager.Users
                .Where(u => !u.IsDeleted)
                .ToListAsync();
        }

        public async Task<IdentityResult> CreateAsync(BankUser user, string password)
        {
            if (user == null)
            {
                return IdentityResult.Failed(new IdentityError
                {
                    Description = "User cannot be null."
                });
            }

            if (string.IsNullOrWhiteSpace(password))
            {
                return IdentityResult.Failed(new IdentityError
                {
                    Description = "Password cannot be empty."
                });
            }

            user.Id = Guid.NewGuid();
            user.DateCreated = DateTime.UtcNow;
            user.DateLastUpdated = DateTime.UtcNow;
            user.IsDeleted = false;
            user.DateDeleted = null;

            return await _userManager.CreateAsync(user, password);
        }

        public async Task<IdentityResult> UpdateAsync(BankUser user)
        {
            if (user == null)
            {
                return IdentityResult.Failed(new IdentityError
                {
                    Description = "User cannot be null."
                });
            }

            var existingUser = await _userManager.FindByIdAsync(user.Id.ToString());

            if (existingUser == null || existingUser.IsDeleted)
            {
                return IdentityResult.Failed(new IdentityError
                {
                    Description = "User not found."
                });
            }

            existingUser.FirstName = user.FirstName;
            existingUser.LastName = user.LastName;
            existingUser.ProfileImageUrl = user.ProfileImageUrl;
            existingUser.UserName = user.UserName;
            existingUser.Email = user.Email;

            existingUser.DateLastUpdated = DateTime.UtcNow;

            return await _userManager.UpdateAsync(existingUser);
        }

        public async Task<IdentityResult> DeleteAsync(Guid id)
        {
            var user = await _userManager.FindByIdAsync(id.ToString());

            if (user == null || user.IsDeleted)
            {
                return IdentityResult.Failed(new IdentityError
                {
                    Description = "User not found."
                });
            }

            // Soft delete
            user.IsDeleted = true;
            user.DateDeleted = DateTime.UtcNow;
            user.DateLastUpdated = DateTime.UtcNow;

            return await _userManager.UpdateAsync(user);
        }

        public async Task<IdentityResult> AssignRoleAsync(Guid userId, string role)
        {
            var user = await GetByIdAsync(userId);

            if (user == null)
            {
                return IdentityResult.Failed(new IdentityError
                {
                    Description = "User not found."
                });
            }

            if (string.IsNullOrWhiteSpace(role))
            {
                return IdentityResult.Failed(new IdentityError
                {
                    Description = "Role name cannot be empty."
                });
            }

            if (!await _roleManager.RoleExistsAsync(role))
            {
                return IdentityResult.Failed(new IdentityError
                {
                    Description = "Role does not exist."
                });
            }

            if (await _userManager.IsInRoleAsync(user, role))
                return IdentityResult.Success;

            return await _userManager.AddToRoleAsync(user, role);
        }

        public async Task<IdentityResult> RemoveRoleAsync(Guid userId, string role)
        {
            var user = await GetByIdAsync(userId);

            if (user == null)
            {
                return IdentityResult.Failed(new IdentityError
                {
                    Description = "User not found."
                });
            }

            if (string.IsNullOrWhiteSpace(role))
            {
                return IdentityResult.Failed(new IdentityError
                {
                    Description = "Role name cannot be empty."
                });
            }

            if (!await _userManager.IsInRoleAsync(user, role))
                return IdentityResult.Success;

            return await _userManager.RemoveFromRoleAsync(user, role);
        }

        public async Task<IEnumerable<string>> GetRolesAsync(Guid userId)
        {
            var user = await GetByIdAsync(userId);

            if (user == null)
                return Enumerable.Empty<string>();

            return await _userManager.GetRolesAsync(user);
        }

        public async Task<bool> IsInRoleAsync(Guid userId, string role)
        {
            if (string.IsNullOrWhiteSpace(role))
                return false;

            var user = await GetByIdAsync(userId);

            if (user == null)
                return false;

            return await _userManager.IsInRoleAsync(user, role);
        }

        public async Task<IdentityResult> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword)
        {
            var user = await GetByIdAsync(userId);

            if (user == null)
            {
                return IdentityResult.Failed(new IdentityError
                {
                    Description = "User not found."
                });
            }

            if (string.IsNullOrWhiteSpace(currentPassword) ||
                string.IsNullOrWhiteSpace(newPassword))
            {
                return IdentityResult.Failed(new IdentityError
                {
                    Description = "Current password and new password are required."
                });
            }

            var result = await _userManager.ChangePasswordAsync(user, currentPassword, newPassword);

            if (result.Succeeded)
            {
                user.DateLastUpdated = DateTime.UtcNow;

                var updateResult = await _userManager.UpdateAsync(user);

                if (!updateResult.Succeeded)
                    return updateResult;
            }

            return result;
        }
    }
}