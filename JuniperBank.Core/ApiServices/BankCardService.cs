using JuniperBank.Core.Contracts;
using JuniperBank.Core.Dtos;
using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;

namespace JuniperBank.Core.ApiServices
{
    public class BankCardService : IBankCardService
    {
        private readonly IBankDbContext _context;
        private readonly UserManager<BankUser> _userManager;

        public BankCardService(IBankDbContext context, UserManager<BankUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<BankCard> CreateCardAsync(Guid userId)
        {
            var user = await _userManager.FindByIdAsync(userId.ToString());
            if (user == null)
            {
                throw new ArgumentException($"User with ID {userId} not found.");
            }

            BankCard newCard = new BankCard
            {
                UserId = userId,
                CardNumber = await GenerateCardNumberAsync(),
                Iban = await GenerateIbanAsync(),
                CVV = await GenerateCvvAsync(),
                ExpirationDate = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(5)),
                Balance = 0.0,
                CardHolderName = $"{user.FirstName} {user.LastName}"
            };
            await _context.BankCards.AddAsync(newCard);
            await _context.SaveChangesAsync();
            return newCard;
        }

        public async Task DeleteCardAsync(Guid cardId)
        {
            var card = await _context.BankCards.FindAsync(cardId);
            if (card != null)
            {
                _context.BankCards.Remove(card);
                await _context.SaveChangesAsync();
            }
            else
            {
                throw new ArgumentException($"Card with ID {cardId} not found.");
            }
        }

        public async Task<string> GenerateCardNumberAsync()
        {
            List<int> digits = new List<int>();
            Random random = new Random();
            for (int i = 0; i < 16; i++)
            {
                digits.Add(random.Next(0, 10));
            }
            string cardNumber = null;
            int counter = 0;
            foreach (var digit in digits)
            {
                cardNumber += digit.ToString();
                counter++;
                if (counter % 4 == 0 && counter != 16)
                {
                    cardNumber += " ";
                }
            }

            return cardNumber;
        }

        public async Task<string> GenerateCvvAsync()
        {
            int cvv = RandomNumberGenerator.GetInt32(1, 1000);

            return cvv.ToString("D3");
        }

        public async Task<string> GenerateIbanAsync()
        {
            const string bankCode = "JNPR";
            string branchCode = Random.Shared.Next(0, 10000).ToString("D4");
            string accountType = Random.Shared.Next(0, 100).ToString("D2");
            string accountNumber = Random.Shared.Next(0, 100_000_000).ToString("D8");

            string bban = $"{bankCode}{branchCode}{accountType}{accountNumber}";

            // Rearrange for ISO 7064 Mod 97-10: BBAN + "BG" + "00"
            string rearranged = $"{bban}BG00";

            // Convert letters A-Z to 10-35
            var numericString = new StringBuilder();
            foreach (char c in rearranged)
            {
                if (char.IsLetter(c)) numericString.Append(c - 'A' + 10);
                else numericString.Append(c);
            }

            BigInteger number = BigInteger.Parse(numericString.ToString());
            int checkDigits = (int)(98 - (number % 97));

            return $"BG{checkDigits:D2}{bban}";
        }

        public async Task<BankCard> GetCardByIdAsync(Guid cardId)
        {
            var card = await _context.BankCards.FindAsync(cardId);
            if (card == null)
            {
                throw new ArgumentException($"Card with ID {cardId} not found.");
            }
            return card;
        }

        public async Task<IEnumerable<BankCard>> GetCardsByUserIdAsync(Guid userId)
        {
            var cards = await _context.BankCards
                .Where(card => card.UserId == userId && card.IsDeleted == false)
                .ToListAsync();
            return cards;
        }
    }
}
