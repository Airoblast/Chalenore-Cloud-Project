using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace SharedModels.DTO.Experian
{
    public class SoapResponseDTOs
    {
        [XmlRoot(ElementName = "Envelope", Namespace = "http://schemas.xmlsoap.org/soap/envelope/")]
        public class SoapEnvelope
        {
            [XmlElement(ElementName = "Body")]
            public SoapBody Body { get; set; }
        }

        // The <S:Body> element
        public class SoapBody
        {
            [XmlElement(ElementName = "doCreditSnapResponse", Namespace = "http://webServices/")]
            public DoCreditSnapResponse Response { get; set; }
        }

        // The <ns2:doCreditSnapResponse> element
        public class DoCreditSnapResponse
        {
            [XmlElement(ElementName = "TransReplyClass")]
            public TransReplyClass TransReplyClass { get; set; }
        }

        // The <TransReplyClass> element
        public class TransReplyClass
        {
            [XmlElement(ElementName = "transactionCompleted")]
            public bool TransactionCompleted { get; set; }

            // This holds the raw JSON string: {"enquiryId":"492174144",...}
            [XmlElement(ElementName = "retData")]
            public string RetDataJson { get; set; }
        }
    }
}
