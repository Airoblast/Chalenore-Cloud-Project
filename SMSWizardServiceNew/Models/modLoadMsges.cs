using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SMSWizardServiceCloud.Models
{
    public class LAction
    {
        public string target { get; set; }
        public string type { get; set; }
    }

    public class LContext
    {
        public LConversion conversion { get; set; }
        public string quoted_id { get; set; }
        public string quoted_author { get; set; }
        public LQuotedContent quoted_content { get; set; }
        public string quoted_type { get; set; }
    }

    public class LConversion
    {
        public string source { get; set; }
        public int delay { get; set; }
    }

    public class LDocument
    {
        public string id { get; set; }
        public string mime_type { get; set; }
        public int file_size { get; set; }
        public string sha256 { get; set; }
        public string file_name { get; set; }
        public string link { get; set; }
        public string caption { get; set; }
        public string filename { get; set; }
        public int page_count { get; set; }
        public string preview { get; set; }
    }

    public class LImage
    {
        public string id { get; set; }
        public string mime_type { get; set; }
        public int file_size { get; set; }
        public string sha256 { get; set; }
        public string link { get; set; }
        public int width { get; set; }
        public int height { get; set; }
        public string preview { get; set; }
        public string caption { get; set; }
    }

    public class LMessage
    {
        public string id { get; set; }
        public bool from_me { get; set; }
        public string type { get; set; }
        public string chat_id { get; set; }
        public int timestamp { get; set; }
        public string source { get; set; }
        public LText text { get; set; }
        public string from { get; set; }
        public string from_name { get; set; }
        public LImage image { get; set; }
        public LContext context { get; set; }
        public LDocument document { get; set; }
        public Action action { get; set; }
        public string subtype { get; set; }
    }

    public class LQuotedContent
    {
        public string body { get; set; }
        public string id { get; set; }
        public string mime_type { get; set; }
        public int? file_size { get; set; }
        public string sha256 { get; set; }
        public string caption { get; set; }
        public int? width { get; set; }
        public int? height { get; set; }
        public string preview { get; set; }
    }

    public class Loadmsgs_Root
    {
        public List<LMessage> messages { get; set; }
        public int count { get; set; }
        public int total { get; set; }
    }

    public class LText
    {
        public string body { get; set; }
    }
}
