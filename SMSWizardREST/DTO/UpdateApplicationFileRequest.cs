using Microsoft.AspNetCore.Http;

namespace SMSWizardREST.DTO
{
    public class UpdateApplicationFileRequest
    {
        public long FileId { get; set; }
        public string ApplicationId { get; set; }
        public IFormFile File { get; set; }
    }
}
