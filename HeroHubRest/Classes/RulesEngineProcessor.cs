using Dapper;
using HeroHubRest.Interfaces;
using HeroHubRest.Interfaces.Rules;
using HeroHubRest.Services;
using System.Data.SqlClient;
using HeroHubRest.Classes;
using SharedModels.DTO;
using SharedModels.DTO.Rules;
using SharedModels.Modles;
using System;

namespace HeroHubRest.Classes
{
    public class RulesEngineProcessor
    {
        private readonly IRulesDataService _rulesDataService;
        private readonly IApplicationsInterface _applicationsService; // Replaced IApplicationDataService and IApplicationLogService
        private readonly ILogger<RulesEngineProcessor> _logger;

        private readonly clsDatabase _db;

 
        // The processor now takes the Rules Data Service, the existing Applications Interface, and a logger
        public RulesEngineProcessor(
            IRulesDataService rulesDataService,
            IApplicationsInterface applicationsService,
            ILogger<RulesEngineProcessor> logger, clsDatabase db)
        {
            _rulesDataService = rulesDataService;
            _applicationsService = applicationsService;
            _logger = logger;
            _db = db;
        }

        /// <summary>
        /// Evaluates an application by ID: pulls data, processes rules, and handles logging/status updates.
        /// </summary>
        /// <param name="applicationID">The decimal ID of the loan application to process.</param>
        /// <returns>RuleEngineResult containing the final outcome.</returns>
        public async Task<RuleEngineResult> ProcessApplicationAsync(decimal applicationID, string CheckName)
        {
            // 1. Retrieve the Application Data using the existing IApplicationsInterface
            // NOTE: We assume IApplicationsInterface has a method to fetch the loanApplicationModel 
            // by applicationID, or you will need to add one.
            AdditionalInfoFormDto application = await _applicationsService.GetApplicationDetailsAsync((int)applicationID); // Assuming ApplicationID is an int in the method signature.

            if (application == null)
            {
                _logger.LogError($"Application ID {applicationID} not found for rule processing.");
                return new RuleEngineResult { Passed = false, Outcome = "Error", Reason = $"Application ID {applicationID} not found." };
            }

            // 2. Log the start of the Rules Engine process using the existing IApplicationsInterface log method
            await _applicationsService.CreateProgressLogEntryAsync(new ApplicationProgressLogDto
            {
                ApplicationID = applicationID,
                StepName = "Rules Engine Check",
                Status = "Started",
                Notes = "Initiating automated rules processing."
            });

            // 3. Load ALL active rules and process sequentially
            List<RuleDto> allRules = await _rulesDataService.GetAllRulesAsync();

            if (allRules == null || !allRules.Any())
            {
                _logger.LogWarning($"Application {applicationID}: No active rules loaded. Referring for manual check.");
                // Continue processing to allow manual referral logic downstream
            }

            var groupedRules = allRules

       // The casting to dynamic allows accessing SequenceOrder which is expected to be returned
       // by the underlying data service but is missing from the RuleDto definition itself.
       // If you can update RuleDto to include 'public int SequenceOrder { get; set; }', please do.
       // For now, we will assume the result set contains SequenceOrder and cast:

       .Select(r => new { Rule = r, SequenceOrder = r.GetType().GetProperty("SequenceOrder")?.GetValue(r) ?? 9999 })
       .Where (w => w.Rule.CategoryName == CheckName) // Filter rules by CheckName (CategoryName)
       .GroupBy(r => r.Rule.CategoryID)
       .OrderBy(g => (int)g.First().SequenceOrder);

            bool isRepeatCustomer = false;
            try
            {
                var repeatResponse = await _applicationsService.IsRepeatCustomerAsync((int)applicationID);
                if (repeatResponse != null && repeatResponse.Success)
                {
                    isRepeatCustomer = repeatResponse.Data;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error checking if application ID {applicationID} is a repeat customer.");
            }

            RuleEngineResult finalResult = new RuleEngineResult { Passed = true, Outcome = "Continue" };

            string? previousDeclineReason = await GetPreviousDeclineReasonAsync((int)applicationID);

            foreach (var ruleGroup in groupedRules)
            {
                foreach (var ruleData in ruleGroup.OrderBy(r => r.Rule.RuleID)) // Order by RuleID within category
                {
                    if (!ruleData.Rule.IsActive) continue;

                    if (ruleData.Rule.SkipRepeatCust && isRepeatCustomer)
                    {
                        _logger.LogInformation($"Skipping rule {ruleData.Rule.RuleID} ({ruleData.Rule.RuleName}) because application {applicationID} is for a repeat customer.");
                        continue;
                    }

                    RuleEngineResult ruleResult = await EvaluateSingleRule(application, ruleData.Rule);

                    if (ruleResult.Outcome != "Continue")
                    {
                        if (ruleResult.Outcome == "Decline" && !string.IsNullOrEmpty(previousDeclineReason) && IsSameDeclineReason(previousDeclineReason, ruleResult.Reason))
                        {
                            _logger.LogInformation($"Bypassing decline rule {ruleData.Rule.RuleID} ({ruleData.Rule.RuleName}) for application {applicationID} because it matches previous decline reason: '{previousDeclineReason}'");
                            
                            await _applicationsService.CreateProgressLogEntryAsync(new ApplicationProgressLogDto
                            {
                                ApplicationID = applicationID,
                                StepName = $"{CheckName} Bypass",
                                StartDate = DateTime.Now,
                                Status = "Inprogress",
                                Notes = $"Bypassed decline rule '{ruleData.Rule.RuleName}' due to matching previous decline: '{previousDeclineReason}'"
                            });
                            continue;
                        }

                        finalResult = ruleResult; // Store the first termination result
                        break; // Exit the inner rule loop
                    }
                }
                if (finalResult.Outcome != "Continue")
                {
                    break; // Exit the outer category loop (the process stops)
                }
            }
            if (finalResult.Outcome == "Continue")
            {
                finalResult.Outcome = "Inprogress";
                // Exit the outer category loop (the process stops)
            }

            // 4. Handle final outcome (Logging and Status Update)
            string logStatus = finalResult.Outcome;
            string apprDeclStatus = finalResult.Outcome == "Decline" ? "D" :
                                    finalResult.Outcome == "Refer" ? "R" :
                                    ""; // Empty string for cleared/continuing

            // Update ApplicationDetails.Appr_Decl and log the result
            // NOTE: IApplicationsInterface needs a dedicated method for this status update.
            if (apprDeclStatus == "D")
            {


                await _applicationsService.UpdateApplicationStatusAndReasonAsync(
                    (int)applicationID,
                    apprDeclStatus,
                    finalResult.Reason);
            }

            await _applicationsService.CreateProgressLogEntryAsync(new ApplicationProgressLogDto
            {
                ApplicationID = applicationID,
                StepName = CheckName,
                Status = logStatus,
                Notes = $" {finalResult.Reason}"
            });

            return finalResult;
        }

        /// <summary>
        /// Core logic to evaluate one rule against the application data.
        /// </summary>
        private async Task<RuleEngineResult> EvaluateSingleRule(AdditionalInfoFormDto application, RuleDto rule)
        {
            var result = new RuleEngineResult { Outcome = "Continue" };
            bool conditionMet = false;

            // This is the crucial part that must be updated for every new unique rule key
            switch (rule.RuleKey)
            {
                case "SCORE_-2_-_-6":
                    // Get the score asynchronously
                    int checkScore = await GetApplicationScore(application.ApplicationID.ToString());

                    // REQUIREMENT: 
                    // -1 (Thin File) is treated as safe/0 -> conditionMet remains false.
                    // Positive scores -> conditionMet remains false.
                    // Only -2 to -6 trigger a Decline.
                    if (checkScore <= -2 && checkScore >= -6)
                    {
                        conditionMet = true;

                        // Override the generic rule description with the specific reason from the scorecard
                        switch (checkScore)
                        {
                            case -2: rule.FailureReason = "Deceased"; break;
                            case -3: rule.FailureReason = "Sequestrated"; break;
                            case -4: rule.FailureReason = "Under/Requested Debt Review"; break;
                            case -5: rule.FailureReason = "Bureau Dispute"; break;
                            case -6: rule.FailureReason = "Fraud"; break;
                            default: rule.FailureReason = "Negative Score Decline"; break;
                        }
                    }
                    break;
                case "REPEAT_CUSTOMER_B":
                   if(await GetOldDealsClientDataGoodBad(application.ApplicationID.ToString(), "B"))
                    {
                        conditionMet = true;
                        rule.FailureReason = "Previous account history.";
                    }
                    break;
                case "MIN_NETT_SALARY_CHECK_SASSA":
                    if (Convert.ToDecimal(application.Nettsalary) < Convert.ToDecimal(rule.ComparisonValue) && application.Permanent_contract.Contains("SASSA"))
                    {
                        conditionMet = true;
                    }
                    break;
                case "Repeat Customer W":
                    if (await GetOldDealsClientDataGoodBad(application.ApplicationID.ToString(), "W"))
                    {
                        conditionMet = true;
                        rule.FailureReason = "Previous account history.";
                    }
                    break;
                case "Repeat Customer L":
                    if (await GetOldDealsClientDataGoodBad(application.ApplicationID.ToString(), "L"))
                    {
                        conditionMet = true;
                        rule.FailureReason = "Previous account history.";
                    }
                    break;
                case "Repeat Customer Z":
                    if (await GetOldDealsClientDataGoodBad(application.ApplicationID.ToString(), "Z"))
                    {
                        conditionMet = true;
                        rule.FailureReason = "Previous account history.";
                    }
                    break;

                case "EMPLOYMENT_PERIOD_MIN":
                    // Rule: Period of employment < [Value] months then decline
                    int minMonths = int.TryParse(rule.ComparisonValue, out int m) ? m : 6;
                    if (Convert.ToInt16(application.Months_employed) < minMonths)
                    {
                        conditionMet = true;
                    }
                    break;
                case "PERIOD_OF_EMPLOYMENT":
                     // Rule: Period of employment < [Value] months then decline
                    int minMonths1 = int.TryParse(rule.ComparisonValue, out int m1) ? m1 : 6;
                    if (Convert.ToInt16(application.Months_employed) < minMonths1)
                    {
                        conditionMet = true;
                    }
                    break;
                case "NET_SALARY_MIN":
                    // Rule: If Nett Salary < [Value] then decline
                    decimal minSalary = decimal.TryParse(rule.ComparisonValue, out decimal s) ? s : 3500;
                    if (Convert.ToDecimal(application.Nettsalary) < minSalary)
                    {
                        conditionMet = true;
                    }
                    break;
                case "CREDIT_SCORE_MIN":
                    decimal minScore = decimal.TryParse(rule.ComparisonValue, out decimal sc) ? sc : 580;
                    var score = GetApplicationScore(application.ApplicationID.ToString()).Result;
                    if (Convert.ToDecimal(score) < minScore)
                    {
                        if(score < 7)
                        {

                        }
                        else
                        {
                            conditionMet = true;
                        }
                    }
                    break;
                
                case "DEALER_SCORE_MIN":
                    Dealer dealer = GetDealerMinScore(application.ApplicationID.ToString()).Result;
                    if (dealer != null)
                    {
                        int minDealerScore = dealer.MinDealerScore;
                        int appScore = GetApplicationScore(application.ApplicationID.ToString()).Result;
                        if (appScore < minDealerScore)
                        {
                            if (appScore < 7)
                            {

                            }
                            else
                            {
                                conditionMet = true;
                            }
                            //conditionMet = true;
                        }
                        
                    }
                    break;
                case "SURPLUS_LESS_THAN_800":

                    var applicationDetails = await _applicationsService.GetApplicationDetailsAsync(application.ApplicationID);
                    
                    if (applicationDetails != null)
                    {
                        
                        if(applicationDetails.PreApproveSurplus < 800)
                        {
                            conditionMet = true;
                        }

                    }
                    break;
                case "REPEAT_APPLICATION__WITH_IN_3_MONTHS_AND_DECLINED":
                    var previousApplications = await _applicationsService.GetPreviusApplicationDetailsAsync(application.Id_number);
                    if (previousApplications != null)
                    {
                        var threeMonthsAgo = DateTime.Now.AddMonths(-3);
                        foreach (var prevApp in previousApplications)
                        {
                            if (prevApp.DateApplyed >= threeMonthsAgo && prevApp.Appr_Decl == "D")
                            {
                                conditionMet = true;
                                DateTime datedec = Convert.ToDateTime(prevApp.DateApplyed);
                                DateTime nextEligibleDate = datedec.AddMonths(3);
                                rule.FailureReason = "Reapply after " + nextEligibleDate.ToString("yyyy-MM-dd") + " (recent decline)"; ;
                                break;
                            }
                        }
                    }
                    break;
                case "PAYMENT_HISTORY_9_OR_QUESTION_OVERDUE":
                    // Rule: 3 or more accounts with 2nd digit '9' or '?' -> Decline
                    bool tooManyOverDueAccounts = await CheckHighRiskArrearsAsync(application.ApplicationID);

                    if (tooManyOverDueAccounts)
                    {
                        conditionMet = true;
                        // Optional: Update reason to be specific
                        //rule.FailureReason = "Declined: 3+ accounts with adverse history (9 or ?)";
                    }
                    break;
                case "PAYMENT_HISTORY_9_OR_QUESTION_OVERDUEFIRSTCHAR":
                    // Rule: 3 or more accounts with 2nd digit '9' or '?' -> Decline
                    bool TwoOverDueAccounts = await CheckHighRiskArrearsFirstCharAsync(application.ApplicationID);

                    if (TwoOverDueAccounts)
                    {
                        conditionMet = true;
                        // Optional: Update reason to be specific
                        //rule.FailureReason = "Declined: 3+ accounts with adverse history (9 or ?)";
                    }
                    break;
                case "PAYMENT_PROFILE_4":
                    bool hasBadPaymentHistory = await CheckPaymentProfileHighArrearsAsync(application.ApplicationID);
                   // hasBadPaymentHistory = await CheckHighRiskArrearsAsync(application.ApplicationID);
                    if (hasBadPaymentHistory)
                    {
                        conditionMet = true;
                        // You can customize the reason here if the DB rule description is too generic
                        //rule.FailureReason = "Declined due to Payment History Arrears (Status 4)";
                    }
                    break;

                case "PAYMENT_PROFILE_9_OR_?":
                    // Rule: 3 or more accounts with 2nd digit '9' or '?' -> Decline
                    bool tooManyRiskyAccounts = await CheckHighRiskHistoryCountAsync(application.ApplicationID);

                    if (tooManyRiskyAccounts)
                    {
                        conditionMet = true;
                        // Optional: Update reason to be specific
                        //rule.FailureReason = "Declined: 3+ accounts with adverse history (9 or ?)";
                    }
                    break;

                case "DMC_ACCOUNT_CHECK":
                    // Rule: Only 1 account (Open/Closed), it is DMC, and 2nd digit of history is '?' or 4-9
                    if (await CheckDMCAndAdverseHistoryAsync((int)application.ApplicationID))
                    {
                        conditionMet = true;
                        rule.FailureReason = "Declined: Single DMC Account with Adverse History (Ref:601319)";
                    }
                    break;
                case "HANDED_OVER":
                    if (await CheckHandedOverAccountsAsync(application.ApplicationID))
                    {
                        conditionMet = true;
                        //rule.FailureReason = "Declined: Handed Over account with high-risk institution.";
                    }
                    break;
                case "OPEN_ADVERSE_ACCOUNTS_GREATER_THAN_2":
                    int maxAllowed = int.TryParse(rule.ComparisonValue, out int limit) ? limit : 2;
                    if (await CheckOpenAdverseAccountsCountAsync(application.ApplicationID, maxAllowed))
                    {
                        conditionMet = true;
                    }
                    break;
                case "BANK_OVERDUE_5000":
                    // Rule: 1+ Bank account with Overdue >= R5000
                    if (await CheckBankHighOverdueAsync(application.ApplicationID))
                    {
                        conditionMet = true;
                        rule.FailureReason = "High overdue balance on bank account.";
                    }
                    break;

                case "CREDIT_REPORT_WARNINGS":
                    // Rule: Warnings containing specific high-risk keywords
                    if (await CheckCreditReportWarningsAsync(application.ApplicationID))
                    {
                        conditionMet = true;
                        rule.FailureReason = "Adverse markers found on credit report warnings.";
                    }
                    break;

                case "SELF_EMPLOYED_ASSET_CHECK":
                    // Rule: If Self Employed, must have a Home Loan or Vehicle Finance
                    if (application.Permanent_contract.Contains("Self-employed", StringComparison.OrdinalIgnoreCase))
                    {
                        bool hasAssetFinance = await CheckSelfEmployedAssetsAsync(application.ApplicationID);
                        if (!hasAssetFinance)
                        {
                            conditionMet = true;
                            rule.FailureReason = "Self-employed applicants require existing home or vehicle finance.";
                        }
                    }
                    break;
                case "HIGH_ARREARS_20K_EXCL_CELL":
                    // Rule: Open or closed account with Overdue >= R20,000 (excluding cell accounts)
                    if (await CheckHighArrearsExcludingCellAsync(application.ApplicationID))
                    {
                        conditionMet = true;
                        rule.FailureReason = "High overdue balance (R20k+) found on non-cellular account.";
                    }
                    break;

                case "AGE_OVER_80":
                    int maxAge = int.TryParse(rule.ComparisonValue, out int a) ? a : 80;
                    if (application.Date_of_birth.HasValue)
                    {
                        var today = DateTime.Today;
                        var age = today.Year - application.Date_of_birth.Value.Year;
                        //if (application.Date_of_birth.Value.Date > today.AddYears(-age)) age--;

                        if (age >= maxAge)
                        {
                            conditionMet = true;
                        }
                    }
                    else if (!string.IsNullOrEmpty(application.Id_number) && application.Id_number.Length >= 6)
                    {
                        try
                        {
                            string dobPart = application.Id_number.Substring(0, 6);
                            int year = int.Parse(dobPart.Substring(0, 2));
                            int month = int.Parse(dobPart.Substring(2, 2));
                            int day = int.Parse(dobPart.Substring(4, 2));

                            int currentYearLastTwo = DateTime.Today.Year % 100;
                            int fullYear = (year <= currentYearLastTwo) ? 2000 + year : 1900 + year;
                            DateTime dob = new DateTime(fullYear, month, day);

                            var today = DateTime.Today;
                            var age = today.Year - dob.Year;
                           // if (dob.Date > today.AddYears(-age)) age--;

                            if (age >= maxAge)
                            {
                                conditionMet = true;
                            }
                        }
                        catch
                        {
                            // Ignore extraction errors and continue
                        }
                    }
                    break;

                default:
                    // If a RuleKey is defined in the database but not handled here, it acts as a pass-through.
                    _logger.LogWarning($"RuleKey '{rule.RuleKey}' executed but has no specific processing logic defined.");
                    return result;
            }

            if (conditionMet)
            {
                result.Passed = false;
                result.Outcome = rule.FailureAction;
                result.Reason = rule.FailureReason;
                result.TriggeredRule = rule;
            }

            return result;
        }

        private async Task<bool> CheckDMCAndAdverseHistoryAsync(int applicationId)
        {
            var accounts = new List<(string Provider, string History)>();

            // We pull ALL accounts for this application to verify if there is ONLY 1 in total
            string sql = @"
        SELECT CPA_Accounts.SUBSCRIBER_NAME, CPA_Accounts.PAYMENT_HISTORY
        FROM CreditReport 
        INNER JOIN CPA_Accounts ON CreditReport.CC_ENQUIRY_ID = CPA_Accounts.CC_ENQUIRY_ID
        WHERE CreditReport.ApplicationID = @ApplicationID
        UNION ALL
        SELECT SUBSCRIBER_NAME, PAYMENT_HISTORY FROM NLR_Accounts
        INNER JOIN CreditReport ON NLR_Accounts.CC_ENQUIRY_ID = CreditReport.CC_ENQUIRY_ID
        WHERE CreditReport.ApplicationID = @ApplicationID";

            using (var connection = new SqlConnection(_db.ConnectionString()))
            using (var command = new SqlCommand(sql, connection))
            {
                command.Parameters.AddWithValue("@ApplicationID", applicationId);
                await connection.OpenAsync();

                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        accounts.Add((
                            reader["SUBSCRIBER_NAME"]?.ToString() ?? "",
                            reader["PAYMENT_HISTORY"]?.ToString() ?? ""
                        ));
                    }
                }
            }

            // CONSTRAINT 1: "Only 1 account (open or closed)"
            if (accounts.Count == 1)
            {
                var account = accounts.First();
                if (account.Provider.Contains("DMC", StringComparison.OrdinalIgnoreCase))
                {
                    if (!string.IsNullOrEmpty(account.History) && account.History.Length >= 2)
                    {
                        char secondChar = account.History[1]; // Index 1 is the 2nd digit

                        // Check for '?'
                        if (secondChar == '?')
                        {
                            return true; // DECLINE
                        }

                        // Check for range '1' to '9'
                        if (secondChar >= '1' && secondChar <= '9')
                        {
                            return true; // DECLINE
                        }
                    }
                }
            }


            return false; // Default Pass
        }

        private async Task<bool> CheckHighArrearsExcludingCellAsync(decimal applicationId)
        {
            // Keywords used to identify and exclude cellphone/telecom accounts
            var cellKeywords = new List<string> { "Cell", "Vodacom", "MTN", "Telcom" };

            string sql = @"
        SELECT      CPA_Accounts.OVERDUE_AMOUNT,   CPA_Accounts.SUBSCRIBER_NAME as DataProvider
                    FROM            CPA_Accounts INNER JOIN
                         CreditReport ON CPA_Accounts.CC_ENQUIRY_ID = CreditReport.CC_ENQUIRY_ID
        WHERE CreditReport.ApplicationID = @ApplicationID
        UNION ALL
        SELECT OVERDUE_AMOUNT, SUBSCRIBER_NAME as DataProvider
        FROM NLR_Accounts
        INNER JOIN CreditReport ON NLR_Accounts.CC_ENQUIRY_ID = CreditReport.CC_ENQUIRY_ID
        WHERE CreditReport.ApplicationID = @ApplicationID";

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@ApplicationID", applicationId);
                    await connection.OpenAsync();

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            decimal overdue = reader["OVERDUE_AMOUNT"] != DBNull.Value ? Convert.ToDecimal(reader["OVERDUE_AMOUNT"]) : 0;
                            string provider = reader["DataProvider"]?.ToString() ?? "";

                            // Condition 1: Is the overdue amount R20,000 or more?
                            if (overdue >= 20000)
                            {
                                // Condition 2: Is this NOT a cellphone account? 
                                // We check if the provider name DOES NOT contain any cell keywords.
                                bool isCellAccount = cellKeywords.Any(kw => provider.Contains(kw, StringComparison.OrdinalIgnoreCase));

                                if (!isCellAccount)
                                {
                                    return true; // DECLINE triggered
                                }
                            }
                        }
                    }
                }
            }
            return false; // Default: Pass
        }
        private async Task<bool> CheckSelfEmployedAssetsAsync(decimal applicationId)
        {
            // 1. Keep keywords lowercase for easier, safer comparison
            var assetKeywords = new List<string> { "vehicle", "bond", "home" };

            // Query to pull account providers for the specific application
            string sql = @"
        SELECT CPA_Accounts.ACCOUNT_TYPE_DESC AS DataProvider
        FROM CPA_Accounts 
        INNER JOIN CreditReport ON CPA_Accounts.CC_ENQUIRY_ID = CreditReport.CC_ENQUIRY_ID
        WHERE CreditReport.ApplicationID = @ApplicationID

        UNION ALL

        SELECT NLR_Accounts.ACCOUNT_TYPE_DESC AS DataProvider
        FROM NLR_Accounts 
        INNER JOIN CreditReport ON NLR_Accounts.CC_ENQUIRY_ID = CreditReport.CC_ENQUIRY_ID 
        WHERE CreditReport.ApplicationID = @ApplicationID";

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@ApplicationID", applicationId);
                    await connection.OpenAsync();

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            string provider = reader["DataProvider"]?.ToString() ?? "";

                            // 2. Perform a robust, case-insensitive check
                            if (assetKeywords.Any(kw => provider.Contains(kw, StringComparison.OrdinalIgnoreCase)))
                            {
                                return true; // Found an asset (Pass)
                            }
                        }
                    }
                }
            }

            // If we looped through all accounts and found no matches
            return false;
        }

        private async Task<bool> CheckBankHighOverdueAsync(decimal applicationId)
        {
            var banks = new List<string> { "FNB", "ABSA", "STANDARD", "CAPITEC", "TYME", "DISCOVERY", "NEDBANK", "African Bank", "Investec", "STD", "WesBank", "CapFin", "FinBond" };

            string sql = @"
        SELECT OVERDUE_AMOUNT, SUBSCRIBER_NAME as DataProvider
        FROM CPA_Accounts
        INNER JOIN CreditReport ON CPA_Accounts.CC_ENQUIRY_ID = CreditReport.CC_ENQUIRY_ID
        WHERE CreditReport.ApplicationID = @ApplicationID
        UNION ALL
        SELECT OVERDUE_AMOUNT, SUBSCRIBER_NAME as DataProvider
        FROM NLR_Accounts
        INNER JOIN CreditReport ON NLR_Accounts.CC_ENQUIRY_ID = CreditReport.CC_ENQUIRY_ID
        WHERE CreditReport.ApplicationID = @ApplicationID";

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@ApplicationID", applicationId);
                    await connection.OpenAsync();

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            decimal overdue = reader["OVERDUE_AMOUNT"] != DBNull.Value ? Convert.ToDecimal(reader["OVERDUE_AMOUNT"]) : 0;
                            string provider = reader["DataProvider"]?.ToString() ?? "";

                            // Check if provider is a bank AND overdue is >= 5000
                            if (overdue >= 5000)
                            {
                                if (banks.Any(bank => provider.Contains(bank, StringComparison.OrdinalIgnoreCase)))
                                {
                                    return true; // Decline triggered
                                }
                            }
                        }
                    }
                }
            }
            return false;
        }

        private async Task<bool> CheckCreditReportWarningsAsync(decimal applicationId)
        {
            var highRiskKeywords = new List<string> { "Debt", "Legal", "Administration", "Dispute", "Bureau", "FRAUD", "JUDGEMENTS" };

            string sql = @"
        SELECT Warnings.REASON_DESC
        FROM CreditReport 
        INNER JOIN Warnings ON CreditReport.CC_ENQUIRY_ID = Warnings.CC_ENQUIRY_ID
        WHERE (CreditReport.ApplicationID = @ApplicationID)";

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@ApplicationID", applicationId);
                    await connection.OpenAsync();

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            string reason = reader["REASON_DESC"]?.ToString() ?? "";

                            // Check if the reason description contains any of the forbidden keywords
                            if (highRiskKeywords.Any(kw => reason.Contains(kw, StringComparison.OrdinalIgnoreCase)))
                            {
                                return true; // Decline triggered
                            }
                        }
                    }
                }
            }
            return false;
        }

        private async Task<bool> CheckPaymentProfileHighArrearsAsync(int applicationId)
        {
            string sql = @"
        SELECT CPA_Accounts.PAYMENT_HISTORY
        FROM CreditReport 
        INNER JOIN CPA_Accounts ON CreditReport.CC_ENQUIRY_ID = CPA_Accounts.CC_ENQUIRY_ID
        WHERE CPA_Accounts.STATUS_CODE_DESC = 'OPEN/CURRENT' 
        AND CreditReport.ApplicationID = @ApplicationID
        UNION ALL
        SELECT PAYMENT_HISTORY FROM NLR_Accounts
        INNER JOIN CreditReport ON NLR_Accounts.CC_ENQUIRY_ID = CreditReport.CC_ENQUIRY_ID
        WHERE CreditReport.ApplicationID = @ApplicationID";

            var paymentHistories = new List<string>();

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@ApplicationID", applicationId);
                    await connection.OpenAsync();

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            paymentHistories.Add(reader["PAYMENT_HISTORY"]?.ToString());
                        }
                    }
                }
            }

            // Logic change: Only process if there is EXACTLY one account
            if (paymentHistories.Count == 1)
            {
                string history = paymentHistories[0];

                if (!string.IsNullOrEmpty(history))
                {
                    char firstChar = history[0];

                    // If the first character is between '4' and '9', return true (Decline)
                    if (firstChar >= '4' && firstChar <= '9')
                    {
                        return true;
                    }
                }
            }

            // Returns false if there are 0 accounts, 2+ accounts, 
            // or if the single account doesn't meet the arrears criteria.
            return false;
        }


        private async Task<bool> CheckHighRiskArrearsAsyncOLD(int applicationId)
        {
            int riskyAccountsCount = 0;
            decimal riskyArrearsSum = 0;

            // Union CPA and NLR tables to get a unified view of payment history and overdue amounts
            string sql = @"
        SELECT PAYMENT_HISTORY, OVERDUE_AMOUNT FROM CPA_Accounts
        INNER JOIN CreditReport ON CPA_Accounts.CC_ENQUIRY_ID = CreditReport.CC_ENQUIRY_ID
        WHERE CreditReport.ApplicationID = @ApplicationID
        UNION ALL
        SELECT PAYMENT_HISTORY, OVERDUE_AMOUNT FROM NLR_Accounts
        INNER JOIN CreditReport ON NLR_Accounts.CC_ENQUIRY_ID = CreditReport.CC_ENQUIRY_ID
        WHERE CreditReport.ApplicationID = @ApplicationID";

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@ApplicationID", applicationId);
                    await connection.OpenAsync();

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            string history = reader["PAYMENT_HISTORY"]?.ToString();
                            decimal overdue = reader["OVERDUE_AMOUNT"] != DBNull.Value ? Convert.ToDecimal(reader["OVERDUE_AMOUNT"]) : 0;

                            if (!string.IsNullOrEmpty(history) && history.Length >= 1)
                            {
                                char firstChar = history[0];
                                // First digit > 2 or '?' indicates significant arrears
                                if ((firstChar >= '2' && firstChar <= '9') || firstChar == '?')
                                {
                                    riskyAccountsCount++;
                                    riskyArrearsSum += overdue;
                                }
                            }
                        }
                    }
                }
            }
            return riskyAccountsCount >= 2 && riskyArrearsSum > 2000;
        }

        /// <summary>
        /// Checks for high-risk payment history based on account count (Ref: 601804).
        /// Logic:
        /// - If Total Accounts = 3 -> Decline if 2+ have 2nd digit '9' or '?'
        /// - If Total Accounts = 4 -> Decline if 3+ have 2nd digit '9' or '?'
        /// - If Total Accounts > 4 -> Decline if more than 3 have 2nd digit '9' or '?' (Max 3 allowed)
        /// </summary>
        private async Task<bool> CheckHighRiskHistoryCountAsync(int applicationId)
        {
            int totalAccounts = 0;
            int riskyAccounts = 0;

            // SQL to get all accounts (Open or Closed)
            string sql = @"
        SELECT CPA_Accounts.PAYMENT_HISTORY
        FROM CreditReport 
        INNER JOIN CPA_Accounts ON CreditReport.CC_ENQUIRY_ID = CPA_Accounts.CC_ENQUIRY_ID
        WHERE CreditReport.ApplicationID = @ApplicationID
        UNION ALL
        SELECT PAYMENT_HISTORY FROM NLR_Accounts
        INNER JOIN CreditReport ON NLR_Accounts.CC_ENQUIRY_ID = CreditReport.CC_ENQUIRY_ID
        WHERE CreditReport.ApplicationID = @ApplicationID";

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@ApplicationID", applicationId);
                    await connection.OpenAsync();

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            string history = reader["PAYMENT_HISTORY"]?.ToString();

                            // Always increment total count for every valid row
                            totalAccounts++;

                            // Check for risky history
                            if (!string.IsNullOrEmpty(history) && history.Length >= 2)
                            {
                                char secondChar = history[1]; // 2nd digit from left
                                if (secondChar >= '4' && secondChar <= '9')
                                {
                                    riskyAccounts++; // Decline condition met
                                }
                                if (secondChar == '?')
                                {
                                    riskyAccounts++;
                                }
                                if (secondChar == '2')
                                {
                                    riskyAccounts++;
                                }
                            }
                        }
                    }
                }
            }

            // --- LOGIC BLOCK ---

            if (totalAccounts == 3)
            {
                // 2 out of 3 accounts -> DECLINE
                if (riskyAccounts >= 2) return true;
            }
            else if (totalAccounts == 4)
            {
                // 3 out of 4 accounts -> DECLINE
                if (riskyAccounts >= 3) return true;
            }
            else if (totalAccounts > 4)
            {
                // More than 4 accounts: "Not more than 3 is allowed"
                // This means 0, 1, 2, 3 are OK. 4 or more is a DECLINE.
                if (riskyAccounts >= 3) return true;
            }

            // Default: If total accounts are 0, 1, or 2, or criteria not met -> Pass
            return false;
        }

        private async Task<bool> CheckHighRiskArrearsAsync(int applicationId)
        {
            int totalAccounts = 0;
            int riskyAccounts = 0;
            decimal totalArrearsAmount = 0;

            // 1. Updated SQL to include Arrears column
            // Replace 'TOTAL_ARREARS' with your actual column name (e.g., CURRENT_BALANCE or ARREARS_AMOUNT)
            string sql = @"
        SELECT PAYMENT_HISTORY, OVERDUE_AMOUNT FROM CPA_Accounts
        INNER JOIN CreditReport ON CPA_Accounts.CC_ENQUIRY_ID = CreditReport.CC_ENQUIRY_ID
        WHERE CreditReport.ApplicationID = @ApplicationID
        UNION ALL
        SELECT PAYMENT_HISTORY, OVERDUE_AMOUNT FROM NLR_Accounts
        INNER JOIN CreditReport ON NLR_Accounts.CC_ENQUIRY_ID = CreditReport.CC_ENQUIRY_ID
        WHERE CreditReport.ApplicationID = @ApplicationID";

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@ApplicationID", applicationId);
                    await connection.OpenAsync();

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            string history = reader["PAYMENT_HISTORY"]?.ToString();

                            // Parse Arrears Amount (handling potential nulls)
                            decimal arrears = reader["OVERDUE_AMOUNT"] != DBNull.Value
                                ? Convert.ToDecimal(reader["OVERDUE_AMOUNT"])
                                : 0;

                            totalAccounts++;
                            totalArrearsAmount += arrears;

                            // 2. Look at the FIRST digit (index 0) instead of the second
                            if (!string.IsNullOrEmpty(history) && history.Length >= 1)
                            {
                                char firstChar = history[1];

                                if (firstChar == '?')
                                {
                                    riskyAccounts++;
                                }
                                if (firstChar >= '4')
                                {
                                    riskyAccounts++;
                                }
                            }
                        }
                    }
                }
            }

            // --- LOGIC BLOCK ---

            // Condition A: Total Arrears > 2000 -> DECLINE
           // if (riskyAccounts >= 3 && totalArrearsAmount > 2000)

           // if ( totalArrearsAmount > 2000)
                if (riskyAccounts >= 3 )
                {
                return true;
            }


            return false;
        }

        private async Task<bool> CheckHighRiskArrearsFirstCharAsync(int applicationId)
        {
            int totalAccounts = 0;
            int riskyAccounts = 0;
            decimal totalArrearsAmount = 0;

            // 1. Updated SQL to include Arrears column
            // Replace 'TOTAL_ARREARS' with your actual column name (e.g., CURRENT_BALANCE or ARREARS_AMOUNT)
            string sql = @"
        SELECT PAYMENT_HISTORY, OVERDUE_AMOUNT FROM CPA_Accounts
        INNER JOIN CreditReport ON CPA_Accounts.CC_ENQUIRY_ID = CreditReport.CC_ENQUIRY_ID
        WHERE CreditReport.ApplicationID = @ApplicationID
        UNION ALL
        SELECT PAYMENT_HISTORY, OVERDUE_AMOUNT FROM NLR_Accounts
        INNER JOIN CreditReport ON NLR_Accounts.CC_ENQUIRY_ID = CreditReport.CC_ENQUIRY_ID
        WHERE CreditReport.ApplicationID = @ApplicationID";

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@ApplicationID", applicationId);
                    await connection.OpenAsync();

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            string history = reader["PAYMENT_HISTORY"]?.ToString();

                            // Parse Arrears Amount (handling potential nulls)
                            decimal arrears = reader["OVERDUE_AMOUNT"] != DBNull.Value
                                ? Convert.ToDecimal(reader["OVERDUE_AMOUNT"])
                                : 0;

                            totalAccounts++;
                            totalArrearsAmount += arrears;

                            // 2. Look at the FIRST digit (index 0) instead of the second
                            if (!string.IsNullOrEmpty(history) && history.Length >= 1)
                            {
                                char firstChar = history[0];

                                if (firstChar == '?')
                                {
                                    riskyAccounts++;
                                }
                                if (firstChar >= '2')
                                {
                                    riskyAccounts++;
                                }
                            }
                        }
                    }
                }
            }

            // --- LOGIC BLOCK ---

            // Condition A: Total Arrears > 2000 -> DECLINE
            if (riskyAccounts >= 2 && totalArrearsAmount > 2000)
            {
                return true;
            }
            if (riskyAccounts >= 3)
            {
                return true;
            }

            return false;
        }

        private async Task<bool> CheckHandedOverAccountsAsync(decimal applicationId)
        {
            string sql = @"
                SELECT CreditReport.ApplicationID, AdverseAccounts.ADVERSE_CODE_DESC, AdverseAccounts.SUBSCRIBER_NAME
                FROM AdverseAccounts INNER JOIN
                CreditReport ON AdverseAccounts.CC_ENQUIRY_ID = CreditReport.CC_ENQUIRY_ID
                WHERE (CreditReport.ApplicationID = @ApplicationID)";

            var banks = new List<string> { "FNB", "ABSA", "STANDARD", "CAPITEC", "TYME", "DISCOVERY", "NEDBANK", "African Bank", "Investec", "STD", "WesBank", "CapFin", "FinBond" };

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@ApplicationID", applicationId);
                    await connection.OpenAsync();

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            string adverseCode = reader["ADVERSE_CODE_DESC"]?.ToString() ?? "";
                            string subscriberName = reader["SUBSCRIBER_NAME"]?.ToString() ?? "";

                            //if (adverseCode.Contains("Handed Over", StringComparison.OrdinalIgnoreCase))
                            //{
                                if (banks.Any(bank => subscriberName.Contains(bank, StringComparison.OrdinalIgnoreCase)))
                                {
                                    return true; // Decline
                                }
                           // }
                        }
                    }
                }
            }
            return false;
        }

        private async Task<bool> CheckOpenAdverseAccountsCountAsync(decimal applicationId, int maxAllowed)
        {
            string sql = @"
                SELECT COUNT(*)
                FROM AdverseAccounts INNER JOIN
                CreditReport ON AdverseAccounts.CC_ENQUIRY_ID = CreditReport.CC_ENQUIRY_ID
                WHERE CreditReport.ApplicationID = @ApplicationID
                AND (UPPER(AdverseAccounts.ADVERSE_CODE_DESC) LIKE '%HANDED OVER%' OR UPPER(AdverseAccounts.ADVERSE_CODE_DESC) LIKE '%WRITTEN OFF%' OR UPPER(AdverseAccounts.ADVERSE_CODE_DESC) LIKE '%CREDIT FACILITY REVOKED%')
                AND AdverseAccounts.CURRENT_BAL > 0";

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@ApplicationID", applicationId);
                    await connection.OpenAsync();
                    
                    int count = Convert.ToInt32(await command.ExecuteScalarAsync());
                    return count > maxAllowed;
                }
            }
        }

        private async Task UpdateMaxAmount(string ApplicationID, string Amount)
        {
            //clsDatabase _db = new clsDatabase();
            using (var connection = new SqlConnection(_db.ConnectionString()))
            {

                connection.Open();
                string updateSql = @"UPDATE       ApplicationData
SET                MAXLoanAmount = @Amount
WHERE        (ApplicationID = @ApplicationID)";
                using (var command = new SqlCommand(updateSql, connection))
                {
                    command.Parameters.AddWithValue("@ApplicationID", ApplicationID);
                    command.Parameters.AddWithValue("@Amount", Amount);
                    command.ExecuteNonQuery();
                }
            }
        }


        private async Task<Dealer> GetDealerMinScore(string ApplicationID)
        {
            //clsDatabase _db = new clsDatabase();
            string sql = @"SELECT        ApplicationData.ApplicationID, ApplicationData.Dealer_code, Dealers.DealerName, Dealers.Dlr_Type_HFO, Dealers.Min_Score
FROM            ApplicationData INNER JOIN
                         Dealers ON ApplicationData.Dealer_code = Dealers.DealerCode
WHERE        (ApplicationData.ApplicationID = @ApplicationID)";
            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@ApplicationID", ApplicationID);
                    await connection.OpenAsync();

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            Dealer _dealer = new Dealer();
                            _dealer.DealerCode = reader["Dealer_code"].ToString();
                            _dealer.DealerName = reader["DealerName"].ToString();
                            _dealer.DealerType = reader["Dlr_Type_HFO"].ToString();
                            _dealer.MinDealerScore = Convert.ToInt32(reader["Min_Score"]);
                           
                            return _dealer;
                        }
                    }
                }
            }
            return null;
           
        }

        private async Task<bool> GetOldDealsClientDataGoodBad(string ApplicationID, string Indicator)
        {
            // Select only the column we need to check
            string sql = @"SELECT        TOP (1) data.Acc, data.Name, ApplicationData.Id_number, data.ID_No, data.GoodBad
FROM            data INNER JOIN
                         ApplicationData ON data.ID_No = ApplicationData.Id_number
WHERE        (ApplicationData.ApplicationID = @ApplicationID)
ORDER BY data.Acc DESC";

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@ApplicationID", ApplicationID);
                    await connection.OpenAsync();

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        // 1. Check if a record was actually found
                        if (await reader.ReadAsync())
                        {
                            // 2. Get the value from the database
                            var value = reader["GoodBad"]?.ToString();
                            value = value?.Trim(); // Trim whitespace
                            // 3. Return true ONLY if the value is "B"
                            // (This check handles "B" or "b" safely)

                            return string.Equals(value, Indicator, StringComparison.OrdinalIgnoreCase);
                        }
                    }
                }
            }

            // Returns false if no record is found OR if GoodBad is not "B"
            return false;
        }

        private async Task<int> GetApplicationScore(string ApplicationID)
        {
            //clsDatabase _db = new clsDatabase();
            string sql = @"SELECT        PersonScoreResult.ResultType, PersonScoreResult.Score, PersonScoreReport.ApplicationID
FROM            PersonScoreReport INNER JOIN
                         PersonScoreResult ON PersonScoreReport.PersonScoreReportID = PersonScoreResult.PersonScoreReportID
WHERE        (PersonScoreReport.ApplicationID = @ApplicationID) AND (PersonScoreResult.ResultType = 'SRC')";
            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@ApplicationID", ApplicationID);
                    await connection.OpenAsync();

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                           int _dealer = Convert.ToInt32( reader["Score"]);
                            

                                return _dealer;
                        }
                    }
                }
            }
            return 0;

        }

        private async Task<string?> GetPreviousDeclineReasonAsync(int applicationId)
        {
            string sqlLog = @"
                SELECT TOP 1 Notes 
                FROM ApplicationProgressLog 
                WHERE ApplicationID = @ApplicationID 
                  AND (Status = 'Declined' OR Status = 'Decline' OR StepName = 'Application Declined')
                  AND StartDate < (
                      SELECT ISNULL(MAX(StartDate), '1900-01-01') 
                      FROM ApplicationProgressLog 
                      WHERE ApplicationID = @ApplicationID 
                        AND StepName = 'Application Reinstated'
                  )
                ORDER BY StartDate DESC";

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                string? logReason = await connection.QueryFirstOrDefaultAsync<string>(sqlLog, new { ApplicationID = applicationId });
                
                if (!string.IsNullOrEmpty(logReason))
                {
                    return logReason;
                }

                string sqlCurrent = "SELECT Appr_Decl, Reason FROM ApplicationData WHERE ApplicationID = @ApplicationID";
                var current = await connection.QueryFirstOrDefaultAsync(sqlCurrent, new { ApplicationID = applicationId });
                if (current != null && current.Appr_Decl == "D" && !string.IsNullOrEmpty(current.Reason))
                {
                    return current.Reason;
                }
            }
            return null;
        }

        private bool IsSameDeclineReason(string previousReason, string newReason)
        {
            if (string.IsNullOrEmpty(previousReason) || string.IsNullOrEmpty(newReason))
                return false;

            string cleanPrev = previousReason.Trim().ToLowerInvariant();
            string cleanNew = newReason.Trim().ToLowerInvariant();

            if (cleanPrev == cleanNew)
                return true;

            if (cleanPrev.Contains(cleanNew) || cleanNew.Contains(cleanPrev))
                return true;

            string Normalize(string s) => new string(s.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();
            return Normalize(cleanPrev) == Normalize(cleanNew);
        }
    }
}
