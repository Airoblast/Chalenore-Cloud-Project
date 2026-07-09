using Dapper;
using DataBase;
using Microsoft.Data.SqlClient;
using SharedModels.DTO;
using SMSWizardREST.DTO;
using SMSWizardREST.DTO.InstallmentCalculation;
using SMSWizardREST.Interfaces.InstallmentCalculation;

namespace SMSWizardREST.Services.InstallmentCalculation
{
    public class CreditCalculationService : ICreditCalculationInterface
    {
        // Constants from the "Parameters" section of your Excel
        private const decimal ServiceFee = 69.00m;
        private decimal AnnualInterestRate = 0.2775m; // 27.75%
        private const decimal MinIncome = 2300.00m;
        private const decimal MinFreeCash = 800.00m;
        private const decimal AbsoluteMaxLoan = 100000.00m;

        private readonly IConfiguration _configuration;

        public CreditCalculationService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task<ServiceResponse<CreditCheckResponse>> CalculateCreditLimitAsync(CreditCheckRequest request)
        {
            clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<CreditCheckResponse>();
            if (request.NetIncome <= 7500)
            {
                AnnualInterestRate = 0.3375m;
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
                result.QualificationMessage = $"Free Cash ({freeCash:C}) is below minimum requirement of {MinFreeCash:C}.";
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
                        result.QualificationMessage = "Affordability is too low to cover service fees.";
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

                        result.MaxLoanAmountCap = finalCap;
                        result.CapReason = reason;
                    }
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
    }
}
