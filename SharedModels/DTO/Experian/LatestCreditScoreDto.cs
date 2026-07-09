using System;

namespace SharedModels.DTO.Experian
{
    public class LatestCreditScoreDto
    {
        public string ApplicationID { get; set; }
        public string CC_ENQUIRY_ID { get; set; }
        public string SCORE_TYPE { get; set; }
        public string RISK_TYPE { get; set; }
        public int SCORE { get; set; }
        public DateTime DateCreated { get; set; }
    }
}
