using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using HeroHubRest.Classes;
using HeroHubRest.Interfaces.Partners;
using SharedModels.DTO;
using SharedModels.DTO.Partners;

namespace HeroHubRest.Services.Partners
{
    public class PartnersService : IPartnersService
    {
        private readonly clsDatabase _db;

        public PartnersService(clsDatabase db)
        {
            _db = db;
        }

        public async Task<ServiceResponse<List<PartnerOrganisationDto>>> GetOrganisationsAsync()
        {
            var response = new ServiceResponse<List<PartnerOrganisationDto>>();
            string sql = @"
                SELECT org.*, t.TypeName, gc.CategoryName AS GoodsCategoryName 
                FROM PartnerOrganisations org 
                LEFT JOIN PartnerTypes t ON org.TypeID = t.TypeID
                LEFT JOIN GoodsCategories gc ON org.GoodsCategoryID = gc.CategoryID
                ORDER BY org.OrgName ASC";

            try
            {
                using (IDbConnection conn = new SqlConnection(_db.ConnectionString()))
                {
                    var result = await conn.QueryAsync<PartnerOrganisationDto>(sql);
                    response.Data = result.ToList();
                    response.Success = true;
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error loading organizations: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<PartnerOrganisationDto>> GetOrganisationByIdAsync(int id)
        {
            var response = new ServiceResponse<PartnerOrganisationDto>();
            string sql = @"
                SELECT org.*, t.TypeName, gc.CategoryName AS GoodsCategoryName 
                FROM PartnerOrganisations org 
                LEFT JOIN PartnerTypes t ON org.TypeID = t.TypeID 
                LEFT JOIN GoodsCategories gc ON org.GoodsCategoryID = gc.CategoryID
                WHERE org.OrganisationID = @ID";

            try
            {
                using (IDbConnection conn = new SqlConnection(_db.ConnectionString()))
                {
                    var result = await conn.QueryFirstOrDefaultAsync<PartnerOrganisationDto>(sql, new { ID = id });
                    if (result != null)
                    {
                        response.Data = result;
                        response.Success = true;
                    }
                    else
                    {
                        response.Success = false;
                        response.Message = "Organization not found.";
                    }
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error loading organization: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<int>> CreateOrganisationAsync(PartnerOrganisationDto org, string user)
        {
            var response = new ServiceResponse<int>();
            string insertSql = @"
                INSERT INTO PartnerOrganisations (
                    OrgName, TypeID, RegistrationNumber, VATNumber, Industry, 
                    AgreementStatus, DateOnboarded, BankName, BankAccNo, AccountName, 
                    BranchCode, PaymentArrangement, IsActive, SendNotifications, Notes, GoodsCategoryID
                ) VALUES (
                    @OrgName, @TypeID, @RegistrationNumber, @VATNumber, @Industry, 
                    @AgreementStatus, GETDATE(), @BankName, @BankAccNo, @AccountName, 
                    @BranchCode, @PaymentArrangement, 1, @SendNotifications, @Notes, @GoodsCategoryID
                );
                SELECT CAST(SCOPE_IDENTITY() as int);";

            string timelineSql = @"
                INSERT INTO PartnerTimeline (OrganisationID, EventType, Description, ChangedBy, Timestamp)
                VALUES (@OrgID, 'Onboarded', 'Partner Organisation onboarding completed.', @User, GETDATE())";

            try
            {
                using (var conn = new SqlConnection(_db.ConnectionString()))
                {
                    await conn.OpenAsync();
                    using (var transaction = conn.BeginTransaction())
                    {
                        try
                        {
                            int newId = await conn.QuerySingleAsync<int>(insertSql, org, transaction);
                            await conn.ExecuteAsync(timelineSql, new { OrgID = newId, User = user }, transaction);
                            
                            transaction.Commit();
                            response.Data = newId;
                            response.Success = true;
                            response.Message = "Partner Organisation created successfully.";
                        }
                        catch
                        {
                            transaction.Rollback();
                            throw;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error creating organization: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<bool>> UpdateOrganisationAsync(PartnerOrganisationDto org, string user)
        {
            var response = new ServiceResponse<bool>();
            string selectSql = "SELECT AgreementStatus, BankAccNo FROM PartnerOrganisations WHERE OrganisationID = @OrganisationID";
            string updateSql = @"
                UPDATE PartnerOrganisations SET
                    OrgName = @OrgName,
                    TypeID = @TypeID,
                    RegistrationNumber = @RegistrationNumber,
                    VATNumber = @VATNumber,
                    Industry = @Industry,
                    AgreementStatus = @AgreementStatus,
                    BankName = @BankName,
                    BankAccNo = @BankAccNo,
                    AccountName = @AccountName,
                    BranchCode = @BranchCode,
                    PaymentArrangement = @PaymentArrangement,
                    IsActive = @IsActive,
                    SendNotifications = @SendNotifications,
                    Notes = @Notes,
                    GoodsCategoryID = @GoodsCategoryID
                WHERE OrganisationID = @OrganisationID";

            string timelineSql = @"
                INSERT INTO PartnerTimeline (OrganisationID, EventType, Description, ChangedBy, Timestamp)
                VALUES (@OrgID, @Type, @Desc, @User, GETDATE())";

            try
            {
                using (var conn = new SqlConnection(_db.ConnectionString()))
                {
                    await conn.OpenAsync();
                    var existing = await conn.QueryFirstOrDefaultAsync<dynamic>(selectSql, new { OrganisationID = org.OrganisationID });
                    
                    if (existing == null)
                    {
                        response.Success = false;
                        response.Message = "Organization not found.";
                        return response;
                    }

                    using (var transaction = conn.BeginTransaction())
                    {
                        try
                        {
                            await conn.ExecuteAsync(updateSql, org, transaction);

                            // Detect Status changes for timeline logging
                            if (existing.AgreementStatus != org.AgreementStatus)
                            {
                                await conn.ExecuteAsync(timelineSql, new { 
                                    OrgID = org.OrganisationID, 
                                    Type = "AgreementStatusChanged", 
                                    Desc = $"Agreement status changed from '{existing.AgreementStatus}' to '{org.AgreementStatus}'.",
                                    User = user 
                                }, transaction);
                            }

                            // Detect Banking changes
                            if (existing.BankAccNo != org.BankAccNo)
                            {
                                await conn.ExecuteAsync(timelineSql, new { 
                                    OrgID = org.OrganisationID, 
                                    Type = "BankingDetailsChanged", 
                                    Desc = "Corporate banking details updated.",
                                    User = user 
                                }, transaction);
                            }

                            transaction.Commit();
                            response.Data = true;
                            response.Success = true;
                            response.Message = "Partner Organisation updated successfully.";
                        }
                        catch
                        {
                            transaction.Rollback();
                            throw;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error updating organization: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<List<PartnerBranchDto>>> GetBranchesByOrgAsync(int orgId)
        {
            var response = new ServiceResponse<List<PartnerBranchDto>>();
            string sql = @"
                SELECT b.*, org.OrgName AS OrganisationName, gc.CategoryName AS GoodsCategoryName,
                       a.SalesRepUserID, a.SalesAreaID, r.PName AS SalesRepName
                FROM PartnerBranches b
                INNER JOIN PartnerOrganisations org ON b.OrganisationID = org.OrganisationID
                LEFT JOIN GoodsCategories gc ON b.GoodsCategoryID = gc.CategoryID
                LEFT JOIN PartnerBranchAssignments a ON b.BranchID = a.BranchID AND a.IsActive = 1
                LEFT JOIN PWords r ON a.SalesRepUserID = r.ID
                WHERE b.OrganisationID = @OrgID
                ORDER BY b.BranchName ASC";

            try
            {
                using (IDbConnection conn = new SqlConnection(_db.ConnectionString()))
                {
                    var result = await conn.QueryAsync<PartnerBranchDto>(sql, new { OrgID = orgId });
                    response.Data = result.ToList();
                    response.Success = true;
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error loading branches: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<List<PartnerBranchDto>>> GetAllBranchesAsync()
        {
            var response = new ServiceResponse<List<PartnerBranchDto>>();
            string sql = @"
                SELECT b.*, org.OrgName AS OrganisationName, gc.CategoryName AS GoodsCategoryName,
                       a.SalesRepUserID, a.SalesAreaID, r.PName AS SalesRepName
                FROM PartnerBranches b
                INNER JOIN PartnerOrganisations org ON b.OrganisationID = org.OrganisationID
                LEFT JOIN GoodsCategories gc ON b.GoodsCategoryID = gc.CategoryID
                LEFT JOIN PartnerBranchAssignments a ON b.BranchID = a.BranchID AND a.IsActive = 1
                LEFT JOIN PWords r ON a.SalesRepUserID = r.ID
                ORDER BY org.OrgName, b.BranchName ASC";

            try
            {
                using (IDbConnection conn = new SqlConnection(_db.ConnectionString()))
                {
                    var result = await conn.QueryAsync<PartnerBranchDto>(sql);
                    response.Data = result.ToList();
                    response.Success = true;
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error loading all branches: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<PartnerBranchDto>> GetBranchByIdAsync(int branchId)
        {
            var response = new ServiceResponse<PartnerBranchDto>();
            string sql = @"
                SELECT b.*, org.OrgName AS OrganisationName, gc.CategoryName AS GoodsCategoryName,
                       a.SalesRepUserID, a.SalesAreaID, r.PName AS SalesRepName
                FROM PartnerBranches b
                INNER JOIN PartnerOrganisations org ON b.OrganisationID = org.OrganisationID
                LEFT JOIN GoodsCategories gc ON b.GoodsCategoryID = gc.CategoryID
                LEFT JOIN PartnerBranchAssignments a ON b.BranchID = a.BranchID AND a.IsActive = 1
                LEFT JOIN PWords r ON a.SalesRepUserID = r.ID
                WHERE b.BranchID = @BranchID";

            try
            {
                using (IDbConnection conn = new SqlConnection(_db.ConnectionString()))
                {
                    var result = await conn.QueryFirstOrDefaultAsync<PartnerBranchDto>(sql, new { BranchID = branchId });
                    if (result != null)
                    {
                        response.Data = result;
                        response.Success = true;
                    }
                    else
                    {
                        response.Success = false;
                        response.Message = "Branch not found.";
                    }
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error loading branch: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<int>> CreateBranchAsync(PartnerBranchDto branch)
        {
            var response = new ServiceResponse<int>();
            string sql = @"
                INSERT INTO PartnerBranches (
                    OrganisationID, BranchName, PhysicalAddress, City, Province, PostalCode, IsActive, DateCreated, GoodsCategoryID
                ) VALUES (
                    @OrganisationID, @BranchName, @PhysicalAddress, @City, @Province, @PostalCode, 1, GETDATE(), @GoodsCategoryID
                );
                SELECT CAST(SCOPE_IDENTITY() as int);";

            string timelineSql = @"
                INSERT INTO PartnerTimeline (OrganisationID, EventType, Description, ChangedBy, Timestamp)
                VALUES (@OrgID, 'BranchAdded', @Desc, 'System', GETDATE())";

            try
            {
                using (var conn = new SqlConnection(_db.ConnectionString()))
                {
                    await conn.OpenAsync();
                    using (var transaction = conn.BeginTransaction())
                    {
                        try
                        {
                            int newId = await conn.QuerySingleAsync<int>(sql, branch, transaction);
                            await conn.ExecuteAsync(timelineSql, new { 
                                OrgID = branch.OrganisationID, 
                                Desc = $"New branch added: {branch.BranchName} (ID: {newId})." 
                            }, transaction);

                            transaction.Commit();
                            response.Data = newId;
                            response.Success = true;
                            response.Message = "Partner Branch created successfully.";
                        }
                        catch
                        {
                            transaction.Rollback();
                            throw;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error creating branch: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<bool>> UpdateBranchAsync(PartnerBranchDto branch)
        {
            var response = new ServiceResponse<bool>();
            string sql = @"
                UPDATE PartnerBranches SET
                    BranchName = @BranchName,
                    PhysicalAddress = @PhysicalAddress,
                    City = @City,
                    Province = @Province,
                    PostalCode = @PostalCode,
                    IsActive = @IsActive,
                    GoodsCategoryID = @GoodsCategoryID
                WHERE BranchID = @BranchID";

            try
            {
                using (IDbConnection conn = new SqlConnection(_db.ConnectionString()))
                {
                    int rows = await conn.ExecuteAsync(sql, branch);
                    response.Data = rows > 0;
                    response.Success = rows > 0;
                    response.Message = rows > 0 ? "Branch updated successfully." : "Branch not found.";
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error updating branch: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<bool>> DeleteBranchAsync(int branchId)
        {
            var response = new ServiceResponse<bool>();
            string selectSql = "SELECT OrganisationID, BranchName FROM PartnerBranches WHERE BranchID = @BranchID";
            string unlinkUsersSql = "UPDATE PWords SET PartnerBranchID = NULL WHERE PartnerBranchID = CAST(@BranchID AS VARCHAR(50))";
            string deleteBranchSql = "DELETE FROM PartnerBranches WHERE BranchID = @BranchID";
            string timelineSql = @"
                INSERT INTO PartnerTimeline (OrganisationID, EventType, Description, ChangedBy, Timestamp)
                VALUES (@OrgID, 'BranchDeleted', @Desc, 'System', GETDATE())";

            try
            {
                using (var conn = new SqlConnection(_db.ConnectionString()))
                {
                    await conn.OpenAsync();
                    var branch = await conn.QueryFirstOrDefaultAsync<dynamic>(selectSql, new { BranchID = branchId });
                    if (branch == null)
                    {
                        response.Success = false;
                        response.Message = "Branch not found.";
                        return response;
                    }

                    using (var transaction = conn.BeginTransaction())
                    {
                        try
                        {
                            // 1. Unlink users in PWords from this branch
                            await conn.ExecuteAsync(unlinkUsersSql, new { BranchID = branchId }, transaction);

                            // 2. Delete branch (FK ON DELETE CASCADE handles PartnerBranchAssignments)
                            int rows = await conn.ExecuteAsync(deleteBranchSql, new { BranchID = branchId }, transaction);

                            // 3. Log timeline event
                            await conn.ExecuteAsync(timelineSql, new { 
                                OrgID = (int)branch.OrganisationID, 
                                Desc = $"Branch deleted: {branch.BranchName} (ID: {branchId})." 
                            }, transaction);

                            transaction.Commit();
                            response.Data = rows > 0;
                            response.Success = rows > 0;
                            response.Message = "Partner Branch deleted successfully.";
                        }
                        catch
                        {
                            transaction.Rollback();
                            throw;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error deleting branch: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<bool>> AssignBranchAsync(PartnerBranchAssignmentDto assignment)
        {
            var response = new ServiceResponse<bool>();
            
            // Set all active mappings for this branch to inactive
            string deactivateSql = @"
                UPDATE PartnerBranchAssignments 
                SET IsActive = 0, EffectiveTo = GETDATE() 
                WHERE BranchID = @BranchID AND IsActive = 1";

            string insertSql = @"
                INSERT INTO PartnerBranchAssignments (
                    BranchID, SalesRepUserID, SalesAreaID, EffectiveFrom, IsActive
                ) VALUES (
                    @BranchID, @SalesRepUserID, @SalesAreaID, GETDATE(), 1
                )";

            string repNameSql = "SELECT PName FROM PWords WHERE ID = @SalesRepUserID";
            string branchNameSql = "SELECT b.BranchName, b.OrganisationID FROM PartnerBranches b WHERE b.BranchID = @BranchID";
            string timelineSql = @"
                INSERT INTO PartnerTimeline (OrganisationID, EventType, Description, ChangedBy, Timestamp)
                VALUES (@OrgID, 'BranchReassigned', @Desc, 'System', GETDATE())";

            try
            {
                using (var conn = new SqlConnection(_db.ConnectionString()))
                {
                    await conn.OpenAsync();
                    var branchInfo = await conn.QueryFirstOrDefaultAsync<dynamic>(branchNameSql, new { BranchID = assignment.BranchID });
                    var repName = await conn.QueryFirstOrDefaultAsync<string>(repNameSql, new { SalesRepUserID = assignment.SalesRepUserID });

                    if (branchInfo == null)
                    {
                        response.Success = false;
                        response.Message = "Branch not found.";
                        return response;
                    }

                    using (var transaction = conn.BeginTransaction())
                    {
                        try
                        {
                            await conn.ExecuteAsync(deactivateSql, new { BranchID = assignment.BranchID }, transaction);
                            await conn.ExecuteAsync(insertSql, assignment, transaction);
                            
                            // Log event in timeline
                            string desc = $"Branch '{branchInfo.BranchName}' assigned to Sales Rep '{repName}' in Area '{assignment.SalesAreaID}'.";
                            await conn.ExecuteAsync(timelineSql, new { 
                                OrgID = branchInfo.OrganisationID, 
                                Desc = desc 
                            }, transaction);

                            transaction.Commit();
                            response.Data = true;
                            response.Success = true;
                            response.Message = "Branch assigned to Sales Rep successfully.";
                        }
                        catch
                        {
                            transaction.Rollback();
                            throw;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error assigning branch: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<List<PartnerBranchAssignmentDto>>> GetBranchAssignmentsAsync(int branchId)
        {
            var response = new ServiceResponse<List<PartnerBranchAssignmentDto>>();
            string sql = @"
                SELECT a.*, b.BranchName, r.PName AS SalesRepName
                FROM PartnerBranchAssignments a
                INNER JOIN PartnerBranches b ON a.BranchID = b.BranchID
                INNER JOIN PWords r ON a.SalesRepUserID = r.ID
                WHERE a.BranchID = @BranchID
                ORDER BY a.EffectiveFrom DESC";

            try
            {
                using (IDbConnection conn = new SqlConnection(_db.ConnectionString()))
                {
                    var result = await conn.QueryAsync<PartnerBranchAssignmentDto>(sql, new { BranchID = branchId });
                    response.Data = result.ToList();
                    response.Success = true;
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error loading assignments: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<List<PartnerTypeDto>>> GetPartnerTypesAsync()
        {
            var response = new ServiceResponse<List<PartnerTypeDto>>();
            string sql = "SELECT * FROM PartnerTypes WHERE IsActive = 1 ORDER BY TypeName ASC";

            try
            {
                using (IDbConnection conn = new SqlConnection(_db.ConnectionString()))
                {
                    var result = await conn.QueryAsync<PartnerTypeDto>(sql);
                    response.Data = result.ToList();
                    response.Success = true;
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error loading partner types: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<Partner360Dto>> GetPartner360Async(int orgId)
        {
            var response = new ServiceResponse<Partner360Dto>();
            var model = new Partner360Dto();

            string orgSql = @"
                SELECT org.*, t.TypeName 
                FROM PartnerOrganisations org 
                LEFT JOIN PartnerTypes t ON org.TypeID = t.TypeID 
                WHERE org.OrganisationID = @ID";

            string timelineSql = @"
                SELECT * FROM PartnerTimeline 
                WHERE OrganisationID = @OrgID 
                ORDER BY Timestamp DESC";

            string appStatsSql = @"
                WITH OrgBranches AS (
                    SELECT CAST(BranchID AS VARCHAR(50)) AS BranchID FROM dbo.PartnerBranches WHERE OrganisationID = @OrgID
                ),
                OrgUsers AS (
                    SELECT ID, CAST(COALESCE(NULLIF(RepID, ''), NULLIF(DealerID, ''), NULLIF(ConsultentID, '')) AS VARCHAR(50)) AS ActiveCode
                    FROM dbo.PWords
                    WHERE PartnerOrganisationID = CAST(@OrgID AS VARCHAR(50)) 
                       OR PartnerBranchID IN (SELECT BranchID FROM OrgBranches)
                       OR ID IN (SELECT SalesRepUserID FROM dbo.PartnerBranchAssignments a INNER JOIN dbo.PartnerBranches b ON a.BranchID = b.BranchID WHERE b.OrganisationID = @OrgID)
                ),
                DescendantUsers AS (
                    SELECT ID FROM OrgUsers
                    UNION
                    SELECT uh.ChildID FROM dbo.UserHierarchy uh INNER JOIN OrgUsers ou ON uh.ParentID = ou.ID
                )
                SELECT 
                    COUNT(ad.ApplicationID) as TotalApplications,
                    SUM(CASE WHEN ad.Appr_Decl = 'A' THEN 1 ELSE 0 END) as Approved,
                    SUM(CASE WHEN ad.Appr_Decl = 'D' THEN 1 ELSE 0 END) as Declined,
                    SUM(CASE WHEN ad.Appr_Decl = 'C' THEN 1 ELSE 0 END) as Cancelled,
                    SUM(CASE WHEN ad.Appr_Decl IS NULL THEN 1 ELSE 0 END) as InProgress,
                    SUM(CASE WHEN ad.Appr_Decl = 'A' THEN ISNULL(ad.FinalLoanAmount, 0) ELSE 0 END) as TotalPaidOut
                FROM dbo.ApplicationData ad
                LEFT JOIN OrgUsers ou ON CAST(ad.Dealer_code AS VARCHAR(50)) = ou.ActiveCode OR ad.CreatedByUserID = ou.ID
                WHERE ad.Firstname1 <> 'Test'
                  AND (
                      ad.PartnerOrganisationID = CAST(@OrgID AS VARCHAR(50))
                      OR ad.PartnerBranchID IN (SELECT BranchID FROM OrgBranches)
                      OR ou.ID IS NOT NULL
                      OR ad.CreatedByUserID IN (SELECT ID FROM DescendantUsers)
                  )";

            string consultantsCountSql = @"
                WITH OrgBranches AS (
                    SELECT CAST(BranchID AS VARCHAR(50)) AS BranchID FROM dbo.PartnerBranches WHERE OrganisationID = @OrgID
                ),
                OrgUsers AS (
                    SELECT ID 
                    FROM dbo.PWords 
                    WHERE PartnerOrganisationID = CAST(@OrgID AS VARCHAR(50)) 
                       OR PartnerBranchID IN (SELECT BranchID FROM OrgBranches)
                       OR ID IN (SELECT SalesRepUserID FROM dbo.PartnerBranchAssignments a INNER JOIN dbo.PartnerBranches b ON a.BranchID = b.BranchID WHERE b.OrganisationID = @OrgID)
                )
                SELECT COUNT(DISTINCT cons.ID)
                FROM dbo.UserHierarchy uh
                INNER JOIN dbo.PWords cons ON uh.ChildID = cons.ID
                WHERE (uh.ParentID IN (SELECT ID FROM OrgUsers) OR cons.PartnerOrganisationID = CAST(@OrgID AS VARCHAR(50)))
                  AND (cons.Role = 'Consultant' OR (cons.ConsultentID IS NOT NULL AND TRIM(cons.ConsultentID) <> '' AND cons.Role <> 'Dealer'))
                  AND (cons.isActive = 1 OR cons.isActive IS NULL)";

            try
            {
                using (var conn = new SqlConnection(_db.ConnectionString()))
                {
                    // 1. Get Organisation
                    var org = await conn.QueryFirstOrDefaultAsync<PartnerOrganisationDto>(orgSql, new { ID = orgId });
                    if (org == null)
                    {
                        response.Success = false;
                        response.Message = "Partner Organisation not found.";
                        return response;
                    }
                    model.Organisation = org;

                    // 2. Get Branches
                    var branchesResp = await GetBranchesByOrgAsync(orgId);
                    if (branchesResp.Success)
                    {
                        model.Branches = branchesResp.Data;
                        model.TotalBranches = branchesResp.Data.Count;
                    }

                    // 3. Get Timeline
                    var timeline = await conn.QueryAsync<PartnerTimelineDto>(timelineSql, new { OrgID = orgId });
                    model.Timeline = timeline.ToList();

                    // 4. Get Consultant count
                    model.TotalConsultants = await conn.QueryFirstOrDefaultAsync<int>(consultantsCountSql, new { OrgID = orgId });

                    // 5. Get Application Stats
                    var appStats = await conn.QueryFirstOrDefaultAsync<dynamic>(appStatsSql, new { OrgID = orgId });
                    if (appStats != null)
                    {
                        model.TotalApplications = appStats.TotalApplications ?? 0;
                        model.ApprovedApplications = appStats.Approved ?? 0;
                        model.DeclinedApplications = appStats.Declined ?? 0;
                        model.CancelledApplications = appStats.Cancelled ?? 0;
                        model.InProgressApplications = appStats.InProgress ?? 0;
                        model.TotalLoanValuePaidOut = appStats.TotalPaidOut ?? 0m;
                    }

                    response.Data = model;
                    response.Success = true;
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error compiling Partner 360 data: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<bool>> CheckPartnerNotificationEnabledAsync(string? repId, string? dealerId, string? subRepId, string? userId)
        {
            var response = new ServiceResponse<bool> { Data = false, Success = true };

            List<string> userIds = new List<string>();
            if (!string.IsNullOrWhiteSpace(repId))
            {
                if (repId.Contains(",")) userIds.AddRange(repId.Split(',').Select(r => r.Trim()));
                else userIds.Add(repId.Trim());
            }
            if (!string.IsNullOrWhiteSpace(dealerId)) userIds.Add(dealerId.Trim());
            if (!string.IsNullOrWhiteSpace(subRepId)) userIds.Add(subRepId.Trim());
            if (!string.IsNullOrWhiteSpace(userId)) userIds.Add(userId.Trim());

            userIds = userIds.Where(id => !string.IsNullOrEmpty(id)).Distinct().ToList();
            if (!userIds.Any()) return response;

            string sql = @"
                SELECT TOP 1 po.SendNotifications
                FROM dbo.PartnerOrganisations po
                WHERE po.IsActive = 1 AND po.SendNotifications = 1
                AND (
                    CAST(po.OrganisationID AS VARCHAR(50)) IN (
                        SELECT PartnerOrganisationID FROM dbo.PWords WHERE ID IN @UserIDs AND PartnerOrganisationID IS NOT NULL AND PartnerOrganisationID <> ''
                    )
                    OR CAST(po.OrganisationID AS VARCHAR(50)) IN (
                        SELECT b.OrganisationID FROM dbo.PartnerBranches b
                        INNER JOIN dbo.PWords u ON u.PartnerBranchID = CAST(b.BranchID AS VARCHAR(50))
                        WHERE u.ID IN @UserIDs
                    )
                )";

            try
            {
                using (IDbConnection conn = new SqlConnection(_db.ConnectionString()))
                {
                    var isEnabled = await conn.QueryFirstOrDefaultAsync<bool?>(sql, new { UserIDs = userIds });
                    response.Data = isEnabled ?? false;
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error checking partner notification status: {ex.Message}";
            }

            return response;
        }
    }
}
