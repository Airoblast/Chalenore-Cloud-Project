using System;

namespace SharedModels.DTO
{
    public class LoanAgreementAuditDto
    {
        public int AuditID { get; set; }
        public int ApplicationId { get; set; }
        public decimal? Amount { get; set; }
        public int? Term { get; set; }
        public decimal? Installment { get; set; }
        public string UpdateType { get; set; } // Agreed, Vetting, Revised, CustomerConfirmation, ReVetting
        public DateTime UpdateDateTime { get; set; }
        public string? UserID { get; set; }
        public Guid? ClientGuid { get; set; }
    }
}
