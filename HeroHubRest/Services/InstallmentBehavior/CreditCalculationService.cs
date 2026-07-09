using Dapper;
using DocumentFormat.OpenXml.Bibliography;
using DocumentFormat.OpenXml.Drawing.Charts;
using HeroHubRest.Classes;
using HeroHubRest.Interfaces.InstallmentBehavior;
using System.Data.SqlClient;
using SharedModels.DTO;
using SharedModels.DTO.Dealers;
using SharedModels.DTO.InstallmentBehavior;
using System.Text.Json;
using System.Collections.Generic;
using System.Linq;

namespace HeroHubRest.Services.InstallmentBehavior
{
    public class CreditCalculationService : ICreditCalculationInterface
    {
        // Constants from the "Parameters" section of your Excel
        private const decimal ServiceFee = 69.00m;
        private decimal InitiationFee = 1050.00m;
        private decimal AnnualInterestRate = 0.21m; // 27.75%
        private const decimal MinIncome = 1900.00m;
        private const decimal MinFreeCash = 800.00m;
        private const decimal AbsoluteMaxLoan = 100000.00m;
        private readonly clsDatabase _db;

        private readonly IConfiguration _configuration;

        public CreditCalculationService(IConfiguration configuration, clsDatabase db)
        {
            _configuration = configuration;
            _db = db;
        }

        public async Task<ServiceResponse<CreditCheckResponse>> CalculateCreditLimitAsync(CreditCheckRequest request)
        {
            var response = new ServiceResponse<CreditCheckResponse>();
            var result = new CreditCheckResponse();

            // 1. Initial Qualification Check

            if (request.NetIncome < MinIncome)
            {
                result.IsQualified = false;
                result.QualificationMessage = $"Rule Check Failed: Net Salary too low";
                response.Data = result;
                response.Success = true;
                return response;
            }

            // 2. Calculate Active Values (Excel Logic)
            // Pre-Bank Safety Adjustment = 1% of Income
            decimal safetyAdjustment = request.NetIncome * 0.01m;
            decimal activeExpenses = request.LivingExpenses + safetyAdjustment;
            decimal freeCash = request.NetIncome - activeExpenses - request.ExistingDebtInstalments - request.Rent;

            result.CalculatedFreeCash = freeCash;

            if (freeCash < MinFreeCash)
            {
                result.IsQualified = false;
                result.QualificationMessage = "Rule Check Failed: Over Committed";
                response.Data = result;
                response.Success = true;
                return response;
            }

            decimal surplusRatio = request.NetIncome > 0 ? freeCash / request.NetIncome : 0;
            result.SurplusRatio = surplusRatio;

            try
            {
                using (var conn = new SqlConnection(_db.ConnectionString()))
                {
                    await conn.OpenAsync();

                    // 3. Database Lookups
                    var behaviourLimit = await conn.ExecuteScalarAsync<decimal?>(@"
                        SELECT TOP 1 BehaviourLimit FROM Lookup_BehaviourLimit 
                        WHERE SurplusRatio_LB <= @Ratio ORDER BY SurplusRatio_LB DESC", new { Ratio = surplusRatio }) ?? 0;

                    var resilienceLimit = await conn.ExecuteScalarAsync<decimal?>(@"
                        SELECT TOP 1 ResilienceLimit FROM Lookup_IncomeResilience 
                        WHERE Income_LB <= @Income ORDER BY Income_LB DESC", new { Income = request.NetIncome }) ?? 0;

                    var scoreMultiplier = await conn.ExecuteScalarAsync<decimal?>(@"
                        SELECT TOP 1 ScoreMultiplier FROM Lookup_ScoreMultiplier 
                        WHERE Score_LB <= @Score ORDER BY Score_LB DESC", new { Score = request.CreditScore }) ?? 0;

                    var buffer = await conn.ExecuteScalarAsync<decimal?>(@"
                        SELECT TOP 1 Buffer_Min FROM Lookup_PostLoanBuffer 
                        WHERE Income_LB <= @Income ORDER BY Income_LB DESC", new { Income = request.NetIncome }) ?? 0;

                    var salaryMultiple = await conn.ExecuteScalarAsync<int?>(@"
                        SELECT TOP 1 Multiple FROM Lookup_SalaryMultipleBands 
                        WHERE Income_LB <= @Income AND Income_UB >= @Income", new { Income = request.NetIncome }) ?? 0;

                    var riskCap = await conn.ExecuteScalarAsync<decimal?>(@"
                        SELECT TOP 1 MaxLoan_R FROM Lookup_RiskCap 
                        WHERE Score_LB <= @Score ORDER BY Score_LB DESC", new { Score = request.CreditScore }) ?? 0;

                    var repoRateResult = await conn.ExecuteScalarAsync<decimal?>(@"
                        SELECT TOP 1 [Rate] FROM [SMSWizard].[dbo].[ApplicationRepoRate] 
                        WHERE isActive = 1") ?? 0;

                    decimal repoRate = repoRateResult / 100;

                    // 4. Interest Rate Logic (Aligned to Excel 33.75% total base)
                    // If your DB repoRate is 6.75%, base should be 0.27 to reach 0.3375
                    decimal baseRate = (request.NetIncome <= 7500) ? 0.27m : 0.21m;
                    decimal finalAnnualRate = baseRate + repoRate;
                    decimal monthlyRate = finalAnnualRate / 12;

                    // 5. Final Commitment Logic
                    decimal restrictiveLimit = Math.Min(behaviourLimit, resilienceLimit);
                    decimal finalCommitmentFactor = restrictiveLimit * scoreMultiplier;

                    decimal maxAffordableInstalment = freeCash * finalCommitmentFactor;
                    decimal netSurplusInstalment = freeCash - buffer;

                    // Final Max Installment (Total)
                    decimal finalMaxTotal = Math.Min(maxAffordableInstalment, netSurplusInstalment);

                    if (finalMaxTotal <= ServiceFee)
                    {
                        result.IsQualified = false;
                        result.QualificationMessage = "Rule Check Failed: Affordability too low for fees.";
                    }
                    else
                    {
                        result.IsQualified = true;
                        result.QualificationMessage = "Qualified";
                        result.AnnualInterestRate = finalAnnualRate * 100;
                        result.MonthlyInterestRate = monthlyRate * 100;

                        result.MaxTotalInstallment = Math.Round(finalMaxTotal, 2);
                        decimal maxLoanInstalmentOnly = finalMaxTotal - ServiceFee;
                        result.MaxLoanInstallment = Math.Round(maxLoanInstalmentOnly, 2);

                        // --- 6. Financial Present Value Calculation (The Excel G42 Logic) ---
                        // Formula: PV = PMT * [(1 - (1 + r)^-n) / r]
                        double r = (double)monthlyRate;
                        double n = request.Term;
                        double pmt = (double)maxLoanInstalmentOnly;

                        double grossLoanAmount = pmt * (1 - Math.Pow(1 + r, -n)) / r;
                       // decimal affordabilityLoanAmount = (decimal)grossLoanAmount;
                        decimal affordabilityLoanAmount = (decimal)grossLoanAmount - InitiationFee;

                        // --- 7. Binding Cap Logic ---
                        decimal salaryCapAmount = request.NetIncome * salaryMultiple;

                        // Initialize with Affordability Amount
                        decimal finalCap = affordabilityLoanAmount;
                        string reason = "Affordability / PV Cap";

                        // Compare against other caps
                        if (salaryCapAmount < finalCap)
                        {
                            finalCap = salaryCapAmount;
                            reason = "Salary Multiple Cap";
                        }
                        if (riskCap < finalCap)
                        {
                            finalCap = riskCap;
                            reason = "Risk Cap (Score)";
                        }
                        if (AbsoluteMaxLoan < finalCap)
                        {
                            finalCap = AbsoluteMaxLoan;
                            reason = "Absolute Cap";
                        }
                         
                        // Employment Type Overrides

                        if (request.EmploymentType == "Self-employed" && finalCap > 50000)
                        {
                            finalCap = 50000;
                            reason = "Self-employed Cap";
                        }
                        if (request.EmploymentType == "SASSA" && finalCap > 6500)
                        {
                            finalCap = 6500;
                            reason = "SASSA Cap";
                        }

                        if (finalCap < 3000)
                        {
                            result.IsQualified = false;
                            result.QualificationMessage = "Offer Below Minimum Loan Threshold";
                            result.MaxLoanAmountCap = 0; // Reset cap since they are declined
                            result.CapReason = "Offer Below Minimum Loan Threshold";
                        }
                        else
                        {
                            result.MaxLoanAmountCap = Math.Round(finalCap, 2);
                            result.CapReason = reason;
                        }

                        //result.MaxLoanAmountCap = Math.Round(finalCap, 2);
                        //result.CapReason = reason;
                    }
                }
                try
                {
                    await LogCalculationAsync(request, result);
                }
                catch
                {

                }


                if (request.RequestType == "PreCheck")
                {
                    LoanAgreementAuditDto PreOffer = new LoanAgreementAuditDto();
                    PreOffer.ApplicationId = int.Parse(request.ApplicationID);
                    PreOffer.Amount = result.MaxLoanAmountCap;
                    PreOffer.Term = 0;
                    PreOffer.Installment = 0;
                    PreOffer.UpdateType = "PreOffer";
                    PreOffer.UserID = "System";

                    await PostLoanAgreementAuditAsync(PreOffer);
                    await UpdatePre(request.ApplicationID, result.MaxLoanAmountCap, result.AnnualInterestRate);
                }

                response.Data = result;
                response.Success = true;
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Calculation Error: {ex.Message}";
            }

            return response;
        }

        public async Task<ServiceResponse<bool>> PostLoanAgreementAuditAsync(LoanAgreementAuditDto auditDto)
        {
            var response = new ServiceResponse<bool>();

            const string checkSql = @"
                SELECT TOP 1 [Amount], [Term], [Installment], [UpdateType], [UserID], [ClientGuid]
                FROM [dbo].[LoanAgreementAudit]
                WHERE [ApplicationID] = @ApplicationId
                ORDER BY [UpdateDateTime] DESC, [AuditID] DESC";

            const string insertSql = @"
                INSERT INTO [dbo].[LoanAgreementAudit] 
                ([ApplicationID], [Amount], [Term], [Installment], [UpdateType], [UpdateDateTime], [UserID], [ClientGuid])
                VALUES 
                (@ApplicationId, @Amount, @Term, @Installment, @UpdateType, GETDATE(), @UserID, @ClientGuid)";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();

                    var lastRecord = await connection.QueryFirstOrDefaultAsync<LoanAgreementAuditDto>(checkSql, new { ApplicationId = auditDto.ApplicationId });

                    if (lastRecord != null)
                    {
                        bool isDuplicate =
                            lastRecord.Amount == auditDto.Amount &&
                            lastRecord.Term == auditDto.Term &&
                            lastRecord.Installment == auditDto.Installment &&
                            lastRecord.UpdateType == auditDto.UpdateType &&
                            lastRecord.UserID == auditDto.UserID &&
                            lastRecord.ClientGuid == auditDto.ClientGuid;

                        if (isDuplicate)
                        {
                            response.Success = true;
                            response.Data = true;
                            response.Message = "Duplicate audit log ignored.";
                            return response;
                        }
                    }

                    int rowsAffected = await connection.ExecuteAsync(insertSql, auditDto);
                    response.Success = rowsAffected > 0;
                    response.Data = response.Success;
                    response.Message = response.Success ? "Audit log created successfully." : "Failed to create audit log.";
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error creating audit log: {ex.Message}";
            }

            return response;
        }


        private async Task LogCalculationAsync(CreditCheckRequest request, CreditCheckResponse result)
        {
            if (request.CreditScore == 0)
                return;

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                const string sql = @"
                    INSERT INTO CreditCalculationLog (
                        ApplicationID, CalculationDateTime,
                        NetIncome, LivingExpenses, ExistingDebtInstalments, Rent, CreditScore, Term, RequestType, EmploymentType,
                        IsQualified, QualificationMessage, CalculatedFreeCash, SurplusRatio, MaxTotalInstallment, MaxLoanInstallment,
                        AnnualInterestRate, MonthlyInterestRate, MaxLoanAmountCap, CapReason
                    ) 
                    VALUES (
                        @ApplicationID, GETDATE(),
                        @NetIncome, @LivingExpenses, @ExistingDebtInstalments, @Rent, @CreditScore, @Term, @RequestType, @EmploymentType,
                        @IsQualified, @QualificationMessage, @CalculatedFreeCash, @SurplusRatio, @MaxTotalInstallment, @MaxLoanInstallment,
                        @AnnualInterestRate, @MonthlyInterestRate, @MaxLoanAmountCap, @CapReason
                    )";

                try
                {
                    await connection.ExecuteAsync(sql, new
                    {
                        request.ApplicationID,
                        request.NetIncome,
                        request.LivingExpenses,
                        request.ExistingDebtInstalments,
                        request.Rent,
                        request.CreditScore,
                        request.Term,
                        request.RequestType,
                        request.EmploymentType,
                        result.IsQualified,
                        result.QualificationMessage,
                        result.CalculatedFreeCash,
                        result.SurplusRatio,
                        result.MaxTotalInstallment,
                        result.MaxLoanInstallment,
                        result.AnnualInterestRate,
                        result.MonthlyInterestRate,
                        result.MaxLoanAmountCap,
                        result.CapReason
                    });
                }
                catch
                {
                    // Ignore or log error
                }
            }
        }

        public async Task<ServiceResponse<List<CreditCalculationLogDto>>> GetCreditCalculationLogsAsync()
        {
            var response = new ServiceResponse<List<CreditCalculationLogDto>>();
            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();
                    var logs = await connection.QueryAsync<CreditCalculationLogDto>(@"
                        SELECT 
                            LogID, ApplicationID, CalculationDateTime,
                            NetIncome, LivingExpenses, ExistingDebtInstalments, Rent, CreditScore, Term, RequestType, EmploymentType,
                            IsQualified, QualificationMessage, CalculatedFreeCash, SurplusRatio, MaxTotalInstallment, MaxLoanInstallment,
                            AnnualInterestRate, MonthlyInterestRate, MaxLoanAmountCap, CapReason,
                            VettingOffer, VettingDate, VettingUser, ChangeID
                        FROM CreditCalculationLog
                        ORDER BY CalculationDateTime DESC");

                    response.Data = logs.ToList();
                    response.Success = true;
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error retrieving calculation logs: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<bool>> UpdateVettingOfferAsync(UpdateVettingOfferRequest request)
        {
            var response = new ServiceResponse<bool>();
            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();
                    int rows = await connection.ExecuteAsync(@"
                        UPDATE CreditCalculationLog
                        SET VettingOffer = @VettingOffer,
                            VettingDate = GETDATE(),
                            VettingUser = @VettingUser
                        WHERE LogID = @LogID", new
                    {
                        request.LogID,
                        request.VettingOffer,
                        request.VettingUser
                    });

                    response.Data = rows > 0;
                    response.Success = rows > 0;
                    response.Message = response.Success ? "Vetting suggestion updated successfully." : "Log entry not found.";
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error updating vetting suggestion: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<CreditCheckResponse>> CalculateCreditLimitAsync_Old(CreditCheckRequest request)
        {

            var response = new ServiceResponse<CreditCheckResponse>();
            if (request.NetIncome <= 7500)
            {
                AnnualInterestRate = 0.27m;
            }

            var result = new CreditCheckResponse
            {

                AnnualInterestRate = AnnualInterestRate,
                MonthlyInterestRate = AnnualInterestRate / 12
            };

            // 1. Initial Qualification Checks
            if (request.NetIncome < MinIncome)
            {
                result.IsQualified = false;
                result.QualificationMessage = $"Income is below minimum requirement of {MinIncome:C}.";
                response.Data = result;
                response.Success = true;
                return response;
            }

            // 2. Calculate Active Values (Excel Logic)
            // "Pre-Bank Safety Adjustment" = 1% of Income
            decimal safetyAdjustment = request.NetIncome * 0.01m;

            // "Active Expenses"
            decimal activeExpenses = request.LivingExpenses + safetyAdjustment;

            // "Free Cash (Active)"
            decimal freeCash = request.NetIncome - activeExpenses - request.ExistingDebtInstalments - request.Rent;
            result.CalculatedFreeCash = freeCash;

            // Free Cash Check
            if (freeCash < MinFreeCash)
            {
                result.IsQualified = false;
                result.QualificationMessage = "Rule Check Failed: Over Committed";
                // result.QualificationMessage = $"Free Cash ({freeCash:C}) is below minimum requirement of {MinFreeCash:C}.";
                response.Data = result;
                response.Success = true;
                return response;
            }

            // "Surplus Ratio (Active)"
            decimal surplusRatio = request.NetIncome > 0 ? freeCash / request.NetIncome : 0;
            result.SurplusRatio = surplusRatio;

            try
            {
                using (var conn = new SqlConnection(_db.ConnectionString()))
                {
                    await conn.OpenAsync();

                    // --- 3. Perform Lookups (Simulating Excel VLOOKUP TRUE / Range Match) ---

                    // A. Behaviour Limit (Based on Surplus Ratio)
                    // Logic: Find highest SurplusRatio_LB <= current SurplusRatio
                    var behaviourLimit = await conn.ExecuteScalarAsync<decimal?>(@"
                        SELECT TOP 1 BehaviourLimit 
                        FROM Lookup_BehaviourLimit 
                        WHERE SurplusRatio_LB <= @Ratio 
                        ORDER BY SurplusRatio_LB DESC", new { Ratio = surplusRatio }) ?? 0;

                    // B. Income Resilience Limit (Based on Income)
                    var resilienceLimit = await conn.ExecuteScalarAsync<decimal?>(@"
                        SELECT TOP 1 ResilienceLimit 
                        FROM Lookup_IncomeResilience 
                        WHERE Income_LB <= @Income 
                        ORDER BY Income_LB DESC", new { Income = request.NetIncome }) ?? 0;

                    // C. Score Multiplier (Based on Credit Score)
                    var scoreMultiplier = await conn.ExecuteScalarAsync<decimal?>(@"
                        SELECT TOP 1 ScoreMultiplier 
                        FROM Lookup_ScoreMultiplier 
                        WHERE Score_LB <= @Score 
                        ORDER BY Score_LB DESC", new { Score = request.CreditScore }) ?? 0;

                    // D. Post-Loan Buffer (Based on Income)
                    var buffer = await conn.ExecuteScalarAsync<decimal?>(@"
                        SELECT TOP 1 Buffer_Min 
                        FROM Lookup_PostLoanBuffer 
                        WHERE Income_LB <= @Income 
                        ORDER BY Income_LB DESC", new { Income = request.NetIncome }) ?? 0;

                    // E. Salary Multiple (Based on Income Bands)
                    var salaryMultiple = await conn.ExecuteScalarAsync<int?>(@"
                        SELECT TOP 1 Multiple 
                        FROM Lookup_SalaryMultipleBands 
                        WHERE Income_LB <= @Income AND Income_UB >= @Income", new { Income = request.NetIncome }) ?? 0;

                    // F. Risk Cap (Based on Score)
                    var riskCap = await conn.ExecuteScalarAsync<decimal?>(@"
                        SELECT TOP 1 MaxLoan_R 
                        FROM Lookup_RiskCap 
                        WHERE Score_LB <= @Score 
                        ORDER BY Score_LB DESC", new { Score = request.CreditScore }) ?? 0;
                    var repoRate = await conn.ExecuteScalarAsync<decimal?>(@"SELECT TOP (1) [Rate]
                      FROM [SMSWizard].[dbo].[ApplicationRepoRate]
                      Where isActive = 1", new { Score = request.CreditScore }) ?? 0;
                    repoRate = repoRate / 100;
                    // --- 4. Final Calculations ---

                    // Final Commitment Factor = Min(Behaviour, Resilience) * Multiplier
                    // Note: Excel logic suggests taking the restrictive limit first, then applying the score multiplier.

                    decimal restrictiveLimit = Math.Min(behaviourLimit, resilienceLimit);
                    decimal finalCommitmentFactor = restrictiveLimit * scoreMultiplier;

                    // "Maximum Affordable Instalment" = Free Cash * Final Commitment Factor
                    decimal maxAffordableInstalment = freeCash * finalCommitmentFactor;

                    // "Net Surplus Instalment" = Free Cash - Buffer
                    decimal netSurplusInstalment = freeCash - buffer;

                    // Final Max Installment (Total) is the lower of the two
                    decimal finalMaxTotal = Math.Min(maxAffordableInstalment, netSurplusInstalment);

                    if (finalMaxTotal <= ServiceFee)
                    {
                        result.IsQualified = false;
                        result.QualificationMessage = "Rule Check Failed : Affordability is too low to cover service fees.";
                    }
                    else
                    {
                        result.IsQualified = true;
                        result.QualificationMessage = "Qualified";
                        result.AnnualInterestRate = (AnnualInterestRate + repoRate) * 100;
                        result.MonthlyInterestRate = ((AnnualInterestRate + repoRate) / 12) * 100;
                        // Set Installments
                        result.MaxTotalInstallment = Math.Round(finalMaxTotal, 2);
                        result.MaxLoanInstallment = Math.Round(finalMaxTotal - ServiceFee, 2);

                        // Calculate Max Loan Cap (How much capital they can borrow)
                        decimal salaryCapAmount = request.NetIncome * salaryMultiple;

                        // Determine binding cap
                        decimal finalCap = AbsoluteMaxLoan;
                        string reason = "Absolute Cap";

                        if (salaryCapAmount < finalCap)
                        {
                            finalCap = salaryCapAmount;
                            reason = "Salary Multiple Cap";
                        }
                        if (riskCap < finalCap)
                        {
                            finalCap = riskCap;
                            reason = "Risk Cap (Score)";
                        }
                        if (request.EmploymentType == "Self-employed")
                        {
                            finalCap = 50000;
                            reason = "Self-employed";
                        }
                        if (request.EmploymentType == "SASSA")
                        {
                            finalCap = 6500;
                            reason = "SASSA";
                        }
                        else
                        {
                            result.MaxLoanAmountCap = finalCap;
                            result.CapReason = reason;
                        }


                    }
                }
                if (request.RequestType == "PreCheck")
                {
                    await UpdatePre(request.ApplicationID, result.MaxLoanAmountCap, result.AnnualInterestRate);
                }

                response.Data = result;
                response.Success = true;
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Calculation Error: {ex.Message}";
            }

            return response;
        }

        private void CalculateInitiantion(double intrestrate, double LoanAmount)
        {
            if (intrestrate > 30)
            {
                InitiationFee = Convert.ToDecimal(550 + (LoanAmount - 1000) * 0.1);
                if (InitiationFee > 2600)
                {
                    InitiationFee = 2600;
                }
                InitiationFee = InitiationFee * 1.15m;
            }
            else
            {
                InitiationFee = Convert.ToDecimal(165 + (LoanAmount - 1000) * 0.1);
                if (InitiationFee > 1050)
                {
                    InitiationFee = 1050;
                }
                InitiationFee = InitiationFee * 1.15m;
            }
        }

        public async Task<bool> UpdatePre(string ApplicationID, decimal PreSurplus, decimal Intrest)
        {
            //clsDatabase _db = new clsDatabase();
            string sql = @"UPDATE       ApplicationData
SET                PreApproveSurplus = @PreApprove, IntrestRate = @Intrest
WHERE        (ApplicationID = @Application)";

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                using (var command = new SqlCommand(sql, connection))
                {


                    await connection.OpenAsync();
                    try
                    {
                        command.Parameters.AddWithValue("@PreApprove", PreSurplus);
                        command.Parameters.AddWithValue("@Intrest", Intrest);
                        command.Parameters.AddWithValue("@Application", ApplicationID);

                        int rowsAffected = await command.ExecuteNonQueryAsync();
                        return true;
                    }
                    catch (Exception ex)
                    {
                        return false;
                    }
                }
            }
        }


    }
}
