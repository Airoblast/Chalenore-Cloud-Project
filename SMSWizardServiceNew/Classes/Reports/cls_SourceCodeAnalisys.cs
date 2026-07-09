using DocumentFormat.OpenXml.Bibliography;
using DocumentFormat.OpenXml.Spreadsheet;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ZMD_Service;

namespace SMSWizardServiceCloud.Classes.Reports
{
    internal class cls_SourceCodeAnalisys
    {
        public async Task Start()
        {
            DirectoryInfo di = new DirectoryInfo(@"C:\Hosting\ChallenorFinance\ReportData\ToProcess\SCA\");
            foreach (var fi in di.GetFiles("*.*"))
            {
              await  ProcessFile(fi.Name);
            }
        }

        private async Task ProcessFile(string FileName)
        {
            int[] fieldLengths = { 12, 27, 5, 10, 10 };

            DataTable _dt = await ExtractFixedWidthData(@"C:\Hosting\ChallenorFinance\ReportData\ToProcess\SCA\" + FileName, fieldLengths);
            string Month = await ExtractMonth(@"C:\Hosting\ChallenorFinance\ReportData\ToProcess\SCA\" + FileName);
            string year = await ExtractYear(@"C:\Hosting\ChallenorFinance\ReportData\ToProcess\SCA\" + FileName);
            int i = 0;
            foreach (DataRow row in _dt.Rows)
            {
                if (i >= 16)
                {
                    await AddToDB(Month, year, row[1].ToString(), row[2].ToString(), row[3].ToString(), row[4].ToString(), "01-" + Month + "-" + year);
                }
                i++;
            }
            //////// update count persantages


            int TotalCount = await GetTotal(Month, year, "Count");

            DataTable _dtCount = await GetDtSource(Month, year);
            foreach (DataRow row in _dtCount.Rows)
            {
                decimal count = Convert.ToDecimal(row[3].ToString()) * 100 / TotalCount;
                await UpdateCountPersantage(Month, year, row[2].ToString(), count.ToString("F2"));

            }

            int TotalApproved = await GetTotal(Month, year, "Approved");

            //DataTable _dtApproved = await GetDtSource(Month, year);
            foreach (DataRow row in _dtCount.Rows)
            {
                decimal count = Convert.ToDecimal(row[4].ToString()) * 100 / TotalApproved;
                await UpdateApprovedPersantage(Month, year, row[2].ToString(), count.ToString("F2"));

            }
            MoveFiles(@"C:\Hosting\ChallenorFinance\ReportData\ToProcess\", @"C:\Hosting\ChallenorFinance\ReportData\DoneProcessing\SCA\" + year + @"\" + Month, FileName);
            Console.WriteLine("Dataadded");
        }
        private void MoveFiles(string sourcePath, string DestinationPath, string FileName)
        {
            DateTime d = DateTime.Now;
            if (!Directory.Exists(DestinationPath))
                Directory.CreateDirectory(DestinationPath);

            File.Move(sourcePath + FileName, DestinationPath + @"\" + FileName);
        }
        private async Task AddToDB(string Month, string year, string Source, string Count, string Approved, string Declined, string date)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"INSERT INTO Source_Code_Analysis
                  (Month, Year, Source, Count, Approved, Declined, Date)
VALUES     (@Month,@Year,@Source,@Count,@Approved,@Declined, @Date)";
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;

                cmd.Parameters.Add("@Month", SqlDbType.NVarChar).Value = Month;
                cmd.Parameters.Add("@year", SqlDbType.NVarChar).Value = year;
                cmd.Parameters.Add("@Source", SqlDbType.NVarChar).Value = Source;
                cmd.Parameters.Add("@Count", SqlDbType.NVarChar).Value = Count;
                cmd.Parameters.Add("@Approved", SqlDbType.NVarChar).Value = Approved;
                cmd.Parameters.Add("@Declined", SqlDbType.NVarChar).Value = Declined;
                cmd.Parameters.Add("@Date", SqlDbType.NVarChar).Value = date;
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

        private async Task UpdateCountPersantage(string Month, string year, string Source, string Count)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"UPDATE    Source_Code_Analysis
SET           MonthCountPer = @Count
WHERE     (Month = @Month) AND (Year = @Year) AND (Source = @Source)";
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;

                cmd.Parameters.Add("@Month", SqlDbType.NVarChar).Value = Month;
                cmd.Parameters.Add("@year", SqlDbType.NVarChar).Value = year;
                cmd.Parameters.Add("@Source", SqlDbType.NVarChar).Value = Source;
                cmd.Parameters.Add("@Count", SqlDbType.NVarChar).Value = Count;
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
        private async Task UpdateApprovedPersantage(string Month, string year, string Source, string Count)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"UPDATE    Source_Code_Analysis
SET           MonthApprovedPer = @Count
WHERE     (Month = @Month) AND (Year = @Year) AND (Source = @Source)";
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;

                cmd.Parameters.Add("@Month", SqlDbType.NVarChar).Value = Month;
                cmd.Parameters.Add("@year", SqlDbType.NVarChar).Value = year;
                cmd.Parameters.Add("@Source", SqlDbType.NVarChar).Value = Source;
                cmd.Parameters.Add("@Count", SqlDbType.NVarChar).Value = Count;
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

            int lineNumber = 16;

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

                        dataTable.Rows.Add(newRow); // Add the populated row to the DataTable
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

        public async Task<string> ExtractMonth(string filePath)
        {

            const Int32 BufferSize = 128;
            using (var fileStream = File.OpenRead(filePath))
            using (var streamReader = new StreamReader(fileStream, Encoding.UTF8, true, BufferSize))
            {
                String line;
                int i = 0;
                while ((line = streamReader.ReadLine()) != null)
                {
                    if(i == 4)
                    {
                        string MonthNum = line.Substring(32, 2);
                        if (MonthNum == " 1") { return "January"; }
                        if (MonthNum == " 2") { return "February"; }
                        if (MonthNum == " 3") { return "March"; }
                        if (MonthNum == " 4") { return "April"; }
                        if (MonthNum == " 5") { return "May"; }
                        if (MonthNum == " 6") { return "June"; }
                        if (MonthNum == " 7") { return "July"; }
                        if (MonthNum == " 8") { return "August"; }
                        if (MonthNum == " 9") { return "September"; }
                        if (MonthNum == "10") { return "October"; }
                        if (MonthNum == "11") { return "November"; }
                        if (MonthNum == "12") { return "December"; }

                    }
                    i++;
                    // Process line
                }
                return "";
            }
        }

        public async Task<string> ExtractYear(string filePath)
        {

            const Int32 BufferSize = 128;
            using (var fileStream = File.OpenRead(filePath))
            using (var streamReader = new StreamReader(fileStream, Encoding.UTF8, true, BufferSize))
            {
                String line;
                int i = 0;
                while ((line = streamReader.ReadLine()) != null)
                {
                    if (i == 4)
                    {
                        return "20" + line.Substring(35, 2);

                    }
                    i++;
                    // Process line
                }
                return "";
            }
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


        private async Task<int> GetTotal(string Month, string Year, string Source)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";




            ssql = @"SELECT     Month, Year, SUM(Count) AS Count, SUM(Approved) AS Approved
FROM        Source_Code_Analysis
where (Month = @Month) AND (Year = @Year)
GROUP BY Month, Year";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;

                cmd.Parameters.Add("@Month", SqlDbType.NVarChar).Value = Month;
                cmd.Parameters.Add("@year", SqlDbType.NVarChar).Value = Year;
                da.SelectCommand = cmd;
                da.Fill(dt);
              if(Source == "Count")
                {
                    return Convert.ToInt16(dt.Rows[0]["Count"].ToString());
                }
                if (Source == "Approved")
                {
                    return Convert.ToInt16(dt.Rows[0]["Approved"].ToString());
                }
                return 0;
            }
        }

        private async Task<DataTable> GetDtSource(string Month, string Year)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";




            ssql = @"SELECT     Month, Year, Source, Count, Approved
FROM        Source_Code_Analysis
where (Month = @Month) AND (Year = @Year)";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;

                cmd.Parameters.Add("@Month", SqlDbType.NVarChar).Value = Month;
                cmd.Parameters.Add("@year", SqlDbType.NVarChar).Value = Year;
                da.SelectCommand = cmd;
                da.Fill(dt);
                
                return dt;
            }
        }

    }
}
