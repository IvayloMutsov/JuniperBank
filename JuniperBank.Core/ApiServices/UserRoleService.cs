using JuniperBank.Core.Contracts;
using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.Text;

namespace JuniperBank.Core.ApiServices
{
    public class UserRoleService : IUserRoleService
    {
        private readonly RoleManager<IdentityRole<Guid>> _roleManager;

        public UserRoleService(RoleManager<IdentityRole<Guid>> roleManager)
        {
            _roleManager = roleManager;
        }

        public async Task<IdentityResult> CreateAsync(string roleName)
        {
            if (string.IsNullOrWhiteSpace(roleName))
            {
                return IdentityResult.Failed(
                    new IdentityError
                    {
                        Description = "Role name cannot be empty."
                    });
            }

            var existingRole = await _roleManager.FindByNameAsync(roleName);

            if (existingRole != null)
            {
                return IdentityResult.Failed(
                    new IdentityError
                    {
                        Description = "A role with this name already exists."
                    });
            }

            var role = new IdentityRole<Guid>
            {
                Id = Guid.NewGuid(),
                Name = roleName,
                NormalizedName = roleName.ToUpperInvariant()
            };

            return await _roleManager.CreateAsync(role);
        }

        public async Task<IdentityResult> DeleteAsync(Guid id)
        {
            var role = await _roleManager.FindByIdAsync(id.ToString());

            if (role == null)
            {
                return IdentityResult.Failed(
                    new IdentityError
                    {
                        Description = "Role not found."
                    });
            }

            return await _roleManager.DeleteAsync(role);
        }

        public async Task<IEnumerable<IdentityRole<Guid>>> GetAllRolesAsync()
        {
            return _roleManager.Roles.ToList();
        }

        public async Task<IdentityRole<Guid>?> GetByIdAsync(Guid id)
        {
            return await _roleManager.FindByIdAsync(id.ToString());
        }

        public async Task<IdentityRole<Guid>?> GetByNameAsync(string roleName)
        {
            if (string.IsNullOrWhiteSpace(roleName))
                return null;

            return await _roleManager.FindByNameAsync(roleName);
        }

        public async Task<IdentityResult> UpdateAsync(Guid id, string newName)
        {
            if (string.IsNullOrWhiteSpace(newName))
            {
                return IdentityResult.Failed(
                    new IdentityError
                    {
                        Description = "Role name cannot be empty."
                    });
            }

            var role = await _roleManager.FindByIdAsync(id.ToString());

            if (role == null)
            {
                return IdentityResult.Failed(
                    new IdentityError
                    {
                        Description = "Role not found."
                    });
            }

            var existingRole = await _roleManager.FindByNameAsync(newName);

            if (existingRole != null && existingRole.Id != id)
            {
                return IdentityResult.Failed(
                    new IdentityError
                    {
                        Description = "A role with this name already exists."
                    });
            }

            role.Name = newName;
            role.NormalizedName = newName.ToUpperInvariant();

            return await _roleManager.UpdateAsync(role);
        }
    }
}
