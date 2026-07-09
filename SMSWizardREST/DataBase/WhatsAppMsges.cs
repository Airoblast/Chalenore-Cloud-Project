using System.ComponentModel.DataAnnotations;

namespace SMSWizardREST.DataBase
{
    public class WhatsAppMsges
    {
        public string MessageID { get; set; }

        [Key]
        public string WhatsAppID { get; set; }
        public string Message { get; set; }
        public string ToNumber { get; set; }
        public string Conversation { get; set; }
        public DateTime DateSend { get; set; }
        public DateTime DateDelivred { get; set; }
        public DateTime DateRead { get; set; }
        public string InOut { get; set; }
        public string SendBy { get; set; }
        public DateTime Synced { get; set; }
        public string msgType { get; set; }
        public string FileName { get; set; }
        public string File_Name { get; set; }
        public string Pc { get; set; }
        public string From_Name { get; set; }
        public string QuotedMsg { get; set; }
        public string PcDone { get; set; }
        public string Authentication { get; set; }
        public string NewUser { get; set; }
        public string Chat_ID { get; set; }

    }

    public class Groups
    {

        [Key]
        public string ID { get; set; }
        public string Name { get; set; }
        public string Type { get; set; }
        public DateTime timestamp { get; set; }
        public string not_spam { get; set; }
        public string Deleted { get; set; }
        public string Avatar { get; set; }

    }
    public class WhatsAppMsges_Meta
    {
        public string MessageID { get; set; }

        [Key]
        public string WhatsAppID { get; set; }
        public string Message { get; set; }
        public string ToNumber { get; set; }
        public string Conversation { get; set; }
        public DateTime DateSend { get; set; }
        public DateTime DateDelivred { get; set; }
        public DateTime DateRead { get; set; }
        public string InOut { get; set; }
        public string SendBy { get; set; }
        public DateTime Synced { get; set; }
        public string msgType { get; set; }
        public string FileName { get; set; }
        public string File_Name { get; set; }
        public string Pc { get; set; }
        public string From_Name { get; set; }
        public string QuotedMsg { get; set; }
        public string PcDone { get; set; }
        public string Authentication { get; set; }
        public string NewUser { get; set; }
        public string Chat_ID { get; set; }

    }
}
