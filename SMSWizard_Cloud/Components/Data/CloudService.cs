using Microsoft.Extensions.Hosting;

namespace SMSWizard_Cloud.Components.Data
{
    public class CloudService
    {
        private IWebHostEnvironment _hostEnvironment;
        public CloudService(IWebHostEnvironment environment)
        {
            _hostEnvironment = environment;
        }
        public string GetPath(string filename)
        {
            string path = Path.Combine(_hostEnvironment.WebRootPath , filename);
            return path;
        }

       
    }
}
