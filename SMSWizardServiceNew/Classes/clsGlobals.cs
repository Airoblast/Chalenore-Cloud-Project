using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace SMSWizardServiceNew.Classes
{
    static class clsGlobals
    {
        public static string APIID;
        public static string APIPass;
        public static string APIAddress;
        public static string BDays;
        public static string ImportFile;
        public static string ImportBat;
        public static string ImportTime;
        public static Int32 NoofMSG;
        public static string WhatsApp;
        public static string ChannelToken;
        public static bool StatementsActive;
        public static bool UpdateSMSLogActive;
        public static string StatementBase64;
        public static bool CheckandSendActive;
        public static bool ChatBotCheckandSendActive;
        public static bool OutGoingCheckandSendActive;
        public static bool StatementsCheckandSendActive;
        public static bool timeChatbotCS;
        public static string MetaWhatsAppToken;
        public static string WhatsAppPhoneID;
        public static string WhatsAppBusinessAccountID;
        public static string WhatsAppBusinessAPIVersion;

    }

    public class cls_Global
    {
        public string CalculateMD5Hash(string input)
        {
            // To calculate MD5 hash from an input string
            MD5 md5 = MD5.Create();
            byte[] inputBytes = Encoding.ASCII.GetBytes(input);

            byte[] hash = md5.ComputeHash(inputBytes);

            // convert byte array to hex string
            StringBuilder sb = new StringBuilder();

            for (int i = 0; i < hash.Length; i++)
            {
                //to make hex string use lower case instead of uppercase add parameter "X2"
                sb.Append(hash[i].ToString("X2"));
            }
            return sb.ToString();
        }
    }
}
