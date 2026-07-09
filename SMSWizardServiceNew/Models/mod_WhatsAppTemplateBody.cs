using Newtonsoft.Json;
using SkiaSharp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SMSWizardServiceCloud.Models
{
    public class WhatsAppTemplateBody
    {
        public string messaging_product { get; set; } = "whatsapp";
        public string to { get; set; }
        public string type { get; set; } = "template";
        public TemplateInfo template { get; set; }

        public class TemplateInfo
        {
            public string name { get; set; }
            public LanguageInfo language { get; set; } = new LanguageInfo { code = "en" };
            public ComponentInfo[] components { get; set; }
        }

        public class LanguageInfo
        {
            public string code { get; set; }
        }

        public class ComponentInfo
        {

            public string type { get; set; }
            public string sub_type { get; set; } // Added for buttons
            public string index { get; set; }     // Added for buttons
            public ParameterInfo[] parameters { get; set; }
        }
        

        public class ParameterInfo
        {
            public string type { get; set; } // "text", "document", "button", "image", "video", etc.

            // For "text" type parameters (body, header text)
            public string text { get; set; }

            // For "document" type parameters (header document)
            [JsonProperty("document", NullValueHandling = NullValueHandling.Ignore)]
            public DocumentInfo document { get; set; }

            [JsonProperty("image", NullValueHandling = NullValueHandling.Ignore)]
            public ImageInfo image { get; set; }

            // For "button" type parameters (within a "buttons" component)
            // public string sub_type { get; set; } // "quick_reply", "url"
            // public string index { get; set; }   // The index of the button as defined in your template (e.g., "0", "1")
            // The value for quick_reply (payload) or url (dynamic part)
            // is set directly in the 'text' property of this ParameterInfo
        }
        public class ImageInfo
        {
            public string link { get; set; }
        }

        public class DocumentInfo
        {
            public string link { get; set; }
            public string filename { get; set; }
        }
    }
    public class ButtonParameterInfo
    {
        public string SubType { get; set; } // "quick_reply" or "url"
        public string Index { get; set; }   // The index of the button as defined in your template (e.g., "0", "1")
        public string Value { get; set; }   // The payload for quick reply, or the URL for URL button
    }
}
