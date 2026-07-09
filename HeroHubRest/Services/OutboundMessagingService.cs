using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Threading.Tasks;
using Dapper;
using HeroHubRest.Classes;
using HeroHubRest.Interfaces;
using SharedModels.DTO;
using HeroHubRest.Models.Notifications;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;
using RestSharp;

namespace HeroHubRest.Services
{
    public class OutboundMessagingService : IOutboundMessagingService
    {
        private readonly IConfiguration _configuration;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly clsDatabase _db;

        public OutboundMessagingService(IConfiguration configuration, IHttpContextAccessor httpContextAccessor)
        {
            _configuration = configuration;
            _httpContextAccessor = httpContextAccessor;
            _db = new clsDatabase(configuration, httpContextAccessor);
        }

        public async Task<SharedModels.DTO.ServiceResponse<string>> SendNotificationAsync(SendNotificationRequest request)
        {
            try
            {
                using var conn = new SqlConnection(_db.ConnectionString());

                // 1. Fetch the mailing list template
                string tempSql = @"SELECT Name, Subject, EmailMsg, WhatsAppMsg, WordDocName AS WordDoc, FromAddress, PDFName, MetaTemplate, MetaParameters, SMSTemplate, SMSParameters, Signature, FromUserName, FromPassword
                                   FROM MailingListTemplates WHERE Name = @Name";
                                   
                var template = await conn.QueryFirstOrDefaultAsync<MailingListTemplateDto>(tempSql, new { Name = request.TemplateName });
                if (template == null)
                {
                    return new SharedModels.DTO.ServiceResponse<string> { Success = false, Message = $"Template '{request.TemplateName}' not found." };
                }

                // 1. Generate ShortLink if requested
                string shortGuid = string.Empty;
                if (request.GenerateShortLink && !string.IsNullOrEmpty(request.DestinationUrl))
                {
                    shortGuid = Guid.NewGuid().ToString("N").Substring(0, 6);
                    var crShortLink = new
                    {
                        ShortCode = shortGuid,
                        DestinationUrl = request.DestinationUrl
                    };
                    await SendWizardRest("CreateShortLink", crShortLink);

                    if (request.TextPlaceholders == null)
                    {
                        request.TextPlaceholders = new Dictionary<string, string>();
                    }

                    request.TextPlaceholders["{{1}}"] = shortGuid;
                }

                // Get formatted contact number
                string contactNo = request.ContactNumber ?? string.Empty;
                if (!string.IsNullOrEmpty(contactNo))
                {
                    contactNo = contactNo.Replace(" ", "").Replace("-", "");
                    if (contactNo.StartsWith("0")) contactNo = "27" + contactNo.Substring(1);
                }

                // 2. Handle WhatsApp
                if (!string.IsNullOrEmpty(template.MetaTemplate) && !string.IsNullOrEmpty(contactNo))
                {
                    List<TemplateParameterDto> msgPar = new();
                    if (request.MetaParameters != null)
                    {
                        for (int i = 0; i < request.MetaParameters.Count; i++)
                        {
                            msgPar.Add(new TemplateParameterDto
                            {
                                Id = (i + 1).ToString(),
                                Description = request.MetaParameters[i]
                            });
                        }
                    }

                    string rawWaMsg = template.WhatsAppMsg ?? string.Empty;
                    if (!string.IsNullOrEmpty(template.MetaTemplate))
                    {
                        string metaBodySql = "SELECT Body FROM MetaTemplates WHERE Name = @MetaTemplateName";
                        string metaBody = await conn.QueryFirstOrDefaultAsync<string>(metaBodySql, new { MetaTemplateName = template.MetaTemplate });
                        if (!string.IsNullOrEmpty(metaBody))
                        {
                            rawWaMsg = metaBody;
                        }
                    }
                    string waMsg = ReplacePlaceholders(rawWaMsg, request.TextPlaceholders);

                    if (request.IsButton)
                    {
                        var waPayload = new
                        {
                            CellNo = contactNo,
                            Url = "",
                            TemplateName = template.MetaTemplate,
                            Type = "Button",
                            SendBy = "GenericNotification",
                            ParameterJson = waMsg,
                            HeaderJson = "[]",
                            FileName = request.ButtonUrlParameter ?? Guid.NewGuid().ToString("N").Substring(0, 6),
                            Json = JsonConvert.SerializeObject(msgPar, Newtonsoft.Json.Formatting.None, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }),
                            Msg = waMsg
                        };
                        await SendWizardRest("PostMetaButtonTemplate", waPayload);
                    }
                    else
                    {
                        var waPayload = new
                        {
                            ToNumber = contactNo,
                            Template = template.MetaTemplate,
                            Type = "TEXT",
                            SendBy = "GenericNotification",
                            Msg = waMsg,
                            HeaderJson = "[]",
                            FileName = "Generic",
                            ParameterJson = JsonConvert.SerializeObject(msgPar, Newtonsoft.Json.Formatting.None, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore })
                        };
                        await SendWizardRest("PostQuickMetaMessage", waPayload);
                    }
                }

                // 3. Handle SMS
                if (!string.IsNullOrEmpty(template.SMSTemplate) && !string.IsNullOrEmpty(contactNo))
                {
                    string smsQuery = "SELECT Name, Msg FROM MsgTemplates WHERE Name = @Name";
                    var smsTemplate = await conn.QueryFirstOrDefaultAsync<MsgTemplateDto>(smsQuery, new { Name = template.SMSTemplate });

                    if (smsTemplate != null && !string.IsNullOrEmpty(smsTemplate.Msg))
                    {
                        string smsMsg = ReplacePlaceholders(smsTemplate.Msg, request.TextPlaceholders);
                        
                        var smsPayload = new
                        {
                            to = contactNo,
                            body = smsMsg,
                            SendBy = "GenericNotification",
                            ConversationID = "",
                            MsgType = "text",
                            SendAsSMS = "True",
                            Pc = "Yes"
                        };
                        await SendWizardRest("PostQuickMessage", smsPayload);
                    }
                }

                // 4. Handle Email
                if (!string.IsNullOrEmpty(template.EmailMsg) && !string.IsNullOrEmpty(request.EmailAddress) && !string.IsNullOrEmpty(template.FromAddress))
                {
                    string emailBody = ReplacePlaceholders(template.EmailMsg, request.TextPlaceholders);
                    string emailSubject = ReplacePlaceholders(template.Subject ?? string.Empty, request.TextPlaceholders);
                    
                    if (!string.IsNullOrEmpty(template.Signature))
                        emailBody += "<br/>" + template.Signature;

                    var emailSender = new EMail();
                    await emailSender.SendMailAsync(
                        To: request.EmailAddress,
                        Subject: emailSubject,
                        MSG: emailBody,
                        Fromaddress: template.FromAddress,
                        FromUsername: template.FromUserName ?? string.Empty,
                        FromPassword: template.FromPassword ?? string.Empty
                    );
                }

                return new ServiceResponse<string> { Success = true, Data = "Notifications Processed", Message = "Completed" };
            }
            catch (Exception ex)
            {
                return new ServiceResponse<string> { Success = false, Message = ex.Message };
            }
        }

        private string ReplacePlaceholders(string template, Dictionary<string, string>? placeholders)
        {
            if (string.IsNullOrEmpty(template) || placeholders == null)
                return template;

            foreach (var kvp in placeholders)
            {
                template = template.Replace(kvp.Key, kvp.Value);
            }
            return template;
        }

        private async Task<bool> SendWizardRest(string endpoint, object payload)
        {
            try
            {
                string output = JsonConvert.SerializeObject(payload, Newtonsoft.Json.Formatting.None, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });
                var options = new RestClientOptions($"https://smswizardrest.challenorfinance.co.za/{endpoint}");
                var client = new RestClient(options);
                var request = new RestRequest("");
                request.AddStringBody(output, DataFormat.Json);
                var response = await client.PostAsync(request);
                return response.IsSuccessful;
            }
            catch
            {
                return false;
            }
        }
    }
}
