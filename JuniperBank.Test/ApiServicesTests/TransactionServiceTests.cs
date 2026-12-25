
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using JuniperBank.Core.ApiServices;
using JuniperBank.Core.Contracts;
using JuniperBank.Core.Dtos;
using Microsoft.EntityFrameworkCore;
using Moq;
using NUnit.Framework;

namespace JuniperBank.Tests.ApiServices
{
    [TestFixture]
    public class TransactionServiceTests
    {
        private TestTransactionDbContext _dbContext = null!;
        private TransactionService _service = null!;

        [SetUp]
        public void SetUp()
        {
            var options = new DbContextOptionsBuilder<TestTransactionDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            _dbContext = new TestTransactionDbContext(options);

            _service = new TransactionService(_dbContext);
        }

        [TearDown]
        public void TearDown()
        {
            _dbContext.Dispose();
        }

        private static BankCard CreateCard(
            Guid? userId = null,
            double balance = 1000)
        {
            return new BankCard
            {
                UserId = userId ?? Guid.NewGuid(),
                CardNumber = "1234 5678 9012 3456",
                Iban = "BG00123456789012345678901234",
                CVV = "123",
                ExpirationDate = DateOnly.FromDateTime(
                    DateTime.UtcNow.AddYears(5)),
                Balance = balance,
                CardHolderName = "John Doe",
                IsDeleted = false
            };
        }

        private void AddTransaction(Transaction transaction)
        {
            _dbContext.Transactions.Add(transaction);
            _dbContext.SaveChanges();
        }

        // CREATE TRANSACTION

        [Test]
        public async Task CreateTransactionAsync_ValidTransaction_CreatesTransaction()
        {
            var sender = CreateCard(balance: 1000);
            var receiver = CreateCard(balance: 500);

            const double amount = 200;

            var result = await _service.CreateTransactionAsync(
                sender,
                receiver,
                amount,
                "Test transfer");

            Assert.That(result, Is.Not.Null);
            Assert.That(result.Amount, Is.EqualTo(amount));
            Assert.That(result.Description, Is.EqualTo("Test transfer"));
            Assert.That(result.IsSuccessful, Is.True);

            Assert.That(sender.Balance, Is.EqualTo(800));
            Assert.That(receiver.Balance, Is.EqualTo(700));

            var savedTransaction = await _dbContext.Transactions.FirstOrDefaultAsync();

            Assert.That(savedTransaction, Is.Not.Null);
            Assert.That(savedTransaction!.Amount, Is.EqualTo(amount));
            Assert.That(savedTransaction.IsSuccessful, Is.True);
        }

        [Test]
        public async Task CreateTransactionAsync_NullDescription_CreatesTransaction()
        {
            var sender = CreateCard(balance: 1000);
            var receiver = CreateCard(balance: 500);

            var result = await _service.CreateTransactionAsync(
                sender,
                receiver,
                100,
                null);

            Assert.That(result.Description, Is.Null);
            Assert.That(result.IsSuccessful, Is.True);
            Assert.That(sender.Balance, Is.EqualTo(900));
            Assert.That(receiver.Balance, Is.EqualTo(600));
        }

        [Test]
        public void CreateTransactionAsync_InsufficientFunds_ThrowsInvalidOperationException()
        {
            var sender = CreateCard(balance: 100);
            var receiver = CreateCard(balance: 500);

            var exception = Assert.ThrowsAsync<InvalidOperationException>(
                async () => await _service.CreateTransactionAsync(
                    sender,
                    receiver,
                    200,
                    "Insufficient funds test"));

            Assert.That(
                exception!.Message,
                Is.EqualTo("Insufficient funds for the transaction."));

            Assert.That(sender.Balance, Is.EqualTo(100));
            Assert.That(receiver.Balance, Is.EqualTo(500));

            Assert.That(_dbContext.Transactions, Is.Empty);
        }

        [Test]
        public async Task CreateTransactionAsync_ExactBalance_TransfersEntireBalance()
        {
            var sender = CreateCard(balance: 100);
            var receiver = CreateCard(balance: 500);

            var result = await _service.CreateTransactionAsync(
                sender,
                receiver,
                100,
                "Full balance transfer");

            Assert.That(result.IsSuccessful, Is.True);
            Assert.That(sender.Balance, Is.EqualTo(0));
            Assert.That(receiver.Balance, Is.EqualTo(600));
        }

        [Test]
        public async Task CreateTransactionAsync_ZeroAmount_CreatesTransaction()
        {
            var sender = CreateCard(balance: 100);
            var receiver = CreateCard(balance: 500);

            var result = await _service.CreateTransactionAsync(
                sender,
                receiver,
                0,
                "Zero transfer");

            Assert.That(result.IsSuccessful, Is.True);
            Assert.That(sender.Balance, Is.EqualTo(100));
            Assert.That(receiver.Balance, Is.EqualTo(500));
        }


        // GET TRANSACTIONS BY CARD ID

        [Test]
        public async Task GetTransactionsByCardIdAsync_SenderCard_ReturnsTransactions()
        {
            var sender = CreateCard();
            var receiver1 = CreateCard();
            var receiver2 = CreateCard();

            AddTransaction(new Transaction
            {
                Sender = sender,
                Receiver = receiver1,
                Amount = 100,
                IsSuccessful = true
            });

            AddTransaction(new Transaction
            {
                Sender = sender,
                Receiver = receiver2,
                Amount = 200,
                IsSuccessful = true
            });

            var result = (await _service.GetTransactionsByCardIdAsync(
                sender.Id)).ToList();

            Assert.That(result.Count, Is.EqualTo(2));
            Assert.That(
                result.All(x => x.Sender.Id == sender.Id),
                Is.True);
        }

        [Test]
        public async Task GetTransactionsByCardIdAsync_ReceiverCard_ReturnsTransactions()
        {
            var sender1 = CreateCard();
            var sender2 = CreateCard();
            var receiver = CreateCard();

            AddTransaction(new Transaction
            {
                Sender = sender1,
                Receiver = receiver,
                Amount = 100,
                IsSuccessful = true
            });

            AddTransaction(new Transaction
            {
                Sender = sender2,
                Receiver = receiver,
                Amount = 200,
                IsSuccessful = true
            });

            var result = (await _service.GetTransactionsByCardIdAsync(
                receiver.Id)).ToList();

            Assert.That(result.Count, Is.EqualTo(2));
            Assert.That(
                result.All(x => x.Receiver.Id == receiver.Id),
                Is.True);
        }

        [Test]
        public async Task GetTransactionsByCardIdAsync_NoTransactions_ReturnsEmptyCollection()
        {
            var result = await _service.GetTransactionsByCardIdAsync(
                Guid.NewGuid());

            Assert.That(result, Is.Empty);
        }

        // GET TRANSACTIONS BY RECEIVER USER ID

        [Test]
        public async Task GetTransactionsByReceiverIdAsync_ExistingTransactions_ReturnsTransactions()
        {
            var receiverUserId = Guid.NewGuid();

            var sender = CreateCard();
            var receiver1 = CreateCard(userId: receiverUserId);
            var receiver2 = CreateCard(userId: receiverUserId);
            var otherReceiver = CreateCard();

            AddTransaction(new Transaction
            {
                Sender = sender,
                Receiver = receiver1,
                Amount = 100,
                IsSuccessful = true
            });

            AddTransaction(new Transaction
            {
                Sender = sender,
                Receiver = receiver2,
                Amount = 200,
                IsSuccessful = true
            });

            AddTransaction(new Transaction
            {
                Sender = sender,
                Receiver = otherReceiver,
                Amount = 300,
                IsSuccessful = true
            });

            var result = (
                await _service.GetTransactionsByReceiverIdAsync(
                    receiverUserId)).ToList();

            Assert.That(result.Count, Is.EqualTo(2));

            Assert.That(
                result.All(x => x.Receiver.UserId == receiverUserId),
                Is.True);
        }

        [Test]
        public async Task GetTransactionsByReceiverIdAsync_NoTransactions_ReturnsEmptyCollection()
        {
            var result =
                await _service.GetTransactionsByReceiverIdAsync(
                    Guid.NewGuid());

            Assert.That(result, Is.Empty);
        }

        // GET TRANSACTIONS BY SENDER USER ID

        [Test]
        public async Task GetTransactionsBySenderIdAsync_ExistingTransactions_ReturnsTransactions()
        {
            var senderUserId = Guid.NewGuid();

            var sender1 = CreateCard(userId: senderUserId);
            var sender2 = CreateCard(userId: senderUserId);
            var otherSender = CreateCard();

            var receiver = CreateCard();

            AddTransaction(new Transaction
            {
                Sender = sender1,
                Receiver = receiver,
                Amount = 100,
                IsSuccessful = true
            });

            AddTransaction(new Transaction
            {
                Sender = sender2,
                Receiver = receiver,
                Amount = 200,
                IsSuccessful = true
            });

            AddTransaction(new Transaction
            {
                Sender = otherSender,
                Receiver = receiver,
                Amount = 300,
                IsSuccessful = true
            });

            var result = (
                await _service.GetTransactionsBySenderIdAsync(
                    senderUserId)).ToList();

            Assert.That(result.Count, Is.EqualTo(2));

            Assert.That(
                result.All(x => x.Sender.UserId == senderUserId),
                Is.True);
        }

        [Test]
        public async Task GetTransactionsBySenderIdAsync_NoTransactions_ReturnsEmptyCollection()
        {
            var result =
                await _service.GetTransactionsBySenderIdAsync(
                    Guid.NewGuid());

            Assert.That(result, Is.Empty);
        }
    }

    // EF CORE IN-MEMORY TEST DATABASE


    public class TestTransactionDbContext : DbContext, IBankDbContext
    {
        public TestTransactionDbContext(
            DbContextOptions<TestTransactionDbContext> options)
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

            modelBuilder.Entity<Transaction>()
                .HasKey(x => x.Id);

            modelBuilder.Entity<Transaction>()
                .HasOne(x => x.Sender)
                .WithMany()
                .HasForeignKey("SenderId");

            modelBuilder.Entity<Transaction>()
                .HasOne(x => x.Receiver)
                .WithMany()
                .HasForeignKey("ReceiverId");
        }
    }

}
