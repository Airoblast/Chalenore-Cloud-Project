using DataBase;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using static SMSWizardREST.Model.Messages;
using System.Data;
using System.Data.SqlClient;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;
using SMSWizardREST.Model;
using Microsoft.AspNetCore.Http.HttpResults;
using static SMSWizardREST.Model.mod_Templates;
using Microsoft.AspNetCore.Authorization;
using SMSWizardREST.Classes;

namespace SMSWizardREST.Controllers
{
    //[Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class BatchController : ControllerBase
    {
        [Route("/GetBatches")]
        [HttpGet]
        public IActionResult GetBatches()
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"WITH CombinedBatches AS (
    -- Get counts from BatchItems
    -- We sum the 'status' logic directly here to avoid account-level grouping
    SELECT 
        bh.BatchNo, 
        bh.Date, 
        bh.Template, 
        COUNT(bi.[Account No]) AS NumberOfMessages,
        SUM(CASE WHEN bi.Status IS NULL THEN 0 ELSE 1 END) AS SentMessages
    FROM BatchHeader bh
    INNER JOIN BatchItems bi ON bh.BatchNo = bi.BatchNo
    GROUP BY bh.BatchNo, bh.Date, bh.Template

    UNION ALL

    -- Get counts from BatchStatementItems
    SELECT 
        bh.BatchNo, 
        bh.Date, 
        bh.Template, 
        COUNT(bsi.[AccountNo]) AS NumberOfMessages,
        SUM(CASE WHEN bsi.Status IS NULL THEN 0 ELSE 1 END) AS SentMessages
    FROM BatchHeader bh
    INNER JOIN BatchStatementItems bsi ON bh.BatchNo = bsi.BatchNo
    GROUP BY bh.BatchNo, bh.Date, bh.Template
)
SELECT 
    BatchNo, 
    Date, 
    Template, 
    SUM(NumberOfMessages) AS TotalMessages, 
    SUM(SentMessages) AS TotalSent
FROM CombinedBatches
GROUP BY BatchNo, Date, Template
ORDER BY BatchNo;
";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(dt);

            }



            List<Batch> Batches = new List<Batch>();
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                Batch users = new Batch();
                users.BatchNo = dt.Rows[i]["BatchNo"].ToString();
                users.Date = Convert.ToDateTime( dt.Rows[i]["Date"].ToString());
                users.Template = dt.Rows[i]["Template"].ToString();
                users.NumberOfMessages = Convert.ToInt16( dt.Rows[i]["TotalMessages"].ToString());
                users.SendMessages = Convert.ToInt16(dt.Rows[i]["TotalSent"].ToString());

                Batches.Add(users);


            }
            return Ok(Batches);

        }

        [Route("/GetBatch")]
        [HttpGet]
        public IActionResult GetBatch(string BatchNO)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";
            cls_ChalenoreFinance cls_ChalenoreFinance = new cls_ChalenoreFinance();
            if (cls_ChalenoreFinance.CheckBatchStatement(BatchNO))
            {
                ssql =
               @"SELECT    distinct    BatchItems.BatchNo, BatchHeader.Date AS BatchDate, BatchItems.AccountNo AS [Account No], Initials + ' ' + Surname AS Name, '0' AS Overdue, BatchItems.StartDate AS [First Payment Date], BatchItems.EndDate AS [Last Payment Date], 
                         '' AS [Item Desc], BatchItems.Instlm AS [Monthly Install], BatchItems.CurrentTotal AS [Current Balance], BatchItems.OutstBal AS Total_Due, '' AS [SA ID No], BatchItems.Cellphone, '' AS [Home Tel], '' AS [Work Tel], 
                         '' AS WhatsApp_No, BatchItems.Email, '' AS [Letter Date], BatchItems.Status
FROM            BatchStatementItems AS BatchItems INNER JOIN
                         BatchHeader ON BatchItems.BatchNo = BatchHeader.BatchNo
WHERE        (BatchItems.BatchNo = @BatchNO)
";

            }
            else
            {
                ssql =
               @"SELECT        BatchItems.BatchNo, BatchHeader.Date AS BatchDate, BatchItems.[Account No], BatchItems.Name, BatchItems.Overdue, BatchItems.[First Payment Date], BatchItems.[Last Payment Date], BatchItems.[Item Desc], 
                         BatchItems.[Monthly Install], BatchItems.[Current Balance], BatchItems.Total_Due, BatchItems.[SA ID No], BatchItems.Cellphone, BatchItems.[Home Tel], BatchItems.[Work Tel], BatchItems.WhatsApp_No, BatchItems.Email, 
                         BatchItems.[Letter Date], BatchItems.Status
FROM            BatchItems INNER JOIN
                         BatchHeader ON BatchItems.BatchNo = BatchHeader.BatchNo
WHERE        (BatchItems.BatchNo = @BatchNO)
";

            }

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@BatchNO", SqlDbType.NVarChar).Value = BatchNO;
                da.SelectCommand = cmd;
                da.Fill(dt);

            }



            List<BatchItemDto> Batches = new List<BatchItemDto>();
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                BatchItemDto users = new BatchItemDto();
                users.BatchNo = dt.Rows[i]["BatchNo"].ToString();
                users.BatchDate = Convert.ToDateTime(dt.Rows[i]["BatchDate"].ToString());
                users.AccountNo = dt.Rows[i]["Account No"].ToString();
                users.Name = dt.Rows[i]["Name"].ToString();
                users.Overdue = Convert.ToDecimal(dt.Rows[i]["Overdue"].ToString());
                users.FirstPaymentDate = Convert.ToDateTime(dt.Rows[i]["First Payment Date"].ToString());
               // users.LastPaymentDate = Convert.ToDateTime(dt.Rows[i]["Last Payment Date"].ToString());
                users.ItemDesc = dt.Rows[i]["Item Desc"].ToString();
                users.MonthlyInstall = Convert.ToDecimal(dt.Rows[i]["Monthly Install"].ToString());
                users.CurrentBalance = Convert.ToDecimal(dt.Rows[i]["Current Balance"].ToString());
                users.TotalDue = Convert.ToDecimal(dt.Rows[i]["Total_Due"].ToString());
                users.SAIDNo = dt.Rows[i]["SA ID No"].ToString();
                users.Cellphone = dt.Rows[i]["Cellphone"].ToString();
                users.HomeTel = dt.Rows[i]["Home Tel"].ToString();
                users.WorkTel = dt.Rows[i]["Work Tel"].ToString();
                users.WhatsAppNo = dt.Rows[i]["WhatsApp_No"].ToString();
                users.Email = dt.Rows[i]["Email"].ToString();
                users.LetterDate = dt.Rows[i]["Letter Date"].ToString();
                users.Status = dt.Rows[i]["Status"].ToString();

                Batches.Add(users);


            }
            return Ok(Batches);

        }

        [Route("/GetBatchStats")]
        [HttpGet]
        public IActionResult GetBatchStats(string BatchNO)
        {
            cls_ChalenoreFinance cls_ChalenoreFinance = new cls_ChalenoreFinance();
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";
            if (cls_ChalenoreFinance.CheckBatchStatement(BatchNO))
            {
                ssql =
               @"SELECT        BatchNo, AccountNo, Status
into #r1
FROM            BatchStatementItems
GROUP BY BatchNo, AccountNo, Status

SELECT        BatchNo, COUNT(AccountNo) AS Qty, case when Status is null then 'Still to send' 
when Status LIKE '%error%' then 'Errors' else Status End as Status
FROM         #r1 as   BatchItems
GROUP BY BatchNo, Status
HAVING        (BatchNo = @BatchNO)

drop table #r1
";
            }
            else
            {
                ssql =
               @"SELECT        BatchNo, COUNT(Name) AS Qty, case when Status is null then 'Still to send' 
when Status LIKE '%error%' then 'Errors' else Status End as Status
FROM            BatchItems
GROUP BY BatchNo, Status
HAVING        (BatchNo = @BatchNO)
";
            }


                SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@BatchNO", SqlDbType.NVarChar).Value = BatchNO;
                da.SelectCommand = cmd;
                da.Fill(dt);

            }

            List<BatchItemStatDto> Batches = new List<BatchItemStatDto>();
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                BatchItemStatDto users = new BatchItemStatDto();
                users.BatchNo = dt.Rows[i]["BatchNo"].ToString();
                users.Qty = Convert.ToDecimal(dt.Rows[i]["Qty"].ToString());
                users.Status = dt.Rows[i]["Status"].ToString();

                Batches.Add(users);


            }
            return Ok(Batches);

        }

        [Route("/PostBatchItems")]
        [HttpPost]
        public IActionResult PostBatchItems(BatchItems item)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand command = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
            @"
        INSERT INTO BatchItems (
            BatchNo, [Account No], Name, [Postal Address 1], [Postal Address 2], [Postal Address 3], [Postal Address 4], [Postal Code], Overdue, [First Payment Date], [Creditor Name], [Item Desc], [Acc Type], Branch, 
                         [Bank Account No.], DOM, [Monthly Install], [Current Balance], Total_Due, [Credit Controller], First_Names, Surname, [SA ID No], [Empl. No], Cellphone, [Home Tel], [Work Tel], WhatsApp_No, 
                         Email, Status, [Letter Date]
        )
        VALUES (
            @BatchNo, @Account_No, @Name, @Postal_Address_1, @Postal_Address_2, @Postal_Address_3, @Postal_Address_4, @Postal_Code, @Overdue, @First_Payment,
             @Creditor_Name, @Item_Desc, @Acc_Type, @Branch, @Bank_Account_No, @DOM, @Monthly_Install, @Current_Balance, @Total_Due,
            @Credit_Controller, @First_Names, @Surname, @SA_ID_No, @Empl_No, @Cellphone, @Home_Tel, @Work_Tel, @WhatsApp_No,
            @Email, @Status, @Letter_Date
        );";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                command.Connection = connection;
                command.CommandText = ssql;
         


                command.Parameters.Add("@BatchNo", SqlDbType.NVarChar).Value = item.BatchNo;

                command.Parameters.AddWithValue("@Account_No", item.Account_No);
                command.Parameters.AddWithValue("@Name", (object)item.Name ?? DBNull.Value);
                command.Parameters.AddWithValue("@Postal_Address_1", (object)item.Postal_Address_1 ?? DBNull.Value);
                command.Parameters.AddWithValue("@Postal_Address_2", (object)item.Postal_Address_2 ?? DBNull.Value);
                command.Parameters.AddWithValue("@Postal_Address_3", (object)item.Postal_Address_3 ?? DBNull.Value);
                command.Parameters.AddWithValue("@Postal_Address_4", (object)item.Postal_Address_4 ?? DBNull.Value);
                command.Parameters.AddWithValue("@Postal_Code", item.Postal_Code);
                command.Parameters.AddWithValue("@Overdue", item.Overdue);
                command.Parameters.AddWithValue("@First_Payment", item.First_Payment);
                command.Parameters.AddWithValue("@Creditor_Name", (object)item.Creditor_Name ?? DBNull.Value);
                command.Parameters.AddWithValue("@Item_Desc", (object)item.Item_Desc ?? DBNull.Value);
                command.Parameters.AddWithValue("@Acc_Type", item.Acc_Type);
                command.Parameters.AddWithValue("@Branch", item.Branch);
                command.Parameters.AddWithValue("@Bank_Account_No", item.Bank_Account_No);
                command.Parameters.AddWithValue("@DOM", item.DOM);
                command.Parameters.AddWithValue("@Monthly_Install", item.Monthly_Install);
                command.Parameters.AddWithValue("@Current_Balance", item.Current_Balance);
                command.Parameters.AddWithValue("@Total_Due", item.Total_Due);
                command.Parameters.AddWithValue("@Credit_Controller", (object)item.Credit_Controller ?? DBNull.Value);
                command.Parameters.AddWithValue("@First_Names", (object)item.First_Names ?? DBNull.Value);
                command.Parameters.AddWithValue("@Surname", (object)item.Surname ?? DBNull.Value);
                command.Parameters.AddWithValue("@SA_ID_No", item.SA_ID_No);
                command.Parameters.AddWithValue("@Empl_No", item.Empl_No);
                command.Parameters.AddWithValue("@Cellphone", item.Cellphone);
                command.Parameters.AddWithValue("@Home_Tel", item.Home_Tel);
                command.Parameters.AddWithValue("@Work_Tel", item.Work_Tel);
                command.Parameters.AddWithValue("@WhatsApp_No", (object)item.WhatsApp_No ?? DBNull.Value);
                command.Parameters.AddWithValue("@Email", (object)item.Email ?? DBNull.Value);
                command.Parameters.AddWithValue("@Status", (object)item.Status ?? DBNull.Value);
                command.Parameters.AddWithValue("@Letter_Date", (object)item.LetterDate ?? DBNull.Value);


                try
                {
                    command.ExecuteNonQuery();
                   
                    return Ok();
                }
                catch (Exception ex)
                {
                   
                    return BadRequest(ex.Message);
                }

            }

        }

        [Route("/PostBatch")]
        [HttpPost]
        public IActionResult PostBatch(BatchHeader Batch)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand command = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
            @"
        INSERT INTO BatchHeader
                         (BatchNo, Date, Template, TemplateMeta, TemplateSMS)
VALUES        (@BatchNo, GETDATE(),@Template,@MetaTemp,@SMSTemp);";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                command.Connection = connection;
                command.CommandText = ssql;

                string BatchNo = _db.Get_NextNo("BatchNo", "B", 6);

                command.Parameters.Add("@BatchNo", SqlDbType.NVarChar).Value = BatchNo;

                command.Parameters.AddWithValue("@Template", Batch.Template);
                command.Parameters.AddWithValue("@MetaTemp", (object)Batch.TemplateMeta ?? DBNull.Value);
                command.Parameters.AddWithValue("@SMSTemp", (object)Batch.TemplateSMS ?? DBNull.Value);
                


                try
                {
                    command.ExecuteNonQuery();
                    
                    return Ok(BatchNo);
                }
                catch (Exception ex)
                {
                    
                    return BadRequest(ex.Message);
                }

            }

        }

        [Route("/DelBatch")]
        [HttpDelete]
        public IActionResult DelBatch(string BatchNo)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand command = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
            @"DELETE FROM BatchHeader
WHERE        (BatchNo = @BatchNo);

DELETE FROM BatchItems
WHERE        (BatchNo = @BatchNo); ";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                command.Connection = connection;
                command.CommandText = ssql;

              
                command.Parameters.Add("@BatchNo", SqlDbType.NVarChar).Value = BatchNo;

              


                try
                {
                    command.ExecuteNonQuery();

                    return Ok();
                }
                catch (Exception ex)
                {

                    return BadRequest(ex.Message);
                }

            }

        }
    }
}
