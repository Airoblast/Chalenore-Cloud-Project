using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SMSWizardServiceCloud.Models
{
    internal class cls_MailingList
    {
    }
    public class MailingLists
    {
        public List<MailingList> MailingList { get; set; }
        public int TotalCount { get; set; } = 0; // The total count of items before paging
        public float page { get; set; }
        public float perPage { get; set; }
        public float totalPages { get; set; }
    }

   
    public class MailingList
    {
        public string Name { get; set; }
        public string Subject { get; set; }
        public string EMailMsg { get; set; }
        public string WhatsAppMsg { get; set; }
        public string WordDoc { get; set; }
        public string FromAddress { get; set; }
        public string PDFName { get; set; }
        public string MetaTemplate { get; set; }
        public string MetaParameters { get; set; }
        public string SMSTemplate { get; set; }
        public string SMSParameters { get; set; }
        public string Signature { get; set; }
        public string FromUserName { get; set; }
        public string FromPassword { get; set; }

    }
    public class Templates
    {
        public string Name { get; set; }
        public string Msg { get; set; }
    }
    public class MetaTemplateDocument
    {
        public string CellNo { get; set; }
        public string TemplateName { get; set; }
        public string Url { get; set; }
        public string Json { get; set; }
        public string FileName { set; get; }
        public string BatchID { get; set; }
        public string FileName2 { get; set; }
        public string ButtonLink { get; set; }
        public string ButtonLink2 { get; set; }
        public string Msg { get; set; }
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
        public string BatchID { get; set; }

    }

}
