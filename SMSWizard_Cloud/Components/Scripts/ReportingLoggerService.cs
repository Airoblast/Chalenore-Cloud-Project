using DevExpress.XtraReports.Web.ClientControls;
using System.Diagnostics;

namespace SMSWizard_Cloud.Components.Scripts
{
    public class ReportingLoggerService : LoggerService
    {
        public override void Info(string message)
        {
            Console.WriteLine($"DevExpress Info: {message}");
        }

        public override void Error(Exception exception, string message)
        {
            Console.WriteLine($"DevExpress Error: {message}");
            Console.WriteLine($"Exception: {exception.Message}");
            Console.WriteLine($"Stack Trace: {exception.StackTrace}");
            
            if (exception.InnerException != null)
            {
                Console.WriteLine($"Inner Exception: {exception.InnerException.Message}");
            }
        }
    }
}
