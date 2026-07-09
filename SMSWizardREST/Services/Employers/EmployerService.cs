using ClosedXML.Excel;
using Dapper;
using DataBase;
using Microsoft.Data.SqlClient;
using SharedModels.DTO;
using SMSWizardREST.DTO;
using SMSWizardREST.Interfaces.Employers;

namespace SMSWizardREST.Services.Employers
{
    public class EmployerService : IEmployerInterface
    {
        private readonly IConfiguration _configuration;

        public EmployerService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // --- EMPLOYER (PARENT) OPERATIONS ---

        public async Task<ServiceResponse<IEnumerable<EmployerDto>>> GetAllEmployersAsync()
        {
            clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<IEnumerable<EmployerDto>>();

            // 1. Fetch Employers, 2. Fetch Branches, 3. Fetch Contacts
            const string sql = @"
        SELECT * FROM App_Employers WHERE IsActive = 1 ORDER BY CompanyName;
        SELECT * FROM App_EmployerBranches ORDER BY BranchName;
        SELECT * FROM App_BranchHRContacts;";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();
                    using (var multi = await connection.QueryMultipleAsync(sql))
                    {
                        var employers = (await multi.ReadAsync<EmployerDto>()).ToList();
                        var branches = (await multi.ReadAsync<EmployerBranchDto>()).ToList();
                        var contacts = (await multi.ReadAsync<EmployerHRContactDto>()).ToList(); // <--- This line is key

                        // Map Contacts to Branches
                        foreach (var branch in branches)
                        {
                            branch.HRContacts = contacts.Where(c => c.BranchID == branch.BranchID).ToList();
                        }

                        // Map Branches to Employers
                        foreach (var emp in employers)
                        {
                            emp.Branches = branches.Where(b => b.EmployerID == emp.EmployerID).ToList();
                        }

                        response.Data = employers;
                        response.Success = true;
                    }
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error retrieving data: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<EmployerDto>> GetEmployerByIdAsync(int employerId)
        {
            clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<EmployerDto>();
            const string sql = @"
                SELECT * FROM App_Employers WHERE EmployerID = @EmployerID;
                SELECT * FROM App_EmployerBranches WHERE EmployerID = @EmployerID;";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();
                    using (var multi = await connection.QueryMultipleAsync(sql, new { EmployerID = employerId }))
                    {
                        var employer = await multi.ReadSingleOrDefaultAsync<EmployerDto>();
                        if (employer != null)
                        {
                            employer.Branches = (await multi.ReadAsync<EmployerBranchDto>()).ToList();
                            response.Data = employer;
                            response.Success = true;
                        }
                        else
                        {
                            response.Success = false;
                            response.Message = "Employer not found.";
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<int>> CreateEmployerAsync(EmployerDto employer)
        {
            clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<int>();
            const string sql = @"
                INSERT INTO App_Employers (CompanyName, HeadOfficePhone, HeadOfficeEmail, CreatedDate, IsActive)
                OUTPUT INSERTED.EmployerID
                VALUES (@CompanyName, @HeadOfficePhone, @HeadOfficeEmail, GETDATE(), 1)";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();
                    var newId = await connection.ExecuteScalarAsync<int>(sql, employer);
                    response.Data = newId;
                    response.Success = true;
                    response.Message = "Employer created successfully.";
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error creating employer: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<bool>> UpdateEmployerAsync(EmployerDto employer)
        {
            clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<bool>();
            const string sql = @"
                UPDATE App_Employers 
                SET CompanyName = @CompanyName, 
                    HeadOfficePhone = @HeadOfficePhone, 
                    HeadOfficeEmail = @HeadOfficeEmail,
                    IsActive = @IsActive
                WHERE EmployerID = @EmployerID";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();
                    var rows = await connection.ExecuteAsync(sql, employer);
                    if (rows > 0)
                    {
                        response.Success = true;
                        response.Data = true;
                        response.Message = "Employer updated successfully.";
                    }
                    else
                    {
                        response.Success = false;
                        response.Message = "Employer not found.";
                    }
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error updating employer: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<bool>> DeleteEmployerAsync(int employerId)
        {
            clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<bool>();
            // Soft delete as per best practice for parent entities, or strictly follow IsActive column
            const string sql = "UPDATE App_Employers SET IsActive = 0 WHERE EmployerID = @EmployerID";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();
                    var rows = await connection.ExecuteAsync(sql, new { EmployerID = employerId });
                    response.Success = rows > 0;
                    response.Message = rows > 0 ? "Employer deactivated." : "Employer not found.";
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error deleting employer: {ex.Message}";
            }
            return response;
        }

        // --- BRANCH (CHILD) OPERATIONS ---

        //public async Task<ServiceResponse<IEnumerable<EmployerBranchDto>>> GetBranchesByEmployerIdAsync(int employerId)
        //{
        //    clsDatabase _db = new clsDatabase();
        //    var response = new ServiceResponse<IEnumerable<EmployerBranchDto>>();
        //    const string sql = "SELECT * FROM App_EmployerBranches WHERE EmployerID = @EmployerID ORDER BY BranchName";

        //    try
        //    {
        //        using (var connection = new SqlConnection(_db.ConnectionString()))
        //        {
        //            await connection.OpenAsync();
        //            var result = await connection.QueryAsync<EmployerBranchDto>(sql, new { EmployerID = employerId });
        //            response.Data = result;
        //            response.Success = true;
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        response.Success = false;
        //        response.Message = $"Error retrieving branches: {ex.Message}";
        //    }
        //    return response;
        //}

        public async Task<ServiceResponse<int>> CreateBranchAsync(EmployerBranchDto branch)
        {
            clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<int>();

            // UPDATED SQL: Removed HR_ContactName, HR_ContactEmail, HR_ContactPhone
            const string sql = @"
                INSERT INTO App_EmployerBranches (
                    EmployerID, BranchName, AmplifinEmployerCode, 
                    Address_Line1, Address_City, Address_PostalCode, Address_Province,
                    GeneralBranchPhone, GeneralBranchEmail
                )
                OUTPUT INSERTED.BranchID
                VALUES (
                    @EmployerID, @BranchName, @AmplifinEmployerCode, 
                    @Address_Line1, @Address_City, @Address_PostalCode, @Address_Province,
                    @GeneralBranchPhone, @GeneralBranchEmail
                )";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();
                    var newId = await connection.ExecuteScalarAsync<int>(sql, branch);
                    response.Data = newId;
                    response.Success = true;
                    response.Message = "Branch created successfully.";
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error creating branch: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<bool>> UpdateBranchAsync(EmployerBranchDto branch)
        {
            clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<bool>();

            // UPDATED SQL: Removed HR_ContactName, HR_ContactEmail, HR_ContactPhone
            const string sql = @"
                UPDATE App_EmployerBranches SET
                    BranchName = @BranchName,
                    AmplifinEmployerCode = @AmplifinEmployerCode,
                    Address_Line1 = @Address_Line1,
                    Address_City = @Address_City,
                    Address_PostalCode = @Address_PostalCode,
                    Address_Province = @Address_Province,
                    GeneralBranchPhone = @GeneralBranchPhone,
                    GeneralBranchEmail = @GeneralBranchEmail
                WHERE BranchID = @BranchID";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();
                    var rows = await connection.ExecuteAsync(sql, branch);
                    if (rows > 0)
                    {
                        response.Success = true;
                        response.Data = true;
                        response.Message = "Branch updated successfully.";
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
                response.Message = $"Error updating branch: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<bool>> DeleteBranchAsync(int branchId)
        {
            clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<bool>();
            const string sql = "DELETE FROM App_EmployerBranches WHERE BranchID = @BranchID";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();
                    var rows = await connection.ExecuteAsync(sql, new { BranchID = branchId });
                    response.Success = rows > 0;
                    response.Message = rows > 0 ? "Branch deleted." : "Branch not found.";
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error deleting branch: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<IEnumerable<EmployerBranchDto>>> GetBranchesByEmployerIdAsync(int employerId)
        {
            clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<IEnumerable<EmployerBranchDto>>();

            // Fetch Branches AND Contacts
            const string sql = @"
                SELECT * FROM App_EmployerBranches WHERE EmployerID = @EmployerID ORDER BY BranchName;
                SELECT c.* FROM App_BranchHRContacts c
                INNER JOIN App_EmployerBranches b ON c.BranchID = b.BranchID
                WHERE b.EmployerID = @EmployerID";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();
                    using (var multi = await connection.QueryMultipleAsync(sql, new { EmployerID = employerId }))
                    {
                        var branches = (await multi.ReadAsync<EmployerBranchDto>()).ToList();
                        var contacts = (await multi.ReadAsync<EmployerHRContactDto>()).ToList();

                        // Map contacts to branches
                        foreach (var branch in branches)
                        {
                            branch.HRContacts = contacts.Where(c => c.BranchID == branch.BranchID).ToList();
                        }

                        response.Data = branches;
                        response.Success = true;
                    }
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error retrieving branches: {ex.Message}";
            }
            return response;
        }

        // --- NEW: Contact CRUD Operations ---

        public async Task<ServiceResponse<bool>> CreateContactAsync(EmployerHRContactDto contact)
        {
            clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<bool>();

            // UPDATED SQL: Added OUTPUT INSERTED.ContactID to capture the new ID
            const string sql = @"
        INSERT INTO App_BranchHRContacts (BranchID, FullName, JobTitle, EmailAddress, PhoneNumber, IsPrimary)
        OUTPUT INSERTED.ContactID
        VALUES (@BranchID, @FullName, @JobTitle, @EmailAddress, @PhoneNumber, @IsPrimary)";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();

                    // Changed to ExecuteScalarAsync to get the ID back
                    var newId = await connection.ExecuteScalarAsync<int>(sql, contact);

                    if (newId > 0)
                    {
                        response.Data = true;
                        response.Success = true;
                        // We add the ID to the message for debugging proof
                        response.Message = $"Contact added successfully with ID: {newId}";
                    }
                    else
                    {
                        response.Success = false;
                        response.Message = "Database executed but no ID was returned.";
                    }
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Data = false;
                response.Message = $"Error adding contact: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<bool>> UpdateContactAsync(EmployerHRContactDto contact)
        {
            clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<bool>();
            const string sql = @"
                UPDATE App_BranchHRContacts SET
                    FullName = @FullName,
                    JobTitle = @JobTitle,
                    EmailAddress = @EmailAddress,
                    PhoneNumber = @PhoneNumber,
                    IsPrimary = @IsPrimary
                WHERE ContactID = @ContactID";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();
                    var rows = await connection.ExecuteAsync(sql, contact);
                    response.Success = rows > 0;
                    response.Message = rows > 0 ? "Contact updated." : "Contact not found.";
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error updating contact: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<bool>> DeleteContactAsync(int contactId)
        {
            clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<bool>();
            const string sql = "DELETE FROM App_BranchHRContacts WHERE ContactID = @ContactID";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();
                    var rows = await connection.ExecuteAsync(sql, new { ContactID = contactId });
                    response.Success = rows > 0;
                    response.Message = rows > 0 ? "Contact deleted." : "Contact not found.";
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error deleting contact: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<bool>> ImportEmployersFromExcelAsync(Stream fileStream)
        {
            var response = new ServiceResponse<bool>();
            clsDatabase _db = new clsDatabase();

            try
            {
                using var workbook = new XLWorkbook(fileStream);
                var worksheet = workbook.Worksheet(1);
                var rows = worksheet.RangeUsed().RowsUsed().Skip(1); // Skip header

                using var connection = new SqlConnection(_db.ConnectionString());
                await connection.OpenAsync();

                // 1. Get existing employers to compare for fuzzy matching
                var existingEmployers = (await connection.QueryAsync<EmployerDto>(
                    "SELECT EmployerID, CompanyName FROM App_Employers")).ToList();

                foreach (var row in rows)
                {
                    string rawName = row.Cell(5).GetValue<string>().Trim(); // Employer Column
                    if (string.IsNullOrEmpty(rawName)) continue;

                    // --- FUZZY MATCHING LOGIC ---
                    // Find if a similar name exists (Threshold: 0.8 means 80% similar)
                    var matchedEmployer = existingEmployers
                        .Select(e => new { Employer = e, Similarity = CalculateSimilarity(e.CompanyName, rawName) })
                        .Where(x => x.Similarity > 0.8)
                        .OrderByDescending(x => x.Similarity)
                        .FirstOrDefault()?.Employer;

                    int employerId;

                    if (matchedEmployer != null)
                    {
                        employerId = matchedEmployer.EmployerID;
                    }
                    else
                    {
                        // Create New Employer
                        employerId = await connection.QuerySingleAsync<int>(
                            @"INSERT INTO App_Employers (CompanyName, CreatedDate, IsActive) 
                      VALUES (@Name, GETDATE(), 1); 
                      SELECT CAST(SCOPE_IDENTITY() as int);",
                            new { Name = rawName });

                        // Add to local list to prevent duplicates within the same upload
                        existingEmployers.Add(new EmployerDto { EmployerID = employerId, CompanyName = rawName });
                    }

                    // 2. Insert Branch
                    var branch = new EmployerBranchDto
                    {
                        EmployerID = employerId,
                        BranchName = row.Cell(8).GetValue<string>() + " Branch", // Add3
                        Address_Line1 = $"{row.Cell(6).GetValue<string>()} {row.Cell(7).GetValue<string>()}".Trim(),
                        Address_City = row.Cell(8).GetValue<string>(),
                        Address_PostalCode = row.Cell(10).GetValue<string>(),
                        Address_Province = row.Cell(9).GetValue<string>(),
                        GeneralBranchPhone = row.Cell(11).GetValue<string>()
                    };

                    int branchId = await connection.QuerySingleAsync<int>(
                        @"INSERT INTO App_EmployerBranches (EmployerID, BranchName, Address_Line1, Address_City, Address_PostalCode, Address_Province, GeneralBranchPhone)
                  VALUES (@EmployerID, @BranchName, @Address_Line1, @Address_City, @Address_PostalCode, @Address_Province, @GeneralBranchPhone);
                  SELECT CAST(SCOPE_IDENTITY() as int);", branch);

                    // 3. Insert HR Contact (if exists)
                    string contactName = row.Cell(13).GetValue<string>();
                    if (!string.IsNullOrEmpty(contactName))
                    {
                        await connection.ExecuteAsync(
                            @"INSERT INTO App_BranchHRContacts (BranchID, FullName, JobTitle, EmailAddress)
                      VALUES (@BranchID, @FullName, @Title, @EmailAddress)",
                            new
                            {
                                BranchID = branchId,
                                FullName = contactName,
                                Title = row.Cell(14).GetValue<string>(),
                                EmailAddress = row.Cell(12).GetValue<string>()
                            });
                    }
                }

                response.Success = true;
                response.Message = "Import completed with fuzzy matching active.";
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = ex.Message;
            }
            return response;
        }

        // Helper method for fuzzy matching (Levenshtein Distance)
        private double CalculateSimilarity(string source, string target)
        {
            if (string.IsNullOrEmpty(source) || string.IsNullOrEmpty(target)) return 0;
            source = source.ToLower(); target = target.ToLower();
            if (source == target) return 1.0;

            int stepsToSame = LevenshteinDistance(source, target);
            return 1.0 - ((double)stepsToSame / Math.Max(source.Length, target.Length));
        }

        private int LevenshteinDistance(string s, string t)
        {
            int n = s.Length, m = t.Length;
            int[,] d = new int[n + 1, m + 1];
            if (n == 0) return m;
            if (m == 0) return n;
            for (int i = 0; i <= n; d[i, 0] = i++) ;
            for (int j = 0; j <= m; d[0, j] = j++) ;
            for (int i = 1; i <= n; i++)
            {
                for (int j = 1; j <= m; j++)
                {
                    int cost = (t[j - 1] == s[i - 1]) ? 0 : 1;
                    d[i, j] = Math.Min(Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + cost);
                }
            }
            return d[n, m];
        }
    }
}
