using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SMSWizardServiceNew.Classes
{
    internal class clsUpdateData
    {
        public async Task UpdateDataStart()
        {
            System.DateTime _dtnow = System.DateTime.Now;
            string time = _dtnow.ToString("HH:mm:00");
            if(time == "20:00:00")
            {
                System.Diagnostics.Process proc = new System.Diagnostics.Process();
                proc.EnableRaisingEvents = false;
                proc.StartInfo.FileName = "ImportBat";
                proc.StartInfo.Arguments = clsGlobals.ImportBat;
                proc.Start();
            }
            if (time == "20:10:00")
            { 

            }

        }


        private async Task UpdateDealers()
        {

        }
    }
}
