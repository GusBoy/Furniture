using Furniture5.Code;
using Furniture5.Models;
using FurnitureCommon;
using FurnitureDatabase.Model;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Web;

namespace Furniture5.Stock
{
    public class OutOfStock
    {
        public List<InventoryModel> Today(bool subscribe = false)
        {
            var productInventoryListAll = new List<InventoryModel>();

            var avalableList = CacheSetting.ProductsAvalable();
            var prodsDTO = CacheSetting.GetProducts();
            var mains = CacheSetting.GetAllProductsDirect();

            var ignoreCategories = SSettings.IgnoreCategories;
            foreach (var prod in prodsDTO)
            {
                int k = 0;
                if (!String.IsNullOrEmpty(prod.Category))
                {
                    if (ignoreCategories != null)
                    {
                        foreach (var sIgnore in ignoreCategories)
                        {
                            if (prod.Category.StartsWith(sIgnore))
                            {
                                k++;
                                continue;
                            }
                        }
                    }
                }

                if(k > 0) continue;

               

                var prodFull = AshleyApi.AshleyApiClient.Deserialize<ProductDirect>(prod.FullData);
                var avalableItem = avalableList.Where(x => x.Sku == prod.Sku).First();

                var productDirect = mains.Where(x => x.ComplexSku == prod.ComplexSku).First();

                string outOfStockDate = "";
                int outOfStockInt = 0;
                bool isOutOfStock = false;

                if (productDirect != null)
                {
                    if (productDirect.productAvailabilityInfo.Length > 0)
                    {
                        outOfStockDate = productDirect.productAvailabilityInfo[0].firstDate.ToString();
                        outOfStockInt = productDirect.productAvailabilityInfo[0].firstDateQty;
                        isOutOfStock = productDirect.productAvailabilityInfo[0].isOutOfStock;
                    }
                }
               if (outOfStockDate != "")
                if (subscribe ? prod.Subscribe != null && (bool)prod.Subscribe : true)
                        if ( Convert.ToDateTime(outOfStockDate).Date == DateTime.Now)
                            { 
                    var inventoryModel = new InventoryModel
                    {
                        Name = prodFull.alternateDescription3,
                        //Sku = avalableItem.Sku,
                        Image = prodFull.image,
                        Avalable = avalableItem.Quantity,
                        Price = avalableItem.Price,
                        Width = prodFull.standardShippingWidth,
                        Height = prodFull.standardShippingHeight,
                        Depth = prodFull.standardShippingDepth,
                        ComlexSku = prod.ComplexSku,
                        IsOutOfStock = isOutOfStock,
                        FirtsAvalable = outOfStockInt,
                        FirtsAvalableDateTime = outOfStockDate,
                        Category = prod.Category
                    };


                    if (String.IsNullOrEmpty(inventoryModel.Image) && prodFull.imageSet.Length > 0)
                    {
                        inventoryModel.Image = prodFull.imageSet[0];
                    }

                    /*    int y = new FurnitureDatabase.FDatabase().GetQuantity(avalableItem.Sku);

                        var t = new FurnitureDatabase.FDatabase().GetQuantityChanged(avalableItem.Sku);
                        int changed = (int)t.Item2;

                        if ((int)t.Item1 == 0)
                        {*/

             
                    if (inventoryModel.Avalable > 0 && !String.IsNullOrEmpty(inventoryModel.Image))
                        productInventoryListAll.Add(inventoryModel);
                    //  }

                   productInventoryListAll = productInventoryListAll.OrderByDescending(o => o.Avalable).ToList();
                }
            }

            return productInventoryListAll;
        }

        public void SendEmails(bool subsribe = false)
        {
            string trTemplateAll = "";

            var todayProducts = Today(subsribe);

            if (todayProducts.Count == 0) return; 

            string path = "G:\\projects\\orange55\\Furniture\\Furniture5"; //AppDomain.CurrentDomain.BaseDirectory;


            string template = subsribe ? System.IO.File.ReadAllText(path + "\\Stock\\EmailTemplate\\beefree\\subscribedTodayTemplates.html") :
                System.IO.File.ReadAllText(path + "\\Stock\\EmailTemplate\\beefree\\allTodayTemplates.html");

            string subject = subsribe ? "Ashley Subscription" :
                           "Ashley new products In Stock";

            int i = 0;
           
            var productInventoryListTR = new List<InventoryModel>();

            int k = 0;
            int maxRow = 15;
            int indexRow = 0;

            foreach (var product in todayProducts)
            {
                indexRow++;
                if (indexRow == maxRow) break;

                k++;
                productInventoryListTR.Add(product);

                if (k == 3)
                {
                    i++;
                    string trTemplate = System.IO.File.ReadAllText(path + "\\Stock\\tr1.html");

                    try
                    {
                        trTemplate = trTemplate.Replace("[Image1]", productInventoryListTR[0].Image);
                        trTemplate = trTemplate.Replace("[Name1]", productInventoryListTR[0].Name);
                        trTemplate = trTemplate.Replace("[Available1]", productInventoryListTR[0].Avalable.ToString());
                        trTemplate = trTemplate.Replace("[Category1]", productInventoryListTR[0].Category.ToString());

                        trTemplate = trTemplate.Replace("[Image2]", productInventoryListTR[1].Image);
                        trTemplate = trTemplate.Replace("[Name2]", productInventoryListTR[1].Name);
                        trTemplate = trTemplate.Replace("[Available2]", productInventoryListTR[1].Avalable.ToString());
                        trTemplate = trTemplate.Replace("[Category2]", productInventoryListTR[1].Category.ToString());

                        trTemplate = trTemplate.Replace("[Image3]", productInventoryListTR[2].Image);
                        trTemplate = trTemplate.Replace("[Name3]", productInventoryListTR[2].Name);
                        trTemplate = trTemplate.Replace("[Available3]", productInventoryListTR[2].Avalable.ToString());
                        trTemplate = trTemplate.Replace("[Category3]", productInventoryListTR[2].Category.ToString());
                    }
                    catch 
                    { 
                    }

                    trTemplateAll += trTemplate;

                    k = 0;
                    productInventoryListTR.Clear();
                }
            }

            using (MailMessage emailMessage = new MailMessage())
            {
                emailMessage.From = new MailAddress("usicov@gmail.com", "Igor");

                var emaiNmaelList = SSettings.OutOfStockTodayEmailList.Split(';');

                foreach (var item in emaiNmaelList)
                {
                    if (item != "")
                    {
                        var emailName = item.Split(':');
                        var Email = emailName[0];
                        var Name = emailName[1];

                        emailMessage.To.Add(new MailAddress(Email, Name));
                    }
                }

                /*emailMessage.To.Add(new MailAddress("usicov@gmail.com", "Igor"));
                  emailMessage.To.Add(new MailAddress("rulevoy@gmail.com", "Yury"));
                  emailMessage.To.Add(new MailAddress("s.roscovan@gmail.com", "Sergey"));
                  emailMessage.To.Add(new MailAddress("sergei@orange5.com", "Sergei"));
                  emailMessage.To.Add(new MailAddress("zadnipro@gmail.com ", "Vika"));*/
                emailMessage.Subject = subject;
                emailMessage.Body = template.Replace("[template]", trTemplateAll);
                emailMessage.IsBodyHtml = true;
                emailMessage.Priority = MailPriority.Normal;

                using (SmtpClient MailClient = new SmtpClient("smtp.gmail.com", 587))
                {

                    MailClient.UseDefaultCredentials = false;
                    MailClient.Credentials = new NetworkCredential("usicov@gmail.com", "dora32dora32!AA");
                    MailClient.EnableSsl = true;
                    MailClient.Send(emailMessage);
                }
            }
        }
    }
}