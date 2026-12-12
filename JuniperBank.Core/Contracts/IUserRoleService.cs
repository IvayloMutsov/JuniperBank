using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.Text;

namespace JuniperBank.Core.Contracts
{
    public interface IUserRoleService
    {
        Task<IEnumerable<IdentityRole<Guid>>> GetAllRolesAsync();

        Task<IdentityRole<Guid>?> GetByIdAsync(Guid id);

        Task<IdentityRole<Guid>?> GetByNameAsync(string roleName);

        Task<IdentityResult> CreateAsync(string roleName);

        Task<IdentityResult> UpdateAsync(Guid id, string newName);

        Task<IdentityResult> DeleteAsync(Guid id);
    }
}
