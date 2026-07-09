using SharedModels.Model;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HeroHubRest.Interfaces
{
    public interface IReportDataService
    {
        Task<IEnumerable<object>> GetReportDataAsync(ReportQueryParameters parameters);
        Task<ReportConfig?> GetReportConfigAsync(string reportName);
    }
}
