using System;

namespace SharedModels.DTO
{
    public class SMSLogDto
    {
        public string Tonumber { get; set; }
        public string Msg { get; set; }
        public string Timesent { get; set; }
        public string Timedelivered { get; set; }
        public string Statusdescription { get; set; }
    }
}
