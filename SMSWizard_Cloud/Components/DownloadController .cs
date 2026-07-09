using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Headers;

namespace SMSWizard_Cloud.Components
{
    [Route("api/[controller]")]
    [ApiController]
    public class DownloadController : ControllerBase
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public DownloadController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        [HttpGet("proxy-download")]
        public async Task<IActionResult> ProxyDownload([FromQuery] string fileUrl, [FromQuery] string fileName)
        {
            if (string.IsNullOrEmpty(fileUrl) || string.IsNullOrEmpty(fileName))
            {
                return BadRequest("File URL and file name are required.");
            }

            // Fetch the file from the external URL
            var client = _httpClientFactory.CreateClient();
            var response = await client.GetAsync(fileUrl, HttpCompletionOption.ResponseHeadersRead);

            if (!response.IsSuccessStatusCode)
            {
                return NotFound("File not found or inaccessible.");
            }

            // Read the content stream
            var stream = await response.Content.ReadAsStreamAsync();

            // Determine Content Type and set headers to force download
            var contentType = response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream";

            // This header is crucial: it tells the browser to treat the response as a download.
            var contentDisposition = new ContentDispositionHeaderValue("attachment")
            {
                FileName = fileName,
                FileNameStar = fileName
            };
            Response.Headers.Add("Content-Disposition", contentDisposition.ToString());

            // Return the file stream
            return File(stream, contentType);
        }
    }
}
