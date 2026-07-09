using SharedModels.DTO;
using SMSWizardREST.DTO;
using SMSWizardREST.DTO.InstallmentCalculation;

namespace SMSWizardREST.Interfaces.InstallmentCalculation
{
    public interface ICreditCalculationInterface
    {
        Task<ServiceResponse<CreditCheckResponse>> CalculateCreditLimitAsync(CreditCheckRequest request);
    }
}
