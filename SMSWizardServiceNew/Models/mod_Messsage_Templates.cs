using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SMSWizardServiceCloud.Models
{
    public class Component
    {
        public string type { get; set; }
        public string format { get; set; }
        public string text { get; set; }
    }

    public class Cursors
    {
        public string before { get; set; }
        public string after { get; set; }
    }

    public class Datum
    {
        public string name { get; set; }
        public string parameter_format { get; set; }
        public List<Component> components { get; set; }
        public string language { get; set; }
        public string status { get; set; }
        public string category { get; set; }
        public string id { get; set; }
    }

    public class Paging
    {
        public Cursors cursors { get; set; }
    }

    public class mod_MessageTemplates
    {
        public List<Datum> data { get; set; }
        public Paging paging { get; set; }
    }
}
