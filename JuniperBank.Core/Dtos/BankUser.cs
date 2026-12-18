using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace JuniperBank.Core.Dtos
{
    public class BankUser : IdentityUser<Guid>
    {
        [Required, MaxLength(50)]
        public string FirstName { get; set; }
        [Required, MaxLength(50)]
        public string LastName { get; set; }
        public string? ProfileImageUrl { get; set; }
        public DateTime DateCreated { get; set; } = DateTime.UtcNow;
        public DateTime DateLastUpdated { get; set; } = DateTime.UtcNow;

        [DefaultValue(false)]
        public bool IsDeleted { get; set; }

        public DateTime? DateDeleted { get; set; }
    }
}
