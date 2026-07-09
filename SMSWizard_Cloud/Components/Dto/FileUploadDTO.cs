using Microsoft.AspNetCore.Components.Forms;

namespace SMSWizard_Cloud.Components.Dto
{
    public class FileUploadDTO
    {
        public string Type { get; set; }
        public IReadOnlyList<IBrowserFile> Files { get; set; } // For uploaded files
    }
}
