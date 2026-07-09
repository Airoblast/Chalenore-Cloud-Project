using DocumentFormat.OpenXml.Spreadsheet;
using Org.BouncyCastle.Crypto;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ZMD_Service;

namespace SMSWizardServiceCloud.Classes.FileProcessing
{
    internal class cls_processApplicationUpdateFiles
    {
        public async Task Start()
        {
            DirectoryInfo di = new DirectoryInfo(@"C:\Hosting\ChallenorFinance\ReportData\ToProcess\ApplicationsUpdate\");
            foreach (var fi in di.GetFiles("*.*"))
            {
                if (fi.Name.Contains("Outstanding_on_checksheet"))
                {
                    DataTable _dt = ConvertCSVtoDataTable(di + fi.Name, 7, 12);
                    
                    foreach (DataRow dr in _dt.Rows)
                    {
                       
                            await InsertOutstanding(dr[1].ToString(), dr[5].ToString(), dr[6].ToString(), dr[7].ToString(), dr[8].ToString(), dr[9].ToString(), dr[10].ToString(), dr[11].ToString(), "");
                        DirectoryInfo didone = new DirectoryInfo(@"C:\Hosting\ChallenorFinance\ReportData\DoneProcessing\ApplicationsUpdate\");
                        Directory.CreateDirectory(didone.ToString());
                        fi.MoveTo(@"C:\Hosting\ChallenorFinance\ReportData\DoneProcessing\ApplicationsUpdate\" + fi.Name);

                    }
                }
                if (fi.Name.Contains("Approved_Declined_Reason"))
                {
                    int[] fieldLengths = { 8, 20, 27, 7, 13, 13, 19, 9, 9, 9, 9, 20, 8, 8, 36, 6, 27, 7,11, 8, 6, 6 };
                    DataTable _dt = ConvertCSVtoDataTable(di + fi.Name, 7 , 24 );
                    //DataTable _dt = await ExtractFixedWidthData(di + fi.Name, fieldLengths);
                    foreach(DataRow dr in _dt.Rows)
                    {
                        await UpdateWebApplicationRef(dr[22].ToString(), dr[0].ToString());
                        await UpdateApplication(dr[18].ToString(), dr[19].ToString(), dr[0].ToString());
                    }
                    DirectoryInfo didone = new DirectoryInfo(@"C:\Hosting\ChallenorFinance\ReportData\DoneProcessing\ApplicationsUpdate\");
                    Directory.CreateDirectory(didone.ToString());
                    fi.MoveTo(@"C:\Hosting\ChallenorFinance\ReportData\DoneProcessing\ApplicationsUpdate\" + fi.Name);
                    //string status = _dt.Rows[0][7].ToString();
                }

                if (fi.Name.Contains("Approved_Deals_by_Sales_Rep_with_Amount"))
                {
                    DataTable _dt = ConvertCSVtoDataTable(di + fi.Name, 8, 23);
                    int[] fieldLengths = { 8, 20, 27, 7, 8};

                   // DataTable _dt = await ExtractFixedWidthDataAmount(di + fi.Name, fieldLengths);
                    foreach (DataRow dr in _dt.Rows)
                    {
                        
                        await UpdateApplicationAmount(dr[5].ToString(), dr[0].ToString());
                    }
                    DirectoryInfo didone = new DirectoryInfo(@"C:\Hosting\ChallenorFinance\ReportData\DoneProcessing\ApplicationsUpdate\");
                    Directory.CreateDirectory(didone.ToString());
                    fi.MoveTo(@"C:\Hosting\ChallenorFinance\ReportData\DoneProcessing\ApplicationsUpdate\" + fi.Name);
                    //string status = _dt.Rows[0][7].ToString();
                }

                if (fi.Name.Contains("Notes_on_checksheet"))
                {
                    //DataTable _dt = ConvertCSVtoDataTable(di + fi.Name, 8, 23);
                    //int[] fieldLengths = { 8, 20, 27, 7, 8 };

                    //// DataTable _dt = await ExtractFixedWidthDataAmount(di + fi.Name, fieldLengths);
                    //foreach (DataRow dr in _dt.Rows)
                    //{

                    //    await UpdateApplicationAmount(dr[5].ToString(), dr[0].ToString());
                    //}
                    DirectoryInfo didone = new DirectoryInfo(@"C:\Hosting\ChallenorFinance\ReportData\DoneProcessing\ApplicationsUpdate\");
                    Directory.CreateDirectory(didone.ToString());
                    fi.MoveTo(@"C:\Hosting\ChallenorFinance\ReportData\DoneProcessing\ApplicationsUpdate\" + fi.Name);
                    //string status = _dt.Rows[0][7].ToString();
                }
                await LinkApps();
            }
        }

        public static DataTable ConvertCSVtoDataTable(string strFilePath, int SkipLines, int TotalColumns)
        {
            DataTable dt = new DataTable();
            using (StreamReader sr = new StreamReader(strFilePath))
            {
                // NEW: Loop to read and discard the first 8 lines.
                for (int i = 0; i < SkipLines; i++)
                {
                    sr.ReadLine();
                }

                // The rest of your code now starts from the 9th line.
                // It will correctly read the 9th line as the header.
                for (int i = 0; i < TotalColumns; i++)
                {
                    dt.Columns.Add("Column" + (i + 1));
                }

                while (!sr.EndOfStream)
                {
                    string[] rows = sr.ReadLine().Split(',');

                    // It's good practice to ensure the row has the same number of columns as the header.
                    if (rows.Length == TotalColumns)
                    {
                        DataRow dr = dt.NewRow();
                        for (int i = 0; i < TotalColumns; i++)
                        {
                            dr[i] = rows[i];
                        }
                        dt.Rows.Add(dr);
                    }
                }
            }
            return dt;
        }

        public async Task<DataTable> ExtractFixedWidthData(string filePath, int[] fieldLengths)
        {
            DataTable dataTable = new DataTable("FixedWidthData"); // Create a new DataTable

            // Define columns for the DataTable
            // Ensure these column names match how you access them later (e.g., row["Field1"])
            dataTable.Columns.Add("Field1", typeof(string));
            dataTable.Columns.Add("Field2", typeof(string));
            dataTable.Columns.Add("Field3", typeof(string));
            dataTable.Columns.Add("Field4", typeof(string)); // Matching the int type
            dataTable.Columns.Add("Field5", typeof(string));
            dataTable.Columns.Add("Field6", typeof(string));
            dataTable.Columns.Add("Field7", typeof(string));
            dataTable.Columns.Add("Field8", typeof(string));
            dataTable.Columns.Add("Field9", typeof(string));
            dataTable.Columns.Add("Field10", typeof(string));
            dataTable.Columns.Add("Field11", typeof(string));
            dataTable.Columns.Add("Field12", typeof(string));
            dataTable.Columns.Add("Field13", typeof(string));
            dataTable.Columns.Add("Field14", typeof(string)); // Matching the int type
            dataTable.Columns.Add("Field15", typeof(string));
            dataTable.Columns.Add("Field16", typeof(string));
            dataTable.Columns.Add("Field17", typeof(string));
            dataTable.Columns.Add("Field18", typeof(string));
            dataTable.Columns.Add("Field19", typeof(string));
            dataTable.Columns.Add("Field20", typeof(string));
            dataTable.Columns.Add("Field21", typeof(string));
            dataTable.Columns.Add("Field22", typeof(string));

            int lineNumber = 0;
            int Skiplines = 7;
            // Use StreamReader to read the file line by line
            using (StreamReader reader = new StreamReader(filePath))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    lineNumber++;
                    int currentPosition = 0;
                    DataRow newRow = dataTable.NewRow(); // Create a new row for the DataTable

                    try
                    {
                        if (lineNumber <= Skiplines)
                        {

                        }
                        else
                        {


                            // Ensure the line is long enough for all fields
                            int totalExpectedLength = 0;
                            foreach (int length in fieldLengths)
                            {
                                totalExpectedLength += length;
                            }

                            if (line.Length < totalExpectedLength)
                            {
                                Console.WriteLine($"Warning: Line {lineNumber} is shorter than expected total length ({line.Length} < {totalExpectedLength}). Skipping or partial extraction.");
                                // For this example, we'll try to extract what's available up to the line's end.
                            }

                            // Extract each field based on its defined length and assign to DataRow
                            // Field 1 (string)
                            int length1 = fieldLengths[0];
                            newRow["Field1"] = GetSubstringSafely(line, currentPosition, length1).Trim();
                            currentPosition += length1;

                            // Field 2 (string)
                            int length2 = fieldLengths[1];
                            newRow["Field2"] = GetSubstringSafely(line, currentPosition, length2).Trim();
                            currentPosition += length2;

                            // Field 3 (integer - requires parsing)
                            int length3 = fieldLengths[2];
                            newRow["Field3"] = GetSubstringSafely(line, currentPosition, length3).Trim();
                            currentPosition += length3;

                            // Field 4 (string)
                            int length4 = fieldLengths[3];
                            newRow["Field4"] = GetSubstringSafely(line, currentPosition, length4).Trim();
                            currentPosition += length4;

                            // Field 5 (string)
                            int length5 = fieldLengths[4];
                            newRow["Field5"] = GetSubstringSafely(line, currentPosition, length5).Trim();
                            currentPosition += length5;
                            // Field 6 (string)
                            int length6 = fieldLengths[5];
                            newRow["Field6"] = GetSubstringSafely(line, currentPosition, length6).Trim();
                            currentPosition += length6;
                            // Field 5 (string)
                            int length7 = fieldLengths[6];
                            newRow["Field7"] = GetSubstringSafely(line, currentPosition, length7).Trim();
                            currentPosition += length7;
                            // Field 5 (string)
                            int length8 = fieldLengths[7];
                            newRow["Field8"] = GetSubstringSafely(line, currentPosition, length8).Trim();
                            currentPosition += length8;
                            // Field 5 (string)
                            int length9 = fieldLengths[8];
                            newRow["Field9"] = GetSubstringSafely(line, currentPosition, length9).Trim();
                            currentPosition += length9;
                            int length10 = fieldLengths[9];
                            newRow["Field10"] = GetSubstringSafely(line, currentPosition, length10).Trim();
                            currentPosition += length10;

                            int length11 = fieldLengths[10];
                            newRow["Field11"] = GetSubstringSafely(line, currentPosition, length11).Trim();
                            currentPosition += length11;

                            // Field 2 (string)
                            int length12 = fieldLengths[11];
                            newRow["Field12"] = GetSubstringSafely(line, currentPosition, length12).Trim();
                            currentPosition += length12;

                            // Field 3 (integer - requires parsing)
                            int length13 = fieldLengths[12];
                            newRow["Field13"] = GetSubstringSafely(line, currentPosition, length13).Trim();
                            currentPosition += length13;

                            // Field 4 (string)
                            int length14 = fieldLengths[13];
                            newRow["Field14"] = GetSubstringSafely(line, currentPosition, length14).Trim();
                            currentPosition += length14;

                            // Field 5 (string)
                            int length15 = fieldLengths[14];
                            newRow["Field15"] = GetSubstringSafely(line, currentPosition, length15).Trim();
                            currentPosition += length15;
                            // Field 6 (string)
                            int length16 = fieldLengths[15];
                            newRow["Field16"] = GetSubstringSafely(line, currentPosition, length16).Trim();
                            currentPosition += length16;
                            // Field 5 (string)
                            int length17 = fieldLengths[16];
                            newRow["Field17"] = GetSubstringSafely(line, currentPosition, length17).Trim();
                            currentPosition += length17;
                            // Field 5 (string)
                            int length18 = fieldLengths[17];
                            newRow["Field18"] = GetSubstringSafely(line, currentPosition, length18).Trim();
                            currentPosition += length18;
                            // Field 5 (string)
                            int length19 = fieldLengths[18];
                            newRow["Field19"] = GetSubstringSafely(line, currentPosition, length19).Trim();
                            currentPosition += length19;
                            int length20 = fieldLengths[19];
                            newRow["Field20"] = GetSubstringSafely(line, currentPosition, length20).Trim();
                            currentPosition += length20;

                            int length21 = fieldLengths[19];
                            newRow["Field21"] = GetSubstringSafely(line, currentPosition, length21).Trim();
                            currentPosition += length21;
                            int length22 = fieldLengths[20];
                            newRow["Field22"] = GetSubstringSafely(line, currentPosition, length22).Trim();
                            currentPosition += length22;
                            dataTable.Rows.Add(newRow); // Add the populated row to the DataTable.
                        }
                    }
                    catch (ArgumentOutOfRangeException)
                    {
                        Console.WriteLine($"Error: Line {lineNumber} is malformed or shorter than expected. Could not extract all fields. Line: '{line}'");
                        // Continue to the next line if a line is malformed
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error processing line {lineNumber}: {ex.Message}. Line: '{line}'");
                    }
                }
            }
            return dataTable;
        }

        public async Task<DataTable> ExtractFixedWidthDataAmount(string filePath, int[] fieldLengths)
        {
            DataTable dataTable = new DataTable("FixedWidthData"); // Create a new DataTable

            // Define columns for the DataTable
            // Ensure these column names match how you access them later (e.g., row["Field1"])
            dataTable.Columns.Add("Field1", typeof(string));
            dataTable.Columns.Add("Field2", typeof(string));
            dataTable.Columns.Add("Field3", typeof(string));
            dataTable.Columns.Add("Field4", typeof(string)); // Matching the int type
            dataTable.Columns.Add("Field5", typeof(string));
          

            int lineNumber = 0;
            int Skiplines = 8;
            // Use StreamReader to read the file line by line
            using (StreamReader reader = new StreamReader(filePath))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    lineNumber++;
                    int currentPosition = 0;
                    DataRow newRow = dataTable.NewRow(); // Create a new row for the DataTable

                    try
                    {
                        if (lineNumber <= Skiplines)
                        {

                        }
                        else
                        {


                            // Ensure the line is long enough for all fields
                            int totalExpectedLength = 0;
                            foreach (int length in fieldLengths)
                            {
                                totalExpectedLength += length;
                            }

                            if (line.Length < totalExpectedLength)
                            {
                                Console.WriteLine($"Warning: Line {lineNumber} is shorter than expected total length ({line.Length} < {totalExpectedLength}). Skipping or partial extraction.");
                                // For this example, we'll try to extract what's available up to the line's end.
                            }

                            // Extract each field based on its defined length and assign to DataRow
                            // Field 1 (string)
                            int length1 = fieldLengths[0];
                            newRow["Field1"] = GetSubstringSafely(line, currentPosition, length1).Trim();
                            currentPosition += length1;

                            // Field 2 (string)
                            int length2 = fieldLengths[1];
                            newRow["Field2"] = GetSubstringSafely(line, currentPosition, length2).Trim();
                            currentPosition += length2;

                            // Field 3 (integer - requires parsing)
                            int length3 = fieldLengths[2];
                            newRow["Field3"] = GetSubstringSafely(line, currentPosition, length3).Trim();
                            currentPosition += length3;

                            // Field 4 (string)
                            int length4 = fieldLengths[3];
                            newRow["Field4"] = GetSubstringSafely(line, currentPosition, length4).Trim();
                            currentPosition += length4;

                            // Field 5 (string)
                            int length5 = fieldLengths[4];
                            newRow["Field5"] = GetSubstringSafely(line, currentPosition, length5).Trim();
                            currentPosition += length5;
                            // Field 6 (string)
                          
                            dataTable.Rows.Add(newRow); // Add the populated row to the DataTable.
                        }
                    }
                    catch (ArgumentOutOfRangeException)
                    {
                        Console.WriteLine($"Error: Line {lineNumber} is malformed or shorter than expected. Could not extract all fields. Line: '{line}'");
                        // Continue to the next line if a line is malformed
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error processing line {lineNumber}: {ex.Message}. Line: '{line}'");
                    }
                }
            }
            return dataTable;
        }
        private static string GetSubstringSafely(string s, int startIndex, int length)
        {
            if (startIndex >= s.Length)
            {
                return string.Empty; // Start index is beyond string length
            }
            if (startIndex + length > s.Length)
            {
                return s.Substring(startIndex); // Get remaining part of the string
            }
            return s.Substring(startIndex, length);
        }

        private async Task UpdateWebApplicationRef(string WebNo,string ApplicationNo)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
          @"UPDATE    loanApplications_internal
SET           Ref_No = @ApplicationID
WHERE     (entry_id = @EntryID)";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@EntryID", SqlDbType.VarChar).Value = WebNo.Replace(" ", "");
                cmd.Parameters.Add("@ApplicationID", SqlDbType.VarChar).Value = ApplicationNo.Replace(" ", "");

                try
                {
                    await cmd.ExecuteNonQueryAsync();

                }
                catch (Exception ex)
                {
                    _db.WriteToEventLog(ex.Message);

                }

            }
        }
        private async Task UpdateApplication(string ADC, string Reason, string ApplicationID)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
          @"UPDATE    ApplicationDetails
SET           Appr_Decl = @ADC, Reason = @Reason
WHERE     (ApplicationID = @ApplicationID)";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@ADC", SqlDbType.VarChar).Value = ADC.Replace(" " , "");
                cmd.Parameters.Add("@Reason", SqlDbType.VarChar).Value = Reason.Replace(" ", "");
                cmd.Parameters.Add("@ApplicationID", SqlDbType.VarChar).Value = ApplicationID.Replace(" ", "");

                try
                {
                    await cmd.ExecuteNonQueryAsync();

                }
                catch (Exception ex)
                {
                    _db.WriteToEventLog(ex.Message);

                }

            }
        }
        private async Task UpdateApplicationAmount(string Value,  string ApplicationID)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
          @"UPDATE    ApplicationDetails
SET           DealTotalValue = @Value
WHERE     (ApplicationID = @ApplicationID)";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@Value", SqlDbType.VarChar).Value = Value.Replace(" ", "");
                cmd.Parameters.Add("@ApplicationID", SqlDbType.VarChar).Value = ApplicationID.Replace(" ", "");

                try
                {
                    await cmd.ExecuteNonQueryAsync();

                }
                catch (Exception ex)
                {
                    _db.WriteToEventLog(ex.Message);

                }

            }
        }

        private async Task LinkApps()
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
          @"UPDATE       ApplicationDetails
SET                Dealer_ConsultantCode = loanApplications_internal.dealer_code
FROM            ApplicationDetails INNER JOIN
                         loanApplications_internal ON ApplicationDetails.ApplicationID = loanApplications_internal.Ref_No
WHERE        (ApplicationDetails.Dealer_ConsultantCode IS NULL)";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;

                try
                {
                    await cmd.ExecuteNonQueryAsync();

                }
                catch (Exception ex)
                {
                    _db.WriteToEventLog(ex.Message);

                }

            }
        }

        private async Task UpdateOutstanding(string ApplicationID, string DateCaptured, string FullyCaptured, string Documents, string Affordability, string EmpConf, string Verified, string Authorized, string Notes)
        {
            // Assuming clsDatabase and its methods are defined elsewhere
            clsDatabase _db = new clsDatabase();
            string ssql =
                @"UPDATE    ApplicationUpdates
          SET       DateCaptured = @DateCaptured, 
                    FullyCaptured = @FullyCaptured, 
                    Documents = @Documents, 
                    Affordability = @Affordability, 
                    EmpConf = @EmpConf, 
                    Verified = @Verified, 
                    Authorized = @Authorized, 
                    Notes = @Notes
          WHERE     ApplicationID = @ApplicationID";

            // 'using' statements ensure database objects are properly closed and disposed
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            using (SqlCommand cmd = new SqlCommand(ssql, connection))
            {

                // Handle the other string parameters. If the string is null, send DBNull.Value.
                cmd.Parameters.Add("@DateCaptured", SqlDbType.VarChar).Value = string.IsNullOrWhiteSpace(DateCaptured) ? DBNull.Value : (object)DateCaptured;
                cmd.Parameters.Add("@FullyCaptured", SqlDbType.VarChar).Value = string.IsNullOrWhiteSpace(FullyCaptured) ? DBNull.Value : (object)FullyCaptured;
                cmd.Parameters.Add("@Documents", SqlDbType.VarChar).Value = string.IsNullOrWhiteSpace(Documents) ? DBNull.Value : (object)Documents;
                cmd.Parameters.Add("@Affordability", SqlDbType.VarChar).Value = string.IsNullOrWhiteSpace(Affordability) ? DBNull.Value : (object)Affordability;
                cmd.Parameters.Add("@EmpConf", SqlDbType.VarChar).Value = string.IsNullOrWhiteSpace(EmpConf) ? DBNull.Value : (object)EmpConf;
                cmd.Parameters.Add("@Verified", SqlDbType.VarChar).Value = string.IsNullOrWhiteSpace(Verified) ? DBNull.Value : (object)Verified;
                cmd.Parameters.Add("@Authorized", SqlDbType.VarChar).Value = string.IsNullOrWhiteSpace(Authorized) ? DBNull.Value : (object)Authorized;
                cmd.Parameters.Add("@Notes", SqlDbType.VarChar).Value = string.IsNullOrWhiteSpace(Notes) ? DBNull.Value : (object)Notes;

                // Add the WHERE clause parameter (assuming it is never null)
                cmd.Parameters.Add("@ApplicationID", SqlDbType.VarChar).Value = ApplicationID;

                try
                {
                    // Use the async version of Open to keep the method fully asynchronous
                    await connection.OpenAsync();
                    await cmd.ExecuteNonQueryAsync();
                }
                catch (Exception ex)
                {
                   // _db.WriteToEventLog(ex.Message);
                }
            }
        }

        private async Task InsertOutstanding(string ApplicationID, string DateCaptured, string FullyCaptured, string Documents, string Affordability, string EmpConf, string Verified, string Authorized, string Notes)
        {
            // Assuming clsDatabase and its methods are defined elsewhere
            clsDatabase _db = new clsDatabase();
            string ssql =
                @"INSERT INTO ApplicationUpdates 
              (ApplicationID, DateCaptured, FullyCaptured, Documents, Affordability, EmpConf, Verified, Authorized, Notes)
          VALUES 
              (@ApplicationID, @DateCaptured, @FullyCaptured, @Documents, @Affordability, @EmpConf, @Verified, @Authorized, @Notes)";

            // 'using' statements ensure database objects are properly closed and disposed
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            using (SqlCommand cmd = new SqlCommand(ssql, connection))
            {
                // --- Add all parameters from the SQL query ---

                // Add the primary key/identifier
                // Note: If ApplicationID is an auto-incrementing identity column in SQL Server,
                // you should remove it from the INSERT statement and this parameter list.
                cmd.Parameters.Add("@ApplicationID", SqlDbType.VarChar).Value = ApplicationID;

               
                // Handle the other string parameters. If the string is null, send DBNull.Value.
                cmd.Parameters.Add("@DateCaptured", SqlDbType.VarChar).Value = string.IsNullOrWhiteSpace(DateCaptured) ? DBNull.Value : (object)DateCaptured;
                cmd.Parameters.Add("@FullyCaptured", SqlDbType.VarChar).Value = string.IsNullOrWhiteSpace(FullyCaptured) ? DBNull.Value : (object)FullyCaptured;
                cmd.Parameters.Add("@Documents", SqlDbType.VarChar).Value = string.IsNullOrWhiteSpace(Documents) ? DBNull.Value : (object)Documents;
                cmd.Parameters.Add("@Affordability", SqlDbType.VarChar).Value = string.IsNullOrWhiteSpace(Affordability) ? DBNull.Value : (object)Affordability;
                cmd.Parameters.Add("@EmpConf", SqlDbType.VarChar).Value = string.IsNullOrWhiteSpace(EmpConf) ? DBNull.Value : (object)EmpConf;
                cmd.Parameters.Add("@Verified", SqlDbType.VarChar).Value = string.IsNullOrWhiteSpace(Verified) ? DBNull.Value : (object)Verified;
                cmd.Parameters.Add("@Authorized", SqlDbType.VarChar).Value = string.IsNullOrWhiteSpace(Authorized) ? DBNull.Value : (object)Authorized;
                cmd.Parameters.Add("@Notes", SqlDbType.VarChar).Value = string.IsNullOrWhiteSpace(Notes) ? DBNull.Value : (object)Notes;

                try
                {
                    // Use the async version of Open to keep the method fully asynchronous
                    await connection.OpenAsync();
                    await cmd.ExecuteNonQueryAsync();
                }
                catch (Exception ex)
                {
                    await UpdateOutstanding(ApplicationID, DateCaptured, FullyCaptured, Documents, Affordability, EmpConf, Verified, Authorized, Notes);
                    //_db.WriteToEventLog(ex.Message);
                }
            }
        }

    }
}
