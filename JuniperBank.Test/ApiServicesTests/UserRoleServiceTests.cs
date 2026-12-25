
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using JuniperBank.Core.ApiServices;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;

namespace JuniperBank.Tests.ApiServices
{
    [TestFixture]
    public class UserRoleServiceTests
    {
        private Mock<RoleManager<IdentityRole<Guid>>> _roleManagerMock = null!;
        private UserRoleService _service = null!;

        [SetUp]
        public void SetUp()
        {
            var store = new Mock<IRoleStore<IdentityRole<Guid>>>();

            _roleManagerMock = new Mock<RoleManager<IdentityRole<Guid>>>(
                store.Object,
                Array.Empty<IRoleValidator<IdentityRole<Guid>>>(),
                new UpperInvariantLookupNormalizer(),
                new IdentityErrorDescriber(),
                Mock.Of<ILogger<RoleManager<IdentityRole<Guid>>>>()
            );

            _service = new UserRoleService(_roleManagerMock.Object);
        }

        // CREATE TESTS

        [Test]
        public async Task CreateAsync_ValidRoleName_ReturnsSuccess()
        {
            // Arrange
            const string roleName = "Admin";

            _roleManagerMock
                .Setup(x => x.FindByNameAsync(roleName))
                .ReturnsAsync((IdentityRole<Guid>?)null);

            _roleManagerMock
                .Setup(x => x.CreateAsync(It.IsAny<IdentityRole<Guid>>()))
                .ReturnsAsync(IdentityResult.Success);

            // Act
            var result = await _service.CreateAsync(roleName);

            // Assert
            Assert.That(result.Succeeded, Is.True);

            _roleManagerMock.Verify(x =>
                x.CreateAsync(It.Is<IdentityRole<Guid>>(r =>
                    r.Name == roleName &&
                    r.NormalizedName == "ADMIN" &&
                    r.Id != Guid.Empty)),
                Times.Once);
        }

        [TestCase("")]
        [TestCase(" ")]
        [TestCase(null)]
        public async Task CreateAsync_EmptyRoleName_ReturnsFailure(
            string? roleName)
        {
            // Act
            var result = await _service.CreateAsync(roleName!);

            // Assert
            Assert.That(result.Succeeded, Is.False);
            Assert.That(
                result.Errors.First().Description,
                Is.EqualTo("Role name cannot be empty."));

            _roleManagerMock.Verify(
                x => x.FindByNameAsync(It.IsAny<string>()),
                Times.Never);

            _roleManagerMock.Verify(
                x => x.CreateAsync(It.IsAny<IdentityRole<Guid>>()),
                Times.Never);
        }

        [Test]
        public async Task CreateAsync_RoleAlreadyExists_ReturnsFailure()
        {
            // Arrange
            const string roleName = "Admin";

            _roleManagerMock
                .Setup(x => x.FindByNameAsync(roleName))
                .ReturnsAsync(new IdentityRole<Guid>
                {
                    Id = Guid.NewGuid(),
                    Name = roleName
                });

            // Act
            var result = await _service.CreateAsync(roleName);

            // Assert
            Assert.That(result.Succeeded, Is.False);
            Assert.That(
                result.Errors.First().Description,
                Is.EqualTo("A role with this name already exists."));

            _roleManagerMock.Verify(
                x => x.CreateAsync(It.IsAny<IdentityRole<Guid>>()),
                Times.Never);
        }

        // DELETE TESTS

        [Test]
        public async Task DeleteAsync_ExistingRole_ReturnsSuccess()
        {
            // Arrange
            var roleId = Guid.NewGuid();

            var role = new IdentityRole<Guid>
            {
                Id = roleId,
                Name = "Admin"
            };

            _roleManagerMock
                .Setup(x => x.FindByIdAsync(roleId.ToString()))
                .ReturnsAsync(role);

            _roleManagerMock
                .Setup(x => x.DeleteAsync(role))
                .ReturnsAsync(IdentityResult.Success);

            // Act
            var result = await _service.DeleteAsync(roleId);

            // Assert
            Assert.That(result.Succeeded, Is.True);

            _roleManagerMock.Verify(
                x => x.DeleteAsync(role),
                Times.Once);
        }

        [Test]
        public async Task DeleteAsync_RoleDoesNotExist_ReturnsFailure()
        {
            // Arrange
            var roleId = Guid.NewGuid();

            _roleManagerMock
                .Setup(x => x.FindByIdAsync(roleId.ToString()))
                .ReturnsAsync((IdentityRole<Guid>?)null);

            // Act
            var result = await _service.DeleteAsync(roleId);

            // Assert
            Assert.That(result.Succeeded, Is.False);
            Assert.That(
                result.Errors.First().Description,
                Is.EqualTo("Role not found."));

            _roleManagerMock.Verify(
                x => x.DeleteAsync(It.IsAny<IdentityRole<Guid>>()),
                Times.Never);
        }

        // GET ALL ROLES TESTS

        [Test]
        public async Task GetAllRolesAsync_ReturnsAllRoles()
        {
            // Arrange
            var roles = new List<IdentityRole<Guid>>
            {
                new IdentityRole<Guid>
                {
                    Id = Guid.NewGuid(),
                    Name = "Admin"
                },
                new IdentityRole<Guid>
                {
                    Id = Guid.NewGuid(),
                    Name = "User"
                }
            };

            _roleManagerMock
                .Setup(x => x.Roles)
                .Returns(roles.AsQueryable());

            // Act
            var result = await _service.GetAllRolesAsync();

            // Assert
            Assert.That(result.Count(), Is.EqualTo(2));
            Assert.That(
                result.Select(r => r.Name),
                Is.EquivalentTo(new[] { "Admin", "User" }));
        }

        [Test]
        public async Task GetAllRolesAsync_NoRoles_ReturnsEmptyCollection()
        {
            // Arrange
            _roleManagerMock
                .Setup(x => x.Roles)
                .Returns(Enumerable.Empty<IdentityRole<Guid>>()
                    .AsQueryable());

            // Act
            var result = await _service.GetAllRolesAsync();

            // Assert
            Assert.That(result, Is.Empty);
        }

        // GET BY ID TESTS

        [Test]
        public async Task GetByIdAsync_ExistingRole_ReturnsRole()
        {
            // Arrange
            var roleId = Guid.NewGuid();

            var role = new IdentityRole<Guid>
            {
                Id = roleId,
                Name = "Admin"
            };

            _roleManagerMock
                .Setup(x => x.FindByIdAsync(roleId.ToString()))
                .ReturnsAsync(role);

            // Act
            var result = await _service.GetByIdAsync(roleId);

            // Assert
            Assert.That(result, Is.Not.Null);
            Assert.That(result!.Id, Is.EqualTo(roleId));
            Assert.That(result.Name, Is.EqualTo("Admin"));
        }

        [Test]
        public async Task GetByIdAsync_NonExistingRole_ReturnsNull()
        {
            // Arrange
            var roleId = Guid.NewGuid();

            _roleManagerMock
                .Setup(x => x.FindByIdAsync(roleId.ToString()))
                .ReturnsAsync((IdentityRole<Guid>?)null);

            // Act
            var result = await _service.GetByIdAsync(roleId);

            // Assert
            Assert.That(result, Is.Null);
        }

        // GET BY NAME TESTS

        [Test]
        public async Task GetByNameAsync_ExistingRole_ReturnsRole()
        {
            // Arrange
            const string roleName = "Admin";

            var role = new IdentityRole<Guid>
            {
                Id = Guid.NewGuid(),
                Name = roleName
            };

            _roleManagerMock
                .Setup(x => x.FindByNameAsync(roleName))
                .ReturnsAsync(role);

            // Act
            var result = await _service.GetByNameAsync(roleName);

            // Assert
            Assert.That(result, Is.Not.Null);
            Assert.That(result!.Name, Is.EqualTo(roleName));
        }

        [TestCase("")]
        [TestCase(" ")]
        [TestCase(null)]
        public async Task GetByNameAsync_EmptyName_ReturnsNull(
            string? roleName)
        {
            // Act
            var result = await _service.GetByNameAsync(roleName!);

            // Assert
            Assert.That(result, Is.Null);

            _roleManagerMock.Verify(
                x => x.FindByNameAsync(It.IsAny<string>()),
                Times.Never);
        }

        [Test]
        public async Task GetByNameAsync_NonExistingRole_ReturnsNull()
        {
            // Arrange
            const string roleName = "Unknown";

            _roleManagerMock
                .Setup(x => x.FindByNameAsync(roleName))
                .ReturnsAsync((IdentityRole<Guid>?)null);

            // Act
            var result = await _service.GetByNameAsync(roleName);

            // Assert
            Assert.That(result, Is.Null);
        }

        // UPDATE TESTS

        [Test]
        public async Task UpdateAsync_ValidData_ReturnsSuccess()
        {
            // Arrange
            var roleId = Guid.NewGuid();

            var role = new IdentityRole<Guid>
            {
                Id = roleId,
                Name = "User",
                NormalizedName = "USER"
            };

            _roleManagerMock
                .Setup(x => x.FindByIdAsync(roleId.ToString()))
                .ReturnsAsync(role);

            _roleManagerMock
                .Setup(x => x.FindByNameAsync("Moderator"))
                .ReturnsAsync((IdentityRole<Guid>?)null);

            _roleManagerMock
                .Setup(x => x.UpdateAsync(role))
                .ReturnsAsync(IdentityResult.Success);

            // Act
            var result = await _service.UpdateAsync(
                roleId,
                "Moderator");

            // Assert
            Assert.That(result.Succeeded, Is.True);
            Assert.That(role.Name, Is.EqualTo("Moderator"));
            Assert.That(role.NormalizedName, Is.EqualTo("MODERATOR"));

            _roleManagerMock.Verify(
                x => x.UpdateAsync(role),
                Times.Once);
        }

        [TestCase("")]
        [TestCase(" ")]
        [TestCase(null)]
        public async Task UpdateAsync_EmptyName_ReturnsFailure(
            string? newName)
        {
            // Arrange
            var roleId = Guid.NewGuid();

            // Act
            var result = await _service.UpdateAsync(roleId, newName!);

            // Assert
            Assert.That(result.Succeeded, Is.False);
            Assert.That(
                result.Errors.First().Description,
                Is.EqualTo("Role name cannot be empty."));

            _roleManagerMock.Verify(
                x => x.FindByIdAsync(It.IsAny<string>()),
                Times.Never);

            _roleManagerMock.Verify(
                x => x.UpdateAsync(It.IsAny<IdentityRole<Guid>>()),
                Times.Never);
        }

        [Test]
        public async Task UpdateAsync_RoleDoesNotExist_ReturnsFailure()
        {
            // Arrange
            var roleId = Guid.NewGuid();

            _roleManagerMock
                .Setup(x => x.FindByIdAsync(roleId.ToString()))
                .ReturnsAsync((IdentityRole<Guid>?)null);

            // Act
            var result = await _service.UpdateAsync(
                roleId,
                "Moderator");

            // Assert
            Assert.That(result.Succeeded, Is.False);
            Assert.That(
                result.Errors.First().Description,
                Is.EqualTo("Role not found."));

            _roleManagerMock.Verify(
                x => x.UpdateAsync(It.IsAny<IdentityRole<Guid>>()),
                Times.Never);
        }

        [Test]
        public async Task UpdateAsync_NameBelongsToAnotherRole_ReturnsFailure()
        {
            // Arrange
            var roleId = Guid.NewGuid();

            var role = new IdentityRole<Guid>
            {
                Id = roleId,
                Name = "User"
            };

            var existingRole = new IdentityRole<Guid>
            {
                Id = Guid.NewGuid(),
                Name = "Admin"
            };

            _roleManagerMock
                .Setup(x => x.FindByIdAsync(roleId.ToString()))
                .ReturnsAsync(role);

            _roleManagerMock
                .Setup(x => x.FindByNameAsync("Admin"))
                .ReturnsAsync(existingRole);

            // Act
            var result = await _service.UpdateAsync(roleId, "Admin");

            // Assert
            Assert.That(result.Succeeded, Is.False);
            Assert.That(
                result.Errors.First().Description,
                Is.EqualTo("A role with this name already exists."));

            _roleManagerMock.Verify(
                x => x.UpdateAsync(It.IsAny<IdentityRole<Guid>>()),
                Times.Never);
        }

        [Test]
        public async Task UpdateAsync_SameRoleName_ReturnsSuccess()
        {
            // Arrange
            var roleId = Guid.NewGuid();

            var role = new IdentityRole<Guid>
            {
                Id = roleId,
                Name = "Admin"
            };

            _roleManagerMock
                .Setup(x => x.FindByIdAsync(roleId.ToString()))
                .ReturnsAsync(role);

            _roleManagerMock
                .Setup(x => x.FindByNameAsync("Admin"))
                .ReturnsAsync(role);

            _roleManagerMock
                .Setup(x => x.UpdateAsync(role))
                .ReturnsAsync(IdentityResult.Success);

            // Act
            var result = await _service.UpdateAsync(roleId, "Admin");

            // Assert
            Assert.That(result.Succeeded, Is.True);

            _roleManagerMock.Verify(
                x => x.UpdateAsync(role),
                Times.Once);
        }
    }
}