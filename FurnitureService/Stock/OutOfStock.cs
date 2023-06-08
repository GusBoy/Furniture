using FurnitureCommon;
using FurnitureDatabase.Model;
using FurnitureService;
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

            FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();
            var avalableList = (List<ProductAvailableDTO>)db.GetProductsAvailable();
            var prodsDTO = (List<ProductImportedDTO>)db.GetProductAll().Select(p => p.Category != "Component SKUs" && p.Category != "Uncategorized");
            var mains = (List<ProductDirect>)db.LoadItemsProductDirect(); ;
            
            var ignoreCategories = SSettings.IgnoreCategories;
            foreach (var prod in prodsDTO)
            {
                if (!String.IsNullOrEmpty(prod.Category))
                {
                    if (ignoreCategories != null)
                    {
                        foreach (var sIgnore in ignoreCategories)
                        {
                            if (prod.Category.StartsWith(sIgnore))
                            {
                                continue;
                            }
                        }
                    }
                }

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

                if (outOfStockDate != "" && subscribe ? prod.Subscribe == null && (bool)prod.Subscribe : true 
                        && Convert.ToDateTime(outOfStockDate).Date == DateTime.Now.Date)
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
                  
                    productInventoryListAll.Add(inventoryModel);
                }
            }

            return productInventoryListAll;
        }

        public void SendEmails(bool subscribe = false)
        {
            string trTemplateAll = "";

            var todayProducts = Today(subscribe);

            string path = AppDomain.CurrentDomain.BaseDirectory;
            string template = System.IO.File.ReadAllText(path + "\\Stock\\EmailTemplate\\beefree\\beefree.html");
            int i = 0;
           
            var productInventoryListTR = new List<InventoryModel>();

            int k = 0;
            foreach (var product in todayProducts)
            {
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
                emailMessage.To.Add(new MailAddress("usicov@gmail.com", "Igor"));
               /* emailMessage.To.Add(new MailAddress("rulevoy@gmail.com", "Yury"));
                emailMessage.To.Add(new MailAddress("s.roscovan@gmail.com", "Sergey"));
                emailMessage.To.Add(new MailAddress("sergei@orange5.com", "Sergey"));*/
              //  emailMessage.To.Add(new MailAddress("zadnipro@gmail.com ", "Vika"));
                emailMessage.Subject = "Ashley new In Stock products";
                emailMessage.Body = template.Replace("[template]", trTemplateAll);
                emailMessage.IsBodyHtml = true;
                emailMessage.Priority = MailPriority.Normal;

                using (SmtpClient MailClient = new SmtpClient("smtp.gmail.com", 587))
                {
                    MailClient.EnableSsl = true;
                    MailClient.Credentials = new NetworkCredential("usicov@gmail.com", "dora32dora32!AA");
                    MailClient.Send(emailMessage);
                }
            }
        }

     
    }
}