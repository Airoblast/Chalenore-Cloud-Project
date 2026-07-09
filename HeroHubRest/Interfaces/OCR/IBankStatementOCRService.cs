using SharedModels.DTO;

namespace HeroHubRest.Interfaces.OCR
{
    public interface IBankStatementOCRService
    {
        Task<ServiceResponse<List<BankStatementFiles>>> GetAllUnprocessedBankStatementsAsync();
        Task<List<string>> ProcessBankStatementAsync(string pdfFilePath, string ApplicationID, string Id);

        Task<ServiceResponse<List<BankStatementFiles>>> GetAllUnprocessedPayslipsAsync();

        Task<ServiceResponse<List<BankStatementFiles>>> GetAllUnprocessedIDAsync();
        Task MarkAsProcessingAsync(int fileId);
        Task MarkAsFinishedAsync(int fileId);
        Task MarkAsErroredAsync(int fileId, string errorMessage);
        Task MarkPageAsProcessingAsync(int fileId, int pageNo);
        Task<bool> MarkAsRotatedAsync(string fileId);
        Task<bool> HandleFileFailureAsync(long fileId, string errorMessage);
    }
}
