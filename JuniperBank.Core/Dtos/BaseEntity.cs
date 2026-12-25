using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace JuniperBank.Core.Dtos
{
    public abstract class BaseEntity
    {
        [Key,Required]
        public Guid Id { get; private set; } = Guid.NewGuid();

        public DateTime DateCreated { get; set; } = DateTime.UtcNow;
        public DateTime DateLastUpdated { get; set; } = DateTime.UtcNow;

        [DefaultValue(false)]
        public bool IsDeleted { get; set; }

        public DateTime? DateDeleted { get; set; }
    }
}
