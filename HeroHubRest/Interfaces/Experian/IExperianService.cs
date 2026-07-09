using GetPersonScore;
using SharedModels.DTO.Experian;

namespace HeroHubRest.Interfaces.Experian
{
    public interface IExperianService
    {
        Task<CSSS_CreditSnapShotService> GetCreditSnapshotAsync(CSSS_Request request);
        Task<PersonScoreResponse> GetPersonsScoreAsync(GetPersonScore_Request request);
        Task<NS_FullCreditReport> GetFullCreditReportAsync(NS_Request request, string ApplicationID, string? userId = null);

        Task<bool> PingServerAsync();

        Task ProcessManualJsonReportAsync(string jsonRaw, string ApplicationID, string? userId = null);
        Task<LatestCreditScoreDto> GetLatestCreditScoreAsync(string applicationId);
    }
}

