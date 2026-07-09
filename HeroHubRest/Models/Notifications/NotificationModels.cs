using System.Collections.Generic;

namespace HeroHubRest.Models.Notifications
{
    public class SendNotificationRequest
    {
        public string TemplateName { get; set; } = string.Empty;
        public string? ContactNumber { get; set; }
        public string? EmailAddress { get; set; }
        
        /// <summary>
        /// Key-value pairs matching placeholders in email or SMS text. E.g. {"{Name}", "John Doe"}
        /// </summary>
        public Dictionary<string, string>? TextPlaceholders { get; set; }
        
        /// <summary>
        /// Ordered list of parameters matching Meta Template placeholders {{1}}, {{2}}, etc.
        /// </summary>
        public List<string>? MetaParameters { get; set; }
        
        /// <summary>
        /// If the Meta template contains a button, flag this as true.
        /// </summary>
        public bool IsButton { get; set; } = false;
        
        /// <summary>
        /// If the button navigates to a URL with a dynamic parameter, provide it here.
        /// </summary>
        public string? ButtonUrlParameter { get; set; }

        public bool GenerateShortLink { get; set; } = false;
        public string? DestinationUrl { get; set; }
    }

    public class MailingListTemplateDto
    {
        public string Name { get; set; } = string.Empty;
        public string? Subject { get; set; }
        public string? EmailMsg { get; set; }
        public string? WhatsAppMsg { get; set; }
        public string? WordDoc { get; set; }
        public string? FromAddress { get; set; }
        public string? PDFName { get; set; }
        public string? MetaTemplate { get; set; }
        public string? MetaParameters { get; set; }
        public string? SMSTemplate { get; set; }
        public string? SMSParameters { get; set; }
        public string? Signature { get; set; }
        public string? FromUserName { get; set; }
        public string? FromPassword { get; set; }
    }

    public class MsgTemplateDto
    {
        public string Name { get; set; } = string.Empty;
        public string? Msg { get; set; }
    }

    public class TemplateParameterDto
    {
        public string Id { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
    }
}
