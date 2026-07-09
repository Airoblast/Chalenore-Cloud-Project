using System;

namespace SharedModels.DTO.Dealers
{
    public class DealerFormSubmissionDto
    {
        public int Id { get; set; }
        public string SubmissionId { get; set; }
        public string FormId { get; set; }
        public string FormName { get; set; }
        public string FullName { get; set; }
        public string CompanyName { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }
        public string Interest { get; set; }
        public string Message { get; set; }
        public DateTime? SubmissionTime { get; set; }
        public string Payload { get; set; }
        public string Comments { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }
}
