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
            Program.LogIt(Program.LogType.Info, "Email start", "outofstock");
            try
            {
                FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();
                var avalableList = (List<ProductAvailableDTO>)db.GetProductsAvailable();
                var prodsDTO = (List<ProductImportedDTO>)db.GetProductAll();

                if (subscribe)
                {
                    prodsDTO = prodsDTO.Where(p => p.Subscribe == null ? false : (bool)p.Subscribe).ToList();
                }

                var mains = (List<ProductDirect>)db.LoadItemsProductDirect();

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

                    if (k > 0) continue;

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

                            if (outOfStockDate != "")
                            {

                            }
                        }
                    }

                    if (outOfStockDate != "" && /*Convert.ToDateTime(outOfStockDate).Date > DateTime.Now.Date*/
                         Convert.ToDateTime(outOfStockDate).Date.Year == 2022
                             && Convert.ToDateTime(outOfStockDate).Date.Month == 04
                             && Convert.ToDateTime(outOfStockDate).Date.Day == 10)
                    {
                        // create dimensions
                        var dimensions = "";
                        //26.5W x 4.5H x 14.25D

                        if (prodFull.standardWidth != 0)
                        {
                            dimensions += prodFull.standardWidth + "W x ";
                        }
                        if (prodFull.standardHeight != 0)
                        {
                            dimensions += prodFull.standardHeight + "H x ";
                        }
                        if (prodFull.standardDepth != 0)
                        {
                            dimensions += prodFull.standardDepth + "D";
                        }

                        // // create InventoryModel
                        var inventoryModel = new InventoryModel
                        {
                            Name = prodFull.alternateDescription3,
                            Subscribe = prod.Subscribe == null ? false : (bool)prod.Subscribe,
                            Sku = avalableItem.Sku,
                            Image = prodFull.image,
                            Avalable = avalableItem.Quantity,
                            Price = avalableItem.Price,
                            Dimensions = dimensions,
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

                        if (String.IsNullOrEmpty(inventoryModel.Image)) continue;


                        int changed = (int)new FurnitureDatabase.FDatabase().GetQuantityChanged(avalableItem.Sku).Item2;

                        if (changed == 0) inventoryModel.Changed = "";
                        else inventoryModel.Changed = changed > 0 ? " (+" + changed.ToString() + ")" : " (" + changed.ToString() + ")";

                        productInventoryListAll.Add(inventoryModel);
                    }
                }
            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, ex, "outofstock");
            }
           

            return productInventoryListAll;
        }

        public void SendEmails(bool subscribe = false)
        {
            string trTemplateAll = "";

            var todayProducts = Today(subscribe);

            if (todayProducts.Count == 0)
                return;
            int i = 0;

           // string path = "G:\\projects\\orange55\\Furniture\\FurnitureService";
            string path = SSettings.TemplatePath;

            string template = subscribe ? System.IO.File.ReadAllText(path + "\\Stock\\EmailTemplate\\beefree\\subscribedTodayTemplates.html") :
                System.IO.File.ReadAllText(path + "\\Stock\\EmailTemplate\\beefree\\allTodayTemplates.html");

            string subject = subscribe ? "Ashley Subscription" :
                           "Ashley new products In Stock";

            var productInventoryListTR = new List<InventoryModel>();

            Program.LogIt(Program.LogType.Info, "begin sent", "outofstock");
            int k = 0;
            int maxRow = 15;
            int indexRow = 0;

            try
            {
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

                int y = todayProducts.Count % 3;
                
                if (y == 1)
                {
                    string trTemplate = System.IO.File.ReadAllText(path + "\\Stock\\tr1.html");

                    try
                    {
                        trTemplate = trTemplate.Replace("[Image1]", todayProducts[todayProducts.Count - 1].Image);
                        trTemplate = trTemplate.Replace("[Name1]", todayProducts[todayProducts.Count - 1].Name);
                        trTemplate = trTemplate.Replace("[Available1]", todayProducts[todayProducts.Count - 1].Avalable.ToString());
                        trTemplate = trTemplate.Replace("[Category1]", todayProducts[todayProducts.Count - 1].Category.ToString());

                        trTemplate = trTemplate.Replace("[showColumn2]", "display:none");
                        trTemplate = trTemplate.Replace("[showColumn3]", "display:none");
                        trTemplateAll += trTemplate;
                    }
                    catch
                    {
                    }
                }
                else if (y == 2)
                {
                    string trTemplate = System.IO.File.ReadAllText(path + "\\Stock\\tr1.html");

                    try
                    {
                        trTemplate = trTemplate.Replace("[Image1]", todayProducts[todayProducts.Count - 1].Image);
                        trTemplate = trTemplate.Replace("[Name1]", todayProducts[todayProducts.Count - 1].Name);
                        trTemplate = trTemplate.Replace("[Available1]", todayProducts[todayProducts.Count - 1].Avalable.ToString());
                        trTemplate = trTemplate.Replace("[Category1]", todayProducts[todayProducts.Count - 1].Category.ToString());
                        
                        trTemplate = trTemplate.Replace("[Image2]", todayProducts[todayProducts.Count - 2].Image);
                        trTemplate = trTemplate.Replace("[Name2]", todayProducts[todayProducts.Count - 2].Name);
                        trTemplate = trTemplate.Replace("[Available2]", todayProducts[todayProducts.Count - 2].Avalable.ToString());
                        trTemplate = trTemplate.Replace("[Category2]", todayProducts[todayProducts.Count - 2].Category.ToString());

                       
                        trTemplate = trTemplate.Replace("[showColumn3]", "display:none");
                        trTemplateAll += trTemplate;
                    }
                    catch
                    {
                    }
                }

                if (maxRow > indexRow)
                {
                    template = template.Replace("Load More", "Show in Portal");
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
                            var email = emailName[0];
                            var name = emailName[1];

                            emailMessage.To.Add(new MailAddress(email, name));
                        }
                    }

                    /* emailMessage.To.Add(new MailAddress("usicov@gmail.com", "Igor"));
                     emailMessage.To.Add(new MailAddress("rulevoy@gmail.com", "Yury"));
                     emailMessage.To.Add(new MailAddress("s.roscovan@gmail.com", "Sergey"));
                     emailMessage.To.Add(new MailAddress("sergei@orange5.com", "Sergey"));
                     emailMessage.To.Add(new MailAddress("zadnipro@gmail.com ", "Vika"));*/
                    emailMessage.Subject = subject;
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
            catch (Exception ex)
            {

                Program.LogIt(Program.LogType.Error, ex, "outofstock");
            }

            Program.LogIt(Program.LogType.Info, "Email sent", "outofstock");
        }
    }
}