
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using JuniperBank.Core.ApiServices;
using JuniperBank.Core.Dtos;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;

namespace JuniperBank.Tests.ApiServices
{
    [TestFixture]
    public class UserServiceTests
    {
        private Mock<UserManager<BankUser>> _userManagerMock = null!;
        private Mock<RoleManager<IdentityRole<Guid>>> _roleManagerMock = null!;
        private UserService _service = null!;
        private TestUserDbContext _context = null!;

        [SetUp]
        public void SetUp()
        {
            var options = new DbContextOptionsBuilder<TestUserDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            _context = new TestUserDbContext(options);

            var userStore = new Mock<IUserStore<BankUser>>();

            _userManagerMock = new Mock<UserManager<BankUser>>(
                userStore.Object,
                Options.Create(new IdentityOptions()),
                Mock.Of<IPasswordHasher<BankUser>>(),
                Array.Empty<IUserValidator<BankUser>>(),
                Array.Empty<IPasswordValidator<BankUser>>(),
                Mock.Of<ILookupNormalizer>(),
                new IdentityErrorDescriber(),
                Mock.Of<IServiceProvider>(),
                Mock.Of<ILogger<UserManager<BankUser>>>());

            _userManagerMock
                .Setup(x => x.Users)
                .Returns(_context.Users);

            var roleStore = new Mock<IRoleStore<IdentityRole<Guid>>>();

            _roleManagerMock = new Mock<RoleManager<IdentityRole<Guid>>>(
                roleStore.Object,
                Array.Empty<IRoleValidator<IdentityRole<Guid>>>(),
                new UpperInvariantLookupNormalizer(),
                new IdentityErrorDescriber(),
                Mock.Of<ILogger<RoleManager<IdentityRole<Guid>>>>());

            _service = new UserService(
                _userManagerMock.Object,
                _roleManagerMock.Object);
        }

        [TearDown]
        public void TearDown()
        {
            _context.Dispose();
        }

        private static BankUser CreateUser(
            Guid? id = null,
            string username = "testuser",
            string email = "test@example.com",
            bool isDeleted = false)
        {
            return new BankUser
            {
                Id = id ?? Guid.NewGuid(),
                UserName = username,
                Email = email,
                FirstName = "John",
                LastName = "Doe",
                IsDeleted = isDeleted
            };
        }

        private void AddUser(BankUser user)
        {
            _context.Users.Add(user);
            _context.SaveChanges();
        }

        // GET BY ID

        [Test]
        public async Task GetByIdAsync_ExistingUser_ReturnsUser()
        {
            var user = CreateUser();

            _userManagerMock
                .Setup(x => x.FindByIdAsync(user.Id.ToString()))
                .ReturnsAsync(user);

            var result = await _service.GetByIdAsync(user.Id);

            Assert.That(result, Is.Not.Null);
            Assert.That(result!.Id, Is.EqualTo(user.Id));
        }

        [Test]
        public async Task GetByIdAsync_UserDoesNotExist_ReturnsNull()
        {
            var userId = Guid.NewGuid();

            _userManagerMock
                .Setup(x => x.FindByIdAsync(userId.ToString()))
                .ReturnsAsync((BankUser?)null);

            var result = await _service.GetByIdAsync(userId);

            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task GetByIdAsync_DeletedUser_ReturnsNull()
        {
            var user = CreateUser(isDeleted: true);

            _userManagerMock
                .Setup(x => x.FindByIdAsync(user.Id.ToString()))
                .ReturnsAsync(user);

            var result = await _service.GetByIdAsync(user.Id);

            Assert.That(result, Is.Null);
        }

        // GET BY USERNAME

        [Test]
        public async Task GetByUsernameAsync_ExistingUser_ReturnsUser()
        {
            var user = CreateUser();

            _userManagerMock
                .Setup(x => x.FindByNameAsync(user.UserName!))
                .ReturnsAsync(user);

            var result = await _service.GetByUsernameAsync(user.UserName!);

            Assert.That(result, Is.Not.Null);
            Assert.That(result!.UserName, Is.EqualTo(user.UserName));
        }

        [TestCase("")]
        [TestCase(" ")]
        [TestCase(null)]
        public async Task GetByUsernameAsync_EmptyUsername_ReturnsNull(
            string? username)
        {
            var result = await _service.GetByUsernameAsync(username!);

            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task GetByUsernameAsync_DeletedUser_ReturnsNull()
        {
            var user = CreateUser(isDeleted: true);

            _userManagerMock
                .Setup(x => x.FindByNameAsync(user.UserName!))
                .ReturnsAsync(user);

            var result = await _service.GetByUsernameAsync(user.UserName!);

            Assert.That(result, Is.Null);
        }

        // GET BY EMAIL

        [Test]
        public async Task GetByEmailAsync_ExistingUsers_ReturnsMatchingUsers()
        {
            const string email = "test@example.com";

            AddUser(CreateUser(email: email));
            AddUser(CreateUser(email: email));
            AddUser(CreateUser(email: "other@example.com"));

            var result = (await _service.GetByEmailAsync(email)).ToList();

            Assert.That(result.Count, Is.EqualTo(2));
            Assert.That(result.All(x => x!.Email == email), Is.True);
        }

        [Test]
        public async Task GetByEmailAsync_DeletedUsers_AreExcluded()
        {
            const string email = "test@example.com";

            AddUser(CreateUser(email: email));
            AddUser(CreateUser(email: email, isDeleted: true));

            var result = (await _service.GetByEmailAsync(email)).ToList();

            Assert.That(result.Count, Is.EqualTo(1));
        }

        [TestCase("")]
        [TestCase(" ")]
        [TestCase(null)]
        public async Task GetByEmailAsync_EmptyEmail_ReturnsEmptyCollection(
            string? email)
        {
            var result = await _service.GetByEmailAsync(email!);

            Assert.That(result, Is.Empty);
        }

        // GET ALL

        [Test]
        public async Task GetAllAsync_ReturnsOnlyNonDeletedUsers()
        {
            AddUser(CreateUser());
            AddUser(CreateUser());
            AddUser(CreateUser(isDeleted: true));

            var result = (await _service.GetAllAsync()).ToList();

            Assert.That(result.Count, Is.EqualTo(2));
            Assert.That(result.All(x => !x.IsDeleted), Is.True);
        }

        [Test]
        public async Task GetAllAsync_NoUsers_ReturnsEmptyCollection()
        {
            var result = await _service.GetAllAsync();

            Assert.That(result, Is.Empty);
        }

        // CREATE

        [Test]
        public async Task CreateAsync_ValidUser_ReturnsSuccess()
        {
            var user = CreateUser();

            _userManagerMock
                .Setup(x => x.CreateAsync(user, "Password123!"))
                .ReturnsAsync(IdentityResult.Success);

            var result = await _service.CreateAsync(user, "Password123!");

            Assert.That(result.Succeeded, Is.True);
            Assert.That(user.Id, Is.Not.EqualTo(Guid.Empty));
            Assert.That(user.IsDeleted, Is.False);
            Assert.That(user.DateDeleted, Is.Null);
            Assert.That(user.DateCreated, Is.Not.EqualTo(default(DateTime)));
            Assert.That(user.DateLastUpdated, Is.Not.EqualTo(default(DateTime)));
        }

        [Test]
        public async Task CreateAsync_NullUser_ReturnsFailure()
        {
            var result = await _service.CreateAsync(null!, "Password123!");

            Assert.That(result.Succeeded, Is.False);
            Assert.That(
                result.Errors.First().Description,
                Is.EqualTo("User cannot be null."));
        }

        [TestCase("")]
        [TestCase(" ")]
        [TestCase(null)]
        public async Task CreateAsync_EmptyPassword_ReturnsFailure(
            string? password)
        {
            var user = CreateUser();

            var result = await _service.CreateAsync(user, password!);

            Assert.That(result.Succeeded, Is.False);
            Assert.That(
                result.Errors.First().Description,
                Is.EqualTo("Password cannot be empty."));
        }

        // UPDATE

        [Test]
        public async Task UpdateAsync_ValidUser_ReturnsSuccess()
        {
            var userId = Guid.NewGuid();

            var existingUser = CreateUser(id: userId);

            var updatedUser = new BankUser
            {
                Id = userId,
                FirstName = "Jane",
                LastName = "Smith",
                UserName = "jane",
                Email = "jane@example.com",
                ProfileImageUrl = "profile.jpg"
            };

            _userManagerMock
                .Setup(x => x.FindByIdAsync(userId.ToString()))
                .ReturnsAsync(existingUser);

            _userManagerMock
                .Setup(x => x.UpdateAsync(existingUser))
                .ReturnsAsync(IdentityResult.Success);

            var result = await _service.UpdateAsync(updatedUser);

            Assert.That(result.Succeeded, Is.True);
            Assert.That(existingUser.FirstName, Is.EqualTo("Jane"));
            Assert.That(existingUser.LastName, Is.EqualTo("Smith"));
            Assert.That(existingUser.UserName, Is.EqualTo("jane"));
            Assert.That(existingUser.Email, Is.EqualTo("jane@example.com"));
            Assert.That(
                existingUser.ProfileImageUrl,
                Is.EqualTo("profile.jpg"));
        }

        [Test]
        public async Task UpdateAsync_NullUser_ReturnsFailure()
        {
            var result = await _service.UpdateAsync(null!);

            Assert.That(result.Succeeded, Is.False);
            Assert.That(
                result.Errors.First().Description,
                Is.EqualTo("User cannot be null."));
        }

        [Test]
        public async Task UpdateAsync_UserDoesNotExist_ReturnsFailure()
        {
            var user = CreateUser();

            _userManagerMock
                .Setup(x => x.FindByIdAsync(user.Id.ToString()))
                .ReturnsAsync((BankUser?)null);

            var result = await _service.UpdateAsync(user);

            Assert.That(result.Succeeded, Is.False);
            Assert.That(
                result.Errors.First().Description,
                Is.EqualTo("User not found."));
        }

        [Test]
        public async Task UpdateAsync_DeletedUser_ReturnsFailure()
        {
            var user = CreateUser(isDeleted: true);

            _userManagerMock
                .Setup(x => x.FindByIdAsync(user.Id.ToString()))
                .ReturnsAsync(user);

            var result = await _service.UpdateAsync(user);

            Assert.That(result.Succeeded, Is.False);
            Assert.That(
                result.Errors.First().Description,
                Is.EqualTo("User not found."));
        }


        // DELETE (SOFT DELETE)

        [Test]
        public async Task DeleteAsync_ExistingUser_SoftDeletesUser()
        {
            var user = CreateUser();

            _userManagerMock
                .Setup(x => x.FindByIdAsync(user.Id.ToString()))
                .ReturnsAsync(user);

            _userManagerMock
                .Setup(x => x.UpdateAsync(user))
                .ReturnsAsync(IdentityResult.Success);

            var result = await _service.DeleteAsync(user.Id);

            Assert.That(result.Succeeded, Is.True);
            Assert.That(user.IsDeleted, Is.True);
            Assert.That(user.DateDeleted, Is.Not.Null);
            Assert.That(user.DateLastUpdated, Is.Not.EqualTo(default(DateTime)));

            _userManagerMock.Verify(
                x => x.UpdateAsync(user),
                Times.Once);

            _userManagerMock.Verify(
                x => x.DeleteAsync(It.IsAny<BankUser>()),
                Times.Never);
        }

        [Test]
        public async Task DeleteAsync_UserDoesNotExist_ReturnsFailure()
        {
            var userId = Guid.NewGuid();

            _userManagerMock
                .Setup(x => x.FindByIdAsync(userId.ToString()))
                .ReturnsAsync((BankUser?)null);

            var result = await _service.DeleteAsync(userId);

            Assert.That(result.Succeeded, Is.False);
            Assert.That(
                result.Errors.First().Description,
                Is.EqualTo("User not found."));

            _userManagerMock.Verify(
                x => x.UpdateAsync(It.IsAny<BankUser>()),
                Times.Never);
        }

        [Test]
        public async Task DeleteAsync_AlreadyDeletedUser_ReturnsFailure()
        {
            var user = CreateUser(isDeleted: true);

            _userManagerMock
                .Setup(x => x.FindByIdAsync(user.Id.ToString()))
                .ReturnsAsync(user);

            var result = await _service.DeleteAsync(user.Id);

            Assert.That(result.Succeeded, Is.False);
            Assert.That(
                result.Errors.First().Description,
                Is.EqualTo("User not found."));

            _userManagerMock.Verify(
                x => x.UpdateAsync(It.IsAny<BankUser>()),
                Times.Never);
        }

        // ASSIGN ROLE

        [Test]
        public async Task AssignRoleAsync_ValidRole_ReturnsSuccess()
        {
            var user = CreateUser();

            _userManagerMock
                .Setup(x => x.FindByIdAsync(user.Id.ToString()))
                .ReturnsAsync(user);

            _roleManagerMock
                .Setup(x => x.RoleExistsAsync("Admin"))
                .ReturnsAsync(true);

            _userManagerMock
                .Setup(x => x.IsInRoleAsync(user, "Admin"))
                .ReturnsAsync(false);

            _userManagerMock
                .Setup(x => x.AddToRoleAsync(user, "Admin"))
                .ReturnsAsync(IdentityResult.Success);

            var result = await _service.AssignRoleAsync(user.Id, "Admin");

            Assert.That(result.Succeeded, Is.True);

            _userManagerMock.Verify(
                x => x.AddToRoleAsync(user, "Admin"),
                Times.Once);
        }

        [Test]
        public async Task AssignRoleAsync_UserDoesNotExist_ReturnsFailure()
        {
            var userId = Guid.NewGuid();

            _userManagerMock
                .Setup(x => x.FindByIdAsync(userId.ToString()))
                .ReturnsAsync((BankUser?)null);

            var result = await _service.AssignRoleAsync(userId, "Admin");

            Assert.That(result.Succeeded, Is.False);
            Assert.That(
                result.Errors.First().Description,
                Is.EqualTo("User not found."));

            _roleManagerMock.Verify(
                x => x.RoleExistsAsync(It.IsAny<string>()),
                Times.Never);
        }

        [TestCase("")]
        [TestCase(" ")]
        [TestCase(null)]
        public async Task AssignRoleAsync_EmptyRole_ReturnsFailure(
            string? role)
        {
            var user = CreateUser();

            _userManagerMock
                .Setup(x => x.FindByIdAsync(user.Id.ToString()))
                .ReturnsAsync(user);

            var result = await _service.AssignRoleAsync(user.Id, role!);

            Assert.That(result.Succeeded, Is.False);
            Assert.That(
                result.Errors.First().Description,
                Is.EqualTo("Role name cannot be empty."));

            _roleManagerMock.Verify(
                x => x.RoleExistsAsync(It.IsAny<string>()),
                Times.Never);
        }

        [Test]
        public async Task AssignRoleAsync_RoleDoesNotExist_ReturnsFailure()
        {
            var user = CreateUser();

            _userManagerMock
                .Setup(x => x.FindByIdAsync(user.Id.ToString()))
                .ReturnsAsync(user);

            _roleManagerMock
                .Setup(x => x.RoleExistsAsync("Admin"))
                .ReturnsAsync(false);

            var result = await _service.AssignRoleAsync(user.Id, "Admin");

            Assert.That(result.Succeeded, Is.False);
            Assert.That(
                result.Errors.First().Description,
                Is.EqualTo("Role does not exist."));

            _userManagerMock.Verify(
                x => x.AddToRoleAsync(
                    It.IsAny<BankUser>(),
                    It.IsAny<string>()),
                Times.Never);
        }

        [Test]
        public async Task AssignRoleAsync_UserAlreadyHasRole_ReturnsSuccess()
        {
            var user = CreateUser();

            _userManagerMock
                .Setup(x => x.FindByIdAsync(user.Id.ToString()))
                .ReturnsAsync(user);

            _roleManagerMock
                .Setup(x => x.RoleExistsAsync("Admin"))
                .ReturnsAsync(true);

            _userManagerMock
                .Setup(x => x.IsInRoleAsync(user, "Admin"))
                .ReturnsAsync(true);

            var result = await _service.AssignRoleAsync(user.Id, "Admin");

            Assert.That(result.Succeeded, Is.True);

            _userManagerMock.Verify(
                x => x.AddToRoleAsync(user, "Admin"),
                Times.Never);
        }


        // REMOVE ROLE

        [Test]
        public async Task RemoveRoleAsync_UserHasRole_RemovesRole()
        {
            var user = CreateUser();

            _userManagerMock
                .Setup(x => x.FindByIdAsync(user.Id.ToString()))
                .ReturnsAsync(user);

            _userManagerMock
                .Setup(x => x.IsInRoleAsync(user, "Admin"))
                .ReturnsAsync(true);

            _userManagerMock
                .Setup(x => x.RemoveFromRoleAsync(user, "Admin"))
                .ReturnsAsync(IdentityResult.Success);

            var result = await _service.RemoveRoleAsync(user.Id, "Admin");

            Assert.That(result.Succeeded, Is.True);

            _userManagerMock.Verify(
                x => x.RemoveFromRoleAsync(user, "Admin"),
                Times.Once);
        }

        [Test]
        public async Task RemoveRoleAsync_UserDoesNotExist_ReturnsFailure()
        {
            var userId = Guid.NewGuid();

            _userManagerMock
                .Setup(x => x.FindByIdAsync(userId.ToString()))
                .ReturnsAsync((BankUser?)null);

            var result = await _service.RemoveRoleAsync(userId, "Admin");

            Assert.That(result.Succeeded, Is.False);
            Assert.That(
                result.Errors.First().Description,
                Is.EqualTo("User not found."));
        }

        [TestCase("")]
        [TestCase(" ")]
        [TestCase(null)]
        public async Task RemoveRoleAsync_EmptyRole_ReturnsFailure(
            string? role)
        {
            var user = CreateUser();

            _userManagerMock
                .Setup(x => x.FindByIdAsync(user.Id.ToString()))
                .ReturnsAsync(user);

            var result = await _service.RemoveRoleAsync(user.Id, role!);

            Assert.That(result.Succeeded, Is.False);
            Assert.That(
                result.Errors.First().Description,
                Is.EqualTo("Role name cannot be empty."));

            _userManagerMock.Verify(
                x => x.IsInRoleAsync(
                    It.IsAny<BankUser>(),
                    It.IsAny<string>()),
                Times.Never);
        }

        [Test]
        public async Task RemoveRoleAsync_UserDoesNotHaveRole_ReturnsSuccess()
        {
            var user = CreateUser();

            _userManagerMock
                .Setup(x => x.FindByIdAsync(user.Id.ToString()))
                .ReturnsAsync(user);

            _userManagerMock
                .Setup(x => x.IsInRoleAsync(user, "Admin"))
                .ReturnsAsync(false);

            var result = await _service.RemoveRoleAsync(user.Id, "Admin");

            Assert.That(result.Succeeded, Is.True);

            _userManagerMock.Verify(
                x => x.RemoveFromRoleAsync(
                    It.IsAny<BankUser>(),
                    It.IsAny<string>()),
                Times.Never);
        }

        // GET ROLES

        [Test]
        public async Task GetRolesAsync_ExistingUser_ReturnsRoles()
        {
            var user = CreateUser();

            var roles = new List<string>
            {
                "Admin",
                "User"
            };

            _userManagerMock
                .Setup(x => x.FindByIdAsync(user.Id.ToString()))
                .ReturnsAsync(user);

            _userManagerMock
                .Setup(x => x.GetRolesAsync(user))
                .ReturnsAsync(roles);

            var result = await _service.GetRolesAsync(user.Id);

            Assert.That(
                result,
                Is.EquivalentTo(new[] { "Admin", "User" }));
        }

        [Test]
        public async Task GetRolesAsync_UserDoesNotExist_ReturnsEmptyCollection()
        {
            var userId = Guid.NewGuid();

            _userManagerMock
                .Setup(x => x.FindByIdAsync(userId.ToString()))
                .ReturnsAsync((BankUser?)null);

            var result = await _service.GetRolesAsync(userId);

            Assert.That(result, Is.Empty);

            _userManagerMock.Verify(
                x => x.GetRolesAsync(It.IsAny<BankUser>()),
                Times.Never);
        }

        [Test]
        public async Task GetRolesAsync_DeletedUser_ReturnsEmptyCollection()
        {
            var user = CreateUser(isDeleted: true);

            _userManagerMock
                .Setup(x => x.FindByIdAsync(user.Id.ToString()))
                .ReturnsAsync(user);

            var result = await _service.GetRolesAsync(user.Id);

            Assert.That(result, Is.Empty);
        }

        // IS IN ROLE

        [Test]
        public async Task IsInRoleAsync_UserHasRole_ReturnsTrue()
        {
            var user = CreateUser();

            _userManagerMock
                .Setup(x => x.FindByIdAsync(user.Id.ToString()))
                .ReturnsAsync(user);

            _userManagerMock
                .Setup(x => x.IsInRoleAsync(user, "Admin"))
                .ReturnsAsync(true);

            var result = await _service.IsInRoleAsync(user.Id, "Admin");

            Assert.That(result, Is.True);
        }

        [Test]
        public async Task IsInRoleAsync_UserDoesNotHaveRole_ReturnsFalse()
        {
            var user = CreateUser();

            _userManagerMock
                .Setup(x => x.FindByIdAsync(user.Id.ToString()))
                .ReturnsAsync(user);

            _userManagerMock
                .Setup(x => x.IsInRoleAsync(user, "Admin"))
                .ReturnsAsync(false);

            var result = await _service.IsInRoleAsync(user.Id, "Admin");

            Assert.That(result, Is.False);
        }

        [TestCase("")]
        [TestCase(" ")]
        [TestCase(null)]
        public async Task IsInRoleAsync_EmptyRole_ReturnsFalse(
            string? role)
        {
            var result = await _service.IsInRoleAsync(
                Guid.NewGuid(),
                role!);

            Assert.That(result, Is.False);

            _userManagerMock.Verify(
                x => x.FindByIdAsync(It.IsAny<string>()),
                Times.Never);
        }

        [Test]
        public async Task IsInRoleAsync_UserDoesNotExist_ReturnsFalse()
        {
            var userId = Guid.NewGuid();

            _userManagerMock
                .Setup(x => x.FindByIdAsync(userId.ToString()))
                .ReturnsAsync((BankUser?)null);

            var result = await _service.IsInRoleAsync(userId, "Admin");

            Assert.That(result, Is.False);

            _userManagerMock.Verify(
                x => x.IsInRoleAsync(
                    It.IsAny<BankUser>(),
                    It.IsAny<string>()),
                Times.Never);
        }

        [Test]
        public async Task IsInRoleAsync_DeletedUser_ReturnsFalse()
        {
            var user = CreateUser(isDeleted: true);

            _userManagerMock
                .Setup(x => x.FindByIdAsync(user.Id.ToString()))
                .ReturnsAsync(user);

            var result = await _service.IsInRoleAsync(user.Id, "Admin");

            Assert.That(result, Is.False);
        }


        // CHANGE PASSWORD

        [Test]
        public async Task ChangePasswordAsync_ValidPasswords_ReturnsSuccess()
        {
            var user = CreateUser();

            _userManagerMock
                .Setup(x => x.FindByIdAsync(user.Id.ToString()))
                .ReturnsAsync(user);

            _userManagerMock
                .Setup(x => x.ChangePasswordAsync(
                    user,
                    "OldPassword123!",
                    "NewPassword123!"))
                .ReturnsAsync(IdentityResult.Success);

            _userManagerMock
                .Setup(x => x.UpdateAsync(user))
                .ReturnsAsync(IdentityResult.Success);

            var result = await _service.ChangePasswordAsync(
                user.Id,
                "OldPassword123!",
                "NewPassword123!");

            Assert.That(result.Succeeded, Is.True);

            _userManagerMock.Verify(
                x => x.ChangePasswordAsync(
                    user,
                    "OldPassword123!",
                    "NewPassword123!"),
                Times.Once);

            _userManagerMock.Verify(
                x => x.UpdateAsync(user),
                Times.Once);
        }

        [Test]
        public async Task ChangePasswordAsync_UserDoesNotExist_ReturnsFailure()
        {
            var userId = Guid.NewGuid();

            _userManagerMock
                .Setup(x => x.FindByIdAsync(userId.ToString()))
                .ReturnsAsync((BankUser?)null);

            var result = await _service.ChangePasswordAsync(
                userId,
                "OldPassword123!",
                "NewPassword123!");

            Assert.That(result.Succeeded, Is.False);
            Assert.That(
                result.Errors.First().Description,
                Is.EqualTo("User not found."));
        }

        [TestCase("", "NewPassword123!")]
        [TestCase("OldPassword123!", "")]
        [TestCase(" ", "NewPassword123!")]
        [TestCase("OldPassword123!", " ")]
        [TestCase(null, "NewPassword123!")]
        [TestCase("OldPassword123!", null)]
        public async Task ChangePasswordAsync_EmptyPasswords_ReturnsFailure(
            string? currentPassword,
            string? newPassword)
        {
            var user = CreateUser();

            _userManagerMock
                .Setup(x => x.FindByIdAsync(user.Id.ToString()))
                .ReturnsAsync(user);

            var result = await _service.ChangePasswordAsync(
                user.Id,
                currentPassword!,
                newPassword!);

            Assert.That(result.Succeeded, Is.False);
            Assert.That(
                result.Errors.First().Description,
                Is.EqualTo(
                    "Current password and new password are required."));

            _userManagerMock.Verify(
                x => x.ChangePasswordAsync(
                    It.IsAny<BankUser>(),
                    It.IsAny<string>(),
                    It.IsAny<string>()),
                Times.Never);
        }

        [Test]
        public async Task ChangePasswordAsync_ChangePasswordFails_ReturnsFailure()
        {
            var user = CreateUser();

            var failure = IdentityResult.Failed(
                new IdentityError
                {
                    Description = "Invalid password."
                });

            _userManagerMock
                .Setup(x => x.FindByIdAsync(user.Id.ToString()))
                .ReturnsAsync(user);

            _userManagerMock
                .Setup(x => x.ChangePasswordAsync(
                    user,
                    "WrongPassword",
                    "NewPassword123!"))
                .ReturnsAsync(failure);

            var result = await _service.ChangePasswordAsync(
                user.Id,
                "WrongPassword",
                "NewPassword123!");

            Assert.That(result.Succeeded, Is.False);
            Assert.That(
                result.Errors.First().Description,
                Is.EqualTo("Invalid password."));

            _userManagerMock.Verify(
                x => x.UpdateAsync(It.IsAny<BankUser>()),
                Times.Never);
        }

        [Test]
        public async Task ChangePasswordAsync_UserUpdateFails_ReturnsUpdateFailure()
        {
            var user = CreateUser();

            var updateFailure = IdentityResult.Failed(
                new IdentityError
                {
                    Description = "Update failed."
                });

            _userManagerMock
                .Setup(x => x.FindByIdAsync(user.Id.ToString()))
                .ReturnsAsync(user);

            _userManagerMock
                .Setup(x => x.ChangePasswordAsync(
                    user,
                    "OldPassword123!",
                    "NewPassword123!"))
                .ReturnsAsync(IdentityResult.Success);

            _userManagerMock
                .Setup(x => x.UpdateAsync(user))
                .ReturnsAsync(updateFailure);

            var result = await _service.ChangePasswordAsync(
                user.Id,
                "OldPassword123!",
                "NewPassword123!");

            Assert.That(result.Succeeded, Is.False);
            Assert.That(
                result.Errors.First().Description,
                Is.EqualTo("Update failed."));
        }
    }

    // EF Core InMemory test context

    public class TestUserDbContext : DbContext
    {
        public TestUserDbContext(
            DbContextOptions<TestUserDbContext> options)
            : base(options)
        {
        }

        public DbSet<BankUser> Users => Set<BankUser>();
    }
}

