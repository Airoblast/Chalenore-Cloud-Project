using Dapper;
using HeroHubRest.Classes;
using HeroHubRest.Interfaces.Dealer;
using System.Data.SqlClient;
using HeroHubRest.Classes;
using SharedModels.DTO;
using SharedModels.DTO.Dealers;
using System.Data;

namespace HeroHubRest.Services.Dealer
{
    public class DelaerService : IDealerService
    {
        private readonly clsDatabase _db;

        public DelaerService(clsDatabase db)
        {
            _db = db;
        }
        public async Task<ServiceResponse<DealerDto>> GetDealerByCodeAsync(string dealerCode)
        {
            //clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<DealerDto>();

            // Your requested SQL Query
            string sql = @"
                SELECT Line, SalesRep, DealerName, DealerCode, Dlr_Cnslt, No_Deals_Y_N, 
                       Lnkd_Cnslt_Cd_1, Lnkd_Cnslt_Cd_2, Lnkd_Cnslt_Cd_3, Address, 
                       Address1, Address2, Address3, City, PostalCode, Tel, Fax, 
                       Dlr_Type_HFO, Min_Score, Cell, Owner, Contact, ContactNo, 
                       Owner_SA_ID, Spivs, Allocation_C_M_S, Cnslt_Per, Str_Per, Basic_Amt
                FROM Dealers
                WHERE (DealerCode = @DealerCode)";

            try
            {
                using (IDbConnection connection = new SqlConnection(_db.ConnectionString()))
                {
                    // Dapper maps the columns to the DTO properties automatically
                    var result = await connection.QueryFirstOrDefaultAsync<DealerDto>(sql, new { DealerCode = dealerCode });

                    if (result != null)
                    {
                        response.Data = result;
                        response.Success = true;
                    }
                    else
                    {
                        response.Success = false;
                        response.Message = "Dealer not found.";
                    }
                }
                return response;
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error retrieving dealer: {ex.Message}";
                return response;
            }
        }

        public async Task<ServiceResponse<bool>> CreateDealerAsync(DealerDto dealer)
        {
            //clsDatabase _db = new clsDatabase();
            string sql = @"
                INSERT INTO Dealers (
                    SalesRep, DealerName, DealerCode, Dlr_Cnslt, No_Deals_Y_N, 
                    Lnkd_Cnslt_Cd_1, Lnkd_Cnslt_Cd_2, Lnkd_Cnslt_Cd_3, Address, 
                    Address1, Address2, Address3, City, PostalCode, Tel, Fax, 
                    Dlr_Type_HFO, Min_Score, Cell, Owner, Contact, ContactNo, 
                    Owner_SA_ID, Spivs, Allocation_C_M_S, Cnslt_Per, Str_Per, Basic_Amt
                ) VALUES (
                    @SalesRep, @DealerName, @DealerCode, @Dlr_Cnslt, @No_Deals_Y_N, 
                    @Lnkd_Cnslt_Cd_1, @Lnkd_Cnslt_Cd_2, @Lnkd_Cnslt_Cd_3, @Address, 
                    @Address1, @Address2, @Address3, @City, @PostalCode, @Tel, @Fax, 
                    @Dlr_Type_HFO, @Min_Score, @Cell, @Owner, @Contact, @ContactNo, 
                    @Owner_SA_ID, @Spivs, @Allocation_C_M_S, @Cnslt_Per, @Str_Per, @Basic_Amt
                )";

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                using (var command = new SqlCommand(sql, connection))
                {
                    AddDealerParameters(command, dealer); // Helper method to add params

                    await connection.OpenAsync();
                    try
                    {
                        int rowsAffected = await command.ExecuteNonQueryAsync();
                        return new ServiceResponse<bool>
                        {
                            Success = rowsAffected > 0,
                            Data = rowsAffected > 0,
                            Message = rowsAffected > 0 ? "Dealer created successfully." : "Failed to create dealer."
                        };
                    }
                    catch (Exception ex)
                    {
                        return new ServiceResponse<bool> { Success = false, Message = ex.Message };
                    }
                }
            }
        }

        public async Task<ServiceResponse<bool>> UpdateDealerAsync(DealerDto dealer)
        {
            //clsDatabase _db = new clsDatabase();
            string sql = @"
                UPDATE Dealers SET 
                    SalesRep = @SalesRep, DealerName = @DealerName, Dlr_Cnslt = @Dlr_Cnslt, 
                    No_Deals_Y_N = @No_Deals_Y_N, Lnkd_Cnslt_Cd_1 = @Lnkd_Cnslt_Cd_1, 
                    Lnkd_Cnslt_Cd_2 = @Lnkd_Cnslt_Cd_2, Lnkd_Cnslt_Cd_3 = @Lnkd_Cnslt_Cd_3, 
                    Address = @Address, Address1 = @Address1, Address2 = @Address2, 
                    Address3 = @Address3, City = @City, PostalCode = @PostalCode, 
                    Tel = @Tel, Fax = @Fax, Dlr_Type_HFO = @Dlr_Type_HFO, 
                    Min_Score = @Min_Score, Cell = @Cell, Owner = @Owner, 
                    Contact = @Contact, ContactNo = @ContactNo, Owner_SA_ID = @Owner_SA_ID, 
                    Spivs = @Spivs, Allocation_C_M_S = @Allocation_C_M_S, 
                    Cnslt_Per = @Cnslt_Per, Str_Per = @Str_Per, Basic_Amt = @Basic_Amt
                WHERE DealerCode = @DealerCode";

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                using (var command = new SqlCommand(sql, connection))
                {
                    AddDealerParameters(command, dealer);

                    await connection.OpenAsync();
                    try
                    {
                        int rowsAffected = await command.ExecuteNonQueryAsync();
                        return new ServiceResponse<bool>
                        {
                            Success = rowsAffected > 0,
                            Data = rowsAffected > 0,
                            Message = rowsAffected > 0 ? "Dealer updated successfully." : "Dealer not found."
                        };
                    }
                    catch (Exception ex)
                    {
                        return new ServiceResponse<bool> { Success = false, Message = ex.Message };
                    }
                }
            }
        }

        /// <summary>
        /// Helper method to map DealerDto properties to SQL parameters, handling DBNulls.
        /// </summary>
        private void AddDealerParameters(SqlCommand command, DealerDto dealer)
        {
            // Text Fields
            command.Parameters.AddWithValue("@DealerCode", (object)dealer.DealerCode ?? DBNull.Value);
            command.Parameters.AddWithValue("@SalesRep", (object)dealer.SalesRep ?? DBNull.Value);
            command.Parameters.AddWithValue("@DealerName", (object)dealer.DealerName ?? DBNull.Value);
            command.Parameters.AddWithValue("@Dlr_Cnslt", (object)dealer.Dlr_Cnslt ?? DBNull.Value);
            command.Parameters.AddWithValue("@No_Deals_Y_N", (object)dealer.No_Deals_Y_N ?? DBNull.Value);
            command.Parameters.AddWithValue("@Lnkd_Cnslt_Cd_1", (object)dealer.Lnkd_Cnslt_Cd_1 ?? DBNull.Value);
            command.Parameters.AddWithValue("@Lnkd_Cnslt_Cd_2", (object)dealer.Lnkd_Cnslt_Cd_2 ?? DBNull.Value);
            command.Parameters.AddWithValue("@Lnkd_Cnslt_Cd_3", (object)dealer.Lnkd_Cnslt_Cd_3 ?? DBNull.Value);
            command.Parameters.AddWithValue("@Address", (object)dealer.Address ?? DBNull.Value);
            command.Parameters.AddWithValue("@Address1", (object)dealer.Address1 ?? DBNull.Value);
            command.Parameters.AddWithValue("@Address2", (object)dealer.Address2 ?? DBNull.Value);
            command.Parameters.AddWithValue("@Address3", (object)dealer.Address3 ?? DBNull.Value);
            command.Parameters.AddWithValue("@City", (object)dealer.City ?? DBNull.Value);
            command.Parameters.AddWithValue("@PostalCode", (object)dealer.PostalCode ?? DBNull.Value);
            command.Parameters.AddWithValue("@Tel", (object)dealer.Tel ?? DBNull.Value);
            command.Parameters.AddWithValue("@Fax", (object)dealer.Fax ?? DBNull.Value);
            command.Parameters.AddWithValue("@Dlr_Type_HFO", (object)dealer.Dlr_Type_HFO ?? DBNull.Value);
            command.Parameters.AddWithValue("@Cell", (object)dealer.Cell ?? DBNull.Value);
            command.Parameters.AddWithValue("@Owner", (object)dealer.Owner ?? DBNull.Value);
            command.Parameters.AddWithValue("@Contact", (object)dealer.Contact ?? DBNull.Value);
            command.Parameters.AddWithValue("@ContactNo", (object)dealer.ContactNo ?? DBNull.Value);
            command.Parameters.AddWithValue("@Owner_SA_ID", (object)dealer.Owner_SA_ID ?? DBNull.Value);
            command.Parameters.AddWithValue("@Allocation_C_M_S", (object)dealer.Allocation_C_M_S ?? DBNull.Value);

            // Numeric Fields (handling nullable decimals/ints)
            command.Parameters.AddWithValue("@Min_Score", (object)dealer.Min_Score ?? DBNull.Value);
            command.Parameters.AddWithValue("@Spivs", (object)dealer.Spivs ?? DBNull.Value);
            command.Parameters.AddWithValue("@Cnslt_Per", (object)dealer.Cnslt_Per ?? DBNull.Value);
            command.Parameters.AddWithValue("@Str_Per", (object)dealer.Str_Per ?? DBNull.Value);
            command.Parameters.AddWithValue("@Basic_Amt", (object)dealer.Basic_Amt ?? DBNull.Value);
        }
    }
}
