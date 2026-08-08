using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using SharedModels.Classes;
using SharedModels.DTO;
using SharedModels.DTO.Customer;
using SharedModels.DTO.Events;
using SMSWizardREST.Interfaces;

namespace SMSWizardREST.Services
{
    public class CustomersService : ICustomersInterface
    {
        private readonly clsDatabase_Shared _db = new clsDatabase_Shared();

        public async Task<ServiceResponse<dto_Customer>> GetCustomerByIdAsync(int customerId)
        {
            var response = new ServiceResponse<dto_Customer>();
            const string sql = "SELECT * FROM dbo.Customers WHERE CustomerID = @CustomerID";

            try
            {
                using (IDbConnection connection = new SqlConnection(_db.ConnectionString()))
                {
                    var customer = await connection.QueryFirstOrDefaultAsync<dto_Customer>(sql, new { CustomerID = customerId });
                    if (customer == null)
                    {
                        response.Success = false;
                        response.Message = "Customer not found.";
                    }
                    else
                    {
                        response.Success = true;
                        response.Data = customer;
                    }
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Database error: {ex.Message}";
            }

            return response;
        }

        public async Task<ServiceResponse<dto_Customer>> GetCustomerByIdNumberAsync(string idNumber)
        {
            var response = new ServiceResponse<dto_Customer>();
            idNumber = (idNumber ?? "").Trim();
            if (string.IsNullOrEmpty(idNumber))
            {
                response.Success = false;
                response.Message = "Invalid ID number.";
                return response;
            }

            const string selectSql = "SELECT * FROM dbo.Customers WHERE IDNumber = @IDNumber";

            try
            {
                using (IDbConnection connection = new SqlConnection(_db.ConnectionString()))
                {
                    var customer = await connection.QueryFirstOrDefaultAsync<dto_Customer>(selectSql, new { IDNumber = idNumber });
                    if (customer != null)
                    {
                        response.Success = true;
                        response.Data = customer;
                        return response;
                    }

                    // Auto-migrate if exists in legacy tables
                    const string appSql = "SELECT TOP 1 * FROM dbo.ApplicationData WHERE Id_number = @IDNumber ORDER BY DateApplyed DESC";
                    const string dataSql = "SELECT TOP 1 * FROM dbo.data WHERE ID_No = @IDNumber ORDER BY Date_Of_Score DESC";

                    var appData = await connection.QueryFirstOrDefaultAsync(appSql, new { IDNumber = idNumber });
                    var legacyData = await connection.QueryFirstOrDefaultAsync(dataSql, new { IDNumber = idNumber });

                    if (appData == null && legacyData == null)
                    {
                        response.Success = false;
                        response.Message = "Customer record not found.";
                        return response;
                    }

                    string firstName = "Unknown";
                    string surname = "Unknown";
                    DateTime? dob = null;
                    string? gender = null;
                    string? cell = null;
                    string? altCell = null;
                    string? email = null;
                    string? address = null;
                    string? town = null;
                    string? province = null;
                    string? employer = null;
                    decimal salary = 0;
                    string status = "Previous Customer";
                    string? consultant = null;

                    if (appData != null)
                    {
                        firstName = appData.Firstname1 ?? "Unknown";
                        surname = appData.Surname ?? "Unknown";
                        dob = appData.Date_of_birth;
                        gender = appData.Sex == "M" ? "Male" : appData.Sex == "F" ? "Female" : appData.Sex;
                        cell = appData.Phone_cell;
                        address = appData.Address1;
                        town = appData.Suburb;
                        province = appData.City;
                        salary = appData.Nettsalary != null ? Convert.ToDecimal(appData.Nettsalary) : 0m;
                        consultant = appData.CreatedByUserID;
                    }
                    else if (legacyData != null)
                    {
                        firstName = legacyData.Full_First_Name ?? legacyData.Name ?? "Unknown";
                        surname = legacyData.Surname ?? "Unknown";
                        dob = legacyData.BDay;
                        cell = legacyData.Cell;
                        altCell = legacyData.Tel_Home;
                        email = legacyData.Email;
                        address = legacyData.Street_Address;
                        employer = legacyData.Employer;
                        consultant = legacyData.SAccCode;
                        status = legacyData.GoodBad == "G" ? "Current Borrower" : legacyData.GoodBad == "B" ? "Fraud Flag" : "Previous Customer";
                    }

                    const string insertSql = @"
                        INSERT INTO dbo.Customers (
                            IDNumber, FirstName, Surname, DateOfBirth, Gender, NoOfDependants, MaritalStatus,
                            PrimaryCell, SecondaryCell, Email, PhysicalAddress, Town, Province,
                            Employer, EmploymentType, Occupation, Salary, EmploymentStartDate, Status,
                            AssignedConsultant, DateCreated, LastUpdated
                        )
                        VALUES (
                            @IDNumber, @FirstName, @Surname, @DateOfBirth, @Gender, 0, NULL,
                            @PrimaryCell, @SecondaryCell, @Email, @PhysicalAddress, @Town, @Province,
                            @Employer, NULL, NULL, @Salary, NULL, @Status,
                            @AssignedConsultant, GETDATE(), GETDATE()
                        );
                        SELECT SCOPE_IDENTITY();";

                    var customerId = await connection.ExecuteScalarAsync<int>(insertSql, new {
                        IDNumber = idNumber,
                        FirstName = firstName,
                        Surname = surname,
                        DateOfBirth = dob,
                        Gender = gender,
                        PrimaryCell = cell,
                        SecondaryCell = altCell,
                        Email = email,
                        PhysicalAddress = address,
                        Town = town,
                        Province = province,
                        Employer = employer,
                        Salary = salary,
                        Status = status,
                        AssignedConsultant = consultant
                    });

                    // Backfill CustomerID
                    await connection.ExecuteAsync("UPDATE dbo.ApplicationData SET CustomerID = @CustomerID WHERE Id_number = @IDNumber", new { CustomerID = customerId, IDNumber = idNumber });
                    await connection.ExecuteAsync("UPDATE dbo.data SET CustomerID = @CustomerID WHERE ID_No = @IDNumber", new { CustomerID = customerId, IDNumber = idNumber });

                    customer = await connection.QueryFirstOrDefaultAsync<dto_Customer>(selectSql, new { IDNumber = idNumber });
                    response.Success = true;
                    response.Data = customer;
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Database error during auto-migration: {ex.Message}";
            }

            return response;
        }

        public async Task<ServiceResponse<dto_Customer360Summary>> GetCustomer360SummaryAsync(int customerId)
        {
            var response = new ServiceResponse<dto_Customer360Summary>();
            
            const string customerSql = "SELECT * FROM dbo.Customers WHERE CustomerID = @CustomerID";
            const string dataSql = "SELECT COUNT(Acc) AS TotalLoans, SUM(ISNULL(Acc_Total, 0)) AS OutstandingBalance, SUM(ISNULL(Arrears, 0)) AS CurrentArrears FROM dbo.data WHERE CustomerID = @CustomerID";
            const string appSql = "SELECT COUNT(ApplicationID) FROM dbo.ApplicationData WHERE CustomerID = @CustomerID AND (Appr_Decl IS NULL OR Appr_Decl NOT IN ('A', 'D', 'C'))";
            
            try
            {
                using (IDbConnection connection = new SqlConnection(_db.ConnectionString()))
                {
                    var customer = await connection.QueryFirstOrDefaultAsync<dto_Customer>(customerSql, new { CustomerID = customerId });
                    if (customer == null)
                    {
                        response.Success = false;
                        response.Message = "Customer not found.";
                        return response;
                    }

                    var stats = await connection.QueryFirstOrDefaultAsync(dataSql, new { CustomerID = customerId });
                    int inProgressApps = await connection.ExecuteScalarAsync<int>(appSql, new { CustomerID = customerId });

                    var summary = new dto_Customer360Summary
                    {
                        Customer = customer,
                        TotalLoans = stats?.TotalLoans ?? 0,
                        OutstandingBalance = stats?.OutstandingBalance ?? 0m,
                        CurrentArrears = stats?.CurrentArrears ?? 0m,
                        InProgressApplicationsCount = inProgressApps,
                        IsFraudFlagged = string.Equals(customer.Status, "Fraud Flag", StringComparison.OrdinalIgnoreCase),
                        IsDoNotContact = string.Equals(customer.Status, "Do Not Contact", StringComparison.OrdinalIgnoreCase),
                        CurrentLeadStatus = customer.Status == "Active Lead" ? "Active" : "Inactive"
                    };

                    response.Success = true;
                    response.Data = summary;
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Database error: {ex.Message}";
            }

            return response;
        }

        public async Task<ServiceResponse<IEnumerable<dto_Customer>>> SearchCustomersAsync(string searchString)
        {
            var response = new ServiceResponse<IEnumerable<dto_Customer>>();
            const string sql = @"
                SELECT * FROM dbo.Customers 
                WHERE IDNumber LIKE @Query 
                   OR FirstName LIKE @Query 
                   OR Surname LIKE @Query 
                   OR PrimaryCell LIKE @Query";

            try
            {
                using (IDbConnection connection = new SqlConnection(_db.ConnectionString()))
                {
                    var query = $"%{searchString}%";
                    var results = await connection.QueryAsync<dto_Customer>(sql, new { Query = query });
                    response.Success = true;
                    response.Data = results;
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Database error: {ex.Message}";
            }

            return response;
        }

        public async Task<ServiceResponse<IEnumerable<dto_CustomerTimelineEvent>>> GetCustomerTimelineAsync(int customerId, string? category = null, string? importance = null)
        {
            var response = new ServiceResponse<IEnumerable<dto_CustomerTimelineEvent>>();
            
            const string idSql = "SELECT IDNumber FROM dbo.Customers WHERE CustomerID = @CustomerID";
            const string eventsSql = @"
                SELECT ID, ClientID, ApplicationID, EventDateTime, EventCode, Event, [User], Details, [Source]
                FROM dbo.SystemEvents 
                WHERE ClientID = @IDNumber
                ORDER BY EventDateTime DESC";

            try
            {
                using (IDbConnection connection = new SqlConnection(_db.ConnectionString()))
                {
                    string idNumber = await connection.ExecuteScalarAsync<string>(idSql, new { CustomerID = customerId });
                    if (string.IsNullOrEmpty(idNumber))
                    {
                        response.Success = false;
                        response.Message = "Customer ID number not found.";
                        return response;
                    }

                    var rawEvents = await connection.QueryAsync<dto_CustomerTimelineEvent>(eventsSql, new { IDNumber = idNumber });
                    
                    var timelineEvents = new List<dto_CustomerTimelineEvent>();
                    foreach (var evt in rawEvents)
                    {
                        var (cat, imp) = MapEventCode(evt.EventCode);
                        evt.Category = cat;
                        evt.Importance = imp;
                        
                        // Filter in-memory for simpler API logic
                        if (!string.IsNullOrEmpty(category) && !string.Equals(category, "All", StringComparison.OrdinalIgnoreCase) && !string.Equals(cat, category, StringComparison.OrdinalIgnoreCase))
                            continue;
                            
                        if (!string.IsNullOrEmpty(importance) && !string.Equals(importance, "All", StringComparison.OrdinalIgnoreCase) && !string.Equals(imp, importance, StringComparison.OrdinalIgnoreCase))
                            continue;

                        timelineEvents.Add(evt);
                    }

                    response.Success = true;
                    response.Data = timelineEvents;
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Database error: {ex.Message}";
            }

            return response;
        }

        public async Task<ServiceResponse<bool>> UpdateCustomerAsync(dto_Customer customer)
        {
            var response = new ServiceResponse<bool>();
            const string sql = @"
                UPDATE dbo.Customers
                SET FirstName = @FirstName,
                    Surname = @Surname,
                    DateOfBirth = @DateOfBirth,
                    Gender = @Gender,
                    NoOfDependants = @NoOfDependants,
                    MaritalStatus = @MaritalStatus,
                    PrimaryCell = @PrimaryCell,
                    SecondaryCell = @SecondaryCell,
                    Email = @Email,
                    PhysicalAddress = @PhysicalAddress,
                    Town = @Town,
                    Province = @Province,
                    Employer = @Employer,
                    EmploymentType = @EmploymentType,
                    Occupation = @Occupation,
                    Salary = @Salary,
                    EmploymentStartDate = @EmploymentStartDate,
                    Status = @Status,
                    PreferredContactMethod = @PreferredContactMethod,
                    PreferredContactTime = @PreferredContactTime,
                    PreferredLanguage = @PreferredLanguage,
                    AssignedConsultant = @AssignedConsultant,
                    LastUpdated = GETDATE()
                WHERE CustomerID = @CustomerID";

            try
            {
                using (IDbConnection connection = new SqlConnection(_db.ConnectionString()))
                {
                    int rows = await connection.ExecuteAsync(sql, customer);
                    if (rows > 0)
                    {
                        response.Success = true;
                        response.Data = true;
                        response.Message = "Customer updated successfully.";
                        
                        // Log custom event for Customer Update
                        try
                        {
                            var sysEvt = new SystemEventDto
                            {
                                ClientID = customer.IDNumber,
                                EventCode = "CONTACT_UPDATED",
                                Event = "Customer details updated via Customer 360",
                                User = "System",
                                Details = $"{{\"customer_id\": {customer.CustomerID}, \"updated_at\": \"{DateTime.Now:O}\"}}",
                                Source = "SMSWizardREST"
                            };
                            SystemEventLogger.Log(sysEvt);
                        }
                        catch { /* Fail silently to protect update operation */ }
                    }
                    else
                    {
                        response.Success = false;
                        response.Message = "Customer not found or no changes made.";
                    }
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Database error: {ex.Message}";
            }

            return response;
        }

        private static (string Category, string Importance) MapEventCode(string eventCode)
        {
            if (string.IsNullOrEmpty(eventCode)) return ("General", "Low");
            
            eventCode = eventCode.ToUpperInvariant();
            
            switch (eventCode)
            {
                // Sales
                case "LEAD_CREATED":
                case "LEAD_ASSIGNED":
                case "LEAD_CLOSED":
                case "CUST_INTERESTED":
                case "CUST_NOT_INTERESTED":
                    return ("Sales", "Medium");
                    
                // Applications
                case "QUICK_CHECK":
                    return ("Applications", "Medium");
                case "APP_STARTED":
                    return ("Applications", "Low");
                case "APP_SUBMITTED":
                case "DOCS_UPLOADED":
                    return ("Applications", "Medium");
                case "APP_CANCELLED":
                case "APP_DECLINED":
                    return ("Applications", "High");
                case "APP_APPROVED":
                    return ("Applications", "High");
                    
                // Vetting
                case "EMPLOYMENT_VERIFIED":
                case "INCOME_VERIFIED":
                    return ("Vetting", "Medium");
                case "OFFER_REVISED":
                case "MGR_OVERRIDE":
                    return ("Vetting", "High");
                case "FRAUD_ALERT":
                    return ("Vetting", "High");
                    
                // Lending
                case "LOAN_APPROVED":
                case "LOAN_PAID_OUT":
                case "TOPUP_LOAN":
                case "LOAN_SETTLED":
                    return ("Lending", "High");
                    
                // Finance
                case "PAYMENT_RECEIVED":
                    return ("Finance", "Medium");
                case "REFUND_PROCESSED":
                case "SETTLEMENT_QUOTE":
                    return ("Finance", "Medium");
                    
                // Collections
                case "PTP_CREATED":
                case "PAYMENT_ARRANGEMENT":
                    return ("Collections", "Medium");
                case "ATTORNEYS_HANDOVER":
                case "WRITE_OFF":
                    return ("Collections", "High");
                    
                // Customer updates
                case "CONTACT_UPDATED":
                case "EMPLOYER_CHANGED":
                case "ADDRESS_CHANGED":
                case "PREF_CONTACT_UPDATED":
                    return ("Customer Updates", "Low");
                    
                default:
                    return ("General", "Low");
            }
        }
    }
}
