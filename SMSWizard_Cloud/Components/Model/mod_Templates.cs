namespace SMSWizard_Cloud.Components.Model
{
    public class mod_Templates
    {
        public class Templates
        {
            public string TemplateID { get; set; }
            public string Name { get; set; }
            public string? Msg { get; set; }
        }
    }
    public class dto_sendTemplateMsg
    {
        public string ToNumber { get; set; }
        public string Template { get; set; }
        public string Type { get; set; }
        public string ParameterJson { get; set; }
        public string HeaderJson { get; set; }
        public string SendBy { get; set; }
        public string Msg { get; set; }


    }

    public class MetaTemplates
    {
        public long ID { get; set; }
        public string Name { get; set; }
        public string HeaderFormat { get; set; }
        public string Header { get; set; }
        public string Body { get; set; }
        public string Footer { get; set; }
        public string Category { get; set; }
        public string Status { get; set; }
        public long MessagesSend { get; set; }
        public long MessagesOpned { get; set; }
        public string TopBlockReason { get; set; }
        public decimal MetaMessageID { get; set; }
        public string WizardCategory { get; set; }
    }

    public class MetaTextTemplate
    {
        public string name { get; set; }
        public string language { get; set; } = "en_US";
        public string category { get; set; }
        public List<Components> components { get; set; }
    }

    public class Components
    {
        public string type { get; set; }
        public string? format { get; set; }
        public string text { get; set; }
    }
}
