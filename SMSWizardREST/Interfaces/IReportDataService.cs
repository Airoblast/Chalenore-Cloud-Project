using SharedModels.Model;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SMSWizardREST.Interfaces
{
    public interface IReportDataService
    {
        Task<IEnumerable<object>> GetReportDataAsync(ReportQueryParameters parameters);
        Task<ReportConfig?> GetReportConfigAsync(string reportName);
    }
}
