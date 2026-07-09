namespace SMSWizard_Cloud.Components.Dto
{
    public class RemoteSendResult
    {
        public string ToNumber { get; set; }
        public string Template { get; set; }
        public DateTime? Send { get; set; }
        public string SendBy { get; set; }
        public string Msg { get; set; }
        public string Error { get; set; }
        public string Success { get; set; }
        public string MetaID { get; set; }
    }
}
