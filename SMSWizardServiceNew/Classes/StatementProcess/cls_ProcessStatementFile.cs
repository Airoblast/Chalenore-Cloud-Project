using DocumentFormat.OpenXml.Office.Word;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ZMD_Service;

namespace SMSWizardServiceCloud.Classes.StatementProcess
{
    internal class cls_ProcessStatementFile
    {

        public async Task Start()
        {
           
            clsDatabase _db = new clsDatabase();
            string connection = _db.ConnectionString();
            if (connection.Contains("PPR"))
            {
                return;
            }
            _db.WriteToEventLog("Statement Data Process started");
            try
            {
                DirectoryInfo di = new DirectoryInfo(@"C:\Hosting\ChallenorFinance\ReportData\ToProcess\StatementData\");

                foreach (var fi in di.GetFiles("*.*"))
                {
                    await ProcessFileFile1(fi.FullName);
                    //MoveFiles(@"C:\Hosting\ChallenorFinance\ReportData\ToProcess\StatementData\", @"C:\Hosting\ChallenorFinance\ReportData\DoneProcessing\StatementData\", fi.Name);

                }
                foreach (var fi in di.GetFiles("*.*"))
                {
                    //await ProcessFileFile1(fi.FullName);
                    MoveFiles(@"C:\Hosting\ChallenorFinance\ReportData\ToProcess\StatementData\", @"C:\Hosting\ChallenorFinance\ReportData\DoneProcessing\StatementData\", fi.Name);

                }

            }
            catch (Exception ex)
            {
                _db.WriteToEventLog(ex.Message);
            }
        }

        private async Task ProcessFileFile1(string FileName)
        {

            try
            {
                DataTable _dt = await ReadPipeDelimitedFile(FileName);
                int i = 0;
                int value = 0;
                string BatchNo = await PostBatch();
                //string BatchNo = "B000040";
                if(_dt == null || _dt.Rows.Count == 0)
                {
                    clsDatabase _db = new clsDatabase();
                    _db.WriteToEventLog("No data found in file: " + FileName);
                    return;
                }
                foreach (DataRow row in _dt.Rows)
                {
                    await InsertStatementDataOpeningAsync(row, BatchNo, 0);
                    await InsertStatementDataAsync(row, BatchNo, 0);
                    if (row[35].ToString() != "")
                    {
                        await InsertStatementDataAsync(row, BatchNo, 5);
                    }
                    if (row[40].ToString() != "")
                    {
                        await InsertStatementDataAsync(row, BatchNo, 10);
                    }
                    if (row[45].ToString() != "")
                    {
                        await InsertStatementDataAsync(row, BatchNo, 15);
                    }
                    if (row[50].ToString() != "")
                    {
                        await InsertStatementDataAsync(row, BatchNo, 20);
                    }
                    if (row[55].ToString() != "")
                    {
                        await InsertStatementDataAsync(row, BatchNo, 25);
                    }
                    if (row[60].ToString() != "")
                    {
                        await InsertStatementDataAsync(row, BatchNo, 30);
                    }
                    if (row[65].ToString() != "")
                    {
                        await InsertStatementDataAsync(row, BatchNo, 35);
                    }
                    if (row[70].ToString() != "")
                    {
                        await InsertStatementDataAsync(row, BatchNo, 40);
                    }
                    if (row[75].ToString() != "")
                    {
                        await InsertStatementDataAsync(row, BatchNo, 45);
                    }
                    if (row[80].ToString() != "")
                    {
                        await InsertStatementDataAsync(row, BatchNo, 50);
                    }
                    if (row[85].ToString() != "")
                    {
                        await InsertStatementDataAsync(row, BatchNo, 55);
                    }
                    if (row[90].ToString() != "")
                    {
                        await InsertStatementDataAsync(row, BatchNo, 60);
                    }
                    if (row[95].ToString() != "")
                    {
                        await InsertStatementDataAsync(row, BatchNo, 65);
                    }
                    if (row[100].ToString() != "")
                    {
                        await InsertStatementDataAsync(row, BatchNo, 70);
                    }
                    ///////////Extras
                    try
                    {
                        if (row[105].ToString() != "")
                        {
                            await InsertStatementDataAsync(row, BatchNo, 75);
                        }
                        if (row[110].ToString() != "")
                        {
                            await InsertStatementDataAsync(row, BatchNo, 80);
                        }
                        if (row[115].ToString() != "")
                        {
                            await InsertStatementDataAsync(row, BatchNo, 85);
                        }
                        if (row[120].ToString() != "")
                        {
                            await InsertStatementDataAsync(row, BatchNo, 90);
                        }
                        if (row[125].ToString() != "")
                        {
                            await InsertStatementDataAsync(row, BatchNo, 95);
                        }
                        if (row[130].ToString() != "")
                        {
                            await InsertStatementDataAsync(row, BatchNo, 100);
                        }
                        if (row[135].ToString() != "")
                        {
                            await InsertStatementDataAsync(row, BatchNo, 105);
                        }
                        if (row[140].ToString() != "")
                        {
                            await InsertStatementDataAsync(row, BatchNo, 110);
                        }
                        if (row[145].ToString() != "")
                        {
                            await InsertStatementDataAsync(row, BatchNo, 115);
                        }
                    }
                    catch
                    {

                    }
                   
                
                    await InsertStatementDataClosingAsync(row, BatchNo, 0);
                }
                try
                {
                    await MarkZeroBalance(BatchNo);
                    await GetExclusions(BatchNo);
                }
                catch (Exception ex)
                {
                    clsDatabase _db = new clsDatabase();
                    _db.WriteToEventLog(ex.Message);
                }

            }
            catch (Exception ex)
            {
                clsDatabase _db = new clsDatabase();
                _db.WriteToEventLog(ex.Message);
            }
           
        }

        private async Task MarkZeroBalance(string BatchId)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand command = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
            @"
        UPDATE       BatchStatementItems
SET                Status = 'Zero Balance'
WHERE        (ClosingBalance = 0) AND (BatchNo = @BatchID)";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                command.Connection = connection;
                command.CommandText = ssql;


                command.Parameters.Add("@BatchID", SqlDbType.NVarChar).Value = BatchId;





                try
                {
                    command.ExecuteNonQuery();
                    //return BatchNo;


                }
                catch (Exception ex)
                {

                   // return "";
                }

            }
        }

        public async Task GetExclusions(string BatchNo)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";




            ssql = @"SELECT        Id, BatchNo, Status, AccountNo
FROM            BatchStatementItems
WHERE        (Description LIKE N'%REC Bank DEP%') AND (Value = -9.68 OR
                         Value = -9.60)";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(dt);

            }
            foreach (DataRow row in dt.Rows)
            {
                await MarkExclusion(BatchNo, row["AccountNo"].ToString());
            }
        }
        private async Task MarkExclusion(string BatchId, string AccountNo)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand command = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
            @"
        UPDATE       BatchStatementItems
SET                Status = 'Exclude'
WHERE        (Description LIKE N'%REC Bank DEP%') AND (BatchNo = @BatchID) AND (AccountNo = @AccountNo)";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                command.Connection = connection;
                command.CommandText = ssql;



                command.Parameters.Add("@AccountNo", SqlDbType.NVarChar).Value = AccountNo;
                command.Parameters.Add("@BatchID", SqlDbType.NVarChar).Value = BatchId;





                try
                {
                    command.ExecuteNonQuery();
                    //return BatchNo;


                }
                catch (Exception ex)
                {

                    // return "";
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

        public async Task<DataTable> ReadPipeDelimitedFile(string filePath)
        {
            DataTable dataTable = new DataTable();

            try
            {
                // Read all lines from the file
                string[] lines = File.ReadAllLines(filePath);

                if (lines.Length == 0)
                {
                    return dataTable; // Return empty DataTable if file is empty
                }

                // --- Step 1: Process Headers (First Line) ---

                // Assuming the first line contains the column headers
                string[] headers = lines[0].Split('|');

                // Add columns to the DataTable
                int hi = 0;
                foreach (string header in headers)
                {
                    // Normalize column names (e.g., trim whitespace)
                    dataTable.Columns.Add(hi.ToString());
                    hi++;
                }

                // --- Step 2: Process Data Rows (Remaining Lines) ---

                // Iterate through the remaining lines (starting from index 1)
                for (int i = 1; i < lines.Length; i++)
                {
                    string line = lines[i];
                    // Split the line by the pipe delimiter
                    string[] fields = line.Split('|');

                    // Ensure the number of fields matches the number of columns
                    //if (fields.Length == dataTable.Columns.Count)
                   // {
                        // Create a new DataRow and add the fields
                        DataRow dataRow = dataTable.NewRow();
                        for (int j = 0; j < fields.Length; j++)
                        {
                            // Assign values to the row
                            dataRow[j] = fields[j].Trim();
                        }
                        // Add the populated row to the DataTable
                        dataTable.Rows.Add(dataRow);
                    //}
                    //else
                   // {
                        // Handle lines with mismatched columns if necessary
                        Console.WriteLine($"Skipped row {i + 1} due to column count mismatch.");
                   // }
                }
            }
            catch (Exception ex)
            {
                dataTable = null;
                Console.WriteLine($"An error occurred: {ex.Message}");
                // Handle file not found or other IO exceptions
            }

            return dataTable;
        }


        public async Task<string> PostBatch()
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand command = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
            @"
        INSERT INTO BatchHeader
                         (BatchNo, Date, Template)
VALUES        (@BatchNo, GETDATE(),@Template);";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                command.Connection = connection;
                command.CommandText = ssql;

                string BatchNo = _db.Get_NextNo("BatchNo", "B", 6);

                command.Parameters.Add("@BatchNo", SqlDbType.NVarChar).Value = BatchNo;

                command.Parameters.AddWithValue("@Template", "Statements");



                try
                {
                    command.ExecuteNonQuery();
                    return BatchNo;


                }
                catch (Exception ex)
                {

                    return "";
                }

            }

        }
        public async Task InsertStatementDataAsync(DataRow data, string BatchNo, int offset)
        {
            clsDatabase _db = new clsDatabase();
            // SQL INSERT statement with parameters for all columns.
            string sql = @"
            INSERT INTO BatchStatementItems (BatchNo,
                Excl, Cellphone, WhatsApp, Email, Initials, Forename1, Surname,
                PostalAddress1, PostalAddress2, PostalAddress3, PostalAddress4, PostalCode,
                StartDate, EndDate, AccountNo, TermsInMonths, OpeningBalance, ClosingBalance,
                Days120, Days90, Days60, Days30, CurrentTotal, OutstBal, Instlm, TotalArrear,
                UTDMsg1, UTDMsg2, ARRMsg1, ARRMsg2, DBCR, TranDate, Reference, Description, Value
            ) VALUES (@BatchNo,
                @Excl, @Cellphone, @WhatsApp, @Email, @Initials, @Forename1, @Surname,
                @PostalAddress1, @PostalAddress2, @PostalAddress3, @PostalAddress4, @PostalCode,
                @StartDate, @EndDate, @AccountNo, @TermsInMonths, @OpeningBalance, @ClosingBalance,
                @Days120, @Days90, @Days60, @Days30, @Current, @OutstBal, @Instlm, @TotalArrear,
                @UTDMsg1, @UTDMsg2, @ARRMsg1, @ARRMsg2, @DBCR, @TranDate, @Reference, @Description, @Value
            );";

            // Using 'using' statements to ensure proper disposal of SQL objects.
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                using (SqlCommand command = new SqlCommand(sql, connection))
                {
                    // Add parameters to the SQL command.
                    // Use DBNull.Value for nullable string properties if they are null in the model.
                    command.Parameters.Add("@Excl", SqlDbType.NVarChar, 50).Value = (object)data[0].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@BatchNo", SqlDbType.NVarChar, 50).Value = BatchNo;
                    command.Parameters.Add("@Cellphone", SqlDbType.NVarChar, 20).Value = (object)data[1].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@WhatsApp", SqlDbType.NVarChar, 20).Value = (object)data[2].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@Email", SqlDbType.NVarChar, 100).Value = (object)data[3].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@Initials", SqlDbType.NVarChar, 10).Value = (object)data[4].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@Forename1", SqlDbType.NVarChar, 100).Value = (object)data[5].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@Surname", SqlDbType.NVarChar, 100).Value = (object)data[6].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@PostalAddress1", SqlDbType.NVarChar, 255).Value = (object)data[7].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@PostalAddress2", SqlDbType.NVarChar, 255).Value = (object)data[8].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@PostalAddress3", SqlDbType.NVarChar, 255).Value = (object)data[9].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@PostalAddress4", SqlDbType.NVarChar, 255).Value = (object)data[10].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@PostalCode", SqlDbType.NVarChar, 10).Value = (object)data[11].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@StartDate", SqlDbType.DateTime).Value = Convert.ToDateTime(data[12].ToString().Replace(" ", "0"));
                    command.Parameters.Add("@EndDate", SqlDbType.DateTime).Value = Convert.ToDateTime(data[13].ToString().Replace(" ", "0"));
                    command.Parameters.Add("@AccountNo", SqlDbType.NVarChar, 50).Value = (object)data[14].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@TermsInMonths", SqlDbType.Int).Value = data[15].ToString();
                    command.Parameters.Add("@OpeningBalance", SqlDbType.Decimal).Value = data[16].ToString();
                    command.Parameters.Add("@ClosingBalance", SqlDbType.Decimal).Value = data[17].ToString();
                    command.Parameters.Add("@Days120", SqlDbType.Decimal).Value = data[18].ToString();
                    command.Parameters.Add("@Days90", SqlDbType.Decimal).Value = data[19].ToString();
                    command.Parameters.Add("@Days60", SqlDbType.Decimal).Value = data[20].ToString();
                    command.Parameters.Add("@Days30", SqlDbType.Decimal).Value = data[21].ToString();
                    command.Parameters.Add("@Current", SqlDbType.Decimal).Value = data[22].ToString();
                    command.Parameters.Add("@OutstBal", SqlDbType.Decimal).Value = data[23].ToString();
                    command.Parameters.Add("@Instlm", SqlDbType.Decimal).Value = data[24].ToString();
                    command.Parameters.Add("@TotalArrear", SqlDbType.Decimal).Value = data[25].ToString();
                    command.Parameters.Add("@UTDMsg1", SqlDbType.NVarChar, 255).Value = (object)data[26].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@UTDMsg2", SqlDbType.NVarChar, 255).Value = (object)data[27].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@ARRMsg1", SqlDbType.NVarChar, 255).Value = (object)data[28].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@ARRMsg2", SqlDbType.NVarChar, 255).Value = (object)data[29].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@DBCR", SqlDbType.NVarChar, 10).Value = (object)data[30 + offset].ToString() ?? DBNull.Value;
                    if(data[31 + offset].ToString() == "")
                    {
                        command.Parameters.Add("@TranDate", SqlDbType.DateTime).Value = DBNull.Value;
                    }else { command.Parameters.Add("@TranDate", SqlDbType.DateTime).Value = (object)data[31 + offset].ToString(); }

                        command.Parameters.Add("@Reference", SqlDbType.NVarChar, 100).Value = (object)data[32 + offset].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@Description", SqlDbType.NVarChar, 500).Value = (object)data[33 + offset].ToString() ?? DBNull.Value;
                    if (data[34 + offset].ToString() == "")
                    {
                        command.Parameters.Add("@Value", SqlDbType.Decimal).Value = DBNull.Value;
                    }
                    else { command.Parameters.Add("@Value", SqlDbType.Decimal).Value = (object)data[34 + offset].ToString(); }


                    // Open the database connection asynchronously.
                    await connection.OpenAsync();
                    // Execute the SQL command and return the number of rows affected.
                    
                    try
                    {
                        await command.ExecuteNonQueryAsync();

                    }
                    catch (Exception ex)
                    {
                        _db.WriteToEventLog(ex.Message);

                    }
                }
            }
        }

        public async Task InsertStatementDataOpeningAsync(DataRow data, string BatchNo, int offset)
        {
            clsDatabase _db = new clsDatabase();
            // SQL INSERT statement with parameters for all columns.
            string sql = @"
            INSERT INTO BatchStatementItems (BatchNo,
                Excl, Cellphone, WhatsApp, Email, Initials, Forename1, Surname,
                PostalAddress1, PostalAddress2, PostalAddress3, PostalAddress4, PostalCode,
                StartDate, EndDate, AccountNo, TermsInMonths, OpeningBalance, ClosingBalance,
                Days120, Days90, Days60, Days30, CurrentTotal, OutstBal, Instlm, TotalArrear,
                UTDMsg1, UTDMsg2, ARRMsg1, ARRMsg2, DBCR, TranDate, Reference, Description, Value
            ) VALUES (@BatchNo,
                @Excl, @Cellphone, @WhatsApp, @Email, @Initials, @Forename1, @Surname,
                @PostalAddress1, @PostalAddress2, @PostalAddress3, @PostalAddress4, @PostalCode,
                @StartDate, @EndDate, @AccountNo, @TermsInMonths, @OpeningBalance, @ClosingBalance,
                @Days120, @Days90, @Days60, @Days30, @Current, @OutstBal, @Instlm, @TotalArrear,
                @UTDMsg1, @UTDMsg2, @ARRMsg1, @ARRMsg2, @DBCR, @TranDate, @Reference, @Description, @Value
            );";

            // Using 'using' statements to ensure proper disposal of SQL objects.
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                using (SqlCommand command = new SqlCommand(sql, connection))
                {
                    // Add parameters to the SQL command.
                    // Use DBNull.Value for nullable string properties if they are null in the model.
                    command.Parameters.Add("@Excl", SqlDbType.NVarChar, 50).Value = (object)data[0].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@BatchNo", SqlDbType.NVarChar, 50).Value = BatchNo;
                    command.Parameters.Add("@Cellphone", SqlDbType.NVarChar, 20).Value = (object)data[1].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@WhatsApp", SqlDbType.NVarChar, 20).Value = (object)data[2].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@Email", SqlDbType.NVarChar, 100).Value = (object)data[3].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@Initials", SqlDbType.NVarChar, 10).Value = (object)data[4].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@Forename1", SqlDbType.NVarChar, 100).Value = (object)data[5].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@Surname", SqlDbType.NVarChar, 100).Value = (object)data[6].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@PostalAddress1", SqlDbType.NVarChar, 255).Value = (object)data[7].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@PostalAddress2", SqlDbType.NVarChar, 255).Value = (object)data[8].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@PostalAddress3", SqlDbType.NVarChar, 255).Value = (object)data[9].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@PostalAddress4", SqlDbType.NVarChar, 255).Value = (object)data[10].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@PostalCode", SqlDbType.NVarChar, 10).Value = (object)data[11].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@StartDate", SqlDbType.DateTime).Value = Convert.ToDateTime(data[12].ToString().Replace(" ", "0"));
                    command.Parameters.Add("@EndDate", SqlDbType.DateTime).Value = Convert.ToDateTime(data[13].ToString().Replace(" ", "0"));
                    command.Parameters.Add("@AccountNo", SqlDbType.NVarChar, 50).Value = (object)data[14].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@TermsInMonths", SqlDbType.Int).Value = data[15].ToString();
                    command.Parameters.Add("@OpeningBalance", SqlDbType.Decimal).Value = data[16].ToString();
                    command.Parameters.Add("@ClosingBalance", SqlDbType.Decimal).Value = data[17].ToString();
                    command.Parameters.Add("@Days120", SqlDbType.Decimal).Value = data[18].ToString();
                    command.Parameters.Add("@Days90", SqlDbType.Decimal).Value = data[19].ToString();
                    command.Parameters.Add("@Days60", SqlDbType.Decimal).Value = data[20].ToString();
                    command.Parameters.Add("@Days30", SqlDbType.Decimal).Value = data[21].ToString();
                    command.Parameters.Add("@Current", SqlDbType.Decimal).Value = data[22].ToString();
                    command.Parameters.Add("@OutstBal", SqlDbType.Decimal).Value = data[23].ToString();
                    command.Parameters.Add("@Instlm", SqlDbType.Decimal).Value = data[24].ToString();
                    command.Parameters.Add("@TotalArrear", SqlDbType.Decimal).Value = data[25].ToString();
                    command.Parameters.Add("@UTDMsg1", SqlDbType.NVarChar, 255).Value = (object)data[26].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@UTDMsg2", SqlDbType.NVarChar, 255).Value = (object)data[27].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@ARRMsg1", SqlDbType.NVarChar, 255).Value = (object)data[28].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@ARRMsg2", SqlDbType.NVarChar, 255).Value = (object)data[29].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@DBCR", SqlDbType.NVarChar, 10).Value = "";
                   
                      
                    command.Parameters.Add("@TranDate", SqlDbType.DateTime).Value = Convert.ToDateTime(data[12].ToString().Replace(" ", "0"));
                    command.Parameters.Add("@Reference", SqlDbType.NVarChar, 100).Value = " ";
                    command.Parameters.Add("@Description", SqlDbType.NVarChar, 500).Value = "Month Opening Balance";
                    command.Parameters.Add("@Value", SqlDbType.Decimal).Value = data[16].ToString(); 


                    // Open the database connection asynchronously.
                    await connection.OpenAsync();
                    // Execute the SQL command and return the number of rows affected.

                    try
                    {
                        await command.ExecuteNonQueryAsync();

                    }
                    catch (Exception ex)
                    {
                        _db.WriteToEventLog(ex.Message);

                    }
                }
            }
        }

        public async Task InsertStatementDataClosingAsync(DataRow data, string BatchNo, int offset)
        {
            clsDatabase _db = new clsDatabase();
            // SQL INSERT statement with parameters for all columns.
            string sql = @"
            INSERT INTO BatchStatementItems (BatchNo,
                Excl, Cellphone, WhatsApp, Email, Initials, Forename1, Surname,
                PostalAddress1, PostalAddress2, PostalAddress3, PostalAddress4, PostalCode,
                StartDate, EndDate, AccountNo, TermsInMonths, OpeningBalance, ClosingBalance,
                Days120, Days90, Days60, Days30, CurrentTotal, OutstBal, Instlm, TotalArrear,
                UTDMsg1, UTDMsg2, ARRMsg1, ARRMsg2, DBCR, TranDate, Reference, Description, Value
            ) VALUES (@BatchNo,
                @Excl, @Cellphone, @WhatsApp, @Email, @Initials, @Forename1, @Surname,
                @PostalAddress1, @PostalAddress2, @PostalAddress3, @PostalAddress4, @PostalCode,
                @StartDate, @EndDate, @AccountNo, @TermsInMonths, @OpeningBalance, @ClosingBalance,
                @Days120, @Days90, @Days60, @Days30, @Current, @OutstBal, @Instlm, @TotalArrear,
                @UTDMsg1, @UTDMsg2, @ARRMsg1, @ARRMsg2, @DBCR, @TranDate, @Reference, @Description, @Value
            );";

            // Using 'using' statements to ensure proper disposal of SQL objects.
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                using (SqlCommand command = new SqlCommand(sql, connection))
                {
                    // Add parameters to the SQL command.
                    // Use DBNull.Value for nullable string properties if they are null in the model.
                    command.Parameters.Add("@Excl", SqlDbType.NVarChar, 50).Value = (object)data[0].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@BatchNo", SqlDbType.NVarChar, 50).Value = BatchNo;
                    command.Parameters.Add("@Cellphone", SqlDbType.NVarChar, 20).Value = (object)data[1].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@WhatsApp", SqlDbType.NVarChar, 20).Value = (object)data[2].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@Email", SqlDbType.NVarChar, 100).Value = (object)data[3].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@Initials", SqlDbType.NVarChar, 10).Value = (object)data[4].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@Forename1", SqlDbType.NVarChar, 100).Value = (object)data[5].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@Surname", SqlDbType.NVarChar, 100).Value = (object)data[6].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@PostalAddress1", SqlDbType.NVarChar, 255).Value = (object)data[7].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@PostalAddress2", SqlDbType.NVarChar, 255).Value = (object)data[8].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@PostalAddress3", SqlDbType.NVarChar, 255).Value = (object)data[9].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@PostalAddress4", SqlDbType.NVarChar, 255).Value = (object)data[10].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@PostalCode", SqlDbType.NVarChar, 10).Value = (object)data[11].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@StartDate", SqlDbType.DateTime).Value = Convert.ToDateTime(data[12].ToString().Replace(" ", "0"));
                    command.Parameters.Add("@EndDate", SqlDbType.DateTime).Value = Convert.ToDateTime(data[13].ToString().Replace(" ", "0"));
                    command.Parameters.Add("@AccountNo", SqlDbType.NVarChar, 50).Value = (object)data[14].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@TermsInMonths", SqlDbType.Int).Value = data[15].ToString();
                    command.Parameters.Add("@OpeningBalance", SqlDbType.Decimal).Value = data[16].ToString();
                    command.Parameters.Add("@ClosingBalance", SqlDbType.Decimal).Value = data[17].ToString();
                    command.Parameters.Add("@Days120", SqlDbType.Decimal).Value = data[18].ToString();
                    command.Parameters.Add("@Days90", SqlDbType.Decimal).Value = data[19].ToString();
                    command.Parameters.Add("@Days60", SqlDbType.Decimal).Value = data[20].ToString();
                    command.Parameters.Add("@Days30", SqlDbType.Decimal).Value = data[21].ToString();
                    command.Parameters.Add("@Current", SqlDbType.Decimal).Value = data[22].ToString();
                    command.Parameters.Add("@OutstBal", SqlDbType.Decimal).Value = data[23].ToString();
                    command.Parameters.Add("@Instlm", SqlDbType.Decimal).Value = data[24].ToString();
                    command.Parameters.Add("@TotalArrear", SqlDbType.Decimal).Value = data[25].ToString();
                    command.Parameters.Add("@UTDMsg1", SqlDbType.NVarChar, 255).Value = (object)data[26].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@UTDMsg2", SqlDbType.NVarChar, 255).Value = (object)data[27].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@ARRMsg1", SqlDbType.NVarChar, 255).Value = (object)data[28].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@ARRMsg2", SqlDbType.NVarChar, 255).Value = (object)data[29].ToString() ?? DBNull.Value;
                    command.Parameters.Add("@DBCR", SqlDbType.NVarChar, 10).Value = "";


                    command.Parameters.Add("@TranDate", SqlDbType.DateTime).Value = Convert.ToDateTime(data[13].ToString().Replace(" ", "0"));
                    command.Parameters.Add("@Reference", SqlDbType.NVarChar, 100).Value = " ";
                    command.Parameters.Add("@Description", SqlDbType.NVarChar, 500).Value = "Month Closing Balance";
                    command.Parameters.Add("@Value", SqlDbType.Decimal).Value = "0";


                    // Open the database connection asynchronously.
                    await connection.OpenAsync();
                    // Execute the SQL command and return the number of rows affected.

                    try
                    {
                        await command.ExecuteNonQueryAsync();

                    }
                    catch (Exception ex)
                    {
                        _db.WriteToEventLog(ex.Message);

                    }
                }
            }
        }
    }
}
