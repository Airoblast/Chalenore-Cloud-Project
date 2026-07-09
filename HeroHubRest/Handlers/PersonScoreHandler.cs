using HeroHubRest.Classes;
using HeroHubRest.Interfaces;
using HeroHubRest.Interfaces.Rules;
using HeroHubRest.Services;
using Microsoft.AspNetCore.Cors.Infrastructure;
using System.Data.SqlClient;
using HeroHubRest.Classes;
using SharedModels.DTO;
using SharedModels.DTO.Experian;
using System;

namespace HeroHubRest.Handlers
{
    public class PersonScoreHandler
    {
        private readonly clsDatabase _db;
        private readonly IApplicationsInterface _applicationsService;

  
        public PersonScoreHandler(IApplicationsInterface applicationsService, clsDatabase db)
        {
            // Initialize the database access helper
            _db = db;
            _applicationsService = applicationsService;
        }
       
        /// <summary>
        /// Inserts the complete PersonScoreResponse into the database using a transaction.
        /// </summary>
        /// <param name="report">The deserialized PersonScoreResponse object.</param>
        /// <param name="applicationID">The ID from your system to link this report to.</param>
        public void Insert(PersonScoreResponse report, string applicationID)
        {
            if (report == null)
            {
                throw new ArgumentNullException(nameof(report));
            }

            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                // Use a transaction to ensure all inserts succeed or fail together
                using (SqlTransaction transaction = connection.BeginTransaction())
                {
                    try
                    {
                        // 1. Insert the Parent Record (PersonScoreReport)
                        int personScoreReportID = InsertParentReport(connection, transaction, report, applicationID);

                        // 2. Loop and Insert Child Records (PersonScoreResult)
                        foreach (var result in report.Results)
                        {
                            int personScoreResultID = InsertResult(connection, transaction, personScoreReportID, result, applicationID);

                            // 3. Loop and Insert Grandchild Records (PersonScoreReason)
                            foreach (var reason in result.Reasons)
                            {
                                InsertReason(connection, transaction, personScoreResultID, reason);
                            }
                        }

                        // All good! Commit the transaction.
                        transaction.Commit();
                    }
                    catch (Exception ex)
                    {
                        // Something went wrong. Roll back all changes.
                        transaction.Rollback();
                        Console.WriteLine($"Database insertion failed for ID {applicationID}: {ex.Message}");
                        throw; // Re-throw the exception
                    }
                }
            }
        }



        private int InsertParentReport(SqlConnection con, SqlTransaction tran, PersonScoreResponse report, string appID)
        {
            // We use "SELECT SCOPE_IDENTITY()" to get the new ID created by the database
            string sql = @"
            INSERT INTO PersonScoreReport (ApplicationID, IdNumber, ReportDate) 
            VALUES (@ApplicationID, @IdNumber, @ReportDate);
            SELECT SCOPE_IDENTITY();";

            using (SqlCommand command = new SqlCommand(sql, con, tran))
            {
                // Mimic your existing handler's null-handling style
                command.Parameters.AddWithValue("@ApplicationID", (object)appID ?? DBNull.Value);
                command.Parameters.AddWithValue("@IdNumber", (object)report.IdNumber ?? DBNull.Value);
                command.Parameters.AddWithValue("@ReportDate", DateTime.Now);

                // ExecuteScalar returns the first column of the first row (our new ID)
                return Convert.ToInt32(command.ExecuteScalar());
            }
        }

        private int InsertResult(SqlConnection con, SqlTransaction tran, int reportID, ScoreResult result, string appID)
        {
            string sql = @"
            INSERT INTO PersonScoreResult (PersonScoreReportID, ResultType, Score) 
            VALUES (@ReportID, @ResultType, @Score);
            SELECT SCOPE_IDENTITY();";

            using (SqlCommand command = new SqlCommand(sql, con, tran))
            {
                command.Parameters.AddWithValue("@ReportID", reportID);
                command.Parameters.AddWithValue("@ResultType", (object)result.ResultType ?? DBNull.Value);

                // Parse the score string to an int, just like in your handler
                command.Parameters.AddWithValue("@Score",
                    int.TryParse(result.Score, out int scoreVal) ? (object)scoreVal : DBNull.Value);

                
                if(result.ResultType == "SRC")
                {
                    _applicationsService.CreateProgressLogEntryAsync(new ApplicationProgressLogDto
                    {
                        ApplicationID = Convert.ToDecimal(appID),
                        StepName = "Credit Score",
                        Status = "InProgress",
                        Notes = result.Score
                    });
                }
                return Convert.ToInt32(command.ExecuteScalar());
            }
        }

        private void InsertReason(SqlConnection con, SqlTransaction tran, int resultID, ScoreReason reason)
        {
            string sql = @"
            INSERT INTO PersonScoreReason (PersonScoreResultID, ReasonCode, ReasonDescription) 
            VALUES (@ResultID, @ReasonCode, @ReasonDescription);";

            using (SqlCommand command = new SqlCommand(sql, con, tran))
            {
                command.Parameters.AddWithValue("@ResultID", resultID);
                command.Parameters.AddWithValue("@ReasonCode", (object)reason.ReasonCode ?? DBNull.Value);
                command.Parameters.AddWithValue("@ReasonDescription", (object)reason.ReasonDescription ?? DBNull.Value);

                command.ExecuteNonQuery(); // No ID to return here
            }
        }
    }
}
