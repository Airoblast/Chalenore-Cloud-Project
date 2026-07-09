using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SMSWizardServiceCloud.Models
{
    public class Action
    {
        public string target { get; set; }
        public string type { get; set; }
        public string emoji { get; set; }
    }

    public class Context
    {
        public string quoted_id { get; set; }
        public string quoted_type { get; set; }
        public QuotedContent quoted_content { get; set; }
        public string quoted_author { get; set; }
        public bool? forwarded { get; set; }
        public int? forwarding_score { get; set; }
    }

    public class Gif
    {
        public string id { get; set; }
        public string mime_type { get; set; }
        public int file_size { get; set; }
        public string sha256 { get; set; }
        public int width { get; set; }
        public int height { get; set; }
        public int seconds { get; set; }
        public bool autoplay { get; set; }
    }

    public class _Group
    {
        public string id { get; set; }
        public string name { get; set; }
        public string type { get; set; }
        public int timestamp { get; set; }
        public bool mute { get; set; }
        public string mute_until { get; set; }
        public int unread { get; set; }
        public bool not_spam { get; set; }
        public LastMessage last_message { get; set; }
        public List<Participant> participants { get; set; }
        public int name_at { get; set; }
        public string description { get; set; }
        public string description_id { get; set; }
        public object created_at { get; set; }
        public string created_by { get; set; }
        public bool restricted { get; set; }
        public bool? announcements { get; set; }
        public int? ephemeral { get; set; }
        public bool? is_default_subgroup { get; set; }
    }

    public class Image
    {
        public string id { get; set; }
        public string mime_type { get; set; }
        public int file_size { get; set; }
        public string sha256 { get; set; }
        public int width { get; set; }
        public int height { get; set; }
    }

    public class LastMessage
    {
        public string id { get; set; }
        public string type { get; set; }
        public string chat_id { get; set; }
        public string from { get; set; }
        public bool from_me { get; set; }
        public string from_name { get; set; }
        public string source { get; set; }
        public int timestamp { get; set; }
        public Text text { get; set; }
        public Action action { get; set; }
        public string subtype { get; set; }
        public string status { get; set; }
        public Image image { get; set; }
        public Context context { get; set; }
        public List<Reaction> reactions { get; set; }
        public LinkPreview link_preview { get; set; }
        public Gif gif { get; set; }
    }

    public class LinkPreview
    {
        public string body { get; set; }
        public string url { get; set; }
        public string title { get; set; }
        public string description { get; set; }
        public string canonical { get; set; }
        public string preview { get; set; }
    }

    public class Participant
    {
        public string id { get; set; }
        public string rank { get; set; }
    }

    public class QuotedContent
    {
        public string body { get; set; }
    }

    public class Reaction
    {
        public string id { get; set; }
        public string emoji { get; set; }
        public object t { get; set; }
    }

    public class _Groups
    {
        public List<_Group> groups { get; set; }
        public int count { get; set; }
        public int total { get; set; }
    }

    public class Text
    {
        public string body { get; set; }
    }

}
