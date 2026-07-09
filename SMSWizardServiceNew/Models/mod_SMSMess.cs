using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace SMSWizardServiceCloud.Models
{
    [XmlRoot(ElementName = "message")]
    public class SMS_Message
    {

        [XmlAttribute(AttributeName = "type")]
        public string Type { get; set; }

        [XmlAttribute(AttributeName = "key")]
        public int Key { get; set; }

        [XmlAttribute(AttributeName = "tonumber")]
        public double Tonumber { get; set; }

        [XmlAttribute(AttributeName = "message")]
        public string SMSMessage { get; set; }

        [XmlAttribute(AttributeName = "timesent")]
        public string Timesent { get; set; }

        [XmlAttribute(AttributeName = "timedelivered")]
        public string Timedelivered { get; set; }

        [XmlAttribute(AttributeName = "delivered")]
        public int Delivered { get; set; }

        [XmlAttribute(AttributeName = "status")]
        public int Status { get; set; }

        [XmlAttribute(AttributeName = "statusdescription")]
        public string Statusdescription { get; set; }
    }

    [XmlRoot(ElementName = "aatsms")]
    public class Aatsms
    {

        [XmlElement(ElementName = "message")]
        public List<SMS_Message> Message { get; set; }
    }


    [XmlRoot(ElementName = "message")]
    public class Recv_Message
    {

        [XmlAttribute(AttributeName = "type")]
        public string Type { get; set; }

        [XmlAttribute(AttributeName = "key")]
        public int Key { get; set; }

        [XmlAttribute(AttributeName = "fromnumber")]
        public double Fromnumber { get; set; }

        [XmlAttribute(AttributeName = "message")]
        public string Message { get; set; }

        [XmlAttribute(AttributeName = "timereceived")]
        public string Timereceived { get; set; }
    }

    [XmlRoot(ElementName = "aatsms")]
    public class Rec_Aatsms
    {

        [XmlElement(ElementName = "message")]
        public List<Recv_Message> Message { get; set; }
    }
}
