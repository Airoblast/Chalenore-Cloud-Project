namespace SMSWizard_Cloud.Components.Dto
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
        public decimal? CommissionRate { get; set; }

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

    public class MetaTemplateImage
    {
        public string CellNo { get; set; }
        public string TemplateName { get; set; }
        public string SMSTemplateName { get; set; }
        public string Url { get; set; }
        public string Json { get; set; }
        public string FileName { set; get; }
        public string Base64 { set; get; }
        public string? BatchID { get; set; }
        public Guid? ReffererGuid { get; set; }
    }
}
