using static SMSWizardREST.Model.Messages;

namespace SMSWizardREST.Model
{
   

    public class WHGroups
        {
            public List<WHGroup> groups { get; set; }
            public WHEvent @event { get; set; }
            public string channel_id { get; set; }
        }

    public class WHGroup
    {
        public string id { get; set; }
        public string name { get; set; }
        public string type { get; set; }
        public int timestamp { get; set; }
        public List<WHParticipant> participants { get; set; }
        public int name_at { get; set; }
        public int created_at { get; set; }
        public string created_by { get; set; }
    }

    public class WHAfterUpdate
    {
        public string id { get; set; }
        public string name { get; set; }
        public string type { get; set; }
        public int timestamp { get; set; }
        public string chat_pic { get; set; }
        public string chat_pic_full { get; set; }
        public int unread { get; set; }
        public bool not_spam { get; set; }
        public WHLastMessage last_message { get; set; }
        public List<WHParticipant> participants { get; set; }
        public int name_at { get; set; }
        public int created_at { get; set; }
        public string created_by { get; set; }
        public bool? announcements { get; set; }
    }

    public class WHBeforeUpdate
    {
        public string id { get; set; }
        public string name { get; set; }
        public string type { get; set; }
        public int timestamp { get; set; }
        public int unread { get; set; }
        public bool not_spam { get; set; }
        public WHLastMessage last_message { get; set; }
        public List<WHParticipant> participants { get; set; }
        public int name_at { get; set; }
        public int created_at { get; set; }
        public string created_by { get; set; }
    }

    public class WHParticipant
    {
        public string id { get; set; }
        public string rank { get; set; }
    }

    public class WHGroupsUpdate
    {
        public WHBeforeUpdate before_update { get; set; }
        public WHAfterUpdate after_update { get; set; }
        public List<string> changes { get; set; }
    }

    public class WHLastMessage
    {
        public string id { get; set; }
        public string type { get; set; }
        public string subtype { get; set; }
        public string chat_id { get; set; }
        public string from { get; set; }
        public bool from_me { get; set; }
        public string source { get; set; }
        public int timestamp { get; set; }
    }

    public class WHGroup_Update
    {
        public List<WHGroupsUpdate> groups_updates { get; set; }
        public WHEvent @event { get; set; }
        public string channel_id { get; set; }
    }

    public class WHGroupsParticipant
    {
        public string group_id { get; set; }
        public List<string> participants { get; set; }
        public string action { get; set; }
    }

    public class WHGroupsParticipants
    {
        public List<WHGroupsParticipant> groups_participants { get; set; }
        public WHEvent @event { get; set; }
        public string channel_id { get; set; }
    }



}
