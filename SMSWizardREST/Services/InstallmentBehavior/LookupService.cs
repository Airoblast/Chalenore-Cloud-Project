using Dapper;
using DataBase;
using Microsoft.Data.SqlClient;
using SharedModels.DTO;
using SMSWizardREST.DTO;
using SMSWizardREST.DTO.InstallMentBihavior;
using SMSWizardREST.Interfaces.InstallmentBehavior;

namespace SMSWizardREST.Services.InstallmentBehavior
{
    public class LookupService : ILookupInterface
    {
        // Helper to get connection
        private string GetConn() => new clsDatabase().ConnectionString();

        // --- 1. Behaviour Limit ---
        public async Task<ServiceResponse<IEnumerable<BehaviourLimitDto>>> GetBehaviourLimitsAsync()
        {
            using var conn = new SqlConnection(GetConn());
            var data = await conn.QueryAsync<BehaviourLimitDto>("SELECT * FROM Lookup_BehaviourLimit ORDER BY SurplusRatio_LB");
            return new ServiceResponse<IEnumerable<BehaviourLimitDto>> { Data = data, Success = true };
        }
        public async Task<ServiceResponse<bool>> SaveBehaviourLimitAsync(BehaviourLimitDto dto)
        {
            using var conn = new SqlConnection(GetConn());
            string sql = dto.LimitID == 0
                ? "INSERT INTO Lookup_BehaviourLimit (SurplusRatio_LB, BehaviourLimit) VALUES (@SurplusRatio_LB, @BehaviourLimit)"
                : "UPDATE Lookup_BehaviourLimit SET SurplusRatio_LB=@SurplusRatio_LB, BehaviourLimit=@BehaviourLimit WHERE LimitID=@LimitID";
            await conn.ExecuteAsync(sql, dto);
            return new ServiceResponse<bool> { Success = true, Message = "Saved" };
        }
        public async Task<ServiceResponse<bool>> DeleteBehaviourLimitAsync(int id)
        {
            using var conn = new SqlConnection(GetConn());
            await conn.ExecuteAsync("DELETE FROM Lookup_BehaviourLimit WHERE LimitID = @Id", new { Id = id });
            return new ServiceResponse<bool> { Success = true, Message = "Deleted" };
        }

        // --- 2. Income Resilience ---
        public async Task<ServiceResponse<IEnumerable<IncomeResilienceDto>>> GetIncomeResiliencesAsync()
        {
            using var conn = new SqlConnection(GetConn());
            var data = await conn.QueryAsync<IncomeResilienceDto>("SELECT * FROM Lookup_IncomeResilience ORDER BY Income_LB");
            return new ServiceResponse<IEnumerable<IncomeResilienceDto>> { Data = data, Success = true };
        }
        public async Task<ServiceResponse<bool>> SaveIncomeResilienceAsync(IncomeResilienceDto dto)
        {
            using var conn = new SqlConnection(GetConn());
            string sql = dto.ResilienceID == 0
                ? "INSERT INTO Lookup_IncomeResilience (Income_LB, ResilienceLimit) VALUES (@Income_LB, @ResilienceLimit)"
                : "UPDATE Lookup_IncomeResilience SET Income_LB=@Income_LB, ResilienceLimit=@ResilienceLimit WHERE ResilienceID=@ResilienceID";
            await conn.ExecuteAsync(sql, dto);
            return new ServiceResponse<bool> { Success = true, Message = "Saved" };
        }
        public async Task<ServiceResponse<bool>> DeleteIncomeResilienceAsync(int id)
        {
            using var conn = new SqlConnection(GetConn());
            await conn.ExecuteAsync("DELETE FROM Lookup_IncomeResilience WHERE ResilienceID = @Id", new { Id = id });
            return new ServiceResponse<bool> { Success = true, Message = "Deleted" };
        }

        // --- 3. Score Multiplier ---
        public async Task<ServiceResponse<IEnumerable<ScoreMultiplierDto>>> GetScoreMultipliersAsync()
        {
            using var conn = new SqlConnection(GetConn());
            var data = await conn.QueryAsync<ScoreMultiplierDto>("SELECT * FROM Lookup_ScoreMultiplier ORDER BY Score_LB");
            return new ServiceResponse<IEnumerable<ScoreMultiplierDto>> { Data = data, Success = true };
        }
        public async Task<ServiceResponse<bool>> SaveScoreMultiplierAsync(ScoreMultiplierDto dto)
        {
            using var conn = new SqlConnection(GetConn());
            string sql = dto.MultiplierID == 0
                ? "INSERT INTO Lookup_ScoreMultiplier (Score_LB, ScoreMultiplier) VALUES (@Score_LB, @ScoreMultiplier)"
                : "UPDATE Lookup_ScoreMultiplier SET Score_LB=@Score_LB, ScoreMultiplier=@ScoreMultiplier WHERE MultiplierID=@MultiplierID";
            await conn.ExecuteAsync(sql, dto);
            return new ServiceResponse<bool> { Success = true, Message = "Saved" };
        }
        public async Task<ServiceResponse<bool>> DeleteScoreMultiplierAsync(int id)
        {
            using var conn = new SqlConnection(GetConn());
            await conn.ExecuteAsync("DELETE FROM Lookup_ScoreMultiplier WHERE MultiplierID = @Id", new { Id = id });
            return new ServiceResponse<bool> { Success = true, Message = "Deleted" };
        }

        // --- 4. Post Loan Buffer ---
        public async Task<ServiceResponse<IEnumerable<PostLoanBufferDto>>> GetPostLoanBuffersAsync()
        {
            using var conn = new SqlConnection(GetConn());
            var data = await conn.QueryAsync<PostLoanBufferDto>("SELECT * FROM Lookup_PostLoanBuffer ORDER BY Income_LB");
            return new ServiceResponse<IEnumerable<PostLoanBufferDto>> { Data = data, Success = true };
        }
        public async Task<ServiceResponse<bool>> SavePostLoanBufferAsync(PostLoanBufferDto dto)
        {
            using var conn = new SqlConnection(GetConn());
            string sql = dto.BufferID == 0
                ? "INSERT INTO Lookup_PostLoanBuffer (Income_LB, Buffer_Min) VALUES (@Income_LB, @Buffer_Min)"
                : "UPDATE Lookup_PostLoanBuffer SET Income_LB=@Income_LB, Buffer_Min=@Buffer_Min WHERE BufferID=@BufferID";
            await conn.ExecuteAsync(sql, dto);
            return new ServiceResponse<bool> { Success = true, Message = "Saved" };
        }
        public async Task<ServiceResponse<bool>> DeletePostLoanBufferAsync(int id)
        {
            using var conn = new SqlConnection(GetConn());
            await conn.ExecuteAsync("DELETE FROM Lookup_PostLoanBuffer WHERE BufferID = @Id", new { Id = id });
            return new ServiceResponse<bool> { Success = true, Message = "Deleted" };
        }

        // --- 5. Salary Bands ---
        public async Task<ServiceResponse<IEnumerable<SalaryMultipleBandDto>>> GetSalaryBandsAsync()
        {
            using var conn = new SqlConnection(GetConn());
            var data = await conn.QueryAsync<SalaryMultipleBandDto>("SELECT * FROM Lookup_SalaryMultipleBands ORDER BY Income_LB");
            return new ServiceResponse<IEnumerable<SalaryMultipleBandDto>> { Data = data, Success = true };
        }
        public async Task<ServiceResponse<bool>> SaveSalaryBandAsync(SalaryMultipleBandDto dto)
        {
            using var conn = new SqlConnection(GetConn());
            string sql = dto.BandID == 0
                ? "INSERT INTO Lookup_SalaryMultipleBands (Income_LB, Income_UB, Multiple) VALUES (@Income_LB, @Income_UB, @Multiple)"
                : "UPDATE Lookup_SalaryMultipleBands SET Income_LB=@Income_LB, Income_UB=@Income_UB, Multiple=@Multiple WHERE BandID=@BandID";
            await conn.ExecuteAsync(sql, dto);
            return new ServiceResponse<bool> { Success = true, Message = "Saved" };
        }
        public async Task<ServiceResponse<bool>> DeleteSalaryBandAsync(int id)
        {
            using var conn = new SqlConnection(GetConn());
            await conn.ExecuteAsync("DELETE FROM Lookup_SalaryMultipleBands WHERE BandID = @Id", new { Id = id });
            return new ServiceResponse<bool> { Success = true, Message = "Deleted" };
        }

        // --- 6. Risk Cap ---
        public async Task<ServiceResponse<IEnumerable<RiskCapDto>>> GetRiskCapsAsync()
        {
            using var conn = new SqlConnection(GetConn());
            var data = await conn.QueryAsync<RiskCapDto>("SELECT * FROM Lookup_RiskCap ORDER BY Score_LB");
            return new ServiceResponse<IEnumerable<RiskCapDto>> { Data = data, Success = true };
        }
        public async Task<ServiceResponse<bool>> SaveRiskCapAsync(RiskCapDto dto)
        {
            using var conn = new SqlConnection(GetConn());
            string sql = dto.CapID == 0
                ? "INSERT INTO Lookup_RiskCap (Score_LB, MaxLoan_R) VALUES (@Score_LB, @MaxLoan_R)"
                : "UPDATE Lookup_RiskCap SET Score_LB=@Score_LB, MaxLoan_R=@MaxLoan_R WHERE CapID=@CapID";
            await conn.ExecuteAsync(sql, dto);
            return new ServiceResponse<bool> { Success = true, Message = "Saved" };
        }
        public async Task<ServiceResponse<bool>> DeleteRiskCapAsync(int id)
        {
            using var conn = new SqlConnection(GetConn());
            await conn.ExecuteAsync("DELETE FROM Lookup_RiskCap WHERE CapID = @Id", new { Id = id });
            return new ServiceResponse<bool> { Success = true, Message = "Deleted" };
        }

        public async Task<ServiceResponse<bool>> ApplyChangeIdAsync()
        {
            using var conn = new SqlConnection(GetConn());
            int changeId = int.Parse(DateTime.Now.ToString("yyyyMMdd"));
            int rows = await conn.ExecuteAsync(@"
                UPDATE [dbo].[CreditCalculationLog]
                SET [ChangeID] = @ChangeID
                WHERE [ChangeID] IS NULL", new { ChangeID = changeId });
            return new ServiceResponse<bool> { Data = true, Success = true, Message = $"{rows} log entries updated with ChangeID {changeId}" };
        }
    }
}
