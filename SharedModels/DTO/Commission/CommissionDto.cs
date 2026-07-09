using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SharedModels.DTO.Commission
{
    [Table("CommissionProfiles")]
    public class CommissionProfileDto
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int ProfileID { get; set; }

        [Required]
        [StringLength(50)]
        public string RecipientID { get; set; } = string.Empty; // UserID in PWords

        [Required]
        [StringLength(20)]
        public string RecipientType { get; set; } = "Dealer"; // 'Dealer' or 'Consultant'

        [Required]
        public char SplitType { get; set; } = 'S'; // 'S' = Single, 'M' = Mixed (both paid)

        [StringLength(150)]
        public string? CommunicationEmail { get; set; }

        [StringLength(50)]
        public string? CommunicationCell { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public DateTime? UpdatedAt { get; set; }

        // Navigation property for EF compatibility
        public List<CommissionRuleDto> Rules { get; set; } = new();

        // UI Display Helpers
        [NotMapped]
        public string RecipientName { get; set; } = string.Empty;
    }

    [Table("CommissionRules")]
    public class CommissionRuleDto
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int RuleID { get; set; }

        [Required]
        [ForeignKey("Profile")]
        public int ProfileID { get; set; }

        [Required]
        [StringLength(50)]
        public string RuleType { get; set; } = string.Empty; // 'WeeklyWages', 'FixedRandValue', 'PercentageWithThresholds', 'TieredDealArrangement', 'TargetBasedCompetition'

        [Column(TypeName = "decimal(18, 2)")]
        public decimal Value { get; set; } = 0.00m; // Weekly Wage, Flat Rate, Percentage, or base amount

        [Column(TypeName = "decimal(18, 2)")]
        public decimal? MinTurnover { get; set; } // Min Turnover Per Month (Min_T/O_PM)

        [Column(TypeName = "decimal(18, 2)")]
        public decimal? CappedPerDeal { get; set; } // Cap Per Deal (Capped_PD)

        [Column(TypeName = "decimal(18, 2)")]
        public decimal? FallbackFlatRate { get; set; } // Fallback OSpv Flat Rate per deal

        public bool GoodsCheck { get; set; } = false;

        [Column(TypeName = "decimal(18, 2)")]
        public decimal? GoodsValue { get; set; } // Payout rate/value if deal has goods

        [Column(TypeName = "decimal(18, 2)")]
        public decimal? NoGoodsValue { get; set; } // Payout rate/value if deal has NO goods

        public bool IsActive { get; set; } = true;

        [StringLength(50)]
        public string? ConsultantID { get; set; }

        [NotMapped]
        public string? ConsultantName { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Navigation properties for EF compatibility
        public List<CommissionTierBracketDto> TierBrackets { get; set; } = new();
        public List<CommissionVolumeTargetDto> VolumeTargets { get; set; } = new();
    }

    [Table("CommissionTierBrackets")]
    public class CommissionTierBracketDto
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int BracketID { get; set; }

        [Required]
        [ForeignKey("Rule")]
        public int RuleID { get; set; }

        [Required]
        [Column(TypeName = "decimal(18, 2)")]
        public decimal MinAmount { get; set; }

        [Required]
        [Column(TypeName = "decimal(18, 2)")]
        public decimal MaxAmount { get; set; }

        [Required]
        [Column(TypeName = "decimal(18, 4)")]
        public decimal Percentage { get; set; } // e.g. 0.0300 for 3%

        [Column(TypeName = "decimal(18, 2)")]
        public decimal? CappedPerDeal { get; set; }

        public bool IsActive { get; set; } = true;
    }

    [Table("CommissionVolumeTargets")]
    public class CommissionVolumeTargetDto
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int TargetID { get; set; }

        [Required]
        [ForeignKey("Rule")]
        public int RuleID { get; set; }

        [Required]
        public int MinDeals { get; set; } // e.g. 3, 5, 10

        [Required]
        [Column(TypeName = "decimal(18, 2)")]
        public decimal PayoutPerDeal { get; set; } // e.g. R500, R1000, R1500

        public bool IsActive { get; set; } = true;
    }

    [Table("CommissionLedger")]
    public class CommissionLedgerDto
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int LedgerID { get; set; }

        [Required]
        public int ApplicationID { get; set; }

        [Required]
        [StringLength(50)]
        public string RecipientID { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string RecipientName { get; set; } = string.Empty;

        [Required]
        [StringLength(20)]
        public string RecipientType { get; set; } = string.Empty; // 'Dealer' or 'Consultant'

        [Required]
        [StringLength(7)]
        public string Period { get; set; } = string.Empty; // 'MM-YYYY' e.g. '06-2026'

        [Required]
        [Column(TypeName = "decimal(18, 2)")]
        public decimal DealTotalValue { get; set; } // Principal sum

        public bool HasGoods { get; set; } = false;

        [Required]
        [Column(TypeName = "decimal(18, 2)")]
        public decimal GoodsAmount { get; set; } = 0.00m;

        [Required]
        [StringLength(250)]
        public string RuleApplied { get; set; } = string.Empty;

        [Required]
        [Column(TypeName = "decimal(18, 2)")]
        public decimal CalculatedPayout { get; set; }

        [Required]
        [Column(TypeName = "decimal(18, 2)")]
        public decimal BonusPayout { get; set; } = 0.00m;

        [Required]
        [Column(TypeName = "decimal(18, 2)")]
        public decimal TotalPaid { get; set; }

        public bool IsFinalized { get; set; } = false;

        public DateTime CalculatedAt { get; set; } = DateTime.Now;

        public DateTime? FinalizedAt { get; set; }

        [StringLength(50)]
        public string? FinalizedBy { get; set; }
    }

    public class CommissionCalculateRequestDto
    {
        public int ApplicationID { get; set; }
    }

    public class CommissionMonthEndRunRequestDto
    {
        public string Period { get; set; } = string.Empty; // 'MM-YYYY' e.g. '06-2026'
    }
}
