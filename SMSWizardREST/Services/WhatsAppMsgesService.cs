using DataBase;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SMSWizardREST.Data;
using SMSWizardREST.DataBase;
using TableDependency.SqlClient;
using TableDependency.SqlClient.Base.EventArgs;

namespace SMSWizardREST.Services
{
    public class WhatsAppMsgesService : IDisposable
    {
        private readonly SqlTableDependency<WhatsAppMsges> _dependency;
        private string _connectionstring;
        public WhatsAppMsgesService()
        {

            _connectionstring = "Data Source=41.76.214.177;Initial Catalog=SMSWizard;;Persist Security Info=True;User ID=SMSWizardREST;Password=cmtmCC#0321;Connection Timeout=15;Connection Lifetime=0;Min Pool Size=0;Max Pool Size=100;Pooling=true;Encrypt=false";

            //CleanupOrphanedTriggers();
            //clsDatabase _db = new clsDatabase();
            _dependency = new SqlTableDependency<WhatsAppMsges>(_connectionstring, "WhatsAppMsges");
            _dependency.OnChanged += Changed;
            _dependency.Start();
        }

        private void CleanupOrphanedTriggers()
        {
            clsDatabase _db = new clsDatabase();
            string cleanupSql = @"
        DECLARE @triggerName NVARCHAR(500);
        DECLARE @sql NVARCHAR(MAX);

        DECLARE trigger_cursor CURSOR FOR 
        SELECT t.name 
        FROM sys.triggers t
        INNER JOIN sys.sql_modules m ON t.object_id = m.object_id
        WHERE t.parent_id = OBJECT_ID('dbo.WhatsAppMsges_Meta')
          AND (m.definition LIKE '%SqlTableDependency%' OR t.name LIKE 'tr_%');

        OPEN trigger_cursor;
        FETCH NEXT FROM trigger_cursor INTO @triggerName;

        WHILE @@FETCH_STATUS = 0
        BEGIN
            SET @sql = 'DROP TRIGGER [dbo].[' + @triggerName + ']';
            EXEC sp_executesql @sql;
            FETCH NEXT FROM trigger_cursor INTO @triggerName;
        END

        CLOSE trigger_cursor;
        DEALLOCATE trigger_cursor;";

            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                try
                {
                    connection.Open();
                    using (SqlCommand cmd = new SqlCommand(cleanupSql, connection))
                    {
                        cmd.ExecuteNonQuery();
                    }
                }
                catch (Exception ex)
                {
                    // Log the error but don't stop the webhook from trying to process
                    _db.WriteToEventLog("Trigger Cleanup Error: " + ex.Message);
                }
            }
        }

        private void Changed(object sender, RecordChangedEventArgs<WhatsAppMsges> e)
        {
            int value = 0;
        }

        public async Task<List<WhatsAppMsges>> GetAllWhatAppMsges()
        {
            using (var dbContext = new AppDbContext())
            {
                return await dbContext.WhatsAppMsges.AsNoTracking().ToListAsync();
            }
        }

        public void Dispose()
        {
            try
            {
                _dependency?.Stop();
            }
            catch { }
        }
    }
}
