using System;
using System.Data.SqlClient;
using Dapper;

class Program
{
    static void Main()
    {
        string connStr = "Data Source=41.76.214.177;Initial Catalog=SMSWizard;;Persist Security Info=True;User ID=SMSWizardREST;Password=cmtmCC#0321;Connection Timeout=15;Connection Lifetime=0;Min Pool Size=0;Max Pool Size=100;Pooling=true;Encrypt=false";
        try
        {
            using var conn = new SqlConnection(connStr);
            conn.Open();

            var query = @"SELECT TOP 1 * FROM dbo.ApplicationData";
            var result = conn.QuerySingle(query);
            
            var dict = (System.Collections.Generic.IDictionary<string, object>)result;
            foreach (var kvp in dict)
            {
                if (kvp.Value is DateTime)
                {
                    Console.WriteLine($"{kvp.Key} (DateTime)");
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
        }
    }
}
