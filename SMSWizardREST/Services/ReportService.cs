using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Principal;
using System.Threading.Tasks;
using System.Data;
using ClosedXML.Excel;
using Dapper;
using DataBase;
using DevExpress.XtraPrinting;
using DevExpress.XtraReports.UI;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using SharedModels.DTO;
using SMSWizardREST.DTO;
using SMSWizardREST.Interfaces;

namespace SMSWizardREST.Services;

public class ReportService : IReportInterface
{
	private class ConcludedDealsReportRow
	{
		public decimal ApplicationID { get; set; }

		public DateTime DateApplyed { get; set; }

		public DateTime? ApprovedDatetime { get; set; }

		public string Appr_Decl { get; set; }

		public double? Authno { get; set; }

		public decimal? FinalLoanAmount { get; set; }

		public decimal? AgreedLoanAmount { get; set; }

		public decimal? FinalInstallment { get; set; }

		public decimal? AgreedInstallment { get; set; }

		public int? FinalTerm { get; set; }

		public string AgreedTerm { get; set; }

		public string RepCode { get; set; }

		public string RepName { get; set; }

		public string DealerType { get; set; }

		public decimal? IntrestRate { get; set; }

		public string DealerCode { get; set; }
	}

	public class RepCommentsPerMonthReportDto
	{
		public string UserID { get; set; } = string.Empty;

		public string PName { get; set; } = string.Empty;

		public string ContactName { get; set; } = string.Empty;

		public string Role { get; set; } = string.Empty;

		public string Email { get; set; } = string.Empty;

		public string CellNo { get; set; } = string.Empty;

		public string DealerCode { get; set; } = string.Empty;

		public string ParentName { get; set; } = string.Empty;

		public string RepName { get; set; } = string.Empty;

		public string DealerName { get; set; } = string.Empty;

		public string? MonthEndComment { get; set; }
	}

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

	private class SalesByConsultantRawRow
	{
		public string RepCode { get; set; }
		public string RepName { get; set; }
		public string StoreCode { get; set; }
		public string StoreName { get; set; }
		public string ConsultantCode { get; set; }
		public string ConsultantName { get; set; }
		public string MonthEnd { get; set; }
		public int DealsCount { get; set; }
		public decimal DealsSum { get; set; }
	}

	private class RepSummaryRow
	{
		public string RepCode { get; set; }
		public string RepName { get; set; }
		public int TotalCount { get; set; }
		public decimal TotalSum { get; set; }
		public int Over30kCount { get; set; }
	}

	private class DealerApplicationsRawRow
	{
		public string RepCode { get; set; }
		public string RepName { get; set; }
		public string StoreCode { get; set; }
		public string StoreName { get; set; }
		public string MonthEnd { get; set; }
		public int SubmittedCount { get; set; }
		public int ApprovedCount { get; set; }
	}

	private class RepDealerSummary
	{
		public string RepCode { get; set; }
		public string RepName { get; set; }
		public int TotalSubmitted { get; set; }
		public int TotalApproved { get; set; }
		public int DealersWith9PlusDeals { get; set; }
	}

	public async Task<byte[]> GenerateSalesByConsultantReportAsync(string monthEnd, string userId, string userRole)
	{
		int targetMonth = 0;
		int targetYear = 0;

		if (string.IsNullOrEmpty(monthEnd) || 
			monthEnd.Equals("Current", StringComparison.OrdinalIgnoreCase) || 
			monthEnd.Equals("null", StringComparison.OrdinalIgnoreCase))
		{
			clsDatabase dbHelper = new clsDatabase();
			DateTime? maxClosedDate = null;
			try
			{
				using (var connection = new SqlConnection(dbHelper.ConnectionString()))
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
				targetMonth = maxClosedDate.Value.Month;
				targetYear = maxClosedDate.Value.Year;
			}
			else
			{
				var today = DateTime.Today;
				targetMonth = today.Month;
				targetYear = today.Year;
			}
			monthEnd = $"{targetMonth:D2}-{targetYear}";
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

		DateTime targetDate = new DateTime(targetYear, targetMonth, 1);
		string month3 = targetDate.ToString("MM-yyyy");
		string month2 = targetDate.AddMonths(-1).ToString("MM-yyyy");
		string month1 = targetDate.AddMonths(-2).ToString("MM-yyyy");

		string m3Header = targetDate.ToString("yy-MMM");
		string m2Header = targetDate.AddMonths(-1).ToString("yy-MMM");
		string m1Header = targetDate.AddMonths(-2).ToString("yy-MMM");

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
		COALESCE(dealerUser.PName, startingUser.PName, 'No Store') AS StoreName,
		COALESCE(NULLIF(dealerUser.ActiveCode, ''), NULLIF(startingUser.ActiveCode, '')) AS StoreCode,
		COALESCE(NULLIF(startingUser.Contact, ''), startingUser.PName) AS ConsultantName,
		startingUser.ActiveCode AS ConsultantCode,
		repInfo.PName AS RepName,
		repInfo.RepCode AS RepCode,
		ad.FinalLoanAmount
	FROM ApplicationData ad
	LEFT JOIN NormalizedPWords startingUser ON CAST(ad.Dealer_code AS VARCHAR(50)) = startingUser.ActiveCode
	LEFT JOIN HierarchyMap hm ON startingUser.ID = hm.StartUserID
	LEFT JOIN NormalizedPWords dealerUser ON hm.DealerUserID = dealerUser.ID
	LEFT JOIN NormalizedPWords repInfo ON hm.RepUserID = repInfo.ID
	WHERE ad.Firstname1 <> 'Test'
	  AND ad.Appr_Decl IN ('Approved', 'A')
	  AND ad.MonthEnd IN (@Month1, @Month2, @Month3)
	  AND (
		  @UserRole = 'Admin'
		  OR repInfo.ID = @UserID
	  )
)
SELECT 
	RepCode, RepName,
	StoreCode, StoreName,
	ConsultantCode, ConsultantName,
	MonthEnd,
	COUNT(*) as DealsCount,
	SUM(COALESCE(FinalLoanAmount, 0)) as DealsSum
FROM BaseData
GROUP BY StoreCode, StoreName, ConsultantCode, ConsultantName, RepCode, RepName, MonthEnd";

		clsDatabase db = new clsDatabase();
		var rawData = new List<SalesByConsultantRawRow>();

		using (var connection = new SqlConnection(db.ConnectionString()))
		{
			await connection.OpenAsync();
			var parameters = new DynamicParameters();
			parameters.Add("@Month1", month1);
			parameters.Add("@Month2", month2);
			parameters.Add("@Month3", month3);
			parameters.Add("@UserID", userId);
			parameters.Add("@UserRole", userRole);

			var data = await connection.QueryAsync<SalesByConsultantRawRow>(sqlQuery, parameters);
			rawData = data.ToList();
		}

		foreach (var row in rawData)
		{
			if (string.IsNullOrEmpty(row.RepCode))
			{
				row.RepCode = "SUSPENSE";
				row.RepName = "Suspense";
			}
			if (string.IsNullOrEmpty(row.StoreCode))
			{
				row.StoreCode = "Unknown";
				row.StoreName = "Unknown Store";
			}
			if (string.IsNullOrEmpty(row.ConsultantCode))
			{
				row.ConsultantCode = row.StoreCode;
				row.ConsultantName = row.StoreName;
			}
		}

		var repGroups = rawData
			.GroupBy(r => new { RepCode = r.RepCode.Trim().ToUpper(), RepName = r.RepName.Trim() })
			.OrderBy(g => g.Key.RepCode)
			.ToList();

		using (var workbook = new XLWorkbook())
		{
			var summaryList = new List<RepSummaryRow>();

			if (!repGroups.Any())
			{
				var ws = workbook.Worksheets.Add("No Activity");
				ws.Cell(1, 1).Value = "No sales activity recorded for the period.";
				ws.Cell(1, 1).Style.Font.Italic = true;
			}

			foreach (var repGroup in repGroups)
			{
				string repCode = repGroup.Key.RepCode;
				string repName = repGroup.Key.RepName;

				string sheetName = repCode.Replace("\\", "").Replace("/", "").Replace("?", "").Replace("*", "").Replace("[", "").Replace("]", "");
				if (sheetName.Length > 31) sheetName = sheetName.Substring(0, 31);
				if (string.IsNullOrEmpty(sheetName)) sheetName = "REP";

				int suffix = 1;
				string finalSheetName = sheetName;
				while (workbook.Worksheets.Any(w => w.Name.Equals(finalSheetName, StringComparison.OrdinalIgnoreCase)))
				{
					suffix++;
					string suffixStr = $"_{suffix}";
					if (sheetName.Length + suffixStr.Length > 31)
						finalSheetName = sheetName.Substring(0, 31 - suffixStr.Length) + suffixStr;
					else
						finalSheetName = sheetName + suffixStr;
				}

				var ws = workbook.Worksheets.Add(finalSheetName);
				ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;
				ws.PageSetup.PaperSize = XLPaperSize.A4Paper;
				ws.PageSetup.FitToPages(1, 0);

				ws.Column(1).Width = 12;
				ws.Column(2).Width = 30;
				ws.Column(3).Width = 15;
				ws.Column(4).Width = 12;
				ws.Column(5).Width = 12;
				ws.Column(6).Width = 12;
				ws.Column(7).Width = 14;
				ws.Column(8).Width = 14;

				ws.Cell(1, 1).Value = "SALES BY CONSULTANT (Over 3 Mths)";
				ws.Cell(1, 1).Style.Font.Bold = true;
				ws.Cell(1, 1).Style.Font.FontSize = 14;

				ws.Cell(3, 1).Value = "SALES PERSON";
				ws.Cell(3, 2).Value = repName.ToUpper();
				ws.Cell(4, 1).Value = "AREA CODE:";
				ws.Cell(4, 2).Value = repCode;
				ws.Cell(5, 1).Value = $"MONTH: {targetDate.ToString("MMMM yyyy")}";

				ws.Cell(7, 1).Value = "CODE";
				ws.Cell(7, 2).Value = "CONSULTANTS";
				ws.Cell(7, 3).Value = "";
				ws.Cell(7, 4).Value = m1Header;
				ws.Cell(7, 5).Value = m2Header;
				ws.Cell(7, 6).Value = m3Header;
				ws.Cell(7, 7).Value = "Total 3M";
				ws.Cell(7, 8).Value = "Average 3M";

				for (int col = 1; col <= 8; col++)
				{
					var cell = ws.Cell(7, col);
					cell.Style.Font.Bold = true;
					cell.Style.Alignment.Horizontal = (col == 2) ? XLAlignmentHorizontalValues.Left : XLAlignmentHorizontalValues.Center;
					cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
					cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
					cell.Style.Border.OutsideBorderColor = XLColor.FromHtml("#94A3B8");
				}
				ws.Row(7).Height = 22;

				int currentRaw = 9;
				int highPerformersCount = 0;
				int repTotalCount = 0;
				decimal repTotalSum = 0;

				var consList = repGroup
					.GroupBy(r => new {
						StoreCode = r.StoreCode.Trim(),
						StoreName = r.StoreName.Trim(),
						ConsultantCode = r.ConsultantCode.Trim(),
						ConsultantName = r.ConsultantName.Trim()
					})
					.OrderBy(cg => cg.Key.StoreName)
					.ThenBy(cg => cg.Key.ConsultantName)
					.ToList();

				foreach (var cg in consList)
				{
					decimal m1Sum = 0, m2Sum = 0, m3Sum = 0;
					int m1Count = 0, m2Count = 0, m3Count = 0;

					foreach (var row in cg)
					{
						if (row.MonthEnd == month1)
						{
							m1Sum = row.DealsSum;
							m1Count = row.DealsCount;
						}
						else if (row.MonthEnd == month2)
						{
							m2Sum = row.DealsSum;
							m2Count = row.DealsCount;
						}
						else if (row.MonthEnd == month3)
						{
							m3Sum = row.DealsSum;
							m3Count = row.DealsCount;
						}
					}

					decimal totalSum = m1Sum + m2Sum + m3Sum;
					decimal averageSum = totalSum / 3.0m;
					bool isOver30k = averageSum > 30000m;
					if (isOver30k)
					{
						highPerformersCount++;
					}

					int totalCount = m1Count + m2Count + m3Count;
					repTotalCount += totalCount;
					repTotalSum += totalSum;

					ws.Cell(currentRaw, 1).Value = cg.Key.StoreCode;
					ws.Cell(currentRaw, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
					ws.Cell(currentRaw, 2).Value = cg.Key.StoreName.ToUpper();
					ws.Cell(currentRaw, 3).Value = "Principle Sum";

					ws.Cell(currentRaw, 4).Value = m1Sum;
					ws.Cell(currentRaw, 5).Value = m2Sum;
					ws.Cell(currentRaw, 6).Value = m3Sum;

					ws.Cell(currentRaw, 7).FormulaA1 = $"=SUM(D{currentRaw}:F{currentRaw})";
					ws.Cell(currentRaw, 8).FormulaA1 = $"=ROUND(G{currentRaw}/3,0)";

					int nextRaw = currentRaw + 1;
					ws.Cell(nextRaw, 1).Value = cg.Key.ConsultantCode;
					ws.Cell(nextRaw, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
					ws.Cell(nextRaw, 2).Value = cg.Key.ConsultantName;
					ws.Cell(nextRaw, 3).Value = "Count";

					ws.Cell(nextRaw, 4).Value = m1Count;
					ws.Cell(nextRaw, 5).Value = m2Count;
					ws.Cell(nextRaw, 6).Value = m3Count;

					ws.Cell(nextRaw, 7).FormulaA1 = $"=SUM(D{nextRaw}:F{nextRaw})";
					ws.Cell(nextRaw, 8).FormulaA1 = $"=ROUND(G{nextRaw}/3,0)";

					for (int col = 4; col <= 8; col++)
					{
						ws.Cell(currentRaw, col).Style.NumberFormat.Format = "#,##0;-#,##0;\"-\"";
						ws.Cell(nextRaw, col).Style.NumberFormat.Format = "#,##0;-#,##0;\"-\"";
					}

					if (isOver30k)
					{
						var avgCell = ws.Cell(currentRaw, 8);
						avgCell.Style.Fill.BackgroundColor = XLColor.FromHtml("#FFC7CE");
						avgCell.Style.Font.FontColor = XLColor.FromHtml("#9C0006");
					}

					for (int r = currentRaw; r <= nextRaw; r++)
					{
						for (int col = 1; col <= 8; col++)
						{
							var cell = ws.Cell(r, col);
							cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
							cell.Style.Border.OutsideBorderColor = XLColor.FromHtml("#94A3B8");
						}
					}

					currentRaw += 3;
				}

				int totalRowIdx1 = currentRaw;
				int totalRowIdx2 = currentRaw + 1;

				ws.Cell(totalRowIdx1, 1).Value = repCode;
				ws.Cell(totalRowIdx1, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
				ws.Cell(totalRowIdx1, 1).Style.Font.Bold = true;
				ws.Cell(totalRowIdx1, 3).Value = "FINAL PSUM:";
				ws.Cell(totalRowIdx1, 3).Style.Font.Bold = true;

				if (consList.Any())
				{
					ws.Cell(totalRowIdx1, 4).FormulaA1 = $"=SUMIF($C$8:$C${totalRowIdx1-1}, \"Principle Sum\", D$8:D${totalRowIdx1-1})";
					ws.Cell(totalRowIdx1, 5).FormulaA1 = $"=SUMIF($C$8:$C${totalRowIdx1-1}, \"Principle Sum\", E$8:E${totalRowIdx1-1})";
					ws.Cell(totalRowIdx1, 6).FormulaA1 = $"=SUMIF($C$8:$C${totalRowIdx1-1}, \"Principle Sum\", F$8:F${totalRowIdx1-1})";
				}
				else
				{
					ws.Cell(totalRowIdx1, 4).Value = 0;
					ws.Cell(totalRowIdx1, 5).Value = 0;
					ws.Cell(totalRowIdx1, 6).Value = 0;
				}
				ws.Cell(totalRowIdx1, 7).FormulaA1 = $"=SUM(D{totalRowIdx1}:F{totalRowIdx1})";
				ws.Cell(totalRowIdx1, 8).FormulaA1 = $"=ROUND(G{totalRowIdx1}/3,0)";

				ws.Cell(totalRowIdx2, 1).Value = repCode;
				ws.Cell(totalRowIdx2, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
				ws.Cell(totalRowIdx2, 1).Style.Font.Bold = true;
				ws.Cell(totalRowIdx2, 3).Value = "FINAL COUNT:";
				ws.Cell(totalRowIdx2, 3).Style.Font.Bold = true;

				if (consList.Any())
				{
					ws.Cell(totalRowIdx2, 4).FormulaA1 = $"=SUMIF($C$8:$C${totalRowIdx1-1}, \"Count\", D$8:D${totalRowIdx1-1})";
					ws.Cell(totalRowIdx2, 5).FormulaA1 = $"=SUMIF($C$8:$C${totalRowIdx1-1}, \"Count\", E$8:E${totalRowIdx1-1})";
					ws.Cell(totalRowIdx2, 6).FormulaA1 = $"=SUMIF($C$8:$C${totalRowIdx1-1}, \"Count\", F$8:F${totalRowIdx1-1})";
				}
				else
				{
					ws.Cell(totalRowIdx2, 4).Value = 0;
					ws.Cell(totalRowIdx2, 5).Value = 0;
					ws.Cell(totalRowIdx2, 6).Value = 0;
				}
				ws.Cell(totalRowIdx2, 7).FormulaA1 = $"=SUM(D{totalRowIdx2}:F{totalRowIdx2})";
				ws.Cell(totalRowIdx2, 8).FormulaA1 = $"=ROUND(G{totalRowIdx2}/3,0)";

				for (int r = totalRowIdx1; r <= totalRowIdx2; r++)
				{
					for (int col = 1; col <= 8; col++)
					{
						var cell = ws.Cell(r, col);
						cell.Style.Font.Bold = true;
						if (col >= 4)
						{
							cell.Style.NumberFormat.Format = "#,##0;-#,##0;\"-\"";
						}
					}
				}

				decimal repAverageSum = repTotalSum / 3.0m;
				if (repAverageSum > 30000m)
				{
					var avgCell = ws.Cell(totalRowIdx1, 8);
					avgCell.Style.Fill.BackgroundColor = XLColor.FromHtml("#FFC7CE");
					avgCell.Style.Font.FontColor = XLColor.FromHtml("#9C0006");
				}

				for (int col = 1; col <= 8; col++)
				{
					ws.Cell(totalRowIdx1, col).Style.Border.TopBorder = XLBorderStyleValues.Thin;
					ws.Cell(totalRowIdx1, col).Style.Border.TopBorderColor = XLColor.Black;
					ws.Cell(totalRowIdx2, col).Style.Border.BottomBorder = XLBorderStyleValues.Double;
					ws.Cell(totalRowIdx2, col).Style.Border.BottomBorderColor = XLColor.Black;
				}

				summaryList.Add(new RepSummaryRow
				{
					RepCode = repCode,
					RepName = repName,
					TotalCount = repTotalCount,
					TotalSum = repTotalSum,
					Over30kCount = highPerformersCount
				});
			}

			if (repGroups.Any())
			{
				var summaryWs = workbook.Worksheets.Add("SALES STATS BY AREA CODE", 1);
				summaryWs.PageSetup.PageOrientation = XLPageOrientation.Portrait;
				summaryWs.PageSetup.PaperSize = XLPaperSize.A4Paper;

				summaryWs.Column(1).Width = 15;
				summaryWs.Column(2).Width = 30;
				summaryWs.Column(3).Width = 22;
				summaryWs.Column(4).Width = 22;
				summaryWs.Column(5).Width = 22;

				summaryWs.Cell(1, 1).Value = "SALES STATS BY AREA CODE";
				summaryWs.Cell(1, 1).Style.Font.Bold = true;
				summaryWs.Cell(1, 1).Style.Font.FontSize = 14;

				summaryWs.Cell(3, 1).Value = $"MONTH END PERIOD: {targetDate.AddMonths(-2).ToString("MMM yyyy")} - {targetDate.ToString("MMM yyyy")}";
				summaryWs.Cell(3, 1).Style.Font.Italic = true;

				summaryWs.Cell(5, 1).Value = "AREA CODE";
				summaryWs.Cell(5, 2).Value = "REPRESENTATIVE";
				summaryWs.Cell(5, 3).Value = "TOTAL APPROVED COUNT";
				summaryWs.Cell(5, 4).Value = "TOTAL PRINCIPLE SUM";
				summaryWs.Cell(5, 5).Value = "CONSULTANTS > 30K";

				for (int col = 1; col <= 5; col++)
				{
					var cell = summaryWs.Cell(5, col);
					cell.Style.Font.Bold = true;
					cell.Style.Alignment.Horizontal = (col == 2) ? XLAlignmentHorizontalValues.Left : XLAlignmentHorizontalValues.Center;
					cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
					cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
					cell.Style.Border.OutsideBorderColor = XLColor.FromHtml("#94A3B8");
					cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#F1F5F9");
				}
				summaryWs.Row(5).Height = 25;

				int summaryRow = 6;
				foreach (var s in summaryList.OrderBy(x => x.RepCode))
				{
					summaryWs.Cell(summaryRow, 1).Value = s.RepCode;
					summaryWs.Cell(summaryRow, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
					summaryWs.Cell(summaryRow, 2).Value = s.RepName.ToUpper();
					summaryWs.Cell(summaryRow, 3).Value = s.TotalCount;
					summaryWs.Cell(summaryRow, 4).Value = s.TotalSum;
					summaryWs.Cell(summaryRow, 5).Value = s.Over30kCount;

					summaryWs.Cell(summaryRow, 3).Style.NumberFormat.Format = "#,##0";
					summaryWs.Cell(summaryRow, 4).Style.NumberFormat.Format = "#,##0";
					summaryWs.Cell(summaryRow, 5).Style.NumberFormat.Format = "#,##0";

					for (int col = 1; col <= 5; col++)
					{
						var cell = summaryWs.Cell(summaryRow, col);
						cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
						cell.Style.Border.OutsideBorderColor = XLColor.FromHtml("#CBD5E1");
					}
					summaryWs.Row(summaryRow).Height = 20;
					summaryRow++;
				}

				int summaryTotalRow = summaryRow;
				summaryWs.Cell(summaryTotalRow, 1).Value = "TOTAL";
				summaryWs.Cell(summaryTotalRow, 1).Style.Font.Bold = true;
				summaryWs.Cell(summaryTotalRow, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
				summaryWs.Cell(summaryTotalRow, 2).Value = "";

				summaryWs.Cell(summaryTotalRow, 3).FormulaA1 = $"=SUM(C6:C{summaryTotalRow-1})";
				summaryWs.Cell(summaryTotalRow, 4).FormulaA1 = $"=SUM(D6:D{summaryTotalRow-1})";
				summaryWs.Cell(summaryTotalRow, 5).FormulaA1 = $"=SUM(E6:E{summaryTotalRow-1})";

				summaryWs.Cell(summaryTotalRow, 3).Style.Font.Bold = true;
				summaryWs.Cell(summaryTotalRow, 4).Style.Font.Bold = true;
				summaryWs.Cell(summaryTotalRow, 5).Style.Font.Bold = true;

				summaryWs.Cell(summaryTotalRow, 3).Style.NumberFormat.Format = "#,##0";
				summaryWs.Cell(summaryTotalRow, 4).Style.NumberFormat.Format = "#,##0";
				summaryWs.Cell(summaryTotalRow, 5).Style.NumberFormat.Format = "#,##0";

				for (int col = 1; col <= 5; col++)
				{
					summaryWs.Cell(summaryTotalRow, col).Style.Border.TopBorder = XLBorderStyleValues.Thin;
					summaryWs.Cell(summaryTotalRow, col).Style.Border.BottomBorder = XLBorderStyleValues.Double;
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

	public class ActionRow
	{
		public string ActionUser { get; set; }
		public string Step { get; set; }
		public int ActionCount { get; set; }
	}

	public class OutstandingRow
	{
		public string OutstandingStep { get; set; }
		public int OutstandingCount { get; set; }
	}

	public async Task<byte[]> GenerateVettingDeptActionReportAsync(string startDateStr, string endDateStr)
	{
		DateTime startDate;
		DateTime endDate;

		if (!DateTime.TryParse(startDateStr, out startDate))
		{
			startDate = DateTime.Today.AddDays(-30);
		}
		if (!DateTime.TryParse(endDateStr, out endDate))
		{
			endDate = DateTime.Today;
		}
		endDate = endDate.Date.AddDays(1).AddTicks(-1);

		string sqlActions = @"
WITH UserNames AS (
    SELECT ID, LOWER(LTRIM(RTRIM(PName))) AS PName
    FROM PWords
),
QuickCheckActions AS (
    SELECT DISTINCT
        ad.ApplicationID,
        ISNULL(un.PName, LOWER(ad.CreatedByUserID)) AS ActionUser,
        'Quick Check' AS Step,
        ad.DateApplyed AS ActionDate
    FROM ApplicationData ad
    LEFT JOIN UserNames un ON ad.CreatedByUserID = un.ID
    WHERE ad.DateApplyed >= @StartDate AND ad.DateApplyed <= @EndDate
),
AcceptOfferActions AS (
    SELECT DISTINCT
        se.ApplicationID,
        ISNULL(un.PName, LOWER(se.[User])) AS ActionUser,
        'Accept Offer' AS Step,
        se.EventDateTime AS ActionDate
    FROM SystemEvents se
    LEFT JOIN UserNames un ON se.[User] = un.ID
    WHERE se.EventCode = 'APP_OFFER_ACCEPTED'
      AND se.EventDateTime >= @StartDate AND se.EventDateTime <= @EndDate
),
UploadDocsActions AS (
    SELECT DISTINCT
        se.ApplicationID,
        ISNULL(un.PName, LOWER(se.[User])) AS ActionUser,
        'Upload Documents' AS Step,
        se.EventDateTime AS ActionDate
    FROM SystemEvents se
    LEFT JOIN UserNames un ON se.[User] = un.ID
    WHERE se.EventCode = 'APP_DETAILS_CAPTURED'
      AND se.EventDateTime >= @StartDate AND se.EventDateTime <= @EndDate
),
AdditionalInfoActions AS (
    SELECT DISTINCT
        se.ApplicationID,
        CASE 
            WHEN se.[User] = 'Customer' OR se.[User] IS NULL THEN ISNULL(un_creator.PName, LOWER(ad.CreatedByUserID))
            ELSE ISNULL(un.PName, LOWER(se.[User]))
        END AS ActionUser,
        'Additional Info' AS Step,
        se.EventDateTime AS ActionDate
    FROM SystemEvents se
    INNER JOIN ApplicationData ad ON se.ApplicationID = ad.ApplicationID
    LEFT JOIN UserNames un ON se.[User] = un.ID
    LEFT JOIN UserNames un_creator ON ad.CreatedByUserID = un_creator.ID
    WHERE se.EventCode = 'APP_SIGNED'
      AND se.EventDateTime >= @StartDate AND se.EventDateTime <= @EndDate
),
AffordabilityActions AS (
    SELECT DISTINCT
        ar.ApplicationId AS ApplicationID,
        ISNULL(un.PName, LOWER(ar.VettedByUserId)) AS ActionUser,
        'Affordability' AS Step,
        ar.VettingDateTime AS ActionDate
    FROM AffordabilityReport ar
    LEFT JOIN UserNames un ON ar.VettedByUserId = un.ID
    WHERE ar.Active = 1
      AND ar.VettingDateTime >= @StartDate AND ar.VettingDateTime <= @EndDate
),
FinalOfferActions AS (
    SELECT DISTINCT
        se.ApplicationID,
        ISNULL(un.PName, LOWER(se.[User])) AS ActionUser,
        'Final Offer' AS Step,
        se.EventDateTime AS ActionDate
    FROM SystemEvents se
    LEFT JOIN UserNames un ON se.[User] = un.ID
    WHERE se.EventCode = 'APP_FINAL_OFFER_ACCEPTED'
      AND se.EventDateTime >= @StartDate AND se.EventDateTime <= @EndDate
),
EmploymentConfActions AS (
    SELECT DISTINCT
        ad.ApplicationID,
        ISNULL(un.PName, LOWER(ad.EmplymentConfirmationUserID)) AS ActionUser,
        'Employment Conf' AS Step,
        ad.EmplymentconfirmedDateTime AS ActionDate
    FROM ApplicationData ad
    LEFT JOIN UserNames un ON ad.EmplymentConfirmationUserID = un.ID
    WHERE ad.EmploymentConfirmed = 1
      AND ad.EmplymentconfirmedDateTime >= @StartDate AND ad.EmplymentconfirmedDateTime <= @EndDate
),
ClientConfActions AS (
    SELECT DISTINCT
        ad.ApplicationID,
        ISNULL(un.PName, LOWER(ad.ClientconfirmedUserID)) AS ActionUser,
        'Client Conf' AS Step,
        ad.ClientconfirmedDateTime AS ActionDate
    FROM ApplicationData ad
    LEFT JOIN UserNames un ON ad.ClientconfirmedUserID = un.ID
    WHERE ad.ClientConfirmed = 1
      AND ad.ClientconfirmedDateTime >= @StartDate AND ad.ClientconfirmedDateTime <= @EndDate
),
DebiCheckActions AS (
    SELECT DISTINCT
        am.ApplicationID,
        ISNULL(un.PName, LOWER(am.CreatedUserID)) AS ActionUser,
        'DebiCheck' AS Step,
        am.DateCreated AS ActionDate
    FROM Amplifin_Mandates am
    LEFT JOIN UserNames un ON am.CreatedUserID = un.ID
    WHERE am.AuthenticationStatus = 'Authenticated'
      AND am.DateCreated >= @StartDate AND am.DateCreated <= @EndDate
),
ApprovalsSorted AS (
    SELECT 
        aa.ApplicationID,
        ISNULL(un.PName, LOWER(aa.UserID)) AS ActionUser,
        aa.DateApproved AS ActionDate,
        ROW_NUMBER() OVER (PARTITION BY aa.ApplicationID ORDER BY aa.ApprovalID ASC) AS ApprovalIndex
    FROM ApplicationApprovals aa
    LEFT JOIN UserNames un ON aa.UserID = un.ID
    WHERE aa.DateApproved >= @StartDate AND aa.DateApproved <= @EndDate
),
AuthrzActions AS (
    SELECT 
        ApplicationID,
        ActionUser,
        CASE 
            WHEN ApprovalIndex = 1 THEN 'Authrz 1'
            WHEN ApprovalIndex = 2 THEN 'Authrz 2'
            ELSE 'Authrz 3'
        END AS Step,
        ActionDate
    FROM ApprovalsSorted
),
OpenAccountActions AS (
    SELECT DISTINCT
        ad.ApplicationID,
        ISNULL(un_event.PName, ISNULL(un_creator.PName, LOWER(ad.CreatedByUserID))) AS ActionUser,
        'Open Account' AS Step,
        ad.ApprovedDatetime AS ActionDate
    FROM ApplicationData ad
    LEFT JOIN UserNames un_creator ON ad.CreatedByUserID = un_creator.ID
    OUTER APPLY (
        SELECT TOP 1 se.[User]
        FROM SystemEvents se
        WHERE se.ApplicationID = ad.ApplicationID
          AND se.EventCode = 'APP_STATUS_CHANGED'
          AND (se.Event LIKE '%Status Changed: A%' OR se.Event LIKE '%Status Changed: Approved%')
          AND ABS(DATEDIFF(minute, se.EventDateTime, ad.ApprovedDatetime)) <= 15
        ORDER BY se.ID DESC
    ) se_status
    LEFT JOIN UserNames un_event ON se_status.[User] = un_event.ID
    WHERE ad.Appr_Decl = 'A'
      AND ad.ApprovedDatetime >= @StartDate AND ad.ApprovedDatetime <= @EndDate
),
AllActions AS (
    SELECT * FROM QuickCheckActions
    UNION ALL
    SELECT * FROM AcceptOfferActions
    UNION ALL
    SELECT * FROM UploadDocsActions
    UNION ALL
    SELECT * FROM AdditionalInfoActions
    UNION ALL
    SELECT * FROM AffordabilityActions
    UNION ALL
    SELECT * FROM FinalOfferActions
    UNION ALL
    SELECT * FROM EmploymentConfActions
    UNION ALL
    SELECT * FROM ClientConfActions
    UNION ALL
    SELECT * FROM DebiCheckActions
    UNION ALL
    SELECT * FROM AuthrzActions
    UNION ALL
    SELECT * FROM OpenAccountActions
),
DeduplicatedActions AS (
    SELECT 
        ApplicationID,
        ActionUser,
        Step,
        ActionDate,
        ROW_NUMBER() OVER (PARTITION BY ApplicationID, Step ORDER BY ActionDate DESC) as rn
    FROM AllActions
)
SELECT 
    ActionUser,
    Step,
    COUNT(*) AS ActionCount
FROM DeduplicatedActions
WHERE rn = 1 AND ActionUser IS NOT NULL AND ActionUser <> ''
GROUP BY ActionUser, Step;";

		string sqlOutstanding = @"
WITH DocCounts AS (
    SELECT 
        af.ApplicationID,
        SUM(CASE WHEN af.DocumentType = 'Bank Statements' THEN 1 ELSE 0 END) as BankCount,
        SUM(CASE WHEN af.DocumentType = 'ID Document' THEN 1 ELSE 0 END) as IdCount,
        SUM(CASE WHEN af.DocumentType = 'Pay Slips / Letter from employer' THEN 1 ELSE 0 END) as PayslipCount,
        SUM(CASE WHEN af.DocumentType = 'Business Bank Statements' THEN 1 ELSE 0 END) as BusBankCount,
        SUM(CASE WHEN af.DocumentType = 'Company Registration Document' THEN 1 ELSE 0 END) as CoRegCount,
        SUM(CASE WHEN af.DocumentType = 'Letter of Drawings from Accounting Officer' THEN 1 ELSE 0 END) as LodCount,
        SUM(CASE WHEN af.DocumentType = 'SASSA Letter' THEN 1 ELSE 0 END) as SassaCount,
        SUM(CASE WHEN af.DocumentType = 'Other' THEN 1 ELSE 0 END) as OtherCount
    FROM ApplicationFiles af
    WHERE af.IsDeleted = 0 AND (af.Error = 0 OR af.Error IS NULL)
    GROUP BY af.ApplicationID
),
AppSteps AS (
    SELECT 
        ad.ApplicationID,
        CASE WHEN ad.AgreedInstallment IS NOT NULL OR ad.AgreedDateTime IS NOT NULL THEN 1 ELSE 0 END as AcceptOfferComplete,
        CASE 
            WHEN ad.Permanent_contract IN ('Contract', 'Permanent') 
                 AND ISNULL(dc.BankCount, 0) >= 1 AND ISNULL(dc.IdCount, 0) >= 1 AND ISNULL(dc.PayslipCount, 0) >= 1 THEN 1
            WHEN ad.Permanent_contract = 'Self-employed' 
                 AND ISNULL(dc.BankCount, 0) >= 1 AND ISNULL(dc.IdCount, 0) >= 1 AND ISNULL(dc.BusBankCount, 0) >= 1 AND ISNULL(dc.CoRegCount, 0) >= 1 AND ISNULL(dc.LodCount, 0) >= 1 THEN 1
            WHEN ad.Permanent_contract = 'SASSA' 
                 AND ISNULL(dc.BankCount, 0) >= 1 AND ISNULL(dc.IdCount, 0) >= 1 THEN 1
            WHEN ISNULL(dc.BankCount, 0) >= 1 AND ISNULL(dc.IdCount, 0) >= 1 THEN 1
            ELSE 0
        END as UploadDocsComplete,
        CASE WHEN ad.CustomerSig IS NOT NULL THEN 1 ELSE 0 END as AddInfoComplete,
        CASE WHEN EXISTS (SELECT 1 FROM AffordabilityReport ar WHERE ar.ApplicationId = ad.ApplicationID AND ar.Active = 1 AND ar.VettingDateTime IS NOT NULL) THEN 1 ELSE 0 END as AffordabilityComplete,
        CASE WHEN ad.FinalLoanAmount IS NOT NULL THEN 1 ELSE 0 END as FinalOfferComplete,
        CASE WHEN ad.EmploymentConfirmed = 1 THEN 1 ELSE 0 END as EmploymentConfComplete,
        CASE WHEN ad.ClientConfirmed = 1 THEN 1 ELSE 0 END as ClientConfComplete,
        CASE WHEN EXISTS (SELECT 1 FROM Amplifin_Mandates am WHERE am.ApplicationID = ad.ApplicationID AND am.AuthenticationStatus = 'Authenticated') THEN 1 ELSE 0 END as DebiCheckComplete,
        ISNULL((SELECT COUNT(*) FROM ApplicationApprovals aa WHERE aa.ApplicationID = ad.ApplicationID), 0) as ApprovalsCount
    FROM ApplicationData ad
    LEFT JOIN DocCounts dc ON ad.ApplicationID = dc.ApplicationID
    WHERE ad.Firstname1 <> 'Test'
      AND (ad.Appr_Decl IS NULL OR (ad.Appr_Decl <> 'A' AND ad.Appr_Decl <> 'D' AND ad.Appr_Decl <> 'C'))
      AND ad.MonthEnd IS NULL
),
ClassifiedApps AS (
    SELECT 
        ApplicationID,
        CASE
            WHEN AcceptOfferComplete = 0 THEN 'Accept Offer'
            WHEN UploadDocsComplete = 0 THEN 'Upload Documents'
            WHEN AddInfoComplete = 0 THEN 'Additional Info'
            WHEN AffordabilityComplete = 0 THEN 'Affordability'
            WHEN FinalOfferComplete = 0 THEN 'Final Offer'
            WHEN EmploymentConfComplete = 0 THEN 'Employment Conf'
            WHEN ClientConfComplete = 0 THEN 'Client Conf'
            WHEN DebiCheckComplete = 0 THEN 'DebiCheck'
            WHEN ApprovalsCount = 0 THEN 'Authrz 1'
            WHEN ApprovalsCount = 1 THEN 'Authrz 2'
            WHEN ApprovalsCount = 2 THEN 'Authrz 3'
            ELSE 'Open Account'
        END AS OutstandingStep
    FROM AppSteps
)
SELECT OutstandingStep, COUNT(*) as OutstandingCount
FROM ClassifiedApps
GROUP BY OutstandingStep;";

		List<ActionRow> rawActions = new List<ActionRow>();
		List<OutstandingRow> rawOutstanding = new List<OutstandingRow>();

		clsDatabase db = new clsDatabase();
		using (var connection = new SqlConnection(db.ConnectionString()))
		{
			await connection.OpenAsync();
			var actionsData = await connection.QueryAsync<ActionRow>(sqlActions, new { StartDate = startDate, EndDate = endDate });
			rawActions = actionsData.ToList();

			var outstandingData = await connection.QueryAsync<OutstandingRow>(sqlOutstanding);
			rawOutstanding = outstandingData.ToList();
		}

		var stepsList = new List<string> {
			"Quick Check", "Accept Offer", "Upload Documents", "Additional Info", "Affordability", "Final Offer",
			"Employment Conf", "Client Conf", "DebiCheck", "Authrz 1", "Authrz 2", "Authrz 3", "Open Account"
		};

		var users = rawActions.Select(a => a.ActionUser).Distinct().OrderBy(u => u).ToList();

		var userStepCounts = new Dictionary<string, Dictionary<string, int>>();
		foreach (var user in users)
		{
			userStepCounts[user] = new Dictionary<string, int>();
			foreach (var step in stepsList)
			{
				userStepCounts[user][step] = 0;
			}
		}

		foreach (var action in rawActions)
		{
			if (userStepCounts.ContainsKey(action.ActionUser) && userStepCounts[action.ActionUser].ContainsKey(action.Step))
			{
				userStepCounts[action.ActionUser][action.Step] = action.ActionCount;
			}
		}

		var outstandingCounts = new Dictionary<string, int>();
		foreach (var step in stepsList)
		{
			outstandingCounts[step] = 0;
		}
		foreach (var o in rawOutstanding)
		{
			if (outstandingCounts.ContainsKey(o.OutstandingStep))
			{
				outstandingCounts[o.OutstandingStep] = o.OutstandingCount;
			}
		}

		using (var workbook = new XLWorkbook())
		{
			var ws = workbook.Worksheets.Add("Vetting Action Report");
			ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;
			ws.PageSetup.PaperSize = XLPaperSize.A4Paper;
			ws.PageSetup.FitToPages(1, 0);

			// Title Block
			ws.Cell(1, 1).Value = "Vetting Dept. Action Monthly Report.";
			ws.Range(1, 1, 1, stepsList.Count + 2).Merge();
			ws.Cell(1, 1).Style.Font.Bold = true;
			ws.Cell(1, 1).Style.Font.FontSize = 14;
			ws.Cell(1, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
			ws.Row(1).Height = 30;

			// Subtitle
			ws.Cell(2, 1).Value = $"From {startDate:dd/MM/yy} to {endDate:dd/MM/yy}";
			ws.Range(2, 1, 2, stepsList.Count + 2).Merge();
			ws.Cell(2, 1).Style.Font.Bold = true;
			ws.Cell(2, 1).Style.Font.FontSize = 11;
			ws.Cell(2, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
			ws.Row(2).Height = 20;

			// Column Headers
			ws.Cell(4, 1).Value = "Name";
			ws.Cell(4, 1).Style.Font.Bold = true;
			ws.Cell(4, 1).Style.Font.FontSize = 11;
			ws.Cell(4, 1).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
			ws.Cell(4, 1).Style.Border.OutsideBorderColor = XLColor.FromHtml("#CBD5E1");

			for (int i = 0; i < stepsList.Count; i++)
			{
				int col = i + 2;
				ws.Cell(4, col).Value = stepsList[i];
				ws.Cell(4, col).Style.Font.Bold = true;
				ws.Cell(4, col).Style.Font.FontSize = 11;
				ws.Cell(4, col).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
				ws.Cell(4, col).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
				ws.Cell(4, col).Style.Border.OutsideBorderColor = XLColor.FromHtml("#CBD5E1");
			}

			int totalColIdx = stepsList.Count + 2;
			ws.Cell(4, totalColIdx).Value = "Total";
			ws.Cell(4, totalColIdx).Style.Font.Bold = true;
			ws.Cell(4, totalColIdx).Style.Font.FontSize = 11;
			ws.Cell(4, totalColIdx).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
			ws.Cell(4, totalColIdx).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
			ws.Cell(4, totalColIdx).Style.Border.OutsideBorderColor = XLColor.FromHtml("#CBD5E1");
			ws.Row(4).Height = 25;

			// Data Rows
			int startRow = 5;
			int currentRow = startRow;
			foreach (var user in users)
			{
				ws.Cell(currentRow, 1).Value = user;
				ws.Cell(currentRow, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;

				for (int i = 0; i < stepsList.Count; i++)
				{
					int col = i + 2;
					ws.Cell(currentRow, col).Value = userStepCounts[user][stepsList[i]];
					ws.Cell(currentRow, col).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
				}

				// Row total formula
				string colLetterStart = GetExcelColumnName(2);
				string colLetterEnd = GetExcelColumnName(totalColIdx - 1);
				ws.Cell(currentRow, totalColIdx).FormulaA1 = $"=SUM({colLetterStart}{currentRow}:{colLetterEnd}{currentRow})";
				ws.Cell(currentRow, totalColIdx).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
				ws.Cell(currentRow, totalColIdx).Style.Font.Bold = true;

				ws.Row(currentRow).Height = 20;

				// Apply borders
				for (int col = 1; col <= totalColIdx; col++)
				{
					ws.Cell(currentRow, col).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
					ws.Cell(currentRow, col).Style.Border.OutsideBorderColor = XLColor.FromHtml("#E2E8F0");
					ws.Cell(currentRow, col).Style.NumberFormat.Format = "#,##0";
				}

				currentRow++;
			}

			int lastDataRow = currentRow - 1;

			// Action Totals Row
			int totalRowIdx = currentRow;
			ws.Cell(totalRowIdx, 1).Value = "Total";
			ws.Cell(totalRowIdx, 1).Style.Font.Bold = true;
			ws.Cell(totalRowIdx, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;

			for (int i = 0; i < stepsList.Count; i++)
			{
				int col = i + 2;
				string colName = GetExcelColumnName(col);
				ws.Cell(totalRowIdx, col).FormulaA1 = $"=SUM({colName}{startRow}:{colName}{lastDataRow})";
				ws.Cell(totalRowIdx, col).Style.Font.Bold = true;
				ws.Cell(totalRowIdx, col).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
			}
			string lastColName = GetExcelColumnName(totalColIdx);
			ws.Cell(totalRowIdx, totalColIdx).FormulaA1 = $"=SUM({lastColName}{startRow}:{lastColName}{lastDataRow})";
			ws.Cell(totalRowIdx, totalColIdx).Style.Font.Bold = true;
			ws.Cell(totalRowIdx, totalColIdx).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
			ws.Row(totalRowIdx).Height = 22;

			for (int col = 1; col <= totalColIdx; col++)
			{
				ws.Cell(totalRowIdx, col).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
				ws.Cell(totalRowIdx, col).Style.Border.OutsideBorderColor = XLColor.FromHtml("#CBD5E1");
				ws.Cell(totalRowIdx, col).Style.NumberFormat.Format = "#,##0";
			}

			currentRow++;

			// Blank Row
			currentRow++;

			// Outstanding Row
			int outstandingRowIdx = currentRow;
			ws.Cell(outstandingRowIdx, 1).Value = "OUTSTANDING";
			ws.Cell(outstandingRowIdx, 1).Style.Font.Bold = true;
			ws.Cell(outstandingRowIdx, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;

			for (int i = 0; i < stepsList.Count; i++)
			{
				int col = i + 2;
				ws.Cell(outstandingRowIdx, col).Value = outstandingCounts[stepsList[i]];
				ws.Cell(outstandingRowIdx, col).Style.Font.Bold = true;
				ws.Cell(outstandingRowIdx, col).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
			}
			string outColLetterStart = GetExcelColumnName(2);
			string outColLetterEnd = GetExcelColumnName(totalColIdx - 1);
			ws.Cell(outstandingRowIdx, totalColIdx).FormulaA1 = $"=SUM({outColLetterStart}{outstandingRowIdx}:{outColLetterEnd}{outstandingRowIdx})";
			ws.Cell(outstandingRowIdx, totalColIdx).Style.Font.Bold = true;
			ws.Cell(outstandingRowIdx, totalColIdx).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
			ws.Row(outstandingRowIdx).Height = 22;

			for (int col = 1; col <= totalColIdx; col++)
			{
				ws.Cell(outstandingRowIdx, col).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
				ws.Cell(outstandingRowIdx, col).Style.Border.OutsideBorderColor = XLColor.FromHtml("#CBD5E1");
				ws.Cell(outstandingRowIdx, col).Style.NumberFormat.Format = "#,##0";
			}

			currentRow++;

			// Grand Totals Row
			int grandTotalRowIdx = currentRow;
			ws.Cell(grandTotalRowIdx, 1).Value = "Total";
			ws.Cell(grandTotalRowIdx, 1).Style.Font.Bold = true;
			ws.Cell(grandTotalRowIdx, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;

			for (int i = 0; i < stepsList.Count; i++)
			{
				int col = i + 2;
				string colName = GetExcelColumnName(col);
				ws.Cell(grandTotalRowIdx, col).FormulaA1 = $"={colName}{totalRowIdx}+{colName}{outstandingRowIdx}";
				ws.Cell(grandTotalRowIdx, col).Style.Font.Bold = true;
				ws.Cell(grandTotalRowIdx, col).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
			}
			ws.Cell(grandTotalRowIdx, totalColIdx).FormulaA1 = $"={lastColName}{totalRowIdx}+{lastColName}{outstandingRowIdx}";
			ws.Cell(grandTotalRowIdx, totalColIdx).Style.Font.Bold = true;
			ws.Cell(grandTotalRowIdx, totalColIdx).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
			ws.Row(grandTotalRowIdx).Height = 24;

			for (int col = 1; col <= totalColIdx; col++)
			{
				var cell = ws.Cell(grandTotalRowIdx, col);
				cell.Style.Border.TopBorder = XLBorderStyleValues.Thin;
				cell.Style.Border.TopBorderColor = XLColor.FromHtml("#CBD5E1");
				cell.Style.Border.BottomBorder = XLBorderStyleValues.Double;
				cell.Style.Border.BottomBorderColor = XLColor.FromHtml("#94A3B8");
				cell.Style.Border.LeftBorder = XLBorderStyleValues.Thin;
				cell.Style.Border.LeftBorderColor = XLColor.FromHtml("#CBD5E1");
				cell.Style.Border.RightBorder = XLBorderStyleValues.Thin;
				cell.Style.Border.RightBorderColor = XLColor.FromHtml("#CBD5E1");
				cell.Style.NumberFormat.Format = "#,##0";
			}

			currentRow++;
			currentRow++;

			// As At line
			ws.Cell(currentRow, 1).Value = $"As at: {DateTime.Now:dd/MM/yy}";
			ws.Cell(currentRow, 1).Style.Font.Italic = true;
			ws.Cell(currentRow, 1).Style.Font.FontSize = 10;
			ws.Cell(currentRow, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;

			// Font Styling
			for (int r = 1; r <= currentRow; r++)
			{
				for (int c = 1; c <= totalColIdx; c++)
				{
					ws.Cell(r, c).Style.Font.FontName = "Segoe UI";
				}
			}

			// Auto-fit columns
			for (int c = 1; c <= totalColIdx; c++)
			{
				ws.Column(c).AdjustToContents(1, grandTotalRowIdx);
				if (ws.Column(c).Width < 12)
				{
					ws.Column(c).Width = 12;
				}
				else
				{
					ws.Column(c).Width += 2;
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

	public async Task<byte[]> GenerateDealerApplicationsReportAsync(string monthEnd, string userId, string userRole)
	{
		int targetMonth = 0;
		int targetYear = 0;

		if (string.IsNullOrEmpty(monthEnd) || 
			monthEnd.Equals("Current", StringComparison.OrdinalIgnoreCase) || 
			monthEnd.Equals("null", StringComparison.OrdinalIgnoreCase))
		{
			clsDatabase dbHelper = new clsDatabase();
			DateTime? maxClosedDate = null;
			try
			{
				using (var connection = new SqlConnection(dbHelper.ConnectionString()))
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
				targetMonth = maxClosedDate.Value.Month;
				targetYear = maxClosedDate.Value.Year;
			}
			else
			{
				var today = DateTime.Today;
				targetMonth = today.Month;
				targetYear = today.Year;
			}
			monthEnd = $"{targetMonth:D2}-{targetYear}";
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

		DateTime targetDate = new DateTime(targetYear, targetMonth, 1);
		
		string month6 = targetDate.ToString("MM-yyyy");
		string month5 = targetDate.AddMonths(-1).ToString("MM-yyyy");
		string month4 = targetDate.AddMonths(-2).ToString("MM-yyyy");
		string month3 = targetDate.AddMonths(-3).ToString("MM-yyyy");
		string month2 = targetDate.AddMonths(-4).ToString("MM-yyyy");
		string month1 = targetDate.AddMonths(-5).ToString("MM-yyyy");

		string m6Header = targetDate.ToString("yy-MMM");
		string m5Header = targetDate.AddMonths(-1).ToString("yy-MMM");
		string m4Header = targetDate.AddMonths(-2).ToString("yy-MMM");
		string m3Header = targetDate.AddMonths(-3).ToString("yy-MMM");
		string m2Header = targetDate.AddMonths(-4).ToString("yy-MMM");
		string m1Header = targetDate.AddMonths(-5).ToString("yy-MMM");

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
		COALESCE(dealerUser.PName, startingUser.PName, 'No Store') AS StoreName,
		COALESCE(NULLIF(dealerUser.ActiveCode, ''), NULLIF(startingUser.ActiveCode, '')) AS StoreCode,
		repInfo.PName AS RepName,
		repInfo.RepCode AS RepCode,
		ad.Appr_Decl
	FROM ApplicationData ad
	LEFT JOIN NormalizedPWords startingUser ON CAST(ad.Dealer_code AS VARCHAR(50)) = startingUser.ActiveCode
	LEFT JOIN HierarchyMap hm ON startingUser.ID = hm.StartUserID
	LEFT JOIN NormalizedPWords dealerUser ON hm.DealerUserID = dealerUser.ID
	LEFT JOIN NormalizedPWords repInfo ON hm.RepUserID = repInfo.ID
	WHERE ad.Firstname1 <> 'Test'
	  AND ad.MonthEnd IN (@Month1, @Month2, @Month3, @Month4, @Month5, @Month6)
	  AND (
		  @UserRole = 'Admin'
		  OR repInfo.ID = @UserID
	  )
)
SELECT 
	RepCode, RepName,
	StoreCode, StoreName,
	MonthEnd,
	COUNT(*) as SubmittedCount,
	SUM(CASE WHEN Appr_Decl IN ('Approved', 'A') THEN 1 ELSE 0 END) as ApprovedCount
FROM BaseData
GROUP BY StoreCode, StoreName, RepCode, RepName, MonthEnd";

		clsDatabase db = new clsDatabase();
		var rawData = new List<DealerApplicationsRawRow>();

		using (var connection = new SqlConnection(db.ConnectionString()))
		{
			await connection.OpenAsync();
			var parameters = new DynamicParameters();
			parameters.Add("@Month1", month1);
			parameters.Add("@Month2", month2);
			parameters.Add("@Month3", month3);
			parameters.Add("@Month4", month4);
			parameters.Add("@Month5", month5);
			parameters.Add("@Month6", month6);
			parameters.Add("@UserID", userId);
			parameters.Add("@UserRole", userRole);

			var data = await connection.QueryAsync<DealerApplicationsRawRow>(sqlQuery, parameters);
			rawData = data.ToList();
		}

		foreach (var row in rawData)
		{
			if (string.IsNullOrEmpty(row.RepCode))
			{
				row.RepCode = "SUSPENSE";
				row.RepName = "Suspense";
			}
			if (string.IsNullOrEmpty(row.StoreCode))
			{
				row.StoreCode = "Unknown";
				row.StoreName = "Unknown Store";
			}
		}

		var repGroups = rawData
			.GroupBy(r => new { RepCode = r.RepCode.Trim().ToUpper(), RepName = r.RepName.Trim() })
			.OrderBy(g => g.Key.RepCode)
			.ToList();

		using (var workbook = new XLWorkbook())
		{
			var summaryList = new List<RepDealerSummary>();

			if (!repGroups.Any())
			{
				var ws = workbook.Worksheets.Add("No Activity");
				ws.Cell(1, 1).Value = "No sales activity recorded for the period.";
				ws.Cell(1, 1).Style.Font.Italic = true;
			}

			foreach (var repGroup in repGroups)
			{
				string repCode = repGroup.Key.RepCode;
				string repName = repGroup.Key.RepName;

				string sheetName = repCode.Replace("\\", "").Replace("/", "").Replace("?", "").Replace("*", "").Replace("[", "").Replace("]", "");
				if (sheetName.Length > 31) sheetName = sheetName.Substring(0, 31);
				if (string.IsNullOrEmpty(sheetName)) sheetName = "REP";

				int suffix = 1;
				string finalSheetName = sheetName;
				while (workbook.Worksheets.Any(w => w.Name.Equals(finalSheetName, StringComparison.OrdinalIgnoreCase)))
				{
					suffix++;
					string suffixStr = $"_{suffix}";
					if (sheetName.Length + suffixStr.Length > 31)
						finalSheetName = sheetName.Substring(0, 31 - suffixStr.Length) + suffixStr;
					else
						finalSheetName = sheetName + suffixStr;
				}

				var ws = workbook.Worksheets.Add(finalSheetName);
				ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;
				ws.PageSetup.PaperSize = XLPaperSize.A4Paper;
				ws.PageSetup.FitToPages(1, 0);

				ws.Column(1).Width = 8;
				ws.Column(2).Width = 35;
				for (int col = 3; col <= 14; col++)
				{
					ws.Column(col).Width = 8;
				}
				ws.Column(15).Width = 12;
				ws.Column(16).Width = 12;

				ws.Cell(2, 1).Value = "DEALER Applications (6 months)";
				ws.Cell(2, 1).Style.Font.Bold = true;
				ws.Cell(2, 1).Style.Font.FontSize = 14;

				string[] monthHeaders = { m1Header, m2Header, m3Header, m4Header, m5Header, m6Header };
				for (int i = 0; i < 6; i++)
				{
					int startCol = 3 + (i * 2);
					var range = ws.Range(4, startCol, 4, startCol + 1);
					range.Merge();
					range.Value = monthHeaders[i];
					range.Style.Font.Bold = true;
					range.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
					range.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
					range.Style.Border.OutsideBorderColor = XLColor.FromHtml("#94A3B8");
					range.Style.Fill.BackgroundColor = XLColor.FromHtml("#F8FAFC");
				}

				ws.Cell(4, 1).Value = "Sales Rep";
				ws.Cell(4, 2).Value = "Dealer Name";
				ws.Range(4, 1, 5, 1).Merge();
				ws.Range(4, 2, 5, 2).Merge();

				for (int i = 0; i < 6; i++)
				{
					int startCol = 3 + (i * 2);
					ws.Cell(5, startCol).Value = "Sub.";
					ws.Cell(5, startCol + 1).Value = "Auth.";
				}

				ws.Cell(4, 15).Value = "Total Req.";
				ws.Range(4, 15, 5, 15).Merge();

				ws.Cell(4, 16).Value = "Total Auth.";
				ws.Range(4, 16, 5, 16).Merge();

				for (int r = 4; r <= 5; r++)
				{
					ws.Row(r).Height = 22;
					for (int col = 1; col <= 16; col++)
					{
						var cell = ws.Cell(r, col);
						cell.Style.Font.Bold = true;
						cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
						cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
						cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
						cell.Style.Border.OutsideBorderColor = XLColor.FromHtml("#94A3B8");
						
						if (col >= 3 && col <= 14)
						{
							cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#F8FAFC");
						}
						else
						{
							cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#F1F5F9");
						}
					}
				}

				var dealersList = repGroup
					.GroupBy(r => new { StoreCode = r.StoreCode.Trim(), StoreName = r.StoreName.Trim() })
					.OrderBy(dg => dg.Key.StoreName)
					.ToList();

				int startRow = 6;
				int currentRow = startRow;
				int repDealers9Plus = 0;

				foreach (var dg in dealersList)
				{
					int m1Sub = 0, m1Auth = 0;
					int m2Sub = 0, m2Auth = 0;
					int m3Sub = 0, m3Auth = 0;
					int m4Sub = 0, m4Auth = 0;
					int m5Sub = 0, m5Auth = 0;
					int m6Sub = 0, m6Auth = 0;

					foreach (var row in dg)
					{
						if (row.MonthEnd == month1) { m1Sub = row.SubmittedCount; m1Auth = row.ApprovedCount; }
						else if (row.MonthEnd == month2) { m2Sub = row.SubmittedCount; m2Auth = row.ApprovedCount; }
						else if (row.MonthEnd == month3) { m3Sub = row.SubmittedCount; m3Auth = row.ApprovedCount; }
						else if (row.MonthEnd == month4) { m4Sub = row.SubmittedCount; m4Auth = row.ApprovedCount; }
						else if (row.MonthEnd == month5) { m5Sub = row.SubmittedCount; m5Auth = row.ApprovedCount; }
						else if (row.MonthEnd == month6) { m6Sub = row.SubmittedCount; m6Auth = row.ApprovedCount; }
					}

					ws.Cell(currentRow, 2).Value = dg.Key.StoreName.ToUpper();
					ws.Cell(currentRow, 2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;

					if (m1Sub != 0) ws.Cell(currentRow, 3).Value = m1Sub;
					if (m1Auth != 0) ws.Cell(currentRow, 4).Value = m1Auth;
					if (m2Sub != 0) ws.Cell(currentRow, 5).Value = m2Sub;
					if (m2Auth != 0) ws.Cell(currentRow, 6).Value = m2Auth;
					if (m3Sub != 0) ws.Cell(currentRow, 7).Value = m3Sub;
					if (m3Auth != 0) ws.Cell(currentRow, 8).Value = m3Auth;
					if (m4Sub != 0) ws.Cell(currentRow, 9).Value = m4Sub;
					if (m4Auth != 0) ws.Cell(currentRow, 10).Value = m4Auth;
					if (m5Sub != 0) ws.Cell(currentRow, 11).Value = m5Sub;
					if (m5Auth != 0) ws.Cell(currentRow, 12).Value = m5Auth;
					if (m6Sub != 0) ws.Cell(currentRow, 13).Value = m6Sub;
					if (m6Auth != 0) ws.Cell(currentRow, 14).Value = m6Auth;

					ws.Cell(currentRow, 15).FormulaA1 = $"=SUM(C{currentRow},E{currentRow},G{currentRow},I{currentRow},K{currentRow},M{currentRow})";
					ws.Cell(currentRow, 16).FormulaA1 = $"=SUM(D{currentRow},F{currentRow},H{currentRow},J{currentRow},L{currentRow},N{currentRow})";

					for (int col = 3; col <= 16; col++)
					{
						ws.Cell(currentRow, col).Style.NumberFormat.Format = "#,##0;-#,##0;\"\"";
						ws.Cell(currentRow, col).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
					}

					int totalApproved = m1Auth + m2Auth + m3Auth + m4Auth + m5Auth + m6Auth;
					if (totalApproved >= 9)
					{
						repDealers9Plus++;
						var authCell = ws.Cell(currentRow, 16);
						authCell.Style.Fill.BackgroundColor = XLColor.FromHtml("#FFC7CE");
						authCell.Style.Font.FontColor = XLColor.FromHtml("#9C0006");
						authCell.Style.Font.Bold = true;
					}

					for (int col = 1; col <= 16; col++)
					{
						var cell = ws.Cell(currentRow, col);
						cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
						cell.Style.Border.OutsideBorderColor = XLColor.FromHtml("#CBD5E1");
						cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
					}
					ws.Row(currentRow).Height = 20;

					currentRow++;
				}

				int totalRow = currentRow;
				ws.Cell(totalRow, 2).Value = "TOTAL";
				ws.Cell(totalRow, 2).Style.Font.Bold = true;

				for (int col = 3; col <= 14; col++)
				{
					string colLetter = XLHelper.GetColumnLetterFromNumber(col);
					ws.Cell(totalRow, col).FormulaA1 = $"=SUM({colLetter}{startRow}:{colLetter}{totalRow-1})";
				}
				ws.Cell(totalRow, 15).FormulaA1 = $"=SUM(O{startRow}:O{totalRow-1})";
				ws.Cell(totalRow, 16).FormulaA1 = $"=SUM(P{startRow}:P{totalRow-1})";

				for (int col = 2; col <= 16; col++)
				{
					var cell = ws.Cell(totalRow, col);
					cell.Style.Font.Bold = true;
					cell.Style.Border.TopBorder = XLBorderStyleValues.Thin;
					cell.Style.Border.BottomBorder = XLBorderStyleValues.Double;
					if (col >= 3)
					{
						cell.Style.NumberFormat.Format = "#,##0;-#,##0;\"-\"";
						cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
					}
				}
				ws.Row(totalRow).Height = 22;

				if (totalRow > startRow)
				{
					var repRange = ws.Range(startRow, 1, totalRow - 1, 1);
					repRange.Merge();
					var repCell = ws.Cell(startRow, 1);
					repCell.Value = $"{repCode} {repName}".ToUpper();
					repCell.Style.Font.Bold = true;
					repCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
					repCell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
					repCell.Style.Alignment.TextRotation = 90;
					repCell.Style.Fill.BackgroundColor = XLColor.FromHtml("#F8FAFC");
				}

				ws.Cell(totalRow, 1).Style.Border.TopBorder = XLBorderStyleValues.Thin;
				ws.Cell(totalRow, 1).Style.Border.BottomBorder = XLBorderStyleValues.Double;

				int repTotalSub = 0;
				int repTotalAuth = 0;
				foreach (var dg in dealersList)
				{
					repTotalSub += dg.Sum(r => r.SubmittedCount);
					repTotalAuth += dg.Sum(r => r.ApprovedCount);
				}

				summaryList.Add(new RepDealerSummary
				{
					RepCode = repCode,
					RepName = repName,
					TotalSubmitted = repTotalSub,
					TotalApproved = repTotalAuth,
					DealersWith9PlusDeals = repDealers9Plus
				});
			}

			if (repGroups.Any())
			{
				var summaryWs = workbook.Worksheets.Add("SALES STATS BY AREA CODE", 1);
				summaryWs.PageSetup.PageOrientation = XLPageOrientation.Portrait;
				summaryWs.PageSetup.PaperSize = XLPaperSize.A4Paper;

				summaryWs.Column(1).Width = 15;
				summaryWs.Column(2).Width = 30;
				summaryWs.Column(3).Width = 25;
				summaryWs.Column(4).Width = 25;
				summaryWs.Column(5).Width = 35;

				summaryWs.Cell(1, 1).Value = "SALES STATS BY AREA CODE";
				summaryWs.Cell(1, 1).Style.Font.Bold = true;
				summaryWs.Cell(1, 1).Style.Font.FontSize = 14;

				summaryWs.Cell(3, 1).Value = $"PERIOD: {month1} - {month6}";
				summaryWs.Cell(3, 1).Style.Font.Italic = true;

				summaryWs.Cell(5, 1).Value = "AREA CODE";
				summaryWs.Cell(5, 2).Value = "REPRESENTATIVE";
				summaryWs.Cell(5, 3).Value = "TOTAL SUBMITTED COUNT";
				summaryWs.Cell(5, 4).Value = "TOTAL APPROVED COUNT";
				summaryWs.Cell(5, 5).Value = "DEALERS WITH 9+ APPROVED DEALS";

				for (int col = 1; col <= 5; col++)
				{
					var cell = summaryWs.Cell(5, col);
					cell.Style.Font.Bold = true;
					cell.Style.Alignment.Horizontal = (col == 2) ? XLAlignmentHorizontalValues.Left : XLAlignmentHorizontalValues.Center;
					cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
					cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
					cell.Style.Border.OutsideBorderColor = XLColor.FromHtml("#94A3B8");
					cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#F1F5F9");
				}
				summaryWs.Row(5).Height = 25;

				int summaryRow = 6;
				foreach (var s in summaryList.OrderBy(x => x.RepCode))
				{
					summaryWs.Cell(summaryRow, 1).Value = s.RepCode;
					summaryWs.Cell(summaryRow, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
					summaryWs.Cell(summaryRow, 2).Value = s.RepName.ToUpper();
					summaryWs.Cell(summaryRow, 3).Value = s.TotalSubmitted;
					summaryWs.Cell(summaryRow, 4).Value = s.TotalApproved;
					summaryWs.Cell(summaryRow, 5).Value = s.DealersWith9PlusDeals;

					summaryWs.Cell(summaryRow, 3).Style.NumberFormat.Format = "#,##0";
					summaryWs.Cell(summaryRow, 4).Style.NumberFormat.Format = "#,##0";
					summaryWs.Cell(summaryRow, 5).Style.NumberFormat.Format = "#,##0";

					for (int col = 1; col <= 5; col++)
					{
						var cell = summaryWs.Cell(summaryRow, col);
						cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
						cell.Style.Border.OutsideBorderColor = XLColor.FromHtml("#CBD5E1");
						cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
						if (col != 2)
						{
							cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
						}
					}
					summaryWs.Row(summaryRow).Height = 20;
					summaryRow++;
				}

				int summaryTotalRow = summaryRow;
				summaryWs.Cell(summaryTotalRow, 1).Value = "TOTAL";
				summaryWs.Cell(summaryTotalRow, 1).Style.Font.Bold = true;
				summaryWs.Cell(summaryTotalRow, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
				summaryWs.Cell(summaryTotalRow, 2).Value = "";

				summaryWs.Cell(summaryTotalRow, 3).FormulaA1 = $"=SUM(C6:C{summaryTotalRow-1})";
				summaryWs.Cell(summaryTotalRow, 4).FormulaA1 = $"=SUM(D6:D{summaryTotalRow-1})";
				summaryWs.Cell(summaryTotalRow, 5).FormulaA1 = $"=SUM(E6:E{summaryTotalRow-1})";

				summaryWs.Cell(summaryTotalRow, 3).Style.Font.Bold = true;
				summaryWs.Cell(summaryTotalRow, 4).Style.Font.Bold = true;
				summaryWs.Cell(summaryTotalRow, 5).Style.Font.Bold = true;

				summaryWs.Cell(summaryTotalRow, 3).Style.NumberFormat.Format = "#,##0";
				summaryWs.Cell(summaryTotalRow, 4).Style.NumberFormat.Format = "#,##0";
				summaryWs.Cell(summaryTotalRow, 5).Style.NumberFormat.Format = "#,##0";

				for (int col = 1; col <= 5; col++)
				{
					summaryWs.Cell(summaryTotalRow, col).Style.Border.TopBorder = XLBorderStyleValues.Thin;
					summaryWs.Cell(summaryTotalRow, col).Style.Border.BottomBorder = XLBorderStyleValues.Double;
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

	private readonly IConfiguration _configuration;

	private readonly IReportDataService _reportDataService;

	public ReportService(IConfiguration configuration, IReportDataService reportDataService)
	{
		_configuration = configuration;
		_reportDataService = reportDataService;
	}

	public async Task<ServiceResponse<bool>> GenerateStatement(string BatchId, string AccointId, string ClientID)
	{
		XtraReport report = new XtraReport();
		string file = "C:\\Hosting\\ChallenorFinance\\Reports\\rpt_Statement.repx";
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
			string path = "C:\\Hosting\\ChallenorFinance\\ChallenoreSMSWizard\\wwwroot\\Documents\\Statements\\" + ClientID + "\\";
			if (!Directory.Exists(path))
			{
				Directory.CreateDirectory(path);
			}
			report.ExportToPdf(path + "Challenor_Finance_Statement.pdf");
			return new ServiceResponse<bool>
			{
				Data = true,
				Success = true,
				Message = "Statement Generated Successfully"
			};
		}
		catch (Exception ex)
		{
			Exception ex2 = ex;
			ServiceResponse<bool> _responce = new ServiceResponse<bool>();
			string currentUser = WindowsIdentity.GetCurrent().Name;
			_responce.Message = "Identity: " + currentUser + " - Error: " + ex2.Message;
			_responce.Data = false;
			_responce.Success = false;
			return _responce;
		}
	}

	public async Task<IEnumerable<RemoteSendResult>> GetRemoteSendLogsAsync()
	{
		List<RemoteSendResult> results = new List<RemoteSendResult>();
		clsDatabase _db = new clsDatabase();
		string sqlQuery = "\r\n                SELECT        ToNumber, Template, Send, SendBy, Msg, Error, Success, MetaID\r\ninto #r1\r\nFROM            dbo.RemoteSendTemplate\r\nWHERE        (NOT (Success IS NULL)) OR\r\n                         (Error <> '') AND (NOT (Error IS NULL)) OR\r\n                         ('Send' IS NULL)\r\nunion all\r\nSELECT        Cell, '' AS Template, Send, SendBy, Msg, Error, Success, MetaId\r\nFROM            RemoteSend_Meta\r\nWHERE        (NOT (Success IS NULL)) AND (SendBy <> 'ChatBot') OR\r\n                         (Error <> '') AND (NOT (Error IS NULL)) AND (SendBy <> 'ChatBot') OR\r\n                         ('' IS NULL) AND (SendBy <> 'ChatBot')\r\n\r\n\r\nselect * from #r1\r\norder by Send Desc\r\n\r\ndrop table #r1";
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

	public async Task<IEnumerable<SMSLogDto>> GetSMSLogsAsync()
	{
		List<SMSLogDto> results = new List<SMSLogDto>();
		clsDatabase _db = new clsDatabase();
		string sqlQuery = "\r\n                SELECT \r\n                    SendLog.tonumber, \r\n                    RemoteSend.Msg, \r\n                    SendLog.timesent, \r\n                    SendLog.timedelivered, \r\n                    SendLog.statusdescription\r\n                FROM RemoteSend \r\n                INNER JOIN SendLog \r\n                    ON RemoteSend.[Key] = SendLog.[Key]\r\n                WHERE \r\n                    SendLog.timesent >= DATEADD(day, -30, CAST(GETDATE() AS DATE))\r\n                ORDER BY SendLog.timesent DESC";
		using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
		{
			await connection.OpenAsync();
			using SqlCommand command = new SqlCommand(sqlQuery, connection);
			using SqlDataReader reader = await command.ExecuteReaderAsync();
			while (await reader.ReadAsync())
			{
				results.Add(new SMSLogDto
				{
					Tonumber = (reader["tonumber"] as string),
					Msg = (reader["Msg"] as string),
					Timesent = (reader["timesent"] as string),
					Timedelivered = (reader["timedelivered"] as string),
					Statusdescription = (reader["statusdescription"] as string)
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
		clsDatabase _db = new clsDatabase();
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
		currencyRange.Style.NumberFormat.Format = "#,##0";
		worksheet.Columns().AdjustToContents();
		using MemoryStream stream = new MemoryStream();
		workbook.SaveAs(stream);
		return stream.ToArray();
	}

	public async Task<byte[]> GenerateConcludedDealsReportAsync(string monthEnd, decimal? gpCap = null)
	{
		bool queryForNullMonthEnd = false;
		int targetMonth;
		int targetYear;
		if (string.IsNullOrEmpty(monthEnd) || monthEnd.Equals("Current", StringComparison.OrdinalIgnoreCase) || monthEnd.Equals("null", StringComparison.OrdinalIgnoreCase))
		{
			clsDatabase dbHelper = new clsDatabase();
			DateTime? maxClosedDate = null;
			try
			{
				using SqlConnection connection = new SqlConnection(dbHelper.ConnectionString());
				await connection.OpenAsync();
				foreach (string me in await connection.QueryAsync<string>("SELECT DISTINCT MonthEnd FROM ApplicationData WHERE MonthEnd IS NOT NULL AND MonthEnd LIKE '[0-9][0-9]-[0-9][0-9][0-9][0-9]'"))
				{
					if (DateTime.TryParseExact(me, "MM-yyyy", null, DateTimeStyles.None, out var parsedDate) && (!maxClosedDate.HasValue || parsedDate > maxClosedDate.Value))
					{
						maxClosedDate = parsedDate;
					}
				}
			}
			catch (Exception)
			{
			}
			if (maxClosedDate.HasValue)
			{
				DateTime nextMonthDate = maxClosedDate.Value.AddMonths(1);
				targetMonth = nextMonthDate.Month;
				targetYear = nextMonthDate.Year;
			}
			else
			{
				DateTime today = DateTime.Today;
				if (today.Day >= 21)
				{
					DateTime nextMonth = today.AddMonths(1);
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
			string[] parts = monthEnd.Split('-');
			if (parts.Length != 2 || !int.TryParse(parts[0], out var m) || !int.TryParse(parts[1], out var y))
			{
				throw new ArgumentException("Invalid monthEnd format. Expected MM-yyyy.");
			}
			targetMonth = m;
			targetYear = y;
		}
		DateTime startDate = new DateTime(targetYear, targetMonth, 21).AddMonths(-1);
		DateTime endDate = new DateTime(targetYear, targetMonth, 20);
		HashSet<DateTime> publicHolidays = new HashSet<DateTime>();
		foreach (DateTime h in GetSouthAfricanPublicHolidays(startDate.Year))
		{
			publicHolidays.Add(h);
		}
		foreach (DateTime h2 in GetSouthAfricanPublicHolidays(endDate.Year))
		{
			publicHolidays.Add(h2);
		}
		List<DateTime> businessDays = new List<DateTime>();
		DateTime date = startDate.Date;
		while (date <= endDate.Date)
		{
			if (date.DayOfWeek != DayOfWeek.Saturday && date.DayOfWeek != DayOfWeek.Sunday && !publicHolidays.Contains(date))
			{
				businessDays.Add(date);
			}
			date = date.AddDays(1.0);
		}
		clsDatabase _db = new clsDatabase();
		List<ConcludedDealsReportRow> allApplications = new List<ConcludedDealsReportRow>();
		List<RepTargetDto> allTargets = new List<RepTargetDto>();
		List<(string Name, string Code, decimal DefaultTarget)> reps = new List<(string, string, decimal)>();
		List<(string ID, DateTime? CreatedDate, string RepCode)> newAccounts = new List<(string, DateTime?, string)>();
		using (SqlConnection connection2 = new SqlConnection(_db.ConnectionString()))
		{
			await connection2.OpenAsync();
			allApplications = (await connection2.QueryAsync<ConcludedDealsReportRow>("\r\n            WITH UserHierarchyPaths AS (\r\n    SELECT \r\n        ID AS StartUserID,\r\n        ID AS CurrentUserID,\r\n        Role AS CurrentRole,\r\n        IsSubRep,\r\n        0 AS Level\r\n    FROM dbo.PWords\r\n    \r\n    UNION ALL\r\n    \r\n    SELECT \r\n        uhp.StartUserID,\r\n        parent.ID AS CurrentUserID,\r\n        parent.Role AS CurrentRole,\r\n        parent.IsSubRep,\r\n        uhp.Level + 1 AS Level\r\n    FROM UserHierarchyPaths uhp\r\n    INNER JOIN dbo.UserHierarchy uh ON uhp.CurrentUserID = uh.ChildID\r\n    INNER JOIN dbo.PWords parent ON uh.ParentID = parent.ID\r\n    WHERE (uhp.CurrentRole <> 'Rep' OR ISNULL(uhp.IsSubRep, 0) = 1) AND uhp.Level < 10\r\n),\r\nHierarchyMap AS (\r\n    SELECT \r\n        StartUserID,\r\n        MAX(CASE WHEN CurrentRole = 'Rep' AND ISNULL(IsSubRep, 0) = 0 THEN CurrentUserID END) AS RepInternalID\r\n    FROM UserHierarchyPaths\r\n    GROUP BY StartUserID\r\n)\r\nSELECT \r\n    ad.ApplicationID,\r\n    ad.DateApplyed,\r\n    ad.ApprovedDatetime,\r\n    ad.Appr_Decl,\r\n    ad.Authno,\r\n    -- Conditional logic applied below:\r\n    CASE WHEN ad.Appr_Decl IN ('D', 'C') THEN NULL ELSE ad.FinalLoanAmount END AS FinalLoanAmount,\r\n    0 as AgreedLoanAmount,\r\n    CASE WHEN ad.Appr_Decl IN ('D', 'C') THEN NULL ELSE ad.FinalInstallment END AS FinalInstallment,\r\n    0 as AgreedInstallment,\r\n    CASE WHEN ad.Appr_Decl IN ('D', 'C') THEN NULL ELSE ad.FinalTerm END AS FinalTerm,\r\n    0 as AgreedTerm,\r\n    repInfo.RepCode AS RepCode,\r\n    repInfo.PName AS RepName,\r\n    d.Dlr_Type_HFO AS DealerType,\r\n    CASE WHEN ad.Appr_Decl IN ('D', 'C') THEN NULL ELSE ad.FinalTerm * ad.FinalInstallment END AS FullAmount,\r\n     CASE WHEN ad.Appr_Decl IN ('D', 'C') THEN NULL ELSE (ad.FinalTerm * ad.FinalInstallment) - ad.FinalLoanAmount END AS GPAmount,\r\n     ad.IntrestRate,\r\n     ad.Dealer_code AS DealerCode\r\nFROM ApplicationData AS ad\r\nLEFT JOIN [dbo].[PWords] startingUser\r\n    ON CAST(ad.Dealer_code AS VARCHAR(50)) = CAST(startingUser.ConsultentID AS VARCHAR(50))\r\n    OR CAST(ad.Dealer_code AS VARCHAR(50)) = CAST(startingUser.DealerID AS VARCHAR(50))\r\n    OR CAST(ad.Dealer_code AS VARCHAR(50)) = CAST(startingUser.RepID AS VARCHAR(50))\r\nLEFT JOIN HierarchyMap hm ON startingUser.ID = hm.StartUserID\r\nLEFT JOIN [dbo].[PWords] repInfo ON hm.RepInternalID = repInfo.ID\r\nLEFT JOIN [dbo].[Dealers] d ON ad.Dealer_code = d.DealerCode\r\n            WHERE (ad.Firstname1 <> 'Test')\r\n              AND ((@QueryForNullMonthEnd = 1 AND ad.MonthEnd IS NULL) OR ad.MonthEnd = @MonthEnd)", new
			{
				MonthEnd = (queryForNullMonthEnd ? null : monthEnd),
				QueryForNullMonthEnd = (queryForNullMonthEnd ? 1 : 0)
			})).ToList();
			allTargets = (await connection2.QueryAsync<RepTargetDto>("SELECT * FROM RepTargets WHERE Year = @Year AND Month = @Month", new
			{
				Year = targetYear,
				Month = targetMonth
			})).ToList();
			IEnumerable<(string PName, string RepCode)> dbReps = await connection2.QueryAsync<(string, string)>("SELECT DISTINCT PName, RepCode FROM PWords WHERE RepCode IS NOT NULL AND RepCode <> ''");
			HashSet<string> uniqueCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			foreach (var item in dbReps)
			{
				string code = item.RepCode?.Trim().ToUpper();
				if (!string.IsNullOrEmpty(code) && uniqueCodes.Add(code))
				{
					var (shortName, _) = item;
					reps.Add((shortName, code, 0m));
				}
			}
			if (uniqueCodes.Add("SUSPENCE"))
			{
				reps.Add(("Suspence", "SUSPENCE", 0m));
			}
			foreach (var a in await connection2.QueryAsync<(string, DateTime?, string)>("\r\n            WITH UserHierarchyPaths AS (\r\n                SELECT \r\n                    ID AS StartUserID,\r\n                    ID AS CurrentUserID,\r\n                    Role AS CurrentRole,\r\n                    IsSubRep,\r\n                    0 AS Level\r\n                FROM dbo.PWords\r\n                \r\n                UNION ALL\r\n                \r\n                SELECT \r\n                    uhp.StartUserID,\r\n                    parent.ID AS CurrentUserID,\r\n                    parent.Role AS CurrentRole,\r\n                    parent.IsSubRep,\r\n                    uhp.Level + 1 AS Level\r\n                FROM UserHierarchyPaths uhp\r\n                INNER JOIN dbo.UserHierarchy uh ON uhp.CurrentUserID = uh.ChildID\r\n                INNER JOIN dbo.PWords parent ON uh.ParentID = parent.ID\r\n                WHERE (uhp.CurrentRole <> 'Rep' OR ISNULL(uhp.IsSubRep, 0) = 1) AND uhp.Level < 10\r\n            ),\r\n            HierarchyMap AS (\r\n                SELECT \r\n                    StartUserID,\r\n                    MAX(CASE WHEN CurrentRole = 'Rep' AND ISNULL(IsSubRep, 0) = 0 THEN CurrentUserID END) AS RepInternalID\r\n                FROM UserHierarchyPaths\r\n                GROUP BY StartUserID\r\n            )\r\n            SELECT \r\n                pw.ID,\r\n                pw.CreatedDate,\r\n                repInfo.RepCode AS RepCode\r\n            FROM dbo.PWords pw\r\n            LEFT JOIN HierarchyMap hm ON pw.ID = hm.StartUserID\r\n            LEFT JOIN dbo.PWords repInfo ON hm.RepInternalID = repInfo.ID\r\n            WHERE pw.Role = 'Dealer' AND pw.CreatedDate >= @StartDate AND (@EndDate IS NULL OR pw.CreatedDate < @EndDate)", new
			{
				StartDate = startDate,
				EndDate = (queryForNullMonthEnd ? ((DateTime?)null) : new DateTime?(endDate.Date.AddDays(1.0)))
			}))
			{
				newAccounts.Add((a.Item1, a.Item2, string.IsNullOrEmpty(a.Item3) ? "SUSSPENCE" : a.Item3.Trim().ToUpper()));
			}
		}
		List<ConcludedDealsReportRow> concludedDeals = allApplications.Where((ConcludedDealsReportRow concludedDealsReportRow) => concludedDealsReportRow.Appr_Decl == "A" && concludedDealsReportRow.Authno.HasValue && concludedDealsReportRow.Authno > 0.0).ToList();
		allApplications.Where((ConcludedDealsReportRow concludedDealsReportRow) => concludedDealsReportRow.Appr_Decl == "A" && (!concludedDealsReportRow.Authno.HasValue || concludedDealsReportRow.Authno == 0.0)).ToList();
		IEnumerable<string> dataRepCodes = (from row in allApplications
			select GetRepMappedCode(row) into value
			where !string.IsNullOrEmpty(value)
			select value).Distinct();
		IEnumerable<string> targetRepCodes = allTargets.Select((RepTargetDto t) => t.RepCode).Distinct();
		List<string> additionalRepCodes = (from b in dataRepCodes.Union(targetRepCodes)
			where !reps.Any<(string, string, decimal)>(((string Name, string Code, decimal DefaultTarget) tuple3) => string.Equals(tuple3.Code, b, StringComparison.OrdinalIgnoreCase))
			select b).ToList();
		foreach (string code2 in additionalRepCodes)
		{
			string name = allApplications.FirstOrDefault((ConcludedDealsReportRow concludedDealsReportRow) => string.Equals(concludedDealsReportRow.RepCode, code2, StringComparison.OrdinalIgnoreCase))?.RepName;
			if (string.IsNullOrEmpty(name))
			{
				name = code2;
			}
			reps.Add((GetRepShortName(code2, name), code2, 0m));
		}
		using XLWorkbook workbook = new XLWorkbook();
		IXLWorksheet worksheet = workbook.Worksheets.Add("Concluded Deals");
		worksheet.PageSetup.PageOrientation = XLPageOrientation.Landscape;
		int colCount = reps.Count;
		string lastColLetter = GetExcelColumnName(5 + colCount - 1);
		IXLCell titleCell = worksheet.Cell("A1");
		titleCell.Value = "CONCLUDED DEALS by Sales Reps " + $"as at {new DateTime(targetYear, targetMonth, 1):MMM-yyyy}";
		worksheet.Range(1, 1, 1, 5 + colCount - 1).Merge();
		titleCell.Style.Font.Bold = true;
		titleCell.Style.Font.FontSize = 16.0;
		titleCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
		worksheet.Cell("B3").Value = "TARGETS";
		worksheet.Range("B3:C3").Merge();
		worksheet.Range("B3:C3").Style.Font.Bold = true;
		worksheet.Range("B3:C3").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
		worksheet.Range("B3:C3").Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		worksheet.Range("B3:C3").Style.Border.InsideBorder = XLBorderStyleValues.Thin;
		worksheet.Cell("D3").FormulaA1 = "=SUM(E3:" + lastColLetter + "3)";
		worksheet.Cell("D3").Style.Font.Bold = true;
		worksheet.Cell("D3").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
		worksheet.Cell("D3").Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		worksheet.Cell("D3").Style.NumberFormat.Format = "#,##0";
		for (int c = 0; c < colCount; c++)
		{
			int colIdx = 5 + c;
			(string Name, string Code, decimal DefaultTarget) rep = reps[c];
			decimal targetVal = allTargets.FirstOrDefault((RepTargetDto t) => string.Equals(t.RepCode, rep.Code, StringComparison.OrdinalIgnoreCase))?.Value ?? rep.DefaultTarget;
			IXLCell cell = worksheet.Cell(3, colIdx);
			cell.Value = targetVal;
			cell.Style.Font.Bold = true;
			cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
			cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
			cell.Style.NumberFormat.Format = "#,##0";
		}
		worksheet.Range("B4:C4").Merge();
		worksheet.Range("B4:C4").Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		worksheet.Range("B4:C4").Style.Border.InsideBorder = XLBorderStyleValues.Thin;
		int totalRow = 7 + businessDays.Count;
		worksheet.Cell("D4").FormulaA1 = $"=D{totalRow}/D3";
		worksheet.Cell("D4").Style.Font.Bold = true;
		worksheet.Cell("D4").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
		worksheet.Cell("D4").Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		worksheet.Cell("D4").Style.NumberFormat.Format = "0%";
		for (int c2 = 0; c2 < colCount; c2++)
		{
			int colIdx2 = 5 + c2;
			string colLetter = GetExcelColumnName(colIdx2);
			IXLCell cell2 = worksheet.Cell(4, colIdx2);
			cell2.FormulaA1 = $"=IF({colLetter}3>0, {colLetter}{totalRow}/{colLetter}3, 0)";
			cell2.Style.Font.Bold = true;
			cell2.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
			cell2.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
			cell2.Style.NumberFormat.Format = "0%";
		}
		worksheet.Cell("A5").Value = "Date";
		worksheet.Cell("A5").Style.Font.Bold = true;
		worksheet.Cell("A5").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
		worksheet.Cell("A5").Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		worksheet.Cell("B5").Value = "COMPANY";
		worksheet.Range("B5:D5").Merge();
		worksheet.Range("B5:D5").Style.Font.Bold = true;
		worksheet.Range("B5:D5").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
		worksheet.Range("B5:D5").Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		worksheet.Range("B5:D5").Style.Border.InsideBorder = XLBorderStyleValues.Thin;
		for (int c3 = 0; c3 < colCount; c3++)
		{
			int colIdx3 = 5 + c3;
			IXLCell cell3 = worksheet.Cell(5, colIdx3);
			cell3.Value = reps[c3].Name;
			cell3.Style.Font.Bold = true;
			cell3.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
			cell3.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		}
		worksheet.Cell("A6").Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		worksheet.Cell("B6").Value = "PrSum";
		worksheet.Cell("B6").Style.Font.Bold = true;
		worksheet.Cell("B6").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
		worksheet.Cell("B6").Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		worksheet.Cell("C6").Value = "Total";
		worksheet.Cell("C6").Style.Font.Bold = true;
		worksheet.Cell("C6").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
		worksheet.Cell("C6").Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		worksheet.Cell("D6").Value = "GP";
		worksheet.Cell("D6").Style.Font.Bold = true;
		worksheet.Cell("D6").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
		worksheet.Cell("D6").Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		for (int c4 = 0; c4 < colCount; c4++)
		{
			int colIdx4 = 5 + c4;
			IXLCell cell4 = worksheet.Cell(6, colIdx4);
			cell4.Value = reps[c4].Code;
			cell4.Style.Font.Bold = true;
			cell4.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
			cell4.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		}
		for (int i = 0; i < businessDays.Count; i++)
		{
			int r = 7 + i;
			DateTime day = businessDays[i];
			worksheet.Cell(r, 1).Value = day.ToString("dd-MMM");
			worksheet.Cell(r, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
			worksheet.Cell(r, 1).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
			List<ConcludedDealsReportRow> dayDeals = concludedDeals.Where((ConcludedDealsReportRow d) => GetDealDate(d) == day.Date).ToList();
			worksheet.Cell(r, 2).Value = dayDeals.Sum((ConcludedDealsReportRow d) => d.FinalLoanAmount ?? d.AgreedLoanAmount.GetValueOrDefault());
			worksheet.Cell(r, 2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
			worksheet.Cell(r, 2).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
			worksheet.Cell(r, 2).Style.NumberFormat.Format = "#,##0";
			worksheet.Cell(r, 3).Value = dayDeals.Sum((ConcludedDealsReportRow d) => GetDealTotalRepayment(d));
			worksheet.Cell(r, 3).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
			worksheet.Cell(r, 3).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
			worksheet.Cell(r, 3).Style.NumberFormat.Format = "#,##0";
			worksheet.Cell(r, 4).FormulaA1 = $"=SUM(E{r}:{lastColLetter}{r})";
			worksheet.Cell(r, 4).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
			worksheet.Cell(r, 4).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
			worksheet.Cell(r, 4).Style.NumberFormat.Format = "#,##0";
			for (int c5 = 0; c5 < colCount; c5++)
			{
				int colIdx5 = 5 + c5;
				(string Name, string Code, decimal DefaultTarget) rep2 = reps[c5];
				decimal repGP = dayDeals.Where((ConcludedDealsReportRow d) => string.Equals(GetRepMappedCode(d), rep2.Code, StringComparison.OrdinalIgnoreCase)).Sum((ConcludedDealsReportRow d) => GetDealGP(d, gpCap));
				IXLCell cell5 = worksheet.Cell(r, colIdx5);
				if (repGP > 0m)
				{
					cell5.Value = repGP;
				}
				cell5.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
				cell5.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
				cell5.Style.NumberFormat.Format = "#,##0";
			}
		}
		worksheet.Cell(totalRow, 1).Value = "Grand Total";
		worksheet.Cell(totalRow, 1).Style.Font.Bold = true;
		worksheet.Cell(totalRow, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
		worksheet.Cell(totalRow, 1).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		worksheet.Cell(totalRow, 2).FormulaA1 = $"=SUM(B7:B{totalRow - 1})";
		worksheet.Cell(totalRow, 2).Style.Font.Bold = true;
		worksheet.Cell(totalRow, 2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
		worksheet.Cell(totalRow, 2).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		worksheet.Cell(totalRow, 2).Style.NumberFormat.Format = "#,##0";
		worksheet.Cell(totalRow, 3).FormulaA1 = $"=SUM(C7:C{totalRow - 1})";
		worksheet.Cell(totalRow, 3).Style.Font.Bold = true;
		worksheet.Cell(totalRow, 3).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
		worksheet.Cell(totalRow, 3).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		worksheet.Cell(totalRow, 3).Style.NumberFormat.Format = "#,##0";
		worksheet.Cell(totalRow, 4).FormulaA1 = $"=SUM(D7:D{totalRow - 1})";
		worksheet.Cell(totalRow, 4).Style.Font.Bold = true;
		worksheet.Cell(totalRow, 4).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
		worksheet.Cell(totalRow, 4).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		worksheet.Cell(totalRow, 4).Style.NumberFormat.Format = "#,##0";
		for (int c6 = 0; c6 < colCount; c6++)
		{
			int colIdx6 = 5 + c6;
			string colLetter2 = GetExcelColumnName(colIdx6);
			IXLCell cell6 = worksheet.Cell(totalRow, colIdx6);
			cell6.FormulaA1 = $"=SUM({colLetter2}7:{colLetter2}{totalRow - 1})";
			cell6.Style.Font.Bold = true;
			cell6.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
			cell6.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
			cell6.Style.NumberFormat.Format = "#,##0";
		}
		int rOther = totalRow + 3;
		worksheet.Cell(rOther, 1).Value = "Other";
		worksheet.Cell(rOther, 1).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		int otherCount = concludedDeals.Count((ConcludedDealsReportRow d) => d.DealerType != "H");
		worksheet.Cell(rOther, 3).Value = otherCount;
		worksheet.Cell(rOther, 3).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
		worksheet.Cell(rOther, 3).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		worksheet.Cell(rOther, 2).FormulaA1 = $"=C{rOther}/(C{rOther}+C{rOther + 1})";
		worksheet.Cell(rOther, 2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
		worksheet.Cell(rOther, 2).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		worksheet.Cell(rOther, 2).Style.NumberFormat.Format = "0%";
		int rDevelop = totalRow + 4;
		worksheet.Cell(rDevelop, 1).Value = "Develop";
		worksheet.Cell(rDevelop, 1).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		int developCount = concludedDeals.Count((ConcludedDealsReportRow d) => d.DealerType == "H");
		worksheet.Cell(rDevelop, 3).Value = developCount;
		worksheet.Cell(rDevelop, 3).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
		worksheet.Cell(rDevelop, 3).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		worksheet.Cell(rDevelop, 2).FormulaA1 = $"=C{rDevelop}/(C{rOther}+C{rDevelop})";
		worksheet.Cell(rDevelop, 2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
		worksheet.Cell(rDevelop, 2).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		worksheet.Cell(rDevelop, 2).Style.NumberFormat.Format = "0%";
		int rConcluded = totalRow + 5;
		worksheet.Cell(rConcluded, 1).Value = "Number of Concluded Deals";
		worksheet.Cell(rConcluded, 1).Style.Font.Bold = true;
		worksheet.Range(rConcluded, 1, rConcluded, 3).Merge();
		worksheet.Range(rConcluded, 1, rConcluded, 3).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		worksheet.Cell(rConcluded, 4).FormulaA1 = $"=SUM(E{rConcluded}:{lastColLetter}{rConcluded})";
		worksheet.Cell(rConcluded, 4).Style.Font.Bold = true;
		worksheet.Cell(rConcluded, 4).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
		worksheet.Cell(rConcluded, 4).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		for (int c7 = 0; c7 < colCount; c7++)
		{
			int colIdx7 = 5 + c7;
			(string Name, string Code, decimal DefaultTarget) rep3 = reps[c7];
			int count = concludedDeals.Count((ConcludedDealsReportRow d) => string.Equals(GetRepMappedCode(d), rep3.Code, StringComparison.OrdinalIgnoreCase));
			IXLCell cell7 = worksheet.Cell(rConcluded, colIdx7);
			cell7.Value = count;
			cell7.Style.Font.Bold = true;
			cell7.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
			cell7.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		}
		int rGPPrSum = totalRow + 6;
		worksheet.Cell(rGPPrSum, 1).FormulaA1 = $"=D{totalRow}/B{totalRow}";
		worksheet.Cell(rGPPrSum, 1).Style.Font.Bold = true;
		worksheet.Cell(rGPPrSum, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
		worksheet.Cell(rGPPrSum, 1).Style.NumberFormat.Format = "0%";
		worksheet.Range(rGPPrSum, 1, rGPPrSum, 3).Merge();
		worksheet.Range(rGPPrSum, 1, rGPPrSum, 3).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		worksheet.Cell(rGPPrSum, 4).Value = "GP / PrSum";
		worksheet.Cell(rGPPrSum, 4).Style.Font.Bold = true;
		worksheet.Cell(rGPPrSum, 4).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		int rNewDealers = totalRow + 8;
		worksheet.Cell(rNewDealers, 1).Value = "New Dealers signed up";
		worksheet.Cell(rNewDealers, 1).Style.Font.Bold = true;
		worksheet.Cell(rNewDealers, 1).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		worksheet.Range(rNewDealers, 1, rNewDealers, 3).Merge();
		worksheet.Range(rNewDealers, 1, rNewDealers, 3).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		worksheet.Cell(rNewDealers, 4).FormulaA1 = $"=SUM(E{rNewDealers}:{lastColLetter}{rNewDealers})";
		worksheet.Cell(rNewDealers, 4).Style.Font.Bold = true;
		worksheet.Cell(rNewDealers, 4).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
		worksheet.Cell(rNewDealers, 4).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		for (int c8 = 0; c8 < colCount; c8++)
		{
			int colIdx8 = 5 + c8;
			(string Name, string Code, decimal DefaultTarget) rep4 = reps[c8];
			int newDealersCount = newAccounts.Count<(string, DateTime?, string)>(((string ID, DateTime? CreatedDate, string RepCode) tuple3) => string.Equals(tuple3.RepCode, rep4.Code, StringComparison.OrdinalIgnoreCase));
			IXLCell cell8 = worksheet.Cell(rNewDealers, colIdx8);
			cell8.Value = newDealersCount;
			cell8.Style.Font.Bold = true;
			cell8.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
			cell8.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		}
		int rAppsHeader = totalRow + 10;
		worksheet.Cell(rAppsHeader, 1).Value = "Apps-Current Month";
		worksheet.Cell(rAppsHeader, 1).Style.Font.Bold = true;
		worksheet.Cell(rAppsHeader, 1).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		worksheet.Cell(rAppsHeader, 2).Value = "Deals to Apps";
		worksheet.Cell(rAppsHeader, 2).Style.Font.Bold = true;
		worksheet.Cell(rAppsHeader, 2).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		worksheet.Cell(rAppsHeader, 3).FormulaA1 = $"=D{rConcluded}/D{rAppsHeader + 1}";
		worksheet.Cell(rAppsHeader, 3).Style.Font.Bold = true;
		worksheet.Cell(rAppsHeader, 3).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
		worksheet.Cell(rAppsHeader, 3).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		worksheet.Cell(rAppsHeader, 3).Style.NumberFormat.Format = "0%";
		int rSubmitted = totalRow + 11;
		worksheet.Cell(rSubmitted, 1).Value = "Applications Submitted";
		worksheet.Cell(rSubmitted, 1).Style.Font.Bold = true;
		worksheet.Cell(rSubmitted, 1).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		worksheet.Range(rSubmitted, 1, rSubmitted, 3).Merge();
		worksheet.Range(rSubmitted, 1, rSubmitted, 3).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		worksheet.Cell(rSubmitted, 4).FormulaA1 = $"=SUM(E{rSubmitted}:{lastColLetter}{rSubmitted})";
		worksheet.Cell(rSubmitted, 4).Style.Font.Bold = true;
		worksheet.Cell(rSubmitted, 4).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
		worksheet.Cell(rSubmitted, 4).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		for (int c9 = 0; c9 < colCount; c9++)
		{
			int colIdx9 = 5 + c9;
			(string Name, string Code, decimal DefaultTarget) rep5 = reps[c9];
			int cnt = allApplications.Count((ConcludedDealsReportRow d) => string.Equals(GetRepMappedCode(d), rep5.Code, StringComparison.OrdinalIgnoreCase) && d.DateApplyed >= startDate && (queryForNullMonthEnd || d.DateApplyed < endDate.Date.AddDays(1.0)));
			IXLCell cell9 = worksheet.Cell(rSubmitted, colIdx9);
			cell9.Value = cnt;
			cell9.Style.Font.Bold = true;
			cell9.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
			cell9.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		}
		int rDeclined = totalRow + 12;
		worksheet.Cell(rDeclined, 1).Value = "Declined";
		worksheet.Cell(rDeclined, 1).Style.Font.Bold = true;
		worksheet.Cell(rDeclined, 1).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		worksheet.Range(rDeclined, 1, rDeclined, 3).Merge();
		worksheet.Range(rDeclined, 1, rDeclined, 3).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		worksheet.Cell(rDeclined, 4).FormulaA1 = $"=SUM(E{rDeclined}:{lastColLetter}{rDeclined})";
		worksheet.Cell(rDeclined, 4).Style.Font.Bold = true;
		worksheet.Cell(rDeclined, 4).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
		worksheet.Cell(rDeclined, 4).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		for (int c10 = 0; c10 < colCount; c10++)
		{
			int colIdx10 = 5 + c10;
			(string Name, string Code, decimal DefaultTarget) rep6 = reps[c10];
			int cnt2 = allApplications.Count((ConcludedDealsReportRow d) => d.Appr_Decl == "D" && string.Equals(GetRepMappedCode(d), rep6.Code, StringComparison.OrdinalIgnoreCase) && d.DateApplyed >= startDate && (queryForNullMonthEnd || d.DateApplyed < endDate.Date.AddDays(1.0)));
			IXLCell cell10 = worksheet.Cell(rDeclined, colIdx10);
			cell10.Value = cnt2;
			cell10.Style.Font.Bold = true;
			cell10.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
			cell10.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		}
		int rPending = totalRow + 13;
		worksheet.Cell(rPending, 1).Value = "Pending Applications";
		worksheet.Cell(rPending, 1).Style.Font.Bold = true;
		worksheet.Cell(rPending, 1).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		worksheet.Cell(rPending, 2).Value = "Cur.Mth";
		worksheet.Cell(rPending, 2).Style.Font.Bold = true;
		worksheet.Cell(rPending, 2).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		worksheet.Cell(rPending, 3).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		worksheet.Cell(rPending, 4).FormulaA1 = $"=SUM(E{rPending}:{lastColLetter}{rPending})";
		worksheet.Cell(rPending, 4).Style.Font.Bold = true;
		worksheet.Cell(rPending, 4).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
		worksheet.Cell(rPending, 4).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		for (int c11 = 0; c11 < colCount; c11++)
		{
			int colIdx11 = 5 + c11;
			(string Name, string Code, decimal DefaultTarget) rep7 = reps[c11];
			int cnt3 = allApplications.Count((ConcludedDealsReportRow d) => (string.IsNullOrEmpty(d.Appr_Decl) || d.Appr_Decl == " ") && string.Equals(GetRepMappedCode(d), rep7.Code, StringComparison.OrdinalIgnoreCase) && d.DateApplyed >= startDate && (queryForNullMonthEnd || d.DateApplyed < endDate.Date.AddDays(1.0)));
			IXLCell cell11 = worksheet.Cell(rPending, colIdx11);
			cell11.Value = cnt3;
			cell11.Style.Font.Bold = true;
			cell11.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
			cell11.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		}
		int rTotalPending = totalRow + 14;
		worksheet.Cell(rTotalPending, 2).Value = "Actual";
		worksheet.Cell(rTotalPending, 2).Style.Font.Bold = true;
		worksheet.Cell(rTotalPending, 2).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		worksheet.Cell(rTotalPending, 3).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		worksheet.Cell(rTotalPending, 4).FormulaA1 = $"=SUM(E{rTotalPending}:{lastColLetter}{rTotalPending})";
		worksheet.Cell(rTotalPending, 4).Style.Font.Bold = true;
		worksheet.Cell(rTotalPending, 4).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
		worksheet.Cell(rTotalPending, 4).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		for (int c12 = 0; c12 < colCount; c12++)
		{
			int colIdx12 = 5 + c12;
			(string Name, string Code, decimal DefaultTarget) rep8 = reps[c12];
			int cnt4 = allApplications.Count((ConcludedDealsReportRow d) => (string.IsNullOrEmpty(d.Appr_Decl) || d.Appr_Decl == " ") && string.Equals(GetRepMappedCode(d), rep8.Code, StringComparison.OrdinalIgnoreCase) && (queryForNullMonthEnd || d.DateApplyed < endDate.Date.AddDays(1.0)));
			IXLCell cell12 = worksheet.Cell(rTotalPending, colIdx12);
			cell12.Value = cnt4;
			cell12.Style.Font.Bold = true;
			cell12.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
			cell12.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		}
		int rAuthorised = totalRow + 15;
		worksheet.Cell(rAuthorised, 1).Value = "Authorised App.s";
		worksheet.Cell(rAuthorised, 1).Style.Font.Bold = true;
		worksheet.Range(rAuthorised, 1, rAuthorised, 3).Merge();
		worksheet.Range(rAuthorised, 1, rAuthorised, 3).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		worksheet.Cell(rAuthorised, 4).FormulaA1 = $"=SUM(E{rAuthorised}:{lastColLetter}{rAuthorised})";
		worksheet.Cell(rAuthorised, 4).Style.Font.Bold = true;
		worksheet.Cell(rAuthorised, 4).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
		worksheet.Cell(rAuthorised, 4).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		for (int c13 = 0; c13 < colCount; c13++)
		{
			int colIdx13 = 5 + c13;
			(string Name, string Code, decimal DefaultTarget) rep9 = reps[c13];
			int approvedCount = allApplications.Count((ConcludedDealsReportRow d) => d.Appr_Decl == "A" && string.Equals(GetRepMappedCode(d), rep9.Code, StringComparison.OrdinalIgnoreCase) && d.DateApplyed >= startDate && (queryForNullMonthEnd || d.DateApplyed < endDate.Date.AddDays(1.0)));
			int concludedCount = concludedDeals.Count((ConcludedDealsReportRow d) => string.Equals(GetRepMappedCode(d), rep9.Code, StringComparison.OrdinalIgnoreCase));
			int cnt5 = Math.Min(approvedCount, concludedCount);
			IXLCell cell13 = worksheet.Cell(rAuthorised, colIdx13);
			cell13.Value = cnt5;
			cell13.Style.Font.Bold = true;
			cell13.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
			cell13.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		}
		int rSuccess = totalRow + 16;
		worksheet.Cell(rSuccess, 1).Value = "Success %";
		worksheet.Cell(rSuccess, 1).Style.Font.Bold = true;
		worksheet.Cell(rSuccess, 1).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		worksheet.Range(rSuccess, 1, rSuccess, 3).Merge();
		worksheet.Range(rSuccess, 1, rSuccess, 3).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		worksheet.Cell(rSuccess, 4).FormulaA1 = $"=IF(D{rSubmitted}>0, D{rAuthorised}/D{rSubmitted}, 0)";
		worksheet.Cell(rSuccess, 4).Style.Font.Bold = true;
		worksheet.Cell(rSuccess, 4).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
		worksheet.Cell(rSuccess, 4).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		worksheet.Cell(rSuccess, 4).Style.NumberFormat.Format = "0%";
		for (int c14 = 0; c14 < colCount; c14++)
		{
			int colIdx14 = 5 + c14;
			string colLetter3 = GetExcelColumnName(colIdx14);
			IXLCell cell14 = worksheet.Cell(rSuccess, colIdx14);
			cell14.FormulaA1 = $"=IF({colLetter3}{rSubmitted}>0, {colLetter3}{rAuthorised}/{colLetter3}{rSubmitted}, 0)";
			cell14.Style.Font.Bold = true;
			cell14.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
			cell14.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
			cell14.Style.NumberFormat.Format = "0%";
		}
		worksheet.Columns().AdjustToContents();
		IXLWorksheet workingsSheet = workbook.Worksheets.Add("Workings");
		workingsSheet.PageSetup.PageOrientation = XLPageOrientation.Landscape;
		string[] headers = new string[15] { "Application ID", "Dealer Code", "Date Applied", "Approved Date", "Status", "Auth No", "Term", "Interest Rate", "Loan Amount", "Capped Loan Amount", "Installment", "Total Deal Value", "GP Amount", "Resolved Rep Code", "Resolved Rep Name" };
		for (int h3 = 0; h3 < headers.Length; h3++)
		{
			IXLCell cell15 = workingsSheet.Cell(1, h3 + 1);
			cell15.Value = headers[h3];
			cell15.Style.Font.Bold = true;
			cell15.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
			cell15.Style.Fill.BackgroundColor = XLColor.FromHtml("#1F4E78");
			cell15.Style.Font.FontColor = XLColor.White;
			cell15.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		}
		int wRow = 2;
		foreach (ConcludedDealsReportRow app in allApplications)
		{
			workingsSheet.Cell(wRow, 1).Value = app.ApplicationID;
			workingsSheet.Cell(wRow, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
			workingsSheet.Cell(wRow, 1).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
			workingsSheet.Cell(wRow, 2).Value = app.DealerCode;
			workingsSheet.Cell(wRow, 2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
			workingsSheet.Cell(wRow, 2).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
			workingsSheet.Cell(wRow, 3).Value = app.DateApplyed.ToString("yyyy-MM-dd HH:mm:ss");
			workingsSheet.Cell(wRow, 3).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
			workingsSheet.Cell(wRow, 3).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
			workingsSheet.Cell(wRow, 4).Value = app.ApprovedDatetime?.ToString("yyyy-MM-dd HH:mm:ss") ?? "";
			workingsSheet.Cell(wRow, 4).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
			workingsSheet.Cell(wRow, 4).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
			workingsSheet.Cell(wRow, 5).Value = app.Appr_Decl;
			workingsSheet.Cell(wRow, 5).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
			workingsSheet.Cell(wRow, 5).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
			workingsSheet.Cell(wRow, 6).Value = app.Authno.GetValueOrDefault();
			workingsSheet.Cell(wRow, 6).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
			workingsSheet.Cell(wRow, 6).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;

			// Term
			workingsSheet.Cell(wRow, 7).Value = app.FinalTerm.GetValueOrDefault();
			workingsSheet.Cell(wRow, 7).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
			workingsSheet.Cell(wRow, 7).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;

			// Interest Rate
			workingsSheet.Cell(wRow, 8).Value = app.IntrestRate;
			workingsSheet.Cell(wRow, 8).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
			workingsSheet.Cell(wRow, 8).Style.NumberFormat.Format = "0.00%";
			workingsSheet.Cell(wRow, 8).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
			
			// Loan Amount
			workingsSheet.Cell(wRow, 9).Value = app.FinalLoanAmount.GetValueOrDefault();
			workingsSheet.Cell(wRow, 9).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
			workingsSheet.Cell(wRow, 9).Style.NumberFormat.Format = "#,##0";
			workingsSheet.Cell(wRow, 9).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;

			// Capped Loan Amount
			workingsSheet.Cell(wRow, 10).Value = app.AgreedLoanAmount.GetValueOrDefault() > 0 ? app.AgreedLoanAmount.GetValueOrDefault() : app.FinalLoanAmount.GetValueOrDefault();
			workingsSheet.Cell(wRow, 10).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
			workingsSheet.Cell(wRow, 10).Style.NumberFormat.Format = "#,##0";
			workingsSheet.Cell(wRow, 10).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;

			// Installment
			workingsSheet.Cell(wRow, 11).Value = app.FinalInstallment.GetValueOrDefault();
			workingsSheet.Cell(wRow, 11).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
			workingsSheet.Cell(wRow, 11).Style.NumberFormat.Format = "#,##0";
			workingsSheet.Cell(wRow, 11).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;

			// Total Deal Value
			workingsSheet.Cell(wRow, 12).Value = GetDealTotalRepayment(app);
			workingsSheet.Cell(wRow, 12).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
			workingsSheet.Cell(wRow, 12).Style.NumberFormat.Format = "#,##0";
			workingsSheet.Cell(wRow, 12).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
			
			// GP Amount
			bool isConcluded = app.Appr_Decl == "A" && app.Authno.HasValue && app.Authno.Value > 0;
			workingsSheet.Cell(wRow, 13).Value = isConcluded ? GetDealGP(app, gpCap) : 0m;
			workingsSheet.Cell(wRow, 13).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
			workingsSheet.Cell(wRow, 13).Style.NumberFormat.Format = "#,##0";
			workingsSheet.Cell(wRow, 13).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;

			string mappedRepCode = GetRepMappedCode(app);
			workingsSheet.Cell(wRow, 14).Value = mappedRepCode;
			workingsSheet.Cell(wRow, 14).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
			workingsSheet.Cell(wRow, 14).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
			(string Name, string Code, decimal DefaultTarget) foundRep = reps.FirstOrDefault<(string, string, decimal)>(((string Name, string Code, decimal DefaultTarget) tuple3) => string.Equals(tuple3.Code, mappedRepCode, StringComparison.OrdinalIgnoreCase));
			object obj;
			if (string.IsNullOrEmpty(foundRep.Code))
			{
				obj = app.RepName ?? "";
			}
			else
			{
				(obj, _, _) = foundRep;
			}
			string mappedRepName = (string)obj;
			workingsSheet.Cell(wRow, 15).Value = mappedRepName;
			workingsSheet.Cell(wRow, 15).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
			workingsSheet.Cell(wRow, 15).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
			wRow++;
		}
		workingsSheet.Columns().AdjustToContents();
		workbook.RecalculateAllFormulas();
		using MemoryStream stream = new MemoryStream();
		workbook.SaveAs(stream);
		return stream.ToArray();
	}

	private string GetRepMappedCode(ConcludedDealsReportRow row)
	{
		string repCode = row.RepCode;
		if (string.IsNullOrEmpty(repCode))
		{
			return "SUSPENCE";
		}
		return repCode.Trim().ToUpper();
	}

	private string GetRepShortName(string repCode, string fullName)
	{
		if (string.IsNullOrEmpty(repCode))
		{
			return fullName ?? "";
		}
		switch (repCode.Trim().ToUpper())
		{
		case "SLS1":
			return "GREG";
		case "SLS3":
			return "MATT";
		case "S017":
			return "ROWNA";
		case "S015":
			return "NOMFA";
		case "S018":
			return "DELI";
		case "SL19":
			return "UNATHI";
		case "SLS7":
			return "Penelope";
		case "SLS0":
			return "JABU";
		case "SLS5":
			return "SLS5";
		case "FACTORIES":
			return "Factories";
		case "ON-LINE":
			return "ON-LINE";
		case "SUSSPENCE":
			return "Susspence";
		default:
		{
			if (string.IsNullOrEmpty(fullName))
			{
				return repCode;
			}
			string text = fullName.Split(' ')[0];
			return text.ToUpper();
		}
		}
	}

	private DateTime GetDealDate(ConcludedDealsReportRow row)
	{
		return row.ApprovedDatetime.HasValue ? row.ApprovedDatetime.Value.Date : row.DateApplyed.Date;
	}

	private decimal GetDealTotalRepayment(ConcludedDealsReportRow row)
	{
		return SharedModels.Classes.LoanCalculator.GetDealTotalValue(
			row.FinalLoanAmount.GetValueOrDefault(),
			row.IntrestRate.GetValueOrDefault(),
			row.FinalTerm.GetValueOrDefault(),
			row.FinalInstallment.GetValueOrDefault()
		);
	}

	private decimal GetDealGP(ConcludedDealsReportRow row, decimal? gpCap = null)
	{
		decimal loanAmount = row.FinalLoanAmount.GetValueOrDefault();
		if (gpCap.HasValue && gpCap.Value > 0m && loanAmount > gpCap.Value)
		{
			loanAmount = gpCap.Value;
		}

		double num2 = (double)loanAmount;
		double num3 = (double)row.IntrestRate.GetValueOrDefault();
		decimal num4 = default(decimal);
		if (num2 > 0.0)
		{
			if (num3 > 30.0)
			{
				num4 = Convert.ToDecimal(550.0 + (num2 - 1000.0) * 0.1);
				if (num4 > 2600m)
				{
					num4 = 2600m;
				}
			}
			else
			{
				num4 = Convert.ToDecimal(165.0 + (num2 - 1000.0) * 0.1);
				if (num4 > 1050m)
				{
					num4 = 1050m;
				}
			}
		}
		if (num4 < 0m)
		{
			num4 = default(decimal);
		}
		decimal num5 = num4 * 0.15m;
		int num6 = row.FinalTerm.GetValueOrDefault();
		decimal num7 = 9m * (decimal)num6;
		decimal num8 = 60 * num6;
		decimal num9 = Convert.ToDecimal(CalculateCumulativeInterest(Convert.ToDouble(loanAmount + num4 + num5), Convert.ToDouble(row.IntrestRate / (decimal?)100), Convert.ToInt32(row.FinalTerm)));
		decimal num10 = num5 + num7;
		decimal num = num4 + num9 + num8;
		return num;
	}

	public static double CalculateCumulativeInterest(double principal, double annualRate, int totalMonths)
	{
		double num = annualRate / 12.0;
		double num2 = principal * num / (1.0 - Math.Pow(1.0 + num, -totalMonths));
		double num3 = principal;
		double num4 = 0.0;
		for (int i = 1; i <= totalMonths; i++)
		{
			double num5 = Math.Round(num3 * num, 2, MidpointRounding.AwayFromZero);
			double num6 = num2 - num5;
			num4 += num5;
			num3 -= num6;
		}
		return Math.Round(num4, 2, MidpointRounding.AwayFromZero);
	}

	private string GetExcelColumnName(int columnNumber)
	{
		int num = columnNumber;
		string text = string.Empty;
		while (num > 0)
		{
			int num2 = (num - 1) % 26;
			text = Convert.ToChar(65 + num2) + text;
			num = (num - num2) / 26;
		}
		return text;
	}

	private HashSet<DateTime> GetSouthAfricanPublicHolidays(int year)
	{
		HashSet<DateTime> hashSet = new HashSet<DateTime>
		{
			new DateTime(year, 1, 1),
			new DateTime(year, 3, 21),
			new DateTime(year, 4, 27),
			new DateTime(year, 5, 1),
			new DateTime(year, 6, 16),
			new DateTime(year, 8, 9),
			new DateTime(year, 9, 24),
			new DateTime(year, 12, 16),
			new DateTime(year, 12, 25),
			new DateTime(year, 12, 26)
		};
		if (new DateTime(year, 8, 9).DayOfWeek == DayOfWeek.Sunday)
		{
			hashSet.Add(new DateTime(year, 8, 10));
		}
		int num = year % 19;
		int num2 = year / 100;
		int num3 = year % 100;
		int num4 = num2 / 4;
		int num5 = num2 % 4;
		int num6 = (num2 + 8) / 25;
		int num7 = (num2 - num6 + 1) / 3;
		int num8 = (19 * num + num2 - num4 - num7 + 15) % 30;
		int num9 = num3 / 4;
		int num10 = num3 % 4;
		int num11 = (32 + 2 * num5 + 2 * num9 - num8 - num10) % 7;
		int num12 = (num + 11 * num8 + 22 * num11) / 451;
		int month = (num8 + num11 - 7 * num12 + 114) / 31;
		int day = (num8 + num11 - 7 * num12 + 114) % 31 + 1;
		DateTime dateTime = new DateTime(year, month, day);
		DateTime item = dateTime.AddDays(-2.0);
		DateTime item2 = dateTime.AddDays(1.0);
		hashSet.Add(item);
		hashSet.Add(item2);
		return hashSet;
	}

	public async Task<byte[]> GenerateRepCommentsPerMonthReportAsync(string monthEndValue)
	{
		string sqlQuery = (await _reportDataService.GetReportConfigAsync("Rep Comments Per Month"))?.ReportQuery ?? string.Empty;
		if (string.IsNullOrEmpty(sqlQuery))
		{
			sqlQuery = "\r\nWITH UserBase AS (\r\n    SELECT\r\n        ID, PName, Email, Role, Platform, RepID, DealerID, ConsultentID, IsSubRep, ContactNo as CellNo, Contact,\r\n        COALESCE(NULLIF(RepID, ''), NULLIF(DealerID, ''), NULLIF(ConsultentID, '')) AS Dealer_Code,\r\n        CASE\r\n            WHEN (RepID IS NOT NULL AND RepID <> '') THEN 'Rep'\r\n            WHEN (DealerID IS NOT NULL AND DealerID <> '') THEN 'Dealer'\r\n            WHEN (ConsultentID IS NOT NULL AND ConsultentID <> '') THEN 'Consultant'\r\n            ELSE 'Admin'\r\n        END AS AccountType,\r\n        isActive\r\n    FROM\r\n        PWords\r\n    WHERE\r\n        (Platform = 'HeroHub') AND isActive = 1\r\n),\r\nHierarchy AS (\r\n    SELECT \r\n        u.ID,\r\n        -- Rep Resolution\r\n        CASE \r\n            WHEN u.AccountType = 'Rep' THEN u.PName\r\n            WHEN u.AccountType = 'Dealer' THEN (SELECT TOP 1 p.PName FROM UserHierarchy h JOIN PWords p ON h.ParentID = p.ID WHERE h.ChildID = u.ID AND p.Role = 'Rep')\r\n            WHEN u.AccountType = 'Consultant' THEN (SELECT TOP 1 gp.PName FROM UserHierarchy h JOIN UserHierarchy gh ON h.ParentID = gh.ChildID JOIN PWords gp ON gh.ParentID = gp.ID WHERE h.ChildID = u.ID AND gp.Role = 'Rep')\r\n            ELSE 'Admin'\r\n        END AS RepName,\r\n        -- Dealer Resolution\r\n        CASE \r\n            WHEN u.AccountType = 'Rep' THEN NULL\r\n            WHEN u.AccountType = 'Dealer' THEN u.PName\r\n            WHEN u.AccountType = 'Consultant' THEN (SELECT TOP 1 p.PName FROM UserHierarchy h JOIN UserHierarchy gh ON h.ParentID = gh.ChildID JOIN PWords gp ON gh.ParentID = gp.ID WHERE h.ChildID = u.ID AND gp.Role = 'Dealer')\r\n            ELSE NULL\r\n        END AS DealerName\r\n    FROM UserBase u\r\n)\r\nSELECT DISTINCT\r\n    u.ID AS UserID,\r\n    u.PName,\r\n    u.Contact AS ContactName,\r\n    u.Role,\r\n    u.Email,\r\n    u.CellNo,\r\n    u.Dealer_Code AS DealerCode,\r\n    (SELECT TOP 1 parent.PName \r\n     FROM UserHierarchy uh_parent \r\n     INNER JOIN PWords parent ON uh_parent.ParentID = parent.ID \r\n     WHERE uh_parent.ChildID = u.ID AND uh_parent.IsActive = 1) AS ParentName,\r\n    h.RepName,\r\n    h.DealerName,\r\n    rc.CommentText AS MonthEndComment\r\n\r\nFROM UserBase u\r\nJOIN Hierarchy h ON u.ID = h.ID\r\nLEFT JOIN RepComments rc ON rc.AccountUserId = u.ID AND rc.MonthEndValue = @Par1\r\nWHERE \r\n    u.Role IN ('Dealer', 'Consultant')\r\nORDER BY h.RepName, h.DealerName, u.PName;";
		}
		clsDatabase _db = new clsDatabase();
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
		ws.Range(1, 1, 1, 11).Merge();
		string[] headers = new string[11] { "User ID", "Name", "Contact Name", "Role", "Email", "Cell No", "Dealer Code", "Parent Name", "Rep Name", "Dealer Name", "Month End Comment" };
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
			ws.Cell(rowIdx, 3).Value = item.ContactName ?? "-";
			ws.Cell(rowIdx, 4).Value = item.Role;
			ws.Cell(rowIdx, 5).Value = item.Email;
			ws.Cell(rowIdx, 6).Value = item.CellNo;
			ws.Cell(rowIdx, 7).Value = item.DealerCode;
			ws.Cell(rowIdx, 8).Value = item.ParentName ?? "-";
			ws.Cell(rowIdx, 9).Value = item.RepName ?? "-";
			ws.Cell(rowIdx, 10).Value = item.DealerName ?? "-";
			ws.Cell(rowIdx, 11).Value = item.MonthEndComment ?? "-";
			ws.Cell(rowIdx, 11).Style.Alignment.WrapText = true;
			for (int col = 1; col <= 11; col++)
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
		clsDatabase _db = new clsDatabase();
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
		string sqlQuery = "\r\nWITH NormalizedPWords AS (\r\n    SELECT \r\n        ID, PName, CellNo, Role, isActive,\r\n        CAST(COALESCE(NULLIF(RepID, ''), NULLIF(DealerID, ''), NULLIF(ConsultentID, '')) AS VARCHAR(50)) AS ActiveCode,\r\n        Contact,\r\n        DealerID,\r\n        ConsultentID\r\n    FROM dbo.PWords\r\n),\r\nUserHierarchyPaths AS (\r\n    SELECT ID AS StartUserID, ID AS CurrentUserID, Role AS CurrentRole, 0 AS Level\r\n    FROM NormalizedPWords\r\n),\r\nUserHierarchyPaths_Recursive AS (\r\n    SELECT ID AS StartUserID, ID AS CurrentUserID, Role AS CurrentRole, 0 AS Level\r\n    FROM NormalizedPWords\r\n    UNION ALL\r\n    SELECT uhp.StartUserID, parent.ID, parent.Role, uhp.Level + 1\r\n    FROM UserHierarchyPaths_Recursive uhp\r\n    INNER JOIN dbo.UserHierarchy uh ON uhp.CurrentUserID = uh.ChildID\r\n    INNER JOIN NormalizedPWords parent ON uh.ParentID = parent.ID\r\n    WHERE uhp.Level < 10\r\n),\r\nHierarchyMap AS (\r\n    SELECT \r\n        StartUserID,\r\n        MAX(CASE WHEN CurrentRole = 'Dealer' THEN CurrentUserID END) AS DealerID\r\n    FROM UserHierarchyPaths_Recursive\r\n    GROUP BY StartUserID\r\n),\r\nBaseData AS (\r\n    SELECT \r\n        ad.ApplicationID,\r\n        ad.MonthEnd,\r\n        startingUser.ID AS StartingUserID,\r\n        startingUser.PName AS StartingUserName,\r\n        startingUser.Role AS StartingUserRole,\r\n        hm.DealerID AS DealerUserID,\r\n        COALESCE(dealerUser.PName, startingUser.PName, 'No Store') AS StoreName,\r\n        COALESCE(NULLIF(dealerUser.DealerID, ''), NULLIF(startingUser.DealerID, '')) AS StoreCode,\r\n        CASE \r\n            WHEN startingUser.Role = 'Consultant' THEN COALESCE(startingUser.Contact, 'Unknown Consultant') \r\n            ELSE 'Store / Non-Consultant' \r\n        END AS ConsultantName,\r\n        CASE \r\n            WHEN startingUser.Role = 'Consultant' THEN NULLIF(startingUser.ConsultentID, '') \r\n            ELSE NULL \r\n        END AS ConsultantCode,\r\n        ISNULL(CASE WHEN ad.Description1 IN ('Goods', 'Hardware') THEN ad.Total1 ELSE 0 END, 0) +\r\n        ISNULL(CASE WHEN ad.Description2 IN ('Goods', 'Hardware') THEN ad.Total2 ELSE 0 END, 0) +\r\n        ISNULL(CASE WHEN ad.Description3 IN ('Goods', 'Hardware') THEN ad.Total3 ELSE 0 END, 0) AS GoodsAmount\r\n    FROM ApplicationData ad\r\n    LEFT JOIN NormalizedPWords startingUser ON CAST(ad.Dealer_code AS VARCHAR(50)) = startingUser.ActiveCode\r\n    LEFT JOIN HierarchyMap hm ON startingUser.ID = hm.StartUserID\r\n    LEFT JOIN NormalizedPWords dealerUser ON hm.DealerID = dealerUser.ID\r\n    WHERE ad.Firstname1 <> 'Test' \r\n      AND ad.Appr_Decl IN ('Approved', 'A')\r\n      AND (\r\n          (@MonthEnd IS NULL AND ad.MonthEnd IS NULL)\r\n          OR ad.MonthEnd = @MonthEnd\r\n      )\r\n      AND (\r\n          @UserRole = 'Admin' \r\n          OR EXISTS (\r\n              SELECT 1 \r\n              FROM UserHierarchyPaths_Recursive p \r\n              WHERE p.StartUserID = startingUser.ID \r\n                AND p.CurrentUserID = @UserID\r\n          )\r\n      )\r\n)\r\nSELECT \r\n    StartingUserID,\r\n    StoreName,\r\n    MAX(DealerUserID) AS StoreUserID,\r\n    MAX(StoreCode) AS StoreCode,\r\n    ConsultantName,\r\n    MAX(ConsultantCode) AS ConsultantCode,\r\n    SUM(GoodsAmount) AS SumOfAmount,\r\n    COUNT(*) AS CountOfAmount\r\nFROM BaseData\r\nGROUP BY StoreName, ConsultantName, StartingUserID\r\nORDER BY StoreName, ConsultantName;";
		clsDatabase _db = new clsDatabase();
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
			amountRange.Style.NumberFormat.Format = "#,##0";
			IXLRange countRange = ws.Range(4, 6, rowIdx, 6);
			countRange.Style.NumberFormat.Format = "#,##0";
		}
		ws.Columns().AdjustToContents();
		using MemoryStream stream = new MemoryStream();
		workbook.SaveAs(stream);
		return stream.ToArray();
	}

	private decimal GetDealGP(VettingRawRow row)
	{
		decimal valueOrDefault = row.FinalLoanAmount.GetValueOrDefault();
		decimal valueOrDefault2 = row.IntrestRate.GetValueOrDefault();
		int valueOrDefault3 = row.FinalTerm.GetValueOrDefault();
		if (valueOrDefault <= 0m || valueOrDefault3 <= 0)
		{
			return 0m;
		}
		decimal num = default(decimal);
		if (valueOrDefault2 > 30m)
		{
			num = Convert.ToDecimal(550.0 + ((double)valueOrDefault - 1000.0) * 0.1);
			if (num > 2600m)
			{
				num = 2600m;
			}
		}
		else
		{
			num = Convert.ToDecimal(165.0 + ((double)valueOrDefault - 1000.0) * 0.1);
			if (num > 1050m)
			{
				num = 1050m;
			}
		}
		if (num < 0m)
		{
			num = default(decimal);
		}
		decimal num2 = num * 0.15m;
		decimal num3 = 60m * (decimal)valueOrDefault3;
		decimal num4 = Convert.ToDecimal(CalculateCumulativeInterest(Convert.ToDouble(valueOrDefault + num + num2), Convert.ToDouble(valueOrDefault2 / 100m), valueOrDefault3));
		return num + num4 + num3;
	}

	private string FormatTimeSpan(TimeSpan? ts)
	{
		if (!ts.HasValue)
		{
			return " D   H   M";
		}
		return $"{(int)ts.Value.TotalDays} D {ts.Value.Hours} H {ts.Value.Minutes} M";
	}

	public async Task<byte[]> GenerateCreditVettingWeeklyReportAsync(string startDateStr, string endDateStr)
	{
		if (!DateTime.TryParse(startDateStr, out var startDate))
		{
			DateTime threeMonthsAgo = DateTime.Today.AddMonths(-3);
			startDate = new DateTime(threeMonthsAgo.Year, threeMonthsAgo.Month, 1);
		}
		if (!DateTime.TryParse(endDateStr, out var endDate))
		{
			endDate = DateTime.Today;
		}
		List<(DateTime Start, DateTime End)> weeks = new List<(DateTime, DateTime)>();
		DateTime current = endDate;
		while (current >= startDate)
		{
			DateTime weekEnd = current;
			DateTime weekStart = current.AddDays(-6.0);
			if (weekStart < startDate)
			{
				weekStart = startDate;
			}
			weeks.Add((weekStart, weekEnd));
			current = weekStart.AddDays(-1.0);
		}
		weeks.Reverse();
		string sqlQuery = "\n                SELECT \n                    ad.ApplicationID,\n                    ad.DateApplyed,\n                    ad.DataCapturedDate,\n                    ad.ApprovedDatetime,\n                    ad.Appr_Decl,\n                    ad.FinalLoanAmount,\n                    ad.PreApproveSurplus,\n                    ad.IntrestRate,\n                    ad.FinalTerm,\n                    ar.VettingDateTime\n                FROM ApplicationData ad\n                LEFT JOIN AffordabilityReport ar ON ad.ApplicationID = ar.ApplicationId AND ar.Active = 1\n                WHERE ad.DateApplyed >= @StartDate AND ad.DateApplyed <= @EndDate\n                  AND ad.Firstname1 <> 'Test'";
		List<VettingRawRow> allApps = new List<VettingRawRow>();
		clsDatabase db = new clsDatabase();
		using (SqlConnection connection = new SqlConnection(db.ConnectionString()))
		{
			await connection.OpenAsync();
			allApps = (await connection.QueryAsync<VettingRawRow>(sqlQuery, new
			{
				StartDate = startDate,
				EndDate = endDate
			})).ToList();
		}
		List<CreditVettingWeeklyRow> reportRows = new List<CreditVettingWeeklyRow>();
		foreach (var week in weeks)
		{
			List<VettingRawRow> weekApps = allApps.Where((VettingRawRow a) => a.DateApplyed >= week.Start && a.DateApplyed <= week.End).ToList();
			CreditVettingWeeklyRow row = new CreditVettingWeeklyRow
			{
				WeekLabel = $"{week.Start:dd.MM.yyyy}-{week.End:dd.MM.yyyy}",
				QuickCheck = weekApps.Count,
				PreOffer = weekApps.Count(delegate(VettingRawRow a)
				{
					decimal? preApproveSurplus = a.PreApproveSurplus;
					return (preApproveSurplus.GetValueOrDefault() > default(decimal)) & preApproveSurplus.HasValue;
				}),
				PreOfferApproved = weekApps.Count(delegate(VettingRawRow a)
				{
					decimal? preApproveSurplus = a.PreApproveSurplus;
					return ((preApproveSurplus.GetValueOrDefault() > default(decimal)) & preApproveSurplus.HasValue) && a.Appr_Decl != null && (a.Appr_Decl.Trim().Equals("A", StringComparison.OrdinalIgnoreCase) || a.Appr_Decl.Trim().Equals("Approved", StringComparison.OrdinalIgnoreCase));
				}),
				Afford = weekApps.Count((VettingRawRow a) => a.VettingDateTime.HasValue),
				Auth = weekApps.Count((VettingRawRow a) => a.Appr_Decl != null && a.Appr_Decl.Trim().Equals("A", StringComparison.OrdinalIgnoreCase)),
				Declined = weekApps.Count((VettingRawRow a) => a.Appr_Decl != null && a.Appr_Decl.Trim().Equals("D", StringComparison.OrdinalIgnoreCase)),
				Pending = weekApps.Count((VettingRawRow a) => a.Appr_Decl == null || a.Appr_Decl.Trim() == "")
			};
			List<VettingRawRow> approvedDeals = weekApps.Where((VettingRawRow a) => a.Appr_Decl != null && a.Appr_Decl.Trim().Equals("A", StringComparison.OrdinalIgnoreCase) && a.FinalLoanAmount.HasValue).ToList();
			if (approvedDeals.Any())
			{
				row.WklyAvgLoan = approvedDeals.Average((VettingRawRow a) => (double)a.FinalLoanAmount.Value);
				row.WklyAvgGP = approvedDeals.Average((VettingRawRow a) => (double)GetDealGP(a));
			}
			List<VettingRawRow> quickToCheckApps = weekApps.Where((VettingRawRow a) => a.DataCapturedDate.HasValue).ToList();
			if (quickToCheckApps.Any())
			{
				double totalSeconds = quickToCheckApps.Sum((VettingRawRow a) => (a.DataCapturedDate.Value - a.DateApplyed).TotalSeconds);
				row.AvgQuickCheckToAffordability = TimeSpan.FromSeconds(totalSeconds / (double)quickToCheckApps.Count);
			}
			List<VettingRawRow> affordToApprovedApps = approvedDeals.Where((VettingRawRow a) => a.VettingDateTime.HasValue && a.ApprovedDatetime.HasValue).ToList();
			if (affordToApprovedApps.Any())
			{
				double totalSeconds2 = affordToApprovedApps.Sum((VettingRawRow a) => (a.ApprovedDatetime.Value - a.VettingDateTime.Value).TotalSeconds);
				row.AvgAffordabilityToApproval = TimeSpan.FromSeconds(totalSeconds2 / (double)affordToApprovedApps.Count);
			}
			List<VettingRawRow> quickCheckToApprovedApps = approvedDeals.Where((VettingRawRow a) => a.ApprovedDatetime.HasValue).ToList();
			if (quickCheckToApprovedApps.Any())
			{
				double totalSeconds3 = quickCheckToApprovedApps.Sum((VettingRawRow a) => (a.ApprovedDatetime.Value - a.DateApplyed).TotalSeconds);
				row.AvgQuickCheckToApproval = TimeSpan.FromSeconds(totalSeconds3 / (double)quickCheckToApprovedApps.Count);
			}
			reportRows.Add(row);
		}
		using XLWorkbook workbook = new XLWorkbook();
		IXLWorksheet ws = workbook.Worksheets.Add("Credit Vetting Weekly");
		ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;
		ws.PageSetup.PaperSize = XLPaperSize.A4Paper;
		ws.PageSetup.FitToPages(1, 0);
		IXLCell titleCell = ws.Cell(1, 1);
		titleCell.Value = "Credit Vetting Weekly Report";
		ws.Range(1, 1, 1, 27).Merge();
		titleCell.Style.Font.Bold = true;
		titleCell.Style.Font.FontSize = 16.0;
		titleCell.Style.Font.FontColor = XLColor.Black;
		titleCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
		ws.Row(1).Height = 40.0;
		IXLCell subCell = ws.Cell(2, 1);
		subCell.Value = $"Period: {startDate:dd-MMM-yyyy} to {endDate:dd-MMM-yyyy}";
		ws.Range(2, 1, 2, 27).Merge();
		subCell.Style.Font.Italic = true;
		subCell.Style.Font.FontSize = 11.0;
		subCell.Style.Font.FontColor = XLColor.Black;
		subCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
		ws.Row(2).Height = 25.0;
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
			IXLCell cell = ws.Cell(3, col);
			cell.Style.Font.Bold = true;
			cell.Style.Font.FontSize = 11.0;
			cell.Style.Font.FontColor = XLColor.Black;
			cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
			cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
			cell.Style.Border.OutsideBorderColor = XLColor.FromHtml("#CBD5E1");
		}
		ws.Row(3).Height = 22.0;
		string[] headers = new string[27]
		{
			"Week", "Quick Check", "Pre-Offer", "Wkly %", "Accum %", "Pre-Offer Approved", "Pre-Offer Approved %", "Afford", "Wkly %", "Accum %",
			"Auth", "Au. to Pre-offer", "Pre-Offer to Approved Accum %", "Auth.to Total Apps", "Auth.to Total Accum %", "AU to AFF", "Auth to Afford Accum %", "Wkly Avg Value of Deals", "Wkly GP Value of Deals", "App.s Declined",
			"Wkly Decl to Total Apps %", "Accum %", "Still Pending", "%", "Quick Check to Affordability", "Affordability to Approval", "Quick Check to Approval"
		};
		for (int i = 0; i < headers.Length; i++)
		{
			IXLCell cell2 = ws.Cell(4, i + 1);
			cell2.Value = headers[i];
			cell2.Style.Font.Bold = true;
			cell2.Style.Font.FontSize = 11.0;
			cell2.Style.Font.FontColor = XLColor.Black;
			cell2.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
			cell2.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
			cell2.Style.Alignment.TextRotation = 90;
			cell2.Style.Alignment.WrapText = true;
			cell2.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
			cell2.Style.Border.OutsideBorderColor = XLColor.FromHtml("#CBD5E1");
		}
		ws.Row(4).Height = 130.0;
		int lastRow = 4 + reportRows.Count;
		for (int i2 = 0; i2 < reportRows.Count; i2++)
		{
			int r = 5 + i2;
			CreditVettingWeeklyRow rowData = reportRows[i2];
			ws.Cell(r, 1).Value = rowData.WeekLabel;
			ws.Cell(r, 2).Value = rowData.QuickCheck;
			ws.Cell(r, 3).Value = rowData.PreOffer;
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
			ws.Cell(r, 18).Value = rowData.WklyAvgLoan.GetValueOrDefault();
			ws.Cell(r, 19).Value = rowData.WklyAvgGP.GetValueOrDefault();
			ws.Cell(r, 20).Value = rowData.Declined;
			ws.Cell(r, 21).FormulaA1 = $"=IF(B{r}>0, T{r}/B{r}, 0)";
			ws.Cell(r, 22).FormulaA1 = $"=IF(SUM(B$5:B{r})>0, SUM(T$5:T{r})/SUM(B$5:B{r}), 0)";
			ws.Cell(r, 23).Value = rowData.Pending;
			ws.Cell(r, 24).FormulaA1 = $"=IF(B{r}>0, W{r}/B{r}, 0)";
			ws.Cell(r, 25).Value = FormatTimeSpan(rowData.AvgQuickCheckToAffordability);
			ws.Cell(r, 26).Value = FormatTimeSpan(rowData.AvgAffordabilityToApproval);
			ws.Cell(r, 27).Value = FormatTimeSpan(rowData.AvgQuickCheckToApproval);
			ws.Row(r).Height = 20.0;
			ws.Cell(r, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
			ws.Cell(r, 25).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
			ws.Cell(r, 26).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
			ws.Cell(r, 27).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
			for (int col2 = 2; col2 <= 24; col2++)
			{
				ws.Cell(r, col2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
			}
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
			for (int col3 = 1; col3 <= 27; col3++)
			{
				IXLCell cell3 = ws.Cell(r, col3);
				cell3.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
				cell3.Style.Border.OutsideBorderColor = XLColor.FromHtml("#E2E8F0");
			}
		}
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
		List<double> qcToAffordSecs = (from creditVettingWeeklyRow in reportRows
			where creditVettingWeeklyRow.AvgQuickCheckToAffordability.HasValue
			select creditVettingWeeklyRow.AvgQuickCheckToAffordability.Value.TotalSeconds).ToList();
		if (qcToAffordSecs.Any())
		{
			ws.Cell(avgRow, 25).Value = FormatTimeSpan(TimeSpan.FromSeconds(qcToAffordSecs.Average()));
		}
		else
		{
			ws.Cell(avgRow, 25).Value = " D   H   M";
		}
		List<double> affordToApproveSecs = (from creditVettingWeeklyRow in reportRows
			where creditVettingWeeklyRow.AvgAffordabilityToApproval.HasValue
			select creditVettingWeeklyRow.AvgAffordabilityToApproval.Value.TotalSeconds).ToList();
		if (affordToApproveSecs.Any())
		{
			ws.Cell(avgRow, 26).Value = FormatTimeSpan(TimeSpan.FromSeconds(affordToApproveSecs.Average()));
		}
		else
		{
			ws.Cell(avgRow, 26).Value = " D   H   M";
		}
		List<double> qcToApproveSecs = (from creditVettingWeeklyRow in reportRows
			where creditVettingWeeklyRow.AvgQuickCheckToApproval.HasValue
			select creditVettingWeeklyRow.AvgQuickCheckToApproval.Value.TotalSeconds).ToList();
		if (qcToApproveSecs.Any())
		{
			ws.Cell(avgRow, 27).Value = FormatTimeSpan(TimeSpan.FromSeconds(qcToApproveSecs.Average()));
		}
		else
		{
			ws.Cell(avgRow, 27).Value = " D   H   M";
		}
		ws.Row(avgRow).Height = 22.0;
		ws.Row(avgRow).Style.Font.Bold = true;
		ws.Cell(avgRow, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
		ws.Cell(avgRow, 25).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
		ws.Cell(avgRow, 26).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
		ws.Cell(avgRow, 27).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
		for (int col4 = 2; col4 <= 24; col4++)
		{
			ws.Cell(avgRow, col4).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
		}
		ws.Cell(avgRow, 2).Style.NumberFormat.Format = "#,##0";
		ws.Cell(avgRow, 3).Style.NumberFormat.Format = "#,##0";
		ws.Cell(avgRow, 4).Style.NumberFormat.Format = "0%";
		ws.Cell(avgRow, 5).Style.NumberFormat.Format = "0%";
		ws.Cell(avgRow, 6).Style.NumberFormat.Format = "#,##0";
		ws.Cell(avgRow, 7).Style.NumberFormat.Format = "0%";
		ws.Cell(avgRow, 8).Style.NumberFormat.Format = "#,##0";
		ws.Cell(avgRow, 9).Style.NumberFormat.Format = "0%";
		ws.Cell(avgRow, 10).Style.NumberFormat.Format = "0%";
		ws.Cell(avgRow, 11).Style.NumberFormat.Format = "#,##0";
		ws.Cell(avgRow, 12).Style.NumberFormat.Format = "0%";
		ws.Cell(avgRow, 13).Style.NumberFormat.Format = "0%";
		ws.Cell(avgRow, 14).Style.NumberFormat.Format = "0%";
		ws.Cell(avgRow, 15).Style.NumberFormat.Format = "0%";
		ws.Cell(avgRow, 16).Style.NumberFormat.Format = "0%";
		ws.Cell(avgRow, 17).Style.NumberFormat.Format = "0%";
		ws.Cell(avgRow, 18).Style.NumberFormat.Format = "#,##0";
		ws.Cell(avgRow, 19).Style.NumberFormat.Format = "#,##0";
		ws.Cell(avgRow, 20).Style.NumberFormat.Format = "#,##0";
		ws.Cell(avgRow, 21).Style.NumberFormat.Format = "0%";
		ws.Cell(avgRow, 22).Style.NumberFormat.Format = "0%";
		ws.Cell(avgRow, 23).Style.NumberFormat.Format = "#,##0";
		ws.Cell(avgRow, 24).Style.NumberFormat.Format = "0%";
		for (int col5 = 1; col5 <= 27; col5++)
		{
			IXLCell cell4 = ws.Cell(avgRow, col5);
			cell4.Style.Border.TopBorder = XLBorderStyleValues.Thin;
			cell4.Style.Border.TopBorderColor = XLColor.FromHtml("#CBD5E1");
			cell4.Style.Border.BottomBorder = XLBorderStyleValues.Double;
			cell4.Style.Border.BottomBorderColor = XLColor.FromHtml("#94A3B8");
			cell4.Style.Border.LeftBorder = XLBorderStyleValues.Thin;
			cell4.Style.Border.LeftBorderColor = XLColor.FromHtml("#E2E8F0");
			cell4.Style.Border.RightBorder = XLBorderStyleValues.Thin;
			cell4.Style.Border.RightBorderColor = XLColor.FromHtml("#E2E8F0");
		}
		if (reportRows.Count >= 4)
		{
			int fourWkRow = avgRow + 1;
			ws.Cell(fourWkRow, 1).Value = "4Wk Average";
			ws.Cell(fourWkRow, 2).FormulaA1 = $"=AVERAGE(B{lastRow - 3}:B{lastRow})";
			ws.Cell(fourWkRow, 3).FormulaA1 = $"=AVERAGE(C{lastRow - 3}:C{lastRow})";
			ws.Cell(fourWkRow, 4).FormulaA1 = $"=AVERAGE(D{lastRow - 3}:D{lastRow})";
			ws.Cell(fourWkRow, 5).FormulaA1 = $"=AVERAGE(E{lastRow - 3}:E{lastRow})";
			ws.Cell(fourWkRow, 6).FormulaA1 = $"=AVERAGE(F{lastRow - 3}:F{lastRow})";
			ws.Cell(fourWkRow, 7).FormulaA1 = $"=AVERAGE(G{lastRow - 3}:G{lastRow})";
			ws.Cell(fourWkRow, 8).FormulaA1 = $"=AVERAGE(H{lastRow - 3}:H{lastRow})";
			ws.Cell(fourWkRow, 9).FormulaA1 = $"=AVERAGE(I{lastRow - 3}:I{lastRow})";
			ws.Cell(fourWkRow, 10).FormulaA1 = $"=AVERAGE(J{lastRow - 3}:J{lastRow})";
			ws.Cell(fourWkRow, 11).FormulaA1 = $"=AVERAGE(K{lastRow - 3}:K{lastRow})";
			ws.Cell(fourWkRow, 12).FormulaA1 = $"=AVERAGE(L{lastRow - 3}:L{lastRow})";
			ws.Cell(fourWkRow, 13).FormulaA1 = $"=AVERAGE(M{lastRow - 3}:M{lastRow})";
			ws.Cell(fourWkRow, 14).FormulaA1 = $"=AVERAGE(N{lastRow - 3}:N{lastRow})";
			ws.Cell(fourWkRow, 15).FormulaA1 = $"=AVERAGE(O{lastRow - 3}:O{lastRow})";
			ws.Cell(fourWkRow, 16).FormulaA1 = $"=AVERAGE(P{lastRow - 3}:P{lastRow})";
			ws.Cell(fourWkRow, 17).FormulaA1 = $"=AVERAGE(Q{lastRow - 3}:Q{lastRow})";
			ws.Cell(fourWkRow, 18).FormulaA1 = $"=AVERAGE(R{lastRow - 3}:R{lastRow})";
			ws.Cell(fourWkRow, 19).FormulaA1 = $"=AVERAGE(S{lastRow - 3}:S{lastRow})";
			ws.Cell(fourWkRow, 20).FormulaA1 = $"=AVERAGE(T{lastRow - 3}:T{lastRow})";
			ws.Cell(fourWkRow, 21).FormulaA1 = $"=AVERAGE(U{lastRow - 3}:U{lastRow})";
			ws.Cell(fourWkRow, 22).FormulaA1 = $"=AVERAGE(V{lastRow - 3}:V{lastRow})";
			ws.Cell(fourWkRow, 23).FormulaA1 = $"=AVERAGE(W{lastRow - 3}:W{lastRow})";
			ws.Cell(fourWkRow, 24).FormulaA1 = $"=AVERAGE(X{lastRow - 3}:X{lastRow})";
			List<CreditVettingWeeklyRow> last4Rows = reportRows.Skip(reportRows.Count - 4).ToList();
			List<double> qcToAffordSecs4 = (from creditVettingWeeklyRow in last4Rows
				where creditVettingWeeklyRow.AvgQuickCheckToAffordability.HasValue
				select creditVettingWeeklyRow.AvgQuickCheckToAffordability.Value.TotalSeconds).ToList();
			if (qcToAffordSecs4.Any())
			{
				ws.Cell(fourWkRow, 25).Value = FormatTimeSpan(TimeSpan.FromSeconds(qcToAffordSecs4.Average()));
			}
			else
			{
				ws.Cell(fourWkRow, 25).Value = " D   H   M";
			}
			List<double> affordToApproveSecs4 = (from creditVettingWeeklyRow in last4Rows
				where creditVettingWeeklyRow.AvgAffordabilityToApproval.HasValue
				select creditVettingWeeklyRow.AvgAffordabilityToApproval.Value.TotalSeconds).ToList();
			if (affordToApproveSecs4.Any())
			{
				ws.Cell(fourWkRow, 26).Value = FormatTimeSpan(TimeSpan.FromSeconds(affordToApproveSecs4.Average()));
			}
			else
			{
				ws.Cell(fourWkRow, 26).Value = " D   H   M";
			}
			List<double> qcToApproveSecs4 = (from creditVettingWeeklyRow in last4Rows
				where creditVettingWeeklyRow.AvgQuickCheckToApproval.HasValue
				select creditVettingWeeklyRow.AvgQuickCheckToApproval.Value.TotalSeconds).ToList();
			if (qcToApproveSecs4.Any())
			{
				ws.Cell(fourWkRow, 27).Value = FormatTimeSpan(TimeSpan.FromSeconds(qcToApproveSecs4.Average()));
			}
			else
			{
				ws.Cell(fourWkRow, 27).Value = " D   H   M";
			}
			ws.Row(fourWkRow).Height = 22.0;
			ws.Row(fourWkRow).Style.Font.Bold = true;
			ws.Cell(fourWkRow, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
			ws.Cell(fourWkRow, 25).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
			ws.Cell(fourWkRow, 26).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
			ws.Cell(fourWkRow, 27).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
			for (int col6 = 2; col6 <= 24; col6++)
			{
				ws.Cell(fourWkRow, col6).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
			}
			ws.Cell(fourWkRow, 2).Style.NumberFormat.Format = "#,##0";
			ws.Cell(fourWkRow, 3).Style.NumberFormat.Format = "#,##0";
			ws.Cell(fourWkRow, 4).Style.NumberFormat.Format = "0%";
			ws.Cell(fourWkRow, 5).Style.NumberFormat.Format = "0%";
			ws.Cell(fourWkRow, 6).Style.NumberFormat.Format = "#,##0";
			ws.Cell(fourWkRow, 7).Style.NumberFormat.Format = "0%";
			ws.Cell(fourWkRow, 8).Style.NumberFormat.Format = "#,##0";
			ws.Cell(fourWkRow, 9).Style.NumberFormat.Format = "0%";
			ws.Cell(fourWkRow, 10).Style.NumberFormat.Format = "0%";
			ws.Cell(fourWkRow, 11).Style.NumberFormat.Format = "#,##0";
			ws.Cell(fourWkRow, 12).Style.NumberFormat.Format = "0%";
			ws.Cell(fourWkRow, 13).Style.NumberFormat.Format = "0%";
			ws.Cell(fourWkRow, 14).Style.NumberFormat.Format = "0%";
			ws.Cell(fourWkRow, 15).Style.NumberFormat.Format = "0%";
			ws.Cell(fourWkRow, 16).Style.NumberFormat.Format = "0%";
			ws.Cell(fourWkRow, 17).Style.NumberFormat.Format = "0%";
			ws.Cell(fourWkRow, 18).Style.NumberFormat.Format = "#,##0";
			ws.Cell(fourWkRow, 19).Style.NumberFormat.Format = "#,##0";
			ws.Cell(fourWkRow, 20).Style.NumberFormat.Format = "#,##0";
			ws.Cell(fourWkRow, 21).Style.NumberFormat.Format = "0%";
			ws.Cell(fourWkRow, 22).Style.NumberFormat.Format = "0%";
			ws.Cell(fourWkRow, 23).Style.NumberFormat.Format = "#,##0";
			ws.Cell(fourWkRow, 24).Style.NumberFormat.Format = "0%";
			for (int col7 = 1; col7 <= 27; col7++)
			{
				IXLCell cell5 = ws.Cell(fourWkRow, col7);
				cell5.Style.Border.TopBorder = XLBorderStyleValues.Thin;
				cell5.Style.Border.TopBorderColor = XLColor.FromHtml("#CBD5E1");
				cell5.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
				cell5.Style.Border.BottomBorderColor = XLColor.FromHtml("#CBD5E1");
				cell5.Style.Border.LeftBorder = XLBorderStyleValues.Thin;
				cell5.Style.Border.LeftBorderColor = XLColor.FromHtml("#E2E8F0");
				cell5.Style.Border.RightBorder = XLBorderStyleValues.Thin;
				cell5.Style.Border.RightBorderColor = XLColor.FromHtml("#E2E8F0");
			}
		}
		for (int r2 = 1; r2 <= ((reportRows.Count >= 4) ? (avgRow + 2) : (avgRow + 1)); r2++)
		{
			for (int col8 = 1; col8 <= 27; col8++)
			{
				ws.Cell(r2, col8).Style.Font.FontName = "Segoe UI";
			}
		}
		// Recalculate formulas first
		workbook.RecalculateAllFormulas();

		// Set explicit compact column widths to match desired layout and prevent server-side AdjustToContents font/recalculation issues (####)
		ws.Column(1).Width = 22;   // Week label
		
		// Integer columns (9 width)
		ws.Column(2).Width = 9;    // Quick Check
		ws.Column(3).Width = 9;    // Pre-Offer
		ws.Column(6).Width = 9;    // Pre-Offer Approved
		ws.Column(8).Width = 9;    // Afford
		ws.Column(11).Width = 9;   // Auth
		ws.Column(20).Width = 9;   // App.s Declined / Rejected
		ws.Column(23).Width = 9;   // Still Pending
		
		// Percentage columns (8 width)
		ws.Column(4).Width = 8;    // Wkly %
		ws.Column(5).Width = 8;    // Accum %
		ws.Column(7).Width = 8;    // Pre-Offer Approved %
		ws.Column(9).Width = 8;    // Wkly %
		ws.Column(10).Width = 8;   // Accum %
		ws.Column(12).Width = 8;   // Au. to Pre-offer
		ws.Column(13).Width = 8;   // Pre-Offer to Approved Accum %
		ws.Column(14).Width = 8;   // Auth.to Total Apps
		ws.Column(15).Width = 8;   // Auth.to Total Accum %
		ws.Column(16).Width = 8;   // AU to AFF
		ws.Column(17).Width = 8;   // Auth to Afford Accum %
		ws.Column(21).Width = 8;   // Wkly Decl to Total Apps %
		ws.Column(22).Width = 8;   // Accum %
		ws.Column(24).Width = 8;   // % Pending
		
		// Deal Value columns (12 width)
		ws.Column(18).Width = 12;  // Wkly Avg Value of Deals
		ws.Column(19).Width = 12;  // Wkly GP Value of Deals
		
		// Duration columns (15 width)
		ws.Column(25).Width = 15;  // Quick Check to Affordability
		ws.Column(26).Width = 15;  // Affordability to Approval
		ws.Column(27).Width = 15;  // Quick Check to Approval
		using MemoryStream stream = new MemoryStream();
		workbook.SaveAs(stream);
		return stream.ToArray();
	}

	public async Task<byte[]> GenerateSalesActivitySummaryByRepAsync(string monthEnd, string userId, string userRole)
	{
		bool queryForNullMonthEnd = false;
		if (string.IsNullOrEmpty(monthEnd) || monthEnd.Equals("Current", StringComparison.OrdinalIgnoreCase) || monthEnd.Equals("null", StringComparison.OrdinalIgnoreCase))
		{
			clsDatabase dbHelper = new clsDatabase();
			DateTime? maxClosedDate = null;
			try
			{
				using SqlConnection connection = new SqlConnection(dbHelper.ConnectionString());
				await connection.OpenAsync();
				foreach (string me in await connection.QueryAsync<string>("SELECT DISTINCT MonthEnd FROM ApplicationData WHERE MonthEnd IS NOT NULL AND MonthEnd LIKE '[0-9][0-9]-[0-9][0-9][0-9][0-9]'"))
				{
					if (DateTime.TryParseExact(me, "MM-yyyy", null, DateTimeStyles.None, out var parsedDate) && (!maxClosedDate.HasValue || parsedDate > maxClosedDate.Value))
					{
						maxClosedDate = parsedDate;
					}
				}
			}
			catch (Exception)
			{
			}
			int targetMonth;
			int targetYear;
			if (maxClosedDate.HasValue)
			{
				DateTime nextMonthDate = maxClosedDate.Value.AddMonths(1);
				targetMonth = nextMonthDate.Month;
				targetYear = nextMonthDate.Year;
			}
			else
			{
				DateTime today = DateTime.Today;
				if (today.Day >= 21)
				{
					DateTime nextMonth = today.AddMonths(1);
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
			string[] parts = monthEnd.Split('-');
			if (parts.Length != 2 || !int.TryParse(parts[0], out var _) || !int.TryParse(parts[1], out var _))
			{
				throw new ArgumentException("Invalid monthEnd format. Expected MM-yyyy.");
			}
		}
		string sqlQuery = "\r\nWITH NormalizedPWords AS (\r\n    SELECT \r\n        ID, PName, CellNo, Role, isActive,\r\n        CAST(COALESCE(NULLIF(RepID, ''), NULLIF(DealerID, ''), NULLIF(ConsultentID, '')) AS VARCHAR(50)) AS ActiveCode,\r\n        Contact,\r\n        DealerID,\r\n        ConsultentID,\r\n        RepCode\r\n    FROM dbo.PWords\r\n),\r\nUserHierarchyPaths AS (\r\n    SELECT \r\n        ID AS StartUserID, \r\n        ID AS CurrentUserID, \r\n        Role AS CurrentRole, \r\n        IsSubRep,\r\n        0 AS Level\r\n    FROM dbo.PWords\r\n    \r\n    UNION ALL\r\n    \r\n    SELECT \r\n        uhp.StartUserID, \r\n        parent.ID, \r\n        parent.Role, \r\n        parent.IsSubRep,\r\n        uhp.Level + 1\r\n    FROM UserHierarchyPaths uhp\r\n    INNER JOIN dbo.UserHierarchy uh ON uhp.CurrentUserID = uh.ChildID\r\n    INNER JOIN dbo.PWords parent ON uh.ParentID = parent.ID\r\n    WHERE (uhp.CurrentRole <> 'Rep' OR ISNULL(uhp.IsSubRep, 0) = 1) AND uhp.Level < 10\r\n),\r\nHierarchyMap AS (\r\n    SELECT \r\n        StartUserID,\r\n        MAX(CASE WHEN CurrentRole = 'Rep' AND ISNULL(IsSubRep, 0) = 0 THEN CurrentUserID END) AS RepUserID,\r\n        MAX(CASE WHEN CurrentRole = 'Dealer' THEN CurrentUserID END) AS DealerUserID\r\n    FROM UserHierarchyPaths\r\n    GROUP BY StartUserID\r\n),\r\nBaseData AS (\r\n    SELECT \r\n        ad.ApplicationID,\r\n        ad.MonthEnd,\r\n        startingUser.PName AS StartingUserName,\r\n        repInfo.RepCode AS RepCode,\r\n        repInfo.PName AS RepName,\r\n        repInfo.ID AS RepUserID,\r\n        COALESCE(dealerUser.PName, startingUser.PName, 'No Store') AS StoreName,\r\n        COALESCE(NULLIF(dealerUser.DealerID, ''), NULLIF(startingUser.DealerID, '')) AS StoreCode,\r\n        COALESCE(NULLIF(startingUser.Contact, ''), startingUser.PName) AS ConsultantName,\r\n        CASE WHEN ad.Appr_Decl IN ('Approved', 'A') THEN 1 ELSE 0 END AS IsApproved,\r\n        CASE WHEN ad.Appr_Decl IN ('Cancelled', 'C') THEN 1 ELSE 0 END AS IsCancelled,\r\n        CASE WHEN ad.Appr_Decl IN ('Declined', 'D') THEN 1 ELSE 0 END AS IsDeclined,\r\n        CASE WHEN ad.Appr_Decl NOT IN ('Approved', 'A', 'Cancelled', 'C', 'Declined', 'D') OR ad.Appr_Decl IS NULL THEN 1 ELSE 0 END AS IsPending,\r\n        ad.FinalLoanAmount\r\n    FROM ApplicationData ad\r\n    LEFT JOIN NormalizedPWords startingUser ON CAST(ad.Dealer_code AS VARCHAR(50)) = startingUser.ActiveCode\r\n    LEFT JOIN HierarchyMap hm ON startingUser.ID = hm.StartUserID\r\n    LEFT JOIN NormalizedPWords dealerUser ON hm.DealerUserID = dealerUser.ID\r\n    LEFT JOIN NormalizedPWords repInfo ON hm.RepUserID = repInfo.ID\r\n    WHERE ad.Firstname1 <> 'Test'\r\n      AND (\r\n          (@QueryForNullMonthEnd = 1 AND ad.MonthEnd IS NULL)\r\n          OR ad.MonthEnd = @MonthEnd\r\n      )\r\n      AND (\r\n          @UserRole = 'Admin'\r\n          OR repInfo.ID = @UserID\r\n      )\r\n)\r\nSELECT \r\n    RepCode,\r\n    RepName,\r\n    StoreName,\r\n    ConsultantName,\r\n    IsApproved,\r\n    IsCancelled,\r\n    IsDeclined,\r\n    IsPending,\r\n    COALESCE(FinalLoanAmount, 0) AS FinalLoanAmount\r\nFROM BaseData";
		clsDatabase db = new clsDatabase();
		List<SalesActivityRawDeal> rawDeals = new List<SalesActivityRawDeal>();
		using (SqlConnection connection2 = new SqlConnection(db.ConnectionString()))
		{
			await connection2.OpenAsync();
			DynamicParameters parameters = new DynamicParameters();
			parameters.Add("@MonthEnd", monthEnd);
			parameters.Add("@QueryForNullMonthEnd", queryForNullMonthEnd ? 1 : 0);
			parameters.Add("@UserID", userId);
			parameters.Add("@UserRole", userRole);
			rawDeals = (await connection2.QueryAsync<SalesActivityRawDeal>(sqlQuery, parameters)).ToList();
		}
		var repGroups = (from d in rawDeals
			group d by new
			{
				RepCode = (string.IsNullOrEmpty(d.RepCode) ? "SUSPENSE" : d.RepCode.Trim().ToUpper()),
				RepName = (string.IsNullOrEmpty(d.RepName) ? "Suspense" : d.RepName.Trim())
			} into g
			orderby g.Key.RepCode
			select g).ToList();
		using XLWorkbook workbook = new XLWorkbook();
		if (!repGroups.Any())
		{
			IXLWorksheet ws = workbook.Worksheets.Add("No Activity");
			ws.Cell(1, 1).Value = "No sales activity recorded for the period.";
			ws.Cell(1, 1).Style.Font.Italic = true;
		}
		foreach (var repGroup in repGroups)
		{
			string sheetName = repGroup.Key.RepCode;
			sheetName = sheetName.Replace("\\", "").Replace("/", "").Replace("?", "")
				.Replace("*", "")
				.Replace("[", "")
				.Replace("]", "");
			if (sheetName.Length > 31)
			{
				sheetName = sheetName.Substring(0, 31);
			}
			if (string.IsNullOrEmpty(sheetName))
			{
				sheetName = "REP";
			}
			int suffix = 1;
			string finalSheetName = sheetName;
			while (workbook.Worksheets.Any((IXLWorksheet w) => w.Name.Equals(finalSheetName, StringComparison.OrdinalIgnoreCase)))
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
			IXLWorksheet ws2 = workbook.Worksheets.Add(finalSheetName);
			ws2.PageSetup.PageOrientation = XLPageOrientation.Landscape;
			ws2.PageSetup.PaperSize = XLPaperSize.A4Paper;
			ws2.PageSetup.FitToPages(1, 0);
			ws2.Range(1, 1, 1, 10).Merge();
			IXLCell titleCell = ws2.Cell(1, 1);
			titleCell.Value = "SALES ACTIVITY SUMMARY BY REP";
			titleCell.Style.Font.Bold = true;
			titleCell.Style.Font.FontSize = 14.0;
			titleCell.Style.Font.FontColor = XLColor.Black;
			titleCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
			ws2.Row(1).Height = 35.0;
			ws2.Cell(3, 1).Value = "AREA CODE";
			ws2.Cell(3, 1).Style.Font.Bold = true;
			ws2.Cell(3, 2).Value = repGroup.Key.RepCode;
			ws2.Cell(4, 1).Value = "REP";
			ws2.Cell(4, 1).Style.Font.Bold = true;
			ws2.Cell(4, 2).Value = repGroup.Key.RepName.ToUpper();
			ws2.Cell(5, 1).Value = "MONTH";
			ws2.Cell(5, 1).Style.Font.Bold = true;
			ws2.Cell(5, 2).Value = monthEnd;
			ws2.Row(3).Height = 18.0;
			ws2.Row(4).Height = 18.0;
			ws2.Row(5).Height = 18.0;
			ws2.Cell(7, 1).Value = "DEALER/CONSULTANT";
			ws2.Cell(7, 2).Value = "APPROVED";
			ws2.Cell(7, 3).Value = "CANCELLED";
			ws2.Cell(7, 4).Value = "DECLINED";
			ws2.Cell(7, 5).Value = "PENDING";
			ws2.Cell(7, 6).Value = "TOTAL";
			ws2.Cell(7, 8).Value = "DEALER/CONSULTANT";
			ws2.Cell(7, 9).Value = "COUNT";
			ws2.Cell(7, 10).Value = "RAND VALUE";
			for (int c = 1; c <= 10; c++)
			{
				if (c != 7)
				{
					IXLCell cell = ws2.Cell(7, c);
					cell.Style.Font.Bold = true;
					cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
					cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
					cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
					cell.Style.Border.OutsideBorderColor = XLColor.FromHtml("#CBD5E1");
				}
			}
			ws2.Row(7).Height = 25.0;
			List<IGrouping<string, SalesActivityRawDeal>> storeGroups = (from d in repGroup
				group d by string.IsNullOrEmpty(d.StoreName) ? "Unknown Store" : d.StoreName.Trim() into sg
				orderby sg.Key
				select sg).ToList();
			int rTable1 = 8;
			int rTable2 = 8;
			foreach (IGrouping<string, SalesActivityRawDeal> storeGroup in storeGroups)
			{
				List<IGrouping<string, SalesActivityRawDeal>> consultantGroups = (from d in storeGroup
					group d by string.IsNullOrEmpty(d.ConsultantName) ? "Store Capture" : d.ConsultantName.Trim() into cg
					orderby cg.Key
					select cg).ToList();
				int dealerRowIdx1 = rTable1;
				ws2.Cell(rTable1, 1).Value = storeGroup.Key.ToUpper();
				ws2.Cell(rTable1, 1).Style.Font.Bold = true;
				rTable1++;
				int consStartRow1 = rTable1;
				foreach (IGrouping<string, SalesActivityRawDeal> consGroup in consultantGroups)
				{
					int appCount = consGroup.Sum((SalesActivityRawDeal d) => d.IsApproved);
					int canCount = consGroup.Sum((SalesActivityRawDeal d) => d.IsCancelled);
					int decCount = consGroup.Sum((SalesActivityRawDeal d) => d.IsDeclined);
					int penCount = consGroup.Sum((SalesActivityRawDeal d) => d.IsPending);
					int totCount = appCount + canCount + decCount + penCount;
					ws2.Cell(rTable1, 1).Value = "  " + consGroup.Key;
					if (appCount > 0)
					{
						ws2.Cell(rTable1, 2).Value = appCount;
					}
					else
					{
						ws2.Cell(rTable1, 2).Value = "";
					}
					if (canCount > 0)
					{
						ws2.Cell(rTable1, 3).Value = canCount;
					}
					else
					{
						ws2.Cell(rTable1, 3).Value = "";
					}
					if (decCount > 0)
					{
						ws2.Cell(rTable1, 4).Value = decCount;
					}
					else
					{
						ws2.Cell(rTable1, 4).Value = "";
					}
					if (penCount > 0)
					{
						ws2.Cell(rTable1, 5).Value = penCount;
					}
					else
					{
						ws2.Cell(rTable1, 5).Value = "";
					}
					if (totCount > 0)
					{
						ws2.Cell(rTable1, 6).Value = totCount;
					}
					else
					{
						ws2.Cell(rTable1, 6).Value = "";
					}
					ws2.Cell(rTable1, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
					for (int c2 = 2; c2 <= 6; c2++)
					{
						ws2.Cell(rTable1, c2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
						ws2.Cell(rTable1, c2).Style.NumberFormat.Format = "#,##0";
					}
					ws2.Row(rTable1).Height = 20.0;
					rTable1++;
				}
				int consEndRow1 = rTable1 - 1;
				ws2.Cell(dealerRowIdx1, 2).FormulaA1 = $"=SUM(B{consStartRow1}:B{consEndRow1})";
				ws2.Cell(dealerRowIdx1, 3).FormulaA1 = $"=SUM(C{consStartRow1}:C{consEndRow1})";
				ws2.Cell(dealerRowIdx1, 4).FormulaA1 = $"=SUM(D{consStartRow1}:D{consEndRow1})";
				ws2.Cell(dealerRowIdx1, 5).FormulaA1 = $"=SUM(E{consStartRow1}:E{consEndRow1})";
				ws2.Cell(dealerRowIdx1, 6).FormulaA1 = $"=SUM(F{consStartRow1}:F{consEndRow1})";
				for (int c3 = 2; c3 <= 6; c3++)
				{
					ws2.Cell(dealerRowIdx1, c3).Style.Font.Bold = true;
					ws2.Cell(dealerRowIdx1, c3).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
					ws2.Cell(dealerRowIdx1, c3).Style.NumberFormat.Format = "#,##0";
				}
				ws2.Row(dealerRowIdx1).Height = 20.0;
				if (!storeGroup.Any((SalesActivityRawDeal d) => d.IsApproved == 1))
				{
					continue;
				}
				int dealerRowIdx2 = rTable2;
				ws2.Cell(rTable2, 8).Value = storeGroup.Key.ToUpper();
				ws2.Cell(rTable2, 8).Style.Font.Bold = true;
				rTable2++;
				int consStartRow2 = rTable2;
				foreach (IGrouping<string, SalesActivityRawDeal> consGroup2 in consultantGroups)
				{
					if (consGroup2.Any((SalesActivityRawDeal d) => d.IsApproved == 1))
					{
						int appCount2 = consGroup2.Sum((SalesActivityRawDeal d) => d.IsApproved);
						decimal approvedLoanSum = consGroup2.Where((SalesActivityRawDeal d) => d.IsApproved == 1).Sum((SalesActivityRawDeal d) => d.FinalLoanAmount);
						ws2.Cell(rTable2, 8).Value = "  " + consGroup2.Key;
						if (appCount2 > 0)
						{
							ws2.Cell(rTable2, 9).Value = appCount2;
						}
						else
						{
							ws2.Cell(rTable2, 9).Value = "";
						}
						if (appCount2 > 0 && approvedLoanSum > 0m)
						{
							ws2.Cell(rTable2, 10).Value = approvedLoanSum;
						}
						else
						{
							ws2.Cell(rTable2, 10).Value = "";
						}
						ws2.Cell(rTable2, 8).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
						ws2.Cell(rTable2, 9).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
						ws2.Cell(rTable2, 9).Style.NumberFormat.Format = "#,##0";
						ws2.Cell(rTable2, 10).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
						ws2.Cell(rTable2, 10).Style.NumberFormat.Format = "#,##0";
						ws2.Row(rTable2).Height = 20.0;
						rTable2++;
					}
				}
				int consEndRow2 = rTable2 - 1;
				ws2.Cell(dealerRowIdx2, 9).FormulaA1 = $"=SUM(I{consStartRow2}:I{consEndRow2})";
				ws2.Cell(dealerRowIdx2, 10).FormulaA1 = $"=SUM(J{consStartRow2}:J{consEndRow2})";
				ws2.Cell(dealerRowIdx2, 9).Style.Font.Bold = true;
				ws2.Cell(dealerRowIdx2, 9).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
				ws2.Cell(dealerRowIdx2, 9).Style.NumberFormat.Format = "#,##0";
				ws2.Cell(dealerRowIdx2, 10).Style.Font.Bold = true;
				ws2.Cell(dealerRowIdx2, 10).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
				ws2.Cell(dealerRowIdx2, 10).Style.NumberFormat.Format = "#,##0";
				ws2.Row(dealerRowIdx2).Height = 20.0;
			}
			int grandTotalRow1 = rTable1;
			ws2.Cell(grandTotalRow1, 1).Value = "Grand Total";
			ws2.Cell(grandTotalRow1, 1).Style.Font.Bold = true;
			if (rTable1 > 8)
			{
				ws2.Cell(grandTotalRow1, 2).FormulaA1 = $"=SUMIF(A8:A{grandTotalRow1 - 1}, \"  *\", B8:B{grandTotalRow1 - 1})";
				ws2.Cell(grandTotalRow1, 3).FormulaA1 = $"=SUMIF(A8:A{grandTotalRow1 - 1}, \"  *\", C8:C{grandTotalRow1 - 1})";
				ws2.Cell(grandTotalRow1, 4).FormulaA1 = $"=SUMIF(A8:A{grandTotalRow1 - 1}, \"  *\", D8:D{grandTotalRow1 - 1})";
				ws2.Cell(grandTotalRow1, 5).FormulaA1 = $"=SUMIF(A8:A{grandTotalRow1 - 1}, \"  *\", E8:E{grandTotalRow1 - 1})";
				ws2.Cell(grandTotalRow1, 6).FormulaA1 = $"=SUMIF(A8:A{grandTotalRow1 - 1}, \"  *\", F8:F{grandTotalRow1 - 1})";
			}
			else
			{
				for (int c4 = 2; c4 <= 6; c4++)
				{
					ws2.Cell(grandTotalRow1, c4).Value = 0;
				}
			}
			for (int c5 = 1; c5 <= 6; c5++)
			{
				IXLCell cell2 = ws2.Cell(grandTotalRow1, c5);
				cell2.Style.Font.Bold = true;
				if (c5 >= 2)
				{
					cell2.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
					cell2.Style.NumberFormat.Format = "#,##0";
				}
				cell2.Style.Border.TopBorder = XLBorderStyleValues.Thin;
				cell2.Style.Border.TopBorderColor = XLColor.FromHtml("#CBD5E1");
				cell2.Style.Border.BottomBorder = XLBorderStyleValues.Double;
				cell2.Style.Border.BottomBorderColor = XLColor.FromHtml("#94A3B8");
			}
			ws2.Row(grandTotalRow1).Height = 22.0;
			int grandTotalRow2 = rTable2;
			ws2.Cell(grandTotalRow2, 8).Value = "Grand Total";
			ws2.Cell(grandTotalRow2, 8).Style.Font.Bold = true;
			if (rTable2 > 8)
			{
				ws2.Cell(grandTotalRow2, 9).FormulaA1 = $"=SUMIF(H8:H{grandTotalRow2 - 1}, \"  *\", I8:I{grandTotalRow2 - 1})";
				ws2.Cell(grandTotalRow2, 10).FormulaA1 = $"=SUMIF(H8:H{grandTotalRow2 - 1}, \"  *\", J8:J{grandTotalRow2 - 1})";
			}
			else
			{
				ws2.Cell(grandTotalRow2, 9).Value = 0;
				ws2.Cell(grandTotalRow2, 10).Value = 0;
			}
			for (int c6 = 8; c6 <= 10; c6++)
			{
				IXLCell cell3 = ws2.Cell(grandTotalRow2, c6);
				cell3.Style.Font.Bold = true;
				if (c6 >= 9)
				{
					cell3.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
					cell3.Style.NumberFormat.Format = "#,##0";
				}
				cell3.Style.Border.TopBorder = XLBorderStyleValues.Thin;
				cell3.Style.Border.TopBorderColor = XLColor.FromHtml("#CBD5E1");
				cell3.Style.Border.BottomBorder = XLBorderStyleValues.Double;
				cell3.Style.Border.BottomBorderColor = XLColor.FromHtml("#94A3B8");
			}
			ws2.Row(grandTotalRow2).Height = 22.0;
			for (int rowIdx = 8; rowIdx < grandTotalRow1; rowIdx++)
			{
				for (int colIdx = 1; colIdx <= 6; colIdx++)
				{
					IXLCell cell4 = ws2.Cell(rowIdx, colIdx);
					cell4.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
					cell4.Style.Border.OutsideBorderColor = XLColor.FromHtml("#E2E8F0");
				}
			}
			for (int rowIdx2 = 8; rowIdx2 < grandTotalRow2; rowIdx2++)
			{
				for (int colIdx2 = 8; colIdx2 <= 10; colIdx2++)
				{
					IXLCell cell5 = ws2.Cell(rowIdx2, colIdx2);
					cell5.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
					cell5.Style.Border.OutsideBorderColor = XLColor.FromHtml("#E2E8F0");
				}
			}
			int maxRowUsed = Math.Max(grandTotalRow1, grandTotalRow2);
			for (int rowIdx3 = 1; rowIdx3 <= maxRowUsed; rowIdx3++)
			{
				for (int colIdx3 = 1; colIdx3 <= 10; colIdx3++)
				{
					if (colIdx3 != 7)
					{
						ws2.Cell(rowIdx3, colIdx3).Style.Font.FontName = "Segoe UI";
					}
				}
			}
			ws2.Column(1).Width = 32.0;
			ws2.Column(2).Width = 11.0;
			ws2.Column(3).Width = 11.0;
			ws2.Column(4).Width = 11.0;
			ws2.Column(5).Width = 11.0;
			ws2.Column(6).Width = 11.0;
			ws2.Column(7).Width = 3.0;
			ws2.Column(8).Width = 32.0;
			ws2.Column(9).Width = 11.0;
			ws2.Column(10).Width = 15.0;
		}
		workbook.RecalculateAllFormulas();
		using MemoryStream stream = new MemoryStream();
		workbook.SaveAs(stream);
		return stream.ToArray();
	}

	public async Task<byte[]> GenerateCreditVettingPerformanceReportAsync(string startDateStr, string endDateStr)
	{
		if (!DateTime.TryParse(startDateStr, out var startDate))
		{
			DateTime threeMonthsAgo = DateTime.Today.AddMonths(-3);
			startDate = new DateTime(threeMonthsAgo.Year, threeMonthsAgo.Month, 1);
		}
		if (!DateTime.TryParse(endDateStr, out var endDate))
		{
			endDate = DateTime.Today;
		}
		List<(DateTime Start, DateTime End)> months = new List<(DateTime, DateTime)>();
		DateTime current = new DateTime(startDate.Year, startDate.Month, 1);
		DateTime lastMonthStart = new DateTime(endDate.Year, endDate.Month, 1);
		while (current <= lastMonthStart)
		{
			DateTime mStart = current;
			DateTime mEnd = current.AddMonths(1).AddDays(-1.0);
			if (mEnd > endDate)
			{
				mEnd = endDate;
			}
			months.Add((mStart, mEnd));
			current = current.AddMonths(1);
		}
		string sqlQuery = "\n                SELECT \n                    ad.ApplicationID,\n                    ad.DateApplyed,\n                    ad.DataCapturedDate,\n                    ad.ApprovedDatetime,\n                    ad.Appr_Decl,\n                    ad.FinalLoanAmount,\n                    ad.PreApproveSurplus,\n                    ad.IntrestRate,\n                    ad.FinalTerm,\n                    ar.VettingDateTime\n                FROM ApplicationData ad\n                LEFT JOIN AffordabilityReport ar ON ad.ApplicationID = ar.ApplicationId AND ar.Active = 1\n                WHERE ad.DateApplyed >= @StartDate AND ad.DateApplyed <= @EndDate\n                  AND ad.Firstname1 <> 'Test'";
		List<VettingRawRow> allApps = new List<VettingRawRow>();
		clsDatabase db = new clsDatabase();
		using (SqlConnection connection = new SqlConnection(db.ConnectionString()))
		{
			await connection.OpenAsync();
			allApps = (await connection.QueryAsync<VettingRawRow>(sqlQuery, new
			{
				StartDate = startDate,
				EndDate = endDate
			})).ToList();
		}
		List<CreditVettingMonthlyRow> reportRows = new List<CreditVettingMonthlyRow>();
		foreach (var month in months)
		{
			List<VettingRawRow> monthApps = allApps.Where((VettingRawRow a) => a.DateApplyed >= month.Start && a.DateApplyed <= month.End).ToList();
			string label = ((month.Start.Month == 1) ? $"JAN {month.Start.Year}" : month.Start.ToString("MMM", CultureInfo.InvariantCulture).ToUpper());
			CreditVettingMonthlyRow row = new CreditVettingMonthlyRow
			{
				MonthLabel = label,
				QuickCheck = monthApps.Count,
				PreOffer = monthApps.Count(delegate(VettingRawRow a)
				{
					decimal? preApproveSurplus = a.PreApproveSurplus;
					return (preApproveSurplus.GetValueOrDefault() > default(decimal)) & preApproveSurplus.HasValue;
				}),
				PreOfferApproved = monthApps.Count(delegate(VettingRawRow a)
				{
					decimal? preApproveSurplus = a.PreApproveSurplus;
					return ((preApproveSurplus.GetValueOrDefault() > default(decimal)) & preApproveSurplus.HasValue) && a.Appr_Decl != null && (a.Appr_Decl.Trim().Equals("A", StringComparison.OrdinalIgnoreCase) || a.Appr_Decl.Trim().Equals("Approved", StringComparison.OrdinalIgnoreCase));
				}),
				Afford = monthApps.Count((VettingRawRow a) => a.VettingDateTime.HasValue),
				Auth = monthApps.Count((VettingRawRow a) => a.Appr_Decl != null && a.Appr_Decl.Trim().Equals("A", StringComparison.OrdinalIgnoreCase)),
				Declined = monthApps.Count((VettingRawRow a) => a.Appr_Decl != null && a.Appr_Decl.Trim().Equals("D", StringComparison.OrdinalIgnoreCase)),
				Pending = monthApps.Count((VettingRawRow a) => a.Appr_Decl == null || a.Appr_Decl.Trim() == "")
			};
			List<VettingRawRow> approvedDeals = monthApps.Where((VettingRawRow a) => a.Appr_Decl != null && a.Appr_Decl.Trim().Equals("A", StringComparison.OrdinalIgnoreCase) && a.FinalLoanAmount.HasValue).ToList();
			if (approvedDeals.Any())
			{
				row.MthAvgLoan = approvedDeals.Average((VettingRawRow a) => (double)a.FinalLoanAmount.Value);
				row.MthAvgGP = approvedDeals.Average((VettingRawRow a) => (double)GetDealGP(a));
			}
			List<VettingRawRow> quickToCheckApps = monthApps.Where((VettingRawRow a) => a.DataCapturedDate.HasValue).ToList();
			if (quickToCheckApps.Any())
			{
				double totalSeconds = quickToCheckApps.Sum((VettingRawRow a) => (a.DataCapturedDate.Value - a.DateApplyed).TotalSeconds);
				row.AvgQuickCheckToAffordability = TimeSpan.FromSeconds(totalSeconds / (double)quickToCheckApps.Count);
			}
			List<VettingRawRow> affordToApprovedApps = approvedDeals.Where((VettingRawRow a) => a.VettingDateTime.HasValue && a.ApprovedDatetime.HasValue).ToList();
			if (affordToApprovedApps.Any())
			{
				double totalSeconds2 = affordToApprovedApps.Sum((VettingRawRow a) => (a.ApprovedDatetime.Value - a.VettingDateTime.Value).TotalSeconds);
				row.AvgAffordabilityToApproval = TimeSpan.FromSeconds(totalSeconds2 / (double)affordToApprovedApps.Count);
			}
			List<VettingRawRow> quickCheckToApprovedApps = approvedDeals.Where((VettingRawRow a) => a.ApprovedDatetime.HasValue).ToList();
			if (quickCheckToApprovedApps.Any())
			{
				double totalSeconds3 = quickCheckToApprovedApps.Sum((VettingRawRow a) => (a.ApprovedDatetime.Value - a.DateApplyed).TotalSeconds);
				row.AvgQuickCheckToApproval = TimeSpan.FromSeconds(totalSeconds3 / (double)quickCheckToApprovedApps.Count);
			}
			reportRows.Add(row);
		}
		using XLWorkbook workbook = new XLWorkbook();
		IXLWorksheet ws = workbook.Worksheets.Add("Credit Vetting Performance");
		ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;
		ws.PageSetup.PaperSize = XLPaperSize.A4Paper;
		ws.PageSetup.FitToPages(1, 0);
		IXLCell titleCell = ws.Cell(1, 1);
		titleCell.Value = "Credit Vetting Performance";
		ws.Range(1, 1, 1, 27).Merge();
		titleCell.Style.Font.Bold = true;
		titleCell.Style.Font.FontSize = 14.0;
		titleCell.Style.Font.FontColor = XLColor.Black;
		titleCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
		ws.Row(1).Height = 40.0;
		IXLCell subCell = ws.Cell(2, 1);
		subCell.Value = $"Period: {startDate:dd-MMM-yyyy} to {endDate:dd-MMM-yyyy}";
		ws.Range(2, 1, 2, 27).Merge();
		subCell.Style.Font.Italic = true;
		subCell.Style.Font.FontSize = 11.0;
		subCell.Style.Font.FontColor = XLColor.Black;
		subCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
		ws.Row(2).Height = 25.0;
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
			IXLCell cell = ws.Cell(3, col);
			cell.Style.Font.Bold = true;
			cell.Style.Font.FontSize = 11.0;
			cell.Style.Font.FontColor = XLColor.Black;
			cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
			cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
			cell.Style.Border.OutsideBorderColor = XLColor.FromHtml("#CBD5E1");
		}
		ws.Row(3).Height = 22.0;
		string[] headers = new string[27]
		{
			"Month", "Quick Check", "Pre-Offer", "Mthly %", "Accum %", "Pre-Offer Approved", "Pre-Offer Approved %", "Afford", "Mthly %", "Accum %",
			"Auth", "Au. to Pre-offer", "Pre-Offer to Approved Accum %", "Auth.to Total Apps", "Auth.to Total Accum %", "AU to AFF", "Auth to Afford Accum %", "Avg Size Deals", "Avg GP Deals", "Rejected",
			"Mthly %", "Accum %", "Still Pending", "% Pending", "Quick Check to Affordability", "Affordability to Approval", "Quick Check to Approval"
		};
		for (int i = 0; i < headers.Length; i++)
		{
			IXLCell cell2 = ws.Cell(4, i + 1);
			cell2.Value = headers[i];
			cell2.Style.Font.Bold = true;
			cell2.Style.Font.FontSize = 12.0;
			cell2.Style.Font.FontColor = XLColor.Black;
			cell2.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
			cell2.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
			cell2.Style.Alignment.TextRotation = 90;
			cell2.Style.Alignment.WrapText = true;
			cell2.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
			cell2.Style.Border.OutsideBorderColor = XLColor.FromHtml("#CBD5E1");
		}
		ws.Row(4).Height = 130.0;
		int lastRow = 4 + reportRows.Count;
		for (int i2 = 0; i2 < reportRows.Count; i2++)
		{
			int r = 5 + i2;
			CreditVettingMonthlyRow rowData = reportRows[i2];
			ws.Cell(r, 1).Value = rowData.MonthLabel;
			ws.Cell(r, 2).Value = rowData.QuickCheck;
			ws.Cell(r, 3).Value = rowData.PreOffer;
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
			ws.Cell(r, 18).Value = rowData.MthAvgLoan.GetValueOrDefault();
			ws.Cell(r, 19).Value = rowData.MthAvgGP.GetValueOrDefault();
			ws.Cell(r, 20).Value = rowData.Declined;
			ws.Cell(r, 21).FormulaA1 = $"=IF(B{r}>0, T{r}/B{r}, 0)";
			ws.Cell(r, 22).FormulaA1 = $"=IF(SUM(B$5:B{r})>0, SUM(T$5:T{r})/SUM(B$5:B{r}), 0)";
			ws.Cell(r, 23).Value = rowData.Pending;
			ws.Cell(r, 24).FormulaA1 = $"=IF(B{r}>0, W{r}/B{r}, 0)";
			ws.Cell(r, 25).Value = FormatTimeSpan(rowData.AvgQuickCheckToAffordability);
			ws.Cell(r, 26).Value = FormatTimeSpan(rowData.AvgAffordabilityToApproval);
			ws.Cell(r, 27).Value = FormatTimeSpan(rowData.AvgQuickCheckToApproval);
			ws.Row(r).Height = 20.0;
			ws.Cell(r, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
			ws.Cell(r, 25).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
			ws.Cell(r, 26).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
			ws.Cell(r, 27).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
			for (int col2 = 2; col2 <= 24; col2++)
			{
				ws.Cell(r, col2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
			}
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
			for (int col3 = 1; col3 <= 27; col3++)
			{
				IXLCell cell3 = ws.Cell(r, col3);
				cell3.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
				cell3.Style.Border.OutsideBorderColor = XLColor.FromHtml("#E2E8F0");
			}
		}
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
		List<double> qcToAffordSecs = (from creditVettingMonthlyRow in reportRows
			where creditVettingMonthlyRow.AvgQuickCheckToAffordability.HasValue
			select creditVettingMonthlyRow.AvgQuickCheckToAffordability.Value.TotalSeconds).ToList();
		if (qcToAffordSecs.Any())
		{
			ws.Cell(avgRow, 25).Value = FormatTimeSpan(TimeSpan.FromSeconds(qcToAffordSecs.Average()));
		}
		else
		{
			ws.Cell(avgRow, 25).Value = " D   H   M";
		}
		List<double> affordToApproveSecs = (from creditVettingMonthlyRow in reportRows
			where creditVettingMonthlyRow.AvgAffordabilityToApproval.HasValue
			select creditVettingMonthlyRow.AvgAffordabilityToApproval.Value.TotalSeconds).ToList();
		if (affordToApproveSecs.Any())
		{
			ws.Cell(avgRow, 26).Value = FormatTimeSpan(TimeSpan.FromSeconds(affordToApproveSecs.Average()));
		}
		else
		{
			ws.Cell(avgRow, 26).Value = " D   H   M";
		}
		List<double> qcToApproveSecs = (from creditVettingMonthlyRow in reportRows
			where creditVettingMonthlyRow.AvgQuickCheckToApproval.HasValue
			select creditVettingMonthlyRow.AvgQuickCheckToApproval.Value.TotalSeconds).ToList();
		if (qcToApproveSecs.Any())
		{
			ws.Cell(avgRow, 27).Value = FormatTimeSpan(TimeSpan.FromSeconds(qcToApproveSecs.Average()));
		}
		else
		{
			ws.Cell(avgRow, 27).Value = " D   H   M";
		}
		ws.Row(avgRow).Height = 22.0;
		ws.Row(avgRow).Style.Font.Bold = true;
		ws.Cell(avgRow, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
		ws.Cell(avgRow, 25).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
		ws.Cell(avgRow, 26).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
		ws.Cell(avgRow, 27).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
		for (int col4 = 2; col4 <= 24; col4++)
		{
			ws.Cell(avgRow, col4).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
		}
		ws.Cell(avgRow, 2).Style.NumberFormat.Format = "#,##0";
		ws.Cell(avgRow, 3).Style.NumberFormat.Format = "#,##0";
		ws.Cell(avgRow, 4).Style.NumberFormat.Format = "0%";
		ws.Cell(avgRow, 5).Style.NumberFormat.Format = "0%";
		ws.Cell(avgRow, 6).Style.NumberFormat.Format = "#,##0";
		ws.Cell(avgRow, 7).Style.NumberFormat.Format = "0%";
		ws.Cell(avgRow, 8).Style.NumberFormat.Format = "#,##0";
		ws.Cell(avgRow, 9).Style.NumberFormat.Format = "0%";
		ws.Cell(avgRow, 10).Style.NumberFormat.Format = "0%";
		ws.Cell(avgRow, 11).Style.NumberFormat.Format = "#,##0";
		ws.Cell(avgRow, 12).Style.NumberFormat.Format = "0%";
		ws.Cell(avgRow, 13).Style.NumberFormat.Format = "0%";
		ws.Cell(avgRow, 14).Style.NumberFormat.Format = "0%";
		ws.Cell(avgRow, 15).Style.NumberFormat.Format = "0%";
		ws.Cell(avgRow, 16).Style.NumberFormat.Format = "0%";
		ws.Cell(avgRow, 17).Style.NumberFormat.Format = "0%";
		ws.Cell(avgRow, 18).Style.NumberFormat.Format = "#,##0";
		ws.Cell(avgRow, 19).Style.NumberFormat.Format = "#,##0";
		ws.Cell(avgRow, 20).Style.NumberFormat.Format = "#,##0";
		ws.Cell(avgRow, 21).Style.NumberFormat.Format = "0%";
		ws.Cell(avgRow, 22).Style.NumberFormat.Format = "0%";
		ws.Cell(avgRow, 23).Style.NumberFormat.Format = "#,##0";
		ws.Cell(avgRow, 24).Style.NumberFormat.Format = "0%";
		for (int col5 = 1; col5 <= 27; col5++)
		{
			IXLCell cell4 = ws.Cell(avgRow, col5);
			cell4.Style.Border.TopBorder = XLBorderStyleValues.Thin;
			cell4.Style.Border.TopBorderColor = XLColor.FromHtml("#CBD5E1");
			cell4.Style.Border.BottomBorder = XLBorderStyleValues.Double;
			cell4.Style.Border.BottomBorderColor = XLColor.FromHtml("#94A3B8");
			cell4.Style.Border.LeftBorder = XLBorderStyleValues.Thin;
			cell4.Style.Border.LeftBorderColor = XLColor.FromHtml("#E2E8F0");
			cell4.Style.Border.RightBorder = XLBorderStyleValues.Thin;
			cell4.Style.Border.RightBorderColor = XLColor.FromHtml("#E2E8F0");
		}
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
			List<CreditVettingMonthlyRow> last6Rows = reportRows.Skip(Math.Max(0, reportRows.Count - 6)).ToList();
			List<double> qcToAffordSecs6 = (from creditVettingMonthlyRow in last6Rows
				where creditVettingMonthlyRow.AvgQuickCheckToAffordability.HasValue
				select creditVettingMonthlyRow.AvgQuickCheckToAffordability.Value.TotalSeconds).ToList();
			if (qcToAffordSecs6.Any())
			{
				ws.Cell(sixMonthRow, 25).Value = FormatTimeSpan(TimeSpan.FromSeconds(qcToAffordSecs6.Average()));
			}
			else
			{
				ws.Cell(sixMonthRow, 25).Value = " D   H   M";
			}
			List<double> affordToApproveSecs6 = (from creditVettingMonthlyRow in last6Rows
				where creditVettingMonthlyRow.AvgAffordabilityToApproval.HasValue
				select creditVettingMonthlyRow.AvgAffordabilityToApproval.Value.TotalSeconds).ToList();
			if (affordToApproveSecs6.Any())
			{
				ws.Cell(sixMonthRow, 26).Value = FormatTimeSpan(TimeSpan.FromSeconds(affordToApproveSecs6.Average()));
			}
			else
			{
				ws.Cell(sixMonthRow, 26).Value = " D   H   M";
			}
			List<double> qcToApproveSecs6 = (from creditVettingMonthlyRow in last6Rows
				where creditVettingMonthlyRow.AvgQuickCheckToApproval.HasValue
				select creditVettingMonthlyRow.AvgQuickCheckToApproval.Value.TotalSeconds).ToList();
			if (qcToApproveSecs6.Any())
			{
				ws.Cell(sixMonthRow, 27).Value = FormatTimeSpan(TimeSpan.FromSeconds(qcToApproveSecs6.Average()));
			}
			else
			{
				ws.Cell(sixMonthRow, 27).Value = " D   H   M";
			}
			ws.Row(sixMonthRow).Height = 22.0;
			ws.Row(sixMonthRow).Style.Font.Bold = true;
			ws.Cell(sixMonthRow, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
			ws.Cell(sixMonthRow, 25).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
			ws.Cell(sixMonthRow, 26).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
			ws.Cell(sixMonthRow, 27).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
			for (int col6 = 2; col6 <= 24; col6++)
			{
				ws.Cell(sixMonthRow, col6).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
			}
			ws.Cell(sixMonthRow, 2).Style.NumberFormat.Format = "#,##0";
			ws.Cell(sixMonthRow, 3).Style.NumberFormat.Format = "#,##0";
			ws.Cell(sixMonthRow, 4).Style.NumberFormat.Format = "0%";
			ws.Cell(sixMonthRow, 5).Style.NumberFormat.Format = "0%";
			ws.Cell(sixMonthRow, 6).Style.NumberFormat.Format = "#,##0";
			ws.Cell(sixMonthRow, 7).Style.NumberFormat.Format = "0%";
			ws.Cell(sixMonthRow, 8).Style.NumberFormat.Format = "#,##0";
			ws.Cell(sixMonthRow, 9).Style.NumberFormat.Format = "0%";
			ws.Cell(sixMonthRow, 10).Style.NumberFormat.Format = "0%";
			ws.Cell(sixMonthRow, 11).Style.NumberFormat.Format = "#,##0";
			ws.Cell(sixMonthRow, 12).Style.NumberFormat.Format = "0%";
			ws.Cell(sixMonthRow, 13).Style.NumberFormat.Format = "0%";
			ws.Cell(sixMonthRow, 14).Style.NumberFormat.Format = "0%";
			ws.Cell(sixMonthRow, 15).Style.NumberFormat.Format = "0%";
			ws.Cell(sixMonthRow, 16).Style.NumberFormat.Format = "0%";
			ws.Cell(sixMonthRow, 17).Style.NumberFormat.Format = "0%";
			ws.Cell(sixMonthRow, 18).Style.NumberFormat.Format = "#,##0";
			ws.Cell(sixMonthRow, 19).Style.NumberFormat.Format = "#,##0";
			ws.Cell(sixMonthRow, 20).Style.NumberFormat.Format = "#,##0";
			ws.Cell(sixMonthRow, 21).Style.NumberFormat.Format = "0%";
			ws.Cell(sixMonthRow, 22).Style.NumberFormat.Format = "0%";
			ws.Cell(sixMonthRow, 23).Style.NumberFormat.Format = "#,##0";
			ws.Cell(sixMonthRow, 24).Style.NumberFormat.Format = "0%";
			for (int col7 = 1; col7 <= 27; col7++)
			{
				IXLCell cell5 = ws.Cell(sixMonthRow, col7);
				cell5.Style.Border.TopBorder = XLBorderStyleValues.Thin;
				cell5.Style.Border.TopBorderColor = XLColor.FromHtml("#CBD5E1");
				cell5.Style.Border.BottomBorder = XLBorderStyleValues.Double;
				cell5.Style.Border.BottomBorderColor = XLColor.FromHtml("#94A3B8");
				cell5.Style.Border.LeftBorder = XLBorderStyleValues.Thin;
				cell5.Style.Border.LeftBorderColor = XLColor.FromHtml("#E2E8F0");
				cell5.Style.Border.RightBorder = XLBorderStyleValues.Thin;
				cell5.Style.Border.RightBorderColor = XLColor.FromHtml("#E2E8F0");
			}
		}
		for (int rowIdx = 1; rowIdx <= lastRow + 2; rowIdx++)
		{
			for (int colIdx = 1; colIdx <= 27; colIdx++)
			{
				ws.Cell(rowIdx, colIdx).Style.Font.FontName = "Segoe UI";
			}
		}
		// Recalculate formulas first
		workbook.RecalculateAllFormulas();

		// Set explicit compact column widths to match desired layout and prevent server-side AdjustToContents font/recalculation issues (####)
		ws.Column(1).Width = 12;   // Month label
		
		// Integer columns (9 width)
		ws.Column(2).Width = 9;    // Quick Check
		ws.Column(3).Width = 9;    // Pre-Offer
		ws.Column(6).Width = 9;    // Pre-Offer Approved
		ws.Column(8).Width = 9;    // Afford
		ws.Column(11).Width = 9;   // Auth
		ws.Column(20).Width = 9;   // Rejected
		ws.Column(23).Width = 9;   // Still Pending
		
		// Percentage columns (8 width)
		ws.Column(4).Width = 8;    // Mthly %
		ws.Column(5).Width = 8;    // Accum %
		ws.Column(7).Width = 8;    // Pre-Offer Approved %
		ws.Column(9).Width = 8;    // Mthly %
		ws.Column(10).Width = 8;   // Accum %
		ws.Column(12).Width = 8;   // Au. to Pre-offer
		ws.Column(13).Width = 8;   // Pre-Offer to Approved Accum %
		ws.Column(14).Width = 8;   // Auth.to Total Apps
		ws.Column(15).Width = 8;   // Auth.to Total Accum %
		ws.Column(16).Width = 8;   // AU to AFF
		ws.Column(17).Width = 8;   // Auth to Afford Accum %
		ws.Column(21).Width = 8;   // Mthly %
		ws.Column(22).Width = 8;   // Accum %
		ws.Column(24).Width = 8;   // % Pending
		
		// Deal Value columns (12 width)
		ws.Column(18).Width = 12;  // Avg Size Deals
		ws.Column(19).Width = 12;  // Avg GP Deals
		
		// Duration columns (15 width)
		ws.Column(25).Width = 15;  // Quick Check to Affordability
		ws.Column(26).Width = 15;  // Affordability to Approval
		ws.Column(27).Width = 15;  // Quick Check to Approval
		using MemoryStream stream = new MemoryStream();
		workbook.SaveAs(stream);
		return stream.ToArray();
	}

    public async Task<byte[]> GenerateOutstandingDealsReportAsync(string startDateStr, string endDateStr)
    {
        clsDatabase _db = new clsDatabase();
        DateTime startDate;
        DateTime endDate;

        if (!DateTime.TryParse(startDateStr, out startDate))
        {
            startDate = DateTime.Today.AddDays(-30);
        }
        if (!DateTime.TryParse(endDateStr, out endDate))
        {
            endDate = DateTime.Today;
        }

        if (startDate > endDate)
        {
            var temp = startDate;
            startDate = endDate;
            endDate = temp;
        }

        DateTime endDateLimit = endDate.Date.AddDays(1);

        string appsSql = @"
            SELECT 
                ad.ApplicationID,
                ad.DateApplyed,
                ad.Appr_Decl,
                ad.DeclineBy,
                ad.ApprovedDatetime,
                ad.AgreedDateTime,
                ad.DataCapturedDate,
                ad.EmplymentconfirmedDateTime,
                ad.ClientconfirmedDateTime
            FROM dbo.ApplicationData ad
            WHERE ad.Firstname1 <> 'Test' 
              AND ad.MonthEnd IS NULL
              AND (ad.isStaffLoan IS NULL OR ad.isStaffLoan = 0)
              AND ad.DateApplyed <= @EndDateLimit";

        string logsSql = @"
            SELECT 
                apl.ApplicationID, 
                apl.Status, 
                MAX(apl.StartDate) AS StatusDate
            FROM dbo.ApplicationProgressLog apl
            INNER JOIN dbo.ApplicationData ad ON apl.ApplicationID = ad.ApplicationID
            WHERE apl.Status IN ('Declined', 'Cancelled')
              AND ad.Firstname1 <> 'Test' 
              AND ad.MonthEnd IS NULL
              AND (ad.isStaffLoan IS NULL OR ad.isStaffLoan = 0)
              AND ad.DateApplyed <= @EndDateLimit
            GROUP BY apl.ApplicationID, apl.Status";

        var allApps = new List<OutstandingRawApp>();
        using (var connection = new SqlConnection(_db.ConnectionString()))
        {
            await connection.OpenAsync();
            
            var apps = await connection.QueryAsync<OutstandingRawApp>(appsSql, new { EndDateLimit = endDateLimit });
            var logs = await connection.QueryAsync<ProgressLogTimeRow>(logsSql, new { EndDateLimit = endDateLimit });
            
            var logLookup = logs.GroupBy(l => l.ApplicationID)
                                .ToDictionary(g => g.Key, g => g.ToDictionary(l => l.Status, l => l.StatusDate));

            foreach (var app in apps)
            {
                if (logLookup.TryGetValue(app.ApplicationID, out var appLogs))
                {
                    if (appLogs.TryGetValue("Declined", out var decDate))
                    {
                        app.DeclinedDatetime = decDate;
                    }
                    if (appLogs.TryGetValue("Cancelled", out var cancDate))
                    {
                        app.CancelledDatetime = cancDate;
                    }
                }
                allApps.Add(app);
            }
        }

        var dailyRows = new List<OutstandingDailyRow>();
        DateTime currentDay = startDate.Date;
        while (currentDay <= endDate.Date)
        {
            var bFwdApps = allApps.Where(a => 
                a.DateApplyed.HasValue && 
                a.DateApplyed.Value.Date < currentDay &&
                (a.FinalStatusDate == null || a.FinalStatusDate.Value.Date >= currentDay)
            ).ToList();

            int docsCount = bFwdApps.Count(a => 
                a.AgreedDateTime.HasValue && 
                a.AgreedDateTime.Value.Date < currentDay && 
                (a.DataCapturedDate == null || a.DataCapturedDate.Value.Date >= currentDay)
            );

            int empCount = bFwdApps.Count(a => 
                a.DataCapturedDate.HasValue && 
                a.DataCapturedDate.Value.Date < currentDay && 
                (a.EmplymentconfirmedDateTime == null || a.EmplymentconfirmedDateTime.Value.Date >= currentDay)
            );

            int decideCount = bFwdApps.Count(a => 
                a.EmplymentconfirmedDateTime.HasValue && 
                a.EmplymentconfirmedDateTime.Value.Date < currentDay && 
                (a.FinalStatusDate == null || a.FinalStatusDate.Value.Date >= currentDay)
            );

            var newApps = allApps.Where(a => 
                a.DateApplyed.HasValue && 
                a.DateApplyed.Value.Date == currentDay
            ).ToList();

            int qDecCount = newApps.Count(a => 
                a.Appr_Decl == "D" && 
                a.DeclineBy == "System" && 
                a.DeclinedDatetime.HasValue && 
                a.DeclinedDatetime.Value.Date == currentDay
            );

            int qAppCount = newApps.Count - qDecCount;

            int approvedCount = allApps.Count(a => 
                a.Appr_Decl == "A" && 
                a.ApprovedDatetime.HasValue && 
                a.ApprovedDatetime.Value.Date == currentDay
            );

            int declinedCount = allApps.Count(a => 
                (a.Appr_Decl == "D" || a.Appr_Decl == "C") && 
                a.FinalStatusDate.HasValue && 
                a.FinalStatusDate.Value.Date == currentDay
            );

            int totalCount = bFwdApps.Count + newApps.Count;
            int cFwdCount = totalCount - approvedCount - declinedCount;

            dailyRows.Add(new OutstandingDailyRow
            {
                Date = currentDay,
                BFwd = bFwdApps.Count,
                Docs = docsCount,
                Emp = empCount,
                Decide = decideCount,
                NewApp = newApps.Count,
                QDec = qDecCount,
                QApp = qAppCount,
                Total = totalCount,
                Approved = approvedCount,
                Declined = declinedCount,
                CFwd = cFwdCount
            });

            currentDay = currentDay.AddDays(1);
        }

        for (int i = 0; i < dailyRows.Count; i++)
        {
            var row = dailyRows[i];
            if (i < dailyRows.Count - 1)
            {
                row.Differ = row.CFwd - dailyRows[i + 1].BFwd;
            }
            else
            {
                DateTime nextDay = endDate.AddDays(1).Date;
                var nextBFwdCount = allApps.Count(a => 
                    a.DateApplyed.HasValue && 
                    a.DateApplyed.Value.Date < nextDay &&
                    (a.FinalStatusDate == null || a.FinalStatusDate.Value.Date >= nextDay)
                );
                row.Differ = row.CFwd - nextBFwdCount;
            }
        }

        using (var workbook = new XLWorkbook())
        {
            var ws = workbook.Worksheets.Add("Outstanding Deals Balances");
            ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;
            ws.PageSetup.PaperSize = XLPaperSize.A4Paper;
            ws.PageSetup.FitToPages(1, 0);
            ws.ShowGridLines = true;

            ws.Cell(1, 1).Value = "CHALLENOR FINANCE CC";
            ws.Cell(1, 1).Style.Font.Bold = true;
            ws.Cell(1, 1).Style.Font.FontSize = 14;

            ws.Cell(2, 1).Value = "Outstanding Deals Balances";
            ws.Cell(2, 1).Style.Font.Bold = true;
            ws.Cell(2, 1).Style.Font.FontSize = 12;

            ws.Cell(3, 1).Value = $"from {startDate:dd/MM/yyyy} to {endDate:dd/MM/yyyy}";
            ws.Cell(3, 1).Style.Font.Italic = true;
            ws.Cell(3, 1).Style.Font.FontSize = 10;

            string[] headers = new string[] {
                "Date", "B/Fwd", "Docs", "Emp", "Decide", "NewApp", "QDec", "QApp", "Total", "Approved", "Declined", "C/Fwd", "Differ"
            };

            int headerRow = 5;
            for (int col = 1; col <= headers.Length; col++)
            {
                var cell = ws.Cell(headerRow, col);
                cell.Value = headers[col - 1];
                cell.Style.Font.Bold = true;
                cell.Style.Font.FontSize = 10;
                cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                cell.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
            }

            int startDataRow = 6;
            int currentRow = startDataRow;
            foreach (var row in dailyRows)
            {
                ws.Cell(currentRow, 1).Value = row.Date.ToString("dd/MM/yyyy");
                ws.Cell(currentRow, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                ws.Cell(currentRow, 2).Value = row.BFwd;
                ws.Cell(currentRow, 3).Value = row.Docs;
                ws.Cell(currentRow, 4).Value = row.Emp;
                ws.Cell(currentRow, 5).Value = row.Decide;
                ws.Cell(currentRow, 6).Value = row.NewApp;
                ws.Cell(currentRow, 7).Value = row.QDec;
                ws.Cell(currentRow, 8).Value = row.QApp;
                ws.Cell(currentRow, 9).Value = row.Total;
                ws.Cell(currentRow, 10).Value = row.Approved;
                ws.Cell(currentRow, 11).Value = row.Declined;
                ws.Cell(currentRow, 12).Value = row.CFwd;
                ws.Cell(currentRow, 13).Value = row.Differ;

                for (int col = 2; col <= 13; col++)
                {
                    ws.Cell(currentRow, col).Style.NumberFormat.Format = "#,##0";
                    ws.Cell(currentRow, col).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                }
                currentRow++;
            }

            int totalsRow = currentRow;
            ws.Cell(totalsRow, 1).Value = "Totals:";
            ws.Cell(totalsRow, 1).Style.Font.Bold = true;
            ws.Cell(totalsRow, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            string[] colLetters = new string[] { "B", "C", "D", "E", "F", "G", "H", "I", "J", "K", "L", "M" };
            for (int i = 0; i < colLetters.Length; i++)
            {
                string colLetter = colLetters[i];
                var cell = ws.Cell(totalsRow, i + 2);
                cell.FormulaA1 = $"=SUM({colLetter}{startDataRow}:{colLetter}{totalsRow - 1})";
                cell.Style.Font.Bold = true;
                cell.Style.NumberFormat.Format = "#,##0";
                cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
            }

            for (int col = 1; col <= 13; col++)
            {
                ws.Cell(totalsRow, col).Style.Border.TopBorder = XLBorderStyleValues.Thin;
                ws.Cell(totalsRow, col).Style.Border.BottomBorder = XLBorderStyleValues.Double;
            }

            int authRateRow = totalsRow + 2;
            ws.Cell(authRateRow, 1).Value = "AuthRate:";
            ws.Cell(authRateRow, 1).Style.Font.Bold = true;
            
            var authRateCell = ws.Cell(authRateRow, 2);
            authRateCell.FormulaA1 = $"=ROUND(IF(F{totalsRow}>0, J{totalsRow}/F{totalsRow}*100, 0), 2)";
            authRateCell.Style.Font.Bold = true;
            authRateCell.Style.NumberFormat.Format = "0.00";
            authRateCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;

            ws.Columns().AdjustToContents();

            using (var stream = new MemoryStream())
            {
                workbook.SaveAs(stream);
                return stream.ToArray();
            }
        }
    }

    private class OutstandingRawApp
    {
        public int ApplicationID { get; set; }
        public DateTime? DateApplyed { get; set; }
        public string Appr_Decl { get; set; }
        public string DeclineBy { get; set; }
        public DateTime? ApprovedDatetime { get; set; }
        public DateTime? AgreedDateTime { get; set; }
        public DateTime? DataCapturedDate { get; set; }
        public DateTime? EmplymentconfirmedDateTime { get; set; }
        public DateTime? ClientconfirmedDateTime { get; set; }
        public DateTime? DeclinedDatetime { get; set; }
        public DateTime? CancelledDatetime { get; set; }

        public DateTime? FinalStatusDate
        {
            get
            {
                if (Appr_Decl == "A") return ApprovedDatetime ?? DateApplyed;
                if (Appr_Decl == "D") return DeclinedDatetime ?? DateApplyed;
                if (Appr_Decl == "C") return CancelledDatetime ?? DateApplyed;
                return null;
            }
        }
    }

    private class ProgressLogTimeRow
    {
        public int ApplicationID { get; set; }
        public string Status { get; set; }
        public DateTime StatusDate { get; set; }
    }

    private class OutstandingDailyRow
    {
        public DateTime Date { get; set; }
        public int BFwd { get; set; }
        public int Docs { get; set; }
        public int Emp { get; set; }
        public int Decide { get; set; }
        public int NewApp { get; set; }
        public int QDec { get; set; }
        public int QApp { get; set; }
        public int Total { get; set; }
        public int Approved { get; set; }
        public int Declined { get; set; }
        public int CFwd { get; set; }
        public int Differ { get; set; }
    }

    public async Task<byte[]> GenerateSalesStatsByAreaCodeReportAsync_OLD(string monthEnd)
    {
        clsDatabase dbHelper = new clsDatabase();
        string connectionString = dbHelper.ConnectionString();

        int targetMonth;
        int targetYear;
        if (string.IsNullOrEmpty(monthEnd) || monthEnd.Equals("Current", StringComparison.OrdinalIgnoreCase) || monthEnd.Equals("null", StringComparison.OrdinalIgnoreCase))
        {
            DateTime? maxClosedDate = null;
            try
            {
                using SqlConnection connection = new SqlConnection(connectionString);
                await connection.OpenAsync();
                foreach (string me in await connection.QueryAsync<string>("SELECT DISTINCT MonthEnd FROM ApplicationData WHERE MonthEnd IS NOT NULL AND MonthEnd LIKE '[0-9][0-9]-[0-9][0-9][0-9][0-9]'"))
                {
                    if (DateTime.TryParseExact(me, "MM-yyyy", null, System.Globalization.DateTimeStyles.None, out var parsedDate) && (!maxClosedDate.HasValue || parsedDate > maxClosedDate.Value))
                    {
                        maxClosedDate = parsedDate;
                    }
                }
            }
            catch (Exception)
            {
            }
            if (maxClosedDate.HasValue)
            {
                DateTime nextMonthDate = maxClosedDate.Value;
                targetMonth = nextMonthDate.Month;
                targetYear = nextMonthDate.Year;
            }
            else
            {
                DateTime today = DateTime.Today;
                if (today.Day >= 21)
                {
                    DateTime nextMonth = today.AddMonths(1);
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
        }
        else
        {
            string[] parts = monthEnd.Split('-');
            if (parts.Length != 2 || !int.TryParse(parts[0], out var m) || !int.TryParse(parts[1], out var y))
            {
                throw new ArgumentException("Invalid monthEnd format. Expected MM-yyyy.");
            }
            targetMonth = m;
            targetYear = y;
        }

        // Find the template file
        string templateFileName = "Wizard-sales-stats-by-area-code.xlsx";
        string templatePath = "";
        
        // Check direct paths first
        string[] directPaths = new[]
        {
            Path.Combine(AppContext.BaseDirectory, templateFileName),
            Path.Combine(AppContext.BaseDirectory, "bin", templateFileName),
            Path.Combine(AppContext.BaseDirectory, "Reports", templateFileName),
            Path.Combine(@"C:\Hosting\ChallenorFinance\Reports", templateFileName),
            Path.Combine(@"C:\Hosting\ChallenorFinance", templateFileName)
        };

        foreach (var path in directPaths)
        {
            if (File.Exists(path))
            {
                templatePath = path;
                break;
            }
        }

        if (string.IsNullOrEmpty(templatePath))
        {
            // Fallback to searching parent directories
            string currentDir = AppContext.BaseDirectory;
            for (int i = 0; i < 10; i++)
            {
                string testPath = Path.Combine(currentDir, templateFileName);
                if (File.Exists(testPath))
                {
                    templatePath = testPath;
                    break;
                }
                string testPathBin = Path.Combine(currentDir, "bin", templateFileName);
                if (File.Exists(testPathBin))
                {
                    templatePath = testPathBin;
                    break;
                }
                string parent = Directory.GetParent(currentDir)?.FullName;
                if (string.IsNullOrEmpty(parent) || parent == currentDir) break;
                currentDir = parent;
            }
        }

        if (string.IsNullOrEmpty(templatePath))
        {
            throw new FileNotFoundException($"Excel template file '{templateFileName}' could not be found. Checked AppContext.BaseDirectory, bin subfolder, parent folders, and C:\\Hosting\\ChallenorFinance\\Reports\\");
        }

        // Copy template to a temp file
        string tempFilePath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}_{templateFileName}");
        File.Copy(templatePath, tempFilePath, true);

        try
        {
            using (var workbook = new XLWorkbook(tempFilePath))
            {
                // Hardcode historical formulas (prior to May 2026) for the sheets we keep
                var sheetsToKeep = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "Company",
                    "Greg SLS1",
                    "Ash SLS3",
                    "Rowna - S017",
                    "Nomfa S015",
                    "Limpopo - Deli S018",
                    "Unati (SL19)",
                    "OFFICE"
                };

                foreach (var wsName in sheetsToKeep)
                {
                    if (workbook.TryGetWorksheet(wsName, out var ws))
                    {
                        int maxHardcodeRow = GetRowIndexForMonth(wsName, 2026, 4);
                        if (maxHardcodeRow >= 5)
                        {
                            for (int r = 5; r <= maxHardcodeRow; r++)
                            {
                                int lastCol = ws.LastColumnUsed()?.ColumnNumber() ?? 30;
                                for (int c = 2; c <= lastCol; c++)
                                {
                                    var cell = ws.Cell(r, c);
                                    if (cell.HasFormula)
                                    {
                                        var val = cell.Value;
                                        cell.FormulaA1 = "";
                                        cell.Value = val;
                                    }
                                }
                            }
                        }
                    }
                }

                // Delete all worksheets that are not in the keep list
                var allSheetNames = workbook.Worksheets.Select(w => w.Name).ToList();
                foreach (var name in allSheetNames)
                {
                    if (!sheetsToKeep.Contains(name))
                    {
                        workbook.Worksheets.Delete(name);
                    }
                }

                // Determine months to populate: May 2026 to targetMonth
                DateTime startMonthEnd = new DateTime(2026, 5, 20);
                DateTime targetMonthEnd = new DateTime(targetYear, targetMonth, 20);

                List<DateTime> monthsToPopulate = new List<DateTime>();
                DateTime currDate = startMonthEnd;
                while (currDate <= targetMonthEnd)
                {
                    monthsToPopulate.Add(currDate);
                    currDate = currDate.AddMonths(1);
                    currDate = new DateTime(currDate.Year, currDate.Month, 20);
                }

                if (monthsToPopulate.Count > 0)
                {
                    using (SqlConnection conn = new SqlConnection(connectionString))
                    {
                        await conn.OpenAsync();

                        foreach (var mEnd in monthsToPopulate)
                        {
                            string currMonthEndStr = $"{mEnd.Month:D2}-{mEnd.Year}";
                            DateTime currStartDate = new DateTime(mEnd.Year, mEnd.Month, 21).AddMonths(-1);
                            DateTime currEndDate = mEnd;
                            DateTime currSixMonthsAgo = currEndDate.AddMonths(-6);
                            DateTime currTwelveMonthsAgo = currEndDate.AddMonths(-12);
                            DateTime currFourWeeksAgo = currEndDate.AddDays(-28);

                            // Months for last 3 months
                            DateTime m1 = currEndDate;
                            DateTime m2 = m1.AddMonths(-1);
                            DateTime m3 = m1.AddMonths(-2);
                            string m1Str = $"{m1.Month:D2}-{m1.Year}";
                            string m2Str = $"{m2.Month:D2}-{m2.Year}";
                            string m3Str = $"{m3.Month:D2}-{m3.Year}";

                            // 1. Concluded Deals GP for all reps
                            string gpQuery = @"
                            WITH NormalizedPWords AS (
                                SELECT 
                                    ID, PName, Role, isActive,
                                    CAST(COALESCE(NULLIF(RepID, ''), NULLIF(DealerID, ''), NULLIF(ConsultentID, '')) AS VARCHAR(50)) AS ActiveCode,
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
                                    MAX(CASE WHEN CurrentRole = 'Rep' AND ISNULL(IsSubRep, 0) = 0 THEN CurrentUserID END) AS RepUserID
                                FROM UserHierarchyPaths
                                GROUP BY StartUserID
                            )
                            SELECT 
                                repInfo.RepCode,
                                ad.ApplicationID,
                                ad.DateApplyed,
                                ad.ApprovedDatetime,
                                ad.Appr_Decl,
                                ad.FinalLoanAmount,
                                ad.AgreedLoanAmount,
                                ad.IntrestRate,
                                ad.FinalTerm,
                                ad.AgreedTerm,
                                ad.Authno,
                                ad.Firstname1
                            FROM ApplicationData ad
                            LEFT JOIN NormalizedPWords startingUser ON CAST(ad.Dealer_code AS VARCHAR(50)) = startingUser.ActiveCode
                            LEFT JOIN HierarchyMap hm ON startingUser.ID = hm.StartUserID
                            LEFT JOIN NormalizedPWords repInfo ON hm.RepUserID = repInfo.ID
                            WHERE ad.Firstname1 <> 'Test'
                              AND ad.MonthEnd = @MonthEnd";

                            var rawDeals = await conn.QueryAsync(gpQuery, new { MonthEnd = currMonthEndStr });
                            var repGPs = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
                            foreach (var deal in rawDeals)
                            {
                                string repCode = deal.RepCode ?? "";
                                if (string.IsNullOrEmpty(repCode)) continue;

                                decimal finalLoanAmt = deal.FinalLoanAmount ?? deal.AgreedLoanAmount ?? 0m;
                                decimal interestRate = deal.IntrestRate ?? 0m;
                                decimal finalTerm = deal.FinalTerm ?? deal.AgreedTerm ?? 0m;
                                string apprDecl = deal.Appr_Decl ?? "";
                                decimal authno = deal.Authno ?? 0m;
                                string firstname1 = deal.Firstname1 ?? "";

                                if (apprDecl != "A" || authno <= 0 || firstname1.Equals("Test", StringComparison.OrdinalIgnoreCase))
                                {
                                    continue;
                                }

                                // Calculate GP using Concluded Deals formula
                                int baseFee = 165;
                                if (interestRate > 30m)
                                {
                                    baseFee = 550;
                                }
                                decimal loanDiff = finalLoanAmt - 1000m;
                                decimal loanFee = 0m;
                                if (loanDiff > 0m)
                                {
                                    loanFee = loanDiff * 0.1m;
                                }
                                decimal adminFee = baseFee + loanFee;
                                decimal maxFee = (interestRate > 30m) ? 2600m : 1050m;
                                if (adminFee > maxFee)
                                {
                                    adminFee = maxFee;
                                }
                                decimal vat = adminFee * 0.15m;
                                double interestAmount = CalculateCumulativeInterest(
                                    Convert.ToDouble(finalLoanAmt + adminFee + vat),
                                    Convert.ToDouble(interestRate / 100m),
                                    Convert.ToInt32(finalTerm)
                                );
                                decimal dealGP = adminFee + (decimal)interestAmount + 60m * finalTerm;

                                if (!repGPs.ContainsKey(repCode))
                                {
                                    repGPs[repCode] = 0m;
                                }
                                repGPs[repCode] += dealGP;
                            }

                            // 2. Targets from database
                            string targetQuery = @"SELECT RepCode, Value FROM dbo.RepTargets WHERE Year = @Year AND Month = @Month";
                            var targetsList = await conn.QueryAsync(targetQuery, new { Year = mEnd.Year, Month = mEnd.Month });
                            var repTargetsDict = targetsList.Where(t => t.RepCode != null).ToDictionary(
                                t => (string)t.RepCode,
                                t => (decimal)t.Value,
                                StringComparer.OrdinalIgnoreCase
                            );

                            // 3. No. of Dlrs
                            string dlrsQuery = @"
                            WITH UserHierarchyPaths AS (
                                SELECT ID AS StartUserID, ID AS CurrentUserID, Role AS CurrentRole, IsSubRep, 0 AS Level FROM dbo.PWords
                                UNION ALL
                                SELECT uhp.StartUserID, parent.ID, parent.Role, parent.IsSubRep, uhp.Level + 1
                                FROM UserHierarchyPaths uhp
                                INNER JOIN dbo.UserHierarchy uh ON uhp.CurrentUserID = uh.ChildID
                                INNER JOIN dbo.PWords parent ON uh.ParentID = parent.ID
                                WHERE (uhp.CurrentRole <> 'Rep' OR ISNULL(uhp.IsSubRep, 0) = 1) AND uhp.Level < 10
                            ),
                            HierarchyMap AS (
                                SELECT StartUserID, MAX(CASE WHEN CurrentRole = 'Rep' AND ISNULL(IsSubRep, 0) = 0 THEN CurrentUserID END) AS RepUserID
                                FROM UserHierarchyPaths GROUP BY StartUserID
                            )
                            SELECT repInfo.RepCode, COUNT(*) AS DealerCount
                            FROM dbo.PWords pw
                            INNER JOIN HierarchyMap hm ON pw.ID = hm.StartUserID
                            INNER JOIN dbo.PWords repInfo ON hm.RepUserID = repInfo.ID
                            WHERE pw.Role = 'Dealer' AND pw.isActive = 1
                              AND (pw.CreatedDate IS NULL OR pw.CreatedDate <= @MonthEndDate)
                            GROUP BY repInfo.RepCode";

                            var dlrsList = await conn.QueryAsync(dlrsQuery, new { MonthEndDate = currEndDate });
                            var repDlrsDict = dlrsList.Where(d => d.RepCode != null).ToDictionary(
                                d => (string)d.RepCode,
                                d => (int)d.DealerCount,
                                StringComparer.OrdinalIgnoreCase
                            );

                            // 4. Months Active 6
                            string active6Query = @"
                            WITH UserHierarchyPaths AS (
                                SELECT ID AS StartUserID, ID AS CurrentUserID, Role AS CurrentRole, IsSubRep, 0 AS Level FROM dbo.PWords
                                UNION ALL
                                SELECT uhp.StartUserID, parent.ID, parent.Role, parent.IsSubRep, uhp.Level + 1
                                FROM UserHierarchyPaths uhp
                                INNER JOIN dbo.UserHierarchy uh ON uhp.CurrentUserID = uh.ChildID
                                INNER JOIN dbo.PWords parent ON uh.ParentID = parent.ID
                                WHERE (uhp.CurrentRole <> 'Rep' OR ISNULL(uhp.IsSubRep, 0) = 1) AND uhp.Level < 10
                            ),
                            HierarchyMap AS (
                                SELECT StartUserID, MAX(CASE WHEN CurrentRole = 'Rep' AND ISNULL(IsSubRep, 0) = 0 THEN CurrentUserID END) AS RepUserID
                                FROM UserHierarchyPaths GROUP BY StartUserID
                            )
                            SELECT repInfo.RepCode, COUNT(DISTINCT ad.Dealer_code) AS Active6Count
                            FROM dbo.ApplicationData ad
                            LEFT JOIN dbo.PWords startingUser ON CAST(ad.Dealer_code AS VARCHAR(50)) = CAST(startingUser.ConsultentID AS VARCHAR(50))
                                OR CAST(ad.Dealer_code AS VARCHAR(50)) = CAST(startingUser.DealerID AS VARCHAR(50))
                                OR CAST(ad.Dealer_code AS VARCHAR(50)) = CAST(startingUser.RepID AS VARCHAR(50))
                            LEFT JOIN HierarchyMap hm ON startingUser.ID = hm.StartUserID
                            LEFT JOIN dbo.PWords repInfo ON hm.RepUserID = repInfo.ID
                            WHERE ad.DateApplyed >= @SixMonthsAgo AND ad.DateApplyed <= @MonthEndDate
                            GROUP BY repInfo.RepCode";

                            var active6List = await conn.QueryAsync(active6Query, new { SixMonthsAgo = currSixMonthsAgo, MonthEndDate = currEndDate });
                            var repActive6Dict = active6List.Where(d => d.RepCode != null).ToDictionary(
                                d => (string)d.RepCode,
                                d => (int)d.Active6Count,
                                StringComparer.OrdinalIgnoreCase
                            );

                            // 5. Months Active 12
                            string active12Query = @"
                            WITH UserHierarchyPaths AS (
                                SELECT ID AS StartUserID, ID AS CurrentUserID, Role AS CurrentRole, IsSubRep, 0 AS Level FROM dbo.PWords
                                UNION ALL
                                SELECT uhp.StartUserID, parent.ID, parent.Role, parent.IsSubRep, uhp.Level + 1
                                FROM UserHierarchyPaths uhp
                                INNER JOIN dbo.UserHierarchy uh ON uhp.CurrentUserID = uh.ChildID
                                INNER JOIN dbo.PWords parent ON uh.ParentID = parent.ID
                                WHERE (uhp.CurrentRole <> 'Rep' OR ISNULL(uhp.IsSubRep, 0) = 1) AND uhp.Level < 10
                            ),
                            HierarchyMap AS (
                                SELECT StartUserID, MAX(CASE WHEN CurrentRole = 'Rep' AND ISNULL(IsSubRep, 0) = 0 THEN CurrentUserID END) AS RepUserID
                                FROM UserHierarchyPaths GROUP BY StartUserID
                            )
                            SELECT repInfo.RepCode, COUNT(DISTINCT ad.Dealer_code) AS Active12Count
                            FROM dbo.ApplicationData ad
                            LEFT JOIN dbo.PWords startingUser ON CAST(ad.Dealer_code AS VARCHAR(50)) = CAST(startingUser.ConsultentID AS VARCHAR(50))
                                OR CAST(ad.Dealer_code AS VARCHAR(50)) = CAST(startingUser.DealerID AS VARCHAR(50))
                                OR CAST(ad.Dealer_code AS VARCHAR(50)) = CAST(startingUser.RepID AS VARCHAR(50))
                            LEFT JOIN HierarchyMap hm ON startingUser.ID = hm.StartUserID
                            LEFT JOIN dbo.PWords repInfo ON hm.RepUserID = repInfo.ID
                            WHERE ad.DateApplyed >= @TwelveMonthsAgo AND ad.DateApplyed <= @MonthEndDate
                            GROUP BY repInfo.RepCode";

                            var active12List = await conn.QueryAsync(active12Query, new { TwelveMonthsAgo = currTwelveMonthsAgo, MonthEndDate = currEndDate });
                            var repActive12Dict = active12List.Where(d => d.RepCode != null).ToDictionary(
                                d => (string)d.RepCode,
                                d => (int)d.Active12Count,
                                StringComparer.OrdinalIgnoreCase
                            );

                            // 6. New dealer
                            string newDealerQuery = @"
                            WITH UserHierarchyPaths AS (
                                SELECT ID AS StartUserID, ID AS CurrentUserID, Role AS CurrentRole, IsSubRep, 0 AS Level FROM dbo.PWords
                                UNION ALL
                                SELECT uhp.StartUserID, parent.ID, parent.Role, parent.IsSubRep, uhp.Level + 1
                                FROM UserHierarchyPaths uhp
                                INNER JOIN dbo.UserHierarchy uh ON uhp.CurrentUserID = uh.ChildID
                                INNER JOIN dbo.PWords parent ON uh.ParentID = parent.ID
                                WHERE (uhp.CurrentRole <> 'Rep' OR ISNULL(uhp.IsSubRep, 0) = 1) AND uhp.Level < 10
                            ),
                            HierarchyMap AS (
                                SELECT StartUserID, MAX(CASE WHEN CurrentRole = 'Rep' AND ISNULL(IsSubRep, 0) = 0 THEN CurrentUserID END) AS RepUserID
                                FROM UserHierarchyPaths GROUP BY StartUserID
                            )
                            SELECT repInfo.RepCode, COUNT(*) AS NewDealerCount
                            FROM dbo.PWords pw
                            INNER JOIN HierarchyMap hm ON pw.ID = hm.StartUserID
                            INNER JOIN dbo.PWords repInfo ON hm.RepUserID = repInfo.ID
                            WHERE pw.Role = 'Dealer' AND pw.isActive = 1
                              AND pw.CreatedDate >= @StartDate AND pw.CreatedDate <= @EndDate
                            GROUP BY repInfo.RepCode";

                            var newDealerList = await conn.QueryAsync(newDealerQuery, new { StartDate = currStartDate, EndDate = currEndDate });
                            var repNewDealerDict = newDealerList.Where(d => d.RepCode != null).ToDictionary(
                                d => (string)d.RepCode,
                                d => (int)d.NewDealerCount,
                                StringComparer.OrdinalIgnoreCase
                            );

                            // 7. Cnslts
                            string cnsltsQuery = @"
                            WITH UserHierarchyPaths AS (
                                SELECT ID AS StartUserID, ID AS CurrentUserID, Role AS CurrentRole, IsSubRep, 0 AS Level FROM dbo.PWords
                                UNION ALL
                                SELECT uhp.StartUserID, parent.ID, parent.Role, parent.IsSubRep, uhp.Level + 1
                                FROM UserHierarchyPaths uhp
                                INNER JOIN dbo.UserHierarchy uh ON uhp.CurrentUserID = uh.ChildID
                                INNER JOIN dbo.PWords parent ON uh.ParentID = parent.ID
                                WHERE (uhp.CurrentRole <> 'Rep' OR ISNULL(uhp.IsSubRep, 0) = 1) AND uhp.Level < 10
                            ),
                            HierarchyMap AS (
                                SELECT StartUserID, MAX(CASE WHEN CurrentRole = 'Rep' AND ISNULL(IsSubRep, 0) = 0 THEN CurrentUserID END) AS RepUserID
                                FROM UserHierarchyPaths GROUP BY StartUserID
                            )
                            SELECT repInfo.RepCode, COUNT(*) AS ConsultantCount
                            FROM dbo.PWords pw
                            INNER JOIN HierarchyMap hm ON pw.ID = hm.StartUserID
                            INNER JOIN dbo.PWords repInfo ON hm.RepUserID = repInfo.ID
                            WHERE pw.Role = 'Consultant' AND pw.isActive = 1
                            GROUP BY repInfo.RepCode";

                            var cnsltsList = await conn.QueryAsync(cnsltsQuery);
                            var repCnsltsDict = cnsltsList.Where(c => c.RepCode != null).ToDictionary(
                                c => (string)c.RepCode,
                                c => (int)c.ConsultantCount,
                                StringComparer.OrdinalIgnoreCase
                            );

                            // 8. Str Pd
                            string strPdQuery = @"
                            WITH UserHierarchyPaths AS (
                                SELECT ID AS StartUserID, ID AS CurrentUserID, Role AS CurrentRole, IsSubRep, 0 AS Level FROM dbo.PWords
                                UNION ALL
                                SELECT uhp.StartUserID, parent.ID, parent.Role, parent.IsSubRep, uhp.Level + 1
                                FROM UserHierarchyPaths uhp
                                INNER JOIN dbo.UserHierarchy uh ON uhp.CurrentUserID = uh.ChildID
                                INNER JOIN dbo.PWords parent ON uh.ParentID = parent.ID
                                WHERE (uhp.CurrentRole <> 'Rep' OR ISNULL(uhp.IsSubRep, 0) = 1) AND uhp.Level < 10
                            ),
                            HierarchyMap AS (
                                SELECT StartUserID, MAX(CASE WHEN CurrentRole = 'Rep' AND ISNULL(IsSubRep, 0) = 0 THEN CurrentUserID END) AS RepUserID
                                FROM UserHierarchyPaths GROUP BY StartUserID
                            )
                            SELECT repInfo.RepCode, COUNT(*) AS StrPdCount
                            FROM dbo.PWords pw
                            INNER JOIN HierarchyMap hm ON pw.ID = hm.StartUserID
                            INNER JOIN dbo.PWords repInfo ON hm.RepUserID = repInfo.ID
                            LEFT JOIN dbo.CommissionProfiles cp ON pw.ID = cp.RecipientID
                            WHERE pw.Role = 'Consultant' AND pw.isActive = 1
                              AND (cp.RecipientID IS NULL OR cp.IsActive = 0)
                            GROUP BY repInfo.RepCode";

                            var strPdList = await conn.QueryAsync(strPdQuery);
                            var repStrPdDict = strPdList.Where(s => s.RepCode != null).ToDictionary(
                                s => (string)s.RepCode,
                                s => (int)s.StrPdCount,
                                StringComparer.OrdinalIgnoreCase
                            );

                            // 9. Dlrs > 9 (6 month)
                            string dlrsOver9Query = @"
                            WITH UserHierarchyPaths AS (
                                SELECT ID AS StartUserID, ID AS CurrentUserID, Role AS CurrentRole, IsSubRep, 0 AS Level FROM dbo.PWords
                                UNION ALL
                                SELECT uhp.StartUserID, parent.ID, parent.Role, parent.IsSubRep, uhp.Level + 1
                                FROM UserHierarchyPaths uhp
                                INNER JOIN dbo.UserHierarchy uh ON uhp.CurrentUserID = uh.ChildID
                                INNER JOIN dbo.PWords parent ON uh.ParentID = parent.ID
                                WHERE (uhp.CurrentRole <> 'Rep' OR ISNULL(uhp.IsSubRep, 0) = 1) AND uhp.Level < 10
                            ),
                            HierarchyMap AS (
                                SELECT StartUserID, MAX(CASE WHEN CurrentRole = 'Rep' AND ISNULL(IsSubRep, 0) = 0 THEN CurrentUserID END) AS RepUserID
                                FROM UserHierarchyPaths GROUP BY StartUserID
                            )
                            SELECT RepCode, COUNT(*) AS CountOfDealers FROM (
                                SELECT repInfo.RepCode, ad.Dealer_code, COUNT(*) AS ApprovedCount
                                FROM dbo.ApplicationData ad
                                LEFT JOIN dbo.PWords startingUser ON CAST(ad.Dealer_code AS VARCHAR(50)) = CAST(startingUser.ConsultentID AS VARCHAR(50))
                                    OR CAST(ad.Dealer_code AS VARCHAR(50)) = CAST(startingUser.DealerID AS VARCHAR(50))
                                    OR CAST(ad.Dealer_code AS VARCHAR(50)) = CAST(startingUser.RepID AS VARCHAR(50))
                                LEFT JOIN HierarchyMap hm ON startingUser.ID = hm.StartUserID
                                LEFT JOIN dbo.PWords repInfo ON hm.RepUserID = repInfo.ID
                                WHERE ad.Appr_Decl = 'A' AND ad.Authno IS NOT NULL AND ad.Authno > 0
                                  AND ad.DateApplyed >= @SixMonthsAgo AND ad.DateApplyed <= @MonthEndDate
                                GROUP BY repInfo.RepCode, ad.Dealer_code
                                WHERE ad.Firstname1 <> 'Test'
                                GROUP BY repInfo.RepCode, ad.Dealer_code
                                HAVING COUNT(*) >= 9
                            ) AS t
                            GROUP BY RepCode";

                            // Wait! In the above SQL, there was a duplicate GROUP BY or WHERE error in my query:
                            // Let's rewrite this subquery clean:
                            dlrsOver9Query = @"
                            WITH UserHierarchyPaths AS (
                                SELECT ID AS StartUserID, ID AS CurrentUserID, Role AS CurrentRole, IsSubRep, 0 AS Level FROM dbo.PWords
                                UNION ALL
                                SELECT uhp.StartUserID, parent.ID, parent.Role, parent.IsSubRep, uhp.Level + 1
                                FROM UserHierarchyPaths uhp
                                INNER JOIN dbo.UserHierarchy uh ON uhp.CurrentUserID = uh.ChildID
                                INNER JOIN dbo.PWords parent ON uh.ParentID = parent.ID
                                WHERE (uhp.CurrentRole <> 'Rep' OR ISNULL(uhp.IsSubRep, 0) = 1) AND uhp.Level < 10
                            ),
                            HierarchyMap AS (
                                SELECT StartUserID, MAX(CASE WHEN CurrentRole = 'Rep' AND ISNULL(IsSubRep, 0) = 0 THEN CurrentUserID END) AS RepUserID
                                FROM UserHierarchyPaths GROUP BY StartUserID
                            )
                            SELECT RepCode, COUNT(*) AS CountOfDealers FROM (
                                SELECT repInfo.RepCode, ad.Dealer_code, COUNT(*) AS ApprovedCount
                                FROM dbo.ApplicationData ad
                                LEFT JOIN dbo.PWords startingUser ON CAST(ad.Dealer_code AS VARCHAR(50)) = CAST(startingUser.ConsultentID AS VARCHAR(50))
                                    OR CAST(ad.Dealer_code AS VARCHAR(50)) = CAST(startingUser.DealerID AS VARCHAR(50))
                                    OR CAST(ad.Dealer_code AS VARCHAR(50)) = CAST(startingUser.RepID AS VARCHAR(50))
                                LEFT JOIN HierarchyMap hm ON startingUser.ID = hm.StartUserID
                                LEFT JOIN dbo.PWords repInfo ON hm.RepUserID = repInfo.ID
                                WHERE ad.Appr_Decl = 'A' AND ad.Authno IS NOT NULL AND ad.Authno > 0
                                  AND ad.DateApplyed >= @SixMonthsAgo AND ad.DateApplyed <= @MonthEndDate
                                  AND ad.Firstname1 <> 'Test'
                                GROUP BY repInfo.RepCode, ad.Dealer_code
                                HAVING COUNT(*) >= 9
                            ) AS t
                            GROUP BY RepCode";

                            var dlrsOver9List = await conn.QueryAsync(dlrsOver9Query, new { SixMonthsAgo = currSixMonthsAgo, MonthEndDate = currEndDate });
                            var repDlrsOver9Dict = dlrsOver9List.Where(d => d.RepCode != null).ToDictionary(
                                d => (string)d.RepCode,
                                d => (int)d.CountOfDealers,
                                StringComparer.OrdinalIgnoreCase
                            );

                            // 10. Cnslt > 30k
                            string cnsltOver30kQuery = @"
                            WITH UserHierarchyPaths AS (
                                SELECT ID AS StartUserID, ID AS CurrentUserID, Role AS CurrentRole, IsSubRep, 0 AS Level FROM dbo.PWords
                                UNION ALL
                                SELECT uhp.StartUserID, parent.ID, parent.Role, parent.IsSubRep, uhp.Level + 1
                                FROM UserHierarchyPaths uhp
                                INNER JOIN dbo.UserHierarchy uh ON uhp.CurrentUserID = uh.ChildID
                                INNER JOIN dbo.PWords parent ON uh.ParentID = parent.ID
                                WHERE (uhp.CurrentRole <> 'Rep' OR ISNULL(uhp.IsSubRep, 0) = 1) AND uhp.Level < 10
                            ),
                            HierarchyMap AS (
                                SELECT StartUserID, MAX(CASE WHEN CurrentRole = 'Rep' AND ISNULL(IsSubRep, 0) = 0 THEN CurrentUserID END) AS RepUserID
                                FROM UserHierarchyPaths GROUP BY StartUserID
                            )
                            SELECT RepCode, COUNT(*) AS CountOfConsultants FROM (
                                SELECT repInfo.RepCode, startingUser.ID, SUM(COALESCE(ad.FinalLoanAmount, 0)) AS DealsSum
                                FROM dbo.ApplicationData ad
                                LEFT JOIN dbo.PWords startingUser ON CAST(ad.Dealer_code AS VARCHAR(50)) = CAST(startingUser.ConsultentID AS VARCHAR(50))
                                    OR CAST(ad.Dealer_code AS VARCHAR(50)) = CAST(startingUser.DealerID AS VARCHAR(50))
                                    OR CAST(ad.Dealer_code AS VARCHAR(50)) = CAST(startingUser.RepID AS VARCHAR(50))
                                LEFT JOIN HierarchyMap hm ON startingUser.ID = hm.StartUserID
                                LEFT JOIN dbo.PWords repInfo ON hm.RepUserID = repInfo.ID
                                WHERE ad.Appr_Decl IN ('Approved', 'A')
                                  AND ad.MonthEnd IN (@Month1, @Month2, @Month3)
                                  AND ad.Firstname1 <> 'Test'
                                GROUP BY repInfo.RepCode, startingUser.ID
                                HAVING SUM(COALESCE(ad.FinalLoanAmount, 0)) / 3.0 > 30000
                            ) AS t
                            GROUP BY RepCode";

                            var cnsltOver30kList = await conn.QueryAsync(cnsltOver30kQuery, new { Month1 = m1Str, Month2 = m2Str, Month3 = m3Str });
                            var repCnsltOver30kDict = cnsltOver30kList.Where(c => c.RepCode != null).ToDictionary(
                                c => (string)c.RepCode,
                                c => (int)c.CountOfConsultants,
                                StringComparer.OrdinalIgnoreCase
                            );

                            // 11. Cnslt Act 3 Mnths
                            string cnsltAct3MQuery = @"
                            WITH UserHierarchyPaths AS (
                                SELECT ID AS StartUserID, ID AS CurrentUserID, Role AS CurrentRole, IsSubRep, 0 AS Level FROM dbo.PWords
                                UNION ALL
                                SELECT uhp.StartUserID, parent.ID, parent.Role, parent.IsSubRep, uhp.Level + 1
                                FROM UserHierarchyPaths uhp
                                INNER JOIN dbo.UserHierarchy uh ON uhp.CurrentUserID = uh.ChildID
                                INNER JOIN dbo.PWords parent ON uh.ParentID = parent.ID
                                WHERE (uhp.CurrentRole <> 'Rep' OR ISNULL(uhp.IsSubRep, 0) = 1) AND uhp.Level < 10
                            ),
                            HierarchyMap AS (
                                SELECT StartUserID, MAX(CASE WHEN CurrentRole = 'Rep' AND ISNULL(IsSubRep, 0) = 0 THEN CurrentUserID END) AS RepUserID
                                FROM UserHierarchyPaths GROUP BY StartUserID
                            )
                            SELECT repInfo.RepCode, COUNT(DISTINCT startingUser.ID) AS ActiveConsultantsCount
                            FROM dbo.ApplicationData ad
                            LEFT JOIN dbo.PWords startingUser ON CAST(ad.Dealer_code AS VARCHAR(50)) = CAST(startingUser.ConsultentID AS VARCHAR(50))
                                OR CAST(ad.Dealer_code AS VARCHAR(50)) = CAST(startingUser.DealerID AS VARCHAR(50))
                                OR CAST(ad.Dealer_code AS VARCHAR(50)) = CAST(startingUser.RepID AS VARCHAR(50))
                            LEFT JOIN HierarchyMap hm ON startingUser.ID = hm.StartUserID
                            LEFT JOIN dbo.PWords repInfo ON hm.RepUserID = repInfo.ID
                            WHERE ad.Appr_Decl IN ('Approved', 'A')
                              AND ad.MonthEnd IN (@Month1, @Month2, @Month3)
                              AND ad.Firstname1 <> 'Test'
                            GROUP BY repInfo.RepCode";

                            var cnsltAct3MList = await conn.QueryAsync(cnsltAct3MQuery, new { Month1 = m1Str, Month2 = m2Str, Month3 = m3Str });
                            var repCnsltAct3MDict = cnsltAct3MList.Where(c => c.RepCode != null).ToDictionary(
                                c => (string)c.RepCode,
                                c => (int)c.ActiveConsultantsCount,
                                StringComparer.OrdinalIgnoreCase
                            );

                            // 12. Calls
                            string callsQuery = @"
                            SELECT Employee, AVG(Calls) AS AvgCalls
                            FROM dbo.Daily_Communication
                            WHERE Date > @FourWeeksAgo AND Date <= @MonthEndDate
                            GROUP BY Employee";

                            var callsList = await conn.QueryAsync(callsQuery, new { FourWeeksAgo = currFourWeeksAgo, MonthEndDate = currEndDate });
                            var employeeCallsDict = callsList.Where(c => c.Employee != null).ToDictionary(
                                c => (string)c.Employee,
                                c => Convert.ToDecimal(c.AvgCalls),
                                StringComparer.OrdinalIgnoreCase
                            );

                            // Dictionaries are loaded for this month! Now populate sheets
                            var repsList = new[] { "Greg SLS1", "Ash SLS3", "Rowna - S017", "Nomfa S015", "Limpopo - Deli S018", "Unati (SL19)" };
                            var repToCodeMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                            {
                                { "Greg SLS1", "SLS1" },
                                { "Ash SLS3", "SLS3" },
                                { "Rowna - S017", "S017" },
                                { "Nomfa S015", "S015" },
                                { "Limpopo - Deli S018", "S018" },
                                { "Unati (SL19)", "SL19" }
                            };
                            var repToEmployeeMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                            {
                                { "SLS1", "Greg" },
                                { "SLS3", "Matt" },
                                { "S017", "Rowna" },
                                { "S015", "Nomfaneleko" },
                                { "S018", "Deli" },
                                { "SL19", "Unathi" },
                                { "SLS7", "Penelope" },
                                { "SLS0", "Jabu" }
                            };

                            foreach (var sheetName in repsList)
                            {
                                var ws = workbook.Worksheet(sheetName);
                                int rIndex = GetRowIndexForMonth(sheetName, mEnd.Year, mEnd.Month);
                                if (rIndex == -1) continue;

                                string rCode = repToCodeMap[sheetName];

                                // B: GP
                                decimal gpVal = repGPs.ContainsKey(rCode) ? repGPs[rCode] : 0m;
                                ws.Cell(rIndex, 2).Value = gpVal;

                                // C: Target
                                if (repTargetsDict.ContainsKey(rCode))
                                {
                                    ws.Cell(rIndex, 3).Value = repTargetsDict[rCode];
                                }

                                // E: No. of Dlrs
                                int totalDlrs = repDlrsDict.ContainsKey(rCode) ? repDlrsDict[rCode] : 0;
                                ws.Cell(rIndex, 5).Value = totalDlrs;

                                // F: Months Active 6
                                int active6 = repActive6Dict.ContainsKey(rCode) ? repActive6Dict[rCode] : 0;
                                ws.Cell(rIndex, 6).Value = active6;

                                // G: Months Active 12
                                int active12 = repActive12Dict.ContainsKey(rCode) ? repActive12Dict[rCode] : 0;
                                ws.Cell(rIndex, 7).Value = active12;

                                // I: New dealer
                                int newDlrs = repNewDealerDict.ContainsKey(rCode) ? repNewDealerDict[rCode] : 0;
                                ws.Cell(rIndex, 9).Value = newDlrs;

                                // J: Cnslts
                                int cnslts = repCnsltsDict.ContainsKey(rCode) ? repCnsltsDict[rCode] : 0;
                                ws.Cell(rIndex, 10).Value = cnslts;

                                // K: Str Pd
                                int strPd = repStrPdDict.ContainsKey(rCode) ? repStrPdDict[rCode] : 0;
                                ws.Cell(rIndex, 11).Value = strPd;

                                // M: Dlrs > 9 (6 month)
                                int dlrsOver9 = repDlrsOver9Dict.ContainsKey(rCode) ? repDlrsOver9Dict[rCode] : 0;
                                ws.Cell(rIndex, 13).Value = dlrsOver9;

                                // N: Cnslt > 30k
                                int cnsltOver30k = repCnsltOver30kDict.ContainsKey(rCode) ? repCnsltOver30kDict[rCode] : 0;
                                ws.Cell(rIndex, 14).Value = cnsltOver30k;

                                // O: Cnslt Act 3 Mnths
                                int cnsltAct3M = repCnsltAct3MDict.ContainsKey(rCode) ? repCnsltAct3MDict[rCode] : 0;
                                ws.Cell(rIndex, 15).Value = cnsltAct3M;

                                // P: 4 week Ave no. calls
                                if (rCode == "SLS1" || rCode == "SLS3")
                                {
                                    ws.Cell(rIndex, 16).Value = 0;
                                }
                                else if (repToEmployeeMap.TryGetValue(rCode, out var empName) && employeeCallsDict.TryGetValue(empName, out var callsVal))
                                {
                                    ws.Cell(rIndex, 16).Value = callsVal;
                                }
                                else
                                {
                                    ws.Cell(rIndex, 16).Value = 0;
                                }
                            }

                            // Populate OFFICE Sheet
                            var officeWS = workbook.Worksheet("OFFICE");
                            int officeRow = GetRowIndexForMonth("OFFICE", mEnd.Year, mEnd.Month);
                            if (officeRow != -1)
                            {
                                // JABU SLS0 -> SLS0
                                decimal jabuGP = repGPs.ContainsKey("SLS0") ? repGPs["SLS0"] : 0m;
                                officeWS.Cell(officeRow, 5).Value = jabuGP;
                                if (repTargetsDict.ContainsKey("SLS0"))
                                    officeWS.Cell(officeRow, 6).Value = repTargetsDict["SLS0"];
                                officeWS.Cell(officeRow, 7).FormulaA1 = $"=IF(F{officeRow}>0, E{officeRow}/F{officeRow}, 0)";

                                // New SLS5 -> SLS5
                                decimal sls5GP = repGPs.ContainsKey("SLS5") ? repGPs["SLS5"] : 0m;
                                officeWS.Cell(officeRow, 8).Value = sls5GP;
                                if (repTargetsDict.ContainsKey("SLS5"))
                                    officeWS.Cell(officeRow, 9).Value = repTargetsDict["SLS5"];
                                officeWS.Cell(officeRow, 10).FormulaA1 = $"=IF(I{officeRow}>0, H{officeRow}/I{officeRow}, 0)";

                                // PENE SLS7 -> SLS7
                                decimal peneGP = repGPs.ContainsKey("SLS7") ? repGPs["SLS7"] : 0m;
                                officeWS.Cell(officeRow, 11).Value = peneGP;
                                if (repTargetsDict.ContainsKey("SLS7"))
                                    officeWS.Cell(officeRow, 12).Value = repTargetsDict["SLS7"];
                                officeWS.Cell(officeRow, 13).FormulaA1 = $"=IF(L{officeRow}>0, K{officeRow}/L{officeRow}, 0)";

                                // Column N-P -> SLS6 / S006
                                decimal s006GP = repGPs.ContainsKey("S006") ? repGPs["S006"] : (repGPs.ContainsKey("SLS6") ? repGPs["SLS6"] : 0m);
                                officeWS.Cell(officeRow, 14).Value = s006GP;
                                if (repTargetsDict.ContainsKey("S006"))
                                    officeWS.Cell(officeRow, 15).Value = repTargetsDict["S006"];
                                else if (repTargetsDict.ContainsKey("SLS6"))
                                    officeWS.Cell(officeRow, 15).Value = repTargetsDict["SLS6"];
                                officeWS.Cell(officeRow, 16).FormulaA1 = $"=IF(O{officeRow}>0, N{officeRow}/O{officeRow}, 0)";

                                // Write Totals formulas for the row in OFFICE sheet
                                officeWS.Cell(officeRow, 2).FormulaA1 = $"=SUM(E{officeRow}, H{officeRow}, K{officeRow}, N{officeRow})";
                                officeWS.Cell(officeRow, 3).FormulaA1 = $"=SUM(F{officeRow}, I{officeRow}, L{officeRow}, O{officeRow})";
                                officeWS.Cell(officeRow, 4).FormulaA1 = $"=IF(C{officeRow}>0, B{officeRow}/C{officeRow}, 0)";
                            }
                        }
                    }
                }

                // Force workbook recalculation to update all averages and totals
                try
                {
                    workbook.RecalculateAllFormulas();
                }
                catch (Exception)
                {
                    // Ignore formula recalculation exceptions caused by circular dependencies in original template sheets
                }

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    return stream.ToArray();
                }
            }
        }
        finally
        {
            // Clean up temporary file
            try
            {
                if (File.Exists(tempFilePath))
                {
                    File.Delete(tempFilePath);
                }
            }
            catch (Exception)
            {
                // Ignore cleanup errors
            }
        }
    }

    private int GetRowIndexForMonth(string sheetName, int targetYear, int targetMonth)
    {
        int startYear;
        int startMonth;
        if (sheetName.Equals("Greg SLS1", StringComparison.OrdinalIgnoreCase))
        {
            startYear = 2003;
            startMonth = 3;
        }
        else if (sheetName.Equals("Ash SLS3", StringComparison.OrdinalIgnoreCase))
        {
            startYear = 2006;
            startMonth = 3;
        }
        else if (sheetName.Equals("Rowna - S017", StringComparison.OrdinalIgnoreCase) ||
                 sheetName.Equals("Nomfa S015", StringComparison.OrdinalIgnoreCase) ||
                 sheetName.Equals("OFFICE", StringComparison.OrdinalIgnoreCase))
        {
            startYear = 2014;
            startMonth = 1;
        }
        else if (sheetName.Equals("Limpopo - Deli S018", StringComparison.OrdinalIgnoreCase))
        {
            startYear = 2021;
            startMonth = 3;
        }
        else if (sheetName.Equals("Unati (SL19)", StringComparison.OrdinalIgnoreCase))
        {
            startYear = 2022;
            startMonth = 1;
        }
        else if (sheetName.Equals("Company", StringComparison.OrdinalIgnoreCase))
        {
            startYear = 2004;
            startMonth = 7;
        }
        else
        {
            return -1;
        }

        return 5 + (targetYear - startYear) * 12 + (targetMonth - startMonth);
    }

    public async Task<byte[]> GenerateSalesStatsByAreaCodeReportAsync(string monthEnd)
    {
        clsDatabase dbHelper = new clsDatabase();
        string connectionString = dbHelper.ConnectionString();

        int targetMonth;
        int targetYear;
        if (string.IsNullOrEmpty(monthEnd) || monthEnd.Equals("Current", StringComparison.OrdinalIgnoreCase) || monthEnd.Equals("null", StringComparison.OrdinalIgnoreCase))
        {
            DateTime? maxClosedDate = null;
            try
            {
                using SqlConnection connection = new SqlConnection(connectionString);
                await connection.OpenAsync();
                foreach (string me in await connection.QueryAsync<string>("SELECT DISTINCT MonthEnd FROM ApplicationData WHERE MonthEnd IS NOT NULL AND MonthEnd LIKE '[0-9][0-9]-[0-9][0-9][0-9][0-9]'"))
                {
                    if (DateTime.TryParseExact(me, "MM-yyyy", null, System.Globalization.DateTimeStyles.None, out var parsedDate) && (!maxClosedDate.HasValue || parsedDate > maxClosedDate.Value))
                    {
                        maxClosedDate = parsedDate;
                    }
                }
            }
            catch (Exception)
            {
            }
            if (maxClosedDate.HasValue)
            {
                DateTime nextMonthDate = maxClosedDate.Value.AddMonths(1);
                targetMonth = nextMonthDate.Month;
                targetYear = nextMonthDate.Year;
            }
            else
            {
                DateTime today = DateTime.Today;
                if (today.Day >= 21)
                {
                    DateTime nextMonth = today.AddMonths(1);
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
        }
        else
        {
            string[] parts = monthEnd.Split('-');
            if (parts.Length != 2 || !int.TryParse(parts[0], out var m) || !int.TryParse(parts[1], out var y))
            {
                throw new ArgumentException("Invalid monthEnd format. Expected MM-yyyy.");
            }
            targetMonth = m;
            targetYear = y;
        }

        // Create workbook from scratch
        using (var workbook = new XLWorkbook())
        {
            // Query historical data
            List<HistoricalRowDto> historicalData = new List<HistoricalRowDto>();
            using (var conn = new SqlConnection(connectionString))
            {
                await conn.OpenAsync();
                historicalData = (await conn.QueryAsync<HistoricalRowDto>("SELECT * FROM dbo.HistoricalSalesStats ORDER BY Year ASC, Month ASC")).ToList();
            }

            var sheetsToBuild = new[]
            {
                "Company",
                "Greg SLS1",
                "Ash SLS3",
                "Rowna - S017",
                "Nomfa S015",
                "Limpopo - Deli S018",
                "Unati (SL19)",
                "OFFICE"
            };

            int endYear = (targetMonth >= 3) ? targetYear + 1 : targetYear;
            int startYearOf48 = endYear - 4;

            // Generate 48 months list
            List<DateTime> all48Months = new List<DateTime>();
            DateTime loopMonth = new DateTime(startYearOf48, 3, 20);
            DateTime maxMonth = new DateTime(endYear, 2, 20);
            while (loopMonth <= maxMonth)
            {
                all48Months.Add(loopMonth);
                loopMonth = loopMonth.AddMonths(1);
                loopMonth = new DateTime(loopMonth.Year, loopMonth.Month, 20);
            }

            DateTime targetMonthEnd = new DateTime(targetYear, targetMonth, 20);

            // Months for dynamic population from May 2026 to targetMonthEnd
            List<DateTime> monthsToPopulate = new List<DateTime>();
            DateTime dynStart = new DateTime(2026, 5, 20);
            DateTime loopDyn = dynStart;
            while (loopDyn <= targetMonthEnd)
            {
                monthsToPopulate.Add(loopDyn);
                loopDyn = loopDyn.AddMonths(1);
                loopDyn = new DateTime(loopDyn.Year, loopDyn.Month, 20);
            }

            // Target rows mapping
            int selectedRowIndex = 5 + (targetYear - startYearOf48) * 12 + (targetMonth - 3);

            foreach (var wsName in sheetsToBuild)
            {
                var ws = workbook.Worksheets.Add(wsName);
                if (wsName.Equals("OFFICE", StringComparison.OrdinalIgnoreCase))
                {
                    SetupOfficeSheetStructure(ws);
                }
                else
                {
                    string repName = wsName;
                    if (wsName.Equals("Company", StringComparison.OrdinalIgnoreCase)) repName = "COMPANY";
                    SetupRepSheetStructure(ws, wsName, repName);
                }

                // Fill 48 rows
                for (int i = 0; i < all48Months.Count; i++)
                {
                    DateTime mEnd = all48Months[i];
                    int rIdx = 5 + i;

                    string monthLabel = mEnd.Month == 1 
                        ? $"January {mEnd.Year}" 
                        : mEnd.ToString("MMMM", System.Globalization.CultureInfo.InvariantCulture);
                    
                    ws.Cell(rIdx, 1).Value = monthLabel;

                    if (mEnd <= targetMonthEnd)
                    {
                        if (mEnd < new DateTime(2026, 5, 20))
                        {
                            // Load historical data
                            var hist = historicalData.FirstOrDefault(h => h.SheetName.Equals(wsName, StringComparison.OrdinalIgnoreCase)
                                && h.Year == mEnd.Year && h.Month == mEnd.Month);
                            if (hist != null)
                            {
                                if (hist.ColB.HasValue) ws.Cell(rIdx, 2).Value = hist.ColB.Value;
                                if (hist.ColC.HasValue) ws.Cell(rIdx, 3).Value = hist.ColC.Value;
                                if (hist.ColD.HasValue) ws.Cell(rIdx, 4).Value = hist.ColD.Value;
                                if (hist.ColE.HasValue) ws.Cell(rIdx, 5).Value = hist.ColE.Value;
                                if (hist.ColF.HasValue) ws.Cell(rIdx, 6).Value = hist.ColF.Value;
                                if (hist.ColG.HasValue) ws.Cell(rIdx, 7).Value = hist.ColG.Value;
                                if (hist.ColH.HasValue) ws.Cell(rIdx, 8).Value = hist.ColH.Value;
                                if (hist.ColI.HasValue) ws.Cell(rIdx, 9).Value = hist.ColI.Value;
                                if (hist.ColJ.HasValue) ws.Cell(rIdx, 10).Value = hist.ColJ.Value;
                                if (hist.ColK.HasValue) ws.Cell(rIdx, 11).Value = hist.ColK.Value;
                                if (hist.ColL.HasValue) ws.Cell(rIdx, 12).Value = hist.ColL.Value;
                                if (hist.ColM.HasValue) ws.Cell(rIdx, 13).Value = hist.ColM.Value;
                                if (hist.ColN.HasValue) ws.Cell(rIdx, 14).Value = hist.ColN.Value;
                                if (hist.ColO.HasValue) ws.Cell(rIdx, 15).Value = hist.ColO.Value;
                                if (hist.ColP.HasValue) ws.Cell(rIdx, 16).Value = hist.ColP.Value;

                                if (wsName.Equals("OFFICE", StringComparison.OrdinalIgnoreCase))
                                {
                                    if (hist.ColQ.HasValue) ws.Cell(rIdx, 17).Value = hist.ColQ.Value;
                                    if (hist.ColR.HasValue) ws.Cell(rIdx, 18).Value = hist.ColR.Value;
                                    if (hist.ColS.HasValue) ws.Cell(rIdx, 19).Value = hist.ColS.Value;
                                    if (hist.ColT.HasValue) ws.Cell(rIdx, 20).Value = hist.ColT.Value;
                                    if (hist.ColU.HasValue) ws.Cell(rIdx, 21).Value = hist.ColU.Value;
                                    if (hist.ColV.HasValue) ws.Cell(rIdx, 22).Value = hist.ColV.Value;
                                    if (hist.ColW.HasValue) ws.Cell(rIdx, 23).Value = hist.ColW.Value;
                                    if (hist.ColX.HasValue) ws.Cell(rIdx, 24).Value = hist.ColX.Value;
                                    if (hist.ColY.HasValue) ws.Cell(rIdx, 25).Value = hist.ColY.Value;
                                    if (hist.ColZ.HasValue) ws.Cell(rIdx, 26).Value = hist.ColZ.Value;
                                    if (hist.ColAA.HasValue) ws.Cell(rIdx, 27).Value = hist.ColAA.Value;
                                    if (hist.ColAB.HasValue) ws.Cell(rIdx, 28).Value = hist.ColAB.Value;
                                }
                            }
                        }
                    }

                    if (wsName.Equals("OFFICE", StringComparison.OrdinalIgnoreCase))
                        ApplyOfficeRowFormatting(ws, rIdx);
                    else
                        ApplyRepRowFormatting(ws, rIdx);
                }
            }

            // Fill dynamic calculations from May 2026 onwards
            if (monthsToPopulate.Count > 0)
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    await conn.OpenAsync();

                    foreach (var mEnd in monthsToPopulate)
                    {
                        string currMonthEndStr = $"{mEnd.Month:D2}-{mEnd.Year}";
                        DateTime currStartDate = new DateTime(mEnd.Year, mEnd.Month, 21).AddMonths(-1);
                        DateTime currEndDate = mEnd;
                        DateTime currSixMonthsAgo = currEndDate.AddMonths(-6);
                        DateTime currTwelveMonthsAgo = currEndDate.AddMonths(-12);
                        DateTime currFourWeeksAgo = currEndDate.AddDays(-28);

                        DateTime m1 = currEndDate;
                        DateTime m2 = m1.AddMonths(-1);
                        DateTime m3 = m1.AddMonths(-2);
                        string m1Str = $"{m1.Month:D2}-{m1.Year}";
                        string m2Str = $"{m2.Month:D2}-{m2.Year}";
                        string m3Str = $"{m3.Month:D2}-{m3.Year}";

                        // 1. Concluded Deals GP for all reps
                        string gpQuery = @"
                        WITH NormalizedPWords AS (
                            SELECT 
                                ID, PName, Role, isActive,
                                CAST(COALESCE(NULLIF(RepID, ''), NULLIF(DealerID, ''), NULLIF(ConsultentID, '')) AS VARCHAR(50)) AS ActiveCode,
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
                                MAX(CASE WHEN CurrentRole = 'Rep' AND ISNULL(IsSubRep, 0) = 0 THEN CurrentUserID END) AS RepUserID
                            FROM UserHierarchyPaths 
                            GROUP BY StartUserID
                        )
                        SELECT 
                            hm.RepUserID,
                            repInfo.RepCode,
                            SUM((ad.FinalTerm * ad.FinalInstallment) - ad.FinalLoanAmount) AS GPAmount
                        FROM dbo.ApplicationData ad
                        LEFT JOIN dbo.PWords startingUser ON CAST(ad.Dealer_code AS VARCHAR(50)) = CAST(startingUser.ConsultentID AS VARCHAR(50))
                            OR CAST(ad.Dealer_code AS VARCHAR(50)) = CAST(startingUser.DealerID AS VARCHAR(50))
                            OR CAST(ad.Dealer_code AS VARCHAR(50)) = CAST(startingUser.RepID AS VARCHAR(50))
                        LEFT JOIN HierarchyMap hm ON startingUser.ID = hm.StartUserID
                        LEFT JOIN dbo.PWords repInfo ON hm.RepUserID = repInfo.ID
                        WHERE ad.Appr_Decl IN ('Approved', 'A') 
                          AND ad.MonthEnd = @MonthEnd
                          AND ad.Firstname1 <> 'Test'
                          AND ad.Authno IS NOT NULL AND ad.Authno > 0
                        GROUP BY hm.RepUserID, repInfo.RepCode";

                        var gpList = await conn.QueryAsync(gpQuery, new { MonthEnd = currMonthEndStr });
                        var repGPs = gpList.Where(g => g.RepCode != null).ToDictionary(
                            g => (string)g.RepCode,
                            g => (decimal)g.GPAmount,
                            StringComparer.OrdinalIgnoreCase
                        );

                        // 2. Targets for this year/month
                        var targetsList = await conn.QueryAsync<RepTargetDto>(
                            "SELECT RepCode, Value FROM dbo.RepTargets WHERE Year = @Year AND Month = @Month",
                            new { Year = mEnd.Year, Month = mEnd.Month }
                        );
                        var repTargetsDict = targetsList.Where(t => t.RepCode != null).ToDictionary(
                            t => t.RepCode,
                            t => t.Value,
                            StringComparer.OrdinalIgnoreCase
                        );

                        // 3. No. of Dealers
                        string dlrsQuery = @"
                        WITH UserHierarchyPaths AS (
                            SELECT ID AS StartUserID, ID AS CurrentUserID, Role AS CurrentRole, IsSubRep, 0 AS Level FROM dbo.PWords
                            UNION ALL
                            SELECT uhp.StartUserID, parent.ID, parent.Role, parent.IsSubRep, uhp.Level + 1
                            FROM UserHierarchyPaths uhp
                            INNER JOIN dbo.UserHierarchy uh ON uhp.CurrentUserID = uh.ChildID
                            INNER JOIN dbo.PWords parent ON uh.ParentID = parent.ID
                            WHERE (uhp.CurrentRole <> 'Rep' OR ISNULL(uhp.IsSubRep, 0) = 1) AND uhp.Level < 10
                        ),
                        HierarchyMap AS (
                            SELECT StartUserID, MAX(CASE WHEN CurrentRole = 'Rep' AND ISNULL(IsSubRep, 0) = 0 THEN CurrentUserID END) AS RepUserID
                            FROM UserHierarchyPaths GROUP BY StartUserID
                        )
                        SELECT repInfo.RepCode, COUNT(*) AS DealerCount
                        FROM dbo.PWords pw
                        LEFT JOIN HierarchyMap hm ON pw.ID = hm.StartUserID
                        LEFT JOIN dbo.PWords repInfo ON hm.RepUserID = repInfo.ID
                        WHERE pw.Role = 'Dealer' 
                          AND pw.isActive = 1
                          AND pw.CreatedDate < @CutoffDate
                        GROUP BY repInfo.RepCode";

                        var dlrsList = await conn.QueryAsync(dlrsQuery, new { CutoffDate = currEndDate.AddDays(1) });
                        var repDlrsDict = dlrsList.Where(d => d.RepCode != null).ToDictionary(
                            d => (string)d.RepCode,
                            d => (int)d.DealerCount,
                            StringComparer.OrdinalIgnoreCase
                        );

                        // 4. Active 6
                        string active6Query = @"
                        WITH UserHierarchyPaths AS (
                            SELECT ID AS StartUserID, ID AS CurrentUserID, Role AS CurrentRole, IsSubRep, 0 AS Level FROM dbo.PWords
                            UNION ALL
                            SELECT uhp.StartUserID, parent.ID, parent.Role, parent.IsSubRep, uhp.Level + 1
                            FROM UserHierarchyPaths uhp
                            INNER JOIN dbo.UserHierarchy uh ON uhp.CurrentUserID = uh.ChildID
                            INNER JOIN dbo.PWords parent ON uh.ParentID = parent.ID
                            WHERE (uhp.CurrentRole <> 'Rep' OR ISNULL(uhp.IsSubRep, 0) = 1) AND uhp.Level < 10
                        ),
                        HierarchyMap AS (
                            SELECT StartUserID, MAX(CASE WHEN CurrentRole = 'Rep' AND ISNULL(IsSubRep, 0) = 0 THEN CurrentUserID END) AS RepUserID
                            FROM UserHierarchyPaths GROUP BY StartUserID
                        )
                        SELECT repInfo.RepCode, COUNT(DISTINCT pw.ID) AS ActiveCount
                        FROM dbo.ApplicationData ad
                        INNER JOIN dbo.PWords pw ON CAST(ad.Dealer_code AS VARCHAR(50)) = CAST(pw.ConsultentID AS VARCHAR(50))
                            OR CAST(ad.Dealer_code AS VARCHAR(50)) = CAST(pw.DealerID AS VARCHAR(50))
                            OR CAST(ad.Dealer_code AS VARCHAR(50)) = CAST(pw.RepID AS VARCHAR(50))
                        LEFT JOIN HierarchyMap hm ON pw.ID = hm.StartUserID
                        LEFT JOIN dbo.PWords repInfo ON hm.RepUserID = repInfo.ID
                        WHERE ad.DateApplyed >= @StartDate AND ad.DateApplyed < @EndDate
                          AND ad.Firstname1 <> 'Test'
                        GROUP BY repInfo.RepCode";

                        var active6List = await conn.QueryAsync(active6Query, new { StartDate = currSixMonthsAgo, EndDate = currEndDate.AddDays(1) });
                        var repActive6Dict = active6List.Where(a => a.RepCode != null).ToDictionary(
                            a => (string)a.RepCode,
                            a => (int)a.ActiveCount,
                            StringComparer.OrdinalIgnoreCase
                        );

                        // 5. Active 12
                        var active12List = await conn.QueryAsync(active6Query, new { StartDate = currTwelveMonthsAgo, EndDate = currEndDate.AddDays(1) });
                        var repActive12Dict = active12List.Where(a => a.RepCode != null).ToDictionary(
                            a => (string)a.RepCode,
                            a => (int)a.ActiveCount,
                            StringComparer.OrdinalIgnoreCase
                        );

                        // 6. New Dealers
                        string newDealerQuery = @"
                        WITH UserHierarchyPaths AS (
                            SELECT ID AS StartUserID, ID AS CurrentUserID, Role AS CurrentRole, IsSubRep, 0 AS Level FROM dbo.PWords
                            UNION ALL
                            SELECT uhp.StartUserID, parent.ID, parent.Role, parent.IsSubRep, uhp.Level + 1
                            FROM UserHierarchyPaths uhp
                            INNER JOIN dbo.UserHierarchy uh ON uhp.CurrentUserID = uh.ChildID
                            INNER JOIN dbo.PWords parent ON uh.ParentID = parent.ID
                            WHERE (uhp.CurrentRole <> 'Rep' OR ISNULL(uhp.IsSubRep, 0) = 1) AND uhp.Level < 10
                        ),
                        HierarchyMap AS (
                            SELECT StartUserID, MAX(CASE WHEN CurrentRole = 'Rep' AND ISNULL(IsSubRep, 0) = 0 THEN CurrentUserID END) AS RepUserID
                            FROM UserHierarchyPaths GROUP BY StartUserID
                        )
                        SELECT repInfo.RepCode, COUNT(*) AS NewDealerCount
                        FROM dbo.PWords pw
                        LEFT JOIN HierarchyMap hm ON pw.ID = hm.StartUserID
                        LEFT JOIN dbo.PWords repInfo ON hm.RepUserID = repInfo.ID
                        WHERE pw.Role = 'Dealer' 
                          AND pw.CreatedDate >= @StartDate AND pw.CreatedDate < @EndDate
                        GROUP BY repInfo.RepCode";

                        var newDealerList = await conn.QueryAsync(newDealerQuery, new { StartDate = currStartDate, EndDate = currEndDate.AddDays(1) });
                        var repNewDealerDict = newDealerList.Where(n => n.RepCode != null).ToDictionary(
                            n => (string)n.RepCode,
                            n => (int)n.NewDealerCount,
                            StringComparer.OrdinalIgnoreCase
                        );

                        // 7. Consultants
                        string cnsltsQuery = @"
                        WITH UserHierarchyPaths AS (
                            SELECT ID AS StartUserID, ID AS CurrentUserID, Role AS CurrentRole, IsSubRep, 0 AS Level FROM dbo.PWords
                            UNION ALL
                            SELECT uhp.StartUserID, parent.ID, parent.Role, parent.IsSubRep, uhp.Level + 1
                            FROM UserHierarchyPaths uhp
                            INNER JOIN dbo.UserHierarchy uh ON uhp.CurrentUserID = uh.ChildID
                            INNER JOIN dbo.PWords parent ON uh.ParentID = parent.ID
                            WHERE (uhp.CurrentRole <> 'Rep' OR ISNULL(uhp.IsSubRep, 0) = 1) AND uhp.Level < 10
                        ),
                        HierarchyMap AS (
                            SELECT StartUserID, MAX(CASE WHEN CurrentRole = 'Rep' AND ISNULL(IsSubRep, 0) = 0 THEN CurrentUserID END) AS RepUserID
                            FROM UserHierarchyPaths GROUP BY StartUserID
                        )
                        SELECT repInfo.RepCode, COUNT(*) AS ConsultantsCount
                        FROM dbo.PWords pw
                        LEFT JOIN HierarchyMap hm ON pw.ID = hm.StartUserID
                        LEFT JOIN dbo.PWords repInfo ON hm.RepUserID = repInfo.ID
                        WHERE pw.Role = 'Consultant'
                          AND pw.isActive = 1
                          AND pw.CreatedDate < @CutoffDate
                        GROUP BY repInfo.RepCode";

                        var cnsltsList = await conn.QueryAsync(cnsltsQuery, new { CutoffDate = currEndDate.AddDays(1) });
                        var repCnsltsDict = cnsltsList.Where(c => c.RepCode != null).ToDictionary(
                            c => (string)c.RepCode,
                            c => (int)c.ConsultantsCount,
                            StringComparer.OrdinalIgnoreCase
                        );

                        // 8. Str Pd
                        string strPdQuery = @"
                        WITH UserHierarchyPaths AS (
                            SELECT ID AS StartUserID, ID AS CurrentUserID, Role AS CurrentRole, IsSubRep, 0 AS Level FROM dbo.PWords
                            UNION ALL
                            SELECT uhp.StartUserID, parent.ID, parent.Role, parent.IsSubRep, uhp.Level + 1
                            FROM UserHierarchyPaths uhp
                            INNER JOIN dbo.UserHierarchy uh ON uhp.CurrentUserID = uh.ChildID
                            INNER JOIN dbo.PWords parent ON uh.ParentID = parent.ID
                            WHERE (uhp.CurrentRole <> 'Rep' OR ISNULL(uhp.IsSubRep, 0) = 1) AND uhp.Level < 10
                        ),
                        HierarchyMap AS (
                            SELECT StartUserID, MAX(CASE WHEN CurrentRole = 'Rep' AND ISNULL(IsSubRep, 0) = 0 THEN CurrentUserID END) AS RepUserID
                            FROM UserHierarchyPaths GROUP BY StartUserID
                        )
                        SELECT repInfo.RepCode, COUNT(DISTINCT pw.ID) AS StrPdCount
                        FROM dbo.ApplicationData ad
                        INNER JOIN dbo.PWords pw ON CAST(ad.Dealer_code AS VARCHAR(50)) = CAST(pw.ConsultentID AS VARCHAR(50))
                            OR CAST(ad.Dealer_code AS VARCHAR(50)) = CAST(pw.DealerID AS VARCHAR(50))
                            OR CAST(ad.Dealer_code AS VARCHAR(50)) = CAST(pw.RepID AS VARCHAR(50))
                        LEFT JOIN HierarchyMap hm ON pw.ID = hm.StartUserID
                        LEFT JOIN dbo.PWords repInfo ON hm.RepUserID = repInfo.ID
                        WHERE ad.Appr_Decl IN ('Approved', 'A')
                          AND ad.MonthEnd = @MonthEnd
                          AND ad.Authno IS NOT NULL AND ad.Authno > 0
                          AND ad.Firstname1 <> 'Test'
                        GROUP BY repInfo.RepCode";

                        var strPdList = await conn.QueryAsync(strPdQuery, new { MonthEnd = currMonthEndStr });
                        var repStrPdDict = strPdList.Where(s => s.RepCode != null).ToDictionary(
                            s => (string)s.RepCode,
                            s => (int)s.StrPdCount,
                            StringComparer.OrdinalIgnoreCase
                        );

                        // 9. Dealers > 9
                        string dlrsOver9Query = @"
                        WITH UserHierarchyPaths AS (
                            SELECT ID AS StartUserID, ID AS CurrentUserID, Role AS CurrentRole, IsSubRep, 0 AS Level FROM dbo.PWords
                            UNION ALL
                            SELECT uhp.StartUserID, parent.ID, parent.Role, parent.IsSubRep, uhp.Level + 1
                            FROM UserHierarchyPaths uhp
                            INNER JOIN dbo.UserHierarchy uh ON uhp.CurrentUserID = uh.ChildID
                            INNER JOIN dbo.PWords parent ON uh.ParentID = parent.ID
                            WHERE (uhp.CurrentRole <> 'Rep' OR ISNULL(uhp.IsSubRep, 0) = 1) AND uhp.Level < 10
                        ),
                        HierarchyMap AS (
                            SELECT StartUserID, MAX(CASE WHEN CurrentRole = 'Rep' AND ISNULL(IsSubRep, 0) = 0 THEN CurrentUserID END) AS RepUserID
                            FROM UserHierarchyPaths GROUP BY StartUserID
                        )
                        SELECT RepCode, COUNT(*) AS CountOfDealers FROM (
                            SELECT repInfo.RepCode, pw.ID, COUNT(*) AS DealsCount
                            FROM dbo.ApplicationData ad
                            INNER JOIN dbo.PWords pw ON CAST(ad.Dealer_code AS VARCHAR(50)) = CAST(pw.ConsultentID AS VARCHAR(50))
                                OR CAST(ad.Dealer_code AS VARCHAR(50)) = CAST(pw.DealerID AS VARCHAR(50))
                                OR CAST(ad.Dealer_code AS VARCHAR(50)) = CAST(pw.RepID AS VARCHAR(50))
                            LEFT JOIN HierarchyMap hm ON pw.ID = hm.StartUserID
                            LEFT JOIN dbo.PWords repInfo ON hm.RepUserID = repInfo.ID
                            WHERE ad.Appr_Decl IN ('Approved', 'A') 
                              AND ad.ApprovedDatetime >= @StartDate AND ad.ApprovedDatetime < @EndDate
                              AND ad.Firstname1 <> 'Test'
                              AND ad.Authno IS NOT NULL AND ad.Authno > 0
                            GROUP BY repInfo.RepCode, pw.ID
                            HAVING COUNT(*) > 9
                        ) AS t
                        GROUP BY RepCode";

                        var dlrsOver9List = await conn.QueryAsync(dlrsOver9Query, new { StartDate = currStartDate, EndDate = currEndDate.AddDays(1) });
                        var repDlrsOver9Dict = dlrsOver9List.Where(d => d.RepCode != null).ToDictionary(
                            d => (string)d.RepCode,
                            d => (int)d.CountOfDealers,
                            StringComparer.OrdinalIgnoreCase
                        );

                        // 10. Consultants > 30k
                        string cnsltOver30kQuery = @"
                        WITH UserHierarchyPaths AS (
                            SELECT ID AS StartUserID, ID AS CurrentUserID, Role AS CurrentRole, IsSubRep, 0 AS Level FROM dbo.PWords
                            UNION ALL
                            SELECT uhp.StartUserID, parent.ID, parent.Role, parent.IsSubRep, uhp.Level + 1
                            FROM UserHierarchyPaths uhp
                            INNER JOIN dbo.UserHierarchy uh ON uhp.CurrentUserID = uh.ChildID
                            INNER JOIN dbo.PWords parent ON uh.ParentID = parent.ID
                            WHERE (uhp.CurrentRole <> 'Rep' OR ISNULL(uhp.IsSubRep, 0) = 1) AND uhp.Level < 10
                        ),
                        HierarchyMap AS (
                            SELECT StartUserID, MAX(CASE WHEN CurrentRole = 'Rep' AND ISNULL(IsSubRep, 0) = 0 THEN CurrentUserID END) AS RepUserID
                            FROM UserHierarchyPaths GROUP BY StartUserID
                        )
                        SELECT RepCode, COUNT(*) AS CountOfConsultants FROM (
                            SELECT repInfo.RepCode, startingUser.ID, SUM(COALESCE(ad.FinalLoanAmount, 0)) AS DealsSum
                            FROM dbo.ApplicationData ad
                            LEFT JOIN dbo.PWords startingUser ON CAST(ad.Dealer_code AS VARCHAR(50)) = CAST(startingUser.ConsultentID AS VARCHAR(50))
                                OR CAST(ad.Dealer_code AS VARCHAR(50)) = CAST(startingUser.DealerID AS VARCHAR(50))
                                OR CAST(ad.Dealer_code AS VARCHAR(50)) = CAST(startingUser.RepID AS VARCHAR(50))
                            LEFT JOIN HierarchyMap hm ON startingUser.ID = hm.StartUserID
                            LEFT JOIN dbo.PWords repInfo ON hm.RepUserID = repInfo.ID
                            WHERE ad.Appr_Decl IN ('Approved', 'A')
                              AND ad.MonthEnd IN (@Month1, @Month2, @Month3)
                              AND ad.Firstname1 <> 'Test'
                            GROUP BY repInfo.RepCode, startingUser.ID
                            HAVING SUM(COALESCE(ad.FinalLoanAmount, 0)) / 3.0 > 30000
                        ) AS t
                        GROUP BY RepCode";

                        var cnsltOver30kList = await conn.QueryAsync(cnsltOver30kQuery, new { Month1 = m1Str, Month2 = m2Str, Month3 = m3Str });
                        var repCnsltOver30kDict = cnsltOver30kList.Where(c => c.RepCode != null).ToDictionary(
                            c => (string)c.RepCode,
                            c => (int)c.CountOfConsultants,
                            StringComparer.OrdinalIgnoreCase
                        );

                        // 11. Cnslt Act 3 Mnths
                        string cnsltAct3MQuery = @"
                        WITH UserHierarchyPaths AS (
                            SELECT ID AS StartUserID, ID AS CurrentUserID, Role AS CurrentRole, IsSubRep, 0 AS Level FROM dbo.PWords
                            UNION ALL
                            SELECT uhp.StartUserID, parent.ID, parent.Role, parent.IsSubRep, uhp.Level + 1
                            FROM UserHierarchyPaths uhp
                            INNER JOIN dbo.UserHierarchy uh ON uhp.CurrentUserID = uh.ChildID
                            INNER JOIN dbo.PWords parent ON uh.ParentID = parent.ID
                            WHERE (uhp.CurrentRole <> 'Rep' OR ISNULL(uhp.IsSubRep, 0) = 1) AND uhp.Level < 10
                        ),
                        HierarchyMap AS (
                            SELECT StartUserID, MAX(CASE WHEN CurrentRole = 'Rep' AND ISNULL(IsSubRep, 0) = 0 THEN CurrentUserID END) AS RepUserID
                            FROM UserHierarchyPaths GROUP BY StartUserID
                        )
                        SELECT repInfo.RepCode, COUNT(DISTINCT startingUser.ID) AS ActiveConsultantsCount
                        FROM dbo.ApplicationData ad
                        LEFT JOIN dbo.PWords startingUser ON CAST(ad.Dealer_code AS VARCHAR(50)) = CAST(startingUser.ConsultentID AS VARCHAR(50))
                            OR CAST(ad.Dealer_code AS VARCHAR(50)) = CAST(startingUser.DealerID AS VARCHAR(50))
                            OR CAST(ad.Dealer_code AS VARCHAR(50)) = CAST(startingUser.RepID AS VARCHAR(50))
                        LEFT JOIN HierarchyMap hm ON startingUser.ID = hm.StartUserID
                        LEFT JOIN dbo.PWords repInfo ON hm.RepUserID = repInfo.ID
                        WHERE ad.Appr_Decl IN ('Approved', 'A')
                          AND ad.MonthEnd IN (@Month1, @Month2, @Month3)
                          AND ad.Firstname1 <> 'Test'
                        GROUP BY repInfo.RepCode";

                        var cnsltAct3MList = await conn.QueryAsync(cnsltAct3MQuery, new { Month1 = m1Str, Month2 = m2Str, Month3 = m3Str });
                        var repCnsltAct3MDict = cnsltAct3MList.Where(c => c.RepCode != null).ToDictionary(
                            c => (string)c.RepCode,
                            c => (int)c.ActiveConsultantsCount,
                            StringComparer.OrdinalIgnoreCase
                        );

                        // 12. Calls
                        string callsQuery = @"
                        SELECT Employee, AVG(Calls) AS AvgCalls
                        FROM dbo.Daily_Communication
                        WHERE Date > @FourWeeksAgo AND Date <= @MonthEndDate
                        GROUP BY Employee";

                        var callsList = await conn.QueryAsync(callsQuery, new { FourWeeksAgo = currFourWeeksAgo, MonthEndDate = currEndDate });
                        var employeeCallsDict = callsList.Where(c => c.Employee != null).ToDictionary(
                            c => (string)c.Employee,
                            c => Convert.ToDecimal(c.AvgCalls),
                            StringComparer.OrdinalIgnoreCase
                        );

                        var repsList = new[] { "Greg SLS1", "Ash SLS3", "Rowna - S017", "Nomfa S015", "Limpopo - Deli S018", "Unati (SL19)" };
                        var repToCodeMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                        {
                            { "Greg SLS1", "SLS1" },
                            { "Ash SLS3", "SLS3" },
                            { "Rowna - S017", "S017" },
                            { "Nomfa S015", "S015" },
                            { "Limpopo - Deli S018", "S018" },
                            { "Unati (SL19)", "SL19" }
                        };
                        var repToEmployeeMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                        {
                            { "SLS1", "Greg" },
                            { "SLS3", "Matt" },
                            { "S017", "Rowna" },
                            { "S015", "Nomfaneleko" },
                            { "S018", "Deli" },
                            { "SL19", "Unathi" },
                            { "SLS7", "Penelope" },
                            { "SLS0", "Jabu" }
                        };

                        foreach (var sheetName in repsList)
                        {
                            var ws = workbook.Worksheet(sheetName);
                            int rIdx = 5 + (mEnd.Year - startYearOf48) * 12 + (mEnd.Month - 3);
                            if (rIdx < 5 || rIdx > 52) continue;

                            string rCode = repToCodeMap[sheetName];

                            // B: GP
                            decimal gpVal = repGPs.ContainsKey(rCode) ? repGPs[rCode] : 0m;
                            ws.Cell(rIdx, 2).Value = gpVal;

                            // C: Target
                            if (repTargetsDict.ContainsKey(rCode))
                            {
                                ws.Cell(rIdx, 3).Value = repTargetsDict[rCode];
                            }

                            // D: %
                            ws.Cell(rIdx, 4).FormulaA1 = $"+B{rIdx}/C{rIdx}";

                            // E: No. of Dlrs
                            int totalDlrs = repDlrsDict.ContainsKey(rCode) ? repDlrsDict[rCode] : 0;
                            ws.Cell(rIdx, 5).Value = totalDlrs;

                            // F: Active 6
                            int active6 = repActive6Dict.ContainsKey(rCode) ? repActive6Dict[rCode] : 0;
                            ws.Cell(rIdx, 6).Value = active6;

                            // G: Active 12
                            int active12 = repActive12Dict.ContainsKey(rCode) ? repActive12Dict[rCode] : 0;
                            ws.Cell(rIdx, 7).Value = active12;

                            // H: Dorm
                            ws.Cell(rIdx, 8).FormulaA1 = $"+E{rIdx}-G{rIdx}";

                            // I: New dealer
                            int newDlrs = repNewDealerDict.ContainsKey(rCode) ? repNewDealerDict[rCode] : 0;
                            ws.Cell(rIdx, 9).Value = newDlrs;

                            // J: Cnslts
                            int cnslts = repCnsltsDict.ContainsKey(rCode) ? repCnsltsDict[rCode] : 0;
                            ws.Cell(rIdx, 10).Value = cnslts;

                            // K: Str Pd
                            int strPd = repStrPdDict.ContainsKey(rCode) ? repStrPdDict[rCode] : 0;
                            ws.Cell(rIdx, 11).Value = strPd;

                            // L: 6 Mth Ave GP
                            ws.Cell(rIdx, 12).FormulaA1 = $"AVERAGE(B{rIdx-5}:B{rIdx})";

                            // M: Dlrs > 9
                            int dlrsOver9 = repDlrsOver9Dict.ContainsKey(rCode) ? repDlrsOver9Dict[rCode] : 0;
                            ws.Cell(rIdx, 13).Value = dlrsOver9;

                            // N: Cnslt > 30k
                            int cnsltOver30k = repCnsltOver30kDict.ContainsKey(rCode) ? repCnsltOver30kDict[rCode] : 0;
                            ws.Cell(rIdx, 14).Value = cnsltOver30k;

                            // O: Cnslt Act 3 M
                            int cnsltAct3M = repCnsltAct3MDict.ContainsKey(rCode) ? repCnsltAct3MDict[rCode] : 0;
                            ws.Cell(rIdx, 15).Value = cnsltAct3M;

                            // P: Calls
                            if (rCode == "SLS1" || rCode == "SLS3")
                            {
                                ws.Cell(rIdx, 16).Value = 0;
                            }
                            else if (repToEmployeeMap.TryGetValue(rCode, out var empName) && employeeCallsDict.TryGetValue(empName, out var callsVal))
                            {
                                ws.Cell(rIdx, 16).Value = callsVal;
                            }
                            else
                            {
                                ws.Cell(rIdx, 16).Value = 0;
                            }

                            ApplyRepRowFormatting(ws, rIdx);
                        }

                        // OFFICE Sheet
                        var officeWS = workbook.Worksheet("OFFICE");
                        int officeRow = 5 + (mEnd.Year - startYearOf48) * 12 + (mEnd.Month - 3);
                        if (officeRow >= 5 && officeRow <= 52)
                        {
                            // JABU SLS0 -> SLS0
                            decimal jabuGP = repGPs.ContainsKey("SLS0") ? repGPs["SLS0"] : 0m;
                            officeWS.Cell(officeRow, 5).Value = jabuGP;
                            if (repTargetsDict.ContainsKey("SLS0"))
                                officeWS.Cell(officeRow, 6).Value = repTargetsDict["SLS0"];
                            officeWS.Cell(officeRow, 7).FormulaA1 = $"=IF(F{officeRow}>0, E{officeRow}/F{officeRow}, 0)";

                            // New SLS5 -> SLS5
                            decimal sls5GP = repGPs.ContainsKey("SLS5") ? repGPs["SLS5"] : 0m;
                            officeWS.Cell(officeRow, 8).Value = sls5GP;
                            if (repTargetsDict.ContainsKey("SLS5"))
                                officeWS.Cell(officeRow, 9).Value = repTargetsDict["SLS5"];
                            officeWS.Cell(officeRow, 10).FormulaA1 = $"=IF(I{officeRow}>0, H{officeRow}/I{officeRow}, 0)";

                            // PENE SLS7 -> SLS7
                            decimal peneGP = repGPs.ContainsKey("SLS7") ? repGPs["SLS7"] : 0m;
                            officeWS.Cell(officeRow, 11).Value = peneGP;
                            if (repTargetsDict.ContainsKey("SLS7"))
                                officeWS.Cell(officeRow, 12).Value = repTargetsDict["SLS7"];
                            officeWS.Cell(officeRow, 13).FormulaA1 = $"=IF(L{officeRow}>0, K{officeRow}/L{officeRow}, 0)";

                            // Column N-P -> SLS6 / S006
                            decimal s006GP = repGPs.ContainsKey("S006") ? repGPs["S006"] : (repGPs.ContainsKey("SLS6") ? repGPs["SLS6"] : 0m);
                            officeWS.Cell(officeRow, 14).Value = s006GP;
                            if (repTargetsDict.ContainsKey("S006"))
                                officeWS.Cell(officeRow, 15).Value = repTargetsDict["S006"];
                            else if (repTargetsDict.ContainsKey("SLS6"))
                                officeWS.Cell(officeRow, 15).Value = repTargetsDict["SLS6"];
                            officeWS.Cell(officeRow, 16).FormulaA1 = $"=IF(O{officeRow}>0, N{officeRow}/O{officeRow}, 0)";

                            // Write Totals formulas for the row in OFFICE sheet
                            officeWS.Cell(officeRow, 2).FormulaA1 = $"=SUM(E{officeRow}, H{officeRow}, K{officeRow}, N{officeRow})";
                            officeWS.Cell(officeRow, 3).FormulaA1 = $"=SUM(F{officeRow}, I{officeRow}, L{officeRow}, O{officeRow})";
                            officeWS.Cell(officeRow, 4).FormulaA1 = $"=IF(C{officeRow}>0, B{officeRow}/C{officeRow}, 0)";

                            ApplyOfficeRowFormatting(officeWS, officeRow);
                        }
                    }
                }
            }

            // Fill Targets for Future Months on Rep/Office sheets
            var allRepsList = new[] { "Greg SLS1", "Ash SLS3", "Rowna - S017", "Nomfa S015", "Limpopo - Deli S018", "Unati (SL19)" };
            var allRepToCodeMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "Greg SLS1", "SLS1" },
                { "Ash SLS3", "SLS3" },
                { "Rowna - S017", "S017" },
                { "Nomfa S015", "S015" },
                { "Limpopo - Deli S018", "S018" },
                { "Unati (SL19)", "SL19" }
            };

            using (var conn = new SqlConnection(connectionString))
            {
                await conn.OpenAsync();

                for (int i = 0; i < all48Months.Count; i++)
                {
                    DateTime mEnd = all48Months[i];
                    if (mEnd > targetMonthEnd)
                    {
                        int rIdx = 5 + i;

                        // Query targets for this future month
                        var targetsList = await conn.QueryAsync<RepTargetDto>(
                            "SELECT RepCode, Value FROM dbo.RepTargets WHERE Year = @Year AND Month = @Month",
                            new { Year = mEnd.Year, Month = mEnd.Month }
                        );
                        var repTargetsDict = targetsList.Where(t => t.RepCode != null).ToDictionary(
                            t => t.RepCode,
                            t => t.Value,
                            StringComparer.OrdinalIgnoreCase
                        );

                        // Rep sheets
                        foreach (var sheetName in allRepsList)
                        {
                            var ws = workbook.Worksheet(sheetName);
                            string rCode = allRepToCodeMap[sheetName];
                            if (repTargetsDict.TryGetValue(rCode, out var val))
                            {
                                ws.Cell(rIdx, 3).Value = val;
                            }
                            ApplyRepRowFormatting(ws, rIdx);
                        }

                        // OFFICE sheet
                        var officeWS = workbook.Worksheet("OFFICE");
                        if (repTargetsDict.TryGetValue("SLS0", out var targetSLS0)) officeWS.Cell(rIdx, 6).Value = targetSLS0;
                        if (repTargetsDict.TryGetValue("SLS5", out var targetSLS5)) officeWS.Cell(rIdx, 9).Value = targetSLS5;
                        if (repTargetsDict.TryGetValue("SLS7", out var targetSLS7)) officeWS.Cell(rIdx, 12).Value = targetSLS7;

                        // Totals Target formula
                        officeWS.Cell(rIdx, 3).FormulaA1 = $"=SUM(F{rIdx}, I{rIdx}, L{rIdx}, O{rIdx})";
                        officeWS.Cell(rIdx, 4).FormulaA1 = $"=IF(C{rIdx}>0, B{rIdx}/C{rIdx}, 0)";

                        ApplyOfficeRowFormatting(officeWS, rIdx);
                    }
                }
            }

            // Populate Company Sheet B-P sum formulas
            var coWS = workbook.Worksheet("Company");
            for (int r = 5; r <= 52; r++)
            {
                if (r <= selectedRowIndex)
                {
                    coWS.Cell(r, 2).FormulaA1 = $"='Greg SLS1'!B{r}+'Ash SLS3'!B{r}+'Rowna - S017'!B{r}+'Nomfa S015'!B{r}+'Limpopo - Deli S018'!B{r}+OFFICE!B{r}+'Unati (SL19)'!B{r}";
                    coWS.Cell(r, 3).FormulaA1 = $"='Greg SLS1'!C{r}+'Ash SLS3'!C{r}+'Rowna - S017'!C{r}+'Nomfa S015'!C{r}+'Limpopo - Deli S018'!C{r}+OFFICE!C{r}+'Unati (SL19)'!C{r}";
                    coWS.Cell(r, 4).FormulaA1 = $"+B{r}/C{r}";
                    coWS.Cell(r, 5).FormulaA1 = $"='Greg SLS1'!E{r}+'Ash SLS3'!E{r}+'Rowna - S017'!E{r}+'Nomfa S015'!E{r}+'Limpopo - Deli S018'!E{r}+'Unati (SL19)'!E{r}";
                    coWS.Cell(r, 6).FormulaA1 = $"='Greg SLS1'!F{r}+'Ash SLS3'!F{r}+'Rowna - S017'!F{r}+'Nomfa S015'!F{r}+'Limpopo - Deli S018'!F{r}+'Unati (SL19)'!F{r}";
                    coWS.Cell(r, 7).FormulaA1 = $"='Greg SLS1'!G{r}+'Ash SLS3'!G{r}+'Rowna - S017'!G{r}+'Nomfa S015'!G{r}+'Limpopo - Deli S018'!G{r}+'Unati (SL19)'!G{r}";
                    coWS.Cell(r, 8).FormulaA1 = $"+E{r}-G{r}";
                    coWS.Cell(r, 9).FormulaA1 = $"='Greg SLS1'!I{r}+'Ash SLS3'!I{r}+'Rowna - S017'!I{r}+'Nomfa S015'!I{r}+'Limpopo - Deli S018'!I{r}+'Unati (SL19)'!I{r}";
                    coWS.Cell(r, 10).FormulaA1 = $"='Greg SLS1'!J{r}+'Ash SLS3'!J{r}+'Rowna - S017'!J{r}+'Nomfa S015'!J{r}+'Limpopo - Deli S018'!J{r}+'Unati (SL19)'!J{r}";
                    coWS.Cell(r, 11).FormulaA1 = $"='Greg SLS1'!K{r}+'Ash SLS3'!K{r}+'Rowna - S017'!K{r}+'Nomfa S015'!K{r}+'Limpopo - Deli S018'!K{r}+'Unati (SL19)'!K{r}";
                    
                    int startAvg = Math.Max(5, r - 5);
                    coWS.Cell(r, 12).FormulaA1 = $"AVERAGE(B{startAvg}:B{r})";
                    
                    coWS.Cell(r, 13).FormulaA1 = $"='Greg SLS1'!M{r}+'Ash SLS3'!M{r}+'Rowna - S017'!M{r}+'Nomfa S015'!M{r}+'Limpopo - Deli S018'!M{r}+'Unati (SL19)'!M{r}";
                    coWS.Cell(r, 14).FormulaA1 = $"='Greg SLS1'!N{r}+'Ash SLS3'!N{r}+'Rowna - S017'!N{r}+'Nomfa S015'!N{r}+'Limpopo - Deli S018'!N{r}+'Unati (SL19)'!N{r}";
                    coWS.Cell(r, 15).FormulaA1 = $"='Greg SLS1'!O{r}+'Ash SLS3'!O{r}+'Rowna - S017'!O{r}+'Nomfa S015'!O{r}+'Limpopo - Deli S018'!O{r}+'Unati (SL19)'!O{r}";
                    coWS.Cell(r, 16).FormulaA1 = $"='Greg SLS1'!P{r}+'Ash SLS3'!P{r}+'Rowna - S017'!P{r}+'Nomfa S015'!P{r}+'Limpopo - Deli S018'!P{r}+'Unati (SL19)'!P{r}";
                }
                else
                {
                    // Future months: only Target column
                    coWS.Cell(r, 3).FormulaA1 = $"='Greg SLS1'!C{r}+'Ash SLS3'!C{r}+'Rowna - S017'!C{r}+'Nomfa S015'!C{r}+'Limpopo - Deli S018'!C{r}+OFFICE!C{r}+'Unati (SL19)'!C{r}";
                }
                ApplyRepRowFormatting(coWS, r);
            }

            // Bottom Summary Section on Company sheet
            int currentYearStartRow = 5 + (endYear - 1 - startYearOf48) * 12;
            int prevYearStartRow = currentYearStartRow - 12;
            int prevYearEndRow = currentYearStartRow - 1;
            int prevPrevYearStartRow = prevYearStartRow - 12;
            int prevPrevYearEndRow = prevYearStartRow - 1;
            int prevPrevPrevYearStartRow = prevPrevYearStartRow - 12;
            int prevPrevPrevYearEndRow = prevPrevYearStartRow - 1;

            // Row 53: empty spacer
            coWS.Row(53).Height = 15;

            // Row 54: Total Averages
            coWS.Cell(54, 1).Value = "Total Averages";
            coWS.Cell(54, 2).FormulaA1 = $"AVERAGE(B5:B{selectedRowIndex})";
            coWS.Cell(54, 3).FormulaA1 = $"AVERAGE(C5:C{selectedRowIndex})";
            coWS.Cell(54, 4).FormulaA1 = $"+B54/C54";
            ApplySummaryRowFormatting(coWS, 54, false);

            // Row 55: 6 months Avg
            coWS.Cell(55, 1).Value = "6 months Avg";
            int avg6Start = Math.Max(5, selectedRowIndex - 5);
            coWS.Cell(55, 2).FormulaA1 = $"AVERAGE(B{avg6Start}:B{selectedRowIndex})";
            coWS.Cell(55, 3).FormulaA1 = $"AVERAGE(C{avg6Start}:C{selectedRowIndex})";
            coWS.Cell(55, 4).FormulaA1 = $"+B55/C55";
            ApplySummaryRowFormatting(coWS, 55, false);

            // Row 56: 12 months Avg
            coWS.Cell(56, 1).Value = "12 months Avg";
            int avg12Start = Math.Max(5, selectedRowIndex - 11);
            coWS.Cell(56, 2).FormulaA1 = $"AVERAGE(B{avg12Start}:B{selectedRowIndex})";
            coWS.Cell(56, 3).FormulaA1 = $"AVERAGE(C{avg12Start}:C{selectedRowIndex})";
            coWS.Cell(56, 4).FormulaA1 = $"+B56/C56";
            ApplySummaryRowFormatting(coWS, 56, false);

            // Row 57: Prev Year Avg
            coWS.Cell(57, 1).Value = "Prev Year Avg";
            coWS.Cell(57, 2).FormulaA1 = $"AVERAGE(B{prevYearStartRow}:B{prevYearEndRow})";
            coWS.Cell(57, 3).FormulaA1 = $"AVERAGE(C{prevYearStartRow}:C{prevYearEndRow})";
            coWS.Cell(57, 4).FormulaA1 = $"+B57/C57";
            coWS.Cell(57, 5).Value = "Act/ Trgt";
            coWS.Cell(57, 6).Value = "Act /";
            coWS.Cell(57, 7).Value = "Trgt /";
            foreach (int c in new[] { 5, 6, 7 })
            {
                coWS.Cell(57, c).Style.Font.Bold = true;
                coWS.Cell(57, c).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            }
            ApplySummaryRowFormatting(coWS, 57, false);

            // Row 58: headers
            coWS.Cell(58, 3).Value = "Over / -Short";
            coWS.Cell(58, 6).Value = "Pr Yr";
            coWS.Cell(58, 7).Value = "Pr Yr";
            foreach (int c in new[] { 3, 6, 7 })
            {
                coWS.Cell(58, c).Style.Font.Bold = true;
                coWS.Cell(58, c).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            }

            // Row 59: YTD
            coWS.Cell(59, 1).Value = $"YTD - Feb {endYear}";
            coWS.Cell(59, 2).FormulaA1 = $"SUM(B{currentYearStartRow}:B{selectedRowIndex})";
            coWS.Cell(59, 3).FormulaA1 = $"SUM(C{currentYearStartRow}:C{selectedRowIndex})";
            coWS.Cell(59, 4).FormulaA1 = $"+B59-C59";
            coWS.Cell(59, 5).FormulaA1 = $"+B59/C59";
            coWS.Cell(59, 6).FormulaA1 = $"=(+C59-B59)/B60";
            coWS.Cell(59, 7).FormulaA1 = $"=(+C59-C60)/C60";
            ApplySummaryRowFormatting(coWS, 59, true);

            // Row 60: Yr ended Feb (endYear - 1)
            coWS.Cell(60, 1).Value = $"Yr ended Feb {endYear - 1}";
            coWS.Cell(60, 2).FormulaA1 = $"SUM(B{prevYearStartRow}:B{prevYearEndRow})";
            coWS.Cell(60, 3).FormulaA1 = $"SUM(C{prevYearStartRow}:C{prevYearEndRow})";
            coWS.Cell(60, 4).FormulaA1 = $"+B60-C60";
            coWS.Cell(60, 5).FormulaA1 = $"+B60/C60";
            coWS.Cell(60, 6).FormulaA1 = $"=(+C60-B60)/B61";
            coWS.Cell(60, 7).FormulaA1 = $"=(+C60-C61)/C61";
            ApplySummaryRowFormatting(coWS, 60, true);

            // Row 61: Yr ended Feb (endYear - 2)
            coWS.Cell(61, 1).Value = $"Yr ended Feb {endYear - 2}";
            coWS.Cell(61, 2).FormulaA1 = $"SUM(B{prevPrevYearStartRow}:B{prevPrevYearEndRow})";
            coWS.Cell(61, 3).FormulaA1 = $"SUM(C{prevPrevYearStartRow}:C{prevPrevYearEndRow})";
            coWS.Cell(61, 4).FormulaA1 = $"+B61-C61";
            coWS.Cell(61, 5).FormulaA1 = $"+B61/C61";
            coWS.Cell(61, 6).FormulaA1 = $"=(+B61-B62)/B62";
            coWS.Cell(61, 7).FormulaA1 = $"=(+C61-C62)/C62";
            ApplySummaryRowFormatting(coWS, 61, true);

            // Row 62: Yr ended Feb (endYear - 3)
            coWS.Cell(62, 1).Value = $"Yr ended Feb {endYear - 3}";
            coWS.Cell(62, 2).FormulaA1 = $"SUM(B{prevPrevPrevYearStartRow}:B{prevPrevPrevYearEndRow})";
            coWS.Cell(62, 3).FormulaA1 = $"SUM(C{prevPrevPrevYearStartRow}:C{prevPrevPrevYearEndRow})";
            coWS.Cell(62, 4).FormulaA1 = $"+B62-C62";
            coWS.Cell(62, 5).FormulaA1 = $"+B62/C62";
            coWS.Cell(62, 6).FormulaA1 = $"=(+B62-B63)/B63";
            coWS.Cell(62, 7).FormulaA1 = $"=(+C62-C63)/C63";
            ApplySummaryRowFormatting(coWS, 62, true);

            // Static historical years
            var staticHistYears = new Dictionary<int, (decimal GP, decimal Target)>
            {
                { 2023, (25733250.34m, 31090000m) },
                { 2022, (20994402m, 26968000m) },
                { 2021, (18353246m, 32609000m) },
                { 2020, (24180656m, 31552000m) },
                { 2019, (20572221m, 29140000m) },
                { 2018, (19199712m, 26340000m) },
                { 2017, (20492055.33m, 27575000m) },
                { 2016, (9677203.55m, 11790000m) },
                { 2015, (17951917m, 24540000m) },
                { 2014, (10431776m, 14140000m) },
                { 2013, (9129334.31m, 12622002.13m) },
                { 2012, (8631297.61m, 9235000m) },
                { 2011, (6167936.89m, 6370000m) },
                { 2010, (4101718.79m, 4990000m) },
                { 2009, (3655272.02m, 3840000m) },
                { 2008, (2989673.65m, 4470000m) },
                { 2007, (3302072.54m, 4060000m) }
            };

            int rSum = 63;
            foreach (var kvp in staticHistYears)
            {
                int yr = kvp.Key;
                if (yr == 2007)
                {
                    coWS.Row(rSum).Height = 15; // Row 79 spacer
                    rSum++;
                }

                coWS.Cell(rSum, 1).Value = $"Yr ended Feb {yr}";
                coWS.Cell(rSum, 2).Value = kvp.Value.GP;
                coWS.Cell(rSum, 3).Value = kvp.Value.Target;
                coWS.Cell(rSum, 4).FormulaA1 = $"+B{rSum}-C{rSum}";
                coWS.Cell(rSum, 5).FormulaA1 = $"+B{rSum}/C{rSum}";

                if (yr > 2008)
                {
                    int nextR = (yr == 2008) ? rSum + 2 : rSum + 1; // account for spacer row
                    coWS.Cell(rSum, 6).FormulaA1 = $"=(+B{rSum}-B{nextR})/B{nextR}";
                    coWS.Cell(rSum, 7).FormulaA1 = $"=(+C{rSum}-C{nextR})/C{nextR}";
                }

                ApplySummaryRowFormatting(coWS, rSum, true);
                rSum++;
            }

            // Adjust columns
            foreach (var ws in workbook.Worksheets)
            {
                ws.Columns().AdjustToContents(4, ws.LastRowUsed()?.RowNumber() ?? 5);
            }

            // Recalculate
            try { workbook.RecalculateAllFormulas(); } catch {}

            using (var stream = new MemoryStream())
            {
                workbook.SaveAs(stream);
                return stream.ToArray();
            }
        }
    }

    private void ApplySummaryRowFormatting(IXLWorksheet ws, int row, bool hasRates)
    {
        ws.Cell(row, 1).Style.Font.Bold = true;
        ws.Cell(row, 2).Style.NumberFormat.Format = "#,##0;(#,##0);\"-\"";
        ws.Cell(row, 3).Style.NumberFormat.Format = "#,##0;(#,##0);\"-\"";
        
        if (hasRates)
        {
            ws.Cell(row, 4).Style.NumberFormat.Format = "#,##0;(#,##0);\"-\"";
            ws.Cell(row, 5).Style.NumberFormat.Format = "0%;(0%);\"-\"";
            ws.Cell(row, 6).Style.NumberFormat.Format = "0%;(0%);\"-\"";
            ws.Cell(row, 7).Style.NumberFormat.Format = "0%;(0%);\"-\"";
            
            for (int col = 1; col <= 7; col++)
            {
                ws.Cell(row, col).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            }
        }
        else
        {
            ws.Cell(row, 4).Style.NumberFormat.Format = "0.00%;(0.00%);\"-\"";
            
            for (int col = 1; col <= 4; col++)
            {
                ws.Cell(row, col).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            }
        }
    }

    private void SetupRepSheetStructure(IXLWorksheet ws, string wsName, string repName)
    {
        ws.Cell("A1").Value = "Sales Statistics";
        ws.Cell("A1").Style.Font.FontSize = 16;
        ws.Cell("A1").Style.Font.Bold = true;

        ws.Cell("C2").Value = repName;
        ws.Cell("C2").Style.Font.FontSize = 12;
        ws.Cell("C2").Style.Font.Bold = true;

        ws.Cell("F3").Value = "Months Active";
        ws.Cell("F3").Style.Font.Bold = true;
        ws.Cell("F3").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        ws.Range("F3:G3").Merge();

        // Set up column headers
        string[] headers = new[]
        {
            "Month", "Monthly GP", "Target", "%", "No. of Dlrs", "6", "12", "Dorm",
            "New dealer", "Cnslts", "Str Pd", "6 Mth Ave GP", "Dlrs > 9", "Cnslt > 30k", "Cnslt Act 3M", "4 week Ave calls"
        };

        for (int col = 1; col <= 16; col++)
        {
            var cell = ws.Cell(4, col);
            cell.Value = headers[col - 1];
            cell.Style.Font.Bold = true;
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            cell.Style.Fill.BackgroundColor = XLColor.LightGray;
            cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        }

        ws.ShowGridLines = true;
    }

    private void SetupOfficeSheetStructure(IXLWorksheet ws)
    {
        ws.Cell("A1").Value = "Office Statistics";
        ws.Cell("A1").Style.Font.FontSize = 16;
        ws.Cell("A1").Style.Font.Bold = true;

        ws.Cell("C2").Value = "OFFICE";
        ws.Cell("C2").Style.Font.FontSize = 12;
        ws.Cell("C2").Style.Font.Bold = true;

        ws.Cell("E3").Value = "Jabu";
        ws.Cell("E3").Style.Font.Bold = true;
        ws.Cell("E3").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        ws.Range("E3:G3").Merge();

        ws.Cell("H3").Value = "New SLS5";
        ws.Cell("H3").Style.Font.Bold = true;
        ws.Cell("H3").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        ws.Range("H3:J3").Merge();

        ws.Cell("K3").Value = "Penelope";
        ws.Cell("K3").Style.Font.Bold = true;
        ws.Cell("K3").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        ws.Range("K3:M3").Merge();

        ws.Cell("N3").Value = "SLS6";
        ws.Cell("N3").Style.Font.Bold = true;
        ws.Cell("N3").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        ws.Range("N3:P3").Merge();

        ws.Cell("Q3").Value = "OFFICE";
        ws.Cell("Q3").Style.Font.Bold = true;
        ws.Cell("Q3").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        ws.Range("Q3:R3").Merge();

        string[] headers = new[]
        {
            "Month", "GP Totals", "Target Totals", "%",
            "Jabu GP", "Jabu Target", "Jabu %",
            "New SLS5 GP", "New SLS5 Target", "New SLS5 %",
            "Penelope GP", "Penelope Target", "Penelope %",
            "SLS6 GP", "SLS6 Target", "SLS6 %",
            "OFFICE Active Dealers", "OFFICE Active Consultants"
        };

        for (int col = 1; col <= 18; col++)
        {
            var cell = ws.Cell(4, col);
            cell.Value = headers[col - 1];
            cell.Style.Font.Bold = true;
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            cell.Style.Fill.BackgroundColor = XLColor.LightGray;
            cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        }

        ws.ShowGridLines = true;
    }

    private void ApplyRepRowFormatting(IXLWorksheet ws, int row)
    {
        ws.Cell(row, 2).Style.NumberFormat.Format = "#,##0"; // GP
        ws.Cell(row, 3).Style.NumberFormat.Format = "#,##0"; // Target
        ws.Cell(row, 4).Style.NumberFormat.Format = "0%";      // %
        ws.Cell(row, 5).Style.NumberFormat.Format = "#,##0";     // No. of Dlrs
        ws.Cell(row, 6).Style.NumberFormat.Format = "#,##0";     // Active 6
        ws.Cell(row, 7).Style.NumberFormat.Format = "#,##0";     // Active 12
        ws.Cell(row, 8).Style.NumberFormat.Format = "#,##0";     // Dormant
        ws.Cell(row, 9).Style.NumberFormat.Format = "#,##0";     // New Dealer
        ws.Cell(row, 10).Style.NumberFormat.Format = "#,##0";    // Consultants
        ws.Cell(row, 11).Style.NumberFormat.Format = "#,##0";    // Str Paid
        ws.Cell(row, 12).Style.NumberFormat.Format = "#,##0"; // 6 Mth Ave GP
        ws.Cell(row, 13).Style.NumberFormat.Format = "#,##0";    // Dlrs > 9
        ws.Cell(row, 14).Style.NumberFormat.Format = "#,##0";    // Cnslt > 30k
        ws.Cell(row, 15).Style.NumberFormat.Format = "#,##0";    // Cnslt Act 3M
        ws.Cell(row, 16).Style.NumberFormat.Format = "#,##0";    // Calls

        // Apply thin borders to all data cells
        for (int col = 1; col <= 16; col++)
        {
            ws.Cell(row, col).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        }
    }

    private void ApplyOfficeRowFormatting(IXLWorksheet ws, int row)
    {
        ws.Cell(row, 2).Style.NumberFormat.Format = "#,##0";  // GP Totals
        ws.Cell(row, 3).Style.NumberFormat.Format = "#,##0";  // Target Totals
        ws.Cell(row, 4).Style.NumberFormat.Format = "0%";       // %
        
        ws.Cell(row, 5).Style.NumberFormat.Format = "#,##0";  // Jabu GP
        ws.Cell(row, 6).Style.NumberFormat.Format = "#,##0";  // Jabu Target
        ws.Cell(row, 7).Style.NumberFormat.Format = "0%";       // Jabu %
        
        ws.Cell(row, 8).Style.NumberFormat.Format = "#,##0";  // New SLS5 GP
        ws.Cell(row, 9).Style.NumberFormat.Format = "#,##0";  // New SLS5 Target
        ws.Cell(row, 10).Style.NumberFormat.Format = "0%";      // New SLS5 %

        ws.Cell(row, 11).Style.NumberFormat.Format = "#,##0"; // Penelope GP
        ws.Cell(row, 12).Style.NumberFormat.Format = "#,##0"; // Penelope Target
        ws.Cell(row, 13).Style.NumberFormat.Format = "0%";      // Penelope %

        ws.Cell(row, 14).Style.NumberFormat.Format = "#,##0"; // SLS6 GP
        ws.Cell(row, 15).Style.NumberFormat.Format = "#,##0"; // SLS6 Target
        ws.Cell(row, 16).Style.NumberFormat.Format = "0%";      // SLS6 %
        
        ws.Cell(row, 17).Style.NumberFormat.Format = "#,##0";     // OFFICE Active Dealers
        ws.Cell(row, 18).Style.NumberFormat.Format = "#,##0";     // OFFICE Active Consultants

        // Apply thin borders to all data cells
        for (int col = 1; col <= 18; col++)
        {
            ws.Cell(row, col).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        }
    }

    private class HistoricalRowDto
    {
        public string SheetName { get; set; } = "";
        public int Year { get; set; }
        public int Month { get; set; }
        public string? ColA { get; set; }
        public decimal? ColB { get; set; }
        public decimal? ColC { get; set; }
        public decimal? ColD { get; set; }
        public decimal? ColE { get; set; }
        public decimal? ColF { get; set; }
        public decimal? ColG { get; set; }
        public decimal? ColH { get; set; }
        public decimal? ColI { get; set; }
        public decimal? ColJ { get; set; }
        public decimal? ColK { get; set; }
        public decimal? ColL { get; set; }
        public decimal? ColM { get; set; }
        public decimal? ColN { get; set; }
        public decimal? ColO { get; set; }
        public decimal? ColP { get; set; }
        public decimal? ColQ { get; set; }
        public decimal? ColR { get; set; }
        public decimal? ColS { get; set; }
        public decimal? ColT { get; set; }
        public decimal? ColU { get; set; }
        public decimal? ColV { get; set; }
        public decimal? ColW { get; set; }
        public decimal? ColX { get; set; }
        public decimal? ColY { get; set; }
        public decimal? ColZ { get; set; }
        public decimal? ColAA { get; set; }
        public decimal? ColAB { get; set; }
    }

	public async Task<byte[]> GenerateMonthEndFullReportAsync(string monthEnd)
	{
		bool queryForNullMonthEnd = false;
		if (string.IsNullOrEmpty(monthEnd) || monthEnd.Equals("Current", StringComparison.OrdinalIgnoreCase) || monthEnd.Equals("null", StringComparison.OrdinalIgnoreCase))
		{
			queryForNullMonthEnd = true;
		}

		clsDatabase _db = new clsDatabase();
		using SqlConnection connection = new SqlConnection(_db.ConnectionString());
		await connection.OpenAsync();

		string sqlQuery = @"
WITH UserHierarchyPaths AS (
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
        parent.ID AS CurrentUserID,
        parent.Role AS CurrentRole,
        parent.IsSubRep,
        uhp.Level + 1 AS Level
    FROM UserHierarchyPaths uhp
    INNER JOIN dbo.UserHierarchy uh ON uhp.CurrentUserID = uh.ChildID
    INNER JOIN dbo.PWords parent ON uh.ParentID = parent.ID
    WHERE (uhp.CurrentRole <> 'Rep' OR ISNULL(uhp.IsSubRep, 0) = 1) AND uhp.Level < 10
),
HierarchyMap AS (
    SELECT 
        StartUserID,
        MAX(CASE WHEN CurrentRole = 'Rep' AND ISNULL(IsSubRep, 0) = 0 THEN CurrentUserID END) AS RepInternalID,
        MAX(CASE WHEN CurrentRole = 'Rep' AND ISNULL(IsSubRep, 0) = 1 THEN CurrentUserID END) AS SubRepInternalID,
        MAX(CASE WHEN CurrentRole = 'Dealer' THEN CurrentUserID END) AS DealerInternalID
    FROM UserHierarchyPaths
    GROUP BY StartUserID
)

SELECT 
    ad.ApplicationID,
    ad.Firstname1 + ' ' + ad.Surname AS ClientName,
    ad.Id_number,
    ad.Permanent_contract,
    ad.DateApplyed,
    
    -- Updated: If MonthEnd is null OR Appr_Decl is null, default to 'P'
    CASE 
        WHEN ad.MonthEnd IS NULL THEN 'P' 
        ELSE ISNULL(ad.Appr_Decl, 'P') 
    END AS Appr_Decl,
    
    ad.Reason,
    ad.AgreedInstallment,
    ad.Authno,
    ad.ApprovedDatetime,

    subRepInfo.RepID AS SubRepId,
    subRepInfo.PName AS SubRepName,

    CASE 
        WHEN startingUser.Role NOT IN ('Dealer', 'Rep') THEN startingUser.ConsultentID 
        ELSE NULL 
    END AS ConsultantID, 
    CASE 
        WHEN startingUser.Role NOT IN ('Dealer', 'Rep') THEN startingUser.PName 
        ELSE NULL 
    END AS ConsultantName,

    dealerInfo.DealerID AS DealerID,
    dealerInfo.PName AS DealerName,

    repInfo.RepID AS RepID,
    repInfo.PName AS RepName,
    repInfo.RepCode AS AriaCode,

    ISNULL(au.UploadedDocsError, 0) AS UploadedDocsError,
    ISNULL(au.AdditionalInfoError, 0) AS AdditionalInfoError,
    CASE WHEN ad.EmployerName IS NOT NULL AND ad.BankName IS NOT NULL THEN 1 ELSE 0 END AS IsDataCaptured,
    ISNULL(ad.EmploymentConfirmed, 0) AS EmploymentConfirmed,
    ISNULL(ad.ClientConfirmed, 0) AS ClientConfirmed,
    ar.Status AS AffordabilityStatus,
    CASE WHEN ad.CustomerSig IS NULL THEN 0 ELSE 1 END AS Signed,
    
    (SELECT COUNT(DISTINCT DocumentType) FROM ApplicationFiles AS af 
     WHERE (ApplicationID = ad.ApplicationID) AND (IsDeleted = 0) 
     AND (DocumentType IN ('Bank Statements', 'ID Document', 'Pay Slips / Letter from employer'))) AS RequiredDocsCount,
    
    ad.PreApproveSurplus AS PreApprovedAmount,
    ad.CCFinalAmount AS CustomerConfirmationChangedAmount,
    ar.VettedFinalSalary,
    ar.VettedFinalAdditionalIncome,
    ar.VettedFinalDebitOrders,
    (ISNULL(ar.VettedFinalExpenses, 0) + 
     ISNULL((SELECT SUM(ca.INSTALMENT_AMOUNT) FROM CPA_Accounts ca 
             INNER JOIN CreditReport cr ON ca.CC_ENQUIRY_ID = cr.CC_ENQUIRY_ID 
             WHERE cr.ApplicationID = ad.ApplicationID AND ca.STATUS_CODE_DESC = 'OPEN/CURRENT'), 0) +
     ISNULL((SELECT SUM(na.INSTALMENT_AMOUNT) FROM NLR_Accounts na 
             INNER JOIN CreditReport cr ON na.CC_ENQUIRY_ID = cr.CC_ENQUIRY_ID 
             WHERE cr.ApplicationID = ad.ApplicationID AND na.STATUS_CODE_DESC = 'OPEN/CURRENT'), 0)
    ) AS VettedFinalExpenses,
    TRY_CAST(ad.Nettsalary AS DECIMAL(18,2)) AS Nettsalary,
    TRY_CAST(ad.AdditionalIncome AS DECIMAL(18,2)) AS AdditionalIncome,
    ad.Address1,
    ad.Address2,
    ad.Suburb,
    ad.City,
    ad.Province,
    ad.Postcode,
    TRY_CAST(ad.RentAmount AS DECIMAL(18,2)) AS RentAmount,
    ad.Phone_cell,
    ad.CustomerEmail,
    ad.Sex,

    (SELECT TOP 1 psr.Score FROM PersonScoreResult psr 
     INNER JOIN PersonScoreReport psrp ON psr.PersonScoreReportID = psrp.PersonScoreReportID 
     WHERE psrp.ApplicationID = ad.ApplicationID AND psr.ResultType = 'SRC' 
     ORDER BY psrp.ReportDate DESC) AS CreditScore,

    ISNULL((SELECT SUM(ca.INSTALMENT_AMOUNT) FROM CPA_Accounts ca 
     INNER JOIN CreditReport cr ON ca.CC_ENQUIRY_ID = cr.CC_ENQUIRY_ID 
     WHERE cr.ApplicationID = ad.ApplicationID AND ca.STATUS_CODE_DESC = 'OPEN/CURRENT'), 0) AS CPA_Instalment,
    
    ISNULL((SELECT SUM(na.INSTALMENT_AMOUNT) FROM NLR_Accounts na 
     INNER JOIN CreditReport cr ON na.CC_ENQUIRY_ID = cr.CC_ENQUIRY_ID 
     WHERE cr.ApplicationID = ad.ApplicationID AND na.STATUS_CODE_DESC = 'OPEN/CURRENT'), 0) AS NLR_Instalment,
    
    ar.FinalSurplus,
    startingUser.Min_Score,
    
    CASE WHEN ad.Appr_Decl = 'D' THEN ad.Reason ELSE NULL END AS Declined_Reason,
    
    ad.AgreedLoanAmount,
    ad.AgreedTerm,
    ar.FinalMaxInstallment AS Vetted_Revised_Offer,
    ad.FinalLoanAmount AS FinalAmount,
    ad.FinalInstallment,
    ad.FinalTerm,
    ad.ROFinalAmount,
    ad.ROFinalInstallment,
    ad.ROFinalTerms,
    ad.CCFinalAmount,
    ad.CCFinalInstallment,
    ad.CCFinalTerms,
    startingUser.Contact as ContactPerson,
    ad.MonthEnd, 
    ar.Status AS ReportStatus

FROM ApplicationData AS ad
LEFT OUTER JOIN ApplicationUpdates AS au ON ad.ApplicationID = au.ApplicationID
LEFT OUTER JOIN AffordabilityReport AS ar ON ad.ApplicationID = ar.ApplicationId and ar.Active = 1

LEFT JOIN [dbo].[PWords] startingUser
    ON CAST(ad.Dealer_code AS VARCHAR(50)) = CAST(startingUser.ConsultentID AS VARCHAR(50))
    OR CAST(ad.Dealer_code AS VARCHAR(50)) = CAST(startingUser.DealerID AS VARCHAR(50))
    OR CAST(ad.Dealer_code AS VARCHAR(50)) = CAST(startingUser.RepID AS VARCHAR(50))

LEFT JOIN HierarchyMap hm ON startingUser.ID = hm.StartUserID

LEFT JOIN [dbo].[PWords] repInfo ON hm.RepInternalID = repInfo.ID
LEFT JOIN [dbo].[PWords] subRepInfo ON hm.SubRepInternalID = subRepInfo.ID
LEFT JOIN [dbo].[PWords] dealerInfo ON hm.DealerInternalID = dealerInfo.ID

WHERE (ad.Firstname1 <> 'Test')
  AND (
        (@QueryForNullMonthEnd = 1 AND ad.MonthEnd IS NULL) OR (ad.MonthEnd = @MonthEnd)
  OR 
        (ad.MonthEnd IS NULL)
      )

ORDER BY ad.DateApplyed DESC";

		var rawData = (await connection.QueryAsync<dynamic>(sqlQuery, new
		{
			MonthEnd = monthEnd,
			QueryForNullMonthEnd = queryForNullMonthEnd ? 1 : 0
		})).ToList();

		using XLWorkbook workbook = new XLWorkbook();
		IXLWorksheet ws = workbook.Worksheets.Add("Month End Full Report");

		// Title block
		IXLCell titleCell = ws.Cell(1, 1);
		titleCell.Value = "Month End Full Report - " + (queryForNullMonthEnd ? "Current" : monthEnd);
		titleCell.Style.Font.Bold = true;
		titleCell.Style.Font.FontSize = 14.0;
		titleCell.Style.Fill.BackgroundColor = XLColor.FromHtml("#1F4E78");
		titleCell.Style.Font.FontColor = XLColor.White;
		ws.Range(1, 1, 1, 66).Merge();

		// Headers
		string[] headers = new string[]
		{
			"Application ID", "Client Name", "ID Number", "Permanent Contract", "Date Applied", "Time Applied",
			"Appr Decl", "Reason", "Agreed Installment", "Auth No", "Date Approved", "Time Approved",
			"Sub Rep ID", "Sub Rep Name", "Consultant ID", "Consultant Name", "Dealer ID",
			"Dealer Name", "Rep ID", "Rep Name", "Area Code", "Uploaded Docs Error",
			"Additional Info Error", "Is Data Captured", "Employment Confirmed", "Client Confirmed", "Affordability Status",
			"Signed", "Required Docs Count", "Pre Approved Amount", "Customer Confirmation Changed Amount", "Vetted Final Salary",
			"Vetted Final Additional Income", "Vetted Final Debit Orders", "Vetted Final Expenses", "Nett Salary", "Additional Income",
			"Address 1", "Address 2", "Suburb", "City", "Province",
			"Postcode", "Rent Amount", "Phone Cell", "Customer Email", "Sex",
			"Credit Score", "CPA Instalment", "NLR Instalment", "Final Surplus", "Min Score",
			"Declined Reason", "Agreed Loan Amount", "Agreed Term", "Vetted Revised Offer", "Final Amount",
			"Final Installment", "Final Term", "RO Final Amount", "RO Final Installment", "RO Final Terms",
			"CC Final Amount", "CC Final Installment", "CC Final Terms", "Contact Person", "Month End",
			"Status"
		};

		for (int i = 0; i < headers.Length; i++)
		{
			IXLCell cell = ws.Cell(2, i + 1);
			cell.Value = headers[i];
			cell.Style.Font.Bold = true;
			cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#D9E1F2");
			cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		}

		int rowIdx = 3;
		foreach (var item in rawData)
		{
			var dict = (IDictionary<string, object>)item;

			SetCell(ws.Cell(rowIdx, 1), dict, "ApplicationID");
			SetCell(ws.Cell(rowIdx, 2), dict, "ClientName");
			SetCell(ws.Cell(rowIdx, 3), dict, "Id_number");
			SetCell(ws.Cell(rowIdx, 4), dict, "Permanent_contract");
			SetCell(ws.Cell(rowIdx, 5), dict, "DateApplyed", "yyyy-MM-dd");
			SetCell(ws.Cell(rowIdx, 6), dict, "DateApplyed", "HH:mm:ss");
			SetCell(ws.Cell(rowIdx, 7), dict, "Appr_Decl");
			SetCell(ws.Cell(rowIdx, 8), dict, "Reason");
			SetCell(ws.Cell(rowIdx, 9), dict, "AgreedInstallment", "#,##0");
			SetCell(ws.Cell(rowIdx, 10), dict, "Authno");
			SetCell(ws.Cell(rowIdx, 11), dict, "ApprovedDatetime", "yyyy-MM-dd");
			SetCell(ws.Cell(rowIdx, 12), dict, "ApprovedDatetime", "HH:mm:ss");
			SetCell(ws.Cell(rowIdx, 13), dict, "ConsultantID");
			SetCell(ws.Cell(rowIdx, 14), dict, "ConsultantName");
			SetCell(ws.Cell(rowIdx, 15), dict, "DealerID");
			SetCell(ws.Cell(rowIdx, 16), dict, "DealerName");
			SetCell(ws.Cell(rowIdx, 17), dict, "RepID");
			SetCell(ws.Cell(rowIdx, 18), dict, "RepName");
			SetCell(ws.Cell(rowIdx, 19), dict, "SubRepId");
			SetCell(ws.Cell(rowIdx, 20), dict, "SubRepName");
			SetCell(ws.Cell(rowIdx, 21), dict, "AriaCode");
			SetCell(ws.Cell(rowIdx, 22), dict, "UploadedDocsError");
			SetCell(ws.Cell(rowIdx, 23), dict, "AdditionalInfoError");
			SetCell(ws.Cell(rowIdx, 24), dict, "IsDataCaptured");
			SetCell(ws.Cell(rowIdx, 25), dict, "EmploymentConfirmed");
			SetCell(ws.Cell(rowIdx, 26), dict, "ClientConfirmed");
			SetCell(ws.Cell(rowIdx, 27), dict, "AffordabilityStatus");
			SetCell(ws.Cell(rowIdx, 28), dict, "Signed");
			SetCell(ws.Cell(rowIdx, 29), dict, "RequiredDocsCount");
			SetCell(ws.Cell(rowIdx, 30), dict, "PreApprovedAmount", "#,##0");
			SetCell(ws.Cell(rowIdx, 31), dict, "CustomerConfirmationChangedAmount", "#,##0");
			SetCell(ws.Cell(rowIdx, 32), dict, "VettedFinalSalary", "#,##0");
			SetCell(ws.Cell(rowIdx, 33), dict, "VettedFinalAdditionalIncome", "#,##0");
			SetCell(ws.Cell(rowIdx, 34), dict, "VettedFinalDebitOrders", "#,##0");
			SetCell(ws.Cell(rowIdx, 35), dict, "VettedFinalExpenses", "#,##0");
			SetCell(ws.Cell(rowIdx, 36), dict, "Nettsalary", "#,##0");
			SetCell(ws.Cell(rowIdx, 37), dict, "AdditionalIncome", "#,##0");
			SetCell(ws.Cell(rowIdx, 38), dict, "Address1");
			SetCell(ws.Cell(rowIdx, 39), dict, "Address2");
			SetCell(ws.Cell(rowIdx, 40), dict, "Suburb");
			SetCell(ws.Cell(rowIdx, 41), dict, "City");
			SetCell(ws.Cell(rowIdx, 42), dict, "Province");
			SetCell(ws.Cell(rowIdx, 43), dict, "Postcode");
			SetCell(ws.Cell(rowIdx, 44), dict, "RentAmount", "#,##0");
			SetCell(ws.Cell(rowIdx, 45), dict, "Phone_cell");
			SetCell(ws.Cell(rowIdx, 46), dict, "CustomerEmail");
			SetCell(ws.Cell(rowIdx, 47), dict, "Sex");
			SetCell(ws.Cell(rowIdx, 48), dict, "CreditScore");
			SetCell(ws.Cell(rowIdx, 49), dict, "CPA_Instalment", "#,##0");
			SetCell(ws.Cell(rowIdx, 50), dict, "NLR_Instalment", "#,##0");
			SetCell(ws.Cell(rowIdx, 51), dict, "FinalSurplus", "#,##0");
			SetCell(ws.Cell(rowIdx, 52), dict, "Min_Score");
			SetCell(ws.Cell(rowIdx, 53), dict, "Declined_Reason");
			SetCell(ws.Cell(rowIdx, 54), dict, "AgreedLoanAmount", "#,##0");
			SetCell(ws.Cell(rowIdx, 55), dict, "AgreedTerm");
			SetCell(ws.Cell(rowIdx, 56), dict, "Vetted_Revised_Offer", "#,##0");
			SetCell(ws.Cell(rowIdx, 57), dict, "FinalAmount", "#,##0");
			SetCell(ws.Cell(rowIdx, 58), dict, "FinalInstallment", "#,##0");
			SetCell(ws.Cell(rowIdx, 59), dict, "FinalTerm");
			SetCell(ws.Cell(rowIdx, 60), dict, "ROFinalAmount", "#,##0");
			SetCell(ws.Cell(rowIdx, 61), dict, "ROFinalInstallment", "#,##0");
			SetCell(ws.Cell(rowIdx, 62), dict, "ROFinalTerms");
			SetCell(ws.Cell(rowIdx, 63), dict, "CCFinalAmount", "#,##0");
			SetCell(ws.Cell(rowIdx, 64), dict, "CCFinalInstallment", "#,##0");
			SetCell(ws.Cell(rowIdx, 65), dict, "CCFinalTerms");
			SetCell(ws.Cell(rowIdx, 66), dict, "ContactPerson");
			SetCell(ws.Cell(rowIdx, 67), dict, "MonthEnd");

			for (int col = 1; col <= 67; col++)
			{
				ws.Cell(rowIdx, col).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
			}
			rowIdx++;
		}

		if (rowIdx > 3)
		{
			ws.Range(2, 1, rowIdx - 1, 67).Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
			ws.Range(3, 1, rowIdx - 1, 67).Style.Border.InsideBorder = XLBorderStyleValues.Thin;
			ws.Range(3, 1, rowIdx - 1, 67).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
		}

		ws.Columns(1, 67).AdjustToContents();

		using MemoryStream stream = new MemoryStream();
		workbook.SaveAs(stream);
		return stream.ToArray();
	}

	private void SetCell(IXLCell cell, IDictionary<string, object> dict, string key, string format = null)
	{
		if (!dict.TryGetValue(key, out var val) || val == null || val == DBNull.Value)
		{
			cell.Value = "-";
			return;
		}

		if (val is string s)
		{
			cell.Value = s;
		}
		else if (val is int i)
		{
			cell.Value = i;
		}
		else if (val is long l)
		{
			cell.Value = l;
		}
		else if (val is double d)
		{
			cell.Value = d;
		}
		else if (val is decimal dec)
		{
			cell.Value = (double)dec;
		}
		else if (val is DateTime dt)
		{
			cell.Value = dt;
			if (string.IsNullOrEmpty(format))
			{
				cell.Style.DateFormat.Format = "yyyy-MM-dd HH:mm:ss";
			}
		}
		else if (val is bool b)
		{
			cell.Value = b;
		}
		else
		{
			string str = val.ToString();
			if (decimal.TryParse(str, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out decimal parsedDec))
			{
				cell.Value = (double)parsedDec;
			}
			else
			{
				cell.Value = str;
			}
		}

		if (!string.IsNullOrEmpty(format))
		{
			if (format.Contains("y") || format.Contains("M") || format.Contains("d"))
			{
				cell.Style.DateFormat.Format = format;
			}
			else
			{
				cell.Style.NumberFormat.Format = format;
			}
		}
	}

	public async Task<int> PopulateDealTotalValuesAsync()
	{
		clsDatabase dbHelper = new clsDatabase();
		int updatedCount = 0;
		using (SqlConnection connection = new SqlConnection(dbHelper.ConnectionString()))
		{
			await connection.OpenAsync();
			var deals = (await connection.QueryAsync<dynamic>(
				@"SELECT ApplicationID, 
                         ISNULL(FinalLoanAmount, 0) AS Loan, 
                         ISNULL(IntrestRate, 0) AS Rate, 
                         ISNULL(FinalTerm, 0) AS Term, 
                         ISNULL(FinalInstallment, 0) AS Installment 
                  FROM dbo.ApplicationData 
                  WHERE Appr_Decl IN ('Approved', 'A')")).ToList();

			foreach (var d in deals)
			{
				decimal loan = Convert.ToDecimal(d.Loan);
				decimal rate = Convert.ToDecimal(d.Rate);
				int term = Convert.ToInt32(d.Term);
				decimal inst = Convert.ToDecimal(d.Installment);

				if (loan > 0m && term > 0 && inst > 0m)
				{
					decimal totalVal = SharedModels.Classes.LoanCalculator.GetDealTotalValue(loan, rate, term, inst);
					await connection.ExecuteAsync(
						"UPDATE dbo.ApplicationData SET DealTotalValue = @Val WHERE ApplicationID = @ID",
						new { Val = totalVal, ID = Convert.ToInt64(d.ApplicationID) }
					);
					updatedCount++;
				}
			}
		}
		return updatedCount;
	}

    private class WeeklyCommunicationRow
    {
        public DateTime Date { get; set; }
        public string Employee { get; set; }
        public string RepCode { get; set; }
        public int? Calls { get; set; }
        public int? WhatsApp { get; set; }
        public int? Email { get; set; }
        public int? SMS { get; set; }
        public decimal? AvgCallMin { get; set; }
        public decimal? CallMin { get; set; }
        public int? Comments { get; set; }
        public int? Total { get; set; }
    }

    public async Task<byte[]> GenerateWeeklyCommunicationSalesOfficeReportAsync(string dateFrom, string dateTo, string userGroup)
    {
        DateTime resolvedStart;
        if (!DateTime.TryParse(dateFrom, out resolvedStart))
            resolvedStart = DateTime.Today.AddMonths(-1);
        DateTime resolvedEnd;
        if (!DateTime.TryParse(dateTo, out resolvedEnd))
            resolvedEnd = DateTime.Today;
        resolvedEnd = resolvedEnd.Date.AddDays(1).AddSeconds(-1);

        string sqlQuery = @"
SELECT DATEADD(wk, DATEDIFF(wk, 0, Daily_Communication.Date), 0) AS Date, Daily_Communication.Employee, 
       MAX(RepCodeSub.RepCode) AS RepCode,
       SUM(Daily_Communication.Calls) AS Calls, SUM(Daily_Communication.WhatsApp) AS WhatsApp, 
       SUM(Daily_Communication.Emails) AS Email, SUM(Daily_Communication.SMS) AS SMS, 
       AVG(CAST(Daily_Communication.CallMin AS FLOAT) / NULLIF(Daily_Communication.Calls, 0)) AS AvgCallMin, 
       SUM(Daily_Communication.CallMin) AS CallMin, 
       SUM(Daily_Communication.Comments) AS Comments,
       SUM(Daily_Communication.Calls) + SUM(Daily_Communication.WhatsApp) + SUM(Daily_Communication.Emails) + SUM(Daily_Communication.SMS) as Total
FROM Daily_Communication 
LEFT JOIN PWords ON LTRIM(RTRIM(Daily_Communication.Employee)) = LTRIM(RTRIM(PWords.PName))
OUTER APPLY (SELECT TOP 1 p2.RepCode FROM PWords p2 WHERE LTRIM(RTRIM(p2.PName)) = LTRIM(RTRIM(Daily_Communication.Employee)) AND p2.RepCode IS NOT NULL) AS RepCodeSub
WHERE (Daily_Communication.Date >= @DateFrom) AND (Daily_Communication.Date <= @DateTo) 
  AND (@UserGroup IS NULL OR @UserGroup = '' OR PWords.UserGroup = @UserGroup OR PWords.UserGroup IS NULL)
GROUP BY DATEADD(wk, DATEDIFF(wk, 0, Daily_Communication.Date), 0), Daily_Communication.Employee";

        List<WeeklyCommunicationRow> rawData = new List<WeeklyCommunicationRow>();
        clsDatabase db = new clsDatabase();
        using (SqlConnection connection = new SqlConnection(db.ConnectionString()))
        {
            await connection.OpenAsync();
            rawData = (await connection.QueryAsync<WeeklyCommunicationRow>(sqlQuery, new
            {
                DateFrom = resolvedStart,
                DateTo = resolvedEnd,
                UserGroup = userGroup
            })).ToList();
        }

        var distinctWeeks = rawData.Select(x => x.Date).Distinct().OrderBy(d => d).ToList();
        var distinctEmployees = rawData.Select(x => x.Employee).Distinct().OrderBy(e => e).ToList();

        using XLWorkbook workbook = new XLWorkbook();
        IXLWorksheet ws = workbook.Worksheets.Add("Weekly Comm. Sales Office");
        
        ws.Cell(1, 1).Value = "WEEKLY SALES CALL REPORT";
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 14;
        
        ws.Cell(2, 1).Value = "LOAN AGENTS";
        ws.Cell(2, 1).Style.Font.Bold = true;
        
        int colIndex = 2; 
        
        foreach (var employee in distinctEmployees)
        {
            var empData = rawData.FirstOrDefault(x => x.Employee == employee);
            string repCode = empData?.RepCode ?? "";

            var r1 = ws.Range(3, colIndex, 3, colIndex + 7);
            r1.Merge();
            r1.Value = repCode;
            r1.Style.Border.OutsideBorder = XLBorderStyleValues.Medium;
            r1.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            
            var r2 = ws.Range(4, colIndex, 4, colIndex + 7);
            r2.Merge();
            r2.Value = employee;
            r2.Style.Border.OutsideBorder = XLBorderStyleValues.Medium;
            r2.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            
            string[] headers = { "Calls", "SMS", "WhatsApp", "Emails", "TOTAL", "Total Call Mins", "Ave Min per Call", "Comments" };
            for (int i = 0; i < headers.Length; i++)
            {
                var cell = ws.Cell(5, colIndex + i);
                cell.Value = headers[i];
                cell.Style.Font.Bold = true;
                cell.Style.Alignment.TextRotation = 90;
                cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            }
            colIndex += 8;
        }
        
        ws.Range(3, 1, 4, 1).Merge();
        ws.Cell(5, 1).Value = "Week Ended";
        ws.Cell(5, 1).Style.Font.Bold = true;
        ws.Cell(5, 1).Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        ws.Cell(5, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        ws.Cell(5, 1).Style.Alignment.TextRotation = 90;
        ws.Cell(5, 1).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        
        ws.Row(5).Height = 100;
        
        int rowIndex = 6;
        foreach (var week in distinctWeeks)
        {
            ws.Cell(rowIndex, 1).Value = week.ToString("dd-MMM-yy");
            ws.Cell(rowIndex, 1).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            
            int empColIndex = 2;
            foreach (var employee in distinctEmployees)
            {
                var data = rawData.FirstOrDefault(x => x.Date == week && x.Employee == employee);
                
                if (data != null)
                {
                    ws.Cell(rowIndex, empColIndex).Value = data.Calls.GetValueOrDefault();
                    ws.Cell(rowIndex, empColIndex + 1).Value = data.SMS.GetValueOrDefault();
                    ws.Cell(rowIndex, empColIndex + 2).Value = data.WhatsApp.GetValueOrDefault();
                    ws.Cell(rowIndex, empColIndex + 3).Value = data.Email.GetValueOrDefault();
                    ws.Cell(rowIndex, empColIndex + 4).Value = data.Total.GetValueOrDefault();
                    
                    var totalTime = TimeSpan.FromMinutes((double)data.CallMin.GetValueOrDefault());
                    ws.Cell(rowIndex, empColIndex + 5).Value = totalTime;
                    ws.Cell(rowIndex, empColIndex + 5).Style.NumberFormat.Format = "[h]:mm:ss";
                    
                    var avgTime = TimeSpan.FromMinutes((double)data.AvgCallMin.GetValueOrDefault());
                    ws.Cell(rowIndex, empColIndex + 6).Value = avgTime;
                    ws.Cell(rowIndex, empColIndex + 6).Style.NumberFormat.Format = "[h]:mm:ss";
                    
                    ws.Cell(rowIndex, empColIndex + 7).Value = data.Comments.GetValueOrDefault();
                }
                else
                {
                    for (int i = 0; i < 8; i++) ws.Cell(rowIndex, empColIndex + i).Value = 0;
                    ws.Cell(rowIndex, empColIndex + 5).Value = TimeSpan.Zero;
                    ws.Cell(rowIndex, empColIndex + 5).Style.NumberFormat.Format = "[h]:mm:ss";
                    ws.Cell(rowIndex, empColIndex + 6).Value = TimeSpan.Zero;
                    ws.Cell(rowIndex, empColIndex + 6).Style.NumberFormat.Format = "[h]:mm:ss";
                }
                
                for (int i = 0; i < 8; i++)
                    ws.Cell(rowIndex, empColIndex + i).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                    
                empColIndex += 8;
            }
            rowIndex++;
        }
        
        ws.Cell(rowIndex, 1).Value = "AVERAGE";
        ws.Cell(rowIndex, 1).Style.Font.Bold = true;
        ws.Cell(rowIndex, 1).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        
        int cIndex = 2;
        foreach (var employee in distinctEmployees)
        {
            var empData = rawData.Where(x => x.Employee == employee).ToList();
            var count = empData.Count;
            if (count > 0)
            {
                ws.Cell(rowIndex, cIndex).Value = empData.Average(x => x.Calls.GetValueOrDefault());
                ws.Cell(rowIndex, cIndex + 1).Value = empData.Average(x => x.SMS.GetValueOrDefault());
                ws.Cell(rowIndex, cIndex + 2).Value = empData.Average(x => x.WhatsApp.GetValueOrDefault());
                ws.Cell(rowIndex, cIndex + 3).Value = empData.Average(x => x.Email.GetValueOrDefault());
                ws.Cell(rowIndex, cIndex + 4).Value = empData.Average(x => x.Total.GetValueOrDefault());
                
                ws.Cell(rowIndex, cIndex + 5).Value = TimeSpan.FromMinutes((double)empData.Average(x => x.CallMin.GetValueOrDefault()));
                ws.Cell(rowIndex, cIndex + 5).Style.NumberFormat.Format = "[h]:mm:ss";
                
                ws.Cell(rowIndex, cIndex + 6).Value = TimeSpan.FromMinutes((double)empData.Average(x => x.AvgCallMin.GetValueOrDefault()));
                ws.Cell(rowIndex, cIndex + 6).Style.NumberFormat.Format = "[h]:mm:ss";
                
                ws.Cell(rowIndex, cIndex + 7).Value = empData.Average(x => x.Comments.GetValueOrDefault());
            }
            else
            {
                for (int i = 0; i < 8; i++) ws.Cell(rowIndex, cIndex + i).Value = 0;
                ws.Cell(rowIndex, cIndex + 5).Value = TimeSpan.Zero;
                ws.Cell(rowIndex, cIndex + 5).Style.NumberFormat.Format = "[h]:mm:ss";
                ws.Cell(rowIndex, cIndex + 6).Value = TimeSpan.Zero;
                ws.Cell(rowIndex, cIndex + 6).Style.NumberFormat.Format = "[h]:mm:ss";
            }
            
            for (int i = 0; i < 8; i++)
            {
                ws.Cell(rowIndex, cIndex + i).Style.Font.Bold = true;
                ws.Cell(rowIndex, cIndex + i).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                if (i < 5 || i == 7) ws.Cell(rowIndex, cIndex + i).Style.NumberFormat.Format = "0";
            }
            cIndex += 8;
        }
        rowIndex++;
        
        ws.Cell(rowIndex, 1).Value = "4 Wk Avg";
        ws.Cell(rowIndex, 1).Style.Font.Bold = true;
        ws.Cell(rowIndex, 1).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        
        var last4Weeks = distinctWeeks.OrderByDescending(d => d).Take(4).ToList();
        cIndex = 2;
        foreach (var employee in distinctEmployees)
        {
            var emp4WkData = rawData.Where(x => x.Employee == employee && last4Weeks.Contains(x.Date)).ToList();
            var count = emp4WkData.Count;
            if (count > 0)
            {
                ws.Cell(rowIndex, cIndex).Value = emp4WkData.Average(x => x.Calls.GetValueOrDefault());
                ws.Cell(rowIndex, cIndex + 1).Value = emp4WkData.Average(x => x.SMS.GetValueOrDefault());
                ws.Cell(rowIndex, cIndex + 2).Value = emp4WkData.Average(x => x.WhatsApp.GetValueOrDefault());
                ws.Cell(rowIndex, cIndex + 3).Value = emp4WkData.Average(x => x.Email.GetValueOrDefault());
                ws.Cell(rowIndex, cIndex + 4).Value = emp4WkData.Average(x => x.Total.GetValueOrDefault());
                
                ws.Cell(rowIndex, cIndex + 5).Value = TimeSpan.FromMinutes((double)emp4WkData.Average(x => x.CallMin.GetValueOrDefault()));
                ws.Cell(rowIndex, cIndex + 5).Style.NumberFormat.Format = "[h]:mm:ss";
                
                ws.Cell(rowIndex, cIndex + 6).Value = TimeSpan.FromMinutes((double)emp4WkData.Average(x => x.AvgCallMin.GetValueOrDefault()));
                ws.Cell(rowIndex, cIndex + 6).Style.NumberFormat.Format = "[h]:mm:ss";
                
                ws.Cell(rowIndex, cIndex + 7).Value = emp4WkData.Average(x => x.Comments.GetValueOrDefault());
            }
            else
            {
                for (int i = 0; i < 8; i++) ws.Cell(rowIndex, cIndex + i).Value = 0;
                ws.Cell(rowIndex, cIndex + 5).Value = TimeSpan.Zero;
                ws.Cell(rowIndex, cIndex + 5).Style.NumberFormat.Format = "[h]:mm:ss";
                ws.Cell(rowIndex, cIndex + 6).Value = TimeSpan.Zero;
                ws.Cell(rowIndex, cIndex + 6).Style.NumberFormat.Format = "[h]:mm:ss";
            }
            
            for (int i = 0; i < 8; i++)
            {
                ws.Cell(rowIndex, cIndex + i).Style.Font.Bold = true;
                ws.Cell(rowIndex, cIndex + i).Style.Border.OutsideBorder = XLBorderStyleValues.Medium;
                if (i < 5 || i == 7) ws.Cell(rowIndex, cIndex + i).Style.NumberFormat.Format = "0";
            }
            cIndex += 8;
        }
        
        ws.Columns().AdjustToContents();
        
        using MemoryStream stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    public async Task<byte[]> GenerateGoodsCategoryPerformanceReportAsync(string startDateStr, string endDateStr)
    {
        DateTime? startDate = null;
        DateTime? endDate = null;

        if (DateTime.TryParse(startDateStr, out DateTime parsedStart)) startDate = parsedStart;
        if (DateTime.TryParse(endDateStr, out DateTime parsedEnd)) endDate = parsedEnd;

        const string sql = @"
            SELECT 
                gc.CategoryID,
                gc.CategoryName,
                COUNT(app.ApplicationID) AS TotalApplications,
                SUM(CASE WHEN app.Status IN ('Approved', 'Paid') OR app.Appr_Decl = 'Approved' THEN 1 ELSE 0 END) AS ApprovedApplications,
                SUM(CASE WHEN app.Status = 'Declined' OR app.Appr_Decl = 'Declined' THEN 1 ELSE 0 END) AS DeclinedApplications,
                AVG(CAST(ISNULL(app.AgreedLoanAmount, ISNULL(app.Loan_amount, ISNULL(app.DealTotalValue, 0))) AS DECIMAL(18,2))) AS AverageLoanAmount,
                AVG(CAST(ISNULL(app.Nettsalary, 0) AS DECIMAL(18,2))) AS AverageNettIncome,
                AVG(CAST(ISNULL(latestScore.CreditScore, 0) AS DECIMAL(18,2))) AS AverageCreditScore,
                SUM(CASE WHEN d.ID_No IS NOT NULL THEN 1 ELSE 0 END) AS RepeatCustomersCount,
                SUM(CASE WHEN app.AgreedInstallment > 0 AND app.AgreedTerm > 0 THEN ((app.AgreedInstallment * app.AgreedTerm) - ISNULL(app.AgreedLoanAmount, ISNULL(app.Loan_amount, 0))) ELSE 0 END) AS TotalInterestEarned,
                SUM(CASE WHEN app.AgreedInstallment > 0 AND app.AgreedTerm > 0 THEN ((app.AgreedInstallment * app.AgreedTerm) - ISNULL(app.AgreedLoanAmount, ISNULL(app.Loan_amount, 0))) ELSE 0 END) AS GrossProfit
            FROM dbo.GoodsCategories gc
            LEFT JOIN dbo.ApplicationData app ON gc.CategoryID = app.GoodsCategoryID 
                AND (@StartDate IS NULL OR app.DateApplyed >= @StartDate)
                AND (@EndDate IS NULL OR app.DateApplyed <= @EndDate)
            LEFT JOIN (
                SELECT 
                    cr.ApplicationID,
                    CAST(cs.SCORE AS DECIMAL(18,2)) AS CreditScore,
                    ROW_NUMBER() OVER (PARTITION BY cr.ApplicationID ORDER BY cr.DateCreated DESC, cr.CC_ENQUIRY_ID DESC) AS RowNum
                FROM dbo.CreditReport cr
                INNER JOIN dbo.CompuScores cs ON cr.CC_ENQUIRY_ID = cs.CC_ENQUIRY_ID
                WHERE cs.SCORE_TYPE = 'SRC' AND ISNUMERIC(cs.SCORE) = 1
            ) latestScore ON app.ApplicationID = latestScore.ApplicationID AND latestScore.RowNum = 1
            LEFT JOIN dbo.data d ON app.Id_number = d.ID_No
            GROUP BY gc.CategoryID, gc.CategoryName
            ORDER BY gc.CategoryName";

        global::DataBase.clsDatabase db = new global::DataBase.clsDatabase();
        using (var conn = new SqlConnection(db.ConnectionString()))
        {
            var rawList = await conn.QueryAsync<dynamic>(sql, new { StartDate = startDate, EndDate = endDate });
            var data = rawList.Select(r =>
            {
                int total = Convert.ToInt32(r.TotalApplications ?? 0);
                int approved = Convert.ToInt32(r.ApprovedApplications ?? 0);
                int declined = Convert.ToInt32(r.DeclinedApplications ?? 0);

                decimal apprPct = total > 0 ? Math.Round(((decimal)approved / total) * 100m, 2) : 0m;
                decimal declPct = total > 0 ? Math.Round(((decimal)declined / total) * 100m, 2) : 0m;

                return new SharedModels.DTO.GoodsCategories.GoodsCategoryPerformanceReportDto
                {
                    CategoryID = Convert.ToInt32(r.CategoryID ?? 0),
                    CategoryName = r.CategoryName?.ToString() ?? "",
                    TotalApplications = total,
                    ApprovedApplications = approved,
                    DeclinedApplications = declined,
                    ApprovalPercentage = apprPct,
                    DeclinePercentage = declPct,
                    AverageLoanAmount = Math.Round(Convert.ToDecimal(r.AverageLoanAmount ?? 0), 2),
                    AverageNettIncome = Math.Round(Convert.ToDecimal(r.AverageNettIncome ?? 0), 2),
                    AverageCreditScore = Math.Round(Convert.ToDecimal(r.AverageCreditScore ?? 0), 1),
                    RepeatCustomersCount = Convert.ToInt32(r.RepeatCustomersCount ?? 0),
                    TotalInterestEarned = Math.Round(Convert.ToDecimal(r.TotalInterestEarned ?? 0), 2),
                    GrossProfit = Math.Round(Convert.ToDecimal(r.GrossProfit ?? 0), 2)
                };
            }).ToList();

            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("Goods Category Performance");

                worksheet.Cell(1, 1).Value = "Challenor Finance - Goods Category Performance Analysis";
                worksheet.Cell(1, 1).Style.Font.Bold = true;
                worksheet.Cell(1, 1).Style.Font.FontSize = 16;
                worksheet.Cell(1, 1).Style.Font.FontColor = XLColor.FromHtml("#0C2B4C");
                worksheet.Row(1).Height = 25;

                string dateRangeStr = $"Report Generated: {DateTime.Now:yyyy-MM-dd HH:mm}";
                if (startDate.HasValue || endDate.HasValue)
                {
                    dateRangeStr += $" | Period: {(startDate.HasValue ? startDate.Value.ToString("yyyy-MM-dd") : "All")} to {(endDate.HasValue ? endDate.Value.ToString("yyyy-MM-dd") : "Present")}";
                }
                worksheet.Cell(2, 1).Value = dateRangeStr;
                worksheet.Cell(2, 1).Style.Font.Italic = true;
                worksheet.Cell(2, 1).Style.Font.FontColor = XLColor.FromHtml("#64748B");

                string[] headers = new string[]
                {
                    "Goods Category",
                    "Total Applications",
                    "Approved Apps",
                    "Declined Apps",
                    "Approval %",
                    "Decline %",
                    "Avg Loan Amount (ZAR)",
                    "Avg Nett Income (ZAR)",
                    "Avg Credit Score",
                    "Repeat Customers",
                    "Total Interest Earned (ZAR)",
                    "Gross Profit (ZAR)"
                };

                for (int i = 0; i < headers.Length; i++)
                {
                    var cell = worksheet.Cell(4, i + 1);
                    cell.Value = headers[i];
                    cell.Style.Font.Bold = true;
                    cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#0E6ABA");
                    cell.Style.Font.FontColor = XLColor.White;
                    cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                }
                worksheet.Row(4).Height = 22;

                int row = 5;
                foreach (var item in data)
                {
                    worksheet.Cell(row, 1).Value = item.CategoryName;
                    worksheet.Cell(row, 2).Value = item.TotalApplications;
                    worksheet.Cell(row, 3).Value = item.ApprovedApplications;
                    worksheet.Cell(row, 4).Value = item.DeclinedApplications;
                    worksheet.Cell(row, 5).Value = item.ApprovalPercentage / 100m;
                    worksheet.Cell(row, 6).Value = item.DeclinePercentage / 100m;
                    worksheet.Cell(row, 7).Value = item.AverageLoanAmount;
                    worksheet.Cell(row, 8).Value = item.AverageNettIncome;
                    worksheet.Cell(row, 9).Value = item.AverageCreditScore;
                    worksheet.Cell(row, 10).Value = item.RepeatCustomersCount;
                    worksheet.Cell(row, 11).Value = item.TotalInterestEarned;
                    worksheet.Cell(row, 12).Value = item.GrossProfit;

                    worksheet.Cell(row, 5).Style.NumberFormat.Format = "0.0%";
                    worksheet.Cell(row, 6).Style.NumberFormat.Format = "0.0%";
                    worksheet.Cell(row, 7).Style.NumberFormat.Format = "R #,##0.00";
                    worksheet.Cell(row, 8).Style.NumberFormat.Format = "R #,##0.00";
                    worksheet.Cell(row, 9).Style.NumberFormat.Format = "#,##0.0";
                    worksheet.Cell(row, 11).Style.NumberFormat.Format = "R #,##0.00";
                    worksheet.Cell(row, 12).Style.NumberFormat.Format = "R #,##0.00";
                    row++;
                }

                if (data.Any())
                {
                    worksheet.Cell(row, 1).Value = "TOTAL / AVERAGE";
                    worksheet.Cell(row, 2).Value = data.Sum(x => x.TotalApplications);
                    worksheet.Cell(row, 3).Value = data.Sum(x => x.ApprovedApplications);
                    worksheet.Cell(row, 4).Value = data.Sum(x => x.DeclinedApplications);

                    int totalApps = data.Sum(x => x.TotalApplications);
                    int totalAppr = data.Sum(x => x.ApprovedApplications);
                    int totalDecl = data.Sum(x => x.DeclinedApplications);

                    worksheet.Cell(row, 5).Value = totalApps > 0 ? (decimal)totalAppr / totalApps : 0m;
                    worksheet.Cell(row, 6).Value = totalApps > 0 ? (decimal)totalDecl / totalApps : 0m;
                    worksheet.Cell(row, 7).Value = data.Average(x => x.AverageLoanAmount);
                    worksheet.Cell(row, 8).Value = data.Average(x => x.AverageNettIncome);
                    worksheet.Cell(row, 9).Value = data.Average(x => x.AverageCreditScore);
                    worksheet.Cell(row, 10).Value = data.Sum(x => x.RepeatCustomersCount);
                    worksheet.Cell(row, 11).Value = data.Sum(x => x.TotalInterestEarned);
                    worksheet.Cell(row, 12).Value = data.Sum(x => x.GrossProfit);

                    var totalRow = worksheet.Row(row);
                    totalRow.Style.Font.Bold = true;
                    totalRow.Style.Fill.BackgroundColor = XLColor.FromHtml("#F8FAFC");
                    worksheet.Cell(row, 5).Style.NumberFormat.Format = "0.0%";
                    worksheet.Cell(row, 6).Style.NumberFormat.Format = "0.0%";
                    worksheet.Cell(row, 7).Style.NumberFormat.Format = "R #,##0.00";
                    worksheet.Cell(row, 8).Style.NumberFormat.Format = "R #,##0.00";
                    worksheet.Cell(row, 9).Style.NumberFormat.Format = "#,##0.0";
                    worksheet.Cell(row, 11).Style.NumberFormat.Format = "R #,##0.00";
                    worksheet.Cell(row, 12).Style.NumberFormat.Format = "R #,##0.00";
                }

                worksheet.Columns().AdjustToContents();
                using MemoryStream stream = new MemoryStream();
                workbook.SaveAs(stream);
                return stream.ToArray();
            }
        }
    }

    public async Task<byte[]> GenerateIncompleteInstallmentsReportAsync(string? startDateStr, string? endDateStr, string? crCtrlr)
    {
        clsDatabase db = new clsDatabase();
        using var conn = new SqlConnection(db.ConnectionString());
        var sb = new System.Text.StringBuilder(@"
            SELECT 
                Amplifin_Mandates.LoanRefNo AS [Loan Ref],
                data.Acc AS [Account No],
                data.[Full First Name] AS [First Name],
                data.Surname AS [Surname],
                data.ID_No AS [ID Number],
                data.Cell AS [Cell],
                data.Tel_Home AS [Tel Home],
                data.Tel_Work AS [Tel Work],
                Amplifin_Instalments.InstalmentNumber AS [Inst #],
                Amplifin_Instalments.ActionDate AS [Action Date],
                Amplifin_Mandates.InstalmentAmount AS [Amount],
                Amplifin_Instalments.Status AS [Installment Status],
                Amplifin_Mandates.Status AS [Mandate Status],
                data.CrCtrlr AS [Cr Ctrlr],
                Amplifin_Instalments.LastUpdated AS [Last Updated]
            FROM Amplifin_Mandates
            INNER JOIN Amplifin_Instalments ON Amplifin_Mandates.RecordID = Amplifin_Instalments.RecordID
            LEFT OUTER JOIN data ON Amplifin_Mandates.LoanRefNo = data.Auth_No
            WHERE Amplifin_Mandates.Status NOT IN ('CANCELLED', 'STOPPED', 'INVALID')
              AND Amplifin_Instalments.Status = 'INCOMPLETE'
        ");

        var parameters = new DynamicParameters();

        if (!string.IsNullOrWhiteSpace(startDateStr) && DateTime.TryParse(startDateStr, out DateTime startDate))
        {
            sb.AppendLine(" AND Amplifin_Instalments.ActionDate >= @StartDate");
            parameters.Add("StartDate", startDate);
        }

        if (!string.IsNullOrWhiteSpace(endDateStr) && DateTime.TryParse(endDateStr, out DateTime endDate))
        {
            sb.AppendLine(" AND Amplifin_Instalments.ActionDate <= @EndDate");
            parameters.Add("EndDate", endDate.Date.AddDays(1).AddTicks(-1));
        }

        if (!string.IsNullOrWhiteSpace(crCtrlr))
        {
            sb.AppendLine(" AND RTRIM(LTRIM(data.CrCtrlr)) = @CrCtrlr");
            parameters.Add("CrCtrlr", crCtrlr.Trim());
        }

        sb.AppendLine(@"
            GROUP BY 
                Amplifin_Mandates.RecordID, Amplifin_Mandates.ClientNo, Amplifin_Mandates.LoanRefNo, 
                Amplifin_Mandates.InstalmentAmount, Amplifin_Mandates.TotalAmount, Amplifin_Mandates.FirstDate, 
                Amplifin_Mandates.Status, Amplifin_Instalments.Status, Amplifin_Instalments.InstalmentNumber, 
                Amplifin_Instalments.ActionDate, data.Name, data.[Full First Name], data.Surname, 
                data.ID_No, data.Cell, data.Tel_Home, data.Tel_Work, data.Acc, data.CrCtrlr, Amplifin_Instalments.LastUpdated
            ORDER BY Amplifin_Instalments.ActionDate DESC
        ");

        var list = (await conn.QueryAsync(sb.ToString(), parameters)).ToList();

        DataTable dt = new DataTable("IncompleteInstallments");
        if (list.Count > 0)
        {
            var firstRow = (IDictionary<string, object>)list[0];
            foreach (var key in firstRow.Keys)
            {
                dt.Columns.Add(key, typeof(string));
            }

            foreach (var row in list)
            {
                var dict = (IDictionary<string, object>)row;
                var dataRow = dt.NewRow();
                foreach (var kvp in dict)
                {
                    dataRow[kvp.Key] = kvp.Value?.ToString() ?? "";
                }
                dt.Rows.Add(dataRow);
            }
        }
        else
        {
            dt.Columns.Add("Message");
            dt.Rows.Add("No incomplete installments found for specified parameters.");
        }

        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Incomplete Installments");
        worksheet.Cell(1, 1).InsertTable(dt);
        worksheet.Columns().AdjustToContents();

        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        return ms.ToArray();
    }

    public async Task<byte[]> GenerateTrackingManifestsReportAsync(string? startDateStr, string? endDateStr, string? crCtrlr)
    {
        clsDatabase db = new clsDatabase();
        using var conn = new SqlConnection(db.ConnectionString());
        var sb = new System.Text.StringBuilder(@"
            SELECT 
                Amplifin_Mandates.LoanRefNo AS [Loan Ref],
                data.Acc AS [Account No],
                data.[Full First Name] AS [First Name],
                data.Surname AS [Surname],
                data.ID_No AS [ID Number],
                data.Cell AS [Cell],
                data.Tel_Home AS [Tel Home],
                data.Tel_Work AS [Tel Work],
                Amplifin_Instalments.InstalmentNumber AS [Inst #],
                Amplifin_Instalments.ActionDate AS [Action Date],
                Amplifin_Mandates.InstalmentAmount AS [Amount],
                Amplifin_Instalments.Status AS [Installment Status],
                Amplifin_Mandates.Status AS [Mandate Status],
                data.CrCtrlr AS [Cr Ctrlr],
                Amplifin_Instalments.LastUpdated AS [Last Updated]
            FROM Amplifin_Mandates
            INNER JOIN Amplifin_Instalments ON Amplifin_Mandates.RecordID = Amplifin_Instalments.RecordID
            LEFT OUTER JOIN data ON Amplifin_Mandates.LoanRefNo = data.Auth_No
            WHERE Amplifin_Mandates.Status NOT IN ('CANCELLED', 'STOPPED', 'INVALID')
              AND Amplifin_Instalments.Status = 'TRACKING'
        ");

        var parameters = new DynamicParameters();

        if (!string.IsNullOrWhiteSpace(startDateStr) && DateTime.TryParse(startDateStr, out DateTime startDate))
        {
            sb.AppendLine(" AND Amplifin_Instalments.ActionDate >= @StartDate");
            parameters.Add("StartDate", startDate);
        }

        if (!string.IsNullOrWhiteSpace(endDateStr) && DateTime.TryParse(endDateStr, out DateTime endDate))
        {
            sb.AppendLine(" AND Amplifin_Instalments.ActionDate <= @EndDate");
            parameters.Add("EndDate", endDate.Date.AddDays(1).AddTicks(-1));
        }

        if (!string.IsNullOrWhiteSpace(crCtrlr))
        {
            sb.AppendLine(" AND RTRIM(LTRIM(data.CrCtrlr)) = @CrCtrlr");
            parameters.Add("CrCtrlr", crCtrlr.Trim());
        }

        sb.AppendLine(@"
            GROUP BY 
                Amplifin_Mandates.RecordID, Amplifin_Mandates.ClientNo, Amplifin_Mandates.LoanRefNo, 
                Amplifin_Mandates.InstalmentAmount, Amplifin_Mandates.TotalAmount, Amplifin_Mandates.FirstDate, 
                Amplifin_Mandates.Status, Amplifin_Instalments.Status, Amplifin_Instalments.InstalmentNumber, 
                Amplifin_Instalments.ActionDate, data.Name, data.[Full First Name], data.Surname, 
                data.ID_No, data.Cell, data.Tel_Home, data.Tel_Work, data.Acc, data.CrCtrlr, Amplifin_Instalments.LastUpdated
            ORDER BY Amplifin_Instalments.ActionDate DESC
        ");

        var list = (await conn.QueryAsync(sb.ToString(), parameters)).ToList();

        DataTable dt = new DataTable("TrackingManifests");
        if (list.Count > 0)
        {
            var firstRow = (IDictionary<string, object>)list[0];
            foreach (var key in firstRow.Keys)
            {
                dt.Columns.Add(key, typeof(string));
            }

            foreach (var row in list)
            {
                var dict = (IDictionary<string, object>)row;
                var dataRow = dt.NewRow();
                foreach (var kvp in dict)
                {
                    dataRow[kvp.Key] = kvp.Value?.ToString() ?? "";
                }
                dt.Rows.Add(dataRow);
            }
        }
        else
        {
            dt.Columns.Add("Message");
            dt.Rows.Add("No tracking manifests found for specified parameters.");
        }

        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Tracking Manifests");
        worksheet.Cell(1, 1).InsertTable(dt);
        worksheet.Columns().AdjustToContents();

        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        return ms.ToArray();
    }
}




