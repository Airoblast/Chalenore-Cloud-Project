using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SharedModels.Model
{
    [Table("MonthEndDates")]
    public class MonthEndDates
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int ID { get; set; }

        [Required]
        [MaxLength(50)]
        public string MonthName { get; set; } = string.Empty;

        [Required]
        [MaxLength(20)]
        public string ShortCode { get; set; } = string.Empty;

        [Required]
        public DateTime DateFrom { get; set; }

        [Required]
        public DateTime EndDate { get; set; }
    }
}
