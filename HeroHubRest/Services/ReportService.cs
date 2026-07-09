using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ClosedXML.Excel;
using Dapper;
using DevExpress.XtraPrinting;
using DevExpress.XtraReports.UI;
using HeroHubRest.Classes;
using HeroHubRest.DTO;
using HeroHubRest.Interfaces;
using Microsoft.Extensions.Configuration;
using SharedModels.DTO;
using SharedModels.DTO.InstallmentBehavior;

namespace HeroHubRest.Services;

public class ReportService : IReportInterface
{
	private class HubApplicationsSummaryRow
	{
		public string StartingUserID { get; set; }

		public string StoreName { get; set; }

		public string StoreUserID { get; set; }

		public string StoreCode { get; set; }

		public string ConsultantName { get; set; }

		public string ConsultantCode { get; set; }

		public int Approved { get; set; }

		public int Cancelled { get; set; }

		public int Declined { get; set; }

		public int Pending { get; set; }

		public int GrandTotal { get; set; }
	}

	private class HubApprovedGoodsRow
	{
		public string StartingUserID { get; set; }

		public string StoreName { get; set; }

		public string StoreUserID { get; set; }

		public string StoreCode { get; set; }

		public string ConsultantName { get; set; }

		public string ConsultantCode { get; set; }

		public decimal SumOfAmount { get; set; }

		public int CountOfAmount { get; set; }
	}

	private readonly IConfiguration _configuration;

	private readonly IReportDataService _reportDataService;

	private readonly clsDatabase _db;

	public ReportService(IConfiguration configuration, IReportDataService reportDataService, clsDatabase db)
	{
		_configuration = configuration;
		_reportDataService = reportDataService;
		_db = db;
	}

	public async Task<ServiceResponse<bool>> GenerateStatement(string BatchId, string AccointId, string ClientID)
	{
		XtraReport report = new XtraReport();
		string file = "C:\\Hosting\\ChallenorFinance\\Reports\\rpt_Statement.repx";
		if (!File.Exists(file))
		{
			return new ServiceResponse<bool>
			{
				Success = false,
				Message = "Statement layout file not found."
			};
		}
		report.LoadLayout(file);
		try
		{
			report.ExportOptions.Pdf.Compressed = true;
			report.Parameters["BatchNo"].Value = BatchId;
			report.Parameters["AccountNo"].Value = AccointId;
			report.ExportOptions.Pdf.ImageQuality = PdfJpegImageQuality.Medium;
			report.ExportOptions.Pdf.PasswordSecurityOptions.PermissionsPassword = "%$#Evolve*&^";
			report.ExportOptions.Pdf.PasswordSecurityOptions.OpenPassword = ClientID;
			report.ExportOptions.Pdf.PasswordSecurityOptions.PermissionsOptions.PrintingPermissions = PrintingPermissions.HighResolution;
			string[] buffer = new string[5];
			buffer[0] = AppDomain.CurrentDomain.BaseDirectory;
			buffer[1] = "wwwroot";
			buffer[2] = "Documents";
			buffer[3] = "Statements";
			buffer[4] = ClientID;
			string path = Path.Combine(buffer);
			if (!Directory.Exists(path))
			{
				Directory.CreateDirectory(path);
			}
			report.ExportToPdf(Path.Combine(path, "Challenor_Finance_Statement.pdf"));
			return new ServiceResponse<bool>
			{
				Data = true,
				Success = true,
				Message = "Statement Generated Successfully"
			};
		}
		catch (Exception ex)
		{
			return new ServiceResponse<bool>
			{
				Data = false,
				Success = false,
				Message = "Error: " + ex.Message
			};
		}
	}

	public async Task<IEnumerable<RemoteSendResult>> GetRemoteSendLogsAsync()
	{
		List<RemoteSendResult> results = new List<RemoteSendResult>();
		string sqlQuery = "\r\n                SELECT ToNumber, Template, Send, SendBy, Msg, Error, Success, MetaID\r\n                into #r1\r\n                FROM dbo.RemoteSendTemplate\r\n                WHERE (NOT (Success IS NULL)) OR\r\n                      (Error <> '') AND (NOT (Error IS NULL)) OR\r\n                      ('Send' IS NULL)\r\n                union all\r\n                SELECT Cell, '' AS Template, Send, SendBy, Msg, Error, Success, MetaId\r\n                FROM RemoteSend_Meta\r\n                WHERE (NOT (Success IS NULL)) AND (SendBy <> 'ChatBot') OR\r\n                      (Error <> '') AND (NOT (Error IS NULL)) AND (SendBy <> 'ChatBot') OR\r\n                      ('' IS NULL) AND (SendBy <> 'ChatBot')\r\n\r\n                select * from #r1\r\n                order by Send Desc\r\n                drop table #r1";
		using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
		{
			await connection.OpenAsync();
			using SqlCommand command = new SqlCommand(sqlQuery, connection);
			using SqlDataReader reader = await command.ExecuteReaderAsync();
			while (await reader.ReadAsync())
			{
				results.Add(new RemoteSendResult
				{
					ToNumber = (reader["ToNumber"] as string),
					Template = (reader["Template"] as string),
					Send = (reader["Send"] as DateTime?),
					SendBy = (reader["SendBy"] as string),
					Msg = (reader["Msg"] as string),
					Error = (reader["Error"] as string),
					Success = (reader["Success"] as string),
					MetaID = (reader["MetaID"] as string)
				});
			}
		}
		return results;
	}

	public async Task<byte[]> GenerateMonthlyApplicationsReportAsync(string targetYear)
	{
		string sqlQuery = (await _reportDataService.GetReportConfigAsync("Application Month End Report"))?.ReportQuery ?? string.Empty;
		if (string.IsNullOrEmpty(sqlQuery))
		{
			throw new Exception("SQL Query for 'Application Month End Report' not found in database.");
		}
		using SqlConnection connection = new SqlConnection(_db.ConnectionString());
		DynamicParameters parameters = new DynamicParameters();
		parameters.Add("@Par1", targetYear);
		IEnumerable<MonthlyReportData> data = await connection.QueryAsync<MonthlyReportData>(sqlQuery, parameters);
		using XLWorkbook workbook = new XLWorkbook();
		IXLWorksheet worksheet = workbook.Worksheets.Add("Monthly Report");
		int dataColumnCount = data.Count();
		int totalCols = dataColumnCount + 1;
		IXLCell titleCell = worksheet.Cell(1, 1);
		titleCell.Value = "Application Month End Report Summory";
		worksheet.Range(1, 1, 1, totalCols).Merge();
		titleCell.Style.Font.Bold = true;
		titleCell.Style.Font.FontSize = 16.0;
		titleCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
		titleCell.Style.Fill.BackgroundColor = XLColor.FromHtml("#1F4E78");
		titleCell.Style.Font.FontColor = XLColor.White;
		worksheet.Cell(3, 1).Value = "Total Rand value paid out to all stores";
		worksheet.Cell(4, 1).Value = "Number of applications captured";
		worksheet.Cell(5, 1).Value = "No. of Stores submitting Applications";
		worksheet.Cell(6, 1).Value = "Number of applications paid out";
		worksheet.Cell(7, 1).Value = "Number of active stores *";
		worksheet.Range("A3:A7").Style.Font.Bold = true;
		int col = 2;
		foreach (MonthlyReportData item in data)
		{
			string monthLabel = item.MonthEnd;
			if (DateTime.TryParseExact(item.MonthEnd, "MM-yyyy", null, DateTimeStyles.None, out var dt))
			{
				monthLabel = dt.ToString("MMM-yy");
			}
			IXLCell headerCell = worksheet.Cell(2, col);
			headerCell.Value = monthLabel;
			headerCell.Style.Font.Bold = true;
			headerCell.Style.Fill.BackgroundColor = XLColor.FromHtml("#65C7F7");
			headerCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
			worksheet.Cell(3, col).Value = item.TotalRandValuePaidOut;
			worksheet.Cell(4, col).Value = item.NumberOfApplicationsCaptured;
			worksheet.Cell(5, col).Value = item.StoresSubmittingApplications;
			worksheet.Cell(6, col).Value = item.NumberOfApplicationsPaidOut;
			worksheet.Cell(7, col).Value = item.NumberOfActiveStores;
			col++;
		}
		int lastCol = col - 1;
		if (lastCol < 1)
		{
			lastCol = 1;
		}
		worksheet.Cell(2, 1).Style.Fill.BackgroundColor = XLColor.FromHtml("#D9E1F2");
		IXLRange tableRange = worksheet.Range(2, 1, 7, lastCol);
		tableRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		tableRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
		tableRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
		IXLRange numberRange = worksheet.Range(3, 2, 7, lastCol);
		numberRange.Style.NumberFormat.Format = "#,##0";
		numberRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
		IXLRange currencyRange = worksheet.Range(3, 2, 3, lastCol);
		currencyRange.Style.NumberFormat.Format = "R #,##0.00";
		worksheet.Columns().AdjustToContents();
		using MemoryStream stream = new MemoryStream();
		workbook.SaveAs(stream);
		return stream.ToArray();
	}

	public async Task<byte[]> GenerateVettingSuggestionsReportAsync()
	{
		using SqlConnection connection = new SqlConnection(_db.ConnectionString());
		await connection.OpenAsync();
		List<CreditCalculationLogDto> logs = (await connection.QueryAsync<CreditCalculationLogDto>("\r\n                SELECT \r\n                    LogID, ApplicationID, CalculationDateTime,\r\n                    NetIncome, LivingExpenses, ExistingDebtInstalments, Rent, CreditScore, Term, RequestType, EmploymentType,\r\n                    IsQualified, QualificationMessage, CalculatedFreeCash, SurplusRatio, MaxTotalInstallment, MaxLoanInstallment,\r\n                    AnnualInterestRate, MonthlyInterestRate, MaxLoanAmountCap, CapReason,\r\n                    VettingOffer, VettingDate, VettingUser, ChangeID\r\n                FROM CreditCalculationLog\r\n                ORDER BY CalculationDateTime DESC")).ToList();
		using XLWorkbook workbook = new XLWorkbook();
		IXLWorksheet wsDetails = workbook.Worksheets.Add("Detailed Logs");
		IXLCell titleCell = wsDetails.Cell(1, 1);
		titleCell.Value = "Vetting Suggestions & Calculations Log";
		titleCell.Style.Font.Bold = true;
		titleCell.Style.Font.FontSize = 14.0;
		titleCell.Style.Fill.BackgroundColor = XLColor.FromHtml("#1F4E78");
		titleCell.Style.Font.FontColor = XLColor.White;
		wsDetails.Range(1, 1, 1, 23).Merge();
		string[] headers = new string[22]
		{
			"Log ID", "App ID", "Date Calculated", "Net Income", "Living Expenses", "Debt Installments", "Rent", "Credit Score", "Term", "Request Type",
			"Employment Type", "Qualified", "Message", "Free Cash", "Surplus Ratio", "System Offer", "Vetting Offer", "Difference", "Difference %", "Vetted Date",
			"Vetting User", "Change ID"
		};
		for (int i = 0; i < headers.Length; i++)
		{
			IXLCell cell = wsDetails.Cell(2, i + 1);
			cell.Value = headers[i];
			cell.Style.Font.Bold = true;
			cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#D9E1F2");
			cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		}
		int rowIdx = 3;
		foreach (CreditCalculationLogDto log in logs)
		{
			wsDetails.Cell(rowIdx, 1).Value = log.LogID;
			wsDetails.Cell(rowIdx, 2).Value = log.ApplicationID;
			wsDetails.Cell(rowIdx, 3).Value = log.CalculationDateTime;
			wsDetails.Cell(rowIdx, 3).Style.DateFormat.Format = "yyyy-MM-dd HH:mm";
			wsDetails.Cell(rowIdx, 4).Value = log.NetIncome;
			wsDetails.Cell(rowIdx, 4).Style.NumberFormat.Format = "R #,##0.00";
			wsDetails.Cell(rowIdx, 5).Value = log.LivingExpenses;
			wsDetails.Cell(rowIdx, 5).Style.NumberFormat.Format = "R #,##0.00";
			wsDetails.Cell(rowIdx, 6).Value = log.ExistingDebtInstalments;
			wsDetails.Cell(rowIdx, 6).Style.NumberFormat.Format = "R #,##0.00";
			wsDetails.Cell(rowIdx, 7).Value = log.Rent;
			wsDetails.Cell(rowIdx, 7).Style.NumberFormat.Format = "R #,##0.00";
			wsDetails.Cell(rowIdx, 8).Value = log.CreditScore;
			wsDetails.Cell(rowIdx, 9).Value = log.Term;
			wsDetails.Cell(rowIdx, 10).Value = log.RequestType;
			wsDetails.Cell(rowIdx, 11).Value = log.EmploymentType;
			wsDetails.Cell(rowIdx, 12).Value = (log.IsQualified ? "Yes" : "No");
			wsDetails.Cell(rowIdx, 13).Value = log.QualificationMessage;
			wsDetails.Cell(rowIdx, 14).Value = log.CalculatedFreeCash;
			wsDetails.Cell(rowIdx, 14).Style.NumberFormat.Format = "R #,##0.00";
			wsDetails.Cell(rowIdx, 15).Value = log.SurplusRatio;
			wsDetails.Cell(rowIdx, 15).Style.NumberFormat.Format = "0.00%";
			wsDetails.Cell(rowIdx, 16).Value = log.MaxLoanAmountCap;
			wsDetails.Cell(rowIdx, 16).Style.NumberFormat.Format = "R #,##0.00";
			if (log.VettingOffer.HasValue)
			{
				wsDetails.Cell(rowIdx, 17).Value = log.VettingOffer.Value;
				wsDetails.Cell(rowIdx, 17).Style.NumberFormat.Format = "R #,##0.00";
				wsDetails.Cell(rowIdx, 18).FormulaA1 = $"=Q{rowIdx}-P{rowIdx}";
				wsDetails.Cell(rowIdx, 18).Style.NumberFormat.Format = "R #,##0.00";
				wsDetails.Cell(rowIdx, 19).FormulaA1 = $"=IF(P{rowIdx}=0, 0, R{rowIdx}/P{rowIdx})";
				wsDetails.Cell(rowIdx, 19).Style.NumberFormat.Format = "0.00%";
			}
			else
			{
				wsDetails.Cell(rowIdx, 17).Value = "-";
				wsDetails.Cell(rowIdx, 18).Value = "-";
				wsDetails.Cell(rowIdx, 19).Value = "-";
			}
			if (log.VettingDate.HasValue)
			{
				wsDetails.Cell(rowIdx, 20).Value = log.VettingDate.Value;
				wsDetails.Cell(rowIdx, 20).Style.DateFormat.Format = "yyyy-MM-dd HH:mm";
			}
			else
			{
				wsDetails.Cell(rowIdx, 20).Value = "-";
			}
			wsDetails.Cell(rowIdx, 21).Value = log.VettingUser ?? "-";
			wsDetails.Cell(rowIdx, 22).Value = (log.ChangeID.HasValue ? log.ChangeID.Value.ToString() : "Pre-Change / Initial");
			rowIdx++;
		}
		wsDetails.Columns().AdjustToContents();
		IXLWorksheet wsSummary = workbook.Worksheets.Add("Change Comparison Summary");
		IXLCell summaryTitle = wsSummary.Cell(1, 1);
		summaryTitle.Value = "Lookup Policy Change Analysis";
		summaryTitle.Style.Font.Bold = true;
		summaryTitle.Style.Font.FontSize = 14.0;
		summaryTitle.Style.Fill.BackgroundColor = XLColor.FromHtml("#70AD47");
		summaryTitle.Style.Font.FontColor = XLColor.White;
		wsSummary.Range(1, 1, 1, 8).Merge();
		IXLCell descCell = wsSummary.Cell(3, 1);
		descCell.Value = "This sheet compares vetting outcomes grouped by ChangeID (yyyyMMdd format representing policy revision dates). Data Bars below indicate average deviations between vetting suggestions and system recommendations.";
		descCell.Style.Font.Italic = true;
		wsSummary.Range(3, 1, 3, 8).Merge();
		string[] summaryHeaders = new string[8] { "Policy / Change ID", "Calculation Count", "Vetted Count", "Total System Recommended", "Total Vetted Suggestion", "Average Deviation (R)", "Max Deviation (R)", "Avg Difference %" };
		for (int j = 0; j < summaryHeaders.Length; j++)
		{
			IXLCell cell2 = wsSummary.Cell(5, j + 1);
			cell2.Value = summaryHeaders[j];
			cell2.Style.Font.Bold = true;
			cell2.Style.Fill.BackgroundColor = XLColor.FromHtml("#E2EFDA");
			cell2.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		}
		var groupedLogs = (from x in logs
			group x by x.ChangeID into g
			select new
			{
				ChangeIdStr = (g.Key.HasValue ? g.Key.Value.ToString() : "Pre-Change / Initial"),
				TotalCount = g.Count(),
				VettedCount = g.Count((CreditCalculationLogDto x) => x.VettingOffer.HasValue),
				TotalSystemOffer = g.Sum((CreditCalculationLogDto x) => x.MaxLoanAmountCap),
				TotalVettingOffer = g.Sum((CreditCalculationLogDto x) => x.VettingOffer.GetValueOrDefault()),
				AvgDiff = g.Where((CreditCalculationLogDto x) => x.VettingOffer.HasValue).Average((Func<CreditCalculationLogDto, double?>)((CreditCalculationLogDto x) => (double)(x.VettingOffer.Value - x.MaxLoanAmountCap))).GetValueOrDefault(),
				MaxDiff = (g.Where((CreditCalculationLogDto x) => x.VettingOffer.HasValue).Any() ? g.Where((CreditCalculationLogDto x) => x.VettingOffer.HasValue).Max((CreditCalculationLogDto x) => (double)Math.Abs(x.VettingOffer.Value - x.MaxLoanAmountCap)) : 0.0),
				AvgDiffPct = g.Where((CreditCalculationLogDto x) => x.VettingOffer.HasValue && x.MaxLoanAmountCap > 0m).Average((Func<CreditCalculationLogDto, double?>)((CreditCalculationLogDto x) => (double)((x.VettingOffer.Value - x.MaxLoanAmountCap) / x.MaxLoanAmountCap))).GetValueOrDefault()
			} into x
			orderby x.ChangeIdStr
			select x).ToList();
		int sRow = 6;
		foreach (var group in groupedLogs)
		{
			wsSummary.Cell(sRow, 1).Value = group.ChangeIdStr;
			wsSummary.Cell(sRow, 2).Value = group.TotalCount;
			wsSummary.Cell(sRow, 3).Value = group.VettedCount;
			wsSummary.Cell(sRow, 4).Value = group.TotalSystemOffer;
			wsSummary.Cell(sRow, 4).Style.NumberFormat.Format = "R #,##0.00";
			wsSummary.Cell(sRow, 5).Value = group.TotalVettingOffer;
			wsSummary.Cell(sRow, 5).Style.NumberFormat.Format = "R #,##0.00";
			wsSummary.Cell(sRow, 6).Value = group.AvgDiff;
			wsSummary.Cell(sRow, 6).Style.NumberFormat.Format = "R #,##0.00";
			wsSummary.Cell(sRow, 7).Value = group.MaxDiff;
			wsSummary.Cell(sRow, 7).Style.NumberFormat.Format = "R #,##0.00";
			wsSummary.Cell(sRow, 8).Value = group.AvgDiffPct;
			wsSummary.Cell(sRow, 8).Style.NumberFormat.Format = "0.00%";
			sRow++;
		}
		if (sRow > 6)
		{
			IXLRange dataRange = wsSummary.Range(6, 6, sRow - 1, 6);
			dataRange.AddConditionalFormat().DataBar(XLColor.LightBlue);
			IXLRange pctRange = wsSummary.Range(6, 8, sRow - 1, 8);
			pctRange.AddConditionalFormat().DataBar(XLColor.LightGreen);
		}
		wsSummary.Columns().AdjustToContents();
		using MemoryStream stream = new MemoryStream();
		workbook.SaveAs(stream);
		return stream.ToArray();
	}

	public async Task<byte[]> GenerateRepCommentsPerMonthReportAsync(string monthEndValue)
	{
		string sqlQuery = (await _reportDataService.GetReportConfigAsync("Rep Comments Per Month"))?.ReportQuery ?? string.Empty;
		if (string.IsNullOrEmpty(sqlQuery))
		{
			sqlQuery = "\r\nWITH UserBase AS (\r\n    SELECT\r\n        ID, PName, Email, Role, Platform, RepID, DealerID, ConsultentID, IsSubRep, ContactNo as CellNo,\r\n        COALESCE(NULLIF(RepID, ''), NULLIF(DealerID, ''), NULLIF(ConsultentID, '')) AS Dealer_Code,\r\n        CASE\r\n            WHEN (RepID IS NOT NULL AND RepID <> '') THEN 'Rep'\r\n            WHEN (DealerID IS NOT NULL AND DealerID <> '') THEN 'Dealer'\r\n            WHEN (ConsultentID IS NOT NULL AND ConsultentID <> '') THEN 'Consultant'\r\n            ELSE 'Admin'\r\n        END AS AccountType,\r\n        isActive\r\n    FROM\r\n        PWords\r\n    WHERE\r\n        (Platform = 'HeroHub') AND isActive = 1\r\n),\r\nHierarchy AS (\r\n    SELECT \r\n        u.ID,\r\n        -- Rep Resolution\r\n        CASE \r\n            WHEN u.AccountType = 'Rep' THEN u.PName\r\n            WHEN u.AccountType = 'Dealer' THEN (SELECT TOP 1 p.PName FROM UserHierarchy h JOIN PWords p ON h.ParentID = p.ID WHERE h.ChildID = u.ID AND p.Role = 'Rep')\r\n            WHEN u.AccountType = 'Consultant' THEN (SELECT TOP 1 gp.PName FROM UserHierarchy h JOIN UserHierarchy gh ON h.ParentID = gh.ChildID JOIN PWords gp ON gh.ParentID = gp.ID WHERE h.ChildID = u.ID AND gp.Role = 'Rep')\r\n            ELSE 'Admin'\r\n        END AS RepName,\r\n        -- Dealer Resolution\r\n        CASE \r\n            WHEN u.AccountType = 'Rep' THEN NULL\r\n            WHEN u.AccountType = 'Dealer' THEN u.PName\r\n            WHEN u.AccountType = 'Consultant' THEN (SELECT TOP 1 p.PName FROM UserHierarchy h JOIN PWords p ON h.ParentID = p.ID WHERE h.ChildID = u.ID AND p.Role = 'Dealer')\r\n            ELSE NULL\r\n        END AS DealerName\r\n    FROM UserBase u\r\n)\r\nSELECT DISTINCT\r\n    u.ID AS UserID,\r\n    u.PName,\r\n    u.Role,\r\n    u.Email,\r\n    u.CellNo,\r\n    u.Dealer_Code AS DealerCode,\r\n    (SELECT TOP 1 parent.PName \r\n     FROM UserHierarchy uh_parent \r\n     INNER JOIN PWords parent ON uh_parent.ParentID = parent.ID \r\n     WHERE uh_parent.ChildID = u.ID AND uh_parent.IsActive = 1) AS ParentName,\r\n    h.RepName,\r\n    h.DealerName,\r\n    -- Displays the actual comment text for the month (Will be NULL if they have no comment)\r\n    rc.CommentText AS MonthEndComment\r\n\r\nFROM UserBase u\r\nJOIN Hierarchy h ON u.ID = h.ID\r\n-- LEFT JOIN ensures all users are pulled, even if no comment exists for the month\r\nLEFT JOIN RepComments rc ON rc.AccountUserId = u.ID AND rc.MonthEndValue = @Par1\r\nWHERE \r\n    u.Role IN ('Dealer', 'Consultant')\r\nORDER BY h.RepName, h.DealerName, u.PName;";
		}
		using SqlConnection connection = new SqlConnection(_db.ConnectionString());
		DynamicParameters parameters = new DynamicParameters();
		parameters.Add("@Par1", monthEndValue);
		List<RepCommentsPerMonthReportDto> data = (await connection.QueryAsync<RepCommentsPerMonthReportDto>(sqlQuery, parameters)).ToList();
		using XLWorkbook workbook = new XLWorkbook();
		IXLWorksheet ws = workbook.Worksheets.Add("Rep Comments");
		IXLCell titleCell = ws.Cell(1, 1);
		titleCell.Value = "Rep Comments Per Month Report - " + monthEndValue;
		titleCell.Style.Font.Bold = true;
		titleCell.Style.Font.FontSize = 14.0;
		titleCell.Style.Fill.BackgroundColor = XLColor.FromHtml("#1F4E78");
		titleCell.Style.Font.FontColor = XLColor.White;
		ws.Range(1, 1, 1, 10).Merge();
		string[] headers = new string[10] { "User ID", "Name", "Role", "Email", "Cell No", "Dealer Code", "Parent Name", "Rep Name", "Dealer Name", "Month End Comment" };
		for (int i = 0; i < headers.Length; i++)
		{
			IXLCell cell = ws.Cell(2, i + 1);
			cell.Value = headers[i];
			cell.Style.Font.Bold = true;
			cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#D9E1F2");
			cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		}
		int rowIdx = 3;
		foreach (RepCommentsPerMonthReportDto item in data)
		{
			ws.Cell(rowIdx, 1).Value = item.UserID;
			ws.Cell(rowIdx, 2).Value = item.PName;
			ws.Cell(rowIdx, 3).Value = item.Role;
			ws.Cell(rowIdx, 4).Value = item.Email;
			ws.Cell(rowIdx, 5).Value = item.CellNo;
			ws.Cell(rowIdx, 6).Value = item.DealerCode;
			ws.Cell(rowIdx, 7).Value = item.ParentName ?? "-";
			ws.Cell(rowIdx, 8).Value = item.RepName ?? "-";
			ws.Cell(rowIdx, 9).Value = item.DealerName ?? "-";
			ws.Cell(rowIdx, 10).Value = item.MonthEndComment ?? "-";
			ws.Cell(rowIdx, 10).Style.Alignment.WrapText = true;
			for (int col = 1; col <= 10; col++)
			{
				ws.Cell(rowIdx, col).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
			}
			rowIdx++;
		}
		if (rowIdx > 3)
		{
			ws.Range(2, 1, rowIdx - 1, 10).Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
			ws.Range(3, 1, rowIdx - 1, 10).Style.Border.InsideBorder = XLBorderStyleValues.Thin;
			ws.Range(3, 1, rowIdx - 1, 10).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		}
		ws.Columns(1, 9).AdjustToContents();
		ws.Column(10).Width = 50.0;
		using MemoryStream stream = new MemoryStream();
		workbook.SaveAs(stream);
		return stream.ToArray();
	}

	public async Task<byte[]> GenerateHubApplicationsSummaryReportAsync(string monthEnd, string userId, string userRole)
	{
		if (string.IsNullOrEmpty(monthEnd) || monthEnd.Equals("Current", StringComparison.OrdinalIgnoreCase) || monthEnd.Equals("null", StringComparison.OrdinalIgnoreCase))
		{
			monthEnd = null;
		}
		string sqlQuery = "\r\nWITH NormalizedPWords AS (\r\n    SELECT \r\n        ID, PName, CellNo, Role, isActive,\r\n        CAST(COALESCE(NULLIF(RepID, ''), NULLIF(DealerID, ''), NULLIF(ConsultentID, '')) AS VARCHAR(50)) AS ActiveCode,\r\n        Contact,\r\n        DealerID,\r\n        ConsultentID\r\n    FROM dbo.PWords\r\n),\r\nUserHierarchyPaths AS (\r\n    SELECT ID AS StartUserID, ID AS CurrentUserID, Role AS CurrentRole, 0 AS Level\r\n    FROM NormalizedPWords\r\n    UNION ALL\r\n    SELECT uhp.StartUserID, parent.ID, parent.Role, uhp.Level + 1\r\n    FROM UserHierarchyPaths uhp\r\n    INNER JOIN dbo.UserHierarchy uh ON uhp.CurrentUserID = uh.ChildID\r\n    INNER JOIN NormalizedPWords parent ON uh.ParentID = parent.ID\r\n    WHERE uhp.Level < 10\r\n),\r\nHierarchyMap AS (\r\n    SELECT \r\n        StartUserID,\r\n        MAX(CASE WHEN CurrentRole = 'Dealer' THEN CurrentUserID END) AS DealerID\r\n    FROM UserHierarchyPaths\r\n    GROUP BY StartUserID\r\n),\r\nBaseData AS (\r\n    SELECT \r\n        ad.ApplicationID,\r\n        ad.MonthEnd,\r\n        startingUser.ID AS StartingUserID,\r\n        startingUser.PName AS StartingUserName,\r\n        startingUser.Role AS StartingUserRole,\r\n        hm.DealerID AS DealerUserID,\r\n        COALESCE(dealerUser.PName, startingUser.PName, 'No Store') AS StoreName,\r\n        COALESCE(NULLIF(dealerUser.DealerID, ''), NULLIF(startingUser.DealerID, '')) AS StoreCode,\r\n        CASE \r\n            WHEN startingUser.Role = 'Consultant' THEN COALESCE(startingUser.Contact, 'Unknown Consultant') \r\n            ELSE 'Store / Non-Consultant' \r\n        END AS ConsultantName,\r\n        CASE \r\n            WHEN startingUser.Role = 'Consultant' THEN NULLIF(startingUser.ConsultentID, '') \r\n            ELSE NULL \r\n        END AS ConsultantCode,\r\n        1 AS IsCaptured,\r\n        CASE WHEN ad.Appr_Decl IN ('Approved', 'A') THEN 1 ELSE 0 END AS IsApproved,\r\n        CASE WHEN ad.Appr_Decl IN ('Cancelled', 'C') THEN 1 ELSE 0 END AS IsCancelled,\r\n        CASE WHEN ad.Appr_Decl IN ('Declined', 'D') THEN 1 ELSE 0 END AS IsDeclined,\r\n        CASE WHEN ad.Appr_Decl NOT IN ('Approved', 'A', 'Cancelled', 'C', 'Declined', 'D') OR ad.Appr_Decl IS NULL THEN 1 ELSE 0 END AS IsPending\r\n    FROM ApplicationData ad\r\n    LEFT JOIN NormalizedPWords startingUser ON CAST(ad.Dealer_code AS VARCHAR(50)) = startingUser.ActiveCode\r\n    LEFT JOIN HierarchyMap hm ON startingUser.ID = hm.StartUserID\r\n    LEFT JOIN NormalizedPWords dealerUser ON hm.DealerID = dealerUser.ID\r\n    WHERE ad.Firstname1 <> 'Test' \r\n      AND (\r\n          (@MonthEnd IS NULL AND ad.MonthEnd IS NULL)\r\n          OR ad.MonthEnd = @MonthEnd\r\n      )\r\n      AND (\r\n          @UserRole = 'Admin' \r\n          OR EXISTS (\r\n              SELECT 1 \r\n              FROM UserHierarchyPaths p \r\n              WHERE p.StartUserID = startingUser.ID \r\n                AND p.CurrentUserID = @UserID\r\n          )\r\n      )\r\n)\r\nSELECT \r\n    StartingUserID,\r\n    StoreName,\r\n    MAX(DealerUserID) AS StoreUserID,\r\n    MAX(StoreCode) AS StoreCode,\r\n    ConsultantName, \r\n    MAX(ConsultantCode) AS ConsultantCode,\r\n    SUM(IsApproved) AS Approved,\r\n    SUM(IsCancelled) AS Cancelled,\r\n    SUM(IsDeclined) AS Declined,\r\n    SUM(IsPending) AS Pending,\r\n    COUNT(*) AS GrandTotal\r\nFROM BaseData\r\nGROUP BY StoreName, ConsultantName, StartingUserID\r\nORDER BY StoreName, ConsultantName;";
		using SqlConnection connection = new SqlConnection(_db.ConnectionString());
		DynamicParameters parameters = new DynamicParameters();
		parameters.Add("@MonthEnd", monthEnd);
		parameters.Add("@UserID", userId);
		parameters.Add("@UserRole", userRole);
		List<HubApplicationsSummaryRow> data = (await connection.QueryAsync<HubApplicationsSummaryRow>(sqlQuery, parameters)).ToList();
		using XLWorkbook workbook = new XLWorkbook();
		IXLWorksheet ws = workbook.Worksheets.Add("Applications Summary");
		IXLCell titleCell = ws.Cell(1, 1);
		titleCell.Value = "Hub Applications Summary by Store - " + (monthEnd ?? "Current Month");
		titleCell.Style.Font.Bold = true;
		titleCell.Style.Font.FontSize = 14.0;
		titleCell.Style.Fill.BackgroundColor = XLColor.FromHtml("#1F4E78");
		titleCell.Style.Font.FontColor = XLColor.White;
		ws.Range(1, 1, 1, 9).Merge();
		titleCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
		string[] headers = new string[9] { "Store / Consultant", "User ID", "Dealer Code", "Consultant Code", "Approved", "Cancelled", "Declined", "Pending", "Grand Total" };
		for (int i = 0; i < headers.Length; i++)
		{
			IXLCell cell = ws.Cell(3, i + 1);
			cell.Value = headers[i];
			cell.Style.Font.Bold = true;
			cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#65C7F7");
			cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
			cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
		}
		int rowIdx = 4;
		var grouped = (from d in data
			group d by d.StoreName into g
			select new
			{
				StoreName = g.Key,
				StoreUserID = g.FirstOrDefault()?.StoreUserID,
				StoreCode = g.FirstOrDefault()?.StoreCode,
				Approved = g.Sum((HubApplicationsSummaryRow x) => x.Approved),
				Cancelled = g.Sum((HubApplicationsSummaryRow x) => x.Cancelled),
				Declined = g.Sum((HubApplicationsSummaryRow x) => x.Declined),
				Pending = g.Sum((HubApplicationsSummaryRow x) => x.Pending),
				GrandTotal = g.Sum((HubApplicationsSummaryRow x) => x.GrandTotal),
				Consultants = g.ToList()
			} into g
			orderby g.StoreName
			select g).ToList();
		foreach (var group in grouped)
		{
			ws.Cell(rowIdx, 1).Value = group.StoreName;
			ws.Cell(rowIdx, 2).Value = group.StoreUserID;
			ws.Cell(rowIdx, 3).Value = group.StoreCode;
			ws.Cell(rowIdx, 4).Value = "";
			ws.Cell(rowIdx, 5).Value = group.Approved;
			ws.Cell(rowIdx, 6).Value = group.Cancelled;
			ws.Cell(rowIdx, 7).Value = group.Declined;
			ws.Cell(rowIdx, 8).Value = group.Pending;
			ws.Cell(rowIdx, 9).Value = group.GrandTotal;
			ws.Row(rowIdx).Style.Font.Bold = true;
			ws.Row(rowIdx).Style.Fill.BackgroundColor = XLColor.FromHtml("#D9E1F2");
			for (int col = 1; col <= 9; col++)
			{
				ws.Cell(rowIdx, col).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
				if (col > 4)
				{
					ws.Cell(rowIdx, col).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
				}
				else if (col >= 2 && col <= 4)
				{
					ws.Cell(rowIdx, col).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
				}
			}
			rowIdx++;
			List<HubApplicationsSummaryRow> realConsultants = group.Consultants.Where((HubApplicationsSummaryRow c) => c.ConsultantName != "Store / Non-Consultant").ToList();
			if (!realConsultants.Any())
			{
				continue;
			}
			foreach (HubApplicationsSummaryRow cons in group.Consultants)
			{
				ws.Cell(rowIdx, 1).Value = "   " + cons.ConsultantName;
				ws.Cell(rowIdx, 2).Value = cons.StartingUserID;
				ws.Cell(rowIdx, 3).Value = "";
				ws.Cell(rowIdx, 4).Value = cons.ConsultantCode;
				ws.Cell(rowIdx, 5).Value = cons.Approved;
				ws.Cell(rowIdx, 6).Value = cons.Cancelled;
				ws.Cell(rowIdx, 7).Value = cons.Declined;
				ws.Cell(rowIdx, 8).Value = cons.Pending;
				ws.Cell(rowIdx, 9).Value = cons.GrandTotal;
				for (int col2 = 1; col2 <= 9; col2++)
				{
					ws.Cell(rowIdx, col2).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
					if (col2 > 4)
					{
						ws.Cell(rowIdx, col2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
					}
					else if (col2 >= 2 && col2 <= 4)
					{
						ws.Cell(rowIdx, col2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
					}
				}
				rowIdx++;
			}
		}
		ws.Cell(rowIdx, 1).Value = "Grand Total";
		ws.Cell(rowIdx, 2).Value = "";
		ws.Cell(rowIdx, 3).Value = "";
		ws.Cell(rowIdx, 4).Value = "";
		ws.Cell(rowIdx, 5).Value = data.Sum((HubApplicationsSummaryRow x) => x.Approved);
		ws.Cell(rowIdx, 6).Value = data.Sum((HubApplicationsSummaryRow x) => x.Cancelled);
		ws.Cell(rowIdx, 7).Value = data.Sum((HubApplicationsSummaryRow x) => x.Declined);
		ws.Cell(rowIdx, 8).Value = data.Sum((HubApplicationsSummaryRow x) => x.Pending);
		ws.Cell(rowIdx, 9).Value = data.Sum((HubApplicationsSummaryRow x) => x.GrandTotal);
		ws.Row(rowIdx).Style.Font.Bold = true;
		ws.Row(rowIdx).Style.Fill.BackgroundColor = XLColor.FromHtml("#1F4E78");
		ws.Row(rowIdx).Style.Font.FontColor = XLColor.White;
		for (int col3 = 1; col3 <= 9; col3++)
		{
			ws.Cell(rowIdx, col3).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
			if (col3 > 4)
			{
				ws.Cell(rowIdx, col3).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
			}
		}
		if (rowIdx > 4)
		{
			IXLRange numberRange = ws.Range(4, 5, rowIdx, 9);
			numberRange.Style.NumberFormat.Format = "#,##0";
		}
		ws.Columns().AdjustToContents();
		using MemoryStream stream = new MemoryStream();
		workbook.SaveAs(stream);
		return stream.ToArray();
	}

	public async Task<byte[]> GenerateHubApprovedGoodsReportAsync(string monthEnd, string userId, string userRole)
	{
		if (string.IsNullOrEmpty(monthEnd) || monthEnd.Equals("Current", StringComparison.OrdinalIgnoreCase) || monthEnd.Equals("null", StringComparison.OrdinalIgnoreCase))
		{
			monthEnd = null;
		}
		string sqlQuery = "\r\nWITH NormalizedPWords AS (\r\n    SELECT \r\n        ID, PName, CellNo, Role, isActive,\r\n        CAST(COALESCE(NULLIF(RepID, ''), NULLIF(DealerID, ''), NULLIF(ConsultentID, '')) AS VARCHAR(50)) AS ActiveCode,\r\n        Contact,\r\n        DealerID,\r\n        ConsultentID\r\n    FROM dbo.PWords\r\n),\r\nUserHierarchyPaths AS (\r\n    SELECT ID AS StartUserID, ID AS CurrentUserID, Role AS CurrentRole, 0 AS Level\r\n    FROM NormalizedPWords\r\n    UNION ALL\r\n    SELECT uhp.StartUserID, parent.ID, parent.Role, uhp.Level + 1\r\n    FROM UserHierarchyPaths uhp\r\n    INNER JOIN dbo.UserHierarchy uh ON uhp.CurrentUserID = uh.ChildID\r\n    INNER JOIN NormalizedPWords parent ON uh.ParentID = parent.ID\r\n    WHERE uhp.Level < 10\r\n),\r\nHierarchyMap AS (\r\n    SELECT \r\n        StartUserID,\r\n        MAX(CASE WHEN CurrentRole = 'Dealer' THEN CurrentUserID END) AS DealerID\r\n    FROM UserHierarchyPaths\r\n    GROUP BY StartUserID\r\n),\r\nBaseData AS (\r\n    SELECT \r\n        ad.ApplicationID,\r\n        ad.MonthEnd,\r\n        startingUser.ID AS StartingUserID,\r\n        startingUser.PName AS StartingUserName,\r\n        startingUser.Role AS StartingUserRole,\r\n        hm.DealerID AS DealerUserID,\r\n        COALESCE(dealerUser.PName, startingUser.PName, 'No Store') AS StoreName,\r\n        COALESCE(NULLIF(dealerUser.DealerID, ''), NULLIF(startingUser.DealerID, '')) AS StoreCode,\r\n        CASE \r\n            WHEN startingUser.Role = 'Consultant' THEN COALESCE(startingUser.Contact, 'Unknown Consultant') \r\n            ELSE 'Store / Non-Consultant' \r\n        END AS ConsultantName,\r\n        CASE \r\n            WHEN startingUser.Role = 'Consultant' THEN NULLIF(startingUser.ConsultentID, '') \r\n            ELSE NULL \r\n        END AS ConsultantCode,\r\n        ISNULL(CASE WHEN ad.Description1 IN ('Goods', 'Hardware') THEN ad.Total1 ELSE 0 END, 0) +\r\n        ISNULL(CASE WHEN ad.Description2 IN ('Goods', 'Hardware') THEN ad.Total2 ELSE 0 END, 0) +\r\n        ISNULL(CASE WHEN ad.Description3 IN ('Goods', 'Hardware') THEN ad.Total3 ELSE 0 END, 0) AS GoodsAmount\r\n    FROM ApplicationData ad\r\n    LEFT JOIN NormalizedPWords startingUser ON CAST(ad.Dealer_code AS VARCHAR(50)) = startingUser.ActiveCode\r\n    LEFT JOIN HierarchyMap hm ON startingUser.ID = hm.StartUserID\r\n    LEFT JOIN NormalizedPWords dealerUser ON hm.DealerID = dealerUser.ID\r\n    WHERE ad.Firstname1 <> 'Test' \r\n      AND ad.Appr_Decl IN ('Approved', 'A')\r\n      AND (\r\n          (@MonthEnd IS NULL AND ad.MonthEnd IS NULL)\r\n          OR ad.MonthEnd = @MonthEnd\r\n      )\r\n      AND (\r\n          @UserRole = 'Admin' \r\n          OR EXISTS (\r\n              SELECT 1 \r\n              FROM UserHierarchyPaths p \r\n              WHERE p.StartUserID = startingUser.ID \r\n                AND p.CurrentUserID = @UserID\r\n          )\r\n      )\r\n)\r\nSELECT \r\n    StartingUserID,\r\n    StoreName,\r\n    MAX(DealerUserID) AS StoreUserID,\r\n    MAX(StoreCode) AS StoreCode,\r\n    ConsultantName,\r\n    MAX(ConsultantCode) AS ConsultantCode,\r\n    SUM(GoodsAmount) AS SumOfAmount,\r\n    COUNT(*) AS CountOfAmount\r\nFROM BaseData\r\nGROUP BY StoreName, ConsultantName, StartingUserID\r\nORDER BY StoreName, ConsultantName;";
		using SqlConnection connection = new SqlConnection(_db.ConnectionString());
		DynamicParameters parameters = new DynamicParameters();
		parameters.Add("@MonthEnd", monthEnd);
		parameters.Add("@UserID", userId);
		parameters.Add("@UserRole", userRole);
		List<HubApprovedGoodsRow> data = (await connection.QueryAsync<HubApprovedGoodsRow>(sqlQuery, parameters)).ToList();
		using XLWorkbook workbook = new XLWorkbook();
		IXLWorksheet ws = workbook.Worksheets.Add("Approved Goods Sum");
		IXLCell titleCell = ws.Cell(1, 1);
		titleCell.Value = "Hub Approved Goods Sum by Store - " + (monthEnd ?? "Current Month");
		titleCell.Style.Font.Bold = true;
		titleCell.Style.Font.FontSize = 14.0;
		titleCell.Style.Fill.BackgroundColor = XLColor.FromHtml("#1F4E78");
		titleCell.Style.Font.FontColor = XLColor.White;
		ws.Range(1, 1, 1, 6).Merge();
		titleCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
		string[] headers = new string[6] { "Store / Consultant", "User ID", "Dealer Code", "Consultant Code", "Sum of AMOUNT", "Count of Approved Deals" };
		for (int i = 0; i < headers.Length; i++)
		{
			IXLCell cell = ws.Cell(3, i + 1);
			cell.Value = headers[i];
			cell.Style.Font.Bold = true;
			cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#65C7F7");
			cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
			cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
		}
		int rowIdx = 4;
		var grouped = (from d in data
			group d by d.StoreName into g
			select new
			{
				StoreName = g.Key,
				StoreUserID = g.FirstOrDefault()?.StoreUserID,
				StoreCode = g.FirstOrDefault()?.StoreCode,
				SumOfAmount = g.Sum((HubApprovedGoodsRow x) => x.SumOfAmount),
				CountOfAmount = g.Sum((HubApprovedGoodsRow x) => x.CountOfAmount),
				Consultants = g.ToList()
			} into g
			orderby g.StoreName
			select g).ToList();
		foreach (var group in grouped)
		{
			ws.Cell(rowIdx, 1).Value = group.StoreName;
			ws.Cell(rowIdx, 2).Value = group.StoreUserID;
			ws.Cell(rowIdx, 3).Value = group.StoreCode;
			ws.Cell(rowIdx, 4).Value = "";
			ws.Cell(rowIdx, 5).Value = group.SumOfAmount;
			ws.Cell(rowIdx, 6).Value = group.CountOfAmount;
			ws.Row(rowIdx).Style.Font.Bold = true;
			ws.Row(rowIdx).Style.Fill.BackgroundColor = XLColor.FromHtml("#D9E1F2");
			for (int col = 1; col <= 6; col++)
			{
				ws.Cell(rowIdx, col).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
				if (col > 4)
				{
					ws.Cell(rowIdx, col).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
				}
				else if (col >= 2 && col <= 4)
				{
					ws.Cell(rowIdx, col).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
				}
			}
			rowIdx++;
			List<HubApprovedGoodsRow> realConsultants = group.Consultants.Where((HubApprovedGoodsRow c) => c.ConsultantName != "Store / Non-Consultant").ToList();
			if (!realConsultants.Any())
			{
				continue;
			}
			foreach (HubApprovedGoodsRow cons in group.Consultants)
			{
				ws.Cell(rowIdx, 1).Value = "   " + cons.ConsultantName;
				ws.Cell(rowIdx, 2).Value = cons.StartingUserID;
				ws.Cell(rowIdx, 3).Value = "";
				ws.Cell(rowIdx, 4).Value = cons.ConsultantCode;
				ws.Cell(rowIdx, 5).Value = cons.SumOfAmount;
				ws.Cell(rowIdx, 6).Value = cons.CountOfAmount;
				for (int col2 = 1; col2 <= 6; col2++)
				{
					ws.Cell(rowIdx, col2).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
					if (col2 > 4)
					{
						ws.Cell(rowIdx, col2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
					}
					else if (col2 >= 2 && col2 <= 4)
					{
						ws.Cell(rowIdx, col2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
					}
				}
				rowIdx++;
			}
		}
		ws.Cell(rowIdx, 1).Value = "Grand Total";
		ws.Cell(rowIdx, 2).Value = "";
		ws.Cell(rowIdx, 3).Value = "";
		ws.Cell(rowIdx, 4).Value = "";
		ws.Cell(rowIdx, 5).Value = data.Sum((HubApprovedGoodsRow x) => x.SumOfAmount);
		ws.Cell(rowIdx, 6).Value = data.Sum((HubApprovedGoodsRow x) => x.CountOfAmount);
		ws.Row(rowIdx).Style.Font.Bold = true;
		ws.Row(rowIdx).Style.Fill.BackgroundColor = XLColor.FromHtml("#1F4E78");
		ws.Row(rowIdx).Style.Font.FontColor = XLColor.White;
		for (int col3 = 1; col3 <= 6; col3++)
		{
			ws.Cell(rowIdx, col3).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
			if (col3 > 4)
			{
				ws.Cell(rowIdx, col3).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
			}
		}
		if (rowIdx > 4)
		{
			IXLRange amountRange = ws.Range(4, 5, rowIdx, 5);
			amountRange.Style.NumberFormat.Format = "R #,##0.00";
			IXLRange countRange = ws.Range(4, 6, rowIdx, 6);
			countRange.Style.NumberFormat.Format = "#,##0";
		}
		ws.Columns().AdjustToContents();
		using MemoryStream stream = new MemoryStream();
		workbook.SaveAs(stream);
		return stream.ToArray();
	}

        public static double CalculateCumulativeInterest(double principal, double annualRate, int totalMonths)
        {
            // 1. Convert annual rate to a monthly decimal (e.g., 28% -> 0.28 / 12)
            double monthlyRate = annualRate / 12;

            // 2. Calculate the exact Monthly Payment (PMT Formula)
            // PMT = (P * r) / (1 - (1 + r)^-n)
            double rawMonthlyPayment = (principal * monthlyRate) / (1 - Math.Pow(1 + monthlyRate, -totalMonths));

            double remainingBalance = principal;
            double cumulativeInterest = 0;

            // 3. Process the reducing balance month-by-month
            for (int month = 1; month <= totalMonths; month++)
            {
                // Calculate interest for this specific month based on current outstanding principal
                // Crucial: Round to 2 decimals immediately to mimic database ledger intervals
                double interestForMonth = Math.Round(remainingBalance * monthlyRate, 2, MidpointRounding.AwayFromZero);

                // Calculate how much of the payment goes toward the principal balance
                double principalForMonth = rawMonthlyPayment - interestForMonth;

                // Accumulate the interest bucket
                cumulativeInterest += interestForMonth;

                // Drop the remaining balance for the next month's calculation loop
                remainingBalance -= principalForMonth;
            }

            return Math.Round(cumulativeInterest, 2, MidpointRounding.AwayFromZero);
        }

        private class VettingRawRow
        {
            public decimal ApplicationID { get; set; }
            public DateTime DateApplyed { get; set; }
            public DateTime? DataCapturedDate { get; set; }
            public DateTime? ApprovedDatetime { get; set; }
            public string Appr_Decl { get; set; }
            public decimal? FinalLoanAmount { get; set; }
            public decimal? PreApproveSurplus { get; set; }
            public decimal? IntrestRate { get; set; }
            public int? FinalTerm { get; set; }
            public DateTime? VettingDateTime { get; set; }
        }

                        private class CreditVettingWeeklyRow
        {
            public string WeekLabel { get; set; }
            public int QuickCheck { get; set; }
            public int PreOffer { get; set; }
            public int PreOfferApproved { get; set; }
            public int Afford { get; set; }
            public int Auth { get; set; }
            public double? WklyAvgLoan { get; set; }
            public double? WklyAvgGP { get; set; }
            public int Declined { get; set; }
            public int Pending { get; set; }
            public TimeSpan? AvgQuickCheckToAffordability { get; set; }
            public TimeSpan? AvgAffordabilityToApproval { get; set; }
            public TimeSpan? AvgQuickCheckToApproval { get; set; }
        }



        private decimal GetDealGP(VettingRawRow row)
        {
            decimal loanAmt = row.FinalLoanAmount ?? 0m;
            decimal interestRate = row.IntrestRate ?? 0m;
            int term = row.FinalTerm ?? 0;
            
            if (loanAmt <= 0m || term <= 0)
            {
                return 0m;
            }
            
            decimal initiationFeeBase = 0m;
            if (interestRate > 30m)
            {
                initiationFeeBase = Convert.ToDecimal(550.0 + ((double)loanAmt - 1000.0) * 0.1);
                if (initiationFeeBase > 2600m)
                {
                    initiationFeeBase = 2600m;
                }
            }
            else
            {
                initiationFeeBase = Convert.ToDecimal(165.0 + ((double)loanAmt - 1000.0) * 0.1);
                if (initiationFeeBase > 1050m)
                {
                    initiationFeeBase = 1050m;
                }
            }
            
            if (initiationFeeBase < 0m)
            {
                initiationFeeBase = 0m;
            }
            
            decimal initiationFeeVat = initiationFeeBase * 0.15m;
            decimal servicefee = 60m * term;
            
            decimal financialfee = Convert.ToDecimal(CalculateCumulativeInterest(
                Convert.ToDouble(loanAmt + initiationFeeBase + initiationFeeVat),
                Convert.ToDouble(interestRate / 100m),
                term
            ));
            
            return initiationFeeBase + financialfee + servicefee;
        }

        private string FormatTimeSpan(TimeSpan? ts)
        {
            if (ts == null) return " D   H   M";
            return $"{(int)ts.Value.TotalDays} D {ts.Value.Hours} H {ts.Value.Minutes} M";
        }

                        public async Task<byte[]> GenerateCreditVettingWeeklyReportAsync(string startDateStr, string endDateStr)
        {
            DateTime startDate;
            DateTime endDate;
            
            if (!DateTime.TryParse(startDateStr, out startDate))
            {
                var threeMonthsAgo = DateTime.Today.AddMonths(-3);
                startDate = new DateTime(threeMonthsAgo.Year, threeMonthsAgo.Month, 1);
            }
            if (!DateTime.TryParse(endDateStr, out endDate))
            {
                endDate = DateTime.Today;
            }
            
            var weeks = new List<(DateTime Start, DateTime End)>();
            DateTime current = endDate;
            while (current >= startDate)
            {
                DateTime weekEnd = current;
                DateTime weekStart = current.AddDays(-6);
                if (weekStart < startDate)
                {
                    weekStart = startDate;
                }
                weeks.Add((weekStart, weekEnd));
                current = weekStart.AddDays(-1);
            }
            
            string sqlQuery = @"
                SELECT 
                    ad.ApplicationID,
                    ad.DateApplyed,
                    ad.DataCapturedDate,
                    ad.ApprovedDatetime,
                    ad.Appr_Decl,
                    ad.FinalLoanAmount,
                    ad.PreApproveSurplus,
                    ad.IntrestRate,
                    ad.FinalTerm,
                    ar.VettingDateTime
                FROM ApplicationData ad
                LEFT JOIN AffordabilityReport ar ON ad.ApplicationID = ar.ApplicationId AND ar.Active = 1
                WHERE ad.DateApplyed >= @StartDate AND ad.DateApplyed <= @EndDate
                  AND ad.Firstname1 <> 'Test'";
                  
            var allApps = new List<VettingRawRow>();
            clsDatabase db = _db;
            using (var connection = new SqlConnection(db.ConnectionString()))
            {
                await connection.OpenAsync();
                var rawData = await connection.QueryAsync<VettingRawRow>(sqlQuery, new { StartDate = startDate, EndDate = endDate });
                allApps = rawData.ToList();
            }

            var reportRows = new List<CreditVettingWeeklyRow>();
            foreach (var week in weeks)
            {
                var weekApps = allApps.Where(a => a.DateApplyed >= week.Start && a.DateApplyed <= week.End).ToList();
                
                var row = new CreditVettingWeeklyRow
                {
                    WeekLabel = $"{week.Start:dd.MM.yyyy}-{week.End:dd.MM.yyyy}",
                    QuickCheck = weekApps.Count,
                    PreOffer = weekApps.Count(a => a.PreApproveSurplus > 0),
                    PreOfferApproved = weekApps.Count(a => a.PreApproveSurplus > 0 && a.Appr_Decl != null && (a.Appr_Decl.Trim().Equals("A", StringComparison.OrdinalIgnoreCase) || a.Appr_Decl.Trim().Equals("Approved", StringComparison.OrdinalIgnoreCase))),
                    Afford = weekApps.Count(a => a.VettingDateTime != null),
                    Auth = weekApps.Count(a => a.Appr_Decl != null && a.Appr_Decl.Trim().Equals("A", StringComparison.OrdinalIgnoreCase)),
                    Declined = weekApps.Count(a => a.Appr_Decl != null && a.Appr_Decl.Trim().Equals("D", StringComparison.OrdinalIgnoreCase)),
                    Pending = weekApps.Count(a => a.Appr_Decl == null || a.Appr_Decl.Trim() == "")
                };
                
                var approvedDeals = weekApps.Where(a => a.Appr_Decl != null && a.Appr_Decl.Trim().Equals("A", StringComparison.OrdinalIgnoreCase) && a.FinalLoanAmount != null).ToList();
                if (approvedDeals.Any())
                {
                    row.WklyAvgLoan = approvedDeals.Average(a => (double)a.FinalLoanAmount.Value);
                    row.WklyAvgGP = approvedDeals.Average(a => (double)GetDealGP(a));
                }
                
                var quickToCheckApps = weekApps.Where(a => a.DataCapturedDate != null).ToList();
                if (quickToCheckApps.Any())
                {
                    double totalSeconds = quickToCheckApps.Sum(a => (a.DataCapturedDate.Value - a.DateApplyed).TotalSeconds);
                    row.AvgQuickCheckToAffordability = TimeSpan.FromSeconds(totalSeconds / quickToCheckApps.Count);
                }
                
                var affordToApprovedApps = approvedDeals.Where(a => a.VettingDateTime != null && a.ApprovedDatetime != null).ToList();
                if (affordToApprovedApps.Any())
                {
                    double totalSeconds = affordToApprovedApps.Sum(a => (a.ApprovedDatetime.Value - a.VettingDateTime.Value).TotalSeconds);
                    row.AvgAffordabilityToApproval = TimeSpan.FromSeconds(totalSeconds / affordToApprovedApps.Count);
                }

                var quickCheckToApprovedApps = approvedDeals.Where(a => a.ApprovedDatetime != null).ToList();
                if (quickCheckToApprovedApps.Any())
                {
                    double totalSeconds = quickCheckToApprovedApps.Sum(a => (a.ApprovedDatetime.Value - a.DateApplyed).TotalSeconds);
                    row.AvgQuickCheckToApproval = TimeSpan.FromSeconds(totalSeconds / quickCheckToApprovedApps.Count);
                }
                
                reportRows.Add(row);
            }

            using (var workbook = new XLWorkbook())
            {
                var ws = workbook.Worksheets.Add("Credit Vetting Weekly");
                ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;
                ws.PageSetup.PaperSize = XLPaperSize.A4Paper;
                ws.PageSetup.FitToPages(1, 0);

                // 1. Title Block
                var titleCell = ws.Cell(1, 1);
                titleCell.Value = "Credit Vetting Weekly Report";
                ws.Range(1, 1, 1, 27).Merge();
                titleCell.Style.Font.Bold = true;
                titleCell.Style.Font.FontSize = 16;
                titleCell.Style.Font.FontColor = XLColor.Black;
                titleCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                ws.Row(1).Height = 40;

                // 2. Subtitle / Range
                var subCell = ws.Cell(2, 1);
                subCell.Value = $"Period: {startDate:dd-MMM-yyyy} to {endDate:dd-MMM-yyyy}";
                ws.Range(2, 1, 2, 27).Merge();
                subCell.Style.Font.Italic = true;
                subCell.Style.Font.FontSize = 11;
                subCell.Style.Font.FontColor = XLColor.Black;
                subCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                ws.Row(2).Height = 25;

                // 3. Super headers
                ws.Cell(3, 1).Value = "VETTING";
                ws.Range(3, 2, 3, 17).Merge();
                ws.Cell(3, 2).Value = "APPLICATIONS";
                ws.Range(3, 18, 3, 19).Merge();
                ws.Cell(3, 18).Value = "DEAL VALUES";
                ws.Range(3, 20, 3, 24).Merge();
                ws.Cell(3, 20).Value = "DECLINED & PENDING";
                ws.Range(3, 25, 3, 27).Merge();
                ws.Cell(3, 25).Value = "APPLICATION TIMING";

                for (int col = 1; col <= 27; col++)
                {
                    var cell = ws.Cell(3, col);
                    cell.Style.Font.Bold = true;
                    cell.Style.Font.FontSize = 11;
                    cell.Style.Font.FontColor = XLColor.Black;
                    cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                    cell.Style.Border.OutsideBorderColor = XLColor.FromHtml("#CBD5E1");
                }
                ws.Row(3).Height = 22;

                // 4. Column Headers
                string[] headers = new string[] {
                    "Week", "Quick Check", "Pre-Offer", "Wkly %", "Accum %", 
                    "Pre-Offer Approved", "Pre-Offer Approved %",
                    "Afford", "Wkly %", "Accum %", 
                    "Auth", "Au. to Pre-offer", "Pre-Offer to Approved Accum %", "Auth.to Total Apps", 
                    "Auth.to Total Accum %", "AU to AFF", "Auth to Afford Accum %", "Wkly Avg Value of Deals", 
                    "Wkly GP Value of Deals", "App.s Declined", "Wkly Decl to Total Apps %", "Accum %", 
                    "Still Pending", "%", "Quick Check to Affordability", "Affordability to Approval",
                    "Quick Check to Approval"
                };

                for (int i = 0; i < headers.Length; i++)
                {
                    var cell = ws.Cell(4, i + 1);
                    cell.Value = headers[i];
                    cell.Style.Font.Bold = true;
                    cell.Style.Font.FontSize = 11;
                    cell.Style.Font.FontColor = XLColor.Black;
                    cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                    cell.Style.Alignment.TextRotation = 90;
                    cell.Style.Alignment.WrapText = true;
                    cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                    cell.Style.Border.OutsideBorderColor = XLColor.FromHtml("#CBD5E1");
                }
                ws.Row(4).Height = 130;

                // 5. Data Rows
                int lastRow = 4 + reportRows.Count;
                for (int i = 0; i < reportRows.Count; i++)
                {
                    int r = 5 + i;
                    var rowData = reportRows[i];

                    ws.Cell(r, 1).Value = rowData.WeekLabel;
                    ws.Cell(r, 2).Value = rowData.QuickCheck;
                    ws.Cell(r, 3).Value = rowData.PreOffer;

                    // Formulas
                    ws.Cell(r, 4).FormulaA1 = $"=IF(B{r}>0, C{r}/B{r}, 0)";
                    ws.Cell(r, 5).FormulaA1 = $"=IF(SUM(B{r}:B${lastRow})>0, SUM(C{r}:C${lastRow})/SUM(B{r}:B${lastRow}), 0)";

                    ws.Cell(r, 6).Value = rowData.PreOfferApproved;
                    ws.Cell(r, 7).FormulaA1 = $"=IF(B{r}>0, F{r}/B{r}, 0)";

                    ws.Cell(r, 8).Value = rowData.Afford;
                    ws.Cell(r, 9).FormulaA1 = $"=IF(C{r}>0, H{r}/C{r}, 0)";
                    ws.Cell(r, 10).FormulaA1 = $"=IF(SUM(C{r}:C${lastRow})>0, SUM(H{r}:H${lastRow})/SUM(C{r}:C${lastRow}), 0)";

                    ws.Cell(r, 11).Value = rowData.Auth;
                    ws.Cell(r, 12).FormulaA1 = $"=IF(C{r}>0, K{r}/C{r}, 0)";
                    ws.Cell(r, 13).FormulaA1 = $"=IF(SUM(C{r}:C${lastRow})>0, SUM(K{r}:K${lastRow})/SUM(C{r}:C${lastRow}), 0)";
                    ws.Cell(r, 14).FormulaA1 = $"=IF(B{r}>0, K{r}/B{r}, 0)";
                    ws.Cell(r, 15).FormulaA1 = $"=IF(SUM(B{r}:B${lastRow})>0, SUM(K{r}:K${lastRow})/SUM(B{r}:B${lastRow}), 0)";
                    ws.Cell(r, 16).FormulaA1 = $"=IF(H{r}>0, K{r}/H{r}, 0)";
                    ws.Cell(r, 17).FormulaA1 = $"=IF(SUM(H{r}:H${lastRow})>0, SUM(K{r}:K${lastRow})/SUM(H{r}:H${lastRow}), 0)";

                    ws.Cell(r, 18).Value = rowData.WklyAvgLoan ?? 0.0;
                    ws.Cell(r, 19).Value = rowData.WklyAvgGP ?? 0.0;

                    ws.Cell(r, 20).Value = rowData.Declined;
                    ws.Cell(r, 21).FormulaA1 = $"=IF(B{r}>0, T{r}/B{r}, 0)";
                    ws.Cell(r, 22).FormulaA1 = $"=IF(SUM(B{r}:B${lastRow})>0, SUM(T{r}:T${lastRow})/SUM(B{r}:B${lastRow}), 0)";

                    ws.Cell(r, 23).Value = rowData.Pending;
                    ws.Cell(r, 24).FormulaA1 = $"=IF(B{r}>0, W{r}/B{r}, 0)";

                    ws.Cell(r, 25).Value = FormatTimeSpan(rowData.AvgQuickCheckToAffordability);
                    ws.Cell(r, 26).Value = FormatTimeSpan(rowData.AvgAffordabilityToApproval);
                    ws.Cell(r, 27).Value = FormatTimeSpan(rowData.AvgQuickCheckToApproval);

                    // Row Heights & Alignments
                    ws.Row(r).Height = 20;
                    ws.Cell(r, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    ws.Cell(r, 25).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    ws.Cell(r, 26).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    ws.Cell(r, 27).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                    for (int col = 2; col <= 24; col++)
                    {
                        ws.Cell(r, col).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                    }

                    // Formatting types (No decimals, no currency symbols)
                    ws.Cell(r, 2).Style.NumberFormat.Format = "#,##0";
                    ws.Cell(r, 3).Style.NumberFormat.Format = "#,##0";
                    ws.Cell(r, 4).Style.NumberFormat.Format = "0%";
                    ws.Cell(r, 5).Style.NumberFormat.Format = "0%";
                    ws.Cell(r, 6).Style.NumberFormat.Format = "#,##0";
                    ws.Cell(r, 7).Style.NumberFormat.Format = "0%";
                    ws.Cell(r, 8).Style.NumberFormat.Format = "#,##0";
                    ws.Cell(r, 9).Style.NumberFormat.Format = "0%";
                    ws.Cell(r, 10).Style.NumberFormat.Format = "0%";
                    ws.Cell(r, 11).Style.NumberFormat.Format = "#,##0";
                    ws.Cell(r, 12).Style.NumberFormat.Format = "0%";
                    ws.Cell(r, 13).Style.NumberFormat.Format = "0%";
                    ws.Cell(r, 14).Style.NumberFormat.Format = "0%";
                    ws.Cell(r, 15).Style.NumberFormat.Format = "0%";
                    ws.Cell(r, 16).Style.NumberFormat.Format = "0%";
                    ws.Cell(r, 17).Style.NumberFormat.Format = "0%";
                    ws.Cell(r, 18).Style.NumberFormat.Format = "#,##0";
                    ws.Cell(r, 19).Style.NumberFormat.Format = "#,##0";
                    ws.Cell(r, 20).Style.NumberFormat.Format = "#,##0";
                    ws.Cell(r, 21).Style.NumberFormat.Format = "0%";
                    ws.Cell(r, 22).Style.NumberFormat.Format = "0%";
                    ws.Cell(r, 23).Style.NumberFormat.Format = "#,##0";
                    ws.Cell(r, 24).Style.NumberFormat.Format = "0%";

                    // Apply thin borders
                    for (int col = 1; col <= 27; col++)
                    {
                        var cell = ws.Cell(r, col);
                        cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                        cell.Style.Border.OutsideBorderColor = XLColor.FromHtml("#E2E8F0");
                    }
                }

                // 6. Summary Rows
                int avgRow = lastRow + 1;
                ws.Cell(avgRow, 1).Value = "Averages";
                ws.Cell(avgRow, 2).FormulaA1 = $"=AVERAGE(B5:B{lastRow})";
                ws.Cell(avgRow, 3).FormulaA1 = $"=AVERAGE(C5:C{lastRow})";
                ws.Cell(avgRow, 4).FormulaA1 = $"=AVERAGE(D5:D{lastRow})";
                ws.Cell(avgRow, 5).FormulaA1 = $"=AVERAGE(E5:E{lastRow})";
                ws.Cell(avgRow, 6).FormulaA1 = $"=AVERAGE(F5:F{lastRow})";
                ws.Cell(avgRow, 7).FormulaA1 = $"=AVERAGE(G5:G{lastRow})";
                ws.Cell(avgRow, 8).FormulaA1 = $"=AVERAGE(H5:H{lastRow})";
                ws.Cell(avgRow, 9).FormulaA1 = $"=AVERAGE(I5:I{lastRow})";
                ws.Cell(avgRow, 10).FormulaA1 = $"=AVERAGE(J5:J{lastRow})";
                ws.Cell(avgRow, 11).FormulaA1 = $"=AVERAGE(K5:K{lastRow})";
                ws.Cell(avgRow, 12).FormulaA1 = $"=AVERAGE(L5:L{lastRow})";
                ws.Cell(avgRow, 13).FormulaA1 = $"=AVERAGE(M5:M{lastRow})";
                ws.Cell(avgRow, 14).FormulaA1 = $"=AVERAGE(N5:N{lastRow})";
                ws.Cell(avgRow, 15).FormulaA1 = $"=AVERAGE(O5:O{lastRow})";
                ws.Cell(avgRow, 16).FormulaA1 = $"=AVERAGE(P5:P{lastRow})";
                ws.Cell(avgRow, 17).FormulaA1 = $"=AVERAGE(Q5:Q{lastRow})";
                ws.Cell(avgRow, 18).FormulaA1 = $"=AVERAGE(R5:R{lastRow})";
                ws.Cell(avgRow, 19).FormulaA1 = $"=AVERAGE(S5:S{lastRow})";
                ws.Cell(avgRow, 20).FormulaA1 = $"=AVERAGE(T5:T{lastRow})";
                ws.Cell(avgRow, 21).FormulaA1 = $"=AVERAGE(U5:U{lastRow})";
                ws.Cell(avgRow, 22).FormulaA1 = $"=AVERAGE(V5:V{lastRow})";
                ws.Cell(avgRow, 23).FormulaA1 = $"=AVERAGE(W5:W{lastRow})";
                ws.Cell(avgRow, 24).FormulaA1 = $"=AVERAGE(X5:X{lastRow})";

                var qcToAffordSecs = reportRows.Where(r => r.AvgQuickCheckToAffordability != null).Select(r => r.AvgQuickCheckToAffordability.Value.TotalSeconds).ToList();
                if (qcToAffordSecs.Any())
                {
                    ws.Cell(avgRow, 25).Value = FormatTimeSpan(TimeSpan.FromSeconds(qcToAffordSecs.Average()));
                }
                else
                {
                    ws.Cell(avgRow, 25).Value = " D   H   M";
                }

                var affordToApproveSecs = reportRows.Where(r => r.AvgAffordabilityToApproval != null).Select(r => r.AvgAffordabilityToApproval.Value.TotalSeconds).ToList();
                if (affordToApproveSecs.Any())
                {
                    ws.Cell(avgRow, 26).Value = FormatTimeSpan(TimeSpan.FromSeconds(affordToApproveSecs.Average()));
                }
                else
                {
                    ws.Cell(avgRow, 26).Value = " D   H   M";
                }

                var qcToApproveSecs = reportRows.Where(r => r.AvgQuickCheckToApproval != null).Select(r => r.AvgQuickCheckToApproval.Value.TotalSeconds).ToList();
                if (qcToApproveSecs.Any())
                {
                    ws.Cell(avgRow, 27).Value = FormatTimeSpan(TimeSpan.FromSeconds(qcToApproveSecs.Average()));
                }
                else
                {
                    ws.Cell(avgRow, 27).Value = " D   H   M";
                }

                // Style Averages Row
                ws.Row(avgRow).Height = 22;
                ws.Row(avgRow).Style.Font.Bold = true;
                ws.Cell(avgRow, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                ws.Cell(avgRow, 25).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                ws.Cell(avgRow, 26).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                ws.Cell(avgRow, 27).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                for (int col = 2; col <= 24; col++)
                {
                    ws.Cell(avgRow, col).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                }

                // Formats for Averages
                ws.Cell(avgRow, 2).Style.NumberFormat.Format = "#,##0";
                ws.Cell(avgRow, 3).Style.NumberFormat.Format = "#,##0";
                ws.Cell(avgRow, 4).Style.NumberFormat.Format = "0.0%";
                ws.Cell(avgRow, 5).Style.NumberFormat.Format = "0.0%";
                ws.Cell(avgRow, 6).Style.NumberFormat.Format = "#,##0";
                ws.Cell(avgRow, 7).Style.NumberFormat.Format = "0.0%";
                ws.Cell(avgRow, 8).Style.NumberFormat.Format = "#,##0";
                ws.Cell(avgRow, 9).Style.NumberFormat.Format = "0.0%";
                ws.Cell(avgRow, 10).Style.NumberFormat.Format = "0.0%";
                ws.Cell(avgRow, 11).Style.NumberFormat.Format = "#,##0";
                ws.Cell(avgRow, 12).Style.NumberFormat.Format = "0.0%";
                ws.Cell(avgRow, 13).Style.NumberFormat.Format = "0.0%";
                ws.Cell(avgRow, 14).Style.NumberFormat.Format = "0.0%";
                ws.Cell(avgRow, 15).Style.NumberFormat.Format = "0.0%";
                ws.Cell(avgRow, 16).Style.NumberFormat.Format = "0.0%";
                ws.Cell(avgRow, 17).Style.NumberFormat.Format = "0.0%";
                ws.Cell(avgRow, 18).Style.NumberFormat.Format = "R #,##0.00";
                ws.Cell(avgRow, 19).Style.NumberFormat.Format = "R #,##0.00";
                ws.Cell(avgRow, 20).Style.NumberFormat.Format = "#,##0";
                ws.Cell(avgRow, 21).Style.NumberFormat.Format = "0.0%";
                ws.Cell(avgRow, 22).Style.NumberFormat.Format = "0.0%";
                ws.Cell(avgRow, 23).Style.NumberFormat.Format = "#,##0";
                ws.Cell(avgRow, 24).Style.NumberFormat.Format = "0.0%";

                for (int col = 1; col <= 27; col++)
                {
                    var cell = ws.Cell(avgRow, col);
                    cell.Style.Border.TopBorder = XLBorderStyleValues.Thin;
                    cell.Style.Border.TopBorderColor = XLColor.FromHtml("#CBD5E1");
                    cell.Style.Border.BottomBorder = XLBorderStyleValues.Double;
                    cell.Style.Border.BottomBorderColor = XLColor.FromHtml("#94A3B8");
                    cell.Style.Border.LeftBorder = XLBorderStyleValues.Thin;
                    cell.Style.Border.LeftBorderColor = XLColor.FromHtml("#E2E8F0");
                    cell.Style.Border.RightBorder = XLBorderStyleValues.Thin;
                    cell.Style.Border.RightBorderColor = XLColor.FromHtml("#E2E8F0");
                }

                // 4Wk Average Row
                if (reportRows.Count >= 4)
                {
                    int fourWkRow = avgRow + 1;
                    ws.Cell(fourWkRow, 1).Value = "4Wk Average";
                    
                    ws.Cell(fourWkRow, 2).FormulaA1 = $"=AVERAGE(B{lastRow-3}:B{lastRow})";
                    ws.Cell(fourWkRow, 3).FormulaA1 = $"=AVERAGE(C{lastRow-3}:C{lastRow})";
                    ws.Cell(fourWkRow, 4).FormulaA1 = $"=AVERAGE(D{lastRow-3}:D{lastRow})";
                    ws.Cell(fourWkRow, 5).FormulaA1 = $"=AVERAGE(E{lastRow-3}:E{lastRow})";
                    ws.Cell(fourWkRow, 6).FormulaA1 = $"=AVERAGE(F{lastRow-3}:F{lastRow})";
                    ws.Cell(fourWkRow, 7).FormulaA1 = $"=AVERAGE(G{lastRow-3}:G{lastRow})";
                    ws.Cell(fourWkRow, 8).FormulaA1 = $"=AVERAGE(H{lastRow-3}:H{lastRow})";
                    ws.Cell(fourWkRow, 9).FormulaA1 = $"=AVERAGE(I{lastRow-3}:I{lastRow})";
                    ws.Cell(fourWkRow, 10).FormulaA1 = $"=AVERAGE(J{lastRow-3}:J{lastRow})";
                    ws.Cell(fourWkRow, 11).FormulaA1 = $"=AVERAGE(K{lastRow-3}:K{lastRow})";
                    ws.Cell(fourWkRow, 12).FormulaA1 = $"=AVERAGE(L{lastRow-3}:L{lastRow})";
                    ws.Cell(fourWkRow, 13).FormulaA1 = $"=AVERAGE(M{lastRow-3}:M{lastRow})";
                    ws.Cell(fourWkRow, 14).FormulaA1 = $"=AVERAGE(N{lastRow-3}:N{lastRow})";
                    ws.Cell(fourWkRow, 15).FormulaA1 = $"=AVERAGE(O{lastRow-3}:O{lastRow})";
                    ws.Cell(fourWkRow, 16).FormulaA1 = $"=AVERAGE(P{lastRow-3}:P{lastRow})";
                    ws.Cell(fourWkRow, 17).FormulaA1 = $"=AVERAGE(Q{lastRow-3}:Q{lastRow})";
                    ws.Cell(fourWkRow, 18).FormulaA1 = $"=AVERAGE(R{lastRow-3}:R{lastRow})";
                    ws.Cell(fourWkRow, 19).FormulaA1 = $"=AVERAGE(S{lastRow-3}:S{lastRow})";
                    ws.Cell(fourWkRow, 20).FormulaA1 = $"=AVERAGE(T{lastRow-3}:T{lastRow})";
                    ws.Cell(fourWkRow, 21).FormulaA1 = $"=AVERAGE(U{lastRow-3}:U{lastRow})";
                    ws.Cell(fourWkRow, 22).FormulaA1 = $"=AVERAGE(V{lastRow-3}:V{lastRow})";
                    ws.Cell(fourWkRow, 23).FormulaA1 = $"=AVERAGE(W{lastRow-3}:W{lastRow})";
                    ws.Cell(fourWkRow, 24).FormulaA1 = $"=AVERAGE(X{lastRow-3}:X{lastRow})";

                    var last4Rows = reportRows.Skip(reportRows.Count - 4).ToList();
                    
                    var qcToAffordSecs4 = last4Rows.Where(r => r.AvgQuickCheckToAffordability != null).Select(r => r.AvgQuickCheckToAffordability.Value.TotalSeconds).ToList();
                    if (qcToAffordSecs4.Any())
                    {
                        ws.Cell(fourWkRow, 25).Value = FormatTimeSpan(TimeSpan.FromSeconds(qcToAffordSecs4.Average()));
                    }
                    else
                    {
                        ws.Cell(fourWkRow, 25).Value = " D   H   M";
                    }

                    var affordToApproveSecs4 = last4Rows.Where(r => r.AvgAffordabilityToApproval != null).Select(r => r.AvgAffordabilityToApproval.Value.TotalSeconds).ToList();
                    if (affordToApproveSecs4.Any())
                    {
                        ws.Cell(fourWkRow, 26).Value = FormatTimeSpan(TimeSpan.FromSeconds(affordToApproveSecs4.Average()));
                    }
                    else
                    {
                        ws.Cell(fourWkRow, 26).Value = " D   H   M";
                    }

                    var qcToApproveSecs4 = last4Rows.Where(r => r.AvgQuickCheckToApproval != null).Select(r => r.AvgQuickCheckToApproval.Value.TotalSeconds).ToList();
                    if (qcToApproveSecs4.Any())
                    {
                        ws.Cell(fourWkRow, 27).Value = FormatTimeSpan(TimeSpan.FromSeconds(qcToApproveSecs4.Average()));
                    }
                    else
                    {
                        ws.Cell(fourWkRow, 27).Value = " D   H   M";
                    }

                    // Style 4Wk Average Row
                    ws.Row(fourWkRow).Height = 22;
                    ws.Row(fourWkRow).Style.Font.Bold = true;
                    ws.Cell(fourWkRow, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    ws.Cell(fourWkRow, 25).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    ws.Cell(fourWkRow, 26).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    ws.Cell(fourWkRow, 27).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                    for (int col = 2; col <= 24; col++)
                    {
                        ws.Cell(fourWkRow, col).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                    }

                    // Formats
                    ws.Cell(fourWkRow, 2).Style.NumberFormat.Format = "#,##0";
                    ws.Cell(fourWkRow, 3).Style.NumberFormat.Format = "#,##0";
                    ws.Cell(fourWkRow, 4).Style.NumberFormat.Format = "0.0%";
                    ws.Cell(fourWkRow, 5).Style.NumberFormat.Format = "0.0%";
                    ws.Cell(fourWkRow, 6).Style.NumberFormat.Format = "#,##0";
                    ws.Cell(fourWkRow, 7).Style.NumberFormat.Format = "0.0%";
                    ws.Cell(fourWkRow, 8).Style.NumberFormat.Format = "#,##0";
                    ws.Cell(fourWkRow, 9).Style.NumberFormat.Format = "0.0%";
                    ws.Cell(fourWkRow, 10).Style.NumberFormat.Format = "0.0%";
                    ws.Cell(fourWkRow, 11).Style.NumberFormat.Format = "#,##0";
                    ws.Cell(fourWkRow, 12).Style.NumberFormat.Format = "0.0%";
                    ws.Cell(fourWkRow, 13).Style.NumberFormat.Format = "0.0%";
                    ws.Cell(fourWkRow, 14).Style.NumberFormat.Format = "0.0%";
                    ws.Cell(fourWkRow, 15).Style.NumberFormat.Format = "0.0%";
                    ws.Cell(fourWkRow, 16).Style.NumberFormat.Format = "0.0%";
                    ws.Cell(fourWkRow, 17).Style.NumberFormat.Format = "0.0%";
                    ws.Cell(fourWkRow, 18).Style.NumberFormat.Format = "R #,##0.00";
                    ws.Cell(fourWkRow, 19).Style.NumberFormat.Format = "R #,##0.00";
                    ws.Cell(fourWkRow, 20).Style.NumberFormat.Format = "#,##0";
                    ws.Cell(fourWkRow, 21).Style.NumberFormat.Format = "0.0%";
                    ws.Cell(fourWkRow, 22).Style.NumberFormat.Format = "0.0%";
                    ws.Cell(fourWkRow, 23).Style.NumberFormat.Format = "#,##0";
                    ws.Cell(fourWkRow, 24).Style.NumberFormat.Format = "0.0%";

                    for (int col = 1; col <= 27; col++)
                    {
                        var cell = ws.Cell(fourWkRow, col);
                        cell.Style.Border.TopBorder = XLBorderStyleValues.Thin;
                        cell.Style.Border.TopBorderColor = XLColor.FromHtml("#CBD5E1");
                        cell.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
                        cell.Style.Border.BottomBorderColor = XLColor.FromHtml("#CBD5E1");
                        cell.Style.Border.LeftBorder = XLBorderStyleValues.Thin;
                        cell.Style.Border.LeftBorderColor = XLColor.FromHtml("#E2E8F0");
                        cell.Style.Border.RightBorder = XLBorderStyleValues.Thin;
                        cell.Style.Border.RightBorderColor = XLColor.FromHtml("#E2E8F0");
                    }
                }

                // Global font styling (Segoe UI)
                for (int r = 1; r <= (reportRows.Count >= 4 ? avgRow + 2 : avgRow + 1); r++)
                {
                    for (int col = 1; col <= 27; col++)
                    {
                        ws.Cell(r, col).Style.Font.FontName = "Segoe UI";
                    }
                }

                // Auto-fit Columns based on data rows, then enforce minimum width to allow wrapping
                int lastDataOrSummaryRow = reportRows.Count >= 4 ? avgRow + 2 : avgRow + 1;
                for (int col = 1; col <= 27; col++)
                {
                    ws.Column(col).AdjustToContents(5, lastDataOrSummaryRow);
                    double currentWidth = ws.Column(col).Width;
                    
                    double minWidth = 10;
                    if (col == 1) minWidth = 24; // Week label
                    else if (col == 13) minWidth = 16; // Pre-Offer to Approved Accum %
                    else if (col == 18 || col == 19) minWidth = 18; // Currency values
                    else if (col == 25 || col == 26) minWidth = 18; // Duration strings
                    
                    if (currentWidth < minWidth)
                    {
                        ws.Column(col).Width = minWidth;
                    }
                    else
                    {
                        ws.Column(col).Width = currentWidth + 2;
                    }
                }

                workbook.RecalculateAllFormulas();

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    return stream.ToArray();
                }
            }
        }



        public async Task<byte[]> GenerateSalesActivitySummaryByRepAsync(string monthEnd, string userId, string userRole)
        {
            int targetMonth = 0;
            int targetYear = 0;
            bool queryForNullMonthEnd = false;

            if (string.IsNullOrEmpty(monthEnd) || 
                monthEnd.Equals("Current", StringComparison.OrdinalIgnoreCase) || 
                monthEnd.Equals("null", StringComparison.OrdinalIgnoreCase))
            {
                // clsDatabase dbHelper = new clsDatabase();
                DateTime? maxClosedDate = null;
                try
                {
                    using (var connection = new SqlConnection(_db.ConnectionString()))
                    {
                        await connection.OpenAsync();
                        var monthEnds = await connection.QueryAsync<string>(
                            "SELECT DISTINCT MonthEnd FROM ApplicationData WHERE MonthEnd IS NOT NULL AND MonthEnd LIKE '[0-9][0-9]-[0-9][0-9][0-9][0-9]'"
                        );
                        
                        foreach (var me in monthEnds)
                        {
                            if (DateTime.TryParseExact(me, "MM-yyyy", null, System.Globalization.DateTimeStyles.None, out DateTime parsedDate))
                            {
                                if (maxClosedDate == null || parsedDate > maxClosedDate.Value)
                                {
                                    maxClosedDate = parsedDate;
                                }
                            }
                        }
                    }
                }
                catch (Exception)
                {
                }

                if (maxClosedDate != null)
                {
                    var nextMonthDate = maxClosedDate.Value.AddMonths(1);
                    targetMonth = nextMonthDate.Month;
                    targetYear = nextMonthDate.Year;
                }
                else
                {
                    var today = DateTime.Today;
                    if (today.Day >= 21)
                    {
                        var nextMonth = today.AddMonths(1);
                        targetMonth = nextMonth.Month;
                        targetYear = nextMonth.Year;
                    }
                    else
                    {
                        targetMonth = today.Month;
                        targetYear = today.Year;
                    }
                }
                monthEnd = $"{targetMonth:D2}-{targetYear}";
                queryForNullMonthEnd = true;
            }
            else
            {
                var parts = monthEnd.Split('-');
                if (parts.Length == 2 && int.TryParse(parts[0], out int m) && int.TryParse(parts[1], out int y))
                {
                    targetMonth = m;
                    targetYear = y;
                }
                else
                {
                    throw new ArgumentException("Invalid monthEnd format. Expected MM-yyyy.");
                }
            }

            string sqlQuery = @"
WITH NormalizedPWords AS (
    SELECT 
        ID, PName, CellNo, Role, isActive,
        CAST(COALESCE(NULLIF(RepID, ''), NULLIF(DealerID, ''), NULLIF(ConsultentID, '')) AS VARCHAR(50)) AS ActiveCode,
        Contact,
        DealerID,
        ConsultentID,
        RepCode
    FROM dbo.PWords
),
UserHierarchyPaths AS (
    SELECT 
        ID AS StartUserID, 
        ID AS CurrentUserID, 
        Role AS CurrentRole, 
        IsSubRep,
        0 AS Level
    FROM dbo.PWords
    
    UNION ALL
    
    SELECT 
        uhp.StartUserID, 
        parent.ID, 
        parent.Role, 
        parent.IsSubRep,
        uhp.Level + 1
    FROM UserHierarchyPaths uhp
    INNER JOIN dbo.UserHierarchy uh ON uhp.CurrentUserID = uh.ChildID
    INNER JOIN dbo.PWords parent ON uh.ParentID = parent.ID
    WHERE (uhp.CurrentRole <> 'Rep' OR ISNULL(uhp.IsSubRep, 0) = 1) AND uhp.Level < 10
),
HierarchyMap AS (
    SELECT 
        StartUserID,
        MAX(CASE WHEN CurrentRole = 'Rep' AND ISNULL(IsSubRep, 0) = 0 THEN CurrentUserID END) AS RepUserID,
        MAX(CASE WHEN CurrentRole = 'Dealer' THEN CurrentUserID END) AS DealerUserID
    FROM UserHierarchyPaths
    GROUP BY StartUserID
),
BaseData AS (
    SELECT 
        ad.ApplicationID,
        ad.MonthEnd,
        startingUser.PName AS StartingUserName,
        repInfo.RepCode AS RepCode,
        repInfo.PName AS RepName,
        repInfo.ID AS RepUserID,
        COALESCE(dealerUser.PName, startingUser.PName, 'No Store') AS StoreName,
        COALESCE(NULLIF(dealerUser.DealerID, ''), NULLIF(startingUser.DealerID, '')) AS StoreCode,
        COALESCE(NULLIF(startingUser.Contact, ''), startingUser.PName) AS ConsultantName,
        CASE WHEN ad.Appr_Decl IN ('Approved', 'A') THEN 1 ELSE 0 END AS IsApproved,
        CASE WHEN ad.Appr_Decl IN ('Cancelled', 'C') THEN 1 ELSE 0 END AS IsCancelled,
        CASE WHEN ad.Appr_Decl IN ('Declined', 'D') THEN 1 ELSE 0 END AS IsDeclined,
        CASE WHEN ad.Appr_Decl NOT IN ('Approved', 'A', 'Cancelled', 'C', 'Declined', 'D') OR ad.Appr_Decl IS NULL THEN 1 ELSE 0 END AS IsPending,
        ad.FinalLoanAmount
    FROM ApplicationData ad
    LEFT JOIN NormalizedPWords startingUser ON CAST(ad.Dealer_code AS VARCHAR(50)) = startingUser.ActiveCode
    LEFT JOIN HierarchyMap hm ON startingUser.ID = hm.StartUserID
    LEFT JOIN NormalizedPWords dealerUser ON hm.DealerUserID = dealerUser.ID
    LEFT JOIN NormalizedPWords repInfo ON hm.RepUserID = repInfo.ID
    WHERE ad.Firstname1 <> 'Test'
      AND (
          (@QueryForNullMonthEnd = 1 AND ad.MonthEnd IS NULL)
          OR ad.MonthEnd = @MonthEnd
      )
      AND (
          @UserRole = 'Admin'
          OR repInfo.ID = @UserID
      )
)
SELECT 
    RepCode,
    RepName,
    StoreName,
    ConsultantName,
    IsApproved,
    IsCancelled,
    IsDeclined,
    IsPending,
    COALESCE(FinalLoanAmount, 0) AS FinalLoanAmount
FROM BaseData";

            // clsDatabase db = new clsDatabase();
            var rawDeals = new List<SalesActivityRawDeal>();

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                var parameters = new DynamicParameters();
                parameters.Add("@MonthEnd", monthEnd);
                parameters.Add("@QueryForNullMonthEnd", queryForNullMonthEnd ? 1 : 0);
                parameters.Add("@UserID", userId);
                parameters.Add("@UserRole", userRole);

                var data = await connection.QueryAsync<SalesActivityRawDeal>(sqlQuery, parameters);
                rawDeals = data.ToList();
            }

            // Group by Rep
            var repGroups = rawDeals
                .GroupBy(d => new { 
                    RepCode = string.IsNullOrEmpty(d.RepCode) ? "SUSPENSE" : d.RepCode.Trim().ToUpper(), 
                    RepName = string.IsNullOrEmpty(d.RepName) ? "Suspense" : d.RepName.Trim() 
                })
                .OrderBy(g => g.Key.RepCode)
                .ToList();

            using (var workbook = new XLWorkbook())
            {
                if (!repGroups.Any())
                {
                    // Create an empty placeholder sheet if no records exist
                    var ws = workbook.Worksheets.Add("No Activity");
                    ws.Cell(1, 1).Value = "No sales activity recorded for the period.";
                    ws.Cell(1, 1).Style.Font.Italic = true;
                }

                foreach (var repGroup in repGroups)
                {
                    string sheetName = repGroup.Key.RepCode;
                    // Sanitize sheet name
                    sheetName = sheetName.Replace("\\", "").Replace("/", "").Replace("?", "").Replace("*", "").Replace("[", "").Replace("]", "");
                    if (sheetName.Length > 31) sheetName = sheetName.Substring(0, 31);
                    if (string.IsNullOrEmpty(sheetName)) sheetName = "REP";

                    // Ensure unique sheet name
                    int suffix = 1;
                    string finalSheetName = sheetName;
                    while (workbook.Worksheets.Any(w => w.Name.Equals(finalSheetName, StringComparison.OrdinalIgnoreCase)))
                    {
                        suffix++;
                        string suffixStr = $"_{suffix}";
                        if (sheetName.Length + suffixStr.Length > 31)
                        {
                            finalSheetName = sheetName.Substring(0, 31 - suffixStr.Length) + suffixStr;
                        }
                        else
                        {
                            finalSheetName = sheetName + suffixStr;
                        }
                    }

                    var ws = workbook.Worksheets.Add(finalSheetName);
                    ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;
                    ws.PageSetup.PaperSize = XLPaperSize.A4Paper;
                    ws.PageSetup.FitToPages(1, 0);

                    // 1. Title Block
                    ws.Range(1, 1, 1, 10).Merge();
                    var titleCell = ws.Cell(1, 1);
                    titleCell.Value = "SALES ACTIVITY SUMMARY BY REP";
                    titleCell.Style.Font.Bold = true;
                    titleCell.Style.Font.FontSize = 14;
                    titleCell.Style.Font.FontColor = XLColor.Black;
                    titleCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    ws.Row(1).Height = 35;

                    // 2. Info Block
                    ws.Cell(3, 1).Value = "AREA CODE";
                    ws.Cell(3, 1).Style.Font.Bold = true;
                    ws.Cell(3, 2).Value = repGroup.Key.RepCode;
                    
                    ws.Cell(4, 1).Value = "REP";
                    ws.Cell(4, 1).Style.Font.Bold = true;
                    ws.Cell(4, 2).Value = repGroup.Key.RepName.ToUpper();
                    
                    ws.Cell(5, 1).Value = "MONTH";
                    ws.Cell(5, 1).Style.Font.Bold = true;
                    ws.Cell(5, 2).Value = monthEnd;

                    // Row spacing
                    ws.Row(3).Height = 18;
                    ws.Row(4).Height = 18;
                    ws.Row(5).Height = 18;

                    // 3. Table Headers (Row 7)
                    ws.Cell(7, 1).Value = "DEALER/CONSULTANT";
                    ws.Cell(7, 2).Value = "APPROVED";
                    ws.Cell(7, 3).Value = "CANCELLED";
                    ws.Cell(7, 4).Value = "DECLINED";
                    ws.Cell(7, 5).Value = "PENDING";
                    ws.Cell(7, 6).Value = "TOTAL";

                    ws.Cell(7, 8).Value = "DEALER/CONSULTANT";
                    ws.Cell(7, 9).Value = "COUNT";
                    ws.Cell(7, 10).Value = "RAND VALUE";

                    for (int c = 1; c <= 10; c++)
                    {
                        if (c == 7) continue;
                        var cell = ws.Cell(7, c);
                        cell.Style.Font.Bold = true;
                        cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                        cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                        cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                        cell.Style.Border.OutsideBorderColor = XLColor.FromHtml("#CBD5E1");
                    }
                    ws.Row(7).Height = 25;

                    // 4. Populate Grouped Data
                    // Group raw deals by Store, then by Consultant
                    var storeGroups = repGroup
                        .GroupBy(d => string.IsNullOrEmpty(d.StoreName) ? "Unknown Store" : d.StoreName.Trim())
                        .OrderBy(sg => sg.Key)
                        .ToList();

                    int rTable1 = 8;
                    int rTable2 = 8;

                    foreach (var storeGroup in storeGroups)
                    {
                        var consultantGroups = storeGroup
                            .GroupBy(d => string.IsNullOrEmpty(d.ConsultantName) ? "Store Capture" : d.ConsultantName.Trim())
                            .OrderBy(cg => cg.Key)
                            .ToList();

                        // --- Table 1 Write ---
                        int dealerRowIdx1 = rTable1;
                        ws.Cell(rTable1, 1).Value = storeGroup.Key.ToUpper();
                        ws.Cell(rTable1, 1).Style.Font.Bold = true;
                        rTable1++;

                        int consStartRow1 = rTable1;
                        foreach (var consGroup in consultantGroups)
                        {
                            int appCount = consGroup.Sum(d => d.IsApproved);
                            int canCount = consGroup.Sum(d => d.IsCancelled);
                            int decCount = consGroup.Sum(d => d.IsDeclined);
                            int penCount = consGroup.Sum(d => d.IsPending);
                            int totCount = appCount + canCount + decCount + penCount;

                            ws.Cell(rTable1, 1).Value = "  " + consGroup.Key; // indented
                            if (appCount > 0) ws.Cell(rTable1, 2).Value = appCount; else ws.Cell(rTable1, 2).Value = "";
                            if (canCount > 0) ws.Cell(rTable1, 3).Value = canCount; else ws.Cell(rTable1, 3).Value = "";
                            if (decCount > 0) ws.Cell(rTable1, 4).Value = decCount; else ws.Cell(rTable1, 4).Value = "";
                            if (penCount > 0) ws.Cell(rTable1, 5).Value = penCount; else ws.Cell(rTable1, 5).Value = "";
                            if (totCount > 0) ws.Cell(rTable1, 6).Value = totCount; else ws.Cell(rTable1, 6).Value = "";

                            ws.Cell(rTable1, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
                            for (int c = 2; c <= 6; c++)
                            {
                                ws.Cell(rTable1, c).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                                ws.Cell(rTable1, c).Style.NumberFormat.Format = "#,##0";
                            }
                            ws.Row(rTable1).Height = 20;
                            rTable1++;
                        }
                        int consEndRow1 = rTable1 - 1;

                        // SUM formulas for Table 1 Dealer row
                        ws.Cell(dealerRowIdx1, 2).FormulaA1 = $"=SUM(B{consStartRow1}:B{consEndRow1})";
                        ws.Cell(dealerRowIdx1, 3).FormulaA1 = $"=SUM(C{consStartRow1}:C{consEndRow1})";
                        ws.Cell(dealerRowIdx1, 4).FormulaA1 = $"=SUM(D{consStartRow1}:D{consEndRow1})";
                        ws.Cell(dealerRowIdx1, 5).FormulaA1 = $"=SUM(E{consStartRow1}:E{consEndRow1})";
                        ws.Cell(dealerRowIdx1, 6).FormulaA1 = $"=SUM(F{consStartRow1}:F{consEndRow1})";

                        for (int c = 2; c <= 6; c++)
                        {
                            ws.Cell(dealerRowIdx1, c).Style.Font.Bold = true;
                            ws.Cell(dealerRowIdx1, c).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                            ws.Cell(dealerRowIdx1, c).Style.NumberFormat.Format = "#,##0";
                        }
                        ws.Row(dealerRowIdx1).Height = 20;


                        // --- Table 2 Write ---
                        bool storeHasApproved = storeGroup.Any(d => d.IsApproved == 1);
                        if (storeHasApproved)
                        {
                            int dealerRowIdx2 = rTable2;
                            ws.Cell(rTable2, 8).Value = storeGroup.Key.ToUpper();
                            ws.Cell(rTable2, 8).Style.Font.Bold = true;
                            rTable2++;

                            int consStartRow2 = rTable2;
                            foreach (var consGroup in consultantGroups)
                            {
                                bool consultantHasApproved = consGroup.Any(d => d.IsApproved == 1);
                                if (consultantHasApproved)
                                {
                                    int appCount = consGroup.Sum(d => d.IsApproved);
                                    decimal approvedLoanSum = consGroup.Where(d => d.IsApproved == 1).Sum(d => d.FinalLoanAmount);

                                    ws.Cell(rTable2, 8).Value = "  " + consGroup.Key; // indented
                                    if (appCount > 0) ws.Cell(rTable2, 9).Value = appCount; else ws.Cell(rTable2, 9).Value = "";
                                    if (appCount > 0 && approvedLoanSum > 0) ws.Cell(rTable2, 10).Value = approvedLoanSum; else ws.Cell(rTable2, 10).Value = "";

                                    ws.Cell(rTable2, 8).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
                                    ws.Cell(rTable2, 9).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                                    ws.Cell(rTable2, 9).Style.NumberFormat.Format = "#,##0";
                                    ws.Cell(rTable2, 10).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                                    ws.Cell(rTable2, 10).Style.NumberFormat.Format = "#,##0";

                                    ws.Row(rTable2).Height = 20;
                                    rTable2++;
                                }
                            }
                            int consEndRow2 = rTable2 - 1;

                            // SUM formulas for Table 2 Dealer row
                            ws.Cell(dealerRowIdx2, 9).FormulaA1 = $"=SUM(I{consStartRow2}:I{consEndRow2})";
                            ws.Cell(dealerRowIdx2, 10).FormulaA1 = $"=SUM(J{consStartRow2}:J{consEndRow2})";

                            ws.Cell(dealerRowIdx2, 9).Style.Font.Bold = true;
                            ws.Cell(dealerRowIdx2, 9).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                            ws.Cell(dealerRowIdx2, 9).Style.NumberFormat.Format = "#,##0";
                            ws.Cell(dealerRowIdx2, 10).Style.Font.Bold = true;
                            ws.Cell(dealerRowIdx2, 10).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                            ws.Cell(dealerRowIdx2, 10).Style.NumberFormat.Format = "#,##0";
                            ws.Row(dealerRowIdx2).Height = 20;
                        }
                    }

                    // --- Grand Total Rows ---
                    // Table 1 Grand Total
                    int grandTotalRow1 = rTable1;
                    ws.Cell(grandTotalRow1, 1).Value = "Grand Total";
                    ws.Cell(grandTotalRow1, 1).Style.Font.Bold = true;
                    if (rTable1 > 8)
                    {
                        ws.Cell(grandTotalRow1, 2).FormulaA1 = $"=SUMIF(A8:A{grandTotalRow1-1}, \"  *\", B8:B{grandTotalRow1-1})";
                        ws.Cell(grandTotalRow1, 3).FormulaA1 = $"=SUMIF(A8:A{grandTotalRow1-1}, \"  *\", C8:C{grandTotalRow1-1})";
                        ws.Cell(grandTotalRow1, 4).FormulaA1 = $"=SUMIF(A8:A{grandTotalRow1-1}, \"  *\", D8:D{grandTotalRow1-1})";
                        ws.Cell(grandTotalRow1, 5).FormulaA1 = $"=SUMIF(A8:A{grandTotalRow1-1}, \"  *\", E8:E{grandTotalRow1-1})";
                        ws.Cell(grandTotalRow1, 6).FormulaA1 = $"=SUMIF(A8:A{grandTotalRow1-1}, \"  *\", F8:F{grandTotalRow1-1})";
                    }
                    else
                    {
                        for (int c = 2; c <= 6; c++) ws.Cell(grandTotalRow1, c).Value = 0;
                    }

                    for (int c = 1; c <= 6; c++)
                    {
                        var cell = ws.Cell(grandTotalRow1, c);
                        cell.Style.Font.Bold = true;
                        if (c >= 2)
                        {
                            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                            cell.Style.NumberFormat.Format = "#,##0";
                        }
                        cell.Style.Border.TopBorder = XLBorderStyleValues.Thin;
                        cell.Style.Border.TopBorderColor = XLColor.FromHtml("#CBD5E1");
                        cell.Style.Border.BottomBorder = XLBorderStyleValues.Double;
                        cell.Style.Border.BottomBorderColor = XLColor.FromHtml("#94A3B8");
                    }
                    ws.Row(grandTotalRow1).Height = 22;


                    // Table 2 Grand Total
                    int grandTotalRow2 = rTable2;
                    ws.Cell(grandTotalRow2, 8).Value = "Grand Total";
                    ws.Cell(grandTotalRow2, 8).Style.Font.Bold = true;
                    if (rTable2 > 8)
                    {
                        ws.Cell(grandTotalRow2, 9).FormulaA1 = $"=SUMIF(H8:H{grandTotalRow2-1}, \"  *\", I8:I{grandTotalRow2-1})";
                        ws.Cell(grandTotalRow2, 10).FormulaA1 = $"=SUMIF(H8:H{grandTotalRow2-1}, \"  *\", J8:J{grandTotalRow2-1})";
                    }
                    else
                    {
                        ws.Cell(grandTotalRow2, 9).Value = 0;
                        ws.Cell(grandTotalRow2, 10).Value = 0;
                    }

                    for (int c = 8; c <= 10; c++)
                    {
                        var cell = ws.Cell(grandTotalRow2, c);
                        cell.Style.Font.Bold = true;
                        if (c >= 9)
                        {
                            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                            cell.Style.NumberFormat.Format = "#,##0";
                        }
                        cell.Style.Border.TopBorder = XLBorderStyleValues.Thin;
                        cell.Style.Border.TopBorderColor = XLColor.FromHtml("#CBD5E1");
                        cell.Style.Border.BottomBorder = XLBorderStyleValues.Double;
                        cell.Style.Border.BottomBorderColor = XLColor.FromHtml("#94A3B8");
                    }
                    ws.Row(grandTotalRow2).Height = 22;


                    // --- Borders for Data Cells ---
                    // Table 1 data cell borders
                    for (int rowIdx = 8; rowIdx < grandTotalRow1; rowIdx++)
                    {
                        for (int colIdx = 1; colIdx <= 6; colIdx++)
                        {
                            var cell = ws.Cell(rowIdx, colIdx);
                            cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                            cell.Style.Border.OutsideBorderColor = XLColor.FromHtml("#E2E8F0");
                        }
                    }

                    // Table 2 data cell borders
                    for (int rowIdx = 8; rowIdx < grandTotalRow2; rowIdx++)
                    {
                        for (int colIdx = 8; colIdx <= 10; colIdx++)
                        {
                            var cell = ws.Cell(rowIdx, colIdx);
                            cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                            cell.Style.Border.OutsideBorderColor = XLColor.FromHtml("#E2E8F0");
                        }
                    }


                    // --- Global Font Styling ---
                    int maxRowUsed = Math.Max(grandTotalRow1, grandTotalRow2);
                    for (int rowIdx = 1; rowIdx <= maxRowUsed; rowIdx++)
                    {
                        for (int colIdx = 1; colIdx <= 10; colIdx++)
                        {
                            if (colIdx == 7) continue;
                            ws.Cell(rowIdx, colIdx).Style.Font.FontName = "Segoe UI";
                        }
                    }

                    // Enforce custom narrow widths for printed columns
                    ws.Column(1).Width = 32;
                    ws.Column(2).Width = 11;
                    ws.Column(3).Width = 11;
                    ws.Column(4).Width = 11;
                    ws.Column(5).Width = 11;
                    ws.Column(6).Width = 11;
                    ws.Column(7).Width = 3;
                    ws.Column(8).Width = 32;
                    ws.Column(9).Width = 11;
                    ws.Column(10).Width = 15;
                }

                workbook.RecalculateAllFormulas();

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    return stream.ToArray();
                }
            }
        }

        private class SalesActivityRawDeal
        {
            public string RepCode { get; set; }
            public string RepName { get; set; }
            public string StoreName { get; set; }
            public string ConsultantName { get; set; }
            public int IsApproved { get; set; }
            public int IsCancelled { get; set; }
            public int IsDeclined { get; set; }
            public int IsPending { get; set; }
            public decimal FinalLoanAmount { get; set; }
        }

                        private class CreditVettingMonthlyRow
        {
            public string MonthLabel { get; set; }
            public int QuickCheck { get; set; }
            public int PreOffer { get; set; }
            public int PreOfferApproved { get; set; }
            public int Afford { get; set; }
            public int Auth { get; set; }
            public double? MthAvgLoan { get; set; }
            public double? MthAvgGP { get; set; }
            public int Declined { get; set; }
            public int Pending { get; set; }
            public TimeSpan? AvgQuickCheckToAffordability { get; set; }
            public TimeSpan? AvgAffordabilityToApproval { get; set; }
            public TimeSpan? AvgQuickCheckToApproval { get; set; }
        }



                        public async Task<byte[]> GenerateCreditVettingPerformanceReportAsync(string startDateStr, string endDateStr)
        {
            DateTime startDate;
            DateTime endDate;
            
            if (!DateTime.TryParse(startDateStr, out startDate))
            {
                var threeMonthsAgo = DateTime.Today.AddMonths(-3);
                startDate = new DateTime(threeMonthsAgo.Year, threeMonthsAgo.Month, 1);
            }
            if (!DateTime.TryParse(endDateStr, out endDate))
            {
                endDate = DateTime.Today;
            }
            
            var months = new List<(DateTime Start, DateTime End)>();
            DateTime current = new DateTime(startDate.Year, startDate.Month, 1);
            DateTime lastMonthStart = new DateTime(endDate.Year, endDate.Month, 1);
            while (current <= lastMonthStart)
            {
                DateTime mStart = current;
                DateTime mEnd = current.AddMonths(1).AddDays(-1);
                if (mEnd > endDate)
                {
                    mEnd = endDate;
                }
                months.Add((mStart, mEnd));
                current = current.AddMonths(1);
            }
            
            string sqlQuery = @"
                SELECT 
                    ad.ApplicationID,
                    ad.DateApplyed,
                    ad.DataCapturedDate,
                    ad.ApprovedDatetime,
                    ad.Appr_Decl,
                    ad.FinalLoanAmount,
                    ad.PreApproveSurplus,
                    ad.IntrestRate,
                    ad.FinalTerm,
                    ar.VettingDateTime
                FROM ApplicationData ad
                LEFT JOIN AffordabilityReport ar ON ad.ApplicationID = ar.ApplicationId AND ar.Active = 1
                WHERE ad.DateApplyed >= @StartDate AND ad.DateApplyed <= @EndDate
                  AND ad.Firstname1 <> 'Test'";
                  
            var allApps = new List<VettingRawRow>();
            clsDatabase db = _db;
            using (var connection = new SqlConnection(db.ConnectionString()))
            {
                await connection.OpenAsync();
                var rawData = await connection.QueryAsync<VettingRawRow>(sqlQuery, new { StartDate = startDate, EndDate = endDate });
                allApps = rawData.ToList();
            }

            var reportRows = new List<CreditVettingMonthlyRow>();
            foreach (var month in months)
            {
                var monthApps = allApps.Where(a => a.DateApplyed >= month.Start && a.DateApplyed <= month.End).ToList();
                
                string label = month.Start.Month == 1 
                    ? $"JAN {month.Start.Year}" 
                    : month.Start.ToString("MMM", System.Globalization.CultureInfo.InvariantCulture).ToUpper();
                    
                var row = new CreditVettingMonthlyRow
                {
                    MonthLabel = label,
                    QuickCheck = monthApps.Count,
                    PreOffer = monthApps.Count(a => a.PreApproveSurplus > 0),
                    PreOfferApproved = monthApps.Count(a => a.PreApproveSurplus > 0 && a.Appr_Decl != null && (a.Appr_Decl.Trim().Equals("A", StringComparison.OrdinalIgnoreCase) || a.Appr_Decl.Trim().Equals("Approved", StringComparison.OrdinalIgnoreCase))),
                    Afford = monthApps.Count(a => a.VettingDateTime != null),
                    Auth = monthApps.Count(a => a.Appr_Decl != null && a.Appr_Decl.Trim().Equals("A", StringComparison.OrdinalIgnoreCase)),
                    Declined = monthApps.Count(a => a.Appr_Decl != null && a.Appr_Decl.Trim().Equals("D", StringComparison.OrdinalIgnoreCase)),
                    Pending = monthApps.Count(a => a.Appr_Decl == null || a.Appr_Decl.Trim() == "")
                };
                
                var approvedDeals = monthApps.Where(a => a.Appr_Decl != null && a.Appr_Decl.Trim().Equals("A", StringComparison.OrdinalIgnoreCase) && a.FinalLoanAmount != null).ToList();
                if (approvedDeals.Any())
                {
                    row.MthAvgLoan = approvedDeals.Average(a => (double)a.FinalLoanAmount.Value);
                    row.MthAvgGP = approvedDeals.Average(a => (double)GetDealGP(a));
                }
                
                var quickToCheckApps = monthApps.Where(a => a.DataCapturedDate != null).ToList();
                if (quickToCheckApps.Any())
                {
                    double totalSeconds = quickToCheckApps.Sum(a => (a.DataCapturedDate.Value - a.DateApplyed).TotalSeconds);
                    row.AvgQuickCheckToAffordability = TimeSpan.FromSeconds(totalSeconds / quickToCheckApps.Count);
                }
                
                var affordToApprovedApps = approvedDeals.Where(a => a.VettingDateTime != null && a.ApprovedDatetime != null).ToList();
                if (affordToApprovedApps.Any())
                {
                    double totalSeconds = affordToApprovedApps.Sum(a => (a.ApprovedDatetime.Value - a.VettingDateTime.Value).TotalSeconds);
                    row.AvgAffordabilityToApproval = TimeSpan.FromSeconds(totalSeconds / affordToApprovedApps.Count);
                }

                var quickCheckToApprovedApps = approvedDeals.Where(a => a.ApprovedDatetime != null).ToList();
                if (quickCheckToApprovedApps.Any())
                {
                    double totalSeconds = quickCheckToApprovedApps.Sum(a => (a.ApprovedDatetime.Value - a.DateApplyed).TotalSeconds);
                    row.AvgQuickCheckToApproval = TimeSpan.FromSeconds(totalSeconds / quickCheckToApprovedApps.Count);
                }
                
                reportRows.Add(row);
            }

            using (var workbook = new XLWorkbook())
            {
                var ws = workbook.Worksheets.Add("Credit Vetting Performance");
                ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;
                ws.PageSetup.PaperSize = XLPaperSize.A4Paper;
                ws.PageSetup.FitToPages(1, 0);

                // 1. Title Block
                var titleCell = ws.Cell(1, 1);
                titleCell.Value = "Credit Vetting Performance";
                ws.Range(1, 1, 1, 27).Merge();
                titleCell.Style.Font.Bold = true;
                titleCell.Style.Font.FontSize = 14;
                titleCell.Style.Font.FontColor = XLColor.Black;
                titleCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                ws.Row(1).Height = 40;

                // 2. Subtitle / Range
                var subCell = ws.Cell(2, 1);
                subCell.Value = $"Period: {startDate:dd-MMM-yyyy} to {endDate:dd-MMM-yyyy}";
                ws.Range(2, 1, 2, 27).Merge();
                subCell.Style.Font.Italic = true;
                subCell.Style.Font.FontSize = 11;
                subCell.Style.Font.FontColor = XLColor.Black;
                subCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                ws.Row(2).Height = 25;

                // 3. Super headers
                ws.Cell(3, 1).Value = "MONTHLY";
                ws.Range(3, 2, 3, 17).Merge();
                ws.Cell(3, 2).Value = "APPLICATIONS";
                ws.Range(3, 18, 3, 19).Merge();
                ws.Cell(3, 18).Value = "DEALS";
                ws.Range(3, 20, 3, 24).Merge();
                ws.Cell(3, 20).Value = "DECLINED & PENDING";
                ws.Range(3, 25, 3, 27).Merge();
                ws.Cell(3, 25).Value = "APPLICATION TIMING";

                for (int col = 1; col <= 27; col++)
                {
                    var cell = ws.Cell(3, col);
                    cell.Style.Font.Bold = true;
                    cell.Style.Font.FontSize = 11;
                    cell.Style.Font.FontColor = XLColor.Black;
                    cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                    cell.Style.Border.OutsideBorderColor = XLColor.FromHtml("#CBD5E1");
                }
                ws.Row(3).Height = 22;

                // 4. Column Headers
                string[] headers = new string[] {
                    "Month", "Quick Check", "Pre-Offer", "Mthly %", "Accum %", 
                    "Pre-Offer Approved", "Pre-Offer Approved %",
                    "Afford", "Mthly %", "Accum %", 
                    "Auth", "Au. to Pre-offer", "Pre-Offer to Approved Accum %", "Auth.to Total Apps", 
                    "Auth.to Total Accum %", "AU to AFF", "Auth to Afford Accum %", "Avg Size Deals", 
                    "Avg GP Deals", "Rejected", "Mthly %", "Accum %", "Still Pending", "% Pending", 
                    "Quick Check to Affordability", "Affordability to Approval", "Quick Check to Approval"
                };

                for (int i = 0; i < headers.Length; i++)
                {
                    var cell = ws.Cell(4, i + 1);
                    cell.Value = headers[i];
                    cell.Style.Font.Bold = true;
                    cell.Style.Font.FontSize = 12;
                    cell.Style.Font.FontColor = XLColor.Black;
                    cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                    cell.Style.Alignment.TextRotation = 90;
                    cell.Style.Alignment.WrapText = true;
                    cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                    cell.Style.Border.OutsideBorderColor = XLColor.FromHtml("#CBD5E1");
                }
                ws.Row(4).Height = 130;

                // 5. Data Rows
                int lastRow = 4 + reportRows.Count;
                for (int i = 0; i < reportRows.Count; i++)
                {
                    int r = 5 + i;
                    var rowData = reportRows[i];

                    ws.Cell(r, 1).Value = rowData.MonthLabel;
                    ws.Cell(r, 2).Value = rowData.QuickCheck;
                    ws.Cell(r, 3).Value = rowData.PreOffer;

                    // Formulas
                    ws.Cell(r, 4).FormulaA1 = $"=IF(B{r}>0, C{r}/B{r}, 0)";
                    ws.Cell(r, 5).FormulaA1 = $"=IF(SUM(B$5:B{r})>0, SUM(C$5:C{r})/SUM(B$5:B{r}), 0)";

                    ws.Cell(r, 6).Value = rowData.PreOfferApproved;
                    ws.Cell(r, 7).FormulaA1 = $"=IF(B{r}>0, F{r}/B{r}, 0)";

                    ws.Cell(r, 8).Value = rowData.Afford;
                    ws.Cell(r, 9).FormulaA1 = $"=IF(C{r}>0, H{r}/C{r}, 0)";
                    ws.Cell(r, 10).FormulaA1 = $"=IF(SUM(C$5:C{r})>0, SUM(H$5:H{r})/SUM(C$5:C{r}), 0)";

                    ws.Cell(r, 11).Value = rowData.Auth;
                    ws.Cell(r, 12).FormulaA1 = $"=IF(C{r}>0, K{r}/C{r}, 0)";
                    ws.Cell(r, 13).FormulaA1 = $"=IF(SUM(C$5:C{r})>0, SUM(K$5:K{r})/SUM(C$5:C{r}), 0)";
                    ws.Cell(r, 14).FormulaA1 = $"=IF(B{r}>0, K{r}/B{r}, 0)";
                    ws.Cell(r, 15).FormulaA1 = $"=IF(SUM(B$5:B{r})>0, SUM(K$5:K{r})/SUM(B$5:B{r}), 0)";
                    ws.Cell(r, 16).FormulaA1 = $"=IF(H{r}>0, K{r}/H{r}, 0)";
                    ws.Cell(r, 17).FormulaA1 = $"=IF(SUM(H$5:H{r})>0, SUM(K$5:K{r})/SUM(H$5:H{r}), 0)";

                    ws.Cell(r, 18).Value = rowData.MthAvgLoan ?? 0.0;
                    ws.Cell(r, 19).Value = rowData.MthAvgGP ?? 0.0;

                    ws.Cell(r, 20).Value = rowData.Declined;
                    ws.Cell(r, 21).FormulaA1 = $"=IF(B{r}>0, T{r}/B{r}, 0)";
                    ws.Cell(r, 22).FormulaA1 = $"=IF(SUM(B$5:B{r})>0, SUM(T$5:T{r})/SUM(B$5:B{r}), 0)";

                    ws.Cell(r, 23).Value = rowData.Pending;
                    ws.Cell(r, 24).FormulaA1 = $"=IF(B{r}>0, W{r}/B{r}, 0)";

                    ws.Cell(r, 25).Value = FormatTimeSpan(rowData.AvgQuickCheckToAffordability);
                    ws.Cell(r, 26).Value = FormatTimeSpan(rowData.AvgAffordabilityToApproval);
                    ws.Cell(r, 27).Value = FormatTimeSpan(rowData.AvgQuickCheckToApproval);

                    ws.Row(r).Height = 20;
                    ws.Cell(r, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    ws.Cell(r, 25).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    ws.Cell(r, 26).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    ws.Cell(r, 27).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                    for (int col = 2; col <= 24; col++)
                    {
                        ws.Cell(r, col).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                    }

                    // Formatting types (No decimals, no currency symbols)
                    ws.Cell(r, 2).Style.NumberFormat.Format = "#,##0";
                    ws.Cell(r, 3).Style.NumberFormat.Format = "#,##0";
                    ws.Cell(r, 4).Style.NumberFormat.Format = "0%";
                    ws.Cell(r, 5).Style.NumberFormat.Format = "0%";
                    ws.Cell(r, 6).Style.NumberFormat.Format = "#,##0";
                    ws.Cell(r, 7).Style.NumberFormat.Format = "0%";
                    ws.Cell(r, 8).Style.NumberFormat.Format = "#,##0";
                    ws.Cell(r, 9).Style.NumberFormat.Format = "0%";
                    ws.Cell(r, 10).Style.NumberFormat.Format = "0%";
                    ws.Cell(r, 11).Style.NumberFormat.Format = "#,##0";
                    ws.Cell(r, 12).Style.NumberFormat.Format = "0%";
                    ws.Cell(r, 13).Style.NumberFormat.Format = "0%";
                    ws.Cell(r, 14).Style.NumberFormat.Format = "0%";
                    ws.Cell(r, 15).Style.NumberFormat.Format = "0%";
                    ws.Cell(r, 16).Style.NumberFormat.Format = "0%";
                    ws.Cell(r, 17).Style.NumberFormat.Format = "0%";
                    ws.Cell(r, 18).Style.NumberFormat.Format = "#,##0";
                    ws.Cell(r, 19).Style.NumberFormat.Format = "#,##0";
                    ws.Cell(r, 20).Style.NumberFormat.Format = "#,##0";
                    ws.Cell(r, 21).Style.NumberFormat.Format = "0%";
                    ws.Cell(r, 22).Style.NumberFormat.Format = "0%";
                    ws.Cell(r, 23).Style.NumberFormat.Format = "#,##0";
                    ws.Cell(r, 24).Style.NumberFormat.Format = "0%";

                    // Apply thin borders
                    for (int col = 1; col <= 27; col++)
                    {
                        var cell = ws.Cell(r, col);
                        cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                        cell.Style.Border.OutsideBorderColor = XLColor.FromHtml("#E2E8F0");
                    }
                }

                // 6. Summary Rows
                int avgRow = lastRow + 1;
                ws.Cell(avgRow, 1).Value = "Averages";
                ws.Cell(avgRow, 2).FormulaA1 = $"=AVERAGE(B5:B{lastRow})";
                ws.Cell(avgRow, 3).FormulaA1 = $"=AVERAGE(C5:C{lastRow})";
                ws.Cell(avgRow, 4).FormulaA1 = $"=AVERAGE(D5:D{lastRow})";
                ws.Cell(avgRow, 5).FormulaA1 = $"=AVERAGE(E5:E{lastRow})";
                ws.Cell(avgRow, 6).FormulaA1 = $"=AVERAGE(F5:F{lastRow})";
                ws.Cell(avgRow, 7).FormulaA1 = $"=AVERAGE(G5:G{lastRow})";
                ws.Cell(avgRow, 8).FormulaA1 = $"=AVERAGE(H5:H{lastRow})";
                ws.Cell(avgRow, 9).FormulaA1 = $"=AVERAGE(I5:I{lastRow})";
                ws.Cell(avgRow, 10).FormulaA1 = $"=AVERAGE(J5:J{lastRow})";
                ws.Cell(avgRow, 11).FormulaA1 = $"=AVERAGE(K5:K{lastRow})";
                ws.Cell(avgRow, 12).FormulaA1 = $"=AVERAGE(L5:L{lastRow})";
                ws.Cell(avgRow, 13).FormulaA1 = $"=AVERAGE(M5:M{lastRow})";
                ws.Cell(avgRow, 14).FormulaA1 = $"=AVERAGE(N5:N{lastRow})";
                ws.Cell(avgRow, 15).FormulaA1 = $"=AVERAGE(O5:O{lastRow})";
                ws.Cell(avgRow, 16).FormulaA1 = $"=AVERAGE(P5:P{lastRow})";
                ws.Cell(avgRow, 17).FormulaA1 = $"=AVERAGE(Q5:Q{lastRow})";
                ws.Cell(avgRow, 18).FormulaA1 = $"=AVERAGE(R5:R{lastRow})";
                ws.Cell(avgRow, 19).FormulaA1 = $"=AVERAGE(S5:S{lastRow})";
                ws.Cell(avgRow, 20).FormulaA1 = $"=AVERAGE(T5:T{lastRow})";
                ws.Cell(avgRow, 21).FormulaA1 = $"=AVERAGE(U5:U{lastRow})";
                ws.Cell(avgRow, 22).FormulaA1 = $"=AVERAGE(V5:V{lastRow})";
                ws.Cell(avgRow, 23).FormulaA1 = $"=AVERAGE(W5:W{lastRow})";
                ws.Cell(avgRow, 24).FormulaA1 = $"=AVERAGE(X5:X{lastRow})";

                var qcToAffordSecs = reportRows.Where(r => r.AvgQuickCheckToAffordability != null).Select(r => r.AvgQuickCheckToAffordability.Value.TotalSeconds).ToList();
                if (qcToAffordSecs.Any())
                {
                    ws.Cell(avgRow, 25).Value = FormatTimeSpan(TimeSpan.FromSeconds(qcToAffordSecs.Average()));
                }
                else
                {
                    ws.Cell(avgRow, 25).Value = " D   H   M";
                }

                var affordToApproveSecs = reportRows.Where(r => r.AvgAffordabilityToApproval != null).Select(r => r.AvgAffordabilityToApproval.Value.TotalSeconds).ToList();
                if (affordToApproveSecs.Any())
                {
                    ws.Cell(avgRow, 26).Value = FormatTimeSpan(TimeSpan.FromSeconds(affordToApproveSecs.Average()));
                }
                else
                {
                    ws.Cell(avgRow, 26).Value = " D   H   M";
                }

                var qcToApproveSecs = reportRows.Where(r => r.AvgQuickCheckToApproval != null).Select(r => r.AvgQuickCheckToApproval.Value.TotalSeconds).ToList();
                if (qcToApproveSecs.Any())
                {
                    ws.Cell(avgRow, 27).Value = FormatTimeSpan(TimeSpan.FromSeconds(qcToApproveSecs.Average()));
                }
                else
                {
                    ws.Cell(avgRow, 27).Value = " D   H   M";
                }

                // Style Averages Row
                ws.Row(avgRow).Height = 22;
                ws.Row(avgRow).Style.Font.Bold = true;
                ws.Cell(avgRow, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                ws.Cell(avgRow, 25).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                ws.Cell(avgRow, 26).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                ws.Cell(avgRow, 27).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                for (int col = 2; col <= 24; col++)
                {
                    ws.Cell(avgRow, col).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                }

                // Formats for Averages
                ws.Cell(avgRow, 2).Style.NumberFormat.Format = "#,##0";
                ws.Cell(avgRow, 3).Style.NumberFormat.Format = "#,##0";
                ws.Cell(avgRow, 4).Style.NumberFormat.Format = "0.0%";
                ws.Cell(avgRow, 5).Style.NumberFormat.Format = "0.0%";
                ws.Cell(avgRow, 6).Style.NumberFormat.Format = "#,##0";
                ws.Cell(avgRow, 7).Style.NumberFormat.Format = "0.0%";
                ws.Cell(avgRow, 8).Style.NumberFormat.Format = "#,##0";
                ws.Cell(avgRow, 9).Style.NumberFormat.Format = "0.0%";
                ws.Cell(avgRow, 10).Style.NumberFormat.Format = "0.0%";
                ws.Cell(avgRow, 11).Style.NumberFormat.Format = "#,##0";
                ws.Cell(avgRow, 12).Style.NumberFormat.Format = "0.0%";
                ws.Cell(avgRow, 13).Style.NumberFormat.Format = "0.0%";
                ws.Cell(avgRow, 14).Style.NumberFormat.Format = "0.0%";
                ws.Cell(avgRow, 15).Style.NumberFormat.Format = "0.0%";
                ws.Cell(avgRow, 16).Style.NumberFormat.Format = "0.0%";
                ws.Cell(avgRow, 17).Style.NumberFormat.Format = "0.0%";
                ws.Cell(avgRow, 18).Style.NumberFormat.Format = "R #,##0.00";
                ws.Cell(avgRow, 19).Style.NumberFormat.Format = "R #,##0.00";
                ws.Cell(avgRow, 20).Style.NumberFormat.Format = "#,##0";
                ws.Cell(avgRow, 21).Style.NumberFormat.Format = "0.0%";
                ws.Cell(avgRow, 22).Style.NumberFormat.Format = "0.0%";
                ws.Cell(avgRow, 23).Style.NumberFormat.Format = "#,##0";
                ws.Cell(avgRow, 24).Style.NumberFormat.Format = "0.0%";

                for (int col = 1; col <= 27; col++)
                {
                    var cell = ws.Cell(avgRow, col);
                    cell.Style.Border.TopBorder = XLBorderStyleValues.Thin;
                    cell.Style.Border.TopBorderColor = XLColor.FromHtml("#CBD5E1");
                    cell.Style.Border.BottomBorder = XLBorderStyleValues.Double;
                    cell.Style.Border.BottomBorderColor = XLColor.FromHtml("#94A3B8");
                    cell.Style.Border.LeftBorder = XLBorderStyleValues.Thin;
                    cell.Style.Border.LeftBorderColor = XLColor.FromHtml("#E2E8F0");
                    cell.Style.Border.RightBorder = XLBorderStyleValues.Thin;
                    cell.Style.Border.RightBorderColor = XLColor.FromHtml("#E2E8F0");
                }

                // 6Month Average Row
                if (reportRows.Count >= 1)
                {
                    int sixMonthRow = avgRow + 1;
                    ws.Cell(sixMonthRow, 1).Value = "6Month Avg";
                    
                    int sixMonthStartRow = Math.Max(5, lastRow - 5);
                    
                    ws.Cell(sixMonthRow, 2).FormulaA1 = $"=AVERAGE(B{sixMonthStartRow}:B{lastRow})";
                    ws.Cell(sixMonthRow, 3).FormulaA1 = $"=AVERAGE(C{sixMonthStartRow}:C{lastRow})";
                    ws.Cell(sixMonthRow, 4).FormulaA1 = $"=AVERAGE(D{sixMonthStartRow}:D{lastRow})";
                    ws.Cell(sixMonthRow, 5).FormulaA1 = $"=AVERAGE(E{sixMonthStartRow}:E{lastRow})";
                    ws.Cell(sixMonthRow, 6).FormulaA1 = $"=AVERAGE(F{sixMonthStartRow}:F{lastRow})";
                    ws.Cell(sixMonthRow, 7).FormulaA1 = $"=AVERAGE(G{sixMonthStartRow}:G{lastRow})";
                    ws.Cell(sixMonthRow, 8).FormulaA1 = $"=AVERAGE(H{sixMonthStartRow}:H{lastRow})";
                    ws.Cell(sixMonthRow, 9).FormulaA1 = $"=AVERAGE(I{sixMonthStartRow}:I{lastRow})";
                    ws.Cell(sixMonthRow, 10).FormulaA1 = $"=AVERAGE(J{sixMonthStartRow}:J{lastRow})";
                    ws.Cell(sixMonthRow, 11).FormulaA1 = $"=AVERAGE(K{sixMonthStartRow}:K{lastRow})";
                    ws.Cell(sixMonthRow, 12).FormulaA1 = $"=AVERAGE(L{sixMonthStartRow}:L{lastRow})";
                    ws.Cell(sixMonthRow, 13).FormulaA1 = $"=AVERAGE(M{sixMonthStartRow}:M{lastRow})";
                    ws.Cell(sixMonthRow, 14).FormulaA1 = $"=AVERAGE(N{sixMonthStartRow}:N{lastRow})";
                    ws.Cell(sixMonthRow, 15).FormulaA1 = $"=AVERAGE(O{sixMonthStartRow}:O{lastRow})";
                    ws.Cell(sixMonthRow, 16).FormulaA1 = $"=AVERAGE(P{sixMonthStartRow}:P{lastRow})";
                    ws.Cell(sixMonthRow, 17).FormulaA1 = $"=AVERAGE(Q{sixMonthStartRow}:Q{lastRow})";
                    ws.Cell(sixMonthRow, 18).FormulaA1 = $"=AVERAGE(R{sixMonthStartRow}:R{lastRow})";
                    ws.Cell(sixMonthRow, 19).FormulaA1 = $"=AVERAGE(S{sixMonthStartRow}:S{lastRow})";
                    ws.Cell(sixMonthRow, 20).FormulaA1 = $"=AVERAGE(T{sixMonthStartRow}:T{lastRow})";
                    ws.Cell(sixMonthRow, 21).FormulaA1 = $"=AVERAGE(U{sixMonthStartRow}:U{lastRow})";
                    ws.Cell(sixMonthRow, 22).FormulaA1 = $"=AVERAGE(V{sixMonthStartRow}:V{lastRow})";
                    ws.Cell(sixMonthRow, 23).FormulaA1 = $"=AVERAGE(W{sixMonthStartRow}:W{lastRow})";
                    ws.Cell(sixMonthRow, 24).FormulaA1 = $"=AVERAGE(X{sixMonthStartRow}:X{lastRow})";

                    var last6Rows = reportRows.Skip(Math.Max(0, reportRows.Count - 6)).ToList();
                    var qcToAffordSecs6 = last6Rows.Where(r => r.AvgQuickCheckToAffordability != null).Select(r => r.AvgQuickCheckToAffordability.Value.TotalSeconds).ToList();
                    if (qcToAffordSecs6.Any())
                    {
                        ws.Cell(sixMonthRow, 25).Value = FormatTimeSpan(TimeSpan.FromSeconds(qcToAffordSecs6.Average()));
                    }
                    else
                    {
                        ws.Cell(sixMonthRow, 25).Value = " D   H   M";
                    }

                    var affordToApproveSecs6 = last6Rows.Where(r => r.AvgAffordabilityToApproval != null).Select(r => r.AvgAffordabilityToApproval.Value.TotalSeconds).ToList();
                    if (affordToApproveSecs6.Any())
                    {
                        ws.Cell(sixMonthRow, 26).Value = FormatTimeSpan(TimeSpan.FromSeconds(affordToApproveSecs6.Average()));
                    }
                    else
                    {
                        ws.Cell(sixMonthRow, 26).Value = " D   H   M";
                    }

                    var qcToApproveSecs6 = last6Rows.Where(r => r.AvgQuickCheckToApproval != null).Select(r => r.AvgQuickCheckToApproval.Value.TotalSeconds).ToList();
                    if (qcToApproveSecs6.Any())
                    {
                        ws.Cell(sixMonthRow, 27).Value = FormatTimeSpan(TimeSpan.FromSeconds(qcToApproveSecs6.Average()));
                    }
                    else
                    {
                        ws.Cell(sixMonthRow, 27).Value = " D   H   M";
                    }

                    // Style 6Month Average Row
                    ws.Row(sixMonthRow).Height = 22;
                    ws.Row(sixMonthRow).Style.Font.Bold = true;
                    ws.Cell(sixMonthRow, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    ws.Cell(sixMonthRow, 25).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    ws.Cell(sixMonthRow, 26).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    ws.Cell(sixMonthRow, 27).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                    for (int col = 2; col <= 24; col++)
                    {
                        ws.Cell(sixMonthRow, col).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                    }

                    // Formats for 6Month Average
                    ws.Cell(sixMonthRow, 2).Style.NumberFormat.Format = "#,##0";
                    ws.Cell(sixMonthRow, 3).Style.NumberFormat.Format = "#,##0";
                    ws.Cell(sixMonthRow, 4).Style.NumberFormat.Format = "0.0%";
                    ws.Cell(sixMonthRow, 5).Style.NumberFormat.Format = "0.0%";
                    ws.Cell(sixMonthRow, 6).Style.NumberFormat.Format = "#,##0";
                    ws.Cell(sixMonthRow, 7).Style.NumberFormat.Format = "0.0%";
                    ws.Cell(sixMonthRow, 8).Style.NumberFormat.Format = "#,##0";
                    ws.Cell(sixMonthRow, 9).Style.NumberFormat.Format = "0.0%";
                    ws.Cell(sixMonthRow, 10).Style.NumberFormat.Format = "0.0%";
                    ws.Cell(sixMonthRow, 11).Style.NumberFormat.Format = "#,##0";
                    ws.Cell(sixMonthRow, 12).Style.NumberFormat.Format = "0.0%";
                    ws.Cell(sixMonthRow, 13).Style.NumberFormat.Format = "0.0%";
                    ws.Cell(sixMonthRow, 14).Style.NumberFormat.Format = "0.0%";
                    ws.Cell(sixMonthRow, 15).Style.NumberFormat.Format = "0.0%";
                    ws.Cell(sixMonthRow, 16).Style.NumberFormat.Format = "0.0%";
                    ws.Cell(sixMonthRow, 17).Style.NumberFormat.Format = "0.0%";
                    ws.Cell(sixMonthRow, 18).Style.NumberFormat.Format = "R #,##0.00";
                    ws.Cell(sixMonthRow, 19).Style.NumberFormat.Format = "R #,##0.00";
                    ws.Cell(sixMonthRow, 20).Style.NumberFormat.Format = "#,##0";
                    ws.Cell(sixMonthRow, 21).Style.NumberFormat.Format = "0.0%";
                    ws.Cell(sixMonthRow, 22).Style.NumberFormat.Format = "0.0%";
                    ws.Cell(sixMonthRow, 23).Style.NumberFormat.Format = "#,##0";
                    ws.Cell(sixMonthRow, 24).Style.NumberFormat.Format = "0.0%";

                    for (int col = 1; col <= 27; col++)
                    {
                        var cell = ws.Cell(sixMonthRow, col);
                        cell.Style.Border.TopBorder = XLBorderStyleValues.Thin;
                        cell.Style.Border.TopBorderColor = XLColor.FromHtml("#CBD5E1");
                        cell.Style.Border.BottomBorder = XLBorderStyleValues.Double;
                        cell.Style.Border.BottomBorderColor = XLColor.FromHtml("#94A3B8");
                        cell.Style.Border.LeftBorder = XLBorderStyleValues.Thin;
                        cell.Style.Border.LeftBorderColor = XLColor.FromHtml("#E2E8F0");
                        cell.Style.Border.RightBorder = XLBorderStyleValues.Thin;
                        cell.Style.Border.RightBorderColor = XLColor.FromHtml("#E2E8F0");
                    }
                }

                // Global Font styling (Segoe UI)
                for (int rowIdx = 1; rowIdx <= (lastRow + 2); rowIdx++)
                {
                    for (int colIdx = 1; colIdx <= 27; colIdx++)
                    {
                        ws.Cell(rowIdx, colIdx).Style.Font.FontName = "Segoe UI";
                    }
                }

                // Auto-fit Columns based on data rows, then enforce minimum width to allow wrapping
                for (int col = 1; col <= 27; col++)
                {
                    ws.Column(col).AdjustToContents(5, lastRow + 2);
                    double currentWidth = ws.Column(col).Width;
                    
                    double minWidth = 10;
                    if (col == 1) minWidth = 12; // Month label
                    else if (col == 13) minWidth = 16; // Pre-Offer to Approved Accum %
                    else if (col == 18 || col == 19) minWidth = 18; // Currency values
                    else if (col == 25 || col == 26) minWidth = 18; // Duration strings
                    
                    if (currentWidth < minWidth)
                    {
                        ws.Column(col).Width = minWidth;
                    }
                    else
                    {
                        ws.Column(col).Width = currentWidth + 2;
                    }
                }

                workbook.RecalculateAllFormulas();

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    return stream.ToArray();
                }
            }
        }


}