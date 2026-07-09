using SharedModels.DTO;
using SharedModels.DTO.Amplifin;
using static HeroHubRest.Services.Amplifin.AmplifinService;

namespace HeroHubRest.Interfaces.Amplifin
{
    public interface IAmplifinService
    {
        Task<string> GetGuidAsync();
        // Core API interactions
        Task<ServiceResponse<string>> CreateEmployerAsync(AddEmployerRequest request, string Branch);
        Task<ServiceResponse<string>> CreateClientAsync(AddClientRequest request, long applicationId);
        Task<ServiceResponse<CreateMandateResponse>> CreateMandateAsync(CreateMandateRequest request, long applicationId);

        // Status Checking
        Task<ServiceResponse<List<GetNextReply>>> CheckForRepliesAsync();

        // High-level orchestration for the UI
        // Mode defaults to "Realtime" (TT1), but can be set to "Batch" (TT2)
        Task<ServiceResponse<string>> InitiateDebiCheckProcess(long applicationId, string mode, string userID);
        Task<ServiceResponse<string>> GetDebiCheckStatus(long applicationId);

        Task<ServiceResponse<AmplifinApplicationEditDto>> GetApplicationDataForAmplifinAsync(long applicationId);

        Task<ServiceResponse<string>> ProcessManualJsonReplyAsync(string rawJson);
        Task<ServiceResponse<string>> UpdateApplicationAndSyncClientAsync(AmplifinApplicationEditDto appData);
        Task<ServiceResponse<string>> EditAmplifinClientAsync(AddClientRequest req);

        Task<ServiceResponse<string>> SyncInstalmentsForMandateAsync(string recordId);

        Task<ServiceResponse<GetMandateResponse>> SyncMandateDetailsAsync(string recordId, string loanRefNo = null);

        Task<ServiceResponse<string>> SyncAllMandatesAsync();

        Task<ServiceResponse<List<AmplifinMandateDto>>> GetMandatesAsync();
        Task<ServiceResponse<List<AmplifinInstallmentDto>>> GetInstallmentsAsync(string recordId);
        Task<ServiceResponse<string>> GetAllInstallmentsAsync();
        Task<ServiceResponse<List<TrackingManifestDto>>> GetAllTrackingManifestsAsync();

        Task<ServiceResponse<List<IncompleteInstallmentDto>>> GetIncompleteInstallmentsAsync();

        Task<ServiceResponse<string>> CheckandsendIncomplete(string RecordId);

        Task<ServiceResponse<string>> SyncAllEmployersAsync();

        Task<ServiceResponse<List<EmployerLookupDto>>> GetLocalEmployersAsync();

        Task<ServiceResponse<Amplifinresult>> SaveToDB(Amplifinresult req, long applicationId);
        Task<ServiceResponse<string>> AddManualManifestAsync(Amplifinresult req, long applicationId, string userID = null);

        Task<ServiceResponse<string>> UploadSignedMandateAsync(long applicationId, string recordId);
        Task<ServiceResponse<string>> GetNextAuthNoAsync();

        Task<ServiceResponse<string>> CancelMandateAsync(long applicationId, string recordId, string? userId = null);
        Task<ServiceResponse<string>> CancelMandateByApplicationAsync(long applicationId, string? userId = null);
        Task<ServiceResponse<string>> RetryPendingCancellationsAsync();
        Task<ServiceResponse<string>> SuspendInstalmentAsync(string recordId, string instNum);
        Task<ServiceResponse<string>> AddInstalmentAsync(string recordId, string clientNo, string actionDt, string instAmtCents, string trackCd);
        Task<ServiceResponse<string>> ReactivateInstalmentAsync(string recordId, string instNum, string newActionDt);
        Task<ServiceResponse<string>> UpdateTrackingCodeAsync(string recordId, string instNum, string newTrackCd);
    }
}
