using System;
using System.Collections.Generic;

namespace SharedModels.DTO.Partners
{
    public class PartnerTypeDto
    {
        public int TypeID { get; set; }
        public string TypeName { get; set; } = string.Empty;
        public bool IsActive { get; set; }
    }

    public class PartnerOrganisationDto
    {
        public int OrganisationID { get; set; }
        public string OrgName { get; set; } = string.Empty;
        public int? TypeID { get; set; }
        public string? TypeName { get; set; }
        public string? RegistrationNumber { get; set; }
        public string? VATNumber { get; set; }
        public string? Industry { get; set; }
        public string AgreementStatus { get; set; } = "Pending";
        public DateTime DateOnboarded { get; set; }
        public string? BankName { get; set; }
        public string? BankAccNo { get; set; }
        public string? AccountName { get; set; }
        public string? BranchCode { get; set; }
        public string? PaymentArrangement { get; set; }
        public bool IsActive { get; set; }
        public bool SendNotifications { get; set; }
        public string? Notes { get; set; }
        public int? GoodsCategoryID { get; set; }
        public string? GoodsCategoryName { get; set; }
    }

    public class PartnerBranchDto
    {
        public int BranchID { get; set; }
        public int OrganisationID { get; set; }
        public string? OrganisationName { get; set; }
        public string BranchName { get; set; } = string.Empty;
        public string? PhysicalAddress { get; set; }
        public string? City { get; set; }
        public string? Province { get; set; }
        public string? PostalCode { get; set; }
        public bool IsActive { get; set; }
        public DateTime DateCreated { get; set; }
        public int? GoodsCategoryID { get; set; }
        public string? GoodsCategoryName { get; set; }
        
        // Active Representative details if assigned
        public string? SalesRepUserID { get; set; }
        public string? SalesRepName { get; set; }
        public string? SalesAreaID { get; set; }
    }

    public class PartnerBranchAssignmentDto
    {
        public int AssignmentID { get; set; }
        public int BranchID { get; set; }
        public string? BranchName { get; set; }
        public string SalesRepUserID { get; set; } = string.Empty;
        public string? SalesRepName { get; set; }
        public string? SalesAreaID { get; set; }
        public DateTime EffectiveFrom { get; set; }
        public DateTime? EffectiveTo { get; set; }
        public bool IsActive { get; set; }
    }

    public class PartnerTimelineDto
    {
        public int EventID { get; set; }
        public int OrganisationID { get; set; }
        public string EventType { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string ChangedBy { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
    }

    public class Partner360Dto
    {
        public PartnerOrganisationDto Organisation { get; set; } = new();
        public List<PartnerBranchDto> Branches { get; set; } = new();
        public List<PartnerTimelineDto> Timeline { get; set; } = new();
        
        // Metrics
        public int TotalBranches { get; set; }
        public int TotalConsultants { get; set; }
        public int TotalApplications { get; set; }
        public int ApprovedApplications { get; set; }
        public int DeclinedApplications { get; set; }
        public int CancelledApplications { get; set; }
        public int InProgressApplications { get; set; }
        
        public decimal TotalLoanValuePaidOut { get; set; }
        
        public decimal ApprovalRate => TotalApplications > 0 ? (decimal)ApprovedApplications / TotalApplications * 100 : 0;
        public decimal DeclineRate => TotalApplications > 0 ? (decimal)DeclinedApplications / TotalApplications * 100 : 0;
        public decimal CancelRate => TotalApplications > 0 ? (decimal)CancelledApplications / TotalApplications * 100 : 0;
    }
}
