public class EmployerDto
{
    public int EmployerID { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string? HeadOfficePhone { get; set; }
    public string? HeadOfficeEmail { get; set; }
    public DateTime CreatedDate { get; set; }
    public bool IsActive { get; set; }

    public List<EmployerBranchDto> Branches { get; set; } = new List<EmployerBranchDto>();
}

public class EmployerBranchDto
{
    public int BranchID { get; set; }
    public int EmployerID { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public string? AmplifinEmployerCode { get; set; }

    // Address
    public string? Address_Line1 { get; set; }
    public string? Address_City { get; set; }
    public string? Address_PostalCode { get; set; }
    public string? Address_Province { get; set; }

    // General
    public string? GeneralBranchPhone { get; set; }
    public string? GeneralBranchEmail { get; set; }

    // --- NEW: List of Multiple Contacts ---
    public List<EmployerHRContactDto> HRContacts { get; set; } = new List<EmployerHRContactDto>();
}

public class EmployerHRContactDto
{
    public int ContactID { get; set; }
    public int BranchID { get; set; }
    [System.ComponentModel.DataAnnotations.Required]
    public string FullName { get; set; } = string.Empty;
    public string? JobTitle { get; set; }
    public string? EmailAddress { get; set; }
    public string? PhoneNumber { get; set; }
    public bool IsPrimary { get; set; }
}