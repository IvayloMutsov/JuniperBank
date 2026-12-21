using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace JuniperBank.Core.Dtos
{
    public class BankCard : BaseEntity
    {
        [Required]
        public Guid UserId { get; set; }

        [Required, StringLength(22)]
        public string Iban { get; set; }

        [Required, StringLength(16)]
        public string CardNumber { get; set; }

        [Required]
        public string CardHolderName { get; set; }

        [Required]
        public DateOnly ExpirationDate { get; set; }

        [Required, StringLength(3)]
        public string CVV { get; set; }

        [DefaultValue(0)]
        public double Balance { get; set; }
    }
}
