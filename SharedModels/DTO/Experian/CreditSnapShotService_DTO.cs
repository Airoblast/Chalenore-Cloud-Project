using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SharedModels.DTO.Experian
{
    public class CSSS_Reason
    {
        public string reasonCode { get; set; }
        public string reasonDescription { get; set; }
    }

    public class CSSS_Results
    {
        public string totalOutstandingBalance { get; set; }
        public string totalMonthlyInstallment { get; set; }
        public string numberOfEnquiries { get; set; }
        public string overdueBalance { get; set; }
        public string safpsPerpetrator { get; set; }
        public string adverseCount { get; set; }
        public string totalAmountArrears { get; set; }
        public string totalFraudNoticesCount { get; set; }
        public string totalJudgment { get; set; }
        public string totalNumberOfAdminOrders { get; set; }
        public string totalNumberOfDefaultListings { get; set; }
        public string totalNumberOfSequestrations { get; set; }
        public string totalNumberOfRehabilitationOrders { get; set; }
        public List<CSSS_Score> Scores { get; set; }
    }

    public class CSSS_CreditSnapShotService
    {
        public string enquiryId { get; set; }
        public string idNumber { get; set; }
        public string Name { get; set; }
        public string Surname { get; set; }
        public string Reference { get; set; }
        public CSSS_Results results { get; set; }
    }

    public class CSSS_Score
    {
        public string thinFileIndicator { get; set; }
        public string resultType { get; set; }
        public string score { get; set; }
        public List<CSSS_Reason> reasons { get; set; }
    }

    public class CSSS_Request
    {

        public string IdNumber { get; set; }
        public string Name { get; set; }
        public string Surname { get; set; }
        public string Reference { get; set; }
        public string Version { get; set; } = "4.0"; // Default based on your image
    }

    public class GetPersonScore_Request
    {
        public string ApplicationID { get; set; }
        public string IdNumber { get; set; }
    }


    public class GPS_Reason
    {
        public string reasonCode { get; set; }
        public string reasonDescription { get; set; }
    }

    public class GPS_Result
    {
        public string resultType { get; set; }
        public string score { get; set; }
        public List<GPS_Reason> reasons { get; set; }
    }

    public class GPS_GetpPersonScoreService
    {
        public string idNumber { get; set; }
        public List<GPS_Result> results { get; set; }
    }
}
