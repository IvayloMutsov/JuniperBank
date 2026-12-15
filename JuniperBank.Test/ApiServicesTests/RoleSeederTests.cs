
using JuniperBank.Core;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using NUnit.Framework.Legacy;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

[TestFixture]
public class RoleSeederTests
{
    private Mock<RoleManager<IdentityRole<Guid>>> _roleManager = null!;
    private Mock<IServiceProvider> _serviceProvider = null!;

    private readonly List<string> _createdRoles = new();

    [SetUp]
    public void Setup()
    {
        var store = new Mock<IRoleStore<IdentityRole<Guid>>>();

        _roleManager = new Mock<RoleManager<IdentityRole<Guid>>>(
            store.Object,
            Array.Empty<IRoleValidator<IdentityRole<Guid>>>(),
            Mock.Of<ILookupNormalizer>(),
            new IdentityErrorDescriber(),
            Mock.Of<ILogger<RoleManager<IdentityRole<Guid>>>>());

        _serviceProvider = new Mock<IServiceProvider>();

        _serviceProvider
            .Setup(x => x.GetService(
                typeof(RoleManager<IdentityRole<Guid>>)))
            .Returns(_roleManager.Object);

        _createdRoles.Clear();

        _roleManager
            .Setup(x => x.CreateAsync(
                It.IsAny<IdentityRole<Guid>>()))
            .Callback<IdentityRole<Guid>>(role =>
                _createdRoles.Add(role.Name!))
            .ReturnsAsync(IdentityResult.Success);
    }

    [Test]
    public async Task SeedRolesAsync_WhenNoRolesExist_CreatesAllRoles()
    {
        // Arrange
        _roleManager
            .Setup(x => x.RoleExistsAsync(It.IsAny<string>()))
            .ReturnsAsync(false);

        // Act
        await RoleSeeder.SeedRolesAsync(_serviceProvider.Object);

        // Assert
        Assert.That(_createdRoles, Has.Count.EqualTo(3));

        Assert.That(_createdRoles, Does.Contain("User"));
        Assert.That(_createdRoles, Does.Contain("Admin"));
        Assert.That(_createdRoles, Does.Contain("BankTeller"));
    }

    [Test]
    public async Task SeedRolesAsync_WhenAllRolesExist_DoesNotCreateRoles()
    {
        // Arrange
        _roleManager
            .Setup(x => x.RoleExistsAsync(It.IsAny<string>()))
            .ReturnsAsync(true);

        // Act
        await RoleSeeder.SeedRolesAsync(_serviceProvider.Object);

        // Assert
        Assert.That(_createdRoles, Is.Empty);

        _roleManager.Verify(
            x => x.CreateAsync(It.IsAny<IdentityRole<Guid>>()),
            Times.Never);
    }

    [Test]
    public async Task SeedRolesAsync_WhenSomeRolesExist_CreatesOnlyMissingRoles()
    {
        // Arrange
        _roleManager
            .Setup(x => x.RoleExistsAsync(It.IsAny<string>()))
            .ReturnsAsync((string role) => role == "User");

        // Act
        await RoleSeeder.SeedRolesAsync(_serviceProvider.Object);

        // Assert
        Assert.That(_createdRoles, Has.Count.EqualTo(2));

        Assert.That(_createdRoles, Does.Contain("Admin"));
        Assert.That(_createdRoles, Does.Contain("BankTeller"));

        Assert.That(_createdRoles, Does.Not.Contain("User"));
    }

    [Test]
    public async Task SeedRolesAsync_CreatesRolesWithCorrectNames()
    {
        // Arrange
        _roleManager
            .Setup(x => x.RoleExistsAsync(It.IsAny<string>()))
            .ReturnsAsync(false);

        // Act
        await RoleSeeder.SeedRolesAsync(_serviceProvider.Object);

        // Assert
        CollectionAssert.AreEqual(
            new[] { "User", "Admin", "BankTeller" },
            _createdRoles);
    }

    [Test]
    public async Task SeedRolesAsync_ChecksWhetherEachRoleExists()
    {
        // Arrange
        _roleManager
            .Setup(x => x.RoleExistsAsync(It.IsAny<string>()))
            .ReturnsAsync(false);

        // Act
        await RoleSeeder.SeedRolesAsync(_serviceProvider.Object);

        // Assert
        _roleManager.Verify(
            x => x.RoleExistsAsync("User"),
            Times.Once);

        _roleManager.Verify(
            x => x.RoleExistsAsync("Admin"),
            Times.Once);

        _roleManager.Verify(
            x => x.RoleExistsAsync("BankTeller"),
            Times.Once);
    }

    [Test]
    public void SeedRolesAsync_WhenRoleCreationFails_ThrowsException()
    {
        // Arrange
        _roleManager
            .Setup(x => x.RoleExistsAsync(It.IsAny<string>()))
            .ReturnsAsync(false);

        _roleManager
            .Setup(x => x.CreateAsync(It.IsAny<IdentityRole<Guid>>()))
            .ReturnsAsync(IdentityResult.Failed(
                new IdentityError
                {
                    Description = "Database error"
                }));

        // Act & Assert
        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            async () => await RoleSeeder.SeedRolesAsync(
                _serviceProvider.Object));

        Assert.That(exception!.Message, Does.Contain("Database error"));
    }
}
