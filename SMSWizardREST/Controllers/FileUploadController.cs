using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace SMSWizardREST.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class FileUploadController : ControllerBase
    {
        [Route("/UploadMailingExcel")]
        [HttpPost]
        public async Task<ActionResult> Upload(IFormFile myFile)
        {
            try
            {
                var uploadsFolder = Path.Combine(@"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot\documents\MailingListExcels");
                if (!Directory.Exists(uploadsFolder))
                {
                    Directory.CreateDirectory(uploadsFolder);
                }

                var uniqueFileName = myFile.FileName;
                var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await myFile.CopyToAsync(stream);
                }

                SharedModels.Classes.SystemEventLogger.Log(
                    "DOC_UPLOADED",
                    "Mailing Excel Uploaded",
                    "SMSWizardREST",
                    details: $"{{\"fileName\":\"{uniqueFileName}\",\"sizeBytes\":{myFile.Length}}}",
                    ipAddress: HttpContext?.Connection?.RemoteIpAddress?.ToString());
            }
            catch(Exception ex)
            {
                return BadRequest(ex.Message);
            }
            return Ok();
        }
    }
}
