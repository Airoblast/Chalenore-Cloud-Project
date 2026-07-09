using System.Collections.Generic;

namespace SMSWizardServiceCloud.MetaWhatsapp.Models
{
    public class Contact
    {
        public string input { get; set; }
        public string wa_id { get; set; }
    }

    public class Message
    {
        public string id { get; set; }
        public string message_status { get; set; }
    }

    public class MetaMessage
    {
        public string messaging_product { get; set; }
        public List<Contact> contacts { get; set; }
        public List<Message> messages { get; set; }
    }

}
