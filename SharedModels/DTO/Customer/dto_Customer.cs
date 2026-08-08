using System;
using System.Collections.Generic;

namespace SharedModels.DTO.Customer
{
    public class dto_Customer
    {
        public int CustomerID { get; set; }
        public string IDNumber { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string Surname { get; set; } = string.Empty;
        public DateTime? DateOfBirth { get; set; }
        public string? Gender { get; set; }
        public int NoOfDependants { get; set; }
        public string? MaritalStatus { get; set; }
        
        public string? PrimaryCell { get; set; }
        public string? SecondaryCell { get; set; }
        public string? Email { get; set; }
        
        public string? PhysicalAddress { get; set; }
        public string? Town { get; set; }
        public string? Province { get; set; }
        
        public string? Employer { get; set; }
        public string? EmploymentType { get; set; }
        public string? Occupation { get; set; }
        public decimal Salary { get; set; }
        public DateTime? EmploymentStartDate { get; set; }
        
        public string Status { get; set; } = "Active Lead";
        
        public string? PreferredContactMethod { get; set; }
        public string? PreferredContactTime { get; set; }
        public string? PreferredLanguage { get; set; }
        
        public string? AssignedConsultant { get; set; }
        public DateTime DateCreated { get; set; }
        public DateTime LastUpdated { get; set; }
    }

    public class dto_Customer360Summary
    {
        public dto_Customer Customer { get; set; } = new dto_Customer();
        public int TotalLoans { get; set; }
        public decimal OutstandingBalance { get; set; }
        public decimal CurrentArrears { get; set; }
        public int InProgressApplicationsCount { get; set; }
        public string? CurrentLeadStatus { get; set; }
        public string? CurrentLoanStatus { get; set; }
        
        // Flags
        public bool IsFraudFlagged { get; set; }
        public bool IsDoNotContact { get; set; }
    }

    public class dto_CustomerTimelineEvent
    {
        public long ID { get; set; }
        public string ClientID { get; set; } = string.Empty;
        public long? ApplicationID { get; set; }
        public DateTime EventDateTime { get; set; }
        public string EventCode { get; set; } = string.Empty;
        public string Event { get; set; } = string.Empty;
        public string? User { get; set; }
        public string? Details { get; set; }
        public string? Source { get; set; }
        
        // Calculated fields for grouping
        public string Category { get; set; } = "General"; // Sales, Applications, Vetting, Lending, Finance, Collections, Updates
        public string Importance { get; set; } = "Low"; // High, Medium, Low
    }
}
