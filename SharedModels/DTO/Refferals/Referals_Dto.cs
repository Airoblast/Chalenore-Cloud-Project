using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SharedModels.DTO.Refferals
{
    public class ReferrerDto
    {
        public int ReferrerID { get; set; } //

        // Use uniqueidentifier for the QR token
        public Guid ReferrerGuid { get; set; } //

        public string FirstName { get; set; } = string.Empty; //
        public string LastName { get; set; } = string.Empty; //
        public string? IDNumber { get; set; } //
        public string? DealerCode { get; set; } //
        public string MobileNumber { get; set; } = string.Empty; //

        // Aligned with numeric(18,2) in SQL
        public decimal CommissionRate { get; set; }

        public bool IsActive { get; set; } = true; //
        public DateTime CreatedDate { get; set; } = DateTime.Now; //
    }

    public class ForemanCommissionDto
    {
        public int ReferrerID { get; set; } //
        public string ForemanName { get; set; } = string.Empty; //
        public string MobileNumber { get; set; } = string.Empty; //

        // Metrics from the LEFT JOIN on ApplicationData
        public int TotalApplicationsScanned { get; set; } //
        public int SuccessfulDeals { get; set; } //

        // Calculated based on Approved status
        public decimal TotalCommissionPayable { get; set; } //

        public Guid ReferrerGuid { get; set; } //
    }
}
