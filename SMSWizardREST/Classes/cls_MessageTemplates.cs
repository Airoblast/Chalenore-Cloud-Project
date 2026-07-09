using DataBase;
using Newtonsoft.Json;
using SMSWizardREST.MetaWhatsapp.Models;
using static SMSWizardREST.Model.Messages;
using System.Data;
using System.Data.SqlClient;

namespace SMSWizardREST.Classes
{
    public class cls_MessageTemplates
    {
        public async Task Start(string payload)
        {
           await GetTemplates();
        }

        private async Task GetTemplates()
        {
            string accessToken = "EAAKC1DdADhcBO6W3QlGOgsmn7tMY4wzx1Dv2scQLqzOESZAmL6zbZAWeGq2AdGoBWwZBtINBGgG7q1xTGZB13pCgXDyAU8c7rZAbPVwo95sU11L0BlVOkZCCZCD3j01dPi42eUZBTNyZAZBBpVhq1XYIqFOqmBhAFPRyZAEZCRsJVBmWpoZCmVJKPMuabyiYJOHQGfFkqwZC7FZAAZDZD";
            string businessId = "977193474489518";
            mod_MessageTemplates templates;
            using (HttpClient client = new HttpClient())
            {
                client.DefaultRequestHeaders.Add("Authorization", $"Bearer {accessToken}");

                HttpResponseMessage response = await client.GetAsync($"https://graph.facebook.com/v22.0/{businessId}/message_templates?limit=100");
                string jsonResponse = await response.Content.ReadAsStringAsync();

                templates = JsonConvert.DeserializeObject<mod_MessageTemplates>(jsonResponse);
                Console.WriteLine("Message Templates: " + jsonResponse);

            }

            foreach (Datum template in templates.data) 
            { 
                await AddTemplate(template);
            }
        }

        private async Task AddTemplate(Datum _MsgDetails)
        {
            string HeaderFormat = "";
            string HeaderText = "";
            string Body = "";
            string footer = "";

            try
            {
                HeaderFormat = _MsgDetails.components[0].format;
                if (_MsgDetails.components[0].text != null)
                {
                    if (_MsgDetails.components[0].type == "BODY")
                    {
                        Body = _MsgDetails.components[0].text;
                    }
                    else
                    {

                        HeaderText = _MsgDetails.components[0].text;
                    }
                       
                }

            }
            catch
            {

            }
            try
            {
                if (_MsgDetails.components[1].type == "BODY")
                {
                    Body = _MsgDetails.components[1].text;
                }
                    
                footer = _MsgDetails.components[2].text;
            }
            catch
            {

            }


            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
@"INSERT INTO MetaTemplates
                         (Name, HeaderFormat, Header, Body, Footer, Category, Status, MetaMessageID, LanguageCode)
VALUES        (@Name, @HeaderFormat,@Header,@Body,@Footer,@Category,@Status, @MetaMessageID, @LanguageCode)";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@Name", SqlDbType.NVarChar).Value = _MsgDetails.name;
                if (HeaderFormat == null)
                {
                    cmd.Parameters.Add("@HeaderFormat", SqlDbType.NVarChar).Value = "TEXT";
                }
                else
                {
                    cmd.Parameters.Add("@HeaderFormat", SqlDbType.NVarChar).Value = HeaderFormat;
                }
                cmd.Parameters.Add("@Header", SqlDbType.NVarChar).Value = HeaderText;
                cmd.Parameters.Add("@Body", SqlDbType.NVarChar).Value = Body;
                if(footer == null)
                {
                    cmd.Parameters.Add("@Footer", SqlDbType.NVarChar).Value = DBNull.Value;
                }
                else
                {
                    cmd.Parameters.Add("@Footer", SqlDbType.NVarChar).Value = footer;
                }
                cmd.Parameters.Add("@Category", SqlDbType.NVarChar).Value = _MsgDetails.category;
                cmd.Parameters.Add("@Status", SqlDbType.NVarChar).Value = _MsgDetails.status;
                cmd.Parameters.Add("@MetaMessageID", SqlDbType.NVarChar).Value = _MsgDetails.id;
                cmd.Parameters.Add("@LanguageCode", SqlDbType.NVarChar).Value = _MsgDetails.language;


                try
                {
                    await cmd.ExecuteNonQueryAsync();
                   
                }
                catch (Exception ex)
                {
                  await  UpdateTemplate(_MsgDetails);
                   // _db.WriteToEventLog(ex.Message);
                   
                }

            }

        }

        private async Task UpdateTemplate(Datum _MsgDetails)
        {
            string HeaderFormat = "";
            string HeaderText = "";
            string Body = "";
            string footer = "";

            try
            {
                HeaderFormat = _MsgDetails.components[0].format;
                if (_MsgDetails.components[0].text != null)
                {
                    if (_MsgDetails.components[0].type == "BODY")
                    {
                        Body = _MsgDetails.components[0].text;
                    }
                    else
                    {

                        HeaderText = _MsgDetails.components[0].text;
                    }

                }

            }
            catch
            {

            }
            try
            {
                if (_MsgDetails.components[1].type == "BODY")
                {
                    Body = _MsgDetails.components[1].text;
                }

                footer = _MsgDetails.components[2].text;
            }
            catch
            {

            }


            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
@"UPDATE       MetaTemplates
SET                Name = @Name, HeaderFormat = @HeaderFormat, Header = @Header, Body = @Body, Footer = @Footer, Category = @Category, Status = @Status, LanguageCode = @LanguageCode
WHERE        (MetaMessageID = @MetaMessageID)";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@Name", SqlDbType.NVarChar).Value = _MsgDetails.name;
                if (HeaderFormat == null)
                {
                    cmd.Parameters.Add("@HeaderFormat", SqlDbType.NVarChar).Value = "TEXT";
                }
                else
                {
                    cmd.Parameters.Add("@HeaderFormat", SqlDbType.NVarChar).Value = HeaderFormat;
                }
                cmd.Parameters.Add("@Header", SqlDbType.NVarChar).Value = HeaderText;
                cmd.Parameters.Add("@Body", SqlDbType.NVarChar).Value = Body;
                if (footer == null)
                {
                    cmd.Parameters.Add("@Footer", SqlDbType.NVarChar).Value = DBNull.Value;
                }
                else
                {
                    cmd.Parameters.Add("@Footer", SqlDbType.NVarChar).Value = footer;
                }
                cmd.Parameters.Add("@Category", SqlDbType.NVarChar).Value = _MsgDetails.category;
                cmd.Parameters.Add("@Status", SqlDbType.NVarChar).Value = _MsgDetails.status;
                cmd.Parameters.Add("@MetaMessageID", SqlDbType.NVarChar).Value = _MsgDetails.id;

                cmd.Parameters.Add("@LanguageCode", SqlDbType.NVarChar).Value = _MsgDetails.language;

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
    }
}
