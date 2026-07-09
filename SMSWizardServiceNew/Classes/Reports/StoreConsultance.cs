using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ZMD_Service;

namespace SMSWizardServiceCloud.Classes.Reports
{
    internal class StoreConsultance
    {
        public async Task Start()
        {
            DirectoryInfo di = new DirectoryInfo(@"C:\Hosting\ChallenorFinance\ReportData\ToProcess\StoreConsultance\");
            foreach (var fi in di.GetFiles("*.*"))
            {
                await ProcessFile(fi.Name);
            }
        }
        private async Task ProcessFile(string FileName)
        {
            int[] fieldLengths = { 7, 38, 4, 8, 10, 8, 33, 4 ,4 };

            DataTable _dt = await ExtractFixedWidthData(@"C:\Hosting\ChallenorFinance\ReportData\ToProcess\StoreConsultance\" + FileName, fieldLengths);
          
            foreach (DataRow row in _dt.Rows)
            {
               
                    await AddToDB(row[0].ToString(), row[1].ToString(), row[2].ToString(), row[5].ToString(), row[6].ToString());
                
             
            }
            //////// update count persantages


            //int TotalCount = await GetTotal(Month, year, "Count");

            //DataTable _dtCount = await GetDtSource(Month, year);
            //foreach (DataRow row in _dtCount.Rows)
            //{
            //    decimal count = Convert.ToDecimal(row[3].ToString()) * 100 / TotalCount;
            //    await UpdateCountPersantage(Month, year, row[2].ToString(), count.ToString("F2"));

            //}

            //int TotalApproved = await GetTotal(Month, year, "Approved");

            ////DataTable _dtApproved = await GetDtSource(Month, year);
            //foreach (DataRow row in _dtCount.Rows)
            //{
            //    decimal count = Convert.ToDecimal(row[4].ToString()) * 100 / TotalApproved;
            //    await UpdateApprovedPersantage(Month, year, row[2].ToString(), count.ToString("F2"));

            //}
            DateTime d = DateTime.Now;
            MoveFiles(@"C:\Hosting\ChallenorFinance\ReportData\ToProcess\", @"C:\Hosting\ChallenorFinance\ReportData\DoneProcessing\StoreConsultance\" + d.Year + @"\" + d.Month, FileName);
            Console.WriteLine("Dataadded");
        }

        private async Task AddToDB( string DealerID, string DealerName, string RepID, string ConsultantID, string ConsultantName)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"INSERT INTO StoreConsaltance
                         (DealerID, DealerName, RepID, ConsultantID, ConsultantName)
VALUES        (@DealerID,@DealerName,@RepID,@ConsultantID,@ConsultantName)";
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;

                cmd.Parameters.Add("@DealerID", SqlDbType.NVarChar).Value = DealerID;
                cmd.Parameters.Add("@DealerName", SqlDbType.NVarChar).Value = DealerName;
                cmd.Parameters.Add("@RepID", SqlDbType.NVarChar).Value = RepID;
                cmd.Parameters.Add("@ConsultantID", SqlDbType.NVarChar).Value = ConsultantID;
                cmd.Parameters.Add("@ConsultantName", SqlDbType.NVarChar).Value = ConsultantName;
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

        private void MoveFiles(string sourcePath, string DestinationPath, string FileName)
        {
            DateTime d = DateTime.Now;
            if (!Directory.Exists(DestinationPath))
                Directory.CreateDirectory(DestinationPath);

            File.Move(sourcePath + FileName, DestinationPath + @"\" + FileName);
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

            int lineNumber = 0;
            int Skiplines = 9;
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
                        if(lineNumber <= Skiplines)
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

    }
}
