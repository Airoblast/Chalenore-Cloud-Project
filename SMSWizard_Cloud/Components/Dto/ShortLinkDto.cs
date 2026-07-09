namespace SMSWizard_Cloud.Components.Dto
{
    public class ShortLinkDto
    {
        public string ShortCode { get; set; }
        public string DestinationUrl { get; set; }
        public DateTime? CreatedDate { get; set; } // Nullable to allow DB default on insert
        public int? Clicks { get; set; }           // Nullable to allow DB default on insert
    }
}
