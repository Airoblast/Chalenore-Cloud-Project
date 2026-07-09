namespace SMSWizard_Cloud.Components.Dto.Experian
{
    public class Experian_Dto
    {
    }

    public class CreditReportHeaderDto
    {
        /// <summary>
        /// The unique CC_ENQUIRY_ID from the Experian response/Database
        /// </summary>
        public string EnquiryId { get; set; }

        /// <summary>
        /// The internal Application ID associated with the credit pull
        /// </summary>
        public string ApplicationId { get; set; }

        /// <summary>
        /// The timestamp when the report was originally pulled
        /// </summary>
        public DateTime DatePulled { get; set; }

        /// <summary>
        /// Optional: Reference to show who pulled the report or a status
        /// </summary>
        public string Reference { get; set; }
    }
}
