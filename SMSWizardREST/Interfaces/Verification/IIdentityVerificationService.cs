using static SMSWizardREST.DTO.Verification;

namespace SMSWizardREST.Interfaces.Verification
{
    public interface IIdentityVerificationService
    {
        /// <summary>
        /// Generates a dynamic list of security questions (KBA) based on the customer's credit report.
        /// </summary>
        /// <param name="applicationId">The Application ID to look up the saved credit report.</param>
        /// <param name="isSuspicious">If true, generates a harder or longer set of questions.</param>
        /// <returns>A list of questions with multiple-choice options.</returns>
        Task<List<SecurityQuestion>> GenerateQuestionsAsync(string applicationId, bool isSuspicious);

        /// <summary>
        /// Checks the submitted answers against the correct answers stored in cache/session.
        /// </summary>
        /// <param name="request">The DTO containing the Question IDs and the selected answers.</param>
        /// <returns>Result indicating if the user passed or failed.</returns>
        VerificationResult VerifyAnswers(VerificationRequest request);
    }
}
