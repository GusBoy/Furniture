using FurnitureService.Code;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FurnitureService
{
   public  class NotifyLog
    {
        
        public  string UnauthorizedAshleyApi = "Unauthorized Ashley Api";
        public  string AllAPIDBProducts= "API Products in the db";
        public  string AllDBProducts= "Products in the db";
        public  string LastImportedDate= "Last Imported Date";
        public  string TotalProductsApiByPage= "The AshleyApi server returns total api products";
        public  string TotalProductsApiRealByPage= "The AshleyApi server real returns total api products";

        public string NewAddedProducts = "New added products and PKG";

        public  string AllAPIDBPKG= "API PKG in the db";
        public  string LastImportedDatePKG= "Last Imported  Date PKG";
        public  string TotalPKGApiByPage= "The AshleyApi server returns total api PKGs";
        public  string TotalPKGApiRealByPage= "The AshleyApi server real returns total api PKGs";

        public string FillDirectItemFullDataByApisSku= "Items imported DirectItemFullDataByApisSku";

        public string DiscontinuedProducts = "Discontinued products";
        public string DiscontinuedProductsCount = "Discontinued products count";

        public string DiscontinuedShopifyProductsCount = "Discontinued shopify products count";

         public string ShopifyProductsUpdated = "Shopify Products Updated";
         public string ShopifyProductsCreated = "Shopify Products Created";
         public string ShopifyProductsError = "Shopify Products Error";

        public string PrepareExportToBigcommerce = "Prepare export to Bigcommerce";
        public string ChannelNotFound = "Product Channel not found";

        public string SkippedExportToBigcommerce = "Skipped products export to Bigcommerce";

        public string ProductsRealUpdated = "The Products real updated on Bigcommerce";
        public string AshleyAPIAddedNewCategory = "Ashley API Added new Category";
        public string VariantProductRealUpdated = "The Product Variants real updated on Bigcommerce";

        public string VariantProductRealUpdated1 = "The Product Variants real updated on Bigcommerce";
        public string CoasterAPIProductsUpdated = "Coaster API updated products";
        public string CoasterAPIProductsInserted = "Coaster API inserted products";
        public string CoasterAPIProductsDiscontinued = "Coaster API discontinued products";
        public string CoasterAPIAddedNewCategory = "Coaster API Added new Category";
        public string NotFoundCategory = "Not found category or name";




        private Dictionary<string, string> notifies = null;

        public NotifyLog()
        {
            notifies = new Dictionary<string, string>();
        }

        public bool SendEmailNotification { get; set; }

        public void Reset()
        {
            if (notifies != null)
            {
                notifies.Clear();
            }
            else
            {
                notifies = new Dictionary<string, string>();
            }
        }

        public string GetText()
        {
            StringBuilder sResult = new StringBuilder();
            if (notifies != null)
            {
                foreach (var key in notifies.Keys)
                {
                    if (key == DiscontinuedProducts)
                    {
                        continue; // Skip the "DiscontinuedProducts" record for now
                    }

                    sResult.Append(key);
                    sResult.Append(": ");
                    sResult.AppendLine(notifies[key]);
                }

                // Check if "DiscontinuedProducts" record exists and append it at the end
                if (notifies.ContainsKey(DiscontinuedProducts))
                {
                    sResult.Append(DiscontinuedProducts);
                     sResult.Append(": ");
                    sResult.AppendLine(notifies[DiscontinuedProducts]);
                }
            }

            return sResult.ToString();
        }

        public async Task SendLogAsync(string subject)
        {
             var section = SSettings.SmtpSectionMail;
             
            await Utils.SendEmailAsync(subject, GetText(),SSettings.SendEmailNotificationEmails, 
                 from:section.From,
                port:section.Network.Port, 
                enableSSL:section.Network.EnableSsl,
                 sendEmailNotification:SSettings.SendEmailNotification,
                smtpUser:section.Network.UserName,
                smtpPwd:section.Network.Password,
                smtpserver:section.Network.Host
                );

        }

        public bool SendLog(string subject)
        {
            var section = SSettings.SmtpSectionMail;

          var res=  Utils.SendEmail(subject, GetText(),SSettings.SendEmailNotificationEmails, 
                from:section.From,
                port:section.Network.Port, 
                enableSSL:section.Network.EnableSsl,
                 sendEmailNotification:SSettings.SendEmailNotification,
                smtpUser:section.Network.UserName,
                smtpPwd:section.Network.Password,
                smtpserver:section.Network.Host
                );

            return res;

        }


        public async Task SendLogWithBodyAsync(string subject, string body)
        {
            var section = SSettings.SmtpSectionMail;

            await Utils.SendEmailAsync(subject, body, SSettings.SendEmailNotificationEmails,
                 from: section.From,
                port: section.Network.Port,
                enableSSL: section.Network.EnableSsl,
                 sendEmailNotification: SSettings.SendEmailNotification,
                smtpUser: section.Network.UserName,
                smtpPwd: section.Network.Password,
                smtpserver: section.Network.Host
                );

        }

        public bool SendWithBodyLog(string subject, string body)
        {
            var section = SSettings.SmtpSectionMail;

            var res = Utils.SendEmail(subject, body, SSettings.SendEmailNotificationEmails,
                  from: section.From,
                  port: section.Network.Port,
                  enableSSL: section.Network.EnableSsl,
                   sendEmailNotification: SSettings.SendEmailNotification,
                  smtpUser: section.Network.UserName,
                  smtpPwd: section.Network.Password,
                  smtpserver: section.Network.Host
                  );

            return res;

        }

        public bool IfNotExist(string key)
        {
            return !notifies.ContainsKey(key);
        }

        public void AddNotify(string key,int val)
        {
            AddNotify(key, "" + val);
        }

        public void AddNotify(string key,string val)
        {
          if(notifies.ContainsKey(key))
            {
                notifies[key] = notifies[key] +"\r\n"+ val;
            }else
            {
                notifies.Add(key,val);
            }
        }
    }
}
