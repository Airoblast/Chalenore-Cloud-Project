namespace SMSWizard_Cloud.Components.Dto
{
    public class Verification
    {
        public class SecurityQuestion
        {
            public int QuestionId { get; set; }
            public string QuestionText { get; set; } = string.Empty;
            public List<string> Options { get; set; } = new List<string>();
        }

        public class VerificationRequest
        {
            public string ApplicationId { get; set; }
            public List<AnswerSubmission> Answers { get; set; }
        }

        public class AnswerSubmission
        {
            public int QuestionId { get; set; }
            public string SelectedAnswer { get; set; }
        }

        public class VerificationResult
        {
            public bool IsVerified { get; set; }
            public int Score { get; set; }
            public string Message { get; set; }
            public bool RequireMoreQuestions { get; set; }
        }
    }
}
