using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SMSWizardServiceNew.Models
{
    internal class mod_Contacts
    {
        public class CheckContact
        {
            public string blocking { get; set; } = "wait";
            public List<string> contacts { get; set; }
        }

        public class Contactstatus
        {
            public string input { get; set; }
            public string status { get; set; }
            public string wa_id { get; set; }
        }

        public class CheckContactSuccess
        {
            public List<Contactstatus> contacts { get; set; }
        }

        public class Dealer
        {
            public string name { get; set; }
            public string DealerCode { get; set; }
            public string SalesCode { get; set; }
            public string DealerContact { get; set; }

        }
    }
}
