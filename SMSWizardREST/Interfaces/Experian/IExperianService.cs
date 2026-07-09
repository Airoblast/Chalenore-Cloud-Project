using SharedModels.DTO.Experian;
using SMSWizardREST.DTO;
using SMSWizardREST.DTO.Experian;

namespace SMSWizardREST.Interfaces.Experian
{
    public interface IExperianService
    {

        Task<NS_FullCreditReport> GetSavedCreditReport(string ApplicationID);

        Task<NS_FullCreditReport> GetFullSavedCreditENQUIRYReport(string CC_ENQUIRY_ID);

        Task<List<CreditReportHeaderDto>> GetCreditReportHistoryAsync(string applicationId);
    }
}
