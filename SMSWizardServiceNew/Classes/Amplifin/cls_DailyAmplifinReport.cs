using ClosedXML.Excel;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ZMD_Service;
using ZMD_Service.Classes;

namespace SMSWizardServiceCloud.Classes.Amplifin
{
    public class cls_DailyAmplifinReport
    {
        public async Task ProcessReport()
        {
            try
            {
                clsDatabase _db = new clsDatabase();
                DataTable dt = new DataTable();
                string ssql = @"
                   SELECT 
    data.Acc, 
    data.[Full First Name] AS FullFirstName, 
    data.Surname, 
    Amplifin_Instalments.ActionDate, 
    Amplifin_Mandates.InstalmentAmount, 
    
    -- Replaced the raw number with this CASE statement
    CASE Amplifin_Mandates.PaymentCycle
        WHEN 0 THEN 'Weekly'
        WHEN 1 THEN 'Every 2 weeks'
        WHEN 2 THEN 'Monthly'
        WHEN 3 THEN 'Once-off'
        WHEN 4 THEN 'Monthly by rule'
        WHEN 7 THEN 'Every 3 months (Quarterly)'
        WHEN 8 THEN 'Every 6 months'
        WHEN 9 THEN 'Every 12 months (Annually)'
        ELSE CAST(Amplifin_Mandates.PaymentCycle AS VARCHAR) -- Fallback just in case
    END AS PaymentCycleDescription,
    
    Amplifin_Mandates.RecordID, 
    Amplifin_Mandates.ClientNo, 
    Amplifin_Mandates.LoanRefNo, 
    Amplifin_Mandates.TotalAmount, 
    Amplifin_Mandates.FirstDate, 
    Amplifin_Mandates.Status AS MandateStatus, 
    Amplifin_Instalments.Status AS InstallmentStatus, 
    Amplifin_Instalments.InstalmentNumber, 
    data.Name, 
    data.ID_No AS IDNumber, 
    data.Cell, 
    data.Tel_Home AS TelHome, 
    data.Tel_Work AS TelWork, 
    Amplifin_Instalments.LastUpdated,
    data.CrCtrlr
FROM Amplifin_Mandates 
INNER JOIN Amplifin_Instalments ON Amplifin_Mandates.RecordID = Amplifin_Instalments.RecordID 
LEFT OUTER JOIN data ON Amplifin_Mandates.LoanRefNo = data.Auth_No
WHERE (Amplifin_Instalments.LastUpdated >= DATEADD(day, - 1, GETDATE())) 
  AND (Amplifin_Instalments.ActionDate >= DATEADD(day, - 7, GETDATE()))
GROUP BY 
    Amplifin_Mandates.RecordID, 
    Amplifin_Mandates.ClientNo, 
    Amplifin_Mandates.LoanRefNo, 
    Amplifin_Mandates.InstalmentAmount, 
    Amplifin_Mandates.TotalAmount, 
    Amplifin_Mandates.FirstDate, 
    Amplifin_Mandates.Status, 
    Amplifin_Instalments.Status, 
    Amplifin_Instalments.InstalmentNumber, 
    Amplifin_Instalments.ActionDate, 
    data.Name, 
    data.[Full First Name], 
    data.Surname, 
    data.ID_No, 
    data.Cell, 
    data.Tel_Home, 
    data.Tel_Work, 
    data.Acc, 
    Amplifin_Instalments.LastUpdated, 
    Amplifin_Mandates.PaymentCycle,
    data.CrCtrlr
HAVING (Amplifin_Mandates.Status <> 'CANCELLED') 
   AND (Amplifin_Mandates.Status <> 'STOPPED') 
   AND (Amplifin_Mandates.Status <> 'INVALID') 
   AND (Amplifin_Instalments.Status = 'INCOMPLETE')
ORDER BY Amplifin_Instalments.ActionDate;";

                // 1. Fetch Data
                using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
                {
                    using (SqlCommand cmd = new SqlCommand(ssql, connection))
                    {
                        using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                        {
                            connection.Open();
                            da.Fill(dt);
                        }
                    }
                }

                // 2. Generate and Send Master Excel Report if data exists
                if (dt.Rows.Count > 0)
                {
                    EMail _mail = new EMail();
                    string masterFileName = $"Amplifin_Report_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
                    string masterFilePath = Path.Combine(Path.GetTempPath(), masterFileName);

                    using (XLWorkbook wb = new XLWorkbook())
                    {
                        var worksheet = wb.Worksheets.Add("Report");
                        worksheet.Cell(1, 1).InsertTable(dt); // Insert DataTable directly
                        worksheet.Columns().AdjustToContents(); // Auto-fit columns
                        wb.SaveAs(masterFilePath);
                    }

                    string subject = $"Daily Amplifin Report - {DateTime.Now:yyyy-MM-dd}";
                    string body = "<p>Good morning,</p><p>Please find attached the daily Amplifin Mandates Incomplete report.</p>";

                    await _mail.SendMailAsync("debbiet@challenorfinance.co.za", subject, body, "", masterFilePath, "", "", "billing@challenorfinance.co.za", "billing@challenorfinance.co.za", "B!lling1");
                    await _mail.SendMailAsync("carel@evolve-ss.co.za", subject, body, "", masterFilePath, "", "", "billing@challenorfinance.co.za", "billing@challenorfinance.co.za", "B!lling1");

                    if (File.Exists(masterFilePath))
                    {
                        File.Delete(masterFilePath);
                    }

                    // 3. Process Controller-Specific Reports
                    var controllers = dt.AsEnumerable()
                        .Select(r => r["CrCtrlr"] == DBNull.Value ? "" : r["CrCtrlr"].ToString().Trim())
                        .Where(c => !string.IsNullOrEmpty(c))
                        .Distinct()
                        .ToList();

                    foreach (var crCode in controllers)
                    {
                        var controllerRows = dt.AsEnumerable()
                            .Where(r => (r["CrCtrlr"] == DBNull.Value ? "" : r["CrCtrlr"].ToString().Trim()) == crCode);

                        if (!controllerRows.Any()) continue;

                        DataTable controllerDt = controllerRows.CopyToDataTable();

                        // Lookup controller email from PWords
                        string controllerEmail = "";
                        using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
                        {
                            connection.Open();
                            string userSql = "SELECT Email FROM PWords WHERE RTRIM(LTRIM(CrCtrlr)) = @CrCtrlr AND Email IS NOT NULL AND Email <> ''";
                            using (SqlCommand userCmd = new SqlCommand(userSql, connection))
                            {
                                userCmd.Parameters.AddWithValue("@CrCtrlr", crCode);
                                object res = userCmd.ExecuteScalar();
                                if (res != null) controllerEmail = res.ToString();
                            }
                        }

                        if (!string.IsNullOrEmpty(controllerEmail))
                        {
                            string ctrlFileName = $"Amplifin_Report_{crCode}_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
                            string ctrlFilePath = Path.Combine(Path.GetTempPath(), ctrlFileName);

                            using (XLWorkbook wbCtrl = new XLWorkbook())
                            {
                                var worksheet = wbCtrl.Worksheets.Add("Report");
                                worksheet.Cell(1, 1).InsertTable(controllerDt);
                                worksheet.Columns().AdjustToContents();
                                wbCtrl.SaveAs(ctrlFilePath);
                            }

                            string ctrlSubject = $"Daily Amplifin Incomplete Report ({crCode}) - {DateTime.Now:yyyy-MM-dd}";
                            string ctrlBody = $"<p>Good morning,</p><p>Please find attached your daily Amplifin Mandates Incomplete report for controller <b>{crCode}</b>.</p>";

                            await _mail.SendMailAsync(controllerEmail, ctrlSubject, ctrlBody, "", ctrlFilePath, "", "", "billing@challenorfinance.co.za", "billing@challenorfinance.co.za", "B!lling1");

                            if (File.Exists(ctrlFilePath))
                            {
                                File.Delete(ctrlFilePath);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                clsDatabase _db = new clsDatabase();
                _db.WriteToEventLog("Amplifin Report Error: " + ex.Message);
            }
        }

        public async Task ProcessReportTracking()
        {
            try
            {
                clsDatabase _db = new clsDatabase();
                DataTable dt = new DataTable();
                string ssql = @"
                    SELECT 
                        Amplifin_Mandates.RecordID, 
                        Amplifin_Mandates.ClientNo, 
                        Amplifin_Mandates.LoanRefNo, 
                        Amplifin_Mandates.InstalmentAmount, 
                        Amplifin_Mandates.TotalAmount, 
                        Amplifin_Mandates.FirstDate, 
                        Amplifin_Mandates.Status AS MandateStatus, 
                        Amplifin_Instalments.Status AS InstallmentStatus, 
                        Amplifin_Instalments.InstalmentNumber, 
                        Amplifin_Instalments.ActionDate, 
                        data.Name, 
                        data.[Full First Name] AS FullFirstName, 
                        data.Surname, 
                        data.ID_No AS IDNumber, 
                        data.Cell, 
                        data.Tel_Home AS TelHome, 
                        data.Tel_Work AS TelWork,
                        data.Acc,
                        Amplifin_Instalments.LastUpdated
                    FROM Amplifin_Mandates 
                    INNER JOIN Amplifin_Instalments ON Amplifin_Mandates.RecordID = Amplifin_Instalments.RecordID 
                    LEFT OUTER JOIN data ON Amplifin_Mandates.LoanRefNo = data.Auth_No
                    WHERE (Amplifin_Instalments.LastUpdated >= DATEADD(day, -1, GETDATE())) 
                      AND (Amplifin_Instalments.ActionDate >= DATEADD(day, -7, GETDATE()))
                    GROUP BY 
                        Amplifin_Mandates.RecordID, Amplifin_Mandates.ClientNo, Amplifin_Mandates.LoanRefNo, 
                        Amplifin_Mandates.InstalmentAmount, Amplifin_Mandates.TotalAmount, Amplifin_Mandates.FirstDate, 
                        Amplifin_Mandates.Status, Amplifin_Instalments.Status, Amplifin_Instalments.InstalmentNumber, 
                        Amplifin_Instalments.ActionDate, data.Name, data.[Full First Name], data.Surname, 
                        data.ID_No, data.Cell, data.Tel_Home, data.Tel_Work, data.Acc, Amplifin_Instalments.LastUpdated
                    HAVING 
                        (Amplifin_Mandates.Status <> 'CANCELLED') AND 
                        (Amplifin_Mandates.Status <> 'STOPPED') AND 
                        (Amplifin_Mandates.Status <> 'INVALID') AND 
                        (Amplifin_Instalments.Status = 'TRACKING')
                    ORDER BY Amplifin_Instalments.ActionDate";

                // 1. Fetch Data
                using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
                {
                    using (SqlCommand cmd = new SqlCommand(ssql, connection))
                    {
                        using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                        {
                            connection.Open();
                            da.Fill(dt);
                        }
                    }
                }

                // 2. Generate Excel if data exists
                if (dt.Rows.Count > 0)
                {
                    string fileName = $"Amplifin_Report_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
                    string filePath = Path.Combine(Path.GetTempPath(), fileName);

                    using (XLWorkbook wb = new XLWorkbook())
                    {
                        var worksheet = wb.Worksheets.Add("Report");
                        worksheet.Cell(1, 1).InsertTable(dt); // Insert DataTable directly
                        worksheet.Columns().AdjustToContents(); // Auto-fit columns
                        wb.SaveAs(filePath);
                    }

                    // 3. Send Email
                    EMail _mail = new EMail();
                    // NOTE: Update the email address below to the recipient you want
                    string toAddress = "debbiet@challenorfinance.co.za";
                    string subject = $"Daily Amplifin Report - {DateTime.Now:yyyy-MM-dd}";
                    string body = "<p>Good morning,</p><p>Please find attached the daily Amplifin Mandates Tracking report.</p>";

                    // Using your existing SendMail signature:
                    // SendMail(To, Subject, MSG, Err, File1, Report, File2, cc)
                    await _mail.SendMailAsync(toAddress, subject, body, "", filePath, "", "", "billing@challenorfinance.co.za", "billing@challenorfinance.co.za", "B!lling1");

                    // 4. Cleanup
                    if (File.Exists(filePath))
                    {
                        File.Delete(filePath);
                    }
                }
            }
            catch (Exception ex)
            {
                clsDatabase _db = new clsDatabase();
                _db.WriteToEventLog("Amplifin Report Error: " + ex.Message);
            }
        }
    }
}
