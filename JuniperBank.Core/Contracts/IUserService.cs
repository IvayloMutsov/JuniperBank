using JuniperBank.Core.Dtos;
using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.Text;

namespace JuniperBank.Core.Contracts
{
    public interface IUserService
    {
        Task<BankUser?> GetByIdAsync(Guid id);

        Task<BankUser?> GetByUsernameAsync(string username);

        Task<IEnumerable<BankUser?>> GetByEmailAsync(string email);

        Task<IEnumerable<BankUser>> GetAllAsync();

        Task<IdentityResult> CreateAsync(BankUser user, string password);

        Task<IdentityResult> UpdateAsync(BankUser user);

        Task<IdentityResult> DeleteAsync(Guid id);

        Task<IdentityResult> AssignRoleAsync(Guid userId, string role);

        Task<IdentityResult> RemoveRoleAsync(Guid userId, string role);

        Task<IEnumerable<string>> GetRolesAsync(Guid userId);

        Task<bool> IsInRoleAsync(Guid userId, string role);

        Task<IdentityResult> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword);
    }
}
