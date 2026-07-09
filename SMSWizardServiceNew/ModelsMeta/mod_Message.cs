using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SMSWizardServiceCloud.ModelsMeta
{
    public class mod_Meta_Message
    {
        public string messaging_product { get; set; }
        public string recipient_type { get; set; }
        public string to { get; set; }
        public string type { get; set; }
        public Meta_Message_Text text { get; set; }
    }

    public class Meta_Message_Text
    {
        public bool preview_url { get; set; }
        public string body { get; set; }
    }

    public class Contact
    {
        public string input { get; set; }
        public string wa_id { get; set; }
    }

    public class Message
    {
        public string id { get; set; }
    }

    public class mod_Meta_MessageResponce
    {
        public string messaging_product { get; set; }
        public List<Contact> contacts { get; set; }
        public List<Message> messages { get; set; }
    }
}
