using System;

namespace SharedModels.DTO.Events
{
    /// <summary>
    /// One row destined for dbo.SystemEvents (written via dbo.usp_SystemEvents_Log).
    /// ApplicationID is nullable by design: ad-hoc WhatsApp/SMS traffic has no loan application.
    /// ClientID (SA ID number) may be left null when an ApplicationID is supplied -
    /// the stored procedure resolves it from ApplicationData.
    /// </summary>
    public class SystemEventDto
    {
        public string ClientID { get; set; }        // SA National ID number, max 13 chars
        public long? ApplicationID { get; set; }    // null for ad-hoc comms / auth / batch events
        public string EventCode { get; set; }       // machine-filterable, e.g. "APP_DECLINED"
        public string Event { get; set; }           // human summary, e.g. "Application Declined"
        public string User { get; set; }            // username, UserID or "System"
        public string Details { get; set; }         // JSON payload, error stack, old/new state
        public string IPAddress { get; set; }       // caller IP or machine name
        public string Source { get; set; }          // "SMSWizardREST" | "HeroHubRest" | "SMSWizardService"
        public string CellNo { get; set; }          // phone number for comms events; the proc uses it
                                                    // to resolve ClientID from [data].ID_No (Cell/Tel_Home)
    }
}
