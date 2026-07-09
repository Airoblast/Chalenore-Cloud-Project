using System.Globalization;
using System.Text;
using Dapper;
using DataBase;
using Microsoft.Data.SqlClient;
using SharedModels.DTO;
using SharedModels.DTO.Dealers;
using SMSWizardREST.Interfaces;

namespace SMSWizardREST.Services
{
    public class DealerImportService : IDealerImportInterface
    {
        private readonly IConfiguration _configuration;

        public DealerImportService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task<ServiceResponse<dto_DealerImportResult>> ImportDealersAsync(IFormFile file)
        {
            var response = new ServiceResponse<dto_DealerImportResult>();
            var result = new dto_DealerImportResult();

            if (file == null || file.Length == 0)
            {
                response.Success = false;
                response.Message = "No file was uploaded.";
                return response;
            }

            clsDatabase _db = new clsDatabase();

            try
            {
                using var connection = new SqlConnection(_db.ConnectionString());
                await connection.OpenAsync();

                using var reader = new StreamReader(file.OpenReadStream(), Encoding.UTF8);

                string? line;
                int lineNumber = 0;
                while ((line = await reader.ReadLineAsync()) != null)
                {
                    lineNumber++;

                    if (string.IsNullOrWhiteSpace(line))
                        continue;

                    // Skip the header row
                    if (lineNumber == 1 && line.Contains("Creditor Code", StringComparison.OrdinalIgnoreCase))
                        continue;

                    result.TotalRows++;

                    try
                    {
                        var dealer = ParseRow(line);

                        if (string.IsNullOrWhiteSpace(dealer.DealerCode))
                        {
                            result.Failed++;
                            result.Errors.Add($"Line {lineNumber}: missing Creditor Code - row skipped.");
                            continue;
                        }

                        bool inserted = await UpsertDealerAsync(connection, dealer);
                        if (inserted)
                            result.Inserted++;
                        else
                            result.Updated++;
                    }
                    catch (Exception rowEx)
                    {
                        result.Failed++;
                        result.Errors.Add($"Line {lineNumber}: {rowEx.Message}");
                    }
                }

                response.Data = result;
                response.Success = result.Failed == 0;
                response.Message = $"Import complete. {result.Inserted} inserted, {result.Updated} updated, {result.Failed} failed of {result.TotalRows} rows.";
            }
            catch (Exception ex)
            {
                response.Data = result;
                response.Success = false;
                response.Message = $"Error importing dealer file: {ex.Message}";
            }

            return response;
        }

        // ---------------------------------------------------------------------
        // PWords banking sync
        // ---------------------------------------------------------------------

        public async Task<ServiceResponse<dto_DealerBankSyncResult>> SyncBankingDetailsToPWordsAsync()
        {
            var response = new ServiceResponse<dto_DealerBankSyncResult>();
            var result = new dto_DealerBankSyncResult();

            // Set-based update: every PWords user linked to a dealer through
            // vw_DealerCodes (ActiveRepresentative = Dealers.DealerCode) gets
            // that dealer's banking details. LTRIM/RTRIM on both sides of the
            // join because the legacy extract pads dealer codes with spaces.
            const string updateSql = @"
                UPDATE p SET
                    p.BankName    = LTRIM(RTRIM(d.Bankers)),
                    p.BankAccNo   = TRY_CAST(REPLACE(REPLACE(LTRIM(RTRIM(d.BankersAccount)), ' ', ''), '-', '') AS numeric(12,0)),
                    p.BranchCode  = TRY_CAST(REPLACE(REPLACE(LTRIM(RTRIM(d.BankersBranch)), ' ', ''), '-', '') AS numeric(6,0)),
                    p.AccountName = LTRIM(RTRIM(d.[Owner]))
                FROM dbo.PWords p
                INNER JOIN dbo.vw_DealerCodes v
                    ON v.ID = p.ID
                INNER JOIN dbo.Dealers d
                    ON LTRIM(RTRIM(d.DealerCode)) = LTRIM(RTRIM(v.ActiveRepresentative))
                WHERE d.Bankers IS NOT NULL
                   OR d.BankersAccount IS NOT NULL";

            // Linked users whose dealer has no banking details captured -
            // these are deliberately left untouched so existing PWords
            // banking values are never blanked out.
            const string skippedSql = @"
                SELECT COUNT(*)
                FROM dbo.PWords p
                INNER JOIN dbo.vw_DealerCodes v
                    ON v.ID = p.ID
                INNER JOIN dbo.Dealers d
                    ON LTRIM(RTRIM(d.DealerCode)) = LTRIM(RTRIM(v.ActiveRepresentative))
                WHERE d.Bankers IS NULL
                  AND d.BankersAccount IS NULL";

            clsDatabase _db = new clsDatabase();

            try
            {
                using var connection = new SqlConnection(_db.ConnectionString());
                await connection.OpenAsync();

                result.UpdatedUsers = await connection.ExecuteAsync(updateSql);
                result.SkippedNoBankingDetails = await connection.ExecuteScalarAsync<int>(skippedSql);

                response.Data = result;
                response.Success = true;
                response.Message = $"Banking sync complete. {result.UpdatedUsers} user(s) updated, " +
                                   $"{result.SkippedNoBankingDetails} linked user(s) skipped (dealer has no banking details).";
            }
            catch (Exception ex)
            {
                response.Data = result;
                response.Success = false;
                response.Message = $"Error syncing banking details to PWords: {ex.Message}";
            }

            return response;
        }

        // ---------------------------------------------------------------------
        // Row parsing
        // ---------------------------------------------------------------------

        private static dto_DealerImport ParseRow(string line)
        {
            // crsmswiz.csv fixed layout - 60 columns
            var f = SplitCsvLine(line, 60);

            var dealer = new dto_DealerImport
            {
                SalesRep = Text(f[0], 5),
                DealerName = Text(f[1], 50),
                DealerCode = Text(f[2], 10),
                Dlr_Cnslt = Text(f[3], 1),
                No_Deals_Y_N = Text(f[4], 1),
                Lnkd_Cnslt_Cd_1 = Num(f[5]),
                Lnkd_Cnslt_Cd_2 = Num(f[6]),
                Lnkd_Cnslt_Cd_3 = Num(f[7]),
                Address = Text(f[8], 50),
                Address1 = Text(f[9], 50),
                Address2 = Text(f[10], 50),
                PostalCode = Text(f[11], 5),
                VATNo = Text(f[12], 20),
                Tel = Text(f[13], 15),
                Fax = Text(f[14], 15),
                Dlr_Type_HFO = Text(f[15], 1),
                Min_Score = Num(f[16]),
                Cell = Text(f[17], 15),
                OwnerFirstname = Text(f[18], 50),
                OwnerSurname = Text(f[19], 50),
                Owner_SA_ID = IdNumber(f[20]),
                Contact = Text(f[21], 50),
                ContactNo = Text(f[22], 50),
                Contact2 = Text(f[23], 50),
                ContactNo2 = Text(f[24], 50),
                Contact3 = Text(f[25], 50),
                ContactNo3 = Text(f[26], 50),
                DateEngaged = Date(f[27]),
                LastDateAmended = Date(f[28]),
                Paid = Text(f[29], 1),
                Bankers = Text(f[30], 50),
                BankersBranch = Text(f[31], 10),
                BankersAccount = AccountNo(f[32], 20),
                No_Type = Text(f[33], 10),
                Spivs = Text(f[34], 1),
                Allocation_C_M_S = Text(f[35], 1),
                Cnslt_Per = Num(f[36]),
                Str_Per = Num(f[37]),
                Basic_Amt = Num(f[38]),
                Orig_Spiv = Text(f[39], 1),
                Orig_Spiv_Value = Num(f[40]),
                Bonus_Val = Num(f[41]),
                Bonus_Cnt = Num(f[42]),
                Min_TO_PerMonth = Num(f[43]),
                Capped_PerDeal = Num(f[44]),
                DateUpdated = Date(f[45]),
                Bank1 = Text(f[46], 50),
                AccType1 = Text(f[47], 5),
                Branch1 = Text(f[48], 10),
                BankAccNo1 = AccountNo(f[49], 20),
                Bank2 = Text(f[50], 50),
                AccType2 = Text(f[51], 5),
                Branch2 = Text(f[52], 10),
                BankAccNo2 = AccountNo(f[53], 20),
                Bank3 = Text(f[54], 50),
                AccType3 = Text(f[55], 5),
                Branch3 = Text(f[56], 10),
                BankAccNo3 = AccountNo(f[57], 20),
                Email1 = Text(f[58], 80),
                Email2 = Text(f[59], 80)
            };

            // Existing [Owner] column keeps the combined name
            var fullName = $"{dealer.OwnerFirstname} {dealer.OwnerSurname}".Trim();
            dealer.Owner = fullName.Length == 0 ? null : (fullName.Length > 50 ? fullName.Substring(0, 50) : fullName);

            return dealer;
        }

        // Splits a CSV line into a fixed number of fields, honouring double quotes.
        private static string[] SplitCsvLine(string line, int columnCount)
        {
            var fields = new string[columnCount];
            int fieldIndex = 0;
            var current = new StringBuilder();
            bool inQuotes = false;

            foreach (char c in line)
            {
                if (c == '"')
                {
                    inQuotes = !inQuotes;
                }
                else if (c == ',' && !inQuotes)
                {
                    if (fieldIndex < columnCount)
                        fields[fieldIndex] = current.ToString();
                    fieldIndex++;
                    current.Clear();
                }
                else
                {
                    current.Append(c);
                }
            }

            if (fieldIndex < columnCount)
                fields[fieldIndex] = current.ToString();

            for (int i = 0; i < columnCount; i++)
                fields[i] ??= string.Empty;

            return fields;
        }

        // Trimmed text, null when empty, truncated to the column width.
        private static string? Text(string? value, int maxLength)
        {
            var v = value?.Trim();
            if (string.IsNullOrEmpty(v))
                return null;
            return v.Length > maxLength ? v.Substring(0, maxLength) : v;
        }

        private static decimal? Num(string? value)
        {
            var v = value?.Trim();
            if (string.IsNullOrEmpty(v))
                return null;
            return decimal.TryParse(v, NumberStyles.Number, CultureInfo.InvariantCulture, out var d) ? d : (decimal?)null;
        }

        // Dates arrive as yyyy/MM/dd; 0000/00/00 means "not set".
        private static DateTime? Date(string? value)
        {
            var v = value?.Trim();
            if (string.IsNullOrEmpty(v) || v.StartsWith("0000"))
                return null;

            string[] formats = { "yyyy/MM/dd", "yyyy-MM-dd", "dd/MM/yyyy" };
            return DateTime.TryParseExact(v, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : (DateTime?)null;
        }

        // Excel exports account numbers as decimals ("62762296260.00") and uses
        // 0 / 0.00 for empty - normalise back to a plain account number.
        private static string? AccountNo(string? value, int maxLength)
        {
            var v = value?.Trim();
            if (string.IsNullOrEmpty(v))
                return null;

            if (v.EndsWith(".00"))
                v = v.Substring(0, v.Length - 3);

            if (v == "0" || v == "0.00")
                return null;

            return v.Length > maxLength ? v.Substring(0, maxLength) : v;
        }

        // SA ID column sometimes carries 0.00 placeholders; cap at 13 chars.
        private static string? IdNumber(string? value)
        {
            var v = value?.Trim();
            if (string.IsNullOrEmpty(v) || v == "0.00" || v == "0")
                return null;
            return v.Length > 13 ? v.Substring(0, 13) : v;
        }

        // ---------------------------------------------------------------------
        // Database upsert
        // ---------------------------------------------------------------------

        // Returns true when a new row was inserted, false when an existing
        // dealer was updated.
        private static async Task<bool> UpsertDealerAsync(SqlConnection connection, dto_DealerImport dealer)
        {
            const string updateSql = @"
                UPDATE dbo.Dealers SET
                    SalesRep         = @SalesRep,
                    DealerName       = @DealerName,
                    Dlr_Cnslt        = @Dlr_Cnslt,
                    No_Deals_Y_N     = @No_Deals_Y_N,
                    Lnkd_Cnslt_Cd_1  = @Lnkd_Cnslt_Cd_1,
                    Lnkd_Cnslt_Cd_2  = @Lnkd_Cnslt_Cd_2,
                    Lnkd_Cnslt_Cd_3  = @Lnkd_Cnslt_Cd_3,
                    Address          = @Address,
                    Address1         = @Address1,
                    Address2         = @Address2,
                    PostalCode       = @PostalCode,
                    VATNo            = @VATNo,
                    Tel              = @Tel,
                    Fax              = @Fax,
                    Dlr_Type_HFO     = @Dlr_Type_HFO,
                    Min_Score        = @Min_Score,
                    Cell             = @Cell,
                    [Owner]          = @Owner,
                    OwnerFirstname   = @OwnerFirstname,
                    OwnerSurname     = @OwnerSurname,
                    Contact          = @Contact,
                    ContactNo        = @ContactNo,
                    Contact2         = @Contact2,
                    ContactNo2       = @ContactNo2,
                    Contact3         = @Contact3,
                    ContactNo3       = @ContactNo3,
                    Owner_SA_ID      = @Owner_SA_ID,
                    DateEngaged      = @DateEngaged,
                    LastDateAmended  = @LastDateAmended,
                    Paid             = @Paid,
                    Bankers          = @Bankers,
                    BankersBranch    = @BankersBranch,
                    BankersAccount   = @BankersAccount,
                    No_Type          = @No_Type,
                    Spivs            = @Spivs,
                    Allocation_C_M_S = @Allocation_C_M_S,
                    Cnslt_Per        = @Cnslt_Per,
                    Str_Per          = @Str_Per,
                    Basic_Amt        = @Basic_Amt,
                    Orig_Spiv        = @Orig_Spiv,
                    Orig_Spiv_Value  = @Orig_Spiv_Value,
                    Bonus_Val        = @Bonus_Val,
                    Bonus_Cnt        = @Bonus_Cnt,
                    Min_TO_PerMonth  = @Min_TO_PerMonth,
                    Capped_PerDeal   = @Capped_PerDeal,
                    DateUpdated      = @DateUpdated,
                    Bank1            = @Bank1,
                    AccType1         = @AccType1,
                    Branch1          = @Branch1,
                    BankAccNo1       = @BankAccNo1,
                    Bank2            = @Bank2,
                    AccType2         = @AccType2,
                    Branch2          = @Branch2,
                    BankAccNo2       = @BankAccNo2,
                    Bank3            = @Bank3,
                    AccType3         = @AccType3,
                    Branch3          = @Branch3,
                    BankAccNo3       = @BankAccNo3,
                    Email1           = @Email1,
                    Email2           = @Email2
                WHERE DealerCode = @DealerCode";

            const string insertSql = @"
                INSERT INTO dbo.Dealers (
                    Line, SalesRep, DealerName, DealerCode, Dlr_Cnslt, No_Deals_Y_N,
                    Lnkd_Cnslt_Cd_1, Lnkd_Cnslt_Cd_2, Lnkd_Cnslt_Cd_3,
                    Address, Address1, Address2, PostalCode, VATNo, Tel, Fax,
                    Dlr_Type_HFO, Min_Score, Cell, [Owner], OwnerFirstname, OwnerSurname,
                    Contact, ContactNo, Contact2, ContactNo2, Contact3, ContactNo3,
                    Owner_SA_ID, DateEngaged, LastDateAmended, Paid,
                    Bankers, BankersBranch, BankersAccount, No_Type,
                    Spivs, Allocation_C_M_S, Cnslt_Per, Str_Per, Basic_Amt,
                    Orig_Spiv, Orig_Spiv_Value, Bonus_Val, Bonus_Cnt,
                    Min_TO_PerMonth, Capped_PerDeal, DateUpdated,
                    Bank1, AccType1, Branch1, BankAccNo1,
                    Bank2, AccType2, Branch2, BankAccNo2,
                    Bank3, AccType3, Branch3, BankAccNo3,
                    Email1, Email2)
                VALUES (
                    @Line, @SalesRep, @DealerName, @DealerCode, @Dlr_Cnslt, @No_Deals_Y_N,
                    @Lnkd_Cnslt_Cd_1, @Lnkd_Cnslt_Cd_2, @Lnkd_Cnslt_Cd_3,
                    @Address, @Address1, @Address2, @PostalCode, @VATNo, @Tel, @Fax,
                    @Dlr_Type_HFO, @Min_Score, @Cell, @Owner, @OwnerFirstname, @OwnerSurname,
                    @Contact, @ContactNo, @Contact2, @ContactNo2, @Contact3, @ContactNo3,
                    @Owner_SA_ID, @DateEngaged, @LastDateAmended, @Paid,
                    @Bankers, @BankersBranch, @BankersAccount, @No_Type,
                    @Spivs, @Allocation_C_M_S, @Cnslt_Per, @Str_Per, @Basic_Amt,
                    @Orig_Spiv, @Orig_Spiv_Value, @Bonus_Val, @Bonus_Cnt,
                    @Min_TO_PerMonth, @Capped_PerDeal, @DateUpdated,
                    @Bank1, @AccType1, @Branch1, @BankAccNo1,
                    @Bank2, @AccType2, @Branch2, @BankAccNo2,
                    @Bank3, @AccType3, @Branch3, @BankAccNo3,
                    @Email1, @Email2)";

            int rows = await connection.ExecuteAsync(updateSql, dealer);
            if (rows > 0)
                return false;

            // New dealer - Line is just a row identifier, generate a 6 char code
            dealer.Line = Guid.NewGuid().ToString("N").Substring(0, 6).ToUpper();
            await connection.ExecuteAsync(insertSql, dealer);
            return true;
        }
    }
}
