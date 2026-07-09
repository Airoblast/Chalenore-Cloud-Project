using SharedModels.DTO;
using SharedModels.DTO.Dealers;

namespace SMSWizardREST.Interfaces
{
    public interface IDealerImportInterface
    {
        // Import a dealer CSV extract (crsmswiz.csv) - updates existing dealers
        // by DealerCode, inserts new ones.
        Task<ServiceResponse<dto_DealerImportResult>> ImportDealersAsync(IFormFile file);

        // Copy each dealer's banking details (Bankers / BankersBranch /
        // BankersAccount / Owner) onto the linked PWords user record, matched
        // via vw_DealerCodes.ActiveRepresentative = Dealers.DealerCode.
        Task<ServiceResponse<dto_DealerBankSyncResult>> SyncBankingDetailsToPWordsAsync();
    }
}
