
using JuniperBank.Core.ApiServices;
using JuniperBank.Core.Contracts;
using JuniperBank.Core.Dtos;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace JuniperBank.Tests.ApiServices
{
    [TestFixture]
    public class BankCardServiceTests
    {
        private TestBankDbContext _dbContext = null!;
        private BankCardService _service = null!;
        private Mock<UserManager<BankUser>> _userManagerMock = null!;

        [SetUp]
        public void SetUp()
        {
            var options = new DbContextOptionsBuilder<TestBankDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            _dbContext = new TestBankDbContext(options);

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

            _service = new BankCardService(
                _dbContext,
                _userManagerMock.Object);
        }

        [TearDown]
        public void TearDown()
        {
            _dbContext.Dispose();
        }

        private static BankUser CreateUser(Guid? id = null)
        {
            return new BankUser
            {
                Id = id ?? Guid.NewGuid(),
                FirstName = "John",
                LastName = "Doe",
                UserName = "johndoe",
                Email = "john@example.com"
            };
        }

        private static BankCard CreateCard(
            Guid? userId = null,
            bool isDeleted = false)
        {
            return new BankCard
            {
                UserId = userId ?? Guid.NewGuid(),
                CardNumber = "1234 5678 9012 3456",
                Iban = "BG00123456789012345678901234",
                CVV = "123",
                ExpirationDate = DateOnly.FromDateTime(
                    DateTime.UtcNow.AddYears(5)),
                Balance = 100,
                CardHolderName = "John Doe",
                IsDeleted = isDeleted
            };
        }

        private void AddCard(BankCard card)
        {
            _dbContext.BankCards.Add(card);
            _dbContext.SaveChanges();
        }

        // CREATE CARD

        [Test]
        public async Task CreateCardAsync_ExistingUser_CreatesCard()
        {
            var user = CreateUser();

            _userManagerMock
                .Setup(x => x.FindByIdAsync(user.Id.ToString()))
                .ReturnsAsync(user);

            var result = await _service.CreateCardAsync(user.Id);

            Assert.That(result, Is.Not.Null);
            Assert.That(result.UserId, Is.EqualTo(user.Id));
            Assert.That(result.CardHolderName, Is.EqualTo("John Doe"));
            Assert.That(result.Balance, Is.EqualTo(0.0));
            Assert.That(result.CardNumber, Is.Not.Empty);
            Assert.That(result.Iban, Is.Not.Empty);
            Assert.That(result.CVV, Is.Not.Empty);

            Assert.That(
                result.ExpirationDate,
                Is.EqualTo(DateOnly.FromDateTime(
                    DateTime.UtcNow.AddYears(5))));

            Assert.That(
                result.CardNumber.Replace(" ", "").Length,
                Is.EqualTo(16));

            Assert.That(result.CVV.Length, Is.EqualTo(3));
        }

        [Test]
        public void CreateCardAsync_UserDoesNotExist_ThrowsArgumentException()
        {
            var userId = Guid.NewGuid();

            _userManagerMock
                .Setup(x => x.FindByIdAsync(userId.ToString()))
                .ReturnsAsync((BankUser?)null);

            var exception = Assert.ThrowsAsync<ArgumentException>(
                async () => await _service.CreateCardAsync(userId));

            Assert.That(
                exception!.Message,
                Is.EqualTo($"User with ID {userId} not found."));
        }


        // DELETE CARD

        [Test]
        public async Task DeleteCardAsync_ExistingCard_DeletesCard()
        {
            var card = CreateCard();

            AddCard(card);

            await _service.DeleteCardAsync(card.Id);

            var deletedCard = await _dbContext.BankCards
                .FindAsync(card.Id);

            Assert.That(deletedCard, Is.Null);
        }

        [Test]
        public void DeleteCardAsync_CardDoesNotExist_ThrowsArgumentException()
        {
            var cardId = Guid.NewGuid();

            var exception = Assert.ThrowsAsync<ArgumentException>(
                async () => await _service.DeleteCardAsync(cardId));

            Assert.That(
                exception!.Message,
                Is.EqualTo($"Card with ID {cardId} not found."));
        }

        // GENERATE CARD NUMBER

        [Test]
        public async Task GenerateCardNumberAsync_Returns16Digits()
        {
            var result = await _service.GenerateCardNumberAsync();

            var digitsOnly = result.Replace(" ", "");

            Assert.That(digitsOnly.Length, Is.EqualTo(16));
            Assert.That(digitsOnly.All(char.IsDigit), Is.True);
        }

        [Test]
        public async Task GenerateCardNumberAsync_ReturnsCorrectFormat()
        {
            var result = await _service.GenerateCardNumberAsync();

            Assert.That(
                result,
                Does.Match(@"^\d{4} \d{4} \d{4} \d{4}$"));
        }

        // GENERATE CVV

        [Test]
        public async Task GenerateCvvAsync_ReturnsThreeDigits()
        {
            var result = await _service.GenerateCvvAsync();

            Assert.That(result.Length, Is.EqualTo(3));
            Assert.That(result.All(char.IsDigit), Is.True);
        }

        [Test]
        public async Task GenerateCvvAsync_ReturnsValueWithinValidRange()
        {
            var result = await _service.GenerateCvvAsync();

            var cvv = int.Parse(result);

            Assert.That(cvv, Is.InRange(1, 999));
        }

        // GENERATE IBAN

        [Test]
        public async Task GenerateIbanAsync_ReturnsBulgarianIban()
        {
            var result = await _service.GenerateIbanAsync();

            Assert.That(result, Does.StartWith("BG"));
            Assert.That(result.Length, Is.EqualTo(22));
        }

        [Test]
        public async Task GenerateIbanAsync_ReturnsCorrectBankCode()
        {
            var result = await _service.GenerateIbanAsync();

            Assert.That(result.Substring(4, 4), Is.EqualTo("JNPR"));
        }

        [Test]
        public async Task GenerateIbanAsync_ReturnsValidCheckDigits()
        {
            var iban = await _service.GenerateIbanAsync();

            // Move first four characters to the end.
            var rearranged = iban.Substring(4) + iban.Substring(0, 4);

            var numericString = new StringBuilder();

            foreach (char c in rearranged)
            {
                if (char.IsLetter(c))
                    numericString.Append(c - 'A' + 10);
                else
                    numericString.Append(c);
            }

            var number = BigInteger.Parse(numericString.ToString());

            Assert.That(number % 97, Is.EqualTo(BigInteger.One));
        }


        // GET CARD BY ID

        [Test]
        public async Task GetCardByIdAsync_ExistingCard_ReturnsCard()
        {
            var card = CreateCard();

            AddCard(card);

            var result = await _service.GetCardByIdAsync(card.Id);

            Assert.That(result, Is.Not.Null);
            Assert.That(result.Id, Is.EqualTo(card.Id));
            Assert.That(result.CardNumber, Is.EqualTo(card.CardNumber));
        }

        [Test]
        public void GetCardByIdAsync_CardDoesNotExist_ThrowsArgumentException()
        {
            var cardId = Guid.NewGuid();

            var exception = Assert.ThrowsAsync<ArgumentException>(
                async () => await _service.GetCardByIdAsync(cardId));

            Assert.That(
                exception!.Message,
                Is.EqualTo($"Card with ID {cardId} not found."));
        }

        // GET CARDS BY USER ID

        [Test]
        public async Task GetCardsByUserIdAsync_ExistingCards_ReturnsUserCards()
        {
            var userId = Guid.NewGuid();

            var card1 = CreateCard(userId: userId);
            var card2 = CreateCard(userId: userId);
            var otherCard = CreateCard();

            AddCard(card1);
            AddCard(card2);
            AddCard(otherCard);

            var result = (await _service.GetCardsByUserIdAsync(userId))
                .ToList();

            Assert.That(result.Count, Is.EqualTo(2));

            Assert.That(
                result.All(x => x.UserId == userId),
                Is.True);
        }

        [Test]
        public async Task GetCardsByUserIdAsync_DeletedCards_ExcludesDeletedCards()
        {
            var userId = Guid.NewGuid();

            AddCard(CreateCard(userId: userId));
            AddCard(CreateCard(userId: userId, isDeleted: true));

            var result = (await _service.GetCardsByUserIdAsync(userId))
                .ToList();

            Assert.That(result.Count, Is.EqualTo(1));
            Assert.That(result.All(x => !x.IsDeleted), Is.True);
        }

        [Test]
        public async Task GetCardsByUserIdAsync_NoCards_ReturnsEmptyCollection()
        {
            var result = await _service.GetCardsByUserIdAsync(Guid.NewGuid());

            Assert.That(result, Is.Empty);
        }
    }

    // EF CORE IN-MEMORY TEST DATABASE

    public class TestBankDbContext : DbContext, IBankDbContext
    {
        public TestBankDbContext(
            DbContextOptions<TestBankDbContext> options)
            : base(options)
        {
        }

        public DbSet<BankUser> BankUsers { get; set; } = null!;

        public DbSet<BankCard> BankCards { get; set; } = null!;

        public DbSet<Transaction> Transactions { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<BankUser>()
                .HasKey(x => x.Id);

            modelBuilder.Entity<BankCard>()
                .HasKey(x => x.Id);
        }
    }
}

