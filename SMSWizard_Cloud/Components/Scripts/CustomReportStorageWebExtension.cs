using DevExpress.XtraReports.UI;
using DevExpress.XtraReports.Web.Extensions;

namespace SMSWizard_Cloud.Components.Scripts
{
    public class CustomReportStorageWebExtension : ReportStorageWebExtension
    {

        public override bool IsValidUrl(string url) => true;

        public override byte[] GetData(string url)
        {
            // This is used for named reports, but here reports are instantiated directly.
            return null;
        }

        public override Dictionary<string, string> GetUrls()
        {
            return new Dictionary<string, string>();
        }

        public override void SetData(XtraReport report, string url)
        {
        }

        public override string SetNewData(XtraReport report, string defaultUrl)
        {
            return defaultUrl;
        }
    }
}
