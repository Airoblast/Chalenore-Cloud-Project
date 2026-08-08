using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using SharedModels.DTO;
using SharedModels.DTO.Commission;
using HeroHubRest.Interfaces;
using HeroHubRest.Classes;
using ClosedXML.Excel;

namespace HeroHubRest.Services
{
    public class CommissionService : ICommissionInterface
    {
        private readonly clsDatabase _db;

        public CommissionService(clsDatabase db)
        {
            _db = db;
            EnsureSchemaUpdated();
        }

        private void EnsureSchemaUpdated()
        {
            try
            {
                using (var conn = new SqlConnection(_db.ConnectionString()))
                {
                    conn.Open();

                    // 1. Check/Add CommunicationEmail on CommissionProfiles
                    const string checkEmailSql = @"
                        IF NOT EXISTS (
                            SELECT 1 FROM sys.columns 
                            WHERE object_id = OBJECT_ID(N'[dbo].[CommissionProfiles]') AND name = 'CommunicationEmail'
                        )
                        BEGIN
                            ALTER TABLE [dbo].[CommissionProfiles] ADD [CommunicationEmail] NVARCHAR(150) NULL;
                        END";
                    conn.Execute(checkEmailSql);

                    // 2. Check/Add CommunicationCell on CommissionProfiles
                    const string checkCellSql = @"
                        IF NOT EXISTS (
                            SELECT 1 FROM sys.columns 
                            WHERE object_id = OBJECT_ID(N'[dbo].[CommissionProfiles]') AND name = 'CommunicationCell'
                        )
                        BEGIN
                            ALTER TABLE [dbo].[CommissionProfiles] ADD [CommunicationCell] NVARCHAR(50) NULL;
                        END";
                    conn.Execute(checkCellSql);

                    // 3. Check/Add ConsultantID on CommissionRules
                    const string checkRuleConsultantSql = @"
                        IF NOT EXISTS (
                            SELECT 1 FROM sys.columns 
                            WHERE object_id = OBJECT_ID(N'[dbo].[CommissionRules]') AND name = 'ConsultantID'
                        )
                        BEGIN
                            ALTER TABLE [dbo].[CommissionRules] ADD [ConsultantID] NVARCHAR(50) NULL;
                        END";
                    conn.Execute(checkRuleConsultantSql);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error verifying/migrating commission tables: {ex.Message}");
            }
        }

        #region Profiles Management (CRUD)

        public async Task<ServiceResponse<IEnumerable<CommissionProfileDto>>> GetAllProfilesAsync()
        {
            var response = new ServiceResponse<IEnumerable<CommissionProfileDto>>();
            const string sql = @"
                SELECT cp.*,
                    CASE 
                        WHEN cp.RecipientType IN ('Branch', 'PartnerBranch', 'Partner Branch') THEN COALESCE((SELECT BranchName FROM dbo.PartnerBranches WHERE CAST(BranchID AS VARCHAR(50)) = RTRIM(LTRIM(cp.RecipientID))), (SELECT pb.BranchName FROM dbo.PartnerBranches pb INNER JOIN dbo.PWords pw ON pw.PartnerBranchID = CAST(pb.BranchID AS VARCHAR(50)) WHERE pw.ID = RTRIM(LTRIM(cp.RecipientID))), (SELECT PName FROM dbo.PWords WHERE RTRIM(LTRIM(ID)) = RTRIM(LTRIM(cp.RecipientID))), 'Partner Branch')
                        WHEN cp.RecipientType IN ('Organisation', 'PartnerOrganisation', 'Partner Organisation') THEN COALESCE((SELECT OrgName FROM dbo.PartnerOrganisations WHERE CAST(OrganisationID AS VARCHAR(50)) = RTRIM(LTRIM(cp.RecipientID))), (SELECT po.OrgName FROM dbo.PartnerOrganisations po INNER JOIN dbo.PWords pw ON pw.PartnerOrganisationID = CAST(po.OrganisationID AS VARCHAR(50)) WHERE pw.ID = RTRIM(LTRIM(cp.RecipientID))), (SELECT PName FROM dbo.PWords WHERE RTRIM(LTRIM(ID)) = RTRIM(LTRIM(cp.RecipientID))), 'Partner Organisation')
                        ELSE COALESCE((SELECT PName FROM dbo.PWords WHERE RTRIM(LTRIM(ID)) = RTRIM(LTRIM(cp.RecipientID))), (SELECT OrgName FROM dbo.PartnerOrganisations WHERE CAST(OrganisationID AS VARCHAR(50)) = RTRIM(LTRIM(cp.RecipientID))))
                    END AS RecipientName
                FROM [dbo].[CommissionProfiles] cp";

            try
            {
                using (IDbConnection conn = new SqlConnection(_db.ConnectionString()))
                {
                    var profiles = await conn.QueryAsync<CommissionProfileDto>(sql);
                    
                    // Load rules for each profile
                    foreach (var profile in profiles)
                    {
                        profile.Rules = (await GetRulesForProfileAsync(profile.ProfileID, conn)).ToList();
                    }

                    response.Data = profiles;
                    response.Success = true;
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error retrieving profiles: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<CommissionProfileDto>> GetProfileByIdAsync(int id)
        {
            var response = new ServiceResponse<CommissionProfileDto>();
            const string sql = @"
                SELECT cp.*,
                    CASE 
                        WHEN cp.RecipientType IN ('Branch', 'PartnerBranch', 'Partner Branch') THEN COALESCE((SELECT BranchName FROM dbo.PartnerBranches WHERE CAST(BranchID AS VARCHAR(50)) = RTRIM(LTRIM(cp.RecipientID))), (SELECT pb.BranchName FROM dbo.PartnerBranches pb INNER JOIN dbo.PWords pw ON pw.PartnerBranchID = CAST(pb.BranchID AS VARCHAR(50)) WHERE pw.ID = RTRIM(LTRIM(cp.RecipientID))), (SELECT PName FROM dbo.PWords WHERE RTRIM(LTRIM(ID)) = RTRIM(LTRIM(cp.RecipientID))), 'Partner Branch')
                        WHEN cp.RecipientType IN ('Organisation', 'PartnerOrganisation', 'Partner Organisation') THEN COALESCE((SELECT OrgName FROM dbo.PartnerOrganisations WHERE CAST(OrganisationID AS VARCHAR(50)) = RTRIM(LTRIM(cp.RecipientID))), (SELECT po.OrgName FROM dbo.PartnerOrganisations po INNER JOIN dbo.PWords pw ON pw.PartnerOrganisationID = CAST(po.OrganisationID AS VARCHAR(50)) WHERE pw.ID = RTRIM(LTRIM(cp.RecipientID))), (SELECT PName FROM dbo.PWords WHERE RTRIM(LTRIM(ID)) = RTRIM(LTRIM(cp.RecipientID))), 'Partner Organisation')
                        ELSE COALESCE((SELECT PName FROM dbo.PWords WHERE RTRIM(LTRIM(ID)) = RTRIM(LTRIM(cp.RecipientID))), (SELECT OrgName FROM dbo.PartnerOrganisations WHERE CAST(OrganisationID AS VARCHAR(50)) = RTRIM(LTRIM(cp.RecipientID))))
                    END AS RecipientName
                FROM [dbo].[CommissionProfiles] cp
                WHERE cp.ProfileID = @ProfileID";

            try
            {
                using (IDbConnection conn = new SqlConnection(_db.ConnectionString()))
                {
                    var profile = await conn.QueryFirstOrDefaultAsync<CommissionProfileDto>(sql, new { ProfileID = id });
                    if (profile != null)
                    {
                        profile.Rules = (await GetRulesForProfileAsync(profile.ProfileID, conn)).ToList();
                        response.Data = profile;
                        response.Success = true;
                    }
                    else
                    {
                        response.Success = false;
                        response.Message = "Profile not found.";
                    }
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error retrieving profile: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<CommissionProfileDto>> GetProfileByRecipientIdAsync(string recipientId)
        {
            var response = new ServiceResponse<CommissionProfileDto>();
            const string sql = @"
                SELECT cp.*,
                    CASE 
                        WHEN cp.RecipientType IN ('Branch', 'PartnerBranch', 'Partner Branch') THEN COALESCE((SELECT BranchName FROM dbo.PartnerBranches WHERE CAST(BranchID AS VARCHAR(50)) = RTRIM(LTRIM(cp.RecipientID))), (SELECT pb.BranchName FROM dbo.PartnerBranches pb INNER JOIN dbo.PWords pw ON pw.PartnerBranchID = CAST(pb.BranchID AS VARCHAR(50)) WHERE pw.ID = RTRIM(LTRIM(cp.RecipientID))), (SELECT PName FROM dbo.PWords WHERE RTRIM(LTRIM(ID)) = RTRIM(LTRIM(cp.RecipientID))), 'Partner Branch')
                        WHEN cp.RecipientType IN ('Organisation', 'PartnerOrganisation', 'Partner Organisation') THEN COALESCE((SELECT OrgName FROM dbo.PartnerOrganisations WHERE CAST(OrganisationID AS VARCHAR(50)) = RTRIM(LTRIM(cp.RecipientID))), (SELECT po.OrgName FROM dbo.PartnerOrganisations po INNER JOIN dbo.PWords pw ON pw.PartnerOrganisationID = CAST(po.OrganisationID AS VARCHAR(50)) WHERE pw.ID = RTRIM(LTRIM(cp.RecipientID))), (SELECT PName FROM dbo.PWords WHERE RTRIM(LTRIM(ID)) = RTRIM(LTRIM(cp.RecipientID))), 'Partner Organisation')
                        ELSE COALESCE((SELECT PName FROM dbo.PWords WHERE RTRIM(LTRIM(ID)) = RTRIM(LTRIM(cp.RecipientID))), (SELECT OrgName FROM dbo.PartnerOrganisations WHERE CAST(OrganisationID AS VARCHAR(50)) = RTRIM(LTRIM(cp.RecipientID))))
                    END AS RecipientName
                FROM [dbo].[CommissionProfiles] cp
                WHERE RTRIM(LTRIM(cp.RecipientID)) = RTRIM(LTRIM(@RecipientID))";

            try
            {
                using (IDbConnection conn = new SqlConnection(_db.ConnectionString()))
                {
                    var profile = await conn.QueryFirstOrDefaultAsync<CommissionProfileDto>(sql, new { RecipientID = recipientId });
                    if (profile != null)
                    {
                        profile.Rules = (await GetRulesForProfileAsync(profile.ProfileID, conn)).ToList();
                        response.Data = profile;
                        response.Success = true;
                    }
                    else
                    {
                        response.Success = false;
                        response.Message = "Profile not found.";
                    }
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error retrieving profile: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<CommissionProfileDto>> CreateProfileAsync(CommissionProfileDto profileDto)
        {
            var response = new ServiceResponse<CommissionProfileDto>();
            using (var conn = new SqlConnection(_db.ConnectionString()))
            {
                await conn.OpenAsync();
                using (var trans = conn.BeginTransaction())
                {
                    try
                    {
                        // Prevent individual profile if recipient belongs to a partner organization/branch
                        if (profileDto.RecipientType == "Dealer" || profileDto.RecipientType == "Consultant" || profileDto.RecipientType == "DealerAndConsultant")
                        {
                            const string partnerCheckSql = "SELECT PartnerOrganisationID, PartnerBranchID FROM [dbo].[PWords] WHERE ID = @ID";
                            var userPartner = await conn.QueryFirstOrDefaultAsync<dynamic>(partnerCheckSql, new { ID = profileDto.RecipientID }, trans);
                            if (userPartner != null && (!string.IsNullOrEmpty(userPartner.PartnerOrganisationID?.ToString()) || !string.IsNullOrEmpty(userPartner.PartnerBranchID?.ToString())))
                            {
                                throw new Exception("This user belongs to a Partner Organisation/Branch. Individual commission profiles are disabled for partner-associated users to prevent double commissions. Please configure commission rules at the Partner Organisation or Partner Branch level.");
                            }
                        }

                        // Check if a profile already exists for this recipient
                        const string checkSql = "SELECT ProfileID FROM [dbo].[CommissionProfiles] WHERE RecipientID = @RecipientID";
                        var existingId = await conn.QueryFirstOrDefaultAsync<int?>(checkSql, new { RecipientID = profileDto.RecipientID }, trans);
                        if (existingId.HasValue)
                        {
                            throw new Exception($"A commission profile already exists for recipient ID {profileDto.RecipientID}.");
                        }

                        const string insertProfileSql = @"
                            INSERT INTO [dbo].[CommissionProfiles] (RecipientID, RecipientType, SplitType, IsActive, CreatedAt, CommunicationEmail, CommunicationCell)
                            VALUES (@RecipientID, @RecipientType, @SplitType, @IsActive, GETDATE(), @CommunicationEmail, @CommunicationCell);
                            SELECT CAST(SCOPE_IDENTITY() as int);";

                        int profileId = await conn.ExecuteScalarAsync<int>(insertProfileSql, profileDto, trans);
                        profileDto.ProfileID = profileId;

                        foreach (var rule in profileDto.Rules)
                        {
                            rule.ProfileID = profileId;
                            await InsertRuleAsync(rule, conn, trans);
                        }

                        trans.Commit();
                        response.Data = profileDto;
                        response.Success = true;
                    }
                    catch (Exception ex)
                    {
                        trans.Rollback();
                        response.Success = false;
                        response.Message = $"Error creating profile: {ex.Message}";
                    }
                }
            }
            return response;
        }

        public async Task<ServiceResponse<bool>> UpdateProfileAsync(int id, CommissionProfileDto profileDto)
        {
            var response = new ServiceResponse<bool>();
            using (var conn = new SqlConnection(_db.ConnectionString()))
            {
                await conn.OpenAsync();
                using (var trans = conn.BeginTransaction())
                {
                    try
                    {
                        // Prevent individual profile if recipient belongs to a partner organization/branch
                        if (profileDto.RecipientType == "Dealer" || profileDto.RecipientType == "Consultant" || profileDto.RecipientType == "DealerAndConsultant")
                        {
                            const string partnerCheckSql = "SELECT PartnerOrganisationID, PartnerBranchID FROM [dbo].[PWords] WHERE ID = @ID";
                            var userPartner = await conn.QueryFirstOrDefaultAsync<dynamic>(partnerCheckSql, new { ID = profileDto.RecipientID }, trans);
                            if (userPartner != null && (!string.IsNullOrEmpty(userPartner.PartnerOrganisationID?.ToString()) || !string.IsNullOrEmpty(userPartner.PartnerBranchID?.ToString())))
                            {
                                throw new Exception("This user belongs to a Partner Organisation/Branch. Individual commission profiles are disabled for partner-associated users to prevent double commissions. Please configure commission rules at the Partner Organisation or Partner Branch level.");
                            }
                        }

                        const string updateProfileSql = @"
                            UPDATE [dbo].[CommissionProfiles]
                            SET RecipientType = @RecipientType,
                                SplitType = @SplitType,
                                IsActive = @IsActive,
                                CommunicationEmail = @CommunicationEmail,
                                CommunicationCell = @CommunicationCell,
                                UpdatedAt = GETDATE()
                            WHERE ProfileID = @ProfileID";

                        profileDto.ProfileID = id;
                        await conn.ExecuteAsync(updateProfileSql, profileDto, trans);

                        // Clear existing rules and child components to rewrite them
                        const string deleteRulesSql = "DELETE FROM [dbo].[CommissionRules] WHERE ProfileID = @ProfileID";
                        await conn.ExecuteAsync(deleteRulesSql, new { ProfileID = id }, trans);

                        foreach (var rule in profileDto.Rules)
                        {
                            rule.ProfileID = id;
                            await InsertRuleAsync(rule, conn, trans);
                        }

                        trans.Commit();
                        response.Data = true;
                        response.Success = true;
                    }
                    catch (Exception ex)
                    {
                        trans.Rollback();
                        response.Success = false;
                        response.Message = $"Error updating profile: {ex.Message}";
                    }
                }
            }
            return response;
        }

        public async Task<ServiceResponse<bool>> DeleteProfileAsync(int id)
        {
            var response = new ServiceResponse<bool>();
            const string sql = "DELETE FROM [dbo].[CommissionProfiles] WHERE ProfileID = @ProfileID";
            try
            {
                using (IDbConnection conn = new SqlConnection(_db.ConnectionString()))
                {
                    int rows = await conn.ExecuteAsync(sql, new { ProfileID = id });
                    response.Success = rows > 0;
                    response.Data = rows > 0;
                    response.Message = rows > 0 ? "Profile deleted successfully." : "Profile not found.";
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error deleting profile: {ex.Message}";
            }
            return response;
        }

        private async Task<IEnumerable<CommissionRuleDto>> GetRulesForProfileAsync(int profileId, IDbConnection conn, IDbTransaction? trans = null)
        {
            const string sql = @"
                SELECT r.*, p.PName AS ConsultantName
                FROM [dbo].[CommissionRules] r
                LEFT JOIN [dbo].[PWords] p ON r.ConsultantID = p.ID
                WHERE r.ProfileID = @ProfileID";
            var rules = await conn.QueryAsync<CommissionRuleDto>(sql, new { ProfileID = profileId }, trans);

            foreach (var rule in rules)
            {
                if (rule.RuleType == "TieredDealArrangement")
                {
                    const string bracketSql = "SELECT * FROM [dbo].[CommissionTierBrackets] WHERE RuleID = @RuleID AND IsActive = 1";
                    rule.TierBrackets = (await conn.QueryAsync<CommissionTierBracketDto>(bracketSql, new { RuleID = rule.RuleID }, trans)).ToList();
                }
                else if (rule.RuleType == "TargetBasedCompetition")
                {
                    const string targetSql = "SELECT * FROM [dbo].[CommissionVolumeTargets] WHERE RuleID = @RuleID AND IsActive = 1";
                    rule.VolumeTargets = (await conn.QueryAsync<CommissionVolumeTargetDto>(targetSql, new { RuleID = rule.RuleID }, trans)).ToList();
                }
            }
            return rules;
        }

        private async Task InsertRuleAsync(CommissionRuleDto rule, IDbConnection conn, IDbTransaction trans)
        {
            const string insertRuleSql = @"
                INSERT INTO [dbo].[CommissionRules] (ProfileID, RuleType, Value, MinTurnover, CappedPerDeal, FallbackFlatRate, GoodsCheck, GoodsValue, NoGoodsValue, IsActive, CreatedAt, ConsultantID)
                VALUES (@ProfileID, @RuleType, @Value, @MinTurnover, @CappedPerDeal, @FallbackFlatRate, @GoodsCheck, @GoodsValue, @NoGoodsValue, @IsActive, GETDATE(), @ConsultantID);
                SELECT CAST(SCOPE_IDENTITY() as int);";

            int ruleId = await conn.ExecuteScalarAsync<int>(insertRuleSql, rule, trans);
            rule.RuleID = ruleId;

            if (rule.RuleType == "TieredDealArrangement" && rule.TierBrackets != null)
            {
                foreach (var bracket in rule.TierBrackets)
                {
                    bracket.RuleID = ruleId;
                    const string insertBracketSql = @"
                        INSERT INTO [dbo].[CommissionTierBrackets] (RuleID, MinAmount, MaxAmount, Percentage, CappedPerDeal, IsActive)
                        VALUES (@RuleID, @MinAmount, @MaxAmount, @Percentage, @CappedPerDeal, @IsActive)";
                    await conn.ExecuteAsync(insertBracketSql, bracket, trans);
                }
            }
            else if (rule.RuleType == "TargetBasedCompetition" && rule.VolumeTargets != null)
            {
                foreach (var target in rule.VolumeTargets)
                {
                    target.RuleID = ruleId;
                    const string insertTargetSql = @"
                        INSERT INTO [dbo].[CommissionVolumeTargets] (RuleID, MinDeals, PayoutPerDeal, IsActive)
                        VALUES (@RuleID, @MinDeals, @PayoutPerDeal, @IsActive)";
                    await conn.ExecuteAsync(insertTargetSql, target, trans);
                }
            }
        }

        #endregion

        #region Calculations Engine

        public async Task<ServiceResponse<decimal>> CalculateDealCommissionAsync(int applicationId)
        {
            var response = new ServiceResponse<decimal>();
            try
            {
                using (var conn = new SqlConnection(_db.ConnectionString()))
                {
                    await conn.OpenAsync();

                    // 1. Fetch Deal details
                    const string dealSql = @"
                        SELECT ApplicationID, Dealer_code, ApprovedDatetime, DateApplyed, Appr_Decl,
                               ISNULL(FinalLoanAmount, ISNULL(AgreedLoanAmount, ISNULL(DealTotalValue, 0))) AS DealValue,
                               Description1, Total1, Description2, Total2, Description3, Total3
                        FROM [dbo].[ApplicationData]
                        WHERE ApplicationID = @ApplicationID";

                    var deal = await conn.QueryFirstOrDefaultAsync<dynamic>(dealSql, new { ApplicationID = applicationId });
                    if (deal == null)
                    {
                        return new ServiceResponse<decimal> { Success = false, Message = "Application/Deal not found." };
                    }

                    decimal dealValue = (decimal)deal.DealValue;
                    string dealerCode = (string)deal.Dealer_code;
                    DateTime dealDate = deal.ApprovedDatetime ?? deal.DateApplyed ?? DateTime.Now;
                    string period = dealDate.ToString("MM-yyyy");

                    // Calculate Goods Amount
                    decimal goodsAmount = 0.00m;
                    string[] goodsDesc = { "Goods", "Hardware" };
                    if (goodsDesc.Contains((string)deal.Description1)) goodsAmount += (decimal)(deal.Total1 ?? 0);
                    if (goodsDesc.Contains((string)deal.Description2)) goodsAmount += (decimal)(deal.Total2 ?? 0);
                    if (goodsDesc.Contains((string)deal.Description3)) goodsAmount += (decimal)(deal.Total3 ?? 0);
                    bool hasGoods = goodsAmount > 0;

                    // 2. Identify Recipient Tiers (Dealer & Consultant)
                    string? dealerUserId = null;
                    string? consultantUserId = null;
                    string? consultantName = null;
                    string? dealerName = null;
                    dynamic? parentDealerObj = null;

                    // Fetch submitter user profile
                    const string userSql = @"
                        SELECT ID, PName, Role, DealerID, ConsultentID, PartnerOrganisationID, PartnerBranchID
                        FROM [dbo].[PWords]
                        WHERE CAST(COALESCE(NULLIF(RepID, ''), NULLIF(DealerID, ''), NULLIF(ConsultentID, '')) AS VARCHAR(50)) = @DealerCode";
                    
                    var submitter = await conn.QueryFirstOrDefaultAsync<dynamic>(userSql, new { DealerCode = dealerCode });

                    if (submitter != null)
                    {
                        string role = (string)submitter.Role;
                        string submitterId = (string)submitter.ID;
                        string submitterName = (string)submitter.PName;

                        if (role.Equals("Consultant", StringComparison.OrdinalIgnoreCase))
                        {
                            consultantUserId = submitterId;
                            consultantName = submitterName;

                            // Find Parent Dealer
                            const string parentSql = @"
                                SELECT TOP 1 parent.ID, parent.PName, parent.PartnerOrganisationID, parent.PartnerBranchID
                                FROM dbo.PWords child
                                INNER JOIN dbo.UserHierarchy uh ON child.ID = uh.ChildID
                                INNER JOIN dbo.PWords parent ON uh.ParentID = parent.ID
                                WHERE child.ID = @ChildID AND parent.Role = 'Dealer'";

                            parentDealerObj = await conn.QueryFirstOrDefaultAsync<dynamic>(parentSql, new { ChildID = submitterId });
                            if (parentDealerObj != null)
                            {
                                dealerUserId = (string)parentDealerObj.ID;
                                dealerName = (string)parentDealerObj.PName;
                            }
                            else
                            {
                                // Fallback: find Dealer by matching DealerID
                                const string fallbackDealerSql = @"
                                    SELECT TOP 1 ID, PName, PartnerOrganisationID, PartnerBranchID 
                                    FROM dbo.PWords 
                                    WHERE DealerID = @DealerID AND Role = 'Dealer'";
                                parentDealerObj = await conn.QueryFirstOrDefaultAsync<dynamic>(fallbackDealerSql, new { DealerID = (string)submitter.DealerID });
                                if (parentDealerObj != null)
                                {
                                    dealerUserId = (string)parentDealerObj.ID;
                                    dealerName = (string)parentDealerObj.PName;
                                }
                            }
                        }
                        else
                        {
                            dealerUserId = submitterId;
                            dealerName = submitterName;
                        }
                    }

                    // Delete existing non-finalized ledger records for this deal to prevent duplication
                    const string cleanLedgerSql = "DELETE FROM [dbo].[CommissionLedger] WHERE ApplicationID = @ApplicationID AND IsFinalized = 0";
                    await conn.ExecuteAsync(cleanLedgerSql, new { ApplicationID = applicationId });

                    decimal totalCalculated = 0.00m;

                    // 3. Process Tier Payouts
                    List<CommissionLedgerDto> tempLedgers = new List<CommissionLedgerDto>();

                    // Resolve Partner/Dealer Profile Fallback
                    CommissionProfileDto? activeProfile = null;
                    string resolvedRecipientId = "";
                    string resolvedRecipientName = "";
                    string resolvedRecipientType = "";

                    string? branchId = submitter != null ? submitter.PartnerBranchID?.ToString() : null;
                    string? orgId = submitter != null ? submitter.PartnerOrganisationID?.ToString() : null;
                    if (parentDealerObj != null)
                    {
                        if (string.IsNullOrEmpty(branchId)) branchId = parentDealerObj.PartnerBranchID?.ToString();
                        if (string.IsNullOrEmpty(orgId)) orgId = parentDealerObj.PartnerOrganisationID?.ToString();
                    }

                    // 3.1 Partner Branch Profile
                    if (!string.IsNullOrEmpty(branchId))
                    {
                        var pRes = await GetProfileByRecipientIdAsync(branchId);
                        if (pRes.Success && pRes.Data != null && pRes.Data.IsActive && pRes.Data.RecipientType.Equals("Branch", StringComparison.OrdinalIgnoreCase))
                        {
                            activeProfile = pRes.Data;
                            resolvedRecipientId = branchId;
                            resolvedRecipientName = activeProfile.RecipientName;
                            resolvedRecipientType = "Branch";
                        }
                    }

                    // 3.2 Partner Organisation Profile
                    if (activeProfile == null && !string.IsNullOrEmpty(orgId))
                    {
                        var pRes = await GetProfileByRecipientIdAsync(orgId);
                        if (pRes.Success && pRes.Data != null && pRes.Data.IsActive && pRes.Data.RecipientType.Equals("Organisation", StringComparison.OrdinalIgnoreCase))
                        {
                            activeProfile = pRes.Data;
                            resolvedRecipientId = orgId;
                            resolvedRecipientName = activeProfile.RecipientName;
                            resolvedRecipientType = "Organisation";
                        }
                    }

                    // 3.3 Independent Dealer Profile (Only if they do not belong to any partner)
                    bool isPartnerAssociated = !string.IsNullOrEmpty(branchId) || !string.IsNullOrEmpty(orgId);
                    if (activeProfile == null && !isPartnerAssociated && dealerUserId != null)
                    {
                        var pRes = await GetProfileByRecipientIdAsync(dealerUserId);
                        if (pRes.Success && pRes.Data != null && pRes.Data.IsActive)
                        {
                            activeProfile = pRes.Data;
                            resolvedRecipientId = dealerUserId;
                            resolvedRecipientName = dealerName ?? "Dealer Store";
                            resolvedRecipientType = "Dealer";
                        }
                    }

                    if (activeProfile != null)
                    {
                        string recType = activeProfile.RecipientType; // "Dealer", "Consultant", "DealerAndConsultant", "Branch", "Organisation"
                        bool runBaseRules = recType.Equals("Dealer", StringComparison.OrdinalIgnoreCase) || 
                                            recType.Equals("Branch", StringComparison.OrdinalIgnoreCase) || 
                                            recType.Equals("Organisation", StringComparison.OrdinalIgnoreCase) || 
                                            recType.Equals("DealerAndConsultant", StringComparison.OrdinalIgnoreCase);
                        
                        bool runConsultantRules = recType.Equals("Consultant", StringComparison.OrdinalIgnoreCase) || 
                                                  recType.Equals("DealerAndConsultant", StringComparison.OrdinalIgnoreCase) ||
                                                  (activeProfile.Rules.Any(r => !string.IsNullOrEmpty(r.ConsultantID)) && consultantUserId != null);

                        // A. Base / Dealer / Partner Rules (where ConsultantID is null or empty)
                        if (runBaseRules)
                        {
                            var baseRules = activeProfile.Rules.Where(r => string.IsNullOrEmpty(r.ConsultantID) && r.IsActive).ToList();
                            if (baseRules.Any())
                            {
                                var ledger = CalculateSinglePayout(applicationId, resolvedRecipientId, resolvedRecipientName, resolvedRecipientType, period, dealValue, hasGoods, goodsAmount, baseRules);
                                tempLedgers.Add(ledger);
                            }
                        }

                        // B. Consultant Rules (where ConsultantID matches consultantUserId)
                        if (runConsultantRules && consultantUserId != null)
                        {
                            var consultantRules = activeProfile.Rules.Where(r => r.ConsultantID == consultantUserId && r.IsActive).ToList();
                            if (consultantRules.Any())
                            {
                                var ledger = CalculateSinglePayout(applicationId, consultantUserId, consultantName ?? "Consultant", "Consultant", period, dealValue, hasGoods, goodsAmount, consultantRules);
                                tempLedgers.Add(ledger);
                            }
                        }
                    }

                    // Insert draft entries
                    foreach (var ledger in tempLedgers)
                    {
                        const string insertLedgerSql = @"
                            INSERT INTO [dbo].[CommissionLedger] 
                            (ApplicationID, RecipientID, RecipientName, RecipientType, Period, DealTotalValue, HasGoods, GoodsAmount, RuleApplied, CalculatedPayout, BonusPayout, TotalPaid, IsFinalized, CalculatedAt)
                            VALUES 
                            (@ApplicationID, @RecipientID, @RecipientName, @RecipientType, @Period, @DealTotalValue, @HasGoods, @GoodsAmount, @RuleApplied, @CalculatedPayout, @BonusPayout, @TotalPaid, 0, GETDATE())";
                        
                        await conn.ExecuteAsync(insertLedgerSql, ledger);
                        totalCalculated += ledger.TotalPaid;
                    }

                    response.Data = totalCalculated;
                    response.Success = true;
                    response.Message = $"Deal commission calculated successfully. Total draft payout: ZAR {totalCalculated:F2}";
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error calculating deal commission: {ex.Message}";
            }
            return response;
        }

        private CommissionLedgerDto CalculateSinglePayout(int applicationId, string recipientId, string recipientName, string recipientType, string period, decimal dealValue, bool hasGoods, decimal goodsAmount, List<CommissionRuleDto> rules)
        {
            var ledger = new CommissionLedgerDto
            {
                ApplicationID = applicationId,
                RecipientID = recipientId,
                RecipientName = recipientName,
                RecipientType = recipientType,
                Period = period,
                DealTotalValue = dealValue,
                HasGoods = hasGoods,
                GoodsAmount = goodsAmount,
                RuleApplied = "None / Custom Override",
                CalculatedPayout = 0.00m,
                BonusPayout = 0.00m,
                TotalPaid = 0.00m,
                IsFinalized = false
            };

            // Standard rules evaluation (Fixed Rand, Percentage, or Sliding brackets)
            foreach (var rule in rules.Where(r => r.IsActive))
            {
                if (rule.RuleType == "FixedRandValue")
                {
                    decimal rate = rule.Value;
                    if (rule.GoodsCheck)
                    {
                        rate = hasGoods ? (rule.GoodsValue ?? rate) : (rule.NoGoodsValue ?? rate);
                    }
                    ledger.CalculatedPayout = rate;
                    ledger.RuleApplied = rule.GoodsCheck ? $"Fixed Rand Value (OSpv Goods Check: ZAR {rate})" : $"Fixed Rand Value (OSpv: ZAR {rate})";
                    break;
                }
                else if (rule.RuleType == "PercentageWithThresholds")
                {
                    decimal pct = rule.Value; // e.g. 0.03 for 3%
                    if (rule.GoodsCheck)
                    {
                        pct = hasGoods ? (rule.GoodsValue ?? pct) : (rule.NoGoodsValue ?? pct);
                    }
                    
                    decimal calc = dealValue * pct;

                    // Apply Cap per deal
                    if (rule.CappedPerDeal.HasValue && calc > rule.CappedPerDeal.Value)
                    {
                        calc = rule.CappedPerDeal.Value;
                        ledger.RuleApplied = $"Percentage with Threshold ({pct * 100}% - Capped at ZAR {rule.CappedPerDeal.Value})";
                    }
                    else
                    {
                        ledger.RuleApplied = $"Percentage with Threshold ({pct * 100}%)";
                    }

                    ledger.CalculatedPayout = calc;
                    break;
                }
                else if (rule.RuleType == "TieredDealArrangement")
                {
                    // Sliding scales
                    var bracket = rule.TierBrackets
                        .Where(b => b.IsActive && dealValue >= b.MinAmount && dealValue <= b.MaxAmount)
                        .FirstOrDefault();

                    if (bracket != null)
                    {
                        decimal calc = dealValue * bracket.Percentage;
                        if (bracket.CappedPerDeal.HasValue && calc > bracket.CappedPerDeal.Value)
                        {
                            calc = bracket.CappedPerDeal.Value;
                            ledger.RuleApplied = $"Tiered Arrangement ({bracket.Percentage * 100}% bracket - Capped at ZAR {bracket.CappedPerDeal.Value})";
                        }
                        else
                        {
                            ledger.RuleApplied = $"Tiered Arrangement ({bracket.Percentage * 100}% bracket)";
                        }
                        ledger.CalculatedPayout = calc;
                    }
                    break;
                }
            }

            ledger.TotalPaid = ledger.CalculatedPayout + ledger.BonusPayout;
            return ledger;
        }

        public async Task<ServiceResponse<bool>> RunMonthEndCommissionAsync(string period)
        {
            var response = new ServiceResponse<bool>();
            try
            {
                using (var conn = new SqlConnection(_db.ConnectionString()))
                {
                    await conn.OpenAsync();

                    // Parse period to find month & year
                    var parts = period.Split('-');
                    if (parts.Length != 2 || !int.TryParse(parts[0], out int month) || !int.TryParse(parts[1], out int year))
                    {
                        return new ServiceResponse<bool> { Success = false, Message = "Invalid period format. Must be MM-YYYY." };
                    }

                    // 1. Get all approved deals for this month end
                    const string getDealsSql = @"
                        SELECT ApplicationID, ApprovedDatetime, DateApplyed, Dealer_code,
                               ISNULL(FinalLoanAmount, ISNULL(AgreedLoanAmount, ISNULL(DealTotalValue, 0))) AS DealValue,
                               Description1, Total1, Description2, Total2, Description3, Total3
                        FROM [dbo].[ApplicationData]
                        WHERE Appr_Decl IN ('A', 'Approved') 
                          AND MonthEnd = @Period";

                    var approvedDeals = (await conn.QueryAsync<dynamic>(getDealsSql, new { Period = period })).ToList();
                    if (!approvedDeals.Any())
                    {
                        return new ServiceResponse<bool> { Success = false, Message = $"No approved deals found for period {period}." };
                    }

                    // 2. Fetch all active commission profiles
                    const string getProfilesSql = @"
                        SELECT cp.*,
                            CASE 
                                WHEN cp.RecipientType IN ('Branch', 'PartnerBranch', 'Partner Branch') THEN COALESCE((SELECT BranchName FROM dbo.PartnerBranches WHERE CAST(BranchID AS VARCHAR(50)) = TRIM(cp.RecipientID)), (SELECT pb.BranchName FROM dbo.PartnerBranches pb INNER JOIN dbo.PWords pw ON pw.PartnerBranchID = CAST(pb.BranchID AS VARCHAR(50)) WHERE pw.ID = TRIM(cp.RecipientID)), (SELECT PName FROM dbo.PWords WHERE TRIM(ID) = TRIM(cp.RecipientID)), 'Partner Branch')
                                WHEN cp.RecipientType IN ('Organisation', 'PartnerOrganisation', 'Partner Organisation') THEN COALESCE((SELECT OrgName FROM dbo.PartnerOrganisations WHERE CAST(OrganisationID AS VARCHAR(50)) = TRIM(cp.RecipientID)), (SELECT po.OrgName FROM dbo.PartnerOrganisations po INNER JOIN dbo.PWords pw ON pw.PartnerOrganisationID = CAST(po.OrganisationID AS VARCHAR(50)) WHERE pw.ID = TRIM(cp.RecipientID)), (SELECT PName FROM dbo.PWords WHERE TRIM(ID) = TRIM(cp.RecipientID)), 'Partner Organisation')
                                ELSE COALESCE((SELECT PName FROM dbo.PWords WHERE TRIM(ID) = TRIM(cp.RecipientID)), (SELECT OrgName FROM dbo.PartnerOrganisations WHERE CAST(OrganisationID AS VARCHAR(50)) = TRIM(cp.RecipientID)))
                            END AS RecipientName
                        FROM [dbo].[CommissionProfiles] cp 
                        WHERE cp.IsActive = 1";
                    var activeProfiles = (await conn.QueryAsync<CommissionProfileDto>(getProfilesSql)).ToList();

                    // Load rules for each active profile
                    foreach (var p in activeProfiles)
                    {
                        p.Rules = (await GetRulesForProfileAsync(p.ProfileID, conn)).ToList();
                    }

                    // Mapping profiles by RecipientID
                    var profileMap = activeProfiles.ToDictionary(p => p.RecipientID.Trim(), p => p);

                    // 3. Clear any existing finalized or non-finalized ledger rows for this period
                    const string deleteOldPeriodLedger = "DELETE FROM [dbo].[CommissionLedger] WHERE Period = @Period";
                    await conn.ExecuteAsync(deleteOldPeriodLedger, new { Period = period });

                    // List to store compiled ledger rows
                    var finalizedLedger = new List<CommissionLedgerDto>();

                    // 4. Map deals to resolved recipients and compile
                    var recipientDeals = new Dictionary<string, List<dynamic>>(); // RecipientID -> list of deals
                    var recipientProfiles = new Dictionary<string, CommissionProfileDto>(); // RecipientID -> Profile
                    var recipientNames = new Dictionary<string, string>(); // RecipientID -> Name
                    var recipientTypes = new Dictionary<string, string>(); // RecipientID -> Type

                    foreach (var deal in approvedDeals)
                    {
                        string dealerCode = (string)deal.Dealer_code;

                        // Lookup submitter in PWords
                        const string userSql = @"
                            SELECT ID, PName, Role, DealerID, ConsultentID, PartnerOrganisationID, PartnerBranchID
                            FROM [dbo].[PWords]
                            WHERE CAST(COALESCE(NULLIF(RepID, ''), NULLIF(DealerID, ''), NULLIF(ConsultentID, '')) AS VARCHAR(50)) = @DealerCode";

                        var submitter = await conn.QueryFirstOrDefaultAsync<dynamic>(userSql, new { DealerCode = dealerCode });
                        if (submitter == null) continue;

                        string role = (string)submitter.Role;
                        string submitterId = (string)submitter.ID;
                        string submitterName = (string)submitter.PName;

                        string? dealerUserId = null;
                        string? dealerStoreName = null;
                        dynamic? parentDealerObj = null;

                        if (role.Equals("Consultant", StringComparison.OrdinalIgnoreCase))
                        {
                            // Find Parent Dealer
                            const string parentSql = @"
                                SELECT TOP 1 parent.ID, parent.PName, parent.PartnerOrganisationID, parent.PartnerBranchID
                                FROM dbo.PWords child
                                INNER JOIN dbo.UserHierarchy uh ON child.ID = uh.ChildID
                                INNER JOIN dbo.PWords parent ON uh.ParentID = parent.ID
                                WHERE child.ID = @ChildID AND parent.Role = 'Dealer'";

                            parentDealerObj = await conn.QueryFirstOrDefaultAsync<dynamic>(parentSql, new { ChildID = submitterId });
                            if (parentDealerObj != null)
                            {
                                dealerUserId = (string)parentDealerObj.ID;
                                dealerStoreName = (string)parentDealerObj.PName;
                            }
                            else
                            {
                                const string fallbackDealerSql = @"
                                    SELECT TOP 1 ID, PName, PartnerOrganisationID, PartnerBranchID 
                                    FROM dbo.PWords 
                                    WHERE DealerID = @DealerID AND Role = 'Dealer'";
                                parentDealerObj = await conn.QueryFirstOrDefaultAsync<dynamic>(fallbackDealerSql, new { DealerID = (string)submitter.DealerID });
                                if (parentDealerObj != null)
                                {
                                    dealerUserId = (string)parentDealerObj.ID;
                                    dealerStoreName = (string)parentDealerObj.PName;
                                }
                            }
                        }
                        else
                        {
                            dealerUserId = submitterId;
                            dealerStoreName = submitterName;
                        }

                        if (dealerUserId == null) continue;

                        // Map submitter/dealer to potential partner settings
                        string? branchId = submitter.PartnerBranchID?.ToString();
                        string? orgId = submitter.PartnerOrganisationID?.ToString();
                        if (parentDealerObj != null)
                        {
                            if (string.IsNullOrEmpty(branchId)) branchId = parentDealerObj.PartnerBranchID?.ToString();
                            if (string.IsNullOrEmpty(orgId)) orgId = parentDealerObj.PartnerOrganisationID?.ToString();
                        }

                        // Resolve profile fallback: Branch -> Organisation -> Dealer
                        CommissionProfileDto? resolvedProfile = null;
                        string resolvedRecipientId = "";
                        string resolvedRecipientName = "";
                        string resolvedRecipientType = "";

                        // 1. Partner Branch Profile
                        if (!string.IsNullOrEmpty(branchId) && profileMap.ContainsKey(branchId.Trim()) && (profileMap[branchId.Trim()].RecipientType.Equals("Branch", StringComparison.OrdinalIgnoreCase) || profileMap[branchId.Trim()].RecipientType.Equals("PartnerBranch", StringComparison.OrdinalIgnoreCase)))
                        {
                            resolvedProfile = profileMap[branchId.Trim()];
                            resolvedRecipientId = branchId.Trim();
                            resolvedRecipientType = "Branch";
                            var bName = await conn.QueryFirstOrDefaultAsync<string>(@"
                                SELECT COALESCE(
                                    (SELECT BranchName FROM dbo.PartnerBranches WHERE CAST(BranchID AS VARCHAR(50)) = RTRIM(LTRIM(@ID))),
                                    (SELECT pb.BranchName FROM dbo.PartnerBranches pb INNER JOIN dbo.PWords pw ON pw.PartnerBranchID = CAST(pb.BranchID AS VARCHAR(50)) WHERE pw.ID = RTRIM(LTRIM(@ID))),
                                    (SELECT PName FROM dbo.PWords WHERE RTRIM(LTRIM(ID)) = RTRIM(LTRIM(@ID)))
                                )", new { ID = resolvedRecipientId });
                            resolvedRecipientName = !string.IsNullOrWhiteSpace(bName) ? bName : (!string.IsNullOrWhiteSpace(resolvedProfile.RecipientName) ? resolvedProfile.RecipientName : "Partner Branch");
                        }
                        // 2. Partner Organisation Profile
                        else if (!string.IsNullOrEmpty(orgId) && profileMap.ContainsKey(orgId.Trim()) && (profileMap[orgId.Trim()].RecipientType.Equals("Organisation", StringComparison.OrdinalIgnoreCase) || profileMap[orgId.Trim()].RecipientType.Equals("PartnerOrganisation", StringComparison.OrdinalIgnoreCase)))
                        {
                            resolvedProfile = profileMap[orgId.Trim()];
                            resolvedRecipientId = orgId.Trim();
                            resolvedRecipientType = "Organisation";
                            var oName = await conn.QueryFirstOrDefaultAsync<string>(@"
                                SELECT COALESCE(
                                    (SELECT OrgName FROM dbo.PartnerOrganisations WHERE CAST(OrganisationID AS VARCHAR(50)) = RTRIM(LTRIM(@ID))),
                                    (SELECT po.OrgName FROM dbo.PartnerOrganisations po INNER JOIN dbo.PWords pw ON pw.PartnerOrganisationID = CAST(po.OrganisationID AS VARCHAR(50)) WHERE pw.ID = RTRIM(LTRIM(@ID))),
                                    (SELECT PName FROM dbo.PWords WHERE RTRIM(LTRIM(ID)) = RTRIM(LTRIM(@ID)))
                                )", new { ID = resolvedRecipientId });
                            resolvedRecipientName = !string.IsNullOrWhiteSpace(oName) ? oName : (!string.IsNullOrWhiteSpace(resolvedProfile.RecipientName) ? resolvedProfile.RecipientName : "Partner Organisation");
                        }
                        // 3. Independent Dealer Profile (Only if they do not belong to any partner)
                        else if (string.IsNullOrEmpty(branchId) && string.IsNullOrEmpty(orgId) && profileMap.ContainsKey(dealerUserId.Trim()))
                        {
                            resolvedProfile = profileMap[dealerUserId.Trim()];
                            resolvedRecipientId = dealerUserId.Trim();
                            resolvedRecipientName = dealerStoreName ?? "Dealer Store";
                            resolvedRecipientType = "Dealer";
                        }

                        // If no profile found, skip this deal!
                        if (resolvedProfile == null) continue;

                        recipientNames[submitterId] = submitterName;
                        recipientNames[resolvedRecipientId] = resolvedRecipientName;
                        recipientTypes[resolvedRecipientId] = resolvedRecipientType;
                        recipientProfiles[resolvedRecipientId] = resolvedProfile;

                        deal.SubmitterID = submitterId;
                        deal.SubmitterName = submitterName;
                        deal.SubmitterRole = role;
                        deal.ParentDealerID = dealerUserId;
                        deal.ParentDealerName = dealerStoreName ?? "Dealer Store";

                        if (!recipientDeals.ContainsKey(resolvedRecipientId))
                        {
                            recipientDeals[resolvedRecipientId] = new List<dynamic>();
                        }
                        recipientDeals[resolvedRecipientId].Add(deal);
                    }

                    // 5. Process rules and compile ledgers for each recipient group
                    foreach (var pair in recipientDeals)
                    {
                        string recId = pair.Key;
                        var deals = pair.Value;
                        var profile = recipientProfiles[recId];
                        string recType = recipientTypes[recId];
                        string recName = recipientNames[recId];

                        bool runBaseRules = recType.Equals("Dealer", StringComparison.OrdinalIgnoreCase) || 
                                            recType.Equals("Branch", StringComparison.OrdinalIgnoreCase) || 
                                            recType.Equals("Organisation", StringComparison.OrdinalIgnoreCase) || 
                                            recType.Equals("DealerAndConsultant", StringComparison.OrdinalIgnoreCase);
                        
                        bool runConsultantRules = recType.Equals("Consultant", StringComparison.OrdinalIgnoreCase) || 
                                                  recType.Equals("DealerAndConsultant", StringComparison.OrdinalIgnoreCase) ||
                                                  profile.Rules.Any(r => !string.IsNullOrEmpty(r.ConsultantID));

                        // A. Base / Dealer / Partner Payouts (where ConsultantID is null or empty)
                        if (runBaseRules)
                        {
                            var baseRules = profile.Rules.Where(r => string.IsNullOrEmpty(r.ConsultantID) && r.IsActive).ToList();
                            if (baseRules.Any())
                            {
                                var baseLedgers = ProcessRulesForRecipient(deals, baseRules, recId, recName, recType, period);
                                finalizedLedger.AddRange(baseLedgers);
                            }
                        }

                        // B. Consultant Payouts (where ConsultantID is configured under this profile)
                        if (runConsultantRules)
                        {
                            var consultantRulesGrouped = profile.Rules
                                .Where(r => !string.IsNullOrEmpty(r.ConsultantID) && r.IsActive)
                                .GroupBy(r => r.ConsultantID!)
                                .ToDictionary(g => g.Key, g => g.ToList());

                            foreach (var consultantGroup in consultantRulesGrouped)
                            {
                                string consultantId = consultantGroup.Key;
                                var consRules = consultantGroup.Value;

                                var consDeals = deals.Where(d => (string)d.SubmitterID == consultantId).ToList();
                                if (consDeals.Any())
                                {
                                    var consultantLedgers = ProcessRulesForRecipient(consDeals, consRules, consultantId, recipientNames[consultantId], "Consultant", period);
                                    finalizedLedger.AddRange(consultantLedgers);
                                }
                            }
                        }
                    }

                    // 6. Bulk Insert Finalized Ledger Rows and lock in deals
                    foreach (var ledger in finalizedLedger)
                    {
                        const string insertLedgerSql = @"
                            INSERT INTO [dbo].[CommissionLedger] 
                            (ApplicationID, RecipientID, RecipientName, RecipientType, Period, DealTotalValue, HasGoods, GoodsAmount, RuleApplied, CalculatedPayout, BonusPayout, TotalPaid, IsFinalized, CalculatedAt, FinalizedAt, FinalizedBy)
                            VALUES 
                            (@ApplicationID, @RecipientID, @RecipientName, @RecipientType, @Period, @DealTotalValue, @HasGoods, @GoodsAmount, @RuleApplied, @CalculatedPayout, @BonusPayout, @TotalPaid, 1, GETDATE(), @FinalizedAt, @FinalizedBy)";
                        
                        await conn.ExecuteAsync(insertLedgerSql, ledger);

                        if (ledger.ApplicationID > 0)
                        {
                            // Update MonthEnd locked indicator on Deal
                            const string lockDealSql = @"
                                UPDATE [dbo].[ApplicationData]
                                SET MonthEnd = @Period
                                WHERE ApplicationID = @ApplicationID";
                            await conn.ExecuteAsync(lockDealSql, new { Period = period, ApplicationID = ledger.ApplicationID });
                        }
                    }

                    response.Data = true;
                    response.Success = true;
                    response.Message = $"Month-End run completed successfully. Finalized {finalizedLedger.Count} ledger rows for period {period}.";
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error running month-end commission: {ex.Message}";
            }
            return response;
        }

        private List<CommissionLedgerDto> ProcessRulesForRecipient(List<dynamic> deals, List<CommissionRuleDto> rules, string recId, string recName, string recType, string period)
        {
            var recipientLedgers = new List<CommissionLedgerDto>();
            decimal monthlyTurnover = deals.Sum(d => (decimal)d.DealValue);
            int dealCount = deals.Count;

            // Check rules for Percentage Minimum Turnover Fallback
            var percentageRule = rules.FirstOrDefault(r => r.IsActive && r.RuleType == "PercentageWithThresholds");
            bool useFallbackFlat = false;
            if (percentageRule != null && percentageRule.MinTurnover.HasValue)
            {
                if (monthlyTurnover < percentageRule.MinTurnover.Value)
                {
                    useFallbackFlat = true;
                }
            }

            // Process deal-level payouts
            foreach (var deal in deals)
            {
                int appId = (int)deal.ApplicationID;
                decimal dealValue = (decimal)deal.DealValue;

                // Calculate Goods
                decimal goodsAmount = 0.00m;
                string[] goodsDesc = { "Goods", "Hardware" };
                if (goodsDesc.Contains((string)deal.Description1)) goodsAmount += (decimal)(deal.Total1 ?? 0);
                if (goodsDesc.Contains((string)deal.Description2)) goodsAmount += (decimal)(deal.Total2 ?? 0);
                if (goodsDesc.Contains((string)deal.Description3)) goodsAmount += (decimal)(deal.Total3 ?? 0);
                bool hasGoods = goodsAmount > 0;

                var ledger = new CommissionLedgerDto
                {
                    ApplicationID = appId,
                    RecipientID = recId,
                    RecipientName = recName,
                    RecipientType = recType,
                    Period = period,
                    DealTotalValue = dealValue,
                    HasGoods = hasGoods,
                    GoodsAmount = goodsAmount,
                    RuleApplied = "None",
                    CalculatedPayout = 0.00m,
                    BonusPayout = 0.00m,
                    IsFinalized = true,
                    FinalizedAt = DateTime.Now,
                    FinalizedBy = "Month End Service"
                };

                // Apply rules
                foreach (var rule in rules.Where(r => r.IsActive))
                {
                    if (rule.RuleType == "FixedRandValue")
                    {
                        decimal rate = rule.Value;
                        if (rule.GoodsCheck)
                        {
                            rate = hasGoods ? (rule.GoodsValue ?? rate) : (rule.NoGoodsValue ?? rate);
                        }
                        ledger.CalculatedPayout = rate;
                        ledger.RuleApplied = rule.GoodsCheck ? $"Fixed Rand Value (OSpv Goods Check: ZAR {rate})" : $"Fixed Rand Value (OSpv: ZAR {rate})";
                        break;
                    }
                    else if (rule.RuleType == "PercentageWithThresholds")
                    {
                        if (useFallbackFlat)
                        {
                            // Reverts to OSpv fallback flat rate
                            decimal fallbackRate = rule.FallbackFlatRate ?? 150.00m;
                            ledger.CalculatedPayout = fallbackRate;
                            ledger.RuleApplied = $"OSpv Fallback (Turnover ZAR {monthlyTurnover:F2} < Min Threshold ZAR {rule.MinTurnover:F2})";
                        }
                        else
                        {
                            decimal pct = rule.Value;
                            if (rule.GoodsCheck)
                            {
                                pct = hasGoods ? (rule.GoodsValue ?? pct) : (rule.NoGoodsValue ?? pct);
                            }

                            decimal calc = dealValue * pct;
                            if (rule.CappedPerDeal.HasValue && calc > rule.CappedPerDeal.Value)
                            {
                                calc = rule.CappedPerDeal.Value;
                                ledger.RuleApplied = $"Percentage with Threshold ({pct * 100}% - Capped at ZAR {rule.CappedPerDeal.Value})";
                            }
                            else
                            {
                                ledger.RuleApplied = $"Percentage with Threshold ({pct * 100}%)";
                            }
                            ledger.CalculatedPayout = calc;
                        }
                        break;
                    }
                    else if (rule.RuleType == "TieredDealArrangement")
                    {
                        var bracket = rule.TierBrackets
                            .Where(b => b.IsActive && dealValue >= b.MinAmount && dealValue <= b.MaxAmount)
                            .FirstOrDefault();

                        if (bracket != null)
                        {
                            decimal calc = dealValue * bracket.Percentage;
                            if (bracket.CappedPerDeal.HasValue && calc > bracket.CappedPerDeal.Value)
                            {
                                calc = bracket.CappedPerDeal.Value;
                                ledger.RuleApplied = $"Tiered Arrangement ({bracket.Percentage * 100}% bracket - Capped at ZAR {bracket.CappedPerDeal.Value})";
                            }
                            else
                            {
                                ledger.RuleApplied = $"Tiered Arrangement ({bracket.Percentage * 100}% bracket)";
                            }
                            ledger.CalculatedPayout = calc;
                        }
                        break;
                    }
                }

                ledger.TotalPaid = ledger.CalculatedPayout + ledger.BonusPayout;
                recipientLedgers.Add(ledger);
            }

            // Process Target-Based Competitions (Bonus Volume Payout)
            var competitionRule = rules.FirstOrDefault(r => r.IsActive && r.RuleType == "TargetBasedCompetition");
            if (competitionRule != null && competitionRule.VolumeTargets.Any())
            {
                var targetMet = competitionRule.VolumeTargets
                    .Where(t => t.IsActive && dealCount >= t.MinDeals)
                    .OrderByDescending(t => t.MinDeals)
                    .FirstOrDefault();

                if (targetMet != null)
                {
                    decimal bonusPerDeal = targetMet.PayoutPerDeal;
                    foreach (var ledger in recipientLedgers)
                    {
                        ledger.BonusPayout = bonusPerDeal;
                        ledger.TotalPaid = ledger.CalculatedPayout + ledger.BonusPayout;
                        ledger.RuleApplied += $" + Vol Bonus (Met {targetMet.MinDeals}+ deals: ZAR {bonusPerDeal}/deal)";
                    }
                }
            }

            // Process Weekly Wages periodic payouts
            var wageRule = rules.FirstOrDefault(r => r.IsActive && r.RuleType == "WeeklyWages");
            if (wageRule != null && wageRule.Value > 0)
            {
                var wageLedger = new CommissionLedgerDto
                {
                    ApplicationID = 0,
                    RecipientID = recId,
                    RecipientName = recName,
                    RecipientType = recType,
                    Period = period,
                    DealTotalValue = 0.00m,
                    HasGoods = false,
                    GoodsAmount = 0.00m,
                    RuleApplied = "Weekly Wage (Flat static payout)",
                    CalculatedPayout = wageRule.Value,
                    BonusPayout = 0.00m,
                    TotalPaid = wageRule.Value,
                    IsFinalized = true,
                    FinalizedAt = DateTime.Now,
                    FinalizedBy = "Month End Service"
                };
                recipientLedgers.Add(wageLedger);
            }

            return recipientLedgers;
        }

        public async Task<ServiceResponse<IEnumerable<CommissionLedgerDto>>> GetLedgerAsync(string period, string? recipientId = null)
        {
            var response = new ServiceResponse<IEnumerable<CommissionLedgerDto>>();
            try
            {
                using (IDbConnection conn = new SqlConnection(_db.ConnectionString()))
                {
                    string sql = @"
                        SELECT 
                            l.LedgerID,
                            l.ApplicationID,
                            l.RecipientID,
                            l.RecipientType,
                            l.Period,
                            l.DealTotalValue,
                            l.HasGoods,
                            l.GoodsAmount,
                            l.RuleApplied,
                            l.CalculatedPayout,
                            l.BonusPayout,
                            l.TotalPaid,
                            l.IsFinalized,
                            l.CalculatedAt,
                            l.FinalizedAt,
                            COALESCE(
                                NULLIF(NULLIF(RTRIM(LTRIM(l.RecipientName)), 'Partner Organisation'), ''),
                                po.OrgName,
                                po2.OrgName,
                                pb.BranchName,
                                pb2.BranchName,
                                pw.PName,
                                CONCAT(l.RecipientType, ' (', RTRIM(LTRIM(l.RecipientID)), ')')
                            ) AS RecipientName
                        FROM [dbo].[CommissionLedger] l
                        LEFT JOIN dbo.PartnerOrganisations po ON (l.RecipientType IN ('Organisation', 'Partner Organisation', 'PartnerOrganisation') AND RTRIM(LTRIM(l.RecipientID)) = CAST(po.OrganisationID AS VARCHAR(50)))
                        LEFT JOIN dbo.PWords pwOrg ON (l.RecipientType IN ('Organisation', 'Partner Organisation', 'PartnerOrganisation') AND RTRIM(LTRIM(l.RecipientID)) = pwOrg.ID)
                        LEFT JOIN dbo.PartnerOrganisations po2 ON (l.RecipientType IN ('Organisation', 'Partner Organisation', 'PartnerOrganisation') AND pwOrg.PartnerOrganisationID = CAST(po2.OrganisationID AS VARCHAR(50)))
                        LEFT JOIN dbo.PartnerBranches pb ON (l.RecipientType IN ('Branch', 'PartnerBranch', 'Partner Branch') AND RTRIM(LTRIM(l.RecipientID)) = CAST(pb.BranchID AS VARCHAR(50)))
                        LEFT JOIN dbo.PWords pwBranch ON (l.RecipientType IN ('Branch', 'PartnerBranch', 'Partner Branch') AND RTRIM(LTRIM(l.RecipientID)) = pwBranch.ID)
                        LEFT JOIN dbo.PartnerBranches pb2 ON (l.RecipientType IN ('Branch', 'PartnerBranch', 'Partner Branch') AND pwBranch.PartnerBranchID = CAST(pb2.BranchID AS VARCHAR(50)))
                        LEFT JOIN dbo.PWords pw ON (l.RecipientType IN ('Rep', 'Consultant', 'Dealer', 'User') AND RTRIM(LTRIM(l.RecipientID)) = pw.ID)
                        WHERE RTRIM(LTRIM(l.Period)) = RTRIM(LTRIM(@Period))";

                    if (!string.IsNullOrEmpty(recipientId))
                    {
                        sql += " AND RTRIM(LTRIM(l.RecipientID)) = RTRIM(LTRIM(@RecipientID))";
                    }
                    sql += " ORDER BY RecipientName, l.ApplicationID";

                    var data = await conn.QueryAsync<CommissionLedgerDto>(sql, new { Period = period, RecipientID = recipientId });
                    response.Data = data;
                    response.Success = true;
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error retrieving ledger: {ex.Message}";
            }
            return response;
        }

        #endregion

        #region Reporting Layer (Excel ClosedXML)

        public async Task<byte[]> GenerateMonthEndReportAsync(string period)
        {
            using (var workbook = new XLWorkbook())
            {
                // Retrieve Ledger details
                var ledgerData = (await GetLedgerAsync(period)).Data?.ToList() ?? new List<CommissionLedgerDto>();

                // Build fallback map for any missing/generic names
                using (IDbConnection conn = new SqlConnection(_db.ConnectionString()))
                {
                    var orgs = (await conn.QueryAsync<dynamic>("SELECT OrganisationID, OrgName FROM dbo.PartnerOrganisations")).ToDictionary(x => ((int)x.OrganisationID).ToString(), x => (string)x.OrgName);
                    var branches = (await conn.QueryAsync<dynamic>("SELECT BranchID, BranchName FROM dbo.PartnerBranches")).ToDictionary(x => ((int)x.BranchID).ToString(), x => (string)x.BranchName);
                    var pwords = (await conn.QueryAsync<dynamic>("SELECT ID, PName FROM dbo.PWords")).ToDictionary(x => (string)x.ID, x => (string)x.PName);

                    foreach (var l in ledgerData)
                    {
                        string recIdTrim = (l.RecipientID ?? "").Trim();
                        bool isGenericName = string.IsNullOrWhiteSpace(l.RecipientName) 
                            || l.RecipientName.Equals("Partner Organisation", StringComparison.OrdinalIgnoreCase) 
                            || l.RecipientName.Equals("Partner Branch", StringComparison.OrdinalIgnoreCase)
                            || l.RecipientName.Equals("Organisation", StringComparison.OrdinalIgnoreCase)
                            || l.RecipientName.Equals("Branch", StringComparison.OrdinalIgnoreCase);

                        if (isGenericName)
                        {
                            if ((l.RecipientType.Equals("Organisation", StringComparison.OrdinalIgnoreCase) || l.RecipientType.Equals("PartnerOrganisation", StringComparison.OrdinalIgnoreCase) || l.RecipientType.Equals("Partner Organisation", StringComparison.OrdinalIgnoreCase)) && orgs.ContainsKey(recIdTrim))
                            {
                                l.RecipientName = orgs[recIdTrim];
                            }
                            else if ((l.RecipientType.Equals("Branch", StringComparison.OrdinalIgnoreCase) || l.RecipientType.Equals("PartnerBranch", StringComparison.OrdinalIgnoreCase) || l.RecipientType.Equals("Partner Branch", StringComparison.OrdinalIgnoreCase)) && branches.ContainsKey(recIdTrim))
                            {
                                l.RecipientName = branches[recIdTrim];
                            }
                            else if (pwords.ContainsKey(recIdTrim))
                            {
                                l.RecipientName = pwords[recIdTrim];
                            }
                            else
                            {
                                l.RecipientName = $"{l.RecipientType} ({l.RecipientID})";
                            }
                        }
                    }
                }

                // ==================== TAB 1: SUMMARY ====================
                var wsSummary = workbook.Worksheets.Add("Summary");
                
                // Title Block
                wsSummary.Cell(1, 1).Value = $"Commission Month-End Summary Report - Period: {period}";
                wsSummary.Cell(1, 1).Style.Font.Bold = true;
                wsSummary.Cell(1, 1).Style.Font.FontSize = 14;
                wsSummary.Cell(1, 1).Style.Font.FontColor = XLColor.White;
                wsSummary.Cell(1, 1).Style.Fill.BackgroundColor = XLColor.FromHtml("#1F4E78"); // Deep Slate Blue
                wsSummary.Range(1, 1, 1, 7).Merge();

                // Headers
                string[] summaryHeaders = { "Recipient Type", "Name", "Total Deals Approved", "Total Monthly Turnover (ZAR)", "Standard Payout (ZAR)", "Bonus/Competition (ZAR)", "Final Total Payable (ZAR)" };
                for (int i = 0; i < summaryHeaders.Length; i++)
                {
                    var cell = wsSummary.Cell(2, i + 1);
                    cell.Value = summaryHeaders[i];
                    cell.Style.Font.Bold = true;
                    cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#D9E1F2"); // Light blue-gray
                    cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                }

                // Compile summary calculations
                var summaryRows = ledgerData
                    .GroupBy(l => new { 
                        RecipientID = (l.RecipientID ?? "").Trim(), 
                        RecipientName = string.IsNullOrWhiteSpace(l.RecipientName) || l.RecipientName == "Partner Organisation" || l.RecipientName == "Partner Branch" ? $"{l.RecipientType} ({l.RecipientID})" : l.RecipientName, 
                        l.RecipientType 
                    })
                    .Select(g => new
                    {
                        g.Key.RecipientType,
                        g.Key.RecipientName,
                        DealCount = g.Count(x => x.ApplicationID > 0), // exclude weekly wages flat entry
                        Turnover = g.Sum(x => x.DealTotalValue),
                        Standard = g.Sum(x => x.CalculatedPayout),
                        Bonus = g.Sum(x => x.BonusPayout),
                        Total = g.Sum(x => x.TotalPaid)
                    })
                    .OrderBy(s => s.RecipientType)
                    .ThenBy(s => s.RecipientName)
                    .ToList();

                int sRow = 3;
                foreach (var s in summaryRows)
                {
                    wsSummary.Cell(sRow, 1).Value = s.RecipientType;
                    wsSummary.Cell(sRow, 2).Value = s.RecipientName;
                    wsSummary.Cell(sRow, 3).Value = s.DealCount;
                    wsSummary.Cell(sRow, 4).Value = s.Turnover;
                    wsSummary.Cell(sRow, 4).Style.NumberFormat.Format = "R #,##0.00";
                    wsSummary.Cell(sRow, 5).Value = s.Standard;
                    wsSummary.Cell(sRow, 5).Style.NumberFormat.Format = "R #,##0.00";
                    wsSummary.Cell(sRow, 6).Value = s.Bonus;
                    wsSummary.Cell(sRow, 6).Style.NumberFormat.Format = "R #,##0.00";
                    wsSummary.Cell(sRow, 7).Value = s.Total;
                    wsSummary.Cell(sRow, 7).Style.NumberFormat.Format = "R #,##0.00";

                    for (int col = 1; col <= 7; col++)
                    {
                        wsSummary.Cell(sRow, col).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                    }
                    sRow++;
                }

                // Totals Row
                if (summaryRows.Any())
                {
                    wsSummary.Cell(sRow, 1).Value = "Totals";
                    wsSummary.Cell(sRow, 1).Style.Font.Bold = true;
                    wsSummary.Cell(sRow, 3).FormulaA1 = $"=SUM(C3:C{sRow - 1})";
                    wsSummary.Cell(sRow, 3).Style.Font.Bold = true;
                    wsSummary.Cell(sRow, 4).FormulaA1 = $"=SUM(D3:D{sRow - 1})";
                    wsSummary.Cell(sRow, 4).Style.Font.Bold = true;
                    wsSummary.Cell(sRow, 4).Style.NumberFormat.Format = "R #,##0.00";
                    wsSummary.Cell(sRow, 5).FormulaA1 = $"=SUM(E3:E{sRow - 1})";
                    wsSummary.Cell(sRow, 5).Style.Font.Bold = true;
                    wsSummary.Cell(sRow, 5).Style.NumberFormat.Format = "R #,##0.00";
                    wsSummary.Cell(sRow, 6).FormulaA1 = $"=SUM(F3:F{sRow - 1})";
                    wsSummary.Cell(sRow, 6).Style.Font.Bold = true;
                    wsSummary.Cell(sRow, 6).Style.NumberFormat.Format = "R #,##0.00";
                    wsSummary.Cell(sRow, 7).FormulaA1 = $"=SUM(G3:G{sRow - 1})";
                    wsSummary.Cell(sRow, 7).Style.Font.Bold = true;
                    wsSummary.Cell(sRow, 7).Style.NumberFormat.Format = "R #,##0.00";

                    wsSummary.Range(sRow, 1, sRow, 2).Merge();

                    for (int col = 1; col <= 7; col++)
                    {
                        wsSummary.Cell(sRow, col).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                        wsSummary.Cell(sRow, col).Style.Fill.BackgroundColor = XLColor.FromHtml("#F2F2F2");
                    }
                }

                wsSummary.Columns(1, 7).AdjustToContents();

                // ==================== TAB 2: DETAILED LEDGER ====================
                var wsDetails = workbook.Worksheets.Add("Detailed Ledger");
                
                // Title Block
                wsDetails.Cell(1, 1).Value = $"Commission Detailed Audit Trail - Period: {period}";
                wsDetails.Cell(1, 1).Style.Font.Bold = true;
                wsDetails.Cell(1, 1).Style.Font.FontSize = 14;
                wsDetails.Cell(1, 1).Style.Font.FontColor = XLColor.White;
                wsDetails.Cell(1, 1).Style.Fill.BackgroundColor = XLColor.FromHtml("#1F4E78");
                wsDetails.Range(1, 1, 1, 9).Merge();

                // Headers
                string[] detailsHeaders = { "Deal ID", "Date Finalized", "Recipient Name", "Type", "Goods Condition", "Principal Sum (ZAR)", "Rule Applied", "Payout Amount (ZAR)", "Bonus Payout (ZAR)" };
                for (int i = 0; i < detailsHeaders.Length; i++)
                {
                    var cell = wsDetails.Cell(2, i + 1);
                    cell.Value = detailsHeaders[i];
                    cell.Style.Font.Bold = true;
                    cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#D9E1F2");
                    cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                }

                int dRow = 3;
                foreach (var d in ledgerData)
                {
                    wsDetails.Cell(dRow, 1).Value = d.ApplicationID == 0 ? "WAGES" : d.ApplicationID.ToString();
                    wsDetails.Cell(dRow, 2).Value = d.FinalizedAt?.ToString("yyyy-MM-dd HH:mm") ?? d.CalculatedAt.ToString("yyyy-MM-dd HH:mm");
                    wsDetails.Cell(dRow, 3).Value = d.RecipientName;
                    wsDetails.Cell(dRow, 4).Value = d.RecipientType;
                    wsDetails.Cell(dRow, 5).Value = d.ApplicationID == 0 ? "-" : (d.HasGoods ? $"With Goods (ZAR {d.GoodsAmount:F2})" : "No Goods");
                    wsDetails.Cell(dRow, 6).Value = d.DealTotalValue;
                    wsDetails.Cell(dRow, 6).Style.NumberFormat.Format = "R #,##0.00";
                    wsDetails.Cell(dRow, 7).Value = d.RuleApplied;
                    wsDetails.Cell(dRow, 8).Value = d.CalculatedPayout;
                    wsDetails.Cell(dRow, 8).Style.NumberFormat.Format = "R #,##0.00";
                    wsDetails.Cell(dRow, 9).Value = d.BonusPayout;
                    wsDetails.Cell(dRow, 9).Style.NumberFormat.Format = "R #,##0.00";

                    for (int col = 1; col <= 9; col++)
                    {
                        wsDetails.Cell(dRow, col).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                    }
                    dRow++;
                }

                wsDetails.Columns(1, 9).AdjustToContents();

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    return stream.ToArray();
                }
            }
        }

        #endregion
    }
}
