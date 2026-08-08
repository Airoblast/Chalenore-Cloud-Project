using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SharedModels.DTO
{
    public class dto_AllUsers
    {
        [DisplayName("User ID")]
        public string UserID { get; set; } = string.Empty;

        // The full name of the user.
        [DisplayName("Name")]
        public string PName { get; set; } = string.Empty;

        // The user's email address.
        [DisplayName("Email")]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        // The user's role (e.g., Admin, User, etc.).
        [DisplayName("Role")]
        public string Role { get; set; } = string.Empty;

        // A boolean indicating if the account is active.
        [DisplayName("Active")]
        public bool Active { get; set; }

        // The type of account.
        [DisplayName("Account Type")]
        public string AccountType { get; set; } = string.Empty;

        // The platform the user is on, with a default value.
        [DisplayName("Platform")]
        public string Platform { get; set; } = "HeroHub";

        [DisplayName("Rep ID")]
        public string? RepID { get; set; }

        [DisplayName("Rep Name")]
        public string? RepName { get; set; }

        [DisplayName("Dealer ID")]
        public string? DealerID { get; set; }

        [DisplayName("Dealer Name")]
        public string? DealerName { get; set; }

        [DisplayName("Consultant ID")]
        public string? ConsultentID { get; set; }

        [DisplayName("Code/ID")]
        public string CodeID => !string.IsNullOrEmpty(DealerID) ? DealerID : 
                               (!string.IsNullOrEmpty(ConsultentID) ? ConsultentID : 
                               (!string.IsNullOrEmpty(RepID) ? RepID : string.Empty));

        [DisplayName("Is Sub Rep")]
        public bool IsSubRep { get; set; }

        [DisplayName("Contact Person")]
        public string? ContactPerson { get; set; }

        [DisplayName("Cell No")]
        public string? CellNo { get; set; }

        [DisplayName("Dealer Code")]
        public string? DealerCode { get; set; }

        [DisplayName("Partner Organisation ID")]
        public string? PartnerOrganisationID { get; set; }

        [DisplayName("Partner Branch ID")]
        public string? PartnerBranchID { get; set; }

        [DisplayName("Rep Code")]
        public string? RepCode { get; set; }

        [DisplayName("Device ID")]
        public string? DeviceID { get; set; }
    }

    public class UserProfileDto : IValidatableObject
    {
        public string? ID { get; set; }

        [Required(ErrorMessage = "Name is required.")]
        public string PName { get; set; }

        public string? Email { get; set; }
        public string? CellNo { get; set; }
        public string Role { get; set; }
        public string Platform { get; set; }
        public string BankName { get; set; }
        public long? BankAccNo { get; set; }
        public string AccountName { get; set; }
        public long? BranchCode { get; set; }

        // Custom validation logic
        public string? RepID { get; set; }
        public string? DealerID { get; set; }
        public string? ConsultentID { get; set; }
        public string? ParentUserID { get; set; }
        public string? SubRepID { get; set; }
        public bool IsSubRep { get; set; }
        public string? PartnerOrganisationID { get; set; }
        public string? PartnerBranchID { get; set; }
        public int? GoodsCategoryID { get; set; }
        public string? GoodsCategoryName { get; set; }

        public string? Address { get; set; }
        public string? Address1 { get; set; }
        public string? Address2 { get; set; }
        public string? Address3 { get; set; }
        public string? City { get; set; }
        public string? PostalCode { get; set; }
        public string? Tel { get; set; }
        public string? Fax { get; set; }
        public string? Dlr_Type_HFO { get; set; }
        public decimal? Min_Score { get; set; }
        public string? Cell { get; set; }
        public string? Owner { get; set; }
        public string? Contact { get; set; }
        public string? ContactNo { get; set; }
        public string? OwnerCell { get; set; }
        public string? Owner_SA_ID { get; set; }
        public string? RepCode { get; set; }
        public string? DeviceID { get; set; }
        public bool ReceiveWebApplications { get; set; }
        public bool Active { get; set; } = true;


        public bool IsValid()
        {
            if (string.IsNullOrWhiteSpace(Email) && string.IsNullOrWhiteSpace(CellNo))
            {
                return false; // Must have at least one contact method
            }

            if (!string.IsNullOrWhiteSpace(Email))
            {
                try
                {
                    var addr = new System.Net.Mail.MailAddress(Email);
                    if (addr.Address != Email) return false;
                }
                catch
                {
                    return false;
                }
            }

            if (!string.IsNullOrEmpty(Role))
            {
                if (Role.Equals("Admin", StringComparison.OrdinalIgnoreCase) || Role.Equals("Support", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
                if (Role.Equals("Rep", StringComparison.OrdinalIgnoreCase))
                {
                    return string.IsNullOrEmpty(DealerID) && string.IsNullOrEmpty(ConsultentID);
                }
                if (Role.Equals("Dealer", StringComparison.OrdinalIgnoreCase))
                {
                    return string.IsNullOrEmpty(ConsultentID);
                }
                if (Role.Equals("Consultant", StringComparison.OrdinalIgnoreCase) || Role.Equals("Referrer", StringComparison.OrdinalIgnoreCase))
                {
                    return string.IsNullOrEmpty(RepID);
                }
            }

            int filledCount = 0;
            if (!string.IsNullOrEmpty(RepID)) filledCount++;
            if (!string.IsNullOrEmpty(DealerID)) filledCount++;
            if (!string.IsNullOrEmpty(ConsultentID)) filledCount++;

            return filledCount <= 2;
        }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (string.IsNullOrWhiteSpace(Email) && string.IsNullOrWhiteSpace(CellNo))
            {
                yield return new ValidationResult(
                    "Either an Email address or a Cell number must be provided.",
                    new[] { nameof(Email), nameof(CellNo) });
            }

            if (!IsValid())
            {
                yield return new ValidationResult(
                    "Please ensure valid ID codes and hierarchy assignments are selected for the user role.",
                    new[] { nameof(RepID), nameof(DealerID), nameof(ConsultentID) });
            }
        }
    }

    public class NewUserProfileDto : IValidatableObject
    {
        public string? ID { get; set; }

        [Required(ErrorMessage = "Name is required.")]
        public string PName { get; set; }

        //[Required(ErrorMessage = "Password is required.")]
        //[Compare("NewPassword", ErrorMessage = "Passwords do not match.")]
        public string? NewPassword { get; set; }

        //[Required(ErrorMessage = "Confirmation password is required.")]
        //[Compare("ConfirmPassword", ErrorMessage = "Passwords do not match.")]
        public string? ConfirmPassword { get; set; }


        public string? Email { get; set; }
        public string? CellNo { get; set; }
        public string? Role { get; set; }
        public string? Platform { get; set; }


        // Custom validation logic
        public string? RepID { get; set; }
        public string? DealerID { get; set; }
        public string? ConsultentID { get; set; }
        public string? PartnerOrganisationID { get; set; }
        public string? PartnerBranchID { get; set; }

        public string? Address { get; set; }
        public string? Address1 { get; set; }
        public string? Address2 { get; set; }
        public string? Address3 { get; set; }
        public string? City { get; set; }
        public string? PostalCode { get; set; }
        public string? Tel { get; set; }
        public string? Fax { get; set; }
        public string? Dlr_Type_HFO { get; set; }
        public decimal? Min_Score { get; set; }
        public string? Cell { get; set; }
        public string? Owner { get; set; }
        public string? Contact { get; set; }
        public string? ContactNo { get; set; }
        public string? Email2 { get; set; }
        public string? ParentUserID { get; set; }
        public string? SubRepID { get; set; }
        public bool IsSubRep { get; set; }
        public bool SendNotification { get; set; } = true;
        public string? OwnerCell { get; set; }
        public string? Owner_SA_ID { get; set; }
        public string? RepCode { get; set; }
        public string? DeviceID { get; set; }


        public bool IsValid()
        {
            if (string.IsNullOrWhiteSpace(Email) && string.IsNullOrWhiteSpace(CellNo))
            {
                return false; // Must have at least one contact method
            }

            if (!string.IsNullOrWhiteSpace(Email))
            {
                try
                {
                    var addr = new System.Net.Mail.MailAddress(Email);
                    if (addr.Address != Email) return false;
                }
                catch
                {
                    return false;
                }
            }

            if (!string.IsNullOrEmpty(Role))
            {
                if (Role.Equals("Admin", StringComparison.OrdinalIgnoreCase) || Role.Equals("Support", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
                if (Role.Equals("Rep", StringComparison.OrdinalIgnoreCase))
                {
                    return string.IsNullOrEmpty(DealerID) && string.IsNullOrEmpty(ConsultentID);
                }
                if (Role.Equals("Dealer", StringComparison.OrdinalIgnoreCase))
                {
                    return string.IsNullOrEmpty(ConsultentID);
                }
                if (Role.Equals("Consultant", StringComparison.OrdinalIgnoreCase) || Role.Equals("Referrer", StringComparison.OrdinalIgnoreCase))
                {
                    return string.IsNullOrEmpty(RepID);
                }
            }

            int filledCount = 0;
            if (!string.IsNullOrEmpty(RepID)) filledCount++;
            if (!string.IsNullOrEmpty(DealerID)) filledCount++;
            if (!string.IsNullOrEmpty(ConsultentID)) filledCount++;

            return filledCount <= 2;
        }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            // Check for Email or CellNo requirement
            if (string.IsNullOrWhiteSpace(Email) && string.IsNullOrWhiteSpace(CellNo))
            {
                yield return new ValidationResult(
                    "Either an Email address or a Cell number must be provided.",
                    new[] { nameof(Email), nameof(CellNo) });
            }

            // Incorporate your existing ID logic into the standard validation flow
            if (!IsValid())
            {
                yield return new ValidationResult(
                    "Please ensure valid ID codes and hierarchy assignments are selected for the user role.",
                    new[] { nameof(RepID), nameof(DealerID), nameof(ConsultentID) });
            }
        }

    }

    public class PasswordChangeDto
    {
        [Required(ErrorMessage = "Current password is required.")]
        public string CurrentPassword { get; set; }
        [Required(ErrorMessage = "New password is required.")]
        public string NewPassword { get; set; }
        [Required(ErrorMessage = "Confirmation password is required.")]
        [Compare("NewPassword", ErrorMessage = "Passwords do not match.")]
        public string ConfirmPassword { get; set; }
    }

    public class PasswordResetSubmitDto
    {
        [Required(ErrorMessage = "Reset token is missing.")]
        public string Token { get; set; }

        [Required(ErrorMessage = "New password is required.")]
        [MinLength(5, ErrorMessage = "Password must be at least 5 characters.")]
        public string NewPassword { get; set; }

        [Required(ErrorMessage = "Please confirm your password.")]
        [Compare("NewPassword", ErrorMessage = "Passwords do not match.")]
        public string ConfirmPassword { get; set; }
    }

    public class ResetTokenRequestDto
    {
        public string? Email { get; set; }
        public string? CellNo { get; set; }
    }

    public class HierarchyMapDto
    {
        public string? StartUserID { get; set; }
        public string? RepID { get; set; }
        public string? RepName { get; set; }
        public string? DealerID { get; set; }
        public string? DealerName { get; set; }
    }
    public class RepTargetDto
    {
        public int TargetID { get; set; }
        public string RepCode { get; set; } = string.Empty;
        public int Year { get; set; }
        public int Month { get; set; }
        public decimal Value { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}

