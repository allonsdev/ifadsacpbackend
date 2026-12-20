using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PrimasysSACP3.Models
{
    [Table("SacpYbuMembers")]
    public class SacpYbuMember
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [MaxLength(20)]
        public string HhdIdentifierNo { get; set; } = string.Empty;

        [Required]
        [MaxLength(50)]
        public string Province { get; set; } = string.Empty;

        [Required]
        [MaxLength(50)]
        public string District { get; set; } = string.Empty;

        [Required]
        public short Ward { get; set; }

        [MaxLength(100)]
        public string? Village { get; set; }

        [Required]
        [MaxLength(50)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [MaxLength(50)]
        public string Surname { get; set; } = string.Empty;

        [Required]
        [MaxLength(10)]
        public string Sex { get; set; } = string.Empty;

        [Required]
        public short Age { get; set; }

        [Required]
        [Column(TypeName = "date")]
        public DateTime DateOfBirth { get; set; }

        [Required]
        [MaxLength(20)]
        public string IdNumber { get; set; } = string.Empty;

        [MaxLength(20)]
        public string? ContactNumber { get; set; }

        [Required]
        [MaxLength(30)]
        public string MaritalStatus { get; set; } = string.Empty;

        [Required]
        [MaxLength(10)]
        public string Disability { get; set; } = string.Empty;

        [Required]
        [MaxLength(10)]
        public string HouseholdHeadSex { get; set; } = string.Empty;

        [Required]
        [Column(TypeName = "decimal(10,2)")]
        public decimal VbuLandSize { get; set; }

        [Required]
        [Column(TypeName = "decimal(10,2)")]
        public decimal AreaUnderProduction { get; set; }

        [Required]
        [MaxLength(10)]
        public string IsVbuMember { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string VbuName { get; set; } = string.Empty;

        [Required]
        [MaxLength(10)]
        public string LeadershipPosition { get; set; } = string.Empty;

        [Required]
        [MaxLength(50)]
        public string SpecifyPosition { get; set; } = string.Empty;

        // Audit field — not in SQL table, add migration if needed
        public DateTime? CreatedAt { get; set; }
    }
}