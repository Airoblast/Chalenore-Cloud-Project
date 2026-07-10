using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;
using RestSharp;
using SharedModels.Model;
using SMSWizard_Cloud.Components.Scripts;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SMSWizard_Cloud.Components.Data
{
    public class ReportingService
    {
        private readonly IConfiguration _configuration;
        private readonly ProtectedLocalStorage _localStorage;
        private readonly cls_Auth _auth;
        private readonly string _serverUrl;
        public string ServerUrl => _serverUrl;

        public ReportingService(IConfiguration configuration, ProtectedLocalStorage localStorage, cls_Auth auth)
        {
            _configuration = configuration;
            _localStorage = localStorage;
            _auth = auth;
            _serverUrl = _configuration["SiteConfiguration:WizardServerUrl"];
        }

        public async Task<string> GetExcelReportUrl(ReportQueryParameters p)
        {
            string url = $"{_serverUrl}api/ExcelReport/download?ReportName={p.ReportName}";
            if (!string.IsNullOrEmpty(p.Par1)) url += $"&Par1={p.Par1}";
            if (!string.IsNullOrEmpty(p.Par2)) url += $"&Par2={p.Par2}";
            if (!string.IsNullOrEmpty(p.Par3)) url += $"&Par3={p.Par3}";
            if (!string.IsNullOrEmpty(p.Par4)) url += $"&Par4={p.Par4}";
            if (!string.IsNullOrEmpty(p.Par5)) url += $"&Par5={p.Par5}";
            if (!string.IsNullOrEmpty(p.Par6)) url += $"&Par6={p.Par6}";
            if (!string.IsNullOrEmpty(p.Par7)) url += $"&Par7={p.Par7}";
            if (!string.IsNullOrEmpty(p.Par8)) url += $"&Par8={p.Par8}";
            if (!string.IsNullOrEmpty(p.Par9)) url += $"&Par9={p.Par9}";
            if (!string.IsNullOrEmpty(p.Par10)) url += $"&Par10={p.Par10}";
            
            url += $"&token={await GetTokenAsync()}";
            return url;
        }

        private async Task<string> GetTokenAsync()
        {
            return await _auth.GetValidTokenAsync();
        }

        public async Task<List<SharedReport_Name>> GetDynamicReportsAsync()
        {
            var options = new RestClientOptions(_serverUrl + "GetDynamicReports");
            var client = new RestClient(options);
            var request = new RestRequest("");
            request.AddHeader("Authorization", "Bearer " + await GetTokenAsync());
            request.AddHeader("accept", "application/json");

            try
            {
                var response = await client.GetAsync(request);
                return JsonConvert.DeserializeObject<List<SharedReport_Name>>(response.Content);
            }
            catch
            {
                return new List<SharedReport_Name>();
            }
        }

        public async Task<System.Data.DataTable> GetReportDataAsync(ReportQueryParameters p)
        {
            // Note: We use GET with query parameters as defined in the REST API
            string url = $"{_serverUrl}api/ReportQuery/fetch?ReportName={p.ReportName}";
            if (!string.IsNullOrEmpty(p.Par1)) url += $"&Par1={p.Par1}";
            if (!string.IsNullOrEmpty(p.Par2)) url += $"&Par2={p.Par2}";
            if (!string.IsNullOrEmpty(p.Par3)) url += $"&Par3={p.Par3}";
            if (!string.IsNullOrEmpty(p.Par4)) url += $"&Par4={p.Par4}";
            if (!string.IsNullOrEmpty(p.Par5)) url += $"&Par5={p.Par5}";
            if (!string.IsNullOrEmpty(p.Par6)) url += $"&Par6={p.Par6}";
            if (!string.IsNullOrEmpty(p.Par7)) url += $"&Par7={p.Par7}";
            if (!string.IsNullOrEmpty(p.Par8)) url += $"&Par8={p.Par8}";
            if (!string.IsNullOrEmpty(p.Par9)) url += $"&Par9={p.Par9}";
            if (!string.IsNullOrEmpty(p.Par10)) url += $"&Par10={p.Par10}";

            var options = new RestClientOptions(url);
            var client = new RestClient(options);
            var request = new RestRequest("");
            request.AddHeader("Authorization", "Bearer " + await GetTokenAsync());
            request.AddHeader("accept", "application/json");

            try
            {
                var response = await client.GetAsync(request);
                return JsonConvert.DeserializeObject<System.Data.DataTable>(response.Content);
            }
            catch
            {
                return new System.Data.DataTable();
            }
        }
    }
}
