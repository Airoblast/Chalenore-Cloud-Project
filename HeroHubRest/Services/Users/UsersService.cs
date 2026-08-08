using HeroHubRest.Classes;
using HeroHubRest.Interfaces.Users;
using System.Data.SqlClient;
using HeroHubRest.Classes;
using SharedModels.DTO;
using SharedModels.DTO.Dealers;
using System.Data;
using Microsoft.AspNetCore.Http;

namespace HeroHubRest.Services.Users
{
    public class UsersService : IUsersInterface
    {
        private readonly clsDatabase _db;
        private readonly IServiceProvider _serviceProvider;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public UsersService(clsDatabase db, IServiceProvider serviceProvider, IHttpContextAccessor httpContextAccessor)
        {
            _db = db;
            _serviceProvider = serviceProvider;
            _httpContextAccessor = httpContextAccessor;
        }
        public async Task<List<dto_AllUsers>> GetAllUsersAsync()
        {
            var users = new List<dto_AllUsers>();

            string sqlQuery = @"
                WITH UserBase AS (
                    SELECT
                        ID, PName, Email, Role, Platform, RepID, DealerID, ConsultentID, IsSubRep, Contact, PartnerOrganisationID, PartnerBranchID, RepCode, DeviceID,
                        COALESCE(NULLIF(RepID, ''), NULLIF(DealerID, ''), NULLIF(ConsultentID, '')) AS Dealer_Code,
                        CASE
                            WHEN (RepID IS NOT NULL AND RepID <> '') THEN 'Rep'
                            WHEN (DealerID IS NOT NULL AND DealerID <> '') THEN 'Dealer'
                            WHEN (ConsultentID IS NOT NULL AND ConsultentID <> '') THEN 'Consultant'
                            ELSE 'Admin'
                        END AS AccountType,
                        isActive
                    FROM
                        PWords
                    WHERE
                        (Platform = 'HeroHub')
                ),
                Hierarchy AS (
                    SELECT 
                        u.ID,
                        -- Rep Resolution
                        CASE 
                            WHEN u.AccountType = 'Rep' THEN u.PName
                            WHEN u.AccountType = 'Dealer' THEN (SELECT TOP 1 p.PName FROM UserHierarchy h JOIN PWords p ON h.ParentID = p.ID WHERE h.ChildID = u.ID AND p.Role = 'Rep')
                            WHEN u.AccountType = 'Consultant' THEN (SELECT TOP 1 gp.PName FROM UserHierarchy h JOIN UserHierarchy gh ON h.ParentID = gh.ChildID JOIN PWords gp ON gh.ParentID = gp.ID WHERE h.ChildID = u.ID AND gp.Role = 'Rep')
                            ELSE 'Admin'
                        END AS RepName,
                        -- Dealer Resolution
                        CASE 
                            WHEN u.AccountType = 'Rep' THEN NULL
                            WHEN u.AccountType = 'Dealer' THEN u.PName
                            WHEN u.AccountType = 'Consultant' THEN (SELECT TOP 1 p.PName FROM UserHierarchy h JOIN PWords p ON h.ParentID = p.ID WHERE h.ChildID = u.ID AND p.Role = 'Dealer')
                            ELSE NULL
                        END AS DealerName
                    FROM UserBase u
                )
                SELECT 
                    u.*, h.RepName, h.DealerName
                FROM UserBase u
                JOIN Hierarchy h ON u.ID = h.ID";

            try
            {
                //clsDatabase _db = new clsDatabase();
                await using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();
                    await EnsureDeviceIDColumnExistsAsync(connection);
                    await using (var command = new SqlCommand(sqlQuery, connection))
                    {
                        await using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                users.Add(new dto_AllUsers
                                {
                                    UserID = reader["ID"]?.ToString(),
                                    PName = reader["PName"]?.ToString(),
                                    Email = reader["Email"]?.ToString(),
                                    Role = reader["Role"]?.ToString(),
                                    Active = reader["isActive"] is DBNull ? false : Convert.ToBoolean(reader["isActive"]),
                                    AccountType = reader["AccountType"]?.ToString(),
                                    Platform = reader["Platform"]?.ToString(),
                                    RepID = reader["RepID"]?.ToString(),
                                    RepName = reader["RepName"]?.ToString(),
                                    DealerID = reader["DealerID"]?.ToString(),
                                    DealerName = reader["DealerName"]?.ToString(),
                                    ConsultentID = reader["ConsultentID"]?.ToString(),
                                    IsSubRep = reader["IsSubRep"] is DBNull ? false : Convert.ToBoolean(reader["IsSubRep"]),
                                    ContactPerson = reader["Contact"]?.ToString(),
                                    DealerCode = reader["Dealer_Code"]?.ToString(),
                                    PartnerOrganisationID = reader["PartnerOrganisationID"]?.ToString(),
                                    PartnerBranchID = reader["PartnerBranchID"]?.ToString(),
                                    RepCode = reader["RepCode"]?.ToString(),
                                    DeviceID = reader["DeviceID"]?.ToString()
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // In a real application, you would log this error and handle it appropriately.
                Console.WriteLine($"An error occurred in UserService: {ex.Message}");
                throw; // Re-throw the exception to be handled by the controller
            }

            return users;
        }

        public async Task<UserProfileDto> GetUserProfileAsync(string userId)
        {
            UserProfileDto userProfile = null;
            string sql = @"
            SELECT ID, PName, Email, CellNo, BankName, BankAccNo, AccountName, BranchCode, RepID, DealerID, ConsultentID, IsSubRep, Role, Platform, Address, Address1, Address2, Address3, City, PostalCode, Tel, Fax, Dlr_Type_HFO, Min_Score, Cell, Owner, Contact, ContactNo, OwnerCell, Owner_SA_ID, RepCode, Receive_WebApplications, PartnerOrganisationID, PartnerBranchID, GoodsCategoryID, isActive, DeviceID
            FROM PWords
            WHERE ID = @UserID AND (Platform = 'HeroHub')";

            //clsDatabase _db = new clsDatabase();
            await using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                await EnsureDeviceIDColumnExistsAsync(connection);
                using (var cmd = new SqlCommand(sql, connection))
                {
                    cmd.Parameters.AddWithValue("@UserID", userId);

                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            var bankAccNoValue = reader["BankAccNo"];
                            var branchCodeValue = reader["BranchCode"];
                            userProfile = new UserProfileDto
                            {
                                ID = reader["ID"].ToString(),
                                PName = reader["PName"].ToString(),
                                Email = reader["Email"].ToString(),
                                CellNo = reader["CellNo"].ToString(),
                                BankName = reader["BankName"].ToString(),
                                BankAccNo = bankAccNoValue != DBNull.Value ? (long?)Convert.ToInt64(bankAccNoValue) : null,
                                AccountName = reader["AccountName"].ToString(),
                                BranchCode = branchCodeValue != DBNull.Value ? (long?)Convert.ToInt64(branchCodeValue) : null,
                                RepID = reader["RepID"].ToString(),
                                DealerID = reader["DealerID"].ToString(),
                                ConsultentID = reader["ConsultentID"].ToString(),
                                Role = reader["Role"].ToString(),
                                Platform = reader["Platform"].ToString(),
                                Address = reader["Address"].ToString(),
                                Address1 = reader["Address1"].ToString(),
                                Address2 = reader["Address2"].ToString(),
                                Address3 = reader["Address3"].ToString(),
                                City = reader["City"].ToString(),
                                PostalCode = reader["PostalCode"].ToString(),
                                Tel = reader["Tel"].ToString(),
                                Fax = reader["Fax"].ToString(),
                                Dlr_Type_HFO = reader["Dlr_Type_HFO"].ToString(),
                                Min_Score = reader["Min_Score"] != DBNull.Value ? (decimal?)Convert.ToDecimal(reader["Min_Score"]) : null,
                                Cell = reader["Cell"].ToString(),
                                Owner = reader["Owner"].ToString(),
                                Contact = reader["Contact"].ToString(),
                                ContactNo = reader["ContactNo"].ToString(),
                                OwnerCell = reader["OwnerCell"].ToString(),
                                Owner_SA_ID = reader["Owner_SA_ID"].ToString(),
                                RepCode = reader["RepCode"]?.ToString(),
                                IsSubRep = reader["IsSubRep"] is DBNull ? false : Convert.ToBoolean(reader["IsSubRep"]),
                                ReceiveWebApplications = reader["Receive_WebApplications"] is DBNull ? false : Convert.ToBoolean(reader["Receive_WebApplications"]),
                                Active = reader["isActive"] is DBNull ? true : Convert.ToBoolean(reader["isActive"]),
                                PartnerOrganisationID = reader["PartnerOrganisationID"]?.ToString(),
                                PartnerBranchID = reader["PartnerBranchID"]?.ToString(),
                                GoodsCategoryID = reader["GoodsCategoryID"] is DBNull ? (int?)null : Convert.ToInt32(reader["GoodsCategoryID"]),
                                DeviceID = reader["DeviceID"]?.ToString()
                            };
                        }
                    }
                }
            }

            return userProfile;
        }



        public async Task<(string? Token, string? UserID)> AddUserProfileAsync(NewUserProfileDto profile)
        {
            string token = Guid.NewGuid().ToString();
            DateTime expiry = DateTime.Now.AddHours(24);

            string sql = @"INSERT INTO PWords
                         (PName, Email, CellNo, RepID, DealerID, ConsultentID, IsSubRep, ID, PWord, Platform, isActive, Role, ResetToken, ResetTokenExpiry, Address, Address1, Address2, Address3, City, PostalCode, Tel, Fax, Dlr_Type_HFO, Min_Score, Cell, Owner, Contact, ContactNo, OwnerCell, Owner_SA_ID, RepCode, Receive_WebApplications, PartnerOrganisationID, PartnerBranchID, DeviceID)
VALUES        (@Name,@Email,@CellNo,@RepID,@DealerID,@ConsultentID,@IsSubRep,@UserID, @Password, 'HeroHub', 'True', @Role, @ResetToken, @ResetTokenExpiry, @Address, @Address1, @Address2, @Address3, @City, @PostalCode, @Tel, @Fax, @Dlr_Type_HFO, @Min_Score, @Cell, @Owner, @Contact, @ContactNo, @OwnerCell, @Owner_SA_ID, @RepCode, @ReceiveWebApplications, @PartnerOrganisationID, @PartnerBranchID, @DeviceID)";


            //clsDatabase _db = new clsDatabase();
            string UserID = _db.Get_NextNo("Users", "U", 7);
            profile.ID = UserID; // Explicitly map the new ID back to the DTO
            profile.NewPassword = "NewUser";

            // Enforce role-specific ID isolation
            if (string.Equals(profile.Role, "Rep", StringComparison.OrdinalIgnoreCase))
            {
                profile.DealerID = null;
                profile.ConsultentID = null;
            }
            else if (string.Equals(profile.Role, "Dealer", StringComparison.OrdinalIgnoreCase))
            {
                profile.RepID = null;
                profile.ConsultentID = null;
            }
            else if (string.Equals(profile.Role, "Consultant", StringComparison.OrdinalIgnoreCase) || string.Equals(profile.Role, "Referrer", StringComparison.OrdinalIgnoreCase))
            {
                profile.RepID = null;
                profile.DealerID = null;
            }

            await using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                await EnsureDeviceIDColumnExistsAsync(connection);
                _db.SetAuditUser(connection);
                using (var cmd = new SqlCommand(sql, connection))
                {
                    cmd.Parameters.AddWithValue("@UserID", UserID);
                    cmd.Parameters.AddWithValue("@Name", profile.PName);
                    cmd.Parameters.AddWithValue("@Email", string.IsNullOrEmpty(profile.Email) ? (object)DBNull.Value : profile.Email);
                    cmd.Parameters.AddWithValue("@CellNo", string.IsNullOrEmpty(profile.CellNo) ? (object)DBNull.Value : profile.CellNo);
                    cmd.Parameters.AddWithValue("@Password", string.IsNullOrEmpty(profile.NewPassword) ? (object)DBNull.Value : profile.NewPassword);
                    // Use a conditional expression to handle null or empty values
                    cmd.Parameters.AddWithValue("@RepID", string.IsNullOrEmpty(profile.RepID) ? (object)DBNull.Value : profile.RepID);
                    cmd.Parameters.AddWithValue("@DealerID", string.IsNullOrEmpty(profile.DealerID) ? (object)DBNull.Value : profile.DealerID);
                    cmd.Parameters.AddWithValue("@ConsultentID", string.IsNullOrEmpty(profile.ConsultentID) ? (object)DBNull.Value : profile.ConsultentID);
                    cmd.Parameters.AddWithValue("@IsSubRep", profile.IsSubRep);
                    cmd.Parameters.AddWithValue("@Role", profile.Role);
                    cmd.Parameters.AddWithValue("@ResetToken", token);
                    cmd.Parameters.AddWithValue("@ResetTokenExpiry", expiry);
                    cmd.Parameters.AddWithValue("@Address", string.IsNullOrEmpty(profile.Address) ? (object)DBNull.Value : profile.Address);
                    cmd.Parameters.AddWithValue("@Address1", string.IsNullOrEmpty(profile.Address1) ? (object)DBNull.Value : profile.Address1);
                    cmd.Parameters.AddWithValue("@Address2", string.IsNullOrEmpty(profile.Address2) ? (object)DBNull.Value : profile.Address2);
                    cmd.Parameters.AddWithValue("@Address3", string.IsNullOrEmpty(profile.Address3) ? (object)DBNull.Value : profile.Address3);
                    cmd.Parameters.AddWithValue("@City", string.IsNullOrEmpty(profile.City) ? (object)DBNull.Value : profile.City);
                    cmd.Parameters.AddWithValue("@PostalCode", string.IsNullOrEmpty(profile.PostalCode) ? (object)DBNull.Value : profile.PostalCode);
                    cmd.Parameters.AddWithValue("@Tel", string.IsNullOrEmpty(profile.Tel) ? (object)DBNull.Value : profile.Tel);
                    cmd.Parameters.AddWithValue("@Fax", string.IsNullOrEmpty(profile.Fax) ? (object)DBNull.Value : profile.Fax);
                    cmd.Parameters.AddWithValue("@Dlr_Type_HFO", string.IsNullOrEmpty(profile.Dlr_Type_HFO) ? (object)DBNull.Value : profile.Dlr_Type_HFO);
                    cmd.Parameters.AddWithValue("@Min_Score", profile.Min_Score.HasValue ? (object)profile.Min_Score.Value : DBNull.Value);
                    cmd.Parameters.AddWithValue("@Cell", string.IsNullOrEmpty(profile.Cell) ? (object)DBNull.Value : profile.Cell);
                    cmd.Parameters.AddWithValue("@Owner", string.IsNullOrEmpty(profile.Owner) ? (object)DBNull.Value : profile.Owner);
                    cmd.Parameters.AddWithValue("@Contact", string.IsNullOrEmpty(profile.Contact) ? (object)DBNull.Value : profile.Contact);
                    cmd.Parameters.AddWithValue("@ContactNo", string.IsNullOrEmpty(profile.ContactNo) ? (object)DBNull.Value : profile.ContactNo);
                    cmd.Parameters.AddWithValue("@OwnerCell", string.IsNullOrEmpty(profile.OwnerCell) ? (object)DBNull.Value : profile.OwnerCell);
                    cmd.Parameters.AddWithValue("@Owner_SA_ID", string.IsNullOrEmpty(profile.Owner_SA_ID) ? (object)DBNull.Value : profile.Owner_SA_ID);
                    cmd.Parameters.AddWithValue("@RepCode", string.IsNullOrEmpty(profile.RepCode) ? (object)DBNull.Value : profile.RepCode);
                    cmd.Parameters.AddWithValue("@ReceiveWebApplications", false);
                    cmd.Parameters.AddWithValue("@PartnerOrganisationID", string.IsNullOrEmpty(profile.PartnerOrganisationID) ? (object)DBNull.Value : profile.PartnerOrganisationID);
                    cmd.Parameters.AddWithValue("@PartnerBranchID", string.IsNullOrEmpty(profile.PartnerBranchID) ? (object)DBNull.Value : profile.PartnerBranchID);
                    cmd.Parameters.AddWithValue("@DeviceID", string.IsNullOrEmpty(profile.DeviceID) ? (object)DBNull.Value : profile.DeviceID);


                    await cmd.ExecuteNonQueryAsync();

                    if (profile.SendNotification && !string.IsNullOrEmpty(profile.CellNo))
                    {
                        var appService = _serviceProvider.GetService(typeof(HeroHubRest.Interfaces.IApplicationsInterface)) as HeroHubRest.Interfaces.IApplicationsInterface;
                        if (appService != null)
                        {
                            await appService.SendApplicationNotification("0", "HUB APP Create Password", profile.CellNo, true, profile.PName, null, null, token);
                        }
                    }

                    // Insert into UserHierarchy if applicable (Primary Parent)
                    if (!string.IsNullOrEmpty(profile.ParentUserID))
                    {
                        string hierarchySql = @"
                        INSERT INTO UserHierarchy (ParentID, ChildID, RelationType, IsActive)
                        VALUES (@ParentID, @ChildID, @RelationType, 1)";

                        using (var hierarchyCmd = new SqlCommand(hierarchySql, connection))
                        {
                            hierarchyCmd.Parameters.AddWithValue("@ParentID", profile.ParentUserID);
                            hierarchyCmd.Parameters.AddWithValue("@ChildID", UserID);
                            hierarchyCmd.Parameters.AddWithValue("@RelationType", (profile.Role == "Consultant" || profile.Role == "Referrer") ? "Dealer_Consultant" : "Rep_Dealer");
                            await hierarchyCmd.ExecuteNonQueryAsync();
                        }
                    }

                    // Insert Optional Sub Rep for Dealers
                    if (!string.IsNullOrEmpty(profile.SubRepID) && profile.Role == "Dealer")
                    {
                        string subHierarchySql = @"
                        INSERT INTO UserHierarchy (ParentID, ChildID, RelationType, IsActive)
                        VALUES (@ParentID, @ChildID, @RelationType, 1)";

                        using (var subCmd = new SqlCommand(subHierarchySql, connection))
                        {
                            subCmd.Parameters.AddWithValue("@ParentID", profile.SubRepID);
                            subCmd.Parameters.AddWithValue("@ChildID", UserID);
                            subCmd.Parameters.AddWithValue("@RelationType", "Rep_Dealer"); // Sub Rep is also a Rep->Dealer relation
                            await subCmd.ExecuteNonQueryAsync();
                        }
                    }

                    return (token, UserID);
                }
            }
        }

        public async Task<bool> UpdateUserProfileAsync(UserProfileDto profile)
        {
            // Enforce role-specific ID isolation
            if (string.Equals(profile.Role, "Rep", StringComparison.OrdinalIgnoreCase))
            {
                profile.DealerID = null;
                profile.ConsultentID = null;
            }
            else if (string.Equals(profile.Role, "Dealer", StringComparison.OrdinalIgnoreCase))
            {
                profile.RepID = null;
                profile.ConsultentID = null;
            }
            else if (string.Equals(profile.Role, "Consultant", StringComparison.OrdinalIgnoreCase) || string.Equals(profile.Role, "Referrer", StringComparison.OrdinalIgnoreCase))
            {
                profile.RepID = null;
                profile.DealerID = null;
            }

            string sql = @"
            UPDATE PWords
            SET 
                PName = @Name, 
                Email = @Email, 
                CellNo = @CellNo, 
                BankName = @BankName, 
                BankAccNo = @BankAcc, 
                AccountName = @AccountName, 
                BranchCode = @BranchCode, 
                RepID = @RepID, 
                DealerID = @DealerID, 
                ConsultentID = @ConsultentID,
                Role = @Role,
                Address = @Address,
                Address1 = @Address1,
                Address2 = @Address2,
                Address3 = @Address3,
                City = @City,
                PostalCode = @PostalCode,
                Tel = @Tel,
                Fax = @Fax,
                Dlr_Type_HFO = @Dlr_Type_HFO,
                Min_Score = @Min_Score,
                Cell = @Cell,
                Owner = @Owner,
                Contact = @Contact,
                ContactNo = @ContactNo,
                OwnerCell = @OwnerCell,
                Owner_SA_ID = @Owner_SA_ID,
                IsSubRep = @IsSubRep,
                RepCode = @RepCode,
                Receive_WebApplications = @ReceiveWebApplications,
                PartnerOrganisationID = @PartnerOrganisationID,
                PartnerBranchID = @PartnerBranchID,
                GoodsCategoryID = @GoodsCategoryID,
                DeviceID = @DeviceID,
                isActive = @Active
            WHERE ID = @UserID";


            //clsDatabase _db = new clsDatabase();
            await using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                await EnsureDeviceIDColumnExistsAsync(connection);
                _db.SetAuditUser(connection);
                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        using (var cmd = new SqlCommand(sql, connection, transaction))
                        {
                            cmd.Parameters.AddWithValue("@UserID", profile.ID);
                            cmd.Parameters.AddWithValue("@Name", profile.PName);
                            cmd.Parameters.AddWithValue("@Email", string.IsNullOrEmpty(profile.Email) ? DBNull.Value : profile.Email);
                            cmd.Parameters.AddWithValue("@CellNo", string.IsNullOrEmpty(profile.CellNo) ? DBNull.Value : profile.CellNo);
                            cmd.Parameters.AddWithValue("@BankName", string.IsNullOrEmpty(profile.BankName) ? DBNull.Value : profile.BankName);
                            cmd.Parameters.AddWithValue("@AccountName", string.IsNullOrEmpty(profile.AccountName) ? DBNull.Value : profile.AccountName);
                            cmd.Parameters.AddWithValue("@RepID", string.IsNullOrEmpty(profile.RepID) ? (object)DBNull.Value : profile.RepID);
                            cmd.Parameters.AddWithValue("@DealerID", string.IsNullOrEmpty(profile.DealerID) ? (object)DBNull.Value : profile.DealerID);
                            cmd.Parameters.AddWithValue("@ConsultentID", string.IsNullOrEmpty(profile.ConsultentID) ? (object)DBNull.Value : profile.ConsultentID);
                            cmd.Parameters.AddWithValue("@Role", profile.Role ?? (object)DBNull.Value);
                            cmd.Parameters.AddWithValue("@Address", profile.Address ?? (object)DBNull.Value);
                            cmd.Parameters.AddWithValue("@Address1", profile.Address1 ?? (object)DBNull.Value);
                            cmd.Parameters.AddWithValue("@Address2", profile.Address2 ?? (object)DBNull.Value);
                            cmd.Parameters.AddWithValue("@Address3", profile.Address3 ?? (object)DBNull.Value);
                            cmd.Parameters.AddWithValue("@City", profile.City ?? (object)DBNull.Value);
                            cmd.Parameters.AddWithValue("@PostalCode", profile.PostalCode ?? (object)DBNull.Value);
                            cmd.Parameters.AddWithValue("@Tel", profile.Tel ?? (object)DBNull.Value);
                            cmd.Parameters.AddWithValue("@Fax", profile.Fax ?? (object)DBNull.Value);
                            cmd.Parameters.AddWithValue("@Dlr_Type_HFO", profile.Dlr_Type_HFO ?? (object)DBNull.Value);
                            cmd.Parameters.AddWithValue("@Min_Score", profile.Min_Score ?? (object)DBNull.Value);
                            cmd.Parameters.AddWithValue("@Cell", profile.Cell ?? (object)DBNull.Value);
                            cmd.Parameters.AddWithValue("@Owner", profile.Owner ?? (object)DBNull.Value);
                            cmd.Parameters.AddWithValue("@Contact", profile.Contact ?? (object)DBNull.Value);
                            cmd.Parameters.AddWithValue("@ContactNo", profile.ContactNo ?? (object)DBNull.Value);
                            cmd.Parameters.AddWithValue("@Owner_SA_ID", profile.Owner_SA_ID ?? (object)DBNull.Value);
                            cmd.Parameters.AddWithValue("@OwnerCell", profile.OwnerCell ?? (object)DBNull.Value);
                            cmd.Parameters.AddWithValue("@IsSubRep", profile.IsSubRep);
                            cmd.Parameters.AddWithValue("@RepCode", profile.RepCode ?? (object)DBNull.Value);
                            cmd.Parameters.AddWithValue("@ReceiveWebApplications", profile.ReceiveWebApplications);
                            cmd.Parameters.AddWithValue("@Active", profile.Active);
                            cmd.Parameters.AddWithValue("@PartnerOrganisationID", string.IsNullOrEmpty(profile.PartnerOrganisationID) ? (object)DBNull.Value : profile.PartnerOrganisationID);
                            cmd.Parameters.AddWithValue("@PartnerBranchID", string.IsNullOrEmpty(profile.PartnerBranchID) ? (object)DBNull.Value : profile.PartnerBranchID);
                            cmd.Parameters.AddWithValue("@GoodsCategoryID", (object)profile.GoodsCategoryID ?? DBNull.Value);
                            cmd.Parameters.AddWithValue("@DeviceID", string.IsNullOrEmpty(profile.DeviceID) ? (object)DBNull.Value : profile.DeviceID);


                            // Explicitly define the SQL type for numeric fields to ensure they are saved correctly
                            cmd.Parameters.Add("@BankAcc", SqlDbType.BigInt).Value = (object)profile.BankAccNo ?? DBNull.Value;
                            cmd.Parameters.Add("@BranchCode", SqlDbType.BigInt).Value = (object)profile.BranchCode ?? DBNull.Value;

                            await cmd.ExecuteNonQueryAsync();
                        }

                        // Update UserHierarchy (only if not self-update)
                        bool shouldUpdateHierarchy = true;
                        var httpContext = _httpContextAccessor.HttpContext;
                        if (httpContext != null)
                        {
                            var loggedInUserId = httpContext.User?.FindFirst("UserID")?.Value;
                            if (!string.IsNullOrEmpty(loggedInUserId) && string.Equals(profile.ID, loggedInUserId, StringComparison.OrdinalIgnoreCase))
                            {
                                shouldUpdateHierarchy = false;
                            }
                        }

                        bool hasManualParent = (profile.Role == "User" && !string.IsNullOrEmpty(profile.ConsultentID))
                            || ((profile.Role == "Consultant" || profile.Role == "Referrer") && (!string.IsNullOrEmpty(profile.ParentUserID) || !string.IsNullOrEmpty(profile.DealerID)))
                            || ((profile.Role == "Dealer" || profile.Role == "BranchAdmin") && (!string.IsNullOrEmpty(profile.ParentUserID) || !string.IsNullOrEmpty(profile.RepID)));

                        if (shouldUpdateHierarchy && hasManualParent)
                        {
                            // Delete old manual relationships where this user is the child (do not touch partner network relations)
                            string deleteSql = "DELETE FROM UserHierarchy WHERE ChildID = @ChildID AND RelationType NOT IN ('Rep-BranchAdmin', 'BranchAdmin-Consultant', 'OrgAdmin-Member')";
                            using (var deleteCmd = new SqlCommand(deleteSql, connection, transaction))
                            {
                                deleteCmd.Parameters.AddWithValue("@ChildID", profile.ID);
                                await deleteCmd.ExecuteNonQueryAsync();
                            }

                            // Then insert or update the parent relationships idempotently
                            string insertSql = @"
                                IF NOT EXISTS (SELECT 1 FROM UserHierarchy WHERE ParentID = @ParentID AND ChildID = @ChildID)
                                BEGIN
                                    INSERT INTO UserHierarchy (ParentID, ChildID, RelationType, IsActive) VALUES (@ParentID, @ChildID, @RelationType, 1);
                                END
                                ELSE
                                BEGIN
                                    UPDATE UserHierarchy SET RelationType = @RelationType, IsActive = 1 WHERE ParentID = @ParentID AND ChildID = @ChildID;
                                END";

                            // Insert Primary Parent depending on constraints (similar to AddUserLogic)
                            if (profile.Role == "User" && !string.IsNullOrEmpty(profile.ConsultentID))
                            {
                                using (var cmd = new SqlCommand(insertSql, connection, transaction))
                                {
                                    cmd.Parameters.AddWithValue("@ParentID", profile.ConsultentID);
                                    cmd.Parameters.AddWithValue("@ChildID", profile.ID);
                                    cmd.Parameters.AddWithValue("@RelationType", "Consultant_User");
                                    await cmd.ExecuteNonQueryAsync();
                                }
                            }
                            else if ((profile.Role == "Consultant" || profile.Role == "Referrer") && (!string.IsNullOrEmpty(profile.ParentUserID) || !string.IsNullOrEmpty(profile.DealerID)))
                            {
                                string parentIdToSave = profile.ParentUserID;
                                if (string.IsNullOrEmpty(parentIdToSave) && !string.IsNullOrEmpty(profile.DealerID))
                                {
                                    using (var lookupCmd = new SqlCommand("SELECT TOP 1 ID FROM PWords WHERE DealerID = @DlrCode AND (Role = 'Dealer' OR Role = 'BranchAdmin')", connection, transaction))
                                    {
                                        lookupCmd.Parameters.AddWithValue("@DlrCode", profile.DealerID);
                                        var res = await lookupCmd.ExecuteScalarAsync();
                                        if (res != null && res != DBNull.Value) parentIdToSave = res.ToString();
                                    }
                                }

                                if (!string.IsNullOrEmpty(parentIdToSave))
                                {
                                    using (var cmd = new SqlCommand(insertSql, connection, transaction))
                                    {
                                        cmd.Parameters.AddWithValue("@ParentID", parentIdToSave);
                                        cmd.Parameters.AddWithValue("@ChildID", profile.ID);
                                        cmd.Parameters.AddWithValue("@RelationType", "Dealer_Consultant");
                                        await cmd.ExecuteNonQueryAsync();
                                    }
                                }
                            }
                            else if ((profile.Role == "Dealer" || profile.Role == "BranchAdmin") && (!string.IsNullOrEmpty(profile.ParentUserID) || !string.IsNullOrEmpty(profile.RepID)))
                            {
                                string parentIdToSave = profile.ParentUserID;
                                if (string.IsNullOrEmpty(parentIdToSave) && !string.IsNullOrEmpty(profile.RepID))
                                {
                                    using (var lookupCmd = new SqlCommand("SELECT TOP 1 ID FROM PWords WHERE (RepID = @RepCode OR RepCode = @RepCode) AND Role = 'Rep'", connection, transaction))
                                    {
                                        lookupCmd.Parameters.AddWithValue("@RepCode", profile.RepID);
                                        var res = await lookupCmd.ExecuteScalarAsync();
                                        if (res != null && res != DBNull.Value) parentIdToSave = res.ToString();
                                    }
                                }

                                if (!string.IsNullOrEmpty(parentIdToSave))
                                {
                                    using (var cmd = new SqlCommand(insertSql, connection, transaction))
                                    {
                                        cmd.Parameters.AddWithValue("@ParentID", parentIdToSave);
                                        cmd.Parameters.AddWithValue("@ChildID", profile.ID);
                                        cmd.Parameters.AddWithValue("@RelationType", "Rep_Dealer");
                                        await cmd.ExecuteNonQueryAsync();
                                    }
                                }
                            }

                            // Handle Optional Secondary Parent: Sub-Rep assigning Dealer
                            if (profile.Role == "Dealer" && !string.IsNullOrEmpty(profile.SubRepID))
                            {
                                using (var cmd = new SqlCommand(insertSql, connection, transaction))
                                {
                                    cmd.Parameters.AddWithValue("@ParentID", profile.SubRepID);
                                    cmd.Parameters.AddWithValue("@ChildID", profile.ID);
                                    cmd.Parameters.AddWithValue("@RelationType", "Rep_Dealer");
                                    await cmd.ExecuteNonQueryAsync();
                                }
                            }

                            // Explicit ParentUserID override handling
                            if (!string.IsNullOrEmpty(profile.ParentUserID) && profile.Role != "Dealer" && profile.Role != "Consultant" && profile.Role != "Referrer" && profile.Role != "User")
                            {
                                using (var cmd = new SqlCommand(insertSql, connection, transaction))
                                {
                                    cmd.Parameters.AddWithValue("@ParentID", profile.ParentUserID);
                                    cmd.Parameters.AddWithValue("@ChildID", profile.ID);
                                    cmd.Parameters.AddWithValue("@RelationType", "Explicit");
                                    await cmd.ExecuteNonQueryAsync();
                                }
                            }
                        }

                        await transaction.CommitAsync();
                        return true;
                    }
                    catch (Exception ex)
                    {
                        await transaction.RollbackAsync();
                        Console.WriteLine($"Error updating user: {ex}");
                        throw new Exception($"Failed to update user in database: {ex.Message}", ex);
                    }
                }
            }
        }

        public async Task<bool> UpdateUserProfilePasswordAsync(string Password, UserProfileDto profile)
        {
            string sql = @"
            UPDATE PWords
            SET 
                PWord = @PWord
            WHERE ID = @UserID";
            Password = _db.CalculateMD5Hash(Password);
            //clsDatabase _db = new clsDatabase();
            await using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                using (var cmd = new SqlCommand(sql, connection))
                {
                    cmd.Parameters.AddWithValue("@PWord", Password);
                    cmd.Parameters.AddWithValue("@UserID", profile.ID);

                    await cmd.ExecuteNonQueryAsync();
                    return true;
                }
            }
        }

        public async Task<bool> ChangePasswordAsync(string userId, PasswordChangeDto passwordChange)
        {
            if (string.IsNullOrEmpty(userId) || passwordChange == null) return false;

            string currentPasswordHash = _db.CalculateMD5Hash(passwordChange.CurrentPassword);

            // 1. Verify current password
            string verifySql = "SELECT COUNT(1) FROM PWords WHERE ID = @UserID AND PWord = @CurrentPassword AND Platform = 'HeroHub'";
            
            await using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                using (var verifyCmd = new SqlCommand(verifySql, connection))
                {
                    verifyCmd.Parameters.AddWithValue("@UserID", userId);
                    verifyCmd.Parameters.AddWithValue("@CurrentPassword", currentPasswordHash);

                    var count = (int)await verifyCmd.ExecuteScalarAsync();
                    if (count == 0) return false; // Current password does not match
                }

                // 2. Update to new password
                string updateSql = "UPDATE PWords SET PWord = @NewPassword WHERE ID = @UserID";
                string newPasswordHash = _db.CalculateMD5Hash(passwordChange.NewPassword);

                using (var updateCmd = new SqlCommand(updateSql, connection))
                {
                    updateCmd.Parameters.AddWithValue("@UserID", userId);
                    updateCmd.Parameters.AddWithValue("@NewPassword", newPasswordHash);

                    int rowsAffected = await updateCmd.ExecuteNonQueryAsync();
                    return rowsAffected > 0;
                }
            }
        }

        public async Task<bool> ValidateResetTokenAsync(string token)
        {
            if (string.IsNullOrEmpty(token)) return false;

            string sql = @"
            SELECT COUNT(1) 
            FROM PWords 
            WHERE ResetToken = @Token AND ResetTokenExpiry >= @CurrentDate";

            await using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                using (var cmd = new SqlCommand(sql, connection))
                {
                    cmd.Parameters.AddWithValue("@Token", token);
                    cmd.Parameters.AddWithValue("@CurrentDate", DateTime.Now);

                    var count = (int)await cmd.ExecuteScalarAsync();
                    return count > 0;
                }
            }
        }

        public async Task<bool> ResetPasswordAsync(PasswordResetSubmitDto submitDto)
        {
            if (string.IsNullOrEmpty(submitDto.Token) || string.IsNullOrEmpty(submitDto.NewPassword)) return false;

            // Validate again just to be safe
            if (!await ValidateResetTokenAsync(submitDto.Token)) return false;

            string sql = @"
            UPDATE PWords
            SET 
                PWord = @PWord,
                ResetToken = NULL,
                ResetTokenExpiry = NULL
            WHERE ResetToken = @Token";

            string hashedPassword = _db.CalculateMD5Hash(submitDto.NewPassword);

            await using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                using (var cmd = new SqlCommand(sql, connection))
                {
                    cmd.Parameters.AddWithValue("@PWord", hashedPassword);
                    cmd.Parameters.AddWithValue("@Token", submitDto.Token);

                    int rowsAffected = await cmd.ExecuteNonQueryAsync();
                    return rowsAffected > 0;
                }
            }
        }

        public async Task<string?> GenerateResetTokenAsync(string userId)
        {
            if (string.IsNullOrEmpty(userId)) return null;

            string token = Guid.NewGuid().ToString();
            DateTime expiry = DateTime.Now.AddHours(24);

            string sql = @"
            UPDATE PWords
            SET 
                ResetToken = @Token,
                ResetTokenExpiry = @Expiry
            WHERE ID = @UserID";

            await using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                using (var cmd = new SqlCommand(sql, connection))
                {
                    cmd.Parameters.AddWithValue("@Token", token);
                    cmd.Parameters.AddWithValue("@Expiry", expiry);
                    cmd.Parameters.AddWithValue("@UserID", userId);

                    int rowsAffected = await cmd.ExecuteNonQueryAsync();
                    return rowsAffected > 0 ? token : null;
                }
            }
        }

        public async Task<bool> DisableUserAsync(string userId)
        {
            if (string.IsNullOrEmpty(userId)) return false;

            string sql = @"
            UPDATE PWords
            SET 
                isActive = 0
            WHERE ID = @UserID";

            await using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                using (var cmd = new SqlCommand(sql, connection))
                {
                    cmd.Parameters.AddWithValue("@UserID", userId);

                    int rowsAffected = await cmd.ExecuteNonQueryAsync();
                    return rowsAffected > 0;
                }
            }
        }

        public async Task<bool> AddUserToHierarchyAsync(UserHierarchyRequestDto request)
        {
            if (string.IsNullOrEmpty(request.ParentID) || string.IsNullOrEmpty(request.ChildID)) return false;

            string sql = @"
            IF NOT EXISTS (SELECT 1 FROM UserHierarchy WHERE ParentID = @ParentID AND ChildID = @ChildID)
            BEGIN
                INSERT INTO UserHierarchy (ParentID, ChildID, RelationType, IsActive)
                VALUES (@ParentID, @ChildID, @RelationType, 1)
            END";

            await using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                _db.SetAuditUser(connection);
                using (var cmd = new SqlCommand(sql, connection))
                {
                    cmd.Parameters.AddWithValue("@ParentID", request.ParentID);
                    cmd.Parameters.AddWithValue("@ChildID", request.ChildID);
                    cmd.Parameters.AddWithValue("@RelationType", string.IsNullOrEmpty(request.RelationType) ? (object)DBNull.Value : request.RelationType);

                    int rowsAffected = await cmd.ExecuteNonQueryAsync();
                    return rowsAffected > 0;
                }
            }
        }

        public async Task<bool> RemoveUserFromHierarchyAsync(string parentId, string childId)
        {
            if (string.IsNullOrEmpty(parentId) || string.IsNullOrEmpty(childId)) return false;

            string sql = @"
            DELETE FROM UserHierarchy 
            WHERE ParentID = @ParentID AND ChildID = @ChildID";

            await using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                _db.SetAuditUser(connection);
                using (var cmd = new SqlCommand(sql, connection))
                {
                    cmd.Parameters.AddWithValue("@ParentID", parentId);
                    cmd.Parameters.AddWithValue("@ChildID", childId);

                    int rowsAffected = await cmd.ExecuteNonQueryAsync();
                    return rowsAffected > 0;
                }
            }
        }

        public async Task<List<HierarchyNodeDto>> GetUserHierarchyAsync(string userId, bool getChildren = true)
        {
            var nodes = new List<HierarchyNodeDto>();
            string sql = "";

            if (getChildren)
            {
                sql = @"
                SELECT c.ID, c.PName, c.Role, c.Email, c.CellNo, h.RelationType,
                       COALESCE(NULLIF(c.DealerID, ''), NULLIF(c.ConsultentID, ''), NULLIF(c.RepID, ''), '') AS CodeID
                FROM UserHierarchy h
                INNER JOIN PWords c ON h.ChildID = c.ID
                WHERE h.ParentID = @UserID AND h.IsActive = 1";
            }
            else
            {
                sql = @"
                SELECT p.ID, p.PName, p.Role, p.Email, p.CellNo, h.RelationType,
                       COALESCE(NULLIF(p.DealerID, ''), NULLIF(p.ConsultentID, ''), NULLIF(p.RepID, ''), '') AS CodeID
                FROM UserHierarchy h
                INNER JOIN PWords p ON h.ParentID = p.ID
                WHERE h.ChildID = @UserID AND h.IsActive = 1";
            }

            await using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                using (var cmd = new SqlCommand(sql, connection))
                {
                    cmd.Parameters.AddWithValue("@UserID", userId);

                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            nodes.Add(new HierarchyNodeDto
                            {
                                UserID = reader["ID"]?.ToString() ?? "",
                                PName = reader["PName"]?.ToString() ?? "",
                                Role = reader["Role"]?.ToString() ?? "",
                                Email = reader["Email"]?.ToString() ?? "",
                                CellNo = reader["CellNo"]?.ToString() ?? "",
                                RelationType = reader["RelationType"]?.ToString() ?? "",
                                CodeID = reader["CodeID"]?.ToString() ?? ""
                            });
                        }
                    }
                }
            }
            return nodes;
        }

        public async Task<HierarchyMapDto?> GetHierarchyMapAsync(string userId)
        {
            if (string.IsNullOrEmpty(userId)) return null;

            HierarchyMapDto? map = null;

            string sql = @"
            WITH UserHierarchyPaths AS (
                SELECT 
                    ID AS StartUserID,
                    ID AS CurrentUserID,
                    PName AS CurrentName,
                    Role AS CurrentRole,
                    0 AS Level
                FROM dbo.PWords
                WHERE ID = @UserID
                
                UNION ALL
                
                SELECT 
                    uhp.StartUserID,
                    parent.ID AS CurrentUserID,
                    parent.PName AS CurrentName,
                    parent.Role AS CurrentRole,
                    uhp.Level + 1 AS Level
                FROM UserHierarchyPaths uhp
                INNER JOIN dbo.UserHierarchy uh ON uhp.CurrentUserID = uh.ChildID
                INNER JOIN dbo.PWords parent ON uh.ParentID = parent.ID
                WHERE uhp.CurrentRole <> 'Rep' AND uhp.Level < 10
            ),
            HierarchyMap AS (
                SELECT 
                    StartUserID,
                    STRING_AGG(CASE WHEN CurrentRole = 'Rep' THEN CurrentUserID END, ', ') AS RepID,
                    STRING_AGG(CASE WHEN CurrentRole = 'Rep' THEN CurrentName END, ', ') AS RepName,
                    STRING_AGG(CASE WHEN CurrentRole = 'Dealer' THEN CurrentUserID END, ', ') AS DealerID,
                    STRING_AGG(CASE WHEN CurrentRole = 'Dealer' THEN CurrentName END, ', ') AS DealerName
                FROM (SELECT DISTINCT StartUserID, CurrentUserID, CurrentName, CurrentRole FROM UserHierarchyPaths) d
                GROUP BY StartUserID
            )
            SELECT StartUserID, RepID, RepName, DealerID, DealerName FROM HierarchyMap";

            await using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                using (var cmd = new SqlCommand(sql, connection))
                {
                    cmd.Parameters.AddWithValue("@UserID", userId);

                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            map = new HierarchyMapDto
                            {
                                StartUserID = reader["StartUserID"]?.ToString() ?? "",
                                RepID = reader["RepID"]?.ToString() ?? "",
                                RepName = reader["RepName"]?.ToString() ?? "",
                                DealerID = reader["DealerID"]?.ToString() ?? "",
                                DealerName = reader["DealerName"]?.ToString() ?? ""
                            };
                        }
                    }
                }
            }
            return map;
        }

        public async Task<string?> GetRepNameFromHierarchyAsync(string userId)
        {
            var map = await GetHierarchyMapAsync(userId);
            return map?.RepName;
        }

        public async Task<List<DealerDto>> GetHierarchyDealersAsync(string userId)
        {
            var dealers = new List<DealerDto>();
            string sql = @"
DECLARE @UserRole VARCHAR(50);
SELECT TOP 1 @UserRole = Role FROM PWords WHERE ID = @UserID;

IF @UserRole IN ('Admin', 'Support')
BEGIN
    SELECT DISTINCT 
        DealerID AS DealerCode, 
        PName AS DealerName
    FROM PWords
    WHERE 
        isActive = 1 
        AND (DealerID IS NOT NULL AND DealerID <> '')
        AND Platform = 'HeroHub'
    ORDER BY DealerName;
END
ELSE
BEGIN
    WITH RecursiveHierarchy AS (
        -- Start with children of the given UserID
        SELECT ChildID, RelationType
        FROM UserHierarchy
        WHERE ParentID = @UserID AND IsActive = 1

        UNION ALL

        -- Recursively find all descendants
        SELECT h.ChildID, h.RelationType
        FROM UserHierarchy h
        INNER JOIN RecursiveHierarchy rh ON h.ParentID = rh.ChildID
        WHERE h.IsActive = 1
    )
    SELECT DISTINCT 
        p.DealerID AS DealerCode, 
        p.PName AS DealerName
    FROM RecursiveHierarchy rh
    INNER JOIN PWords p ON rh.ChildID = p.ID
    WHERE 
        p.isActive = 1 
        AND (p.DealerID IS NOT NULL AND p.DealerID <> '')
        AND p.Platform = 'HeroHub'

    UNION

    -- Also include the user's own dealer code if they have one
    SELECT 
        DealerID AS DealerCode, 
        PName AS DealerName
    FROM PWords
    WHERE ID = @UserID 
        AND isActive = 1 
        AND (DealerID IS NOT NULL AND DealerID <> '')
        AND Platform = 'HeroHub'

    ORDER BY DealerName;
END";

            await using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                using (var cmd = new SqlCommand(sql, connection))
                {
                    cmd.Parameters.AddWithValue("@UserID", userId);

                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            dealers.Add(new DealerDto
                            {
                                DealerCode = reader["DealerCode"]?.ToString() ?? "",
                                DealerName = reader["DealerName"]?.ToString() ?? ""
                            });
                        }
                    }
                }
            }
            return dealers;
        }

        public async Task<string?> GetUserNameByRepCodeAsync(string repCode)
        {
            if (string.IsNullOrEmpty(repCode)) return null;

            string sql = "SELECT TOP 1 PName FROM PWords WHERE RepCode = @RepCode";

            await using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                using (var cmd = new SqlCommand(sql, connection))
                {
                    cmd.Parameters.AddWithValue("@RepCode", repCode);
                    var result = await cmd.ExecuteScalarAsync();
                    return result?.ToString();
                }
            }
        }

        public async Task<List<dto_AllUsers>> CheckCodeExistsAsync(string code, string? excludeUserId)
        {
            var users = new List<dto_AllUsers>();
            string sql = @"
                SELECT ID, PName, Email, CellNo, ActiveRepresentative
                FROM vw_DealerCodes
                WHERE ActiveRepresentative = @Code AND (@ExcludeUserID IS NULL OR ID <> @ExcludeUserID)";

            await using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                using (var cmd = new SqlCommand(sql, connection))
                {
                    cmd.Parameters.AddWithValue("@Code", code ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@ExcludeUserID", string.IsNullOrEmpty(excludeUserId) ? DBNull.Value : excludeUserId);

                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            users.Add(new dto_AllUsers
                            {
                                UserID = reader["ID"]?.ToString() ?? "",
                                PName = reader["PName"]?.ToString() ?? "",
                                Email = reader["Email"]?.ToString() ?? "",
                                CellNo = reader["CellNo"]?.ToString() ?? "",
                                DealerCode = reader["ActiveRepresentative"]?.ToString() ?? ""
                            });
                        }
                    }
                }
            }
            return users;
        }

        public async Task<List<RepMonitoringAccountDto>> GetAssignedAccountsAsync(string repUserId, bool missingCommentsOnly)
        {
            var accounts = new List<RepMonitoringAccountDto>();
            
            await using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                
                // 1. Fetch user's role
                string role = "";
                string roleSql = "SELECT Role FROM PWords WHERE ID = @UserID AND Platform = 'HeroHub'";
                using (var roleCmd = new SqlCommand(roleSql, connection))
                {
                    roleCmd.Parameters.AddWithValue("@UserID", repUserId);
                    var roleResult = await roleCmd.ExecuteScalarAsync();
                    role = roleResult?.ToString() ?? "";
                }

                bool isAdmin = role.Equals("Admin", StringComparison.OrdinalIgnoreCase);

                // 2. Select appropriate query
                string sql = "";
                if (isAdmin)
                {
                    sql = @"
                        WITH UserBase AS (
                            SELECT
                                ID, PName, Email, Role, Platform, RepID, DealerID, ConsultentID, IsSubRep,ContactNo as CellNo, Contact, ContactNo,
                                COALESCE(NULLIF(RepID, ''), NULLIF(DealerID, ''), NULLIF(ConsultentID, '')) AS Dealer_Code,
                                CASE
                                    WHEN (RepID IS NOT NULL AND RepID <> '') THEN 'Rep'
                                    WHEN (DealerID IS NOT NULL AND DealerID <> '') THEN 'Dealer'
                                    WHEN (ConsultentID IS NOT NULL AND ConsultentID <> '') THEN 'Consultant'
                                    ELSE 'Admin'
                                END AS AccountType,
                                isActive
                            FROM
                                PWords
                            WHERE
                                (Platform = 'HeroHub') AND isActive = 1
                        ),
                        Hierarchy AS (
                            SELECT 
                                u.ID,
                                -- Rep Resolution
                                CASE 
                                    WHEN u.AccountType = 'Rep' THEN u.PName
                                    WHEN u.AccountType = 'Dealer' THEN (SELECT TOP 1 p.PName FROM UserHierarchy h JOIN PWords p ON h.ParentID = p.ID WHERE h.ChildID = u.ID AND p.Role = 'Rep')
                                    WHEN u.AccountType = 'Consultant' THEN (SELECT TOP 1 gp.PName FROM UserHierarchy h JOIN UserHierarchy gh ON h.ParentID = gh.ChildID JOIN PWords gp ON gh.ParentID = gp.ID WHERE h.ChildID = u.ID AND gp.Role = 'Rep')
                                    ELSE 'Admin'
                                END AS RepName,
                                -- Dealer Resolution
                                CASE 
                                    WHEN u.AccountType = 'Rep' THEN NULL
                                    WHEN u.AccountType = 'Dealer' THEN u.PName
                                    WHEN u.AccountType = 'Consultant' THEN (SELECT TOP 1 p.PName FROM UserHierarchy h JOIN PWords p ON h.ParentID = p.ID WHERE h.ChildID = u.ID AND p.Role = 'Dealer')
                                    ELSE NULL
                                END AS DealerName
                            FROM UserBase u
                        )
                        SELECT DISTINCT
                            u.ID AS UserID,
                            u.PName,
                            u.Role,
                            u.Email,
                            u.CellNo,
                            u.Contact,
                            u.ContactNo,
                            u.Dealer_Code AS DealerCode,
                            (SELECT TOP 1 parent.PName 
                             FROM UserHierarchy uh_parent 
                             INNER JOIN PWords parent ON uh_parent.ParentID = parent.ID 
                             WHERE uh_parent.ChildID = u.ID AND uh_parent.IsActive = 1) AS ParentName,
                            h.RepName,
                            h.DealerName,
                            CASE 
                                WHEN EXISTS (
                                    SELECT 1 
                                    FROM RepComments rc 
                                    WHERE rc.AccountUserId = u.ID AND rc.MonthEndValue IS NULL
                                ) THEN CAST(1 AS BIT)
                                ELSE CAST(0 AS BIT)
                            END AS HasActiveComment
                        FROM UserBase u
                        JOIN Hierarchy h ON u.ID = h.ID
                        WHERE 
                            u.Role IN ('Dealer', 'Consultant')
                            AND (@MissingCommentsOnly = 0 OR NOT EXISTS (
                                SELECT 1 
                                FROM RepComments rc 
                                WHERE rc.AccountUserId = u.ID AND rc.MonthEndValue IS NULL
                            ))
                        ORDER BY h.RepName, h.DealerName, u.PName";
                }
                else
                {
                    sql = @"
                        WITH RecursiveHierarchy AS (
                            -- Start with children of the given UserID (logged in Rep)
                            SELECT ChildID, RelationType
                            FROM UserHierarchy
                            WHERE ParentID = @RepUserID AND IsActive = 1

                            UNION ALL

                            -- Recursively find all descendants
                            SELECT h.ChildID, h.RelationType
                            FROM UserHierarchy h
                            INNER JOIN RecursiveHierarchy rh ON h.ParentID = rh.ChildID
                            WHERE h.IsActive = 1
                        ),
                        UserBase AS (
                            SELECT
                                ID, PName, Email, Role, Platform, RepID, DealerID, ConsultentID, IsSubRep,ContactNo as CellNo, Contact, ContactNo,
                                COALESCE(NULLIF(RepID, ''), NULLIF(DealerID, ''), NULLIF(ConsultentID, '')) AS Dealer_Code,
                                CASE
                                    WHEN (RepID IS NOT NULL AND RepID <> '') THEN 'Rep'
                                    WHEN (DealerID IS NOT NULL AND DealerID <> '') THEN 'Dealer'
                                    WHEN (ConsultentID IS NOT NULL AND ConsultentID <> '') THEN 'Consultant'
                                    ELSE 'Admin'
                                END AS AccountType,
                                isActive
                            FROM
                                PWords
                            WHERE
                                ID IN (SELECT ChildID FROM RecursiveHierarchy)
                                AND Platform = 'HeroHub' 
                                AND isActive = 1
                        ),
                        Hierarchy AS (
                            SELECT 
                                u.ID,
                                -- Rep Resolution
                                CASE 
                                    WHEN u.AccountType = 'Rep' THEN u.PName
                                    WHEN u.AccountType = 'Dealer' THEN (SELECT TOP 1 p.PName FROM UserHierarchy h JOIN PWords p ON h.ParentID = p.ID WHERE h.ChildID = u.ID AND p.Role = 'Rep')
                                    WHEN u.AccountType = 'Consultant' THEN (SELECT TOP 1 gp.PName FROM UserHierarchy h JOIN UserHierarchy gh ON h.ParentID = gh.ChildID JOIN PWords gp ON gh.ParentID = gp.ID WHERE h.ChildID = u.ID AND gp.Role = 'Rep')
                                    ELSE 'Admin'
                                END AS RepName,
                                -- Dealer Resolution
                                CASE 
                                    WHEN u.AccountType = 'Rep' THEN NULL
                                    WHEN u.AccountType = 'Dealer' THEN u.PName
                                    WHEN u.AccountType = 'Consultant' THEN (SELECT TOP 1 p.PName FROM UserHierarchy h JOIN PWords p ON h.ParentID = p.ID WHERE h.ChildID = u.ID AND p.Role = 'Dealer')
                                    ELSE NULL
                                END AS DealerName
                            FROM UserBase u
                        )
                        SELECT DISTINCT
                            u.ID AS UserID,
                            u.PName,
                            u.Role,
                            u.Email,
                            u.CellNo,
                            u.Contact,
                            u.ContactNo,
                            u.Dealer_Code AS DealerCode,
                            (SELECT TOP 1 parent.PName 
                             FROM UserHierarchy uh_parent 
                             INNER JOIN PWords parent ON uh_parent.ParentID = parent.ID 
                             WHERE uh_parent.ChildID = u.ID AND uh_parent.IsActive = 1) AS ParentName,
                            h.RepName,
                            h.DealerName,
                            CASE 
                                WHEN EXISTS (
                                    SELECT 1 
                                    FROM RepComments rc 
                                    WHERE rc.AccountUserId = u.ID AND rc.MonthEndValue IS NULL
                                ) THEN CAST(1 AS BIT)
                                ELSE CAST(0 AS BIT)
                            END AS HasActiveComment
                        FROM UserBase u
                        JOIN Hierarchy h ON u.ID = h.ID
                        WHERE 
                            u.Role IN ('Dealer', 'Consultant')
                            AND (@MissingCommentsOnly = 0 OR NOT EXISTS (
                                SELECT 1 
                                FROM RepComments rc 
                                WHERE rc.AccountUserId = u.ID AND rc.MonthEndValue IS NULL
                            ))
                        ORDER BY h.RepName, h.DealerName, u.PName";
                }

                using (var cmd = new SqlCommand(sql, connection))
                {
                    cmd.Parameters.AddWithValue("@RepUserID", repUserId);
                    cmd.Parameters.AddWithValue("@MissingCommentsOnly", missingCommentsOnly ? 1 : 0);

                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            accounts.Add(new RepMonitoringAccountDto
                            {
                                UserID = reader["UserID"]?.ToString() ?? "",
                                PName = reader["PName"]?.ToString() ?? "",
                                Role = reader["Role"]?.ToString() ?? "",
                                Email = reader["Email"]?.ToString() ?? "",
                                CellNo = reader["CellNo"]?.ToString() ?? "",
                                Contact = reader["Contact"]?.ToString() ?? "",
                                ContactNo = reader["ContactNo"]?.ToString() ?? "",
                                DealerCode = reader["DealerCode"]?.ToString(),
                                ParentName = reader["ParentName"]?.ToString(),
                                RepName = reader["RepName"]?.ToString(),
                                DealerName = reader["DealerName"]?.ToString(),
                                HasActiveComment = Convert.ToBoolean(reader["HasActiveComment"])
                            });
                        }
                    }
                }
            }
            return accounts;
        }

        public async Task<List<RepCommentDto>> GetCommentHistoryAsync(string accountUserId)
        {
            var comments = new List<RepCommentDto>();
            string sql = @"
                SELECT rc.Id, rc.RepUserId, r.PName AS RepName, rc.AccountUserId, rc.CommentText, rc.CreatedDate, rc.MonthEndValue
                FROM RepComments rc
                INNER JOIN PWords r ON rc.RepUserId = r.ID
                WHERE rc.AccountUserId = @AccountUserId
                ORDER BY rc.CreatedDate DESC";

            await using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                using (var cmd = new SqlCommand(sql, connection))
                {
                    cmd.Parameters.AddWithValue("@AccountUserId", accountUserId);

                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            comments.Add(new RepCommentDto
                            {
                                Id = Convert.ToInt32(reader["Id"]),
                                RepUserId = reader["RepUserId"]?.ToString() ?? "",
                                RepName = reader["RepName"]?.ToString() ?? "",
                                AccountUserId = reader["AccountUserId"]?.ToString() ?? "",
                                CommentText = reader["CommentText"]?.ToString() ?? "",
                                CreatedDate = Convert.ToDateTime(reader["CreatedDate"]),
                                MonthEndValue = reader["MonthEndValue"]?.ToString()
                            });
                        }
                    }
                }
            }
            return comments;
        }

        public async Task<bool> AddCommentAsync(RepCommentDto commentDto)
        {
            string sql = @"
                INSERT INTO RepComments (RepUserId, AccountUserId, CommentText, CreatedDate, MonthEndValue)
                VALUES (@RepUserId, @AccountUserId, @CommentText, GETDATE(), NULL)";

            await using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                using (var cmd = new SqlCommand(sql, connection))
                {
                    cmd.Parameters.AddWithValue("@RepUserId", commentDto.RepUserId);
                    cmd.Parameters.AddWithValue("@AccountUserId", commentDto.AccountUserId);
                    cmd.Parameters.AddWithValue("@CommentText", commentDto.CommentText);

                    int rows = await cmd.ExecuteNonQueryAsync();
                    return rows > 0;
                }
            }
        }

        public async Task<bool> ExecuteCommentsMonthEndAsync(string monthEnd)
        {
            if (string.IsNullOrEmpty(monthEnd))
            {
                monthEnd = DateTime.Now.ToString("MM-yyyy");
            }

            string sql = @"
                UPDATE RepComments
                SET MonthEndValue = @MonthEnd
                WHERE MonthEndValue IS NULL";

            await using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                using (var cmd = new SqlCommand(sql, connection))
                {
                    cmd.Parameters.AddWithValue("@MonthEnd", monthEnd);

                    int rows = await cmd.ExecuteNonQueryAsync();
                    return true;
                }
            }
        }

        private async Task EnsureDeviceIDColumnExistsAsync(SqlConnection connection, SqlTransaction transaction = null)
        {
            try
            {
                string sql = "IF COL_LENGTH('dbo.PWords', 'DeviceID') IS NULL ALTER TABLE [dbo].[PWords] ADD [DeviceID] NVARCHAR(50) NULL;";
                using (var cmd = new SqlCommand(sql, connection, transaction))
                {
                    await cmd.ExecuteNonQueryAsync();
                }
            }
            catch { }
        }
    }
}
