using DataBase;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SMSWizardREST.Classes;
using System.Text;

namespace SMSWizardREST.Controllers
{
    [Route("/")]
    [ApiController]
    [ApiExplorerSettings(IgnoreApi = true)]
    public class WebHook : ControllerBase
    {
        [Route("[controller]/")]
        [HttpPost]
        public async Task MyWebHookEndpoint()
        {
            using (StreamReader reader = new StreamReader(HttpContext.Request.Body, Encoding.UTF8))
            {
                clsDatabase _clsDatabase = new clsDatabase();

                var body = await reader.ReadToEndAsync();
                if (body.Contains("GROOTT-XEWEF"))
                {
                    //_clsDatabase.WriteToEventLog("Found Channel");
                    cls_ChalenoreFinance _cf = new cls_ChalenoreFinance();
                    await _cf.start(body);
                }

                _clsDatabase.WriteToEventLog(body);

            }
        }
    }
}
