using Dapper;
using DataBase;
using Microsoft.Data.SqlClient;
using SMSWizardREST.Interfaces.Experian;
using SMSWizardREST.Interfaces.Verification;
using System.Data;
using System.Globalization;
using static SMSWizardREST.DTO.Verification;

namespace SMSWizardREST.Services.Verification
{
    public class IdentityVerificationService : IIdentityVerificationService
    {
        private readonly IExperianService _experianService;
        private readonly IConfiguration _configuration;

        // In-memory cache for demo purposes. 
        // In production, use IDistributedCache (Redis/SQL) or a database table to store the correct answer keys temporarily.
        private static Dictionary<string, Dictionary<int, string>> _correctAnswersStore = new();

        public IdentityVerificationService(IExperianService experianService, IConfiguration configuration)
        {
            _experianService = experianService;
            _configuration = configuration;
        }

        public async Task<List<SecurityQuestion>> GenerateQuestionsAsync(string applicationId, bool isSuspicious)
        {
            var report = await _experianService.GetSavedCreditReport(applicationId);
            var bankTransactions = await GetBankTransactionsAsync(applicationId);

            var pool = new List<(string Text, string Answer, List<string> Decoys)>();

            // --- CREDIT REPORT QUESTIONS ---
            if (report?.CC_RESULTS != null)
            {
                // 1. Current/Previous Address (EnqCC_ADDRESS)
                var address = report.CC_RESULTS.EnqCC_ADDRESS?.FirstOrDefault()?.LINE_1;
                if (!string.IsNullOrEmpty(address))
                    pool.Add(("Which address is associated with you?", address, GetRandomStreetAddresses()));

                // 2. Employer Name (EnqCC_EMPLOYER)
                var employer = report.CC_RESULTS.EnqCC_EMPLOYER?.FirstOrDefault()?.EMP_NAME;
                if (!string.IsNullOrEmpty(employer))
                    pool.Add(("Which of these is a current or previous employer?", employer, GetRandomCompanies()));

                // 3. Bank Account Provider (EnqCC_CPA_ACCOUNTS)
                var bank = report.CC_RESULTS.EnqCC_CPA_ACCOUNTS?.FirstOrDefault()?.SUBSCRIBER_NAME;
                if (!string.IsNullOrEmpty(bank))
                    pool.Add(("Which bank/provider do you have an active account with?", bank, GetRandomBanks()));

                // 4. Telephone Suffix (EnqCC_TELEPHONE)
                var phone = report.CC_RESULTS.EnqCC_TELEPHONE?.FirstOrDefault()?.TEL_NUMBER;
                if (!string.IsNullOrEmpty(phone) && phone.Length > 3)
                {
                    string suffix = phone.Substring(phone.Length - 3);
                    pool.Add(($"Your registered phone number ends in which 3 digits?", suffix, new List<string> { "123", "455", "089", "762", "331" }));
                }

                // 5. Employment Date (EnqCC_EMPLOYER)
                var empDateRaw = report.CC_RESULTS.EnqCC_EMPLOYER?.FirstOrDefault()?.EMP_DATE;
                if (DateTime.TryParse(empDateRaw, out DateTime parsedDate))
                {
                    pool.Add(("In which year did you start your reported employment?", parsedDate.Year.ToString(), new List<string> { "2018", "2020", "2015", "2022" }));
                }

                // Suspicious/High-Risk Experian Questions
                if (isSuspicious)
                {
                    var nlrAccount = report.CC_RESULTS.EnqCC_NLR_ACCOUNTS?.FirstOrDefault();
                    if (nlrAccount != null)
                    {
                        pool.Add(("What is the approximate monthly installment of one of your loans?", ToAmountString(nlrAccount.INSTALMENT_AMOUNT), new List<string> { "R1500", "R4500", "R800", "R12000" }));
                    }

                    var openDateRaw = report.CC_RESULTS.EnqCC_CPA_ACCOUNTS?.FirstOrDefault()?.OPEN_DATE;
                    if (!string.IsNullOrEmpty(openDateRaw))
                    {
                        pool.Add(("In which month did you open your most recent credit account?", openDateRaw, new List<string> { "January", "June", "September", "December" }));
                    }
                }
            }

            // --- BANK TRANSACTION QUESTIONS ---
            if (bankTransactions != null && bankTransactions.Any())
            {
                // Salary Question
                var salaryTrans = bankTransactions.Where(x => x.Category == "Salary").OrderByDescending(x => x.TransactionDate).FirstOrDefault();
                if (salaryTrans != null)
                {
                    pool.Add(($"On {salaryTrans.TransactionDate:yyyy-MM-dd}, what was the amount of your salary deposit?", ToAmountString(salaryTrans.AmountIn), GenerateAmountDecoys(salaryTrans.AmountIn)));
                }

                // Debit Order Question
                var debitTrans = bankTransactions.Where(x => x.Category == "DebitOrder").OrderByDescending(x => x.TransactionDate).OrderBy(x => Guid.NewGuid()).FirstOrDefault();
                if (debitTrans != null)
                {
                    pool.Add(($"Which of these debit orders appeared on your bank statement around {debitTrans.TransactionDate:yyyy-MM-dd}?", debitTrans.Description, GetRandomCompanies()));
                    pool.Add(($"What was the amount of the debit order for '{debitTrans.Description}' on {debitTrans.TransactionDate:yyyy-MM-dd}?", ToAmountString(debitTrans.AmountOut), GenerateAmountDecoys(debitTrans.AmountOut)));
                }

                // Running Total Question
                var anyTrans = bankTransactions.OrderBy(x => Guid.NewGuid()).FirstOrDefault();
                if (anyTrans != null)
                {
                    pool.Add(($"What was your account balance (running total) after the transaction on {anyTrans.TransactionDate:yyyy-MM-dd} of {ToAmountString(anyTrans.AmountIn > 0 ? anyTrans.AmountIn : anyTrans.AmountOut)}?", ToAmountString(anyTrans.RunningTotal), GenerateAmountDecoys(anyTrans.RunningTotal)));
                }

                // Date Question
                var dateTrans = bankTransactions.OrderBy(x => Guid.NewGuid()).FirstOrDefault();
                if (dateTrans != null)
                {
                    decimal amt = dateTrans.AmountIn > 0 ? dateTrans.AmountIn : dateTrans.AmountOut;
                    pool.Add(($"On which date did you have a {dateTrans.Category.ToLower()} transaction of {ToAmountString(amt)}?", dateTrans.TransactionDate.ToString("yyyy-MM-dd"), GetRandomDates(dateTrans.TransactionDate)));
                }

                // Fee Question
                var feeTrans = bankTransactions.Where(x => x.Fee > 0).OrderBy(x => Guid.NewGuid()).FirstOrDefault();
                if (feeTrans != null)
                {
                    pool.Add(($"What was the service fee for your transaction of {ToAmountString(feeTrans.AmountIn > 0 ? feeTrans.AmountIn : feeTrans.AmountOut)} on {feeTrans.TransactionDate:yyyy-MM-dd}?", ToAmountString(feeTrans.Fee), GenerateAmountDecoys(feeTrans.Fee)));
                }
            }

            if (!pool.Any())
                throw new Exception("Could not generate any verification questions. Insufficient bureau or bank data.");

            // --- SHUFFLE AND PICK 5 ---
            var random = new Random();
            var selectedPool = pool.OrderBy(x => random.Next()).Take(5).ToList();

            var questions = new List<SecurityQuestion>();
            var correctAnswers = new Dictionary<int, string>();
            int qId = 1;

            foreach (var item in selectedPool)
            {
                // Convert to Sentence Case
                string questionText = ToSentenceCase(item.Text);
                string answer = ToSentenceCase(item.Answer);
                List<string> decoys = item.Decoys.Select(x => ToSentenceCase(x)).ToList();

                var (question, correctAnswer) = GenerateMultipleChoice(qId, questionText, answer, decoys);
                questions.Add(question);
                correctAnswers.Add(qId, correctAnswer);
                qId++;
            }

            _correctAnswersStore[applicationId] = correctAnswers;
            return questions;
        }

        private string ToSentenceCase(string input)
        {
            if (string.IsNullOrEmpty(input)) return input;
            input = input.ToLower().Trim();
            if (input.Length > 1)
                return char.ToUpper(input[0]) + input.Substring(1);
            return input.ToUpper();
        }

        private string ToAmountString(object amount)
        {
            if (amount == null) return "R0.00";
            if (decimal.TryParse(amount.ToString(), out decimal dec))
                return dec.ToString("C", new CultureInfo("en-ZA"));
            return amount.ToString();
        }

        private List<string> GenerateAmountDecoys(decimal amount)
        {
            var decoys = new List<string>();
            var random = new Random();
            decoys.Add(ToAmountString(amount + random.Next(100, 500)));
            decoys.Add(ToAmountString(Math.Max(0, amount - random.Next(50, 200))));
            decoys.Add(ToAmountString(amount * 1.1m));
            decoys.Add(ToAmountString(amount * 0.9m));
            return decoys;
        }

        private List<string> GetRandomDates(DateTime correctDate)
        {
            var decoys = new List<string>();
            var random = new Random();
            for (int i = 0; i < 4; i++)
            {
                var d = correctDate.AddDays(random.Next(-15, 15));
                if (d.Date != correctDate.Date)
                    decoys.Add(d.ToString("yyyy-MM-dd"));
            }
            return decoys.Distinct().ToList();
        }

        private async Task<List<BankTransaction>> GetBankTransactionsAsync(string applicationId)
        {
            try
            {
                clsDatabase _db = new clsDatabase();
                using (IDbConnection db = new SqlConnection(_db.ConnectionString()))
                {
                    string sql = @"
SELECT abt.ApplicationID, abt.TransactionDate, abt.Description, abt.AccountNumber, abt.Category, abt.AmountIn, abt.AmountOut, abt.Fee, abt.RunningTotal
FROM ApplicationsBankTransactions abt
INNER JOIN AffordabilityReport ar ON abt.AffordabilityReportId = ar.AffordabilityReportId
WHERE (abt.ApplicationID = @ApplicationID) AND ar.Active = 1 AND (abt.Category = N'DebitOrder' OR abt.Category = N'Salary')";
                    var result = await db.QueryAsync<BankTransaction>(sql, new { ApplicationID = int.Parse(applicationId) });
                    return result.ToList();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching bank transactions: {ex.Message}");
                return new List<BankTransaction>();
            }
        }

        private class BankTransaction
        {
            public int ApplicationID { get; set; }
            public DateTime TransactionDate { get; set; }
            public string Description { get; set; }
            public string AccountNumber { get; set; }
            public string Category { get; set; }
            public decimal AmountIn { get; set; }
            public decimal AmountOut { get; set; }
            public decimal Fee { get; set; }
            public decimal RunningTotal { get; set; }
        }

        public VerificationResult VerifyAnswers(VerificationRequest request)
        {
            if (!_correctAnswersStore.TryGetValue(request.ApplicationId, out var keySheet))
                return new VerificationResult { IsVerified = false, Message = "Session expired. Please reload questions." };

            int correctCount = 0;
            foreach (var ans in request.Answers)
            {
                if (keySheet.ContainsKey(ans.QuestionId))
                {
                    // Compare answers (Trim and ignore case to be safe)
                    string correctAnswer = keySheet[ans.QuestionId];
                    if (string.Equals(correctAnswer, ans.SelectedAnswer, StringComparison.OrdinalIgnoreCase))
                    {
                        correctCount++;
                    }
                }
            }

            // PASS Logic: Determine your threshold. Here we require 100% accuracy.
            bool passed = keySheet.Count > 0 && correctCount == keySheet.Count;

            return new VerificationResult
            {
                IsVerified = passed,
                Score = keySheet.Count == 0 ? 0 : (int)((double)correctCount / keySheet.Count * 100),
                Message = passed ? "Identity Verified Successfully" : "Verification Failed. Incorrect answers provided."
            };
        }

        // --- Helpers to generate Fake Options ---
        private (SecurityQuestion Question, string Answer) GenerateMultipleChoice(int id, string text, string correct, List<string> decoys)
        {
            var options = new List<string>();

            // Add 3 random decoys (Distinct from the correct answer)
            var random = new Random();
            var distinctDecoys = decoys.Where(d => !string.Equals(d, correct, StringComparison.OrdinalIgnoreCase)).Distinct().ToList();
            var selectedDecoys = distinctDecoys.OrderBy(x => random.Next()).Take(3).ToList();
            
            // If we don't have enough decoys, add some generic ones
            while (selectedDecoys.Count < 3)
            {
                selectedDecoys.Add("None of the above");
                if (selectedDecoys.Count >= 3) break;
                selectedDecoys.Add("Not applicable");
            }

            options.AddRange(selectedDecoys);

            // Add the real answer
            options.Add(correct);

            // Shuffle final list so the answer isn't always last
            var shuffledOptions = options.OrderBy(x => random.Next()).ToList();

            return (new SecurityQuestion { QuestionId = id, QuestionText = text, Options = shuffledOptions }, correct);
        }

        // --- Fake Data Generators (Expand these lists for better security) ---
        private List<string> GetRandomStreetAddresses() => new List<string>
        {
            "12 Church Street",
            "45 Main Road",
            "88 Nelson Mandela Blvd",
            "19 Protea Avenue",
            "5 Sandton Drive",
            "101 Long Street"
        };

        private List<string> GetRandomCompanies() => new List<string>
        {
            "Shoprite Checkers",
            "Telkom SA",
            "Eskom Holdings",
            "Discovery Limited",
            "MTN Group",
            "Pick n Pay"
        };

        private List<string> GetRandomBanks() => new List<string>
        {
            "ABSA Bank",
            "Standard Bank",
            "Capitec Bank",
            "Nedbank",
            "FNB",
            "Vodacom"
        };
    }
}
