using FurnitureDatabase.Model;
using Microsoft.Data.SqlClient;
using Newtonsoft.Json;
using RepoDb;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using FurnitureCommon;
using System.Diagnostics;
using System.Net.Mail;
using System.Net;
using System.Text.RegularExpressions;
using System.Security.Cryptography;
using System.IO;
using Azure.Core;

namespace FurnitureDatabase
{
    public class FDatabase
    {

        public TimeSpan InitTime { get; set; }
        public string ashleysql = ConfigurationManager.AppSettings.Get("AshleySql");
        private int daysback = -2;
        public FDatabase(bool InitDB=true)
        {
            if (InitDB)
            {
                DateTime dtStart = DateTime.Now;
                GlobalConfiguration.Setup().UseSqlServer();
                InitTime = DateTime.Now - dtStart;
                // RepoDb.SqlServerBootstrap.Initialize();
            }

            if(!Int32.TryParse(ConfigurationManager.AppSettings["AshleyDaysBack"] + "",out daysback))
            {
                daysback = -2;
            }
        }

        
         public AshleyCustomer AshleyCustomerGetByNumber(string ashleyCustomerNumber)
         {
          
            using (var cn = new SqlConnection(ashleysql))
            {
                var exist = cn.ExecuteScalar<AshleyCustomer>("select top 1  * from AshleyCustomer where Customer=@Customer", new { Customer = ashleyCustomerNumber });

                if(exist!=null)
                {
                    exist.Pwd = Crypto.Decrypt(exist.Pwd);
                }


                return exist;
            }
         }

         public AshleyCustomer AshleyCustomerInsertOrUpdate(AshleyCustomer ashleyCustomer)
         {
            object retVal = null;
            using (var cn = new SqlConnection(ashleysql))
            {
 
                var exist = AshleyCustomerGetByNumber(ashleyCustomer.Customer);

                if (exist == null)
                {
                    ashleyCustomer.Pwd = Crypto.Encrypt(ashleyCustomer.Pwd);
                    retVal = cn.Insert<AshleyCustomer>(ashleyCustomer);
                }else
                {

                    cn.Update<AshleyCustomer>(ashleyCustomer);
                    retVal = exist;
                }
                

            }

           if(retVal == null)
            {
                return null;
            }

            return (AshleyCustomer)retVal;
         }

        /// <summary>
        /// Only Status N,C with image
        /// </summary>
        /// <returns></returns>
        public List<FurnitureCommon.ProductDirect> LoadItemsProductDirect()
        {
                List<FurnitureCommon.ProductDirect> prodDetailList = new List<FurnitureCommon.ProductDirect>();

                var prodsDTO = GetProductFullDataAllDirectWithStatusNC();
                int cnt = 0;
                foreach (var prod in prodsDTO)
                {
                    if (prod.FullData != null)
                    {
                            var prodFull = JsonConvert.DeserializeObject<FurnitureCommon.ProductDirect>(prod.FullData);
                            prodFull.ProductNameCustom = prod.ProductNameCustom;
                            prodFull.ComplexSku = prod.ComplexSku;
                            prodFull.ProductName = prod.ProductName;
                            prodFull.SyncError = prod.SyncError;
                            prodFull.Sync2BC = prod.Sync2BC;
                            prodFull.Sync2BCdate = prod.Sync2BCdate;
                            prodFull.BrandName = prod.BrandName;
                            prodFull.Cnt = cnt;
                            prodFull.CategoryWondersign = prod.CategoryWondersign;
                            prodFull.LastUpdateFull = prod.LastUpdateFull;
                            prodFull.Dimensions = prod.Dimensions;
                                
                            if(prodFull.unitOfMeasure=="EA")
                            {
                               if (prodFull.qtyPerBox > 1)
                              {
                                foreach (var pri in prodFull.priceInfo)
                                {
                                pri.itemPrice = pri.itemPrice * prodFull.qtyPerBox;
                                }
                              }
                            }

                            
                            prodDetailList.Add(prodFull);
                            


                            cnt++;
                    }
                }
            
            return prodDetailList;
        }
        public List<FurnitureCommon.ProductDirect> LoadItemsProductDirectCustomer(string customer)
        {
                List<FurnitureCommon.ProductDirect> prodDetailList = new List<FurnitureCommon.ProductDirect>();

                var prodsDTO = GetProductFullDataAllDirectWithStatusNCCustomer(customer);
                int cnt = 0;
                foreach (var prod in prodsDTO)
                {
                    if (prod.FullData != null)
                    {
                            var prodFull = JsonConvert.DeserializeObject<FurnitureCommon.ProductDirect>(prod.FullData);
                            prodFull.ProductNameCustom = prod.ProductNameCustom;
                            prodFull.ComplexSku = prod.ComplexSku;
                            prodFull.ProductName = prod.ProductName;
                            prodFull.SyncError = prod.SyncError;
                            prodFull.Sync2BC = prod.Sync2BC;
                            prodFull.Sync2BCdate = prod.Sync2BCdate;
                            prodFull.BrandName = prod.BrandName;
                            prodFull.Cnt = cnt;
                            prodFull.CategoryWondersign = prod.CategoryWondersign;
                            prodFull.LastUpdateFull = prod.LastUpdateFull;
                            prodFull.Dimensions = prod.Dimensions;
                                
                            if(prodFull.unitOfMeasure=="EA")
                            {
                               if (prodFull.qtyPerBox > 1)
                              {
                                foreach (var pri in prodFull.priceInfo)
                                {
                                pri.itemPrice = pri.itemPrice * prodFull.qtyPerBox;
                                }
                              }
                            }

                            
                            prodDetailList.Add(prodFull);
                            


                            cnt++;
                    }
                }
            
            return prodDetailList;
        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="variant">by3outstock - only with current status;by3- group by series 3 symbols; Else return All </param>
        /// <param name="ent"></param>
        /// <param name="prev"></param>
        /// <returns></returns>
        private bool? ConditionCheck(string variant, FurnitureCommon.ProductDirect ent, FurnitureCommon.ProductDirect prev)
        {
            bool conditionCheck = false;
            if (variant == "by3Real")  //sdelati parameter bez Outstock
            {

                if (ent.statusCode != "C" && ent.statusCode != "N")
                {
                    return null;
                }

                if (prev == null) return true;

                var shortPrevSeriaId = prev.seriesID.ToLower().Substring(0, 3);
                var shorSeriaId = ent.seriesID.ToLower().Substring(0, 3);
                conditionCheck = shortPrevSeriaId == shorSeriaId; //&& prev.itemClass == ent.itemClass;
            }
            else
                if (variant == "by3All")  //sdelati parameter bez Outstock
            {
                if (prev == null) return true;

                var shortPrevSeriaId = prev.seriesID.ToLower().Substring(0, 3);
                var shorSeriaId = ent.seriesID.ToLower().Substring(0, 3);

                conditionCheck = shortPrevSeriaId == shorSeriaId; //&& prev.itemClass == ent.itemClass;
            }
            else
            {
                if (prev == null) return true;

                conditionCheck = true;// prev.seriesID.ToLower() == ent.seriesID.ToLower() && prev.itemClass == ent.itemClass;
            }

            return conditionCheck;
        }

        public string ProductMapCategoryToSize(ProductDirect product,List<MapCategoryDTO> mapCategories,string customer)
        {
            List<string> newcats = new List<string>();

            string productName = product.ProductName.ToLower();
            //King=King;Twin=Twin;Queen=Queen;cal king=California King;California King=California King;Full=Full;Twin XL=Twin XL;
            //keyword=subcategory   NO_KEY_WORD=subcategory и не одна не совпала, тогда сюда
            string NO_KEY_WORD = string.Empty;
            var mapProdCategories = mapCategories.FirstOrDefault(c => c.AshleyCategory == product.defaultNavigableCategory);

            //  "Living Room-Entertainment;Direct to your Door-Living Room"
            if (!product.isExpressShip && mapProdCategories.GregCategory.Contains("Direct to your Door"))
            {
                List<string> tempCats = new List<string>();
                var catsArray = mapProdCategories.GregCategory.Split(';');
                foreach(var ct in catsArray)
                {
                    if(!ct.Contains("Direct to your Door"))
                    {
                        tempCats.Add(ct);
                    }
                }
                mapProdCategories.GregCategory = string.Join(";",tempCats);
            }  



            if(string.IsNullOrEmpty(mapProdCategories.SubCategoryRules))
            {
                newcats.Add( mapProdCategories.GregCategory);
            }else
            if (string.IsNullOrEmpty(mapProdCategories.SubCategoryRules) && mapProdCategories.CheckForSize == false)
            {
                newcats.Add(mapProdCategories.GregCategory);
            }
            else
            {
                var pairsRules = mapProdCategories.SubCategoryRules.Split(';');
                Dictionary<string, string> dicRules = new Dictionary<string, string>();
                foreach(var rule in pairsRules)
                {
                    if (String.IsNullOrEmpty(rule + "".Trim())) continue;

                    var pair = rule.Split('=');
                    if(pair.Length!=2)
                    {
                        continue;
                    }

                    for(int i=0;i<pair.Length;i++)
                    {
                        pair[i] = pair[i].Trim();
                    }

                    if (pair[0] == "NO_KEY_WORD")
                    {
                        NO_KEY_WORD = pair[1];
                    }
                    else
                    {
                        if (pair[0] == string.Empty||pair[1] == string.Empty) continue;

                        if (dicRules.ContainsKey(pair[0]))
                        {
                            dicRules[pair[0]]= dicRules[pair[0]]+"|" +pair[1];
                        }
                        else
                        {
                            try
                            {
                                dicRules.Add(pair[0], pair[1]);
                            }catch(Exception exx)
                            {
                                throw  exx;
                            }
                        }

                        
                    }
                }
               
                List<string> subCategoryKeys = new List<string>();

               foreach(var key in dicRules.Keys)
               {
                   var keyLower = key.ToLower();
                   
                   if(productName.StartsWith(keyLower + " ") || productName.Contains(" "+ keyLower + " ")|| productName.EndsWith(" "+keyLower ))
                   {
                        subCategoryKeys.Add(key);
                   }
               }



                var categories = mapProdCategories.GregCategory.Split(';');
                 
                foreach (var cat in categories)
                {
                    if (cat.Trim() == string.Empty) continue;

                    if (cat.Contains("Direct to your Door"))
                    {
                        if (product.isExpressShip)
                        {
                            if (!newcats.Contains("Direct to your Door"))
                                newcats.Add(cat);
                        }
                        continue;
                    }
                    else
                    {
                        bool changedCat = false;
                        if (subCategoryKeys.Count == 0 && !String.IsNullOrEmpty(NO_KEY_WORD))
                        {
                            if (!newcats.Contains(cat + "-" + NO_KEY_WORD))
                                newcats.Add(cat + "-" + NO_KEY_WORD);
                            continue;
                        }
                        if (subCategoryKeys.Count == 0 && String.IsNullOrEmpty(NO_KEY_WORD))
                        {
                            if (!newcats.Contains(cat))
                                newcats.Add(cat);
                            continue;
                        }
                        foreach (var subcatKey in subCategoryKeys)
                        {
                            string subcatComplex = dicRules[subcatKey];

                            string[] asubcats = subcatComplex.Split('|');

                            foreach (var subcat in asubcats)
                            {
                                if (cat.EndsWith(subcat))
                                {
                                    changedCat = true;
                                    if(!newcats.Contains(cat)) newcats.Add(cat);
                                }
                                else
                                {

                                    var exist = mapCategories.FirstOrDefault(c => c.AshleyCategory == product.defaultNavigableCategory && c.CheckForSize == true);
                                    if (exist != null)
                                    {
                                        changedCat = true;
                                        if (!newcats.Contains(cat + "-" + subcat)) newcats.Add(cat + "-" + subcat);
                                    }
                                    else
                                    {
                                        changedCat = true;

                                        if (!newcats.Contains(cat)) newcats.Add(cat);
                                    }
                                }

                                if (!changedCat)
                                {
                                    if (!newcats.Contains(cat)) newcats.Add(cat);
                                    changedCat = false;
                                }
                            }


                        }

                        



                    }
                }
                 
            }

            string changed = String.Join(";", newcats);

            if (product.CategoryWondersign != changed)
            {
                product.CategoryWondersign = changed;

                using (var cn = new SqlConnection(ashleysql))
                {
                    _ = cn.ExecuteNonQuery("UPDATE ProductImportedCustomer SET CategoryWondersign=@Category Where sku=@Sku and Customer=@Customer;", new { Sku = product.sku, Category = product.CategoryWondersign,Customer=customer });
                }
            }
             
          
            return product.CategoryWondersign;

        }

        public string ProductMapCategoryToSize(ProductDirect product,List<MapCategoryDTO> mapCategories)
        {
            List<string> newcats = new List<string>();

            string productName = product.ProductName.ToLower();
            //King=King;Twin=Twin;Queen=Queen;cal king=California King;California King=California King;Full=Full;Twin XL=Twin XL;
            //keyword=subcategory   NO_KEY_WORD=subcategory и не одна не совпала, тогда сюда
            string NO_KEY_WORD = string.Empty;
            var mapProdCategories = mapCategories.FirstOrDefault(c => c.AshleyCategory == product.defaultNavigableCategory);

            //  "Living Room-Entertainment;Direct to your Door-Living Room"
            if (!product.isExpressShip && mapProdCategories.GregCategory.Contains("Direct to your Door"))
            {
                List<string> tempCats = new List<string>();
                var catsArray = mapProdCategories.GregCategory.Split(';');
                foreach(var ct in catsArray)
                {
                    if(!ct.Contains("Direct to your Door"))
                    {
                        tempCats.Add(ct);
                    }
                }
                mapProdCategories.GregCategory = string.Join(";",tempCats);
            }  



            if(string.IsNullOrEmpty(mapProdCategories.SubCategoryRules))
            {
                newcats.Add( mapProdCategories.GregCategory);
            }else
            if (string.IsNullOrEmpty(mapProdCategories.SubCategoryRules) && mapProdCategories.CheckForSize == false)
            {
                newcats.Add(mapProdCategories.GregCategory);
            }
            else
            {
                var pairsRules = mapProdCategories.SubCategoryRules.Split(';');
                Dictionary<string, string> dicRules = new Dictionary<string, string>();
                foreach(var rule in pairsRules)
                {
                    if (String.IsNullOrEmpty(rule + "".Trim())) continue;

                    var pair = rule.Split('=');
                    if(pair.Length!=2)
                    {
                        continue;
                    }

                    for(int i=0;i<pair.Length;i++)
                    {
                        pair[i] = pair[i].Trim();
                    }

                    if (pair[0] == "NO_KEY_WORD")
                    {
                        NO_KEY_WORD = pair[1];
                    }
                    else
                    {
                        if (pair[0] == string.Empty||pair[1] == string.Empty) continue;

                        if (dicRules.ContainsKey(pair[0]))
                        {
                            dicRules[pair[0]]= dicRules[pair[0]]+"|" +pair[1];
                        }
                        else
                        {
                            try
                            {
                                dicRules.Add(pair[0], pair[1]);
                            }catch(Exception exx)
                            {
                                throw  exx;
                            }
                        }

                        
                    }
                }
               
                List<string> subCategoryKeys = new List<string>();

               foreach(var key in dicRules.Keys)
               {
                   var keyLower = key.ToLower();
                   
                   if(productName.StartsWith(keyLower + " ") || productName.Contains(" "+ keyLower + " ")|| productName.EndsWith(" "+keyLower ))
                   {
                        subCategoryKeys.Add(key);
                   }
               }



                var categories = mapProdCategories.GregCategory.Split(';');
                 
                foreach (var cat in categories)
                {
                    if (cat.Trim() == string.Empty) continue;

                    if (cat.Contains("Direct to your Door"))
                    {
                        if (product.isExpressShip)
                        {
                            if (!newcats.Contains("Direct to your Door"))
                                newcats.Add(cat);
                        }
                        continue;
                    }
                    else
                    {
                        bool changedCat = false;
                        if (subCategoryKeys.Count == 0 && !String.IsNullOrEmpty(NO_KEY_WORD))
                        {
                            if (!newcats.Contains(cat + "-" + NO_KEY_WORD))
                                newcats.Add(cat + "-" + NO_KEY_WORD);
                            continue;
                        }
                        if (subCategoryKeys.Count == 0 && String.IsNullOrEmpty(NO_KEY_WORD))
                        {
                            if (!newcats.Contains(cat))
                                newcats.Add(cat);
                            continue;
                        }
                        foreach (var subcatKey in subCategoryKeys)
                        {
                            string subcatComplex = dicRules[subcatKey];

                            string[] asubcats = subcatComplex.Split('|');

                            foreach (var subcat in asubcats)
                            {
                                if (cat.EndsWith(subcat))
                                {
                                    changedCat = true;
                                    if(!newcats.Contains(cat)) newcats.Add(cat);
                                }
                                else
                                {

                                    var exist = mapCategories.FirstOrDefault(c => c.AshleyCategory == product.defaultNavigableCategory && c.CheckForSize == true);
                                    if (exist != null)
                                    {
                                        changedCat = true;
                                        if (!newcats.Contains(cat + "-" + subcat)) newcats.Add(cat + "-" + subcat);
                                    }
                                    else
                                    {
                                        changedCat = true;

                                        if (!newcats.Contains(cat)) newcats.Add(cat);
                                    }
                                }

                                if (!changedCat)
                                {
                                    if (!newcats.Contains(cat)) newcats.Add(cat);
                                    changedCat = false;
                                }
                            }


                        }

                        



                    }
                }
                 
            }

            string changed = String.Join(";", newcats);

            if (product.CategoryWondersign != changed)
            {
                product.CategoryWondersign = changed;

                using (var cn = new SqlConnection(ashleysql))
                {
                    _ = cn.ExecuteNonQuery("UPDATE ProductImported SET CategoryWondersign=@Category Where sku=@Sku;", new { Sku = product.sku, Category = product.CategoryWondersign });
                }
            }
             
          
            return product.CategoryWondersign;

        }

         public List<MainProductDirect> GetProductsDirectDateAvailableCustomer(string customer, List<string> IgnoreSkus=null, List<string> ignoreCategories =null,List<string> ignoreSeries=null,bool checkDateAvail=true)
        { 
            DateTime now = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day).AddDays(1);
           
            List<ProductDirect> listSaved = LoadItemsProductDirectCustomer(customer);
          
            #region filter
            foreach (var m in listSaved)
            {
                if (String.IsNullOrEmpty(m.image) )
                {
                    if (m.imageSet != null)
                    {
                        if (m.imageSet.Count() > 0)
                        {
                            if (m.imageSet.Length > 1)
                            {
                                if (m.imageSet[1].Contains("SWATCH-BODY"))
                                {
                                    m.image = m.imageSet[0];
                                }else
                                {
                                    m.image = m.imageSet[1];
                                }
                                
                            }
                            else
                            {
                                m.image = m.imageSet.First();
                            }

                        }else
                        if (m.itemKnockout != null)
                        {
                            m.image = m.itemKnockout;
                        }
                        else
                        {
                          
                            m.statusDescription = "Ignore";
                            continue;
                        }
                    }else if (m.itemKnockout!=null)
                    {
                        m.image = m.itemKnockout;
                    }

                }
                else
                {
                    if (m.image.Contains("NOIMAGEAVAILABLE"))
                    {
                      
                        m.statusDescription = "Ignore";
                        continue;
                    }

                    if (m.image.Contains("noimage.jpg"))
                    {
                   
                        m.statusDescription = "Ignore";
                        continue;
                    }

                   if (m.imageSet.Length > 1)
                    {
                        if (!m.imageSet[1].Contains("SWATCH-BODY"))
                        { 
                            m.image = m.imageSet[1];
                        }

                    }
                }

                if(!String.IsNullOrEmpty( m.defaultNavigableCategory))
                {
                    if (ignoreCategories != null)
                    {
                        foreach (var sIgnore in ignoreCategories)
                        {
                            if (m.defaultNavigableCategory.StartsWith(sIgnore))
                            {
                                m.statusDescription = "Ignore";
                                break;
                            }
                        }
                    }

                }
                
                if(ignoreSeries!=null)
                {
                    foreach (var sIgnore in ignoreSeries)
                    {
                        if (m.seriesID==sIgnore)
                        {
                            m.statusDescription = "Ignore";
                            break;
                        }
                    }
                }
                if(IgnoreSkus!=null)
                {
                    foreach (var sIgnore in IgnoreSkus)
                    {
                        if (m.sku.StartsWith(sIgnore))
                        {
                            m.statusDescription = "Ignore";
                            break;
                        }
                    }
                }

                if (checkDateAvail)
                {
                    if (m.productAvailabilityInfo != null)
                    {
                        var availInfo = m.productAvailabilityInfo.FirstOrDefault();
                        if (availInfo != null)
                        {
                            if (availInfo.firstDate != null)
                            {
                                if (availInfo.firstDate > now)
                                {
                                    m.statusDescription = "Ignore";
                                }
                            }
                        }
                    }
                }

                if(m.ComplexSku==null)
                {
                     m.statusDescription = "Ignore";
                }

                if( string.IsNullOrEmpty(m.CategoryWondersign))
                {
                     m.statusDescription = "Ignore";
                }
                
                if(m.AllPrice==null)
                {
                    m.AllPrice = new ExtPriceProductAPI();
                    if(m.priceInfo.Length>0)
                    {
                        m.AllPrice.basePrice = m.priceInfo.First().itemPrice;
                    }

                }


                if( m.AllPrice.basePrice == 0)
                {
                     m.statusDescription = "Ignore";
                }
            }
            #endregion

             
            List<MainProductDirect> mains = new List<MainProductDirect>();
          
            foreach (var ent in listSaved)
            {
                if (ent.statusDescription == "Ignore")
                {

                    continue;
                }

                if (ent.itemComponentQuantities != null && ent.itemComponentQuantities.Length > 0 && ent.standardShippingWeight == 0)
                {
                    float sumWeight = 0;

                    foreach (var it in ent.itemComponentQuantities)
                    {
                        var found = listSaved.FirstOrDefault(s => s.sku == it.sku);
                        if (found != null)
                        {
                            sumWeight += found.standardShippingWeight;
                        }

                    }

                    ent.standardShippingWeight = sumWeight;
                }

                 var m = new MainProductDirect();
                     m.Info = ent;
                     mains.Add(m);
            }
             
            return mains;
        }

          public List<MainProductDirect> GetProductsDirectDateAvailable( List<string> IgnoreSkus=null, List<string> ignoreCategories =null, List<string> ignoreSeries=null,bool checkDateAvail=true)
        { 
            DateTime now = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day).AddDays(3);
           
            List<ProductDirect> listSaved = LoadItemsProductDirect();
            //  listSaved = listSaved.FindAll(c => c.ComplexSku == "5450235" );
            #region filter
            foreach (var m in listSaved)
            {
                if (String.IsNullOrEmpty(m.image) )
                {
                    if (m.imageSet != null)
                    {
                        if (m.imageSet.Count() > 0)
                        {
                            if (m.imageSet.Length > 1)
                            {
                                if (m.imageSet[1].Contains("SWATCH-BODY"))
                                {
                                    m.image = m.imageSet[0];
                                }else
                                {
                                    m.image = m.imageSet[1];
                                }
                                
                            }
                            else
                            {
                                m.image = m.imageSet.First();
                            }

                        }else
                        if (m.itemKnockout != null)
                        {
                            m.image = m.itemKnockout;
                        }
                        else
                        {
                          
                            m.statusDescription = "Ignore";
                            continue;
                        }
                    }else if (m.itemKnockout!=null)
                    {
                        m.image = m.itemKnockout;
                    }

                }
                else
                {
                    if (m.image.Contains("NOIMAGEAVAILABLE"))
                    {
                      
                        m.statusDescription = "Ignore";
                        continue;
                    }

                    if (m.image.Contains("noimage.jpg"))
                    {
                   
                        m.statusDescription = "Ignore";
                        continue;
                    }

                   if (m.imageSet.Length > 1)
                    {
                        if (!m.imageSet[1].Contains("SWATCH-BODY"))
                        { 
                            m.image = m.imageSet[1];
                        }

                    }
                }

                if(!String.IsNullOrEmpty( m.defaultNavigableCategory))
                {
                    if (ignoreCategories != null)
                    {
                        foreach (var sIgnore in ignoreCategories)
                        {
                            if (m.defaultNavigableCategory.StartsWith(sIgnore))
                            {
                                m.statusDescription = "Ignore";
                                break;
                            }
                        }
                    }

                }
                if(ignoreSeries!=null)
                {
                    foreach (var sIgnore in ignoreSeries)
                    {
                        if (m.seriesID==sIgnore)
                        {
                            m.statusDescription = "Ignore";
                            break;
                        }
                    }
                }

                if(IgnoreSkus!=null)
                {
                    foreach (var sIgnore in IgnoreSkus)
                    {
                        if (m.sku.StartsWith(sIgnore))
                        {
                            m.statusDescription = "Ignore";
                            break;
                        }
                    }
                }

                if (checkDateAvail)
                {
                    if (m.productAvailabilityInfo != null)
                    {
                        var availInfo = m.productAvailabilityInfo.FirstOrDefault();
                        if (availInfo != null)
                        {
                            if (availInfo.firstDate != null)
                            {
                                if (availInfo.firstDate > now)
                                {
                                    m.statusDescription = "Ignore";
                                }
                            }
                        }
                    }
                }

                if( m.AllPrice!=null && m.AllPrice.basePrice == 0)
                {
                     m.statusDescription = "Ignore";
                }

                
            }

           
            #endregion

             
            List<MainProductDirect> mains = new List<MainProductDirect>();
          
            foreach (var ent in listSaved)
            {
                if (ent.statusDescription == "Ignore")
                {

                    continue;
                }

                if (ent.itemComponentQuantities != null && ent.itemComponentQuantities.Length > 0 && ent.standardShippingWeight == 0)
                {
                   

                    var algo = new Algo();
                    ent.standardShippingWeight = algo.GetWeightsSumBoxes(ent,listSaved);

                    var box = algo.CalculateOptimalSpace(ent, listSaved);

                    ent.standardCartonHeight = box.Height;
                    ent.standardCartonWidth = box.Width;
                    ent.standardCartonDepth = box.Depth;

                    if (  ent.standardShippingWeight==0)
                    {
                          continue;
                    }



                }

                if (ent.standardShippingWeight == 0 )
                {
                    continue;
                }

                 var m = new MainProductDirect();
                     m.Info = ent;
                     mains.Add(m);
            }
             
            return mains;
        }

        public List<MainProductDirect> GetGroupedProductsDirectCustomer(string variant,string customer, List<string> IgnoreSkus=null, List<string> ignoreCategories =null)
        { 
            DateTime now = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day).AddDays(1);

            List<ProductDirect> listSaved = LoadItemsProductDirectCustomer(customer);
          
             bool checkDateAvail = variant == "by3Real"?true:false;
          
            #region filter
            foreach (var m in listSaved)
            {
                if (String.IsNullOrEmpty(m.image) )
                {
                    if (m.imageSet != null)
                    {
                        if (m.imageSet.Count() > 0)
                        {
                            if (m.imageSet.Length > 1)
                            {
                                if (m.imageSet[1].Contains("SWATCH-BODY"))
                                {
                                    m.image = m.imageSet[0];
                                }else
                                {
                                    m.image = m.imageSet[1];
                                }
                                
                            }
                            else
                            {
                                m.image = m.imageSet.First();
                            }

                        }else
                        if (m.itemKnockout != null)
                        {
                            m.image = m.itemKnockout;
                        }
                        else
                        {
                          
                            m.statusDescription = "Ignore";
                            continue;
                        }
                    }else if (m.itemKnockout!=null)
                    {
                        m.image = m.itemKnockout;
                    }

                }
                else
                {
                    if (m.image.Contains("NOIMAGEAVAILABLE"))
                    {
                      
                        m.statusDescription = "Ignore";
                        continue;
                    }

                    if (m.image.Contains("noimage.jpg"))
                    {
                   
                        m.statusDescription = "Ignore";
                        continue;
                    }

                   if (m.imageSet.Length > 1)
                    {
                        if (!m.imageSet[1].Contains("SWATCH-BODY"))
                        { 
                            m.image = m.imageSet[1];
                        }

                    }
                }

                if(!String.IsNullOrEmpty( m.defaultNavigableCategory))
                {
                    if (ignoreCategories != null)
                    {
                        foreach (var sIgnore in ignoreCategories)
                        {
                            if (m.defaultNavigableCategory.StartsWith(sIgnore))
                            {
                                m.statusDescription = "Ignore";
                                break;
                            }
                        }
                    }

                }

                if(IgnoreSkus!=null)
                {
                    foreach (var sIgnore in IgnoreSkus)
                    {
                        if (m.sku.StartsWith(sIgnore))
                        {
                            m.statusDescription = "Ignore";
                            break;
                        }
                    }
                }

                if (checkDateAvail)
                {
                    if (m.productAvailabilityInfo != null)
                    {
                        var availInfo = m.productAvailabilityInfo.FirstOrDefault();
                        if (availInfo != null)
                        {
                            if (availInfo.firstDate != null)
                            {
                                if (availInfo.firstDate > now)
                                {
                                    m.statusDescription = "Ignore";
                                }
                            }
                        }
                    }
                }

            }
            #endregion

             
            List<MainProductDirect> mains = new List<MainProductDirect>();
            FurnitureCommon.ProductDirect prev = null;
            
            int cnt = 0;

            foreach (var ent in listSaved)
            {
                if (ent.statusDescription=="Ignore")
                {

                    continue;
                }

                #region set weight for PKG
                //if (ent.sku.StartsWith("PKG"))
                //{
                //    float sumWeight = 0;

                //    foreach(var it in  ent.itemComponentQuantities)
                //    {
                //        var found = listSaved.FirstOrDefault(s => s.sku == it.sku);
                //        if( found !=null )
                //        {
                //            sumWeight += found.standardShippingWeight;
                //        }

                //    }
                //    ent.standardShippingWeight = sumWeight;
                //    if(sumWeight==0)
                //    {
                //        StateLastBigCommerceUploadUpdateError(ent.sku, "Weight=0").Wait();
                //        continue;//bigcommerce doesn't allow without standardShippingWeight
                //    }
                //}
                #endregion


                if (ent.itemComponentQuantities!=null && ent.itemComponentQuantities.Length>0 && ent.standardShippingWeight==0)
                {
                    float sumWeight = 0;

                    foreach (var it in ent.itemComponentQuantities)
                    {
                        var found = listSaved.FirstOrDefault(s => s.sku == it.sku);
                        if (found != null)
                        {
                            sumWeight += found.standardShippingWeight;
                        }

                    }

                    ent.standardShippingWeight = sumWeight;
                }
                
                Debug.WriteLine(cnt+" of "+ listSaved.Count);
                cnt++;

                bool? conditionCheck = ConditionCheck(variant, ent, prev);

                if (conditionCheck == null) continue;

                if (prev == null)
                {

                    var m = new MainProductDirect();
                    m.Info = ent;
                    m.Entities.Add(ent);
                    mains.Add(m);
                    prev = ent;

                    continue;
                }




                if (conditionCheck == true)
                {
                    var last = mains.Last();
                    if (last.Entities.FirstOrDefault(s => s.sku == ent.sku) == null)
                    {
                        last.Entities.Add(ent);
                    }

                }
                else
                {
                    var m = new MainProductDirect();
                    m.Info = ent;
                    m.Entities.Add(ent);
                    mains.Add(m);
                    prev = ent;
                }
            }
             
            return mains;
        }

        public List<MainProductDirect> GetGroupedProductsDirect(string variant, List<string> IgnoreSkus=null, List<string> ignoreCategories =null)
        { 
            DateTime now = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day).AddDays(1);
           
            List<ProductDirect> listSaved = LoadItemsProductDirect();
          
             bool checkDateAvail = variant == "by3Real"?true:false;
            Dictionary<string,int> reasons = new Dictionary<string, int>();
            reasons.Add("noimage", 0);reasons.Add("noimageavail", 0);reasons.Add("noimage.jpg", 0);
            reasons.Add("catIgnore", 0);  reasons.Add("IgnoreSku", 0);
            reasons.Add("availInfo.firstDate", 0); 


            #region filter
            foreach (var m in listSaved)
            {
                if (String.IsNullOrEmpty(m.image) )
                {
                    if (m.imageSet != null)
                    {
                        if (m.imageSet.Count() > 0)
                        {
                            if (m.imageSet.Length > 1)
                            {
                                if (m.imageSet[1].Contains("SWATCH-BODY"))
                                {
                                    m.image = m.imageSet[0];
                                }else
                                {
                                    m.image = m.imageSet[1];
                                }
                                
                            }
                            else
                            {
                                m.image = m.imageSet.First();
                            }

                        }else
                        if (m.itemKnockout != null)
                        {
                            m.image = m.itemKnockout;
                        }
                        else
                        {
                            reasons["noimage"] = reasons["noimage"] + 1;
                            m.statusDescription = "Ignore";
                            continue;
                        }
                    }else if (m.itemKnockout!=null)
                    {
                        m.image = m.itemKnockout;
                    }

                }
                else
                {
                    if (m.image.Contains("NOIMAGEAVAILABLE"))
                    {
                        reasons["noimageavail"] = reasons["noimageavail"] + 1;
                        m.statusDescription = "Ignore";
                        continue;
                    }

                    if (m.image.Contains("noimage.jpg"))
                    {
                     reasons["noimage.jpg"] = reasons["noimage.jpg"] + 1;
                        m.statusDescription = "Ignore";
                        continue;
                    }

                   if (m.imageSet.Length > 1)
                    {
                        if (!m.imageSet[1].Contains("SWATCH-BODY"))
                        { 
                            m.image = m.imageSet[1];
                        }

                    }
                }

                if(!String.IsNullOrEmpty( m.defaultNavigableCategory))
                {
                    if (ignoreCategories != null)
                    {
                        foreach (var sIgnore in ignoreCategories)
                        {
                            if (m.defaultNavigableCategory.StartsWith(sIgnore))
                            {
                                 reasons["catIgnore"] = reasons["catIgnore"] + 1;
                                m.statusDescription = "Ignore";
                                break;
                            }
                        }
                    }

                }

                if(IgnoreSkus!=null)
                {
                    foreach (var sIgnore in IgnoreSkus)
                    {
                        if (m.sku.StartsWith(sIgnore))
                        {
                             reasons["IgnoreSku"] = reasons["IgnoreSku"] + 1;
                            m.statusDescription = "Ignore";
                            break;
                        }
                    }
                }

                if (checkDateAvail)
                {
                    if (m.productAvailabilityInfo != null)
                    {
                        var availInfo = m.productAvailabilityInfo.FirstOrDefault();
                        if (availInfo != null)
                        {
                            if (availInfo.firstDate != null)
                            {
                                if (availInfo.firstDate > now)
                                {
                                    m.statusDescription = "Ignore";
                                    reasons["availInfo.firstDate"] = reasons["availInfo.firstDate"] + 1;
                                }
                            }
                        }
                    }
                }

            }
            #endregion

             
            List<MainProductDirect> mains = new List<MainProductDirect>();
            FurnitureCommon.ProductDirect prev = null;
            
            int cnt = 0;

            foreach (var ent in listSaved)
            {
                if (ent.statusDescription=="Ignore")
                {

                    continue;
                }

                #region set weight for PKG
                //if (ent.sku.StartsWith("PKG"))
                //{
                //    float sumWeight = 0;

                //    foreach(var it in  ent.itemComponentQuantities)
                //    {
                //        var found = listSaved.FirstOrDefault(s => s.sku == it.sku);
                //        if( found !=null )
                //        {
                //            sumWeight += found.standardShippingWeight;
                //        }

                //    }
                //    ent.standardShippingWeight = sumWeight;
                //    if(sumWeight==0)
                //    {
                //        StateLastBigCommerceUploadUpdateError(ent.sku, "Weight=0").Wait();
                //        continue;//bigcommerce doesn't allow without standardShippingWeight
                //    }
                //}
                #endregion


                if (ent.itemComponentQuantities!=null && ent.itemComponentQuantities.Length>0 && ent.standardShippingWeight==0)
                {
                    float sumWeight = 0;

                    foreach (var it in ent.itemComponentQuantities)
                    {
                        var found = listSaved.FirstOrDefault(s => s.sku == it.sku);
                        if (found != null)
                        {
                            sumWeight += found.standardShippingWeight;
                        }

                    }

                    ent.standardShippingWeight = sumWeight;
                }
                
                Debug.WriteLine(cnt+" of "+ listSaved.Count);
                cnt++;

                bool? conditionCheck = ConditionCheck(variant, ent, prev);

                if (conditionCheck == null) continue;

                if (prev == null)
                {

                    var m = new MainProductDirect();
                    m.Info = ent;
                    m.Entities.Add(ent);
                    mains.Add(m);
                    prev = ent;

                    continue;
                }




                if (conditionCheck == true)
                {
                    var last = mains.Last();
                    if (last.Entities.FirstOrDefault(s => s.sku == ent.sku) == null)
                    {
                        last.Entities.Add(ent);
                    }

                }
                else
                {
                    var m = new MainProductDirect();
                    m.Info = ent;
                    m.Entities.Add(ent);
                    mains.Add(m);
                    prev = ent;
                }
            }
             
            return mains;
        }

        public string ConnectionCheckDatabase()
        {
            try
            {
               

                using (var cn = new Microsoft.Data.SqlClient.SqlConnection(ashleysql))
                {
                    cn.Open();
                    cn.Close();
                }
            }
            catch (Exception ex)
            {
                return "The Master database could not be opened.\r\n" + ex.Message;
            }

            return String.Empty;
        }
        //public  StateDTO GetState(string customer)
        //{
        //    StateDTO state = null;

        //    using (var cn = new SqlConnection(ashleysql))
        //    {
        //        state = cn.ExecuteQuery<StateDTO>("Select top 1 [PageLoadProductAPI],[PageLoadProductDirect],LastBigCommerceUploadSku,LastDirectImportSku,LastApiImportSku    from [State]").FirstOrDefault();

        //    }
        //    return state;
        //}
           public  StateDTO GetState(string customer)
        {
            StateDTO state = null;

            using (var cn = new SqlConnection(ashleysql))
            {
                state = cn.ExecuteQuery<StateDTO>("Select top 1 [PageLoadProductAPI],[PageLoadProductDirect],LastBigCommerceUploadSku,LastDirectImportSku,LastApiImportSku    from [State] where Customer=@Customer",new { Customer = customer }).FirstOrDefault();

            }
            return state;
        }
        public DateTime? GetLastAshelyUpdateDate()
        {
            DateTime? retVal = null;
            using (var cn = new SqlConnection(ashleysql))
            {
                retVal = cn.ExecuteScalar<DateTime>("select top 1 LastUpdate from ProductAvailable order by LastUpdate DESC");

            } 
            return retVal;
        }
        public DateTime? GetLastPkgProductImportedDesc()
        {
            DateTime? retVal = null;
            using (var cn = new SqlConnection(ashleysql))
            { 
                retVal = cn.ExecuteScalar<DateTime>("select top 1 LastUpdateFull from ProductImported  WHERE  sku LIKE 'PKG%' order by [LastUpdateFull] desc");

            }

            if (retVal == null)
            {
                retVal = DateTime.Now.AddDays(daysback);
            }
            return retVal;
        }
        public DateTime? GetLastProductImportedDesc()
        {
            DateTime? retVal = null;
            using (var cn = new SqlConnection(ashleysql))
            {
                retVal = cn.ExecuteScalar<DateTime>("select top 1 LastUpdateFull from ProductImported  WHERE  sku not LIKE 'PKG%' order by [LastUpdateFull] desc");

            }

            if(retVal==null)
            {
                retVal= DateTime.Now.AddDays(daysback);
            }
            return retVal;
        }
        public List<MapCategoryDTO> GetListMapCategoryDTOCustomer(string customer)
        {            
            return GetListMapCategoryDTOCustomerWithMode(customer, "ashley");
        }
        public List<MapCategoryDTO> GetListMapCategoryCoasterDTOCustomer(string customer)
        {
            return GetListMapCategoryDTOCustomerWithMode(customer, "coaster");
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="customer"></param>
        /// <param name="mode">ashley, coaster</param>
        /// <returns></returns>
        public List<MapCategoryDTO> GetListMapCategoryDTOCustomerWithMode(string customer, string mode)
        {
            List<MapCategoryDTO> categoryDTOs = new List<MapCategoryDTO>();
            using (var cn = new SqlConnection(ashleysql))
            {
                IEnumerable<MapCategoryDTO> categories = null;
                if (mode == "ashley")
                {
                    categories = cn.ExecuteQuery<MapCategoryDTO>("SELECT [MapCategoryId], [AshleyCategory], [GregCategory], SubCategoryRules, CheckForSize,Customer FROM [MapCategoryCustomer] where Customer=@Customer ", new { Customer = customer });                    
                }
                if (mode == "coaster")
                {
                    categories = cn.ExecuteQuery<MapCategoryDTO>("SELECT [MapCategoryId], [AshleyCategory], [GregCategory], SubCategoryRules, CheckForSize,Customer FROM [CoasterMapCategory] where Customer=@Customer ", new { Customer = customer });
                }
                if (categories != null)
                {
                    categoryDTOs.AddRange(categories);
                }
            }
            return categoryDTOs;
        }
        public List<MapCategoryDTO> GetListMapCategoryDTO()
        {
            List<MapCategoryDTO> categoryDTOs = new List<MapCategoryDTO>();
            using (var cn = new SqlConnection(ashleysql))
            {
                
                var categories = cn.ExecuteQuery<MapCategoryDTO>("SELECT [MapCategoryId], [AshleyCategory], [GregCategory], SubCategoryRules, CheckForSize FROM [MapCategory] ");
                categoryDTOs.AddRange(categories);
               
            }            
            return categoryDTOs;
        }

         

          public async Task<int> ProductNameCustomUpdate(string sku, string custName )
          {
            List<MapCategoryDTO> categoryDTOs = new List<MapCategoryDTO>();
            
            using (var cn = new SqlConnection(ashleysql))
            {

              return await cn.ExecuteNonQueryAsync("UPDATE ProductImported SET ProductNameCustom=@ProductNameCustom,LastUpdateFull=GetDATE() Where Sku=@Sku; ", new { ProductNameCustom = custName, Sku=sku });

            }
        }
         public async Task<int> ProductNameCustomUpdateCustomer(string sku, string custName,string customer )
          {
            List<MapCategoryDTO> categoryDTOs = new List<MapCategoryDTO>();
            
            using (var cn = new SqlConnection(ashleysql))
            {

              return await cn.ExecuteNonQueryAsync("UPDATE ProductImportedCustomer SET ProductNameCustom=@ProductNameCustom,LastUpdateFull=GetDATE() Where Sku=@Sku and Customer=@Customer; ", new { ProductNameCustom = custName, Sku=sku,Customer=customer });

            }
        }
        public async Task<int> MapCategoryUpdateCustomer(int id, string gregCategory, string rules, string customer,bool CheckForSize=false)
        {
            List<MapCategoryDTO> categoryDTOs = new List<MapCategoryDTO>();
            
            using (var cn = new SqlConnection(ashleysql))
            {

              _= await cn.ExecuteNonQueryAsync("UPDATE MapCategoryCustomer SET GregCategory=@GregCategory, SubCategoryRules=@SubCategoryRules, CheckForSize=@CheckForSize WHERE MapCategoryId=@Id and Customer=@Customer; ", new { GregCategory = gregCategory, Id=id, SubCategoryRules=rules, CheckForSize = CheckForSize,Customer=customer });

              
                return await cn.ExecuteNonQueryAsync("UPDATE ProductImportedCustomer SET CategoryWondersign= null,  LastUpdateFull=GetDATE() where Category = (Select top 1 AshleyCategory from MapCategoryCustomer WHERE MapCategoryId=@Id and Customer=@Customer) ", new {  Id = id,Customer=customer  });

            }            
        }
        public async Task<int> MapCategoryUpdateCustomerCoaster(int id, string gregCategory, string rules, string customer, bool CheckForSize = false)
        {
            List<MapCategoryDTO> categoryDTOs = new List<MapCategoryDTO>();

            using (var cn = new SqlConnection(ashleysql))
            {
                await cn.ExecuteNonQueryAsync("UPDATE CoasterMapCategory SET GregCategory=@GregCategory, SubCategoryRules=@SubCategoryRules, CheckForSize=@CheckForSize WHERE MapCategoryId=@Id and Customer=@Customer; ", new { GregCategory = gregCategory, Id = id, SubCategoryRules = rules, CheckForSize = CheckForSize, Customer = customer });

               return await cn.ExecuteNonQueryAsync("UPDATE CoasterProductImported SET LastUpdate=GetDATE() where Category = (Select top 1 AshleyCategory from CoasterMapCategory WHERE MapCategoryId=@Id) ", new { Id = id });
            }

        }
        public async Task<int> MapCategoryUpdate(int id, string gregCategory, string rules, bool CheckForSize=false)
        {
            List<MapCategoryDTO> categoryDTOs = new List<MapCategoryDTO>();
            
            using (var cn = new SqlConnection(ashleysql))
            {

              _= await cn.ExecuteNonQueryAsync("UPDATE MapCategory SET GregCategory=@GregCategory, SubCategoryRules=@SubCategoryRules, CheckForSize=@CheckForSize WHERE MapCategoryId=@Id; ", new { GregCategory = gregCategory, Id=id, SubCategoryRules=rules, CheckForSize = CheckForSize });

              
                return await cn.ExecuteNonQueryAsync("UPDATE ProductImported SET CategoryWondersign= null,  LastUpdateFull=GetDATE() where Category = (Select top 1 AshleyCategory from MapCategory WHERE MapCategoryId=@Id) ", new {  Id = id });

            }

            
        }

         public int AshleyPwdCustomerUpdate(string ashleyLogin, string ashleyPwd,string customer,string ip)
        {
          
            decimal? result = 0;            
            using (var cn = new SqlConnection(ashleysql))
            {
              result = cn.ExecuteNonQuery("update  AshleyPwdStore SET AshleyLogin=@AshleyLogin,AshleyPwd=@AshleyPwd,Updated=GetDate(),ip=@ip Where LoginUser=@Customer", 
                  new {  AshleyLogin = ashleyLogin,
                      AshleyPwd=ashleyPwd,
                      ip=ip,
                      Customer=customer });
            }

            return result==null?0:Convert.ToInt32(result.Value);
        }

         public int AshleyPwdCustomerGet(string customer)
        {
          
            int? result = 0;            
            using (var cn = new SqlConnection(ashleysql))
            {
              result = cn.ExecuteScalar<int>("SELECT count(*) FROM [AshleyPwdStore]  where LoginUser=@Customer", 
                  new { Customer=customer });
            }

            return result==null?0:Convert.ToInt32(result.Value);
        }

        public List<ShopifyExportProdResult> ShopifyGetProductsCustomer(string customer)
        {
            List<ShopifyExportProdResult> prods = new List<ShopifyExportProdResult>();
            using (var cn = new SqlConnection(ashleysql))
            {
                
                var res  = cn.ExecuteQuery<ShopifyExportProdResult>("SELECT Customer, Sku, SyncId, SyncDate, SyncError,[Url],ComplexSku FROM ShopifyExport WHERE Customer = @Customer", new {Customer=customer });
                 
                if(res.Count()>0)
                {
                    prods.AddRange(res);
                }

                
            }

            return prods;
        }
        public int ShopifyProductCustomerDelete(string customer,string sku)
        {
            //[Sku]       ,[SyncId]       ,[SyncDate]       ,[Customer]       ,[SyncError]

         
           int result = 0;            
            using (var cn = new SqlConnection(ashleysql))
            {
                result = cn.ExecuteNonQuery("Delete ShopifyExport Where [Customer] = @Customer and [Sku] = @Sku;", new {Customer=customer, Sku=sku});
            }

            return result;
        }
        public int ShopifyProductCustomerInsert(string customer,string sku,long? syncId, DateTime? syncDate,string url,string complexSku,string syncError=null)
        {
            //[Sku]       ,[SyncId]       ,[SyncDate]       ,[Customer]       ,[SyncError]

          
           int result = 0;            
            using (var cn = new SqlConnection(ashleysql))
            { 
                    result = cn.ExecuteNonQuery("INSERT ShopifyExport(Customer,[Sku],[SyncId],[SyncDate],[SyncError],Url,ComplexSku) " +
                        "values(@Customer,@Sku, @SyncId,@SyncDate,@SyncError,@Url,@ComplexSku);", new { Customer = customer, 
                            Sku = sku, SyncId = syncId, SyncDate = syncDate, SyncError = syncError, Url=url,ComplexSku=complexSku });
               
            }

            return result;
        }
        public int ShopifyProductCustomerUpdateOrInsert(string customer,string sku,decimal syncId, DateTime? syncDate,string url,string complexSku,string syncError=null)
        {
            //[Sku]       ,[SyncId]       ,[SyncDate]       ,[Customer]       ,[SyncError]

          
           int result = 0;            
            using (var cn = new SqlConnection(ashleysql))
            {
                
                result = cn.ExecuteNonQuery("UPDATE ShopifyExport SET [Customer] = @Customer, [SyncId] = @SyncId, [SyncDate] = @SyncDate, [SyncError] = @SyncError ,Url=@Url, ComplexSku=@ComplexSku " +
                          "WHERE [Sku] = @Sku;", new {Customer=customer, Sku=sku, SyncId=syncId, SyncDate=syncDate, SyncError=syncError, Url=url,ComplexSku=complexSku });
                if (result == 0)
                {
                    result = cn.ExecuteNonQuery("INSERT ShopifyExport(Customer,[Sku],[SyncId],[SyncDate],[SyncError],Url,ComplexSku) " +
                        "values(@Customer,@Sku, @SyncId,@SyncDate,@SyncError,@Url,@ComplexSku);", new { Customer = customer, Sku = sku, SyncId = syncId, SyncDate = syncDate, Url=url, SyncError = syncError,ComplexSku=complexSku });
                }
            }

            return result;
        }
         public int MapCategoryInsertCustomer(string ashleyCategory,string newCategory, string rules,string customer)
        {
            List<MapCategoryDTO> categoryDTOs = new List<MapCategoryDTO>();
            decimal? result = 0;            
            using (var cn = new SqlConnection(ashleysql))
            {
              result = cn.ExecuteScalar<decimal?>("INSERT MapCategoryCustomer(AshleyCategory,GregCategory,SubCategoryRules,Customer) values(@AshleyCategory,@Category, @SubCategoryRules,@Customer);select @@IDENTITY;", new {  Category = newCategory,AshleyCategory=ashleyCategory, SubCategoryRules=rules,Customer=customer });
            }

            return result==null?0:Convert.ToInt32(result.Value);
        }


        public int MapCategoryInsert(string ashleyCategory,string newCategory, string rules)
        {
            List<MapCategoryDTO> categoryDTOs = new List<MapCategoryDTO>();
            decimal? result = 0;            
            using (var cn = new SqlConnection(ashleysql))
            {
              result = cn.ExecuteScalar<decimal?>("INSERT MapCategory(AshleyCategory,GregCategory,SubCategoryRules) values(@AshleyCategory,@Category, @SubCategoryRules);select @@IDENTITY;", new {  Category = newCategory,AshleyCategory=ashleyCategory, SubCategoryRules=rules });
            }

            return result==null?0:Convert.ToInt32(result.Value);
        }
          public int MapCoasterCategoryInsertCustomer(string ashleyCategory,string newCategory, string rules,string customer)
        {
            List<MapCategoryDTO> categoryDTOs = new List<MapCategoryDTO>();
            decimal? result = 0;            
            using (var cn = new SqlConnection(ashleysql))
            {
              result = cn.ExecuteScalar<decimal?>("INSERT CoasterMapCategory(AshleyCategory,GregCategory,SubCategoryRules,Customer) values(@AshleyCategory,@Category, @SubCategoryRules,@Customer);select @@IDENTITY;", new {  Category = newCategory,AshleyCategory=ashleyCategory, SubCategoryRules=rules,Customer=customer });
            }

            return result==null?0:Convert.ToInt32(result.Value);
        }

        public async Task<int> MapCategoryInsertAsync(string ashleyCategory,string newCategory, string rules)
        {
            List<MapCategoryDTO> categoryDTOs = new List<MapCategoryDTO>();
            decimal? result = 0;            
            using (var cn = new SqlConnection(ashleysql))
            {
              result = await cn.ExecuteScalarAsync<decimal?>("INSERT MapCategory(AshleyCategory,GregCategory,SubCategoryRules) values(@AshleyCategory,@Category, @SubCategoryRules);select @@IDENTITY;", new { Category = newCategory,AshleyCategory=ashleyCategory, SubCategoryRules=rules });
            }
            
          return result==null?0:Convert.ToInt32(result.Value);
        }
        public List<CategoryDTO> GetListCategoriesDirectCustomer(string customer)
        {
            List<CategoryDTO> categoryDTOs = new List<CategoryDTO>();
      
            using (var cn = new SqlConnection(ashleysql))
            {
                  var categories = cn.ExecuteQuery<CategoryDTO>("Select Distinct [CategoryWondersign] As CategoryName," +
                      " Category as CategoryAshley  from ProductImportedCustomer where (not CategoryWondersign is null) and Customer=@Customer   order by 1",
                      new { Customer=customer });
                
                
                if (categories != null)
                {
                    foreach(var c in categories)
                    {
                        if(c != null && !String.IsNullOrEmpty(c.CategoryName))
                        {
                            c.CategoryName = c.CategoryName.Replace("\n", ""); //"Direct to your Door-Bedroom;Bedroom-Beds;\n\n\n"
                            if (c.CategoryName.Contains(';'))
                            {
                                    var arcs = c.CategoryName.TrimEnd(';').Split(';');

                                    foreach(var cc in arcs)
                                    {

                                    categoryDTOs.Add(new CategoryDTO() { CategoryName=cc });

                                    }   
                            }else
                            {
                                categoryDTOs.Add(c);
                            }
                        }
                    }
                    
                }
            }
            return categoryDTOs;
        }
        public List<CategoryDTO> GetListCategoriesDirect()
        {
            List<CategoryDTO> categoryDTOs = new List<CategoryDTO>();
         //   int cnt = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
                  var categories = cn.ExecuteQuery<CategoryDTO>("Select Distinct [CategoryWondersign] As CategoryName, Category as CategoryAshley  from ProductImported where not CategoryWondersign is null    order by 1");
                //var categories = cn.ExecuteQuery<CategoryDTO>("Select Distinct [Category] As CategoryName, Category as CategoryAshley  from ProductImported order by 1");
                
                if (categories != null)
                {
                    foreach(var c in categories)
                    {
                        if(c != null && !String.IsNullOrEmpty(c.CategoryName))
                        {
                            c.CategoryName = c.CategoryName.Replace("\n", ""); //"Direct to your Door-Bedroom;Bedroom-Beds;\n\n\n"
                            if (c.CategoryName.Contains(';'))
                            {
                                    var arcs = c.CategoryName.TrimEnd(';').Split(';');

                                    foreach(var cc in arcs)
                                    {

                                    categoryDTOs.Add(new CategoryDTO() { CategoryName=cc });

                                    }   
                            }else
                            {
                                categoryDTOs.Add(c);
                            }
                        }
                    }
                    
                }
            }
            return categoryDTOs;
        }
        public async Task<List<DicStringString>> GetErrorStatistics()
        {
            string sql = "SELECT  'No Images' as [Key],COUNT(*) as [Value]  FROM [ProductImported]  where SyncError is not null   and SyncError like 'HttpStatus:400%' ";
            sql += "\r\n union  SELECT 'Duplicate name' as [Key],COUNT(*)  as [Value] FROM [ProductImported]  where SyncError is not null  and SyncError  like 'HttpStatus:409 The product name is a duplicate%' ";
            sql += "\r\n union  SELECT 'Variant problems' as [Key],COUNT(*) as [Value]  FROM [ProductImported]  where SyncError is not null  and SyncError not like 'HttpStatus:400%'  and SyncError not  like 'HttpStatus:409 The product name is a duplicate%' and ( SyncError    like 'HttpStatus:409 A variant%' or  SyncError    like 'HttpStatus:422 An option%' or SyncError like 'HttpStatus:422 The option label%')";
            sql += "\r\n union  SELECT 'Video problems' as [Key],COUNT(*) as [Value]   FROM [ProductImported]   where SyncError is not null   and SyncError not like 'HttpStatus:400%'   and SyncError not  like 'HttpStatus:409 The product name is a duplicate%'  and SyncError not  like 'HttpStatus:409 Variant%' and  SyncError not  like 'HttpStatus:409 A variant%'  and SyncError like 'HttpStatus:409 Video%' ";
            sql += "\r\n union  SELECT 'Sort_order missing field' as [Key],COUNT(*) as [Value]   FROM [ProductImported]   where SyncError is not null   and SyncError not like 'HttpStatus:400%'   and SyncError not  like 'HttpStatus:409 The product name is a duplicate%'  and SyncError not  like 'HttpStatus:409 Variant%' and  SyncError not  like 'HttpStatus:409 A variant%' and SyncError not  like 'HttpStatus:409 Video%'   and SyncError     like '%sort_order, Please provide a sort_order.%' ";
            sql += "\r\n union  SELECT 'Weight missing field'  as [Key],COUNT(*) as [Value]  FROM [ProductImported]  where SyncError is not null  and SyncError not like 'HttpStatus:400%'  and SyncError not  like 'HttpStatus:409 The product name is a duplicate%' and SyncError not  like 'HttpStatus:409 Variant%' and  SyncError not  like 'HttpStatus:409 A variant%' and SyncError not  like 'HttpStatus:409 Video%'  and SyncError  not   like '%sort_order, Please provide a sort_order.%' and SyncError     like '%weight, Please provide%' ";
            sql += "\r\n union  SELECT 'BigCommerce Server error'  as [Key],COUNT(*) as [Value]  FROM [ProductImported]  where SyncError is not null  and SyncError not like 'HttpStatus:400%'  and SyncError not  like 'HttpStatus:409 The product name is a duplicate%'  and SyncError not  like 'HttpStatus:409 Variant%' and  SyncError not  like 'HttpStatus:409 A variant%' and SyncError not  like 'HttpStatus:409 Video%'  and SyncError  not   like '%sort_order, Please provide a sort_order.%' and SyncError  not   like '%weight, Please provide%'  and SyncError     like 'HttpStatus:500 The remote server returned an error: (500) Internal Server Error.%' ";
            sql += "\r\n union  SELECT 'Error on our side null values'  as [Key],COUNT(*) as [Value]  FROM [ProductImported]  where SyncError is not null  and SyncError not like 'HttpStatus:400%'  and SyncError not  like 'HttpStatus:409 The product name is a duplicate%' and SyncError not  like 'HttpStatus:409 Variant%' and  SyncError not  like 'HttpStatus:409 A variant%' and SyncError not  like 'HttpStatus:409 Video%' and SyncError  not   like '%sort_order, Please provide a sort_order.%' and SyncError  not   like '%weight, Please provide%' and SyncError  not   like 'HttpStatus:500 The remote server returned an error: (500) Internal Server Error.%' and SyncError    like 'Object reference not set to an instance of an object.%' ";
            sql += "\r\n union  SELECT 'Other error'  as [Key],COUNT(*)  as [Value] FROM [ProductImported]  where SyncError is not null  and SyncError not like 'HttpStatus:400%'  and SyncError not  like 'HttpStatus:409 The product name is a duplicate%' and SyncError not  like 'HttpStatus:409 Variant%' and  SyncError not  like 'HttpStatus:409 A variant%' and SyncError not  like 'HttpStatus:409 Video%' and SyncError  not   like '%sort_order, Please provide a sort_order.%' and SyncError  not   like '%weight, Please provide%' and SyncError  not   like 'HttpStatus:500 The remote server returned an error: (500) Internal Server Error.%' and SyncError  not  like 'Object reference not set to an instance of an object.%' ";
            sql += "\r\n union  SELECT 'Out of Stock'  as [Key],count(*) as [Value] FROM ProductImported p where p.Status in ('C','N') and Category not like 'Component%'  and (Select top 1  IsOutOfStock from ProductAvailable  Where sku=p.Sku order by LastUpdate desc)=1 ";
            sql += "\r\n union  SELECT 'In stock '  as [Key],count(*)  as [Value] FROM ProductImported p where p.Status in ('C','N') and Category not like 'Component%' and (Select top 1  IsOutOfStock from ProductAvailable Where sku=p.Sku order by LastUpdate desc)=0 ";

           
            using (var cn = new SqlConnection(ashleysql))
            {
               var results = (await cn.ExecuteQueryAsync<DicStringString>(sql)).ToList();   
                
               return results;
            }
       
        }
        public List<BrandDTO> GetBrandsListDirect()
        {
            List<BrandDTO> brands = new List<BrandDTO>();
            using (var cn = new SqlConnection(ashleysql))
            {
                brands = cn.ExecuteQuery<BrandDTO>("Select Distinct BrandName from ProductImported ").ToList<BrandDTO>();                
            }
            return brands;
        }

         public List<BrandDTO> GetBrandsListDirectCustomer(string customer)
        {
            List<BrandDTO> brands = new List<BrandDTO>();
            using (var cn = new SqlConnection(ashleysql))
            {
                brands = cn.ExecuteQuery<BrandDTO>("Select Distinct BrandName from ProductImportedCustomer Where Customer=@Customer ",new { Customer = customer}).ToList<BrandDTO>();                
            }
            return brands;
        }

        public List<CategoryDTO> GetHierarchyCategoriesDirectVer2Plan(List<CategoryDTO> list, CategoryDTO hc)
        {

           
            if (hc.Childs == null) return list;
             
            foreach(var c in hc.Childs)
            {
                if(list.FirstOrDefault(cc=>cc.CategoryId==c.CategoryId)==null)
                {
                    list.Add(new CategoryDTO() { CategoryName=c.CategoryName,CategoryLeveledName=c.CategoryLeveledName,  ParentId=c.ParentId,CategoryId=c.CategoryId });
                }

                list = GetHierarchyCategoriesDirectVer2Plan(list, c);
            }

            return list;            

        }
         public List<CategoryDTO> GetHierarchyCategoriesDirectVer2(List<string> ignoreCats=null)
        {
            var catsDTOs = GetListCategoriesDirect();
            
            List<CategoryDTO> cats = new List<CategoryDTO>();
            int i = 0;
            foreach (var s in catsDTOs)
            {
                if( s.CategoryName== null )
                {
                    continue;
                }

                if (ignoreCats != null)
                {
                    bool bIgnore = false;
                    foreach (var catIgnore in ignoreCats)
                    {
                        if (s.CategoryAshley != null)
                        {
                            if (s.CategoryAshley.StartsWith(catIgnore))
                            {
                                bIgnore = true;
                                break;
                            }
                        }
                    }
                    if (bIgnore) continue;
                }

                var catArray = s.CategoryName.Split('-');

                var r = cats.FirstOrDefault(cc => cc.CategoryName == catArray[0].Trim());
                if (r == null)
                {
                    r = new CategoryDTO() { CategoryName = catArray[0].Trim(), CategoryId=i++, CategoryLeveledName= catArray[0].Trim(), Childs = new List<CategoryDTO>() };
                    cats.Add(r);
                }

                if (catArray.Length > 1)
                {
   
                    var r1 = r.Childs.FirstOrDefault(c1 => c1.CategoryName == catArray[1].Trim());
                    if (r1 == null)
                    {
                        r1 = new CategoryDTO() { CategoryName = catArray[1].Trim(),CategoryId=i++,CategoryLeveledName= r.CategoryLeveledName+"-"+catArray[1].Trim(), ParentId =r.CategoryId, Childs = new List<CategoryDTO>() };
                        r.Childs.Add(r1);
                    }

                    if (catArray.Length > 2)
                    {
                        var r2 = r1.Childs.FirstOrDefault(c2 => c2.CategoryName == catArray[2].Trim());
                        if (r2 == null)
                        {
                            r2 = new CategoryDTO() { CategoryName = catArray[2].Trim(),CategoryId=i++, CategoryLeveledName = r1.CategoryLeveledName + "-" + catArray[2].Trim(), ParentId =r1.CategoryId, Childs = new List<CategoryDTO>() };
                            r1.Childs.Add(r2);
                        }

                        if (catArray.Length > 3)
                        {
                            var r3 = r2.Childs.FirstOrDefault(c3 => c3.CategoryName == catArray[3].Trim());
                            if (r3 == null)
                            {
                                r3 = new CategoryDTO() { CategoryName = catArray[3].Trim(), CategoryId=i++, CategoryLeveledName = r2.CategoryLeveledName + "-" + catArray[3].Trim(), ParentId = r2.CategoryId };
                                r2.Childs.Add(r3);
                            }

                            if (catArray.Length > 4)
                            {
                                var r4 = r3.Childs.FirstOrDefault(c4 => c4.CategoryName == catArray[4].Trim());
                                if (r4 == null)
                                {
                                    r4 = new CategoryDTO() { CategoryName = catArray[4].Trim(), CategoryId = i++, CategoryLeveledName = r3.CategoryLeveledName + "-" + catArray[4].Trim(), ParentId = r3.CategoryId };
                                    r3.Childs.Add(r4);
                                }

                                if (catArray.Length > 5)
                                {
                                    var r5 = r4.Childs.FirstOrDefault(c5 => c5.CategoryName == catArray[5].Trim());
                                    if (r5 == null)
                                    {
                                        r5 = new CategoryDTO() { CategoryName = catArray[5].Trim(), CategoryId = i++, CategoryLeveledName = r4.CategoryLeveledName + "-" + catArray[5].Trim(), ParentId = r4.CategoryId };
                                        r4.Childs.Add(r5);
                                    }

                                }
                            }
                        }
                    }
                }
            }

            return cats;
        }

        public List<CategoryDTO> GetHierarchyCategoriesDirectVer2Customer(string customer,List<string> ignoreCats=null)
        {
            var catsDTOs = GetListCategoriesDirectCustomer(customer);
            
            List<CategoryDTO> cats = new List<CategoryDTO>();
            int i = 0;
            foreach (var s in catsDTOs)
            {
                if( s.CategoryName== null )
                {
                    continue;
                }

                if (ignoreCats != null)
                {
                    bool bIgnore = false;
                    foreach (var catIgnore in ignoreCats)
                    {
                        if (s.CategoryAshley != null)
                        {
                            if (s.CategoryAshley.StartsWith(catIgnore))
                            {
                                bIgnore = true;
                                break;
                            }
                        }
                    }
                    if (bIgnore) continue;
                }

                var catArray = s.CategoryName.Split('-');

                var r = cats.FirstOrDefault(cc => cc.CategoryName == catArray[0].Trim());
                if (r == null)
                {
                    r = new CategoryDTO() { CategoryName = catArray[0].Trim(), CategoryId=i++, CategoryLeveledName= catArray[0].Trim(), Childs = new List<CategoryDTO>() };
                    cats.Add(r);
                }

                if (catArray.Length > 1)
                {
   
                    var r1 = r.Childs.FirstOrDefault(c1 => c1.CategoryName == catArray[1].Trim());
                    if (r1 == null)
                    {
                        r1 = new CategoryDTO() { CategoryName = catArray[1].Trim(),CategoryId=i++,CategoryLeveledName= r.CategoryLeveledName+"-"+catArray[1].Trim(), ParentId =r.CategoryId, Childs = new List<CategoryDTO>() };
                        r.Childs.Add(r1);
                    }

                    if (catArray.Length > 2)
                    {
                        var r2 = r1.Childs.FirstOrDefault(c2 => c2.CategoryName == catArray[2].Trim());
                        if (r2 == null)
                        {
                            r2 = new CategoryDTO() { CategoryName = catArray[2].Trim(),CategoryId=i++, CategoryLeveledName = r1.CategoryLeveledName + "-" + catArray[2].Trim(), ParentId =r1.CategoryId, Childs = new List<CategoryDTO>() };
                            r1.Childs.Add(r2);
                        }

                        if (catArray.Length > 3)
                        {
                            var r3 = r2.Childs.FirstOrDefault(c3 => c3.CategoryName == catArray[3].Trim());
                            if (r3 == null)
                            {
                                r3 = new CategoryDTO() { CategoryName = catArray[3].Trim(), CategoryId=i++, CategoryLeveledName = r2.CategoryLeveledName + "-" + catArray[3].Trim(), ParentId = r2.CategoryId };
                                r2.Childs.Add(r3);
                            }

                            if (catArray.Length > 4)
                            {
                                var r4 = r3.Childs.FirstOrDefault(c4 => c4.CategoryName == catArray[4].Trim());
                                if (r4 == null)
                                {
                                    r4 = new CategoryDTO() { CategoryName = catArray[4].Trim(), CategoryId = i++, CategoryLeveledName = r3.CategoryLeveledName + "-" + catArray[4].Trim(), ParentId = r3.CategoryId };
                                    r3.Childs.Add(r4);
                                }

                                if (catArray.Length > 5)
                                {
                                    var r5 = r4.Childs.FirstOrDefault(c5 => c5.CategoryName == catArray[5].Trim());
                                    if (r5 == null)
                                    {
                                        r5 = new CategoryDTO() { CategoryName = catArray[5].Trim(), CategoryId = i++, CategoryLeveledName = r4.CategoryLeveledName + "-" + catArray[5].Trim(), ParentId = r4.CategoryId };
                                        r4.Childs.Add(r5);
                                    }

                                }
                            }
                        }
                    }
                }
            }

            return cats;
        }

        public List<ColorSwatchURL> GetAllColorsFromProductImported()
        {
            var dictColors = new Dictionary<string, ColorSwatchURL>();
            using (var cn = new SqlConnection(ashleysql))
            {
                List<string> listOfJson = cn.ExecuteQuery<string>("Select FullData from ProductImported WHERE not sku LIKE 'PKG%' ").ToList();

                if (listOfJson != null && listOfJson.Count>0)
                {
                    foreach(var json in listOfJson)
                    {
                        if (!string.IsNullOrEmpty(json))
                        {
                            var jsonObject = Newtonsoft.Json.Linq.JObject.Parse(json);
                            var color = jsonObject["color"] + "";
                            var swatch = jsonObject["itemColorSwatch"] + "";
                            if (!string.IsNullOrEmpty(color))
                            {
                                if (!dictColors.ContainsKey(color))
                                {                                    
                                    dictColors.Add(color, new ColorSwatchURL() { Color = color, SwatchURL = swatch, HexColor = FurnitureCommon.Utils.HexColor(color)});
                                }
                                else
                                {
                                    var oldColor = dictColors[color];
                                    if(oldColor.SwatchURL == "" && swatch != "")
                                    {
                                        oldColor.SwatchURL = swatch;
                                    }
                                }
                            }
                        }
                    }
                }
            }

            return dictColors.Values.ToList();
        }
        
        public double RoundDownToNintyNine(double number)
        {
            if (number < 1) 
            {
                return 0.99;
            }           
            
            if (number < 100)
            {
                double intPart = Math.Truncate(number);
                double floatPart = number - intPart;
                if (floatPart < 0.5)
                {
                    return (intPart - 1) + 0.99;
                }
                else
                {
                    return intPart + 0.99;
                }
            }
            else
            {
                double tenPart = Math.Truncate(number / 10) * 10;
                double dozenPart = number - tenPart;
                if (dozenPart < 5)
                {
                    return (tenPart - 10) + 9.99;
                }
                else
                {
                    return tenPart + 9.99;
                }
            }
        }

        public void AutomapCategoriesToWondersignCategories()
        {
            throw new Exception("Not implemented");
            //var sql = @"
            //            UPDATE ProductImported  SET 
            //            CategoryWondersign = '';

            //            UPDATE ProductImported  SET 
            //            CategoryWondersign = (select Category from WonderProd1 where WonderProd1.sku = ProductImported.Sku);

            //            UPDATE ProductImported  SET 
            //            CategoryWondersign = (SElECT top 1 WonderProd1.Category from WonderProd1 where WonderProd1.sku = SUBSTRING(ProductImported.ComplexSku,0, CHARINDEX ('/', ProductImported.ComplexSku)) )
            //            where CategoryWondersign = '' OR CategoryWondersign is null;

            //            UPDATE ProductImported  SET 
            //            CategoryWondersign = (SELECT top 1 p.CategoryWondersign from ProductImported p where p.Category = ProductImported.category and p.CategoryWondersign<>'' and not p.CategoryWondersign is null)
            //            where CategoryWondersign = '' OR CategoryWondersign is null;

            //            UPDATE ProductImported  SET 
            //            CategoryWondersign = Category WHERE
            //            (ProductImported.CategoryWondersign = '' OR ProductImported.CategoryWondersign is NULL)
            //            and (ProductImported.Category LIKE 'Furniture - %'  OR ProductImported.Category='Furniture');

            //            UPDATE ProductImported  SET 
            //            CategoryWondersign = (select top 1 category from WonderProd1 where category LIKE '%mattres%')
            //             WHERE
            //            (ProductImported.CategoryWondersign = '' OR ProductImported.CategoryWondersign is NULL)
            //            and Category Like '%mattres%';

            //            UPDATE ProductImported  SET 
            //            CategoryWondersign = 'Furniture > Kids & Teens > Beds > Bunk Beds & Loft Beds'
            //             WHERE
            //            (ProductImported.CategoryWondersign = '' OR ProductImported.CategoryWondersign is NULL)
            //            and Category = 'Kids - Furniture - Bunk Beds';

            //            UPDATE ProductImported  SET 
            //            CategoryWondersign = '' where CategoryWondersign is null;
    
            //            UPDATE ProductImported SET CategoryWondersign = Replace(CategoryWondersign, '>', '-');
    
            //            UPDATE ProductImported SET CategoryWondersign = Category
            //            where CategoryWondersign = '' OR CategoryWondersign is null;
                        
            //            UPDATE ProductImported
            //            SET ProductImported.categoryWondersign = SUBSTRING(ProductImported.categoryWondersign,13, Len(ProductImported.categoryWondersign)-13 +1) 
            //            WHERE (ProductImported.categoryWondersign LIKE 'Furniture - %');

            //";
            //using (var cn = new SqlConnection(ashleysql))
            //{
            //    await cn.ExecuteNonQueryAsync(sql);
            //}
        }

        private string checkAndCleanSeriaInSKU(string componentSku, string oldSeria)
        {
            string returnValue = componentSku;
            if (componentSku.StartsWith(oldSeria) && componentSku.Length > oldSeria.Length)
            {
                returnValue = componentSku.Substring(oldSeria.Length);//* - 1);
                if (returnValue.StartsWith("-")) returnValue = returnValue.Substring(1);
                if (returnValue.StartsWith("/")) returnValue = returnValue.Substring(1);
            }
            return returnValue;
        }
        
        public ComplexSkuAndName GetComplexSkuAndNameByProductData(List<ProductDirect> products, ProductDirect product)
        {
            var simpleReturn = new ComplexSkuAndName() { ComplexSKU = product.sku, ProductName = product.ProductName, Products = new List<ProductDirect>() };


            if(product.itemComponentQuantities!=null && product.itemComponentQuantities.Length > 0)
            {
                string sku = "";
                string newProductName = "";
                string oldSeria = "";
                
                foreach (var component in product.itemComponentQuantities)
                {
                    var componentProductDirect = products.FirstOrDefault(x => x.sku == component.sku);

                    if(componentProductDirect == null)
                    {
                        simpleReturn.Error = "Not found component product sku:" + component.sku;
                        return simpleReturn;
                    }

                    string skuForAdding = "";
                    string componentSku = component.sku;

                    if (componentProductDirect.itemComponentQuantities != null && componentProductDirect.itemComponentQuantities.Length > 0)
                    {
                        var seriaComplex = "";
                        var componentComplexSku = "";
                        var componentFriendlyDescription = "";
                        if (string.IsNullOrEmpty(componentProductDirect.ComplexSku))
                        {
                            var complexValue = GetComplexSkuAndNameByProductData(products, componentProductDirect);
                            if (!string.IsNullOrEmpty(complexValue.ComplexSKU))
                            {
                                //componentProductDirect.ComplexSku = complexValue.ComplexSKU;
                                //componentProductDirect.friendlyDescription = complexValue.ProductName;
                                componentComplexSku = complexValue.ComplexSKU;
                                componentFriendlyDescription = complexValue.ProductName;
                                seriaComplex = complexValue.SeriaId;
                            }
                            else
                            {
                                //componentProductDirect.ComplexSku = componentProductDirect.sku;
                                componentComplexSku = componentProductDirect.sku;
                                componentFriendlyDescription = componentProductDirect.friendlyDescription;
                            }
                            simpleReturn.Products.AddRange(complexValue.Products);
                        }                        
                        
                        sku += checkAndCleanSeriaInSKU(componentComplexSku, oldSeria) + "/";
                        newProductName = newProductName + componentFriendlyDescription + ", ";
                        if (!string.IsNullOrEmpty(seriaComplex))
                        {
                            oldSeria = seriaComplex;
                        }
                        continue;
                    }
                    
                    if (oldSeria != componentProductDirect.seriesID)
                    {
                        oldSeria = componentProductDirect.seriesID;
                        if (componentSku.StartsWith(componentProductDirect.seriesID))
                        {
                            sku += oldSeria + "/";
                        }
                    }
                    skuForAdding = checkAndCleanSeriaInSKU(componentSku, oldSeria);
                    
                    int qnty;
                    if (Int32.TryParse(component.quantity, out qnty) && qnty > 1)
                    {
                        sku += skuForAdding + "("+ qnty + ")" + "/";
                    }
                    else
                    {
                        sku += skuForAdding + "/";
                    }                   
                                        
                    if (!string.IsNullOrEmpty(componentProductDirect.friendlyDescription))
                    {
                        newProductName = newProductName+ componentProductDirect.friendlyDescription +((qnty>1)?(" (set of "+qnty+")"):"") + ", ";
                        newProductName = Regex.Replace(newProductName, @"\(\d+\/CN\)", "");  
                    }
                    simpleReturn.Products.Add(componentProductDirect);
                }
                if (sku.EndsWith("/"))
                {
                    sku = sku.Substring(0, sku.Length - 1);
                }
                if (newProductName.EndsWith(", "))
                {
                    newProductName = newProductName.Substring(0, newProductName.Length - 2);
                }
                if (!string.IsNullOrEmpty(sku))
                {
                    simpleReturn.ComplexSKU = sku;
                    simpleReturn.ProductName = newProductName;
                    simpleReturn.SeriaId = oldSeria;
                }
            }

            return simpleReturn;
        }

       public ComplexSkuAndName GetComplexSkuAndNameByProductDataPackage(List<ProductDirect> products, ProductDirect product)
        {
            var simpleReturn = new ComplexSkuAndName() { ComplexSKU = product.sku, ProductName = product.ProductName, Products = new List<ProductDirect>() };


            if(product.packageItemQuantityList!=null && product.packageItemQuantityList.Length > 0)
            {
                string sku = "";
                string newProductName = "";
                string oldSeria = "";


                List<Include> includes = new List<Include>();
                foreach(var comp in product.packageItemQuantityList.OrderBy(c=>c.type))
                {
                    if (comp.type == "Kit")
                    {
                        foreach(var inc in comp.includes)
                        {
                            includes.Add(new Include() { sku = inc.sku, quantity = inc.quantity, type = inc.type });
                        }
                    }
                    else
                        includes.Add(new Include() { sku = comp.sku, quantity = comp.quantity, type = comp.type });
                }
                
                foreach (var comp in product.itemComponentQuantities.OrderBy(c => c.type))
                {
                      

                }


                foreach (var component in includes)
                {
                    var componentProductDirect = products.FirstOrDefault(x => x.sku == component.sku);


                    if(componentProductDirect == null)
                    {
                        simpleReturn.Error = "Not found component product sku:" + component.sku;
                        return simpleReturn;
                    }

                    string skuForAdding = "";
                    string componentSku = component.sku;

                    if (componentProductDirect.packageItemQuantityList != null && componentProductDirect.packageItemQuantityList.Length > 0)
                    {
                        var seriaComplex = "";
                        var componentComplexSku = "";
                        var componentFriendlyDescription = "";
                        if (string.IsNullOrEmpty(componentProductDirect.ComplexSku))
                        {
                            var complexValue = GetComplexSkuAndNameByProductDataPackage(products, componentProductDirect);
                            if (!string.IsNullOrEmpty(complexValue.ComplexSKU))
                            {
                                
                                componentComplexSku = complexValue.ComplexSKU;
                                componentFriendlyDescription = complexValue.ProductName;
                                seriaComplex = complexValue.SeriaId;
                            }
                            else
                            {
                                //componentProductDirect.ComplexSku = componentProductDirect.sku;
                                componentComplexSku = componentProductDirect.sku;
                                componentFriendlyDescription = componentProductDirect.friendlyDescription;
                            }
                            simpleReturn.Products.AddRange(complexValue.Products);
                        }                        
                        
                        sku += checkAndCleanSeriaInSKU(componentComplexSku, oldSeria) + "/";
                        newProductName = newProductName + componentFriendlyDescription + ", ";
                        if (!string.IsNullOrEmpty(seriaComplex))
                        {
                            oldSeria = seriaComplex;
                        }
                        continue;
                    }
                    
                    if (oldSeria != componentProductDirect.seriesID)
                    {
                        oldSeria = componentProductDirect.seriesID;
                        if (componentSku.StartsWith(componentProductDirect.seriesID))
                        {
                            sku += oldSeria + "/";
                        }
                    }
                    skuForAdding = checkAndCleanSeriaInSKU(componentSku, oldSeria);
                    
                   
                    if ( component.quantity  > 1)
                    {
                        sku += skuForAdding + "("+ component.quantity  + ")" + "/";
                    }
                    else
                    {
                        sku += skuForAdding + "/";
                    }                   
                                        
                    if (!string.IsNullOrEmpty(componentProductDirect.friendlyDescription))
                    {
                        newProductName = newProductName+ componentProductDirect.friendlyDescription +((component.quantity>1)?(" (set of "+component.quantity+")"):"") + ", ";
                        newProductName = Regex.Replace(newProductName, @"\(\d+\/CN\)", "");  
                    }
                    simpleReturn.Products.Add(componentProductDirect);
                }
                if (sku.EndsWith("/"))
                {
                    sku = sku.Substring(0, sku.Length - 1);
                }
                if (newProductName.EndsWith(", "))
                {
                    newProductName = newProductName.Substring(0, newProductName.Length - 2);
                }
                if (!string.IsNullOrEmpty(sku))
                {
                    simpleReturn.ComplexSKU = sku;
                    simpleReturn.ProductName = newProductName;
                    simpleReturn.SeriaId = oldSeria;
                }
            }

            return simpleReturn;
        }

        public ComplexSkuAndName  GetComplexSkuAndNameByProductData(List<ProductAPI> products, ProductAPI product, IAshleyApiClient apiClient )
        {
            var simpleReturn = new ComplexSkuAndName() { ComplexSKU = product.sku, ProductName = product.itemName, ProductsApi = new List<ProductAPI>() };
            if(product.kitIncludes!=null && product.kitIncludes.Length > 0)
            {
                string sku = "";
                string newProductName = "";
                string oldSeria = "";
                
                foreach (var component in product.kitIncludes)
                {
                    var componentProductAPI = products.FirstOrDefault(x => x.sku == component.sku);
                    

                    if(componentProductAPI == null)
                    {
                       var prodApiJSON =  apiClient.GetProductBySkuApi(component.sku).Result;

                        componentProductAPI = prodApiJSON.Product;

                        if (componentProductAPI == null)
                        {
                            simpleReturn.Error = "Not found component product sku:" + component.sku;
                            return simpleReturn;
                        }
                    }



                    string skuForAdding = "";
                    string componentSku = component.sku;

                    if (componentProductAPI.kitIncludes != null && componentProductAPI.kitIncludes.Length > 0)
                    {
                        var seriaComplex = "";
                        var componentComplexSku = "";
                        var componentFriendlyDescription = "";
                        //if (string.IsNullOrEmpty(componentProductAPI))
                        //{
                        var complexValue = GetComplexSkuAndNameByProductData(products, componentProductAPI, apiClient) ;
                            if (!string.IsNullOrEmpty(complexValue.ComplexSKU))
                            {
                                //componentProductDirect.ComplexSku = complexValue.ComplexSKU;
                                //componentProductDirect.friendlyDescription = complexValue.ProductName;
                                componentComplexSku = complexValue.ComplexSKU;
                                componentFriendlyDescription = complexValue.ProductName;
                                seriaComplex = complexValue.SeriaId;
                            }
                            else
                            {
                                //componentProductDirect.ComplexSku = componentProductDirect.sku;
                                componentComplexSku = componentProductAPI.sku;
                                componentFriendlyDescription = componentProductAPI.friendlyDescription;
                            }
                            simpleReturn.Products.AddRange(complexValue.Products);
                       // }                        
                        
                        sku += checkAndCleanSeriaInSKU(componentComplexSku, oldSeria) + "/";
                        newProductName = newProductName + componentFriendlyDescription + ", ";
                        if (!string.IsNullOrEmpty(seriaComplex))
                        {
                            oldSeria = seriaComplex;
                        }
                        continue;
                    }
                    
                    if (oldSeria != componentProductAPI.seriesId)
                    {
                        oldSeria = componentProductAPI.seriesId;
                        if (componentSku.StartsWith(componentProductAPI.seriesId))
                        {
                            sku += oldSeria + "/";
                        }
                    }
                    skuForAdding = checkAndCleanSeriaInSKU(componentSku, oldSeria);
                    
                   
                    if ( component.quantity   > 1)
                    {
                        sku += skuForAdding + "("+ component.quantity + ")" + "/";
                    }
                    else
                    {
                        sku += skuForAdding + "/";
                    }                   
                                        
                    if (!string.IsNullOrEmpty(componentProductAPI.friendlyDescription))
                    {
                        newProductName = newProductName+ componentProductAPI.friendlyDescription +(( component.quantity>1)?(" (set of "+ component.quantity+")"):"") + ", ";
                        newProductName = Regex.Replace(newProductName, @"\(\d+\/CN\)", "");  
                    }
                    simpleReturn.ProductsApi.Add(componentProductAPI);
                }
                if (sku.EndsWith("/"))
                {
                    sku = sku.Substring(0, sku.Length - 1);
                }
                if (newProductName.EndsWith(", "))
                {
                    newProductName = newProductName.Substring(0, newProductName.Length - 2);
                }
                if (!string.IsNullOrEmpty(sku))
                {
                    simpleReturn.ComplexSKU = sku;
                    simpleReturn.ProductName = newProductName;
                    simpleReturn.SeriaId = oldSeria;
                }
            }

            return simpleReturn;
        }
     
        class ProductAPIQuantity
        {
            public ProductImportedDTO product { get; set; }
            public int quantity { get; set; }
        }
        public double? GetPriceForComplexSku(List<ProductImportedDTO> products, string complexSku,ref string log)
        {
            // B128/31/36/77/74/98/92(2)
            //B128/31/36/77/B859/74/98/92(2)
            //B446/63/52/50/B100-11(1)
            Dictionary<string, List<ProductAPIQuantity>> processedDict = new Dictionary<string, List<ProductAPIQuantity>>();
            string oldSeriaId = "";
            foreach(string skuComplex in complexSku.Split('/'))
            {
                if (string.IsNullOrEmpty(skuComplex)) continue;

                var quantity = 1;
                var sku = skuComplex;
                if (skuComplex.Contains("("))
                {
                    sku = skuComplex.Substring(0, skuComplex.IndexOf("("));
                    string quantityStr = skuComplex.Substring(skuComplex.IndexOf("("));
                    quantityStr = quantityStr.Trim(new char[] { ')','('});
                    quantity = Int32.Parse(quantityStr);
                }
                
                var isProduct = products.FirstOrDefault(x => x.Sku == sku);
                if (isProduct != null)
                {
                    var addProduct = new ProductAPIQuantity() { product = isProduct, quantity = quantity };
                    processedDict.Add(isProduct.SeriesId, new List<ProductAPIQuantity>() { addProduct });
                    continue;
                }
                
                if (sku == "B188") sku = "B188Y";
                 if (sku == "B328") sku = "B328Y";

                if(products.FirstOrDefault(x => x.SeriesId == sku) != null)
                {
                    if (sku == "B188Y") sku = "B188";
                      if (sku == "B328Y") sku = "B328";
                    oldSeriaId = sku;
                    processedDict.Add(oldSeriaId, new List<ProductAPIQuantity>() {  });
                    continue;
                }

                var productInSeria = products.FirstOrDefault(x =>((x.Sku==oldSeriaId+sku) || (x.Sku==oldSeriaId+"-"+sku) || (x.Sku==oldSeriaId+" "+sku)));
                if (productInSeria == null) return null;
                
                processedDict[oldSeriaId].Add(new ProductAPIQuantity() { product = productInSeria, quantity = quantity });
            }
            double retPrice = 0;
            foreach(var productList in processedDict.Values)
            {
                foreach(var prod in productList)
                {
                    var jsonProd = Newtonsoft.Json.Linq.JObject.Parse(prod.product.Data);
                    if(jsonProd["status"] + "" == "Discontinued") { return null; }

                    //  int perCase = 1;
                    //try
                    //{
                    //    string itemPer = jsonProd["itemsPerCase"] + "";
                    //    if (!string.IsNullOrEmpty(itemPer))
                    //    {
                    //        perCase = Int32.Parse(itemPer);

                    //        if (perCase != 1)
                    //        {
                    //            log += prod.product.ComplexSku + "," + perCase;
                    //        }
                    //    }
                    //}
                    //catch { }

                    retPrice += Double.Parse(jsonProd["fobBasePrice"] + "") * prod.quantity;// *perCase;                    
                }                
            }
            return retPrice;
        }
        //public ComplexSkuAndName GetComplexSkuAndNameByPackageData(List<ProductAPI> products, PackageApiFull product)
        //{
        //    var simpleReturn = new ComplexSkuAndName() { ComplexSKU = product.sku, 
        //        ProductName = product.alternatePackageName, ProductsApi = new List<ProductAPI>() };


        //    if(product.packageItemQuantityList!=null && product.packageItemQuantityList.Length > 0)
        //    {
        //        string sku = "";
        //        string newProductName = "";
        //        string oldSeria = "";


        //        List<Include> includes = new List<Include>();
        //        foreach(var comp in product.packageItemQuantityList.OrderBy(c=>c.type))
        //        {
        //            if (comp.type == "Kit")
        //            {
        //                foreach(var inc in comp.includes)
        //                {
        //                    includes.Add(new Include() { sku = inc.sku, quantity = inc.quantity, type = inc.type });
        //                }
        //            }
        //            else
        //                includes.Add(new Include() { sku = comp.sku, quantity = comp.quantity, type = comp.type });
        //        }

        //        foreach (var component in includes)
        //        {
        //            var componentProductDirect = products.FirstOrDefault(x => x.sku == component.sku);


        //            if(componentProductDirect == null)
        //            {
        //                simpleReturn.Error = "Not found component product sku:" + component.sku;
        //                return simpleReturn;
        //            }

        //            string skuForAdding = "";
        //            string componentSku = component.sku;

        //            if (componentProductDirect.packageItemQuantityList != null && componentProductDirect.packageItemQuantityList.Length > 0)
        //            {
        //                var seriaComplex = "";
        //                var componentComplexSku = "";
        //                var componentFriendlyDescription = "";
        //                if (string.IsNullOrEmpty(componentProductDirect.ComplexSku))
        //                {
        //                    var complexValue = GetComplexSkuAndNameByPackageData(products, componentProductDirect);
        //                    if (!string.IsNullOrEmpty(complexValue.ComplexSKU))
        //                    {
                                
        //                        componentComplexSku = complexValue.ComplexSKU;
        //                        componentFriendlyDescription = complexValue.ProductName;
        //                        seriaComplex = complexValue.SeriaId;
        //                    }
        //                    else
        //                    {
        //                        //componentProductDirect.ComplexSku = componentProductDirect.sku;
        //                        componentComplexSku = componentProductDirect.sku;
        //                        componentFriendlyDescription = componentProductDirect.friendlyDescription;
        //                    }
        //                    simpleReturn.Products.AddRange(complexValue.Products);
        //                }                        
                        
        //                sku += checkAndCleanSeriaInSKU(componentComplexSku, oldSeria) + "/";
        //                newProductName = newProductName + componentFriendlyDescription + ", ";
        //                if (!string.IsNullOrEmpty(seriaComplex))
        //                {
        //                    oldSeria = seriaComplex;
        //                }
        //                continue;
        //            }
                    
        //            if (oldSeria != componentProductDirect.seriesID)
        //            {
        //                oldSeria = componentProductDirect.seriesID;
        //                if (componentSku.StartsWith(componentProductDirect.seriesID))
        //                {
        //                    sku += oldSeria + "/";
        //                }
        //            }
        //            skuForAdding = checkAndCleanSeriaInSKU(componentSku, oldSeria);
                    
                   
        //            if ( component.quantity  > 1)
        //            {
        //                sku += skuForAdding + "("+ component.quantity  + ")" + "/";
        //            }
        //            else
        //            {
        //                sku += skuForAdding + "/";
        //            }                   
                                        
        //            if (!string.IsNullOrEmpty(componentProductDirect.friendlyDescription))
        //            {
        //                newProductName = newProductName+ componentProductDirect.friendlyDescription +((component.quantity>1)?(" (set of "+component.quantity+")"):"") + ", ";
        //                newProductName = Regex.Replace(newProductName, @"\(\d+\/CN\)", "");  
        //            }
        //            simpleReturn.Products.Add(componentProductDirect);
        //        }
        //        if (sku.EndsWith("/"))
        //        {
        //            sku = sku.Substring(0, sku.Length - 1);
        //        }
        //        if (newProductName.EndsWith(", "))
        //        {
        //            newProductName = newProductName.Substring(0, newProductName.Length - 2);
        //        }
        //        if (!string.IsNullOrEmpty(sku))
        //        {
        //            simpleReturn.ComplexSKU = sku;
        //            simpleReturn.ProductName = newProductName;
        //            simpleReturn.SeriaId = oldSeria;
        //        }
        //    }

        //    return simpleReturn;
        //}

        public List<CategoryDTO> GetHierarchyCategoriesDirectVer1()
        {
            List<CategoryDTO> catsDTOs = GetListCategoriesDirect();

            Dictionary<string, CategoryDTO> categoriesNamed = new Dictionary<string, CategoryDTO>();
            int categoryId = 1;
            foreach (var s in catsDTOs)
            {
                if (s.CategoryName == null) continue;

                var catArray = s.CategoryName.Split('-');
                string catNameLeveled = "";
                int? parentId = null;
                foreach (var catName in catArray)
                {
                    string currrentCategoryName = catName.Trim();
                    if (!string.IsNullOrEmpty(catNameLeveled))
                    {
                        catNameLeveled += " - " + currrentCategoryName;
                    }
                    else
                    {
                        catNameLeveled = currrentCategoryName;
                    }
                    
                    if (!categoriesNamed.ContainsKey(catNameLeveled))
                    {
                        categoriesNamed.Add(catNameLeveled, new CategoryDTO() { CategoryId = categoryId, CategoryName = currrentCategoryName, CategoryLeveledName= catNameLeveled, ParentId = parentId });
                        categoryId++;
                    }
                    parentId = categoriesNamed[catNameLeveled].CategoryId;
                }
            }
            List<CategoryDTO> cats = categoriesNamed.Values.ToList<CategoryDTO>();

            return cats;
        }

        public async Task ProductWondersignDeleteAll()
        {
            using (var cn = new SqlConnection(ashleysql))
            {
                await cn.ExecuteNonQueryAsync("TRUNCATE TABLE WonderProd1");
            }
        }

         public List<WondersignProduct> ProductSelectWondersign()
        {
            string sql = "select brand,sku ,name ,category,upc from WonderProd1";

            IEnumerable<WondersignProduct> res = null;
            using (var cn = new SqlConnection(ashleysql))
            {
                res =  cn.ExecuteQuery<WondersignProduct>(sql);
            }

            return new List<WondersignProduct>( res);
        }

        public async Task<int> CoasterProductInsert(string sku, string name, string fullData, string subbrand, string category, string collection, string dimensions, double price, int inventoryCount, string customer, string groupNumber, bool isMainProductInGroup,string style)
        {
            string sql = "Insert into CoasterProductImported (Sku, ProductName, FullData, Collection, Category, SubBrandName, Dimensions, Price, InventoryCount, LastUpdate, customer, GroupNumber,IsMainProductInGroup,Style) " +
                         "values (@Sku, @ProductName, @FullData, @Collection, @Category, @SubBrandName, @Dimensions, @Price, @InventoryCount, GETDATE(), @Customer, @GroupNumber,@IsMainProductInGroup,@Style)";
            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
                res = await cn.ExecuteNonQueryAsync(sql, new { Sku = sku, ProductName = name, FullData = fullData, Collection = collection, Category = category, 
                    SubBrandName = subbrand, Dimensions = dimensions, Price = price, InventoryCount = inventoryCount, Customer=customer,
                    GroupNumber = groupNumber,
                    IsMainProductInGroup = isMainProductInGroup,
                    Style = style
                });
            }

            return res;
        }
        public async Task<int> CoasterProductUpdate(string sku, string name, string fullData, string subbrand, string category, string collection, string dimensions, double price, int inventoryCount, string customer, string groupNumber, bool isMainProductInGroup, string style)
        {
            string sql = "UPDATE CoasterProductImported SET ProductName=@ProductName, FullData=@FullData, Collection=@Collection, Category=@Category, SubBrandName=@SubBrandName, "+
                        "Dimensions=@Dimensions, Price=@Price, InventoryCount=@InventoryCount, LastUpdate=GETDATE(), customer=@Customer, "+
                        " GroupNumber=@GroupNumber, IsMainProductInGroup=@IsMainProductInGroup, Style=@Style WHERE Sku=@Sku";
            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
                res = await cn.ExecuteNonQueryAsync(sql, new
                {
                    Sku = sku,
                    ProductName = name,
                    FullData = fullData,
                    Collection = collection,
                    Category = category,
                    SubBrandName = subbrand,
                    Dimensions = dimensions,
                    Price = price,
                    InventoryCount = inventoryCount,
                    Customer = customer,
                    GroupNumber = groupNumber,
                    IsMainProductInGroup = isMainProductInGroup,
                    Style = style
                });
            }

            return res;
        }

        public async Task<int> CoasterMarkDuplicatedNames()
        {
            string sql = "UPDATE CoasterProductImported SET isDuplicatedName = 0;"
                + " UPDATE CoasterProductImported SET isDuplicatedName = 1 " +
                         " WHERE (select count(*) from CoasterProductImported as cp1 where cp1.ProductName = CoasterProductImported.ProductName) > 1 ";
            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
                res = await cn.ExecuteNonQueryAsync(sql);
            }

            return res;
        }

        public CoasterProductProcessed GetProcessedCoasterProduct(CoasterProductImportedDTO productDTO,StringBuilder sblog)
        {
            
            var prodView = new CoasterProductProcessed() { Product = productDTO, ImageURLs = new List<string>() };
            
            var prodFromJson = JsonConvert.DeserializeObject<CoasterProductAPI>(productDTO.FullData);
            prodView.ProductFromAPI = prodFromJson;
            prodView.AdditionalFieldList = prodFromJson.AdditionalFieldList;
            prodView.Description = prodFromJson.Description;

            if (!string.IsNullOrEmpty(prodView.Product.Dimensions))
            {
                prodView.Description += "<br/><b>Dimensions:</b> " + prodView.Product.Dimensions;
            }
            prodView.Description += "<div style='display: flex; flex-flow: row wrap;'>";
            if (prodFromJson.MeasurementList != null && prodFromJson.MeasurementList.Count > 0)
            {
                prodView.Description += "<div style='padding-left: 10px;'><b>Measurement list:</b> <ul>";
                foreach (var field in prodFromJson.MeasurementList)
                {
                    prodView.Description += "<li>" + field.PieceName + ": ";
                    if (field.Diameter > 0)
                    {
                        prodView.Description += field.Diameter + "D x ";
                    }
                    prodView.Description += field.Height + "H x " + field.Weight + "lbl";
                    prodView.Description += "</li>";
                }
                prodView.Description += "</ul></div>";
            }
            if (prodFromJson.AdditionalFieldList != null && prodFromJson.AdditionalFieldList.Count > 0)
            {
                prodView.Description += "<div style='padding-left: 10px;'><b>Additional fields:</b> <ul>";
                foreach (var field in prodFromJson.AdditionalFieldList)
                {
                    prodView.Description += "<li>" + field.Field + ": " + field.Value + "</li>";
                }
                prodView.Description += "</ul></div>";
            }
            if (prodFromJson.MaterialList != null && prodFromJson.MaterialList.Count > 0)
            {
                prodView.Description += "<div style='padding-left: 10px;'><b>Materials:</b> <ul>";
                foreach (var material in prodFromJson.MaterialList)
                {
                    prodView.Description += "<li>" + material.Field + ": " + material.Value + "</li>";
                }
                prodView.Description += "</ul></div>";
            }            

            prodView.Sku = CoasterProductAPIUtils.SkuPrefix + "-" + prodFromJson.ProductNumber;
            if (!string.IsNullOrEmpty(prodFromJson.PictureFullURLs))
            {
                bool firstPicture = true;
                foreach (var sImage in prodFromJson.PictureFullURLs.Split(','))
                {
                    if (string.IsNullOrEmpty(prodView.MainImageURL) && firstPicture)
                    {
                        prodView.MainImageURL = sImage;
                        firstPicture = false;
                    }

                    if (sImage.EndsWith(".jpg"))
                    {
                        prodView.ImageURLs.Add(sImage);
                    }else
                    {
                        sblog.AppendLine(prodView.Sku + " " + sImage);
                    }
                }
            }

            

            return prodView;
        }

        public async Task<int> ProductInsertWondersign(string sku, string brand, string name,  string category, string upc)
        {
            string sql = "Insert into WonderProd1 (brand ,sku ,name ,category,upc, updatedAt) " +
                         "values (@brand ,@sku ,@name , @category, @upc, GETDATE())";
            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
                res = await cn.ExecuteNonQueryAsync(sql, new { brand = brand, sku = sku, name = name, category = category, upc = upc });
            }

            return res;
        }

        public async Task<int> GregProductInsertAsync(string name, string sku, string category)
        {
            string sql = "Insert into GregProducts (sku, name, category, updatedAt) " +
                         "values (@sku , @name , @category, GETDATE())";
            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
                res = await cn.ExecuteNonQueryAsync(sql, new {sku = sku, name = name, category = category });
            }

            return res;
        }

        #region Direct

        //public async Task<int> ProductInsertDirect(string sku,string datajson)
        //{
        //    string sql = "Insert into ProductImported (Sku, Data, LastUpdate) " +
        //                 "values (@Sku, @Data, GETDATE())";
        //    int res = 0;
        //    using (var cn = new SqlConnection(ashleysql))
        //    {
        //        res = await cn.ExecuteNonQueryAsync(sql, new { Sku = sku, Data = datajson });
        //    }

        //    return res;
        //}
        public async Task UpdateProductDirectCategoryBrandSeria(string sku, string fullData, string category, string seria, string brand, string status)
        {
            using (var cn = new SqlConnection(ashleysql))
            {
                await cn.ExecuteNonQueryAsync("UPDATE ProductImported SET FullData=@FullData, status='"+ status + "', Category=@Category, SeriesId=@SeriesId, BrandName=@BrandName, " +
                    " LastUpdate =GETDATE() where Sku=@Sku; ", new { Sku = sku, FullData = fullData, Category = category, SeriesId = seria, BrandName=brand });

            }
        }
        public async Task DeleteFilterAppSettings(string storeId)
        {
            using (var cn = new SqlConnection(ashleysql))
            {
                await cn.ExecuteNonQueryAsync("DELETE FROM FilterAppSettingsBigCommerce WHERE StoreId = @StoreId ", new
                    {
                     StoreId = storeId
                });
            }
        }
        public async Task UpdateFilterAppSettings(BigcommerceSetting setting)
        {
            using (var cn = new SqlConnection(ashleysql))
            {
                await cn.ExecuteNonQueryAsync("UPDATE FilterAppSettingsBigCommerce SET " +
                    " Name=@Name, Domain=@Domain, ClientId=@ClientId, StoreId=@StoreId, AccessToken=@AccessToken, WebDavPath=@WebDavPath, WebDavToken=@WebDavToken, " +
                    "WebDavUser=@WebDavUser, UserId=@UserId, UserEmail=@UserEmail, DontLoadProductsFromSubCats=@DontLoadProductsFromSubCats, DontAddCatsToFilter=@DontAddCatsToFilter, "+
                    " Logins = @Logins, FilterList=@FilterList, LastSync=@LastSync, CurrentStatus=@CurrentStatus " +
                    " WHERE SettingsId = @SettingsId ", new
                    {
                        SettingsId = setting.SettingsId,
                        Name = setting.Name,
                        Domain = setting.Domain,
                        ClientId = setting.ClientId,
                        StoreId = setting.StoreId,
                        AccessToken = setting.AccessToken,
                        WebDavPath = setting.WebDavPath,
                        WebDavToken = setting.WebDavToken,
                        WebDavUser = setting.WebDavUser,
                        UserId = setting.UserId,
                        UserEmail = setting.UserEmail,
                        DontLoadProductsFromSubCats = setting.DontLoadProductsFromSubCats,
                        DontAddCatsToFilter = setting.DontAddCatsToFilter,
                        Logins = setting.Logins,
                        FilterList = setting.FilterList,
                        LastSync = setting.LastSync,
                        CurrentStatus = setting.CurrentStatus
                    });
            }
        }
        /// <summary>
        /// Result of a generator run: status, report and, when <paramref name="setLastSync"/> is true (every file was published), the time of the
        /// last successful build. Touches no other column of the record.
        /// </summary>
        public async Task UpdateFilterAppFeedRun(Guid settingsId, string currentStatus, string lastRunReport, bool setLastSync, DateTime lastSync)
        {
            using (var cn = new SqlConnection(ashleysql))
            {
                await cn.ExecuteNonQueryAsync(FilterAppSettingsSql.UpdateFeedRun, new
                {
                    SettingsId = settingsId,
                    CurrentStatus = currentStatus,
                    LastRunReport = lastRunReport,
                    SetLastSync = setLastSync,
                    LastSync = lastSync
                });
            }
        }

        /// <summary>Administrator only: categories to skip and the old-client files switch. Not exposed in the merchant form.</summary>
        public async Task UpdateFilterAppFeedAdminSettings(Guid settingsId, string skipCategories, bool legacyFiles)
        {
            using (var cn = new SqlConnection(ashleysql))
            {
                await cn.ExecuteNonQueryAsync(FilterAppSettingsSql.UpdateFeedAdminSettings, new
                {
                    SettingsId = settingsId,
                    SkipCategories = skipCategories,
                    LegacyFiles = legacyFiles
                });
            }
        }

        public List<BigcommerceSetting> GetAllFilterAppSetting()
        {
            using (var cn = new SqlConnection(ashleysql))
            {
                return cn.ExecuteQuery<BigcommerceSetting>(FilterAppSettingsSql.SelectAllOnePerStore).ToList<BigcommerceSetting>();
            }
        }
        public async Task<List<BigcommerceSetting>> GetAllFilterAppSettingAsync()
        {
            using (var cn = new SqlConnection(ashleysql))
            {
                return (await cn.ExecuteQueryAsync<BigcommerceSetting>(FilterAppSettingsSql.SelectAllOnePerStore)).ToList<BigcommerceSetting>();
            }
        }
        public async Task<BigcommerceSetting> GetFilterAppSettingByStoreId(string storeId)
        {
            using (var cn = new SqlConnection(ashleysql))
            {
                var res = await cn.ExecuteQueryAsync<BigcommerceSetting>(FilterAppSettingsSql.SelectByStoreId, new { StoreId = storeId });
                return res.FirstOrDefault();
            }
        }

        public async Task<BigcommerceSetting> GetFilterAppSettingById(Guid settingsId)
        {
            using (var cn = new SqlConnection(ashleysql))
            {
                var res = await cn.ExecuteQueryAsync<BigcommerceSetting>("Select top 1 * from FilterAppSettingsBigCommerce where SettingsId=@SettingsId", new { SettingsId = settingsId });
                return res.FirstOrDefault();
            }
        }
        /// <summary>
        /// Adds the store record, or refreshes the existing one (one record per StoreId); see
        /// <see cref="FilterAppSettingsSql.Upsert"/> for which columns an existing record keeps.
        /// </summary>
        public async Task<FilterAppUpsertResult> AddFilterAppSettings(
            Guid settingsId, string  name, string domain, string clientId, string storeId, string accessToken, string webDavPath,
            string webDavToken, string webDavUser, string userId, string userEmail, bool dontLoadProductsFromSubCats, bool dontAddCatsToFilter,
            string logins, string filterList)
        {
            using (var cn = new SqlConnection(ashleysql))
            {
                var result = await cn.ExecuteScalarAsync<int>(FilterAppSettingsSql.Upsert, new {
                        SettingsId = settingsId,
                        Name = name,
                        Domain = domain,
                        ClientId = clientId,
                        StoreId = storeId,
                        AccessToken = accessToken,
                        WebDavPath = webDavPath,
                        WebDavToken = webDavToken,
                        WebDavUser = webDavUser, UserId = userId, 
                        UserEmail = userEmail, 
                        DontLoadProductsFromSubCats = dontLoadProductsFromSubCats, 
                        DontAddCatsToFilter = dontAddCatsToFilter, 
                        Logins = logins, FilterList = filterList  });
                return (FilterAppUpsertResult)result;
            }
        }

        public  async Task<int> ProductUpdateOrInsertDirect(ProductAvailableDTO product, string datajson,int page)
        {
            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
                res = await cn.ExecuteNonQueryAsync("UPDATE ProductImported SET Data =@Data, LastUpdate =GETDATE() where Sku=@Sku; UPDATE [STATE] SET PageLoadProductDirect=@PageLoadProductDirect;", new { Sku = product.Sku, Data = datajson, PageLoadProductDirect = page });

                if (res <= 1)
                {
                    res = await cn.ExecuteNonQueryAsync("Insert into ProductImported (Sku, Data, LastUpdate) " +
                              "values (@Sku, @Data, GETDATE()) ; UPDATE [STATE] SET PageLoadProductDirect=@PageLoadProductDirect;", new { Sku = product.Sku, Data = datajson, PageLoadProductDirect = page });
                }

                
                await cn.ExecuteNonQueryAsync("BEGIN \r\n" +
                    "IF NOT EXISTS(SELECT * FROM ProductAvailable WHERE Sku = @Sku AND Price = @Price AND Quantity = @Quantity AND IsOutOfStock=@IsOutOfStock AND Unavailable=@Unavailable AND Warehouse=@Warehouse ) " +
                    "BEGIN \r\n" +
                    "INSERT INTO ProductAvailable(Sku, Quantity, Price, LastUpdate,IsOutOfStock,Unavailable,Warehouse) " +
                    " VALUES(@Sku, @Quantity, @Price, GETDATE(),@IsOutOfStock,@Unavailable,@Warehouse)" +
                    " \r\nEND " +
                    "\r\nEND", 
                    new { Sku = product.Sku,Quantity= product.Quantity,Price=product.Price, IsOutOfStock=product.IsOutOfStock, Unavailable = product.Unavailable, Warehouse=product.Warehouse});

            }

            return res;
        }

        public  async Task<int> ProductUpdateOrInsertDirectCustomer(ProductAvailableDTO product, string datajson,int page,string customer,string warehouse,string productName)
        {
            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
                res = await cn.ExecuteNonQueryAsync("UPDATE ProductImportedCustomer SET Data =@Data, LastUpdate =GETDATE(),ProductName=@ProductName where Customer=@Customer and Sku=@Sku; UPDATE [STATE] SET PageLoadProductDirect=@PageLoadProductDirect Where Customer=@Customer;", 
                    new {Customer=customer, Sku = product.Sku, Data = datajson, PageLoadProductDirect = page,ProductName=productName });

                if (res <= 1)
                {
                    res = await cn.ExecuteNonQueryAsync("Insert into ProductImportedCustomer (Id,Customer,Sku, Data, LastUpdate,Warehouse,ProductName) " +
                              "values (@Id,@Customer,@Sku, @Data, GETDATE(),@Warehouse,@ProductName) ; UPDATE [STATE] SET PageLoadProductDirect=@PageLoadProductDirect Where  Customer=@Customer",
                              new {Id=Guid.NewGuid(),Customer=customer, Sku = product.Sku, Data = datajson, PageLoadProductDirect = page,Warehouse=warehouse,ProductName=productName });
                }

                
                await cn.ExecuteNonQueryAsync("BEGIN \r\n" +
                    "IF NOT EXISTS(SELECT * FROM ProductAvailableCustomer WHERE Sku = @Sku AND Price = @Price AND Quantity = @Quantity " +
                    "AND IsOutOfStock=@IsOutOfStock AND Unavailable=@Unavailable AND Warehouse=@Warehouse AND Customer=@Customer ) " +
                    "BEGIN \r\n" +
                    "INSERT INTO ProductAvailableCustomer(Sku, Quantity, Price, LastUpdate,IsOutOfStock,Unavailable,Warehouse,Customer) " +
                    " VALUES(@Sku, @Quantity, @Price, GETDATE(),@IsOutOfStock,@Unavailable,@Warehouse,@Customer)" +
                    " \r\nEND " +
                    "\r\nEND", 
                    new { Sku = product.Sku,Quantity= product.Quantity,Price=product.Price, IsOutOfStock=product.IsOutOfStock, Unavailable = product.Unavailable, Warehouse=product.Warehouse,Customer=customer});

            }

            return res;
        }

        public int ProductUpdateComplexSkuCustomer(string sku, string complexSKU,string customer,string dimensions,string boxes)
        {
            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
               
                    res = cn.ExecuteNonQuery("UPDATE ProductImportedCustomer SET ComplexSKU=@ComplexSKU, Dimensions=@Dimensions, Boxes=@Boxes  where Sku=@Sku and Customer=@Customer;",
                        new { Sku = sku, ComplexSKU = complexSKU, Customer=customer,Dimensions=dimensions,Boxes=boxes});
                
            }

            return res;
        }
        public int ProductAPIUpdateComplexSku(string sku, string complexSKU)
        {
            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
               
                    res = cn.ExecuteNonQuery("UPDATE ProductImportedAPI SET ComplexSKU=@ComplexSKU  where Sku=@Sku;",
                        new { Sku = sku, ComplexSKU = complexSKU});
                
            }

            return res;
        }
         public int ProductDirectUpdateComplexSkuName(string sku, string complexSKU, string productName,string dimensions,string boxes)
        {
            int res = 0;
            try
            {
                using (var cn = new SqlConnection(ashleysql))
                {
                    if (dimensions != null)
                    {
                        var param = new[]
                        {
                            new QueryField("Sku", sku),
                            new QueryField("ComplexSKU", complexSKU),
                            new QueryField("ProductName", productName),
                            new QueryField("Dimensions", dimensions),
                            new QueryField("Boxes", boxes)
                        };

                        res = cn.ExecuteNonQuery("UPDATE ProductImported SET  " +
                         " ComplexSKU=@ComplexSKU,ProductName=@ProductName,Dimensions=@Dimensions, Boxes=@Boxes where Sku=@Sku;" +
                         "UPDATE ProductImportedAPI SET ComplexSKU=@ComplexSKU  where Sku=@Sku;",
                          param );
                    }
                    else
                    {
                        res = cn.ExecuteNonQuery("UPDATE ProductImported SET  " +
                            " ComplexSKU=@ComplexSKU,ProductName=@ProductName  where Sku=@Sku;" +
                            "UPDATE ProductImportedAPI SET ComplexSKU=@ComplexSKU  where Sku=@Sku;",
                            new { Sku = sku, ComplexSKU = complexSKU, ProductName = productName });
                    }
                }
            }catch(SqlException ex)
            {
                throw new Exception($"P:{sku}:{complexSKU}:{productName}:{dimensions}", ex);
            }

            return res;
        }


        public int ProductDirectUpdateComplexSkuNameCustomer(string sku, string complexSKU, string productName,string dimensions,string boxes,string customer)
        {
            int res = 0;
            try
            {
                using (var cn = new SqlConnection(ashleysql))
                {
                    if (dimensions != null)
                    {
                        var param = new[]
                        {
                            new QueryField("Sku", sku),
                            new QueryField("ComplexSKU", complexSKU),
                            new QueryField("ProductName", productName),
                            new QueryField("Dimensions", dimensions),
                            new QueryField("Boxes", boxes),
                            new QueryField("Customer", customer)
                        };

                        res = cn.ExecuteNonQuery("UPDATE ProductImportedCustomer SET  " +
                         " ComplexSKU=@ComplexSKU,ProductName=@ProductName,Dimensions=@Dimensions,Boxes=@Boxes where Sku=@Sku and Customer=@Customer;",  
                          param );
                    }
                    else
                    {
                        res = cn.ExecuteNonQuery("UPDATE ProductImportedCustomer SET  " +
                            " ComplexSKU=@ComplexSKU,ProductName=@ProductName  where Sku=@Sku and Customer=@Customer;" +
                            new { Sku = sku, ComplexSKU = complexSKU, ProductName = productName ,Customer=customer});
                    }
                }
            }catch(SqlException ex)
            {
                throw new Exception($"P:{sku}:{complexSKU}:{productName}:{dimensions}:{customer}", ex);
            }

            return res;
        }


        public async Task<int> ProductUpdateOrInsertDirectFull(ProductAvailableDTO product, string datajson, string category, string status, string seriesId,string brand,string complexSKU,string productName)
        {
            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
                res = await cn.ExecuteNonQueryAsync("UPDATE ProductImported SET FullData =@FullData, seriesId=@SeriesId, LastUpdateFull=GETDATE(), Category=@Category, Status=@Status, BrandName=@Brand,ComplexSKU=@ComplexSKU,ProductName=@ProductName where Sku=@Sku; " + //
                    "UPDATE STATE SET [LastDirectImportSku]=@Sku;", new { Sku = product.Sku, FullData = datajson, SeriesId = seriesId, Category = category, Status = status, Brand= brand, ComplexSKU=complexSKU, ProductName=productName });

                if (res <= 1)
                {
                    res = await cn.ExecuteNonQueryAsync("Insert into ProductImported (Sku, FullData, LastUpdateFull,seriesId,Category,Status,BrandName,ComplexSKU,ProductName) " + //,BrandName
                              "values (@Sku, @DataFull, GETDATE(),@SeriesId,@Category,@Status,@Brand,@ComplexSKU,@ProductName) ; ", //,@Brand
                              new { Sku = product.Sku, DataFull = datajson, SeriesId = seriesId, Category = category, Status = status, Brand = brand, ComplexSKU= complexSKU, ProductName = productName });
                }


                await cn.ExecuteNonQueryAsync("BEGIN \r\n" +
                    "IF NOT EXISTS(SELECT * FROM ProductAvailable WHERE Sku = @Sku AND Price = @Price AND Quantity = @Quantity AND IsOutOfStock=@IsOutOfStock AND Unavailable=@Unavailable AND Warehouse=@Warehouse ) " +
                    "BEGIN \r\n" +
                    "INSERT INTO ProductAvailable(Sku, Quantity, Price, LastUpdate,IsOutOfStock,Unavailable,Warehouse) " +
                    " VALUES(@Sku, @Quantity, @Price, GETDATE(),@IsOutOfStock,@Unavailable,@Warehouse)" +
                    " \r\nEND " +
                    "\r\nEND",
                    new { Sku = product.Sku, Quantity = product.Quantity, Price = product.Price, IsOutOfStock = product.IsOutOfStock, Unavailable = product.Unavailable, Warehouse = product.Warehouse });

            }

            return res;
        }

        public int ShippingAppSettingsBigCommerceInsert(ShippingAppSettingsBigCommerce setts)
        {
            //[Sku]       ,[SyncId]       ,[SyncDate]       ,[Customer]       ,[SyncError]
          
           int result = 0;            
            using (var cn = new SqlConnection(ashleysql))
            { 
                    result = cn.ExecuteNonQuery("INSERT INTO  ShippingAppSettingsBigCommerce(UserId, StoreId, UserEmail, AccessToken) "
                                +"VALUES  (@UserId, @StoreId, @UserEmail, @AccessToken)", 
                                new { UserId=setts.UserId, StoreId=setts.StoreId, UserEmail=setts.UserEmail, AccessToken=setts.AccessToken });
            }

            return result; 
        }

         public int ShippingAppSettingsBigCommerceUpdate(ShippingAppSettingsBigCommerce setts)
        {
            //[Sku]       ,[SyncId]       ,[SyncDate]       ,[Customer]       ,[SyncError]
          
           int result = 0;            
            using (var cn = new SqlConnection(ashleysql))
            { 
                    result = cn.ExecuteNonQuery("UPDATE  ShippingAppSettingsBigCommerce "
                                +"SET UserEmail =@UserEmail, AccessToken =@AccessToken Where UserId =@UserId and StoreId = @StoreId ", 
                                new { UserId=setts.UserId, StoreId=setts.StoreId, UserEmail=setts.UserEmail, AccessToken=setts.AccessToken });
            }

            return result;
        }

          public int ShippingAppSettingsBigCommerceDelete(ShippingAppSettingsBigCommerce setts)
        {
            //[Sku]       ,[SyncId]       ,[SyncDate]       ,[Customer]       ,[SyncError]
          
           int result = 0;            
            using (var cn = new SqlConnection(ashleysql))
            { 
                    result = cn.ExecuteNonQuery("DELETE FROM ShippingAppSettingsBigCommerce "
                                +"  Where UserId =@UserId and UserEmail = @UserEmail ", 
                                new { UserId=setts.UserId, UserEmail=setts.UserEmail });
            }

            return result;
        }

        public ShippingAppSettingsBigCommerce ShippingAppSettingsBigCommerceGet(int userId, string storeId)
        {
            //[Sku]       ,[SyncId]       ,[SyncDate]       ,[Customer]       ,[SyncError]

            ShippingAppSettingsBigCommerce result = null;
            using (var cn = new SqlConnection(ashleysql))
            { 
                  var  results= cn.ExecuteQuery<ShippingAppSettingsBigCommerce>("SELECT TOP 1 UserId, StoreId, UserEmail, AccessToken FROM  ShippingAppSettingsBigCommerce "
                                +"Where UserId=@UserId and StoreId=@StoreId", 
                                new { UserId=userId, StoreId=storeId });

                result = results.FirstOrDefault();
            }

            return result;
        }


        public  async Task<int> StateLoadPageAPIUpdate(int page,string customer)
        {
            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
                res = await cn.ExecuteNonQueryAsync("UPDATE [STATE] SET PageLoadProductAPI=@PageLoadProductAPI WHERE Customer=@Customer;", new { PageLoadProductAPI = page,Customer=customer });
            }

            return res;
        }
        public async Task<int> StateLastBigCommerceUploadUpdateErrorCustomer(string sku, string error,string customer)
        {
            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
               
                    res = await cn.ExecuteNonQueryAsync("UPDATE ProductImportedCustomer SET SyncError=@SyncError where Sku=@LastBigCommerceUpload and Customer=@Customer; ", 
                        new { LastBigCommerceUpload = sku, SyncError = error, Customer=customer });
               
            }

            return res;
        }
        public async Task<int> StateLastBigCommerceUploadUpdateError(string sku, string error)
        {
            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
               
                    res = await cn.ExecuteNonQueryAsync("UPDATE ProductImported SET SyncError=@SyncError where Sku=@LastBigCommerceUpload; ", new { LastBigCommerceUpload = sku, SyncError = error });
               
            }

            return res;
        }
        public async Task<int> StateLastBigCommerceUploadUpdateCustomer(string sku,int? idbc,bool dontupdatestate,string customer)
        {
            int res = 0;
            try
            {
                using (var cn = new SqlConnection(ashleysql))
                {
                    if (dontupdatestate)
                    {
                        res = await cn.ExecuteNonQueryAsync("UPDATE ProductImportedCustomer SET Sync2BCdate=GETDATE(),Sync2BC=@ID,SyncError=null " +
                            "where ComplexSku=@LastBigCommerceUpload and  Customer=@Customer;", new { LastBigCommerceUpload = sku, ID = idbc, Customer = customer });
                    }
                    else
                    {
                        res = await cn.ExecuteNonQueryAsync("UPDATE [STATE] SET LastBigCommerceUploadSku=@LastBigCommerceUpload Where Customer=@Customer;" +
                            "UPDATE ProductImportedCustomer SET Sync2BCdate=GETDATE(),Sync2BC=@ID,SyncError=null where ComplexSku=@LastBigCommerceUpload and  Customer=@Customer; ",
                            new { LastBigCommerceUpload = sku, ID = idbc, Customer = customer });
                    }
                }
            }catch(Exception ex)
            {
                throw ex;
            }
            return res;
        }
        public async Task<int> StateLastBigCommerceUploadUpdate(string sku,int? idbc=null,bool dontupdatestate=false)
        {
            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
                if (dontupdatestate)
                {
                    res = await cn.ExecuteNonQueryAsync("UPDATE ProductImportedCustomer SET Sync2BCdate=GETDATE(),Sync2BC=@ID,SyncError=null where ComplexSku=@LastBigCommerceUpload ;", new { LastBigCommerceUpload = sku, ID = idbc  });
                }
                else
                {
                    res = await cn.ExecuteNonQueryAsync("UPDATE [STATE] SET LastBigCommerceUploadSku=@LastBigCommerceUpload;UPDATE ProductImported SET Sync2BCdate=GETDATE(),Sync2BC=@ID,SyncError=null where ComplexSku=@LastBigCommerceUpload;", new { LastBigCommerceUpload = sku, ID = idbc });
                }
            }

            return res;
        }
        public async Task<int> StateLastBigCommerceUploadUpdate2NULL(string customer)
        {
            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
                res = await cn.ExecuteNonQueryAsync("UPDATE [STATE] SET LastBigCommerceUploadSku=NULL  WHERE Customer=@Customer;", new { Customer=customer });
            }

            return res;
        }

        public async Task<int> StateLastDirectImportSkuUpdate(string sku,string customer)
        {
            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
                res = await cn.ExecuteNonQueryAsync("UPDATE [STATE] SET LastDirectImportSku=@LastDirectImportSku WHERE Customer=@Customer;", new { LastDirectImportSku = sku,Customer=customer });
            }

            return res;
        }

        public async Task<int> StateLastApiImportSkuUpdate(string sku,string customer)
        {
            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
                res = await cn.ExecuteNonQueryAsync("UPDATE [STATE] SET LastApiImportSku=@LastApiImportSku  WHERE Customer=@Customer;", new { LastApiImportSku = sku,Customer=customer });
            }

            return res;
        }

        public  async Task<int> StateLoadPageDirectUpdate(int page,string customer)
        {
            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
                res = await cn.ExecuteNonQueryAsync("UPDATE [STATE] SET PageLoadProductDirect=@PageLoadProductDirect WHERE Customer=@Customer;", new { PageLoadProductDirect = page,Customer=customer });
            }

            return res;
        }

        public int ProductUpdateSync2BC(int sync2BC,string customer)
        {
            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
                res = cn.ExecuteNonQuery("UPDATE ProductImported SET Sync2BC =null  where  Sync2BC =@Sync2BC and  Customer=@Customer; ", new { Sync2BC = sync2BC,Customer=customer  });
            }
            return res;
        }
        public async Task<int> ProductDeleteFullDirectCustomer(string sku,string customer)
        {
            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
                res = await cn.ExecuteNonQueryAsync("DELETE ProductImportedCustomer where Sku=@Sku and Customer=@Customer;",
                     new { Sku = sku, Customer=customer});
            }

            return res;
        }
        public async Task<int> ProductDeleteFullDirectAndApi(string sku)
        {
            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
                res = await cn.ExecuteNonQueryAsync("BEGIN TRAN \r\n DELETE ProductImportedApi where Sku=@Sku;" +
                    "DELETE ProductImported where sku=@Sku;\r\n COMMIT TRAN", new { Sku = sku});
            }

            return res;
        }

         public async Task<int> ShopifyProductDelete(string sku,string customer)
        {
            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
                res = await cn.ExecuteNonQueryAsync("DELETE ShopifyExport where sku=@Sku and Customer=@Customer;", new { Sku = sku, Customer=customer});
            }

            return res;
        }
        public async Task<int> ShopifyProductDelete(long syncId, string customer)
        {
            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
                res = await cn.ExecuteNonQueryAsync("DELETE ShopifyExport where SyncId=@SyncId and Customer=@Customer;", new { SyncId = syncId, Customer = customer });
            }

            return res;
        }

        public async Task<int> ShopifyDeleteVariant(long syncId)
        {
            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
                res = await cn.ExecuteNonQueryAsync("DELETE [ShopifyVariant] where SyncId=@SyncId;", new { SyncId = syncId});
            }

            return res;
        }

        public async Task<List<ShopifyExportProdResult>> ShopifyGetProductsThatDoesnotExist()
        {
            List<ShopifyExportProdResult> res = null;
            using (var cn = new SqlConnection(ashleysql))
            {
                res = (List<ShopifyExportProdResult>)await cn.ExecuteQueryAsync<ShopifyExportProdResult>("SELECT  s.[SyncId],s.[ComplexSku],s.[Url] FROM [AshleyOriginal].[dbo].[ShopifyExport] AS s WHERE s.[ComplexSku] NOT IN ( SELECT p.[ComplexSku]   FROM [AshleyOriginal].[dbo].[ProductImportedAPI] AS p WHERE p.[ComplexSku] IS NOT NULL);");
            }
            return res;
        }
        public async Task<int> ShopifyDeleteProductsThatDoesnotExist()
        {
            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
                res =  await cn.ExecuteNonQueryAsync("DELETE FROM ShopifyExport WHERE  (ComplexSku NOT IN (SELECT ComplexSku  FROM  ProductImportedAPI AS p  WHERE  (ComplexSku IS NOT NULL)))");
            }
            return res;
        }
        public async Task<int> ShopifyDeleteVariantsThatDoesnotExist()
        {
            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
                res =  await cn.ExecuteNonQueryAsync("DELETE FROM ShopifyVariant FROM  ShopifyVariant INNER JOIN     ShopifyExport AS s ON ShopifyVariant.SyncProdId = s.SyncId LEFT OUTER JOIN  ProductImportedAPI AS p ON s.ComplexSku = p.ComplexSku WHERE (p.ComplexSku IS NULL)");
            }
            return res;
        }


         public async Task<List<ShopifyVariant>> ShopifyGetVariantsThatDoesnotExist()
        {
            List<ShopifyVariant> res = null;
            using (var cn = new SqlConnection(ashleysql))
            {
                res = (List<ShopifyVariant>)await cn.ExecuteQueryAsync<ShopifyVariant>("SELECT  v.[Id],v.[SyncId],v.[SyncProdId],v.[SyncVariantId] FROM[AshleyOriginal].[dbo].[ShopifyVariant] AS v WHERE v.[SyncProdId] IN( SELECT s.[SyncId]  FROM [AshleyOriginal].[dbo].[ShopifyExport] AS s   WHERE s.[ComplexSku] NOT IN( SELECT p.[ComplexSku]   FROM[AshleyOriginal].[dbo].[ProductImportedAPI] AS p   WHERE p.[ComplexSku] IS NOT NULL ))");
            }

            return res;
        }

        public async Task<List<ShopifyVariant>> ShopifyGetVariants(long syncId)
        {
            List<ShopifyVariant> res = null;
            using (var cn = new SqlConnection(ashleysql))
            {
                res = (List<ShopifyVariant>)await cn.ExecuteQueryAsync<ShopifyVariant>("Select  [Id],[SyncId],[SyncProdId],[SyncVariantId] from [ShopifyVariant] where SyncId=@SyncId;", new { SyncId = syncId});
            }
            return res;
        }

         public async Task<int> ShopifyVariantProductUpdateOrInsert(ShopifyVariant variant)
        {
            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
                res =await cn.ExecuteNonQueryAsync("UPDATE ShopifyVariant SET SyncId=@SyncId, SyncProdId=@SyncProdId, " +
                    "SyncVariantId=@SyncVariantId "+
                        " where SyncId=@SyncId and SyncProdId=@SyncProdId and SyncVariantId=@SyncVariantId;", new { 
                            Id=variant.Id, 
                            SyncId = variant.SyncId,
                            SyncProdId=variant.SyncProdId,
                            SyncVariantId=variant.SyncVariantId
                        });
                if (res == 0)
                {
                    res = await cn.ExecuteNonQueryAsync("INSERT INTO ShopifyVariant(Id, SyncId, SyncProdId, SyncVariantId) " +
                            " VALUES(@Id, @SyncId, @SyncProdId, @SyncVariantId)", new
                            {
                                Id = variant.Id,
                                SyncId = variant.SyncId,
                                SyncProdId = variant.SyncProdId,
                                SyncVariantId = variant.SyncVariantId
                            });
                }
            }
            return res;
        }

        public async Task<int> ProductUpdateFullDirect(string sku, string dataFulljson)
        {
            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
                res = await cn.ExecuteNonQueryAsync("UPDATE ProductImported SET FullData =@dataFulljson where Sku=@Sku;", new { Sku = sku, dataFulljson = dataFulljson});
            }

            return res;
        }

        public int ProductAvalableSubscribeUpdate(string sku)
        {
            bool isSubscribed = GetSubscribed(sku);

            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
                res = cn.ExecuteNonQuery("UPDATE ProductImported SET Subscribe =@Subscribe  where  Sku =@Sku; ", new { Subscribe = !isSubscribed, Sku =  sku});
            }
            return res;
        }

        public  async Task<int> ProductUpdateListDirect(ItemStatusWeeklyResultsDirectDB product)
        {
            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
                var where = new QueryGroup(new QueryField[] { 
                    new QueryField("Sku", product.Sku), 
                    new QueryField("Customer", product.Customer) 
                });

                res = await cn.UpdateAsync("[dbo.ItemStatusWeeklyResultsDirect]",product,where);

                //                res = await cn.ExecuteNonQueryAsync ("UPDATE ItemStatusWeeklyResultsDirect SET ItemFreight=@ItemFreight,ItemSellPrice=@ItemSellPrice,Status=Status,"+
                //" Description=@Description,week1Date=@week1Date, "+
                //" week1Qty=@week1Qty,week2Date=@week2Date,week2Qty=@week2Qty,week3Date=@week3Date,week3Qty=@week3Qty,"+
                //" week4Date=@week4Date,week4Qty=@week4Qty,week5Date=@week5Date,week5Qty=@week5Qty,"+
                //" week6Date=@week6Date,week6Qty=@week6Qty,week7Date=@week7Date,"+
                //" week7Qty=@week7Qty,itemCubesFt=@itemCubesFt,itemCubesM=@itemCubesM"+
                //" Warehouse=@Warehouse,Customer=@Customer,ItemStatusWeeklyResultsDirectId=@ItemStatusWeeklyResultsDirectId,DateUpdated=@DateUpdated"+
                //" where Sku=@Sku;  ",
                //                    new { ItemFreight=product.itemFreight,  });
                if (res == 0)
                {
                    product.ItemStatusWeeklyResultsDirectId = Guid.NewGuid();

                   var result = await cn.InsertAsync("[dbo.ItemStatusWeeklyResultsDirect]",product);

                    if (result != null) return 1;
                    
                }
            }
            return res;
        }
        public  async Task<int> ProductUpdateFullDirectCustomer(ProductAvailableDTO product, string dataFulljson,string category,string status, string seriesId, string brand,string customer)
        {
            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
                try
                {
                    res = await cn.ExecuteNonQueryAsync("UPDATE ProductImportedCustomer SET FullData =@Data, " +
                        "seriesId=@SeriesId, LastUpdateFull=GETDATE(),Category=@Category, Status=@Status, BrandName=@Brand " +
                        "where Sku=@Sku and Customer=@Customer;  UPDATE STATE SET [LastDirectImportSku]=@Sku where Customer=@Customer;",
                        new { Sku = product.Sku, Data = dataFulljson, SeriesId = seriesId, Category = category, Status = status, Customer = customer,Brand=brand });
                

                await cn.ExecuteNonQueryAsync("BEGIN \r\n" +
                "IF NOT EXISTS(SELECT * FROM ProductAvailableCustomer WHERE Sku = @Sku AND Price = @Price AND Quantity = @Quantity AND " +
                "IsOutOfStock=@IsOutOfStock AND Unavailable=@Unavailable AND Warehouse=@Warehouse AND Customer=@Customer ) " +
                "BEGIN \r\n" +
                "INSERT INTO ProductAvailableCustomer(Sku, Quantity, Price, LastUpdate,IsOutOfStock,Unavailable,Warehouse,Customer) " +
                " VALUES(@Sku, @Quantity, @Price, GETDATE(),@IsOutOfStock,@Unavailable,@Warehouse, @Customer)" +
                " \r\nEND " +
                "\r\nEND",
                new { Sku = product.Sku, Quantity = product.Quantity, Price = product.Price, IsOutOfStock = product.IsOutOfStock, 
                    Unavailable = product.Unavailable, Warehouse = product.Warehouse,  Customer=customer });
                }catch(Exception s)
                {
                    throw (s);
                }

            }
            return res;
        }
        public  async Task<int> ProductUpdateFullDirect(ProductAvailableDTO product, string dataFulljson,string category,string status, string seriesId)
        {
            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
                res = await cn.ExecuteNonQueryAsync("UPDATE ProductImported SET FullData =@Data, seriesId=@SeriesId, LastUpdateFull=GETDATE(), Category=@Category, Status=@Status where Sku=@Sku;  UPDATE STATE SET [LastDirectImportSku]=@Sku", new { Sku = product.Sku, Data = dataFulljson, SeriesId=seriesId, Category=category,Status=status });

                await cn.ExecuteNonQueryAsync("BEGIN \r\n" +
                "IF NOT EXISTS(SELECT * FROM ProductAvailable WHERE Sku = @Sku AND Price = @Price AND Quantity = @Quantity AND IsOutOfStock=@IsOutOfStock AND Unavailable=@Unavailable AND Warehouse=@Warehouse ) " +
                "BEGIN \r\n" +
                "INSERT INTO ProductAvailable(Sku, Quantity, Price, LastUpdate,IsOutOfStock,Unavailable,Warehouse) " +
                " VALUES(@Sku, @Quantity, @Price, GETDATE(),@IsOutOfStock,@Unavailable,@Warehouse)" +
                " \r\nEND " +
                "\r\nEND",
                new { Sku = product.Sku, Quantity = product.Quantity, Price = product.Price, IsOutOfStock = product.IsOutOfStock, Unavailable = product.Unavailable, Warehouse = product.Warehouse });

            }
            return res;
        }
      public  ProductImportedDTO GetProductBySkuDirectCustomer(string  sku)
        {
            ProductImportedDTO product = null;

            using (var cn = new SqlConnection(ashleysql))
            {
                
               var res = cn.ExecuteQuery<ProductImportedDTO>("Select top 1 sku,[Data],[LastUpdate],[FullData],[LastUpdateFull],[SeriesId],Dimensions,ProductNameCustom from ProductImportedCustomer where sku=@Sku", new { Sku=sku });
                if(res!=null)
                {
                    product = res.FirstOrDefault();
                }
            }

            return product;
        }
        public  ProductImportedDTO GetProductBySkuDirect(string  sku)
        {
            ProductImportedDTO product = null;

            using (var cn = new SqlConnection(ashleysql))
            {
                
               var res = cn.ExecuteQuery<ProductImportedDTO>("Select top 1 sku,[Data],[LastUpdate],[FullData],[LastUpdateFull],[SeriesId],Dimensions,ProductNameCustom from ProductImported where sku=@Sku", new { Sku=sku });
                if(res!=null)
                {
                    product = res.FirstOrDefault();
                }
            }

            return product;
        }

        public IEnumerable<SkuCategoryBrand> GetProductAllSkusDirectCustomer(string where="")
        {
            using (var cn = new SqlConnection(ashleysql))
            {
                    var res = cn.ExecuteQuery<SkuCategoryBrand>("Select Sku,Category,LastUpdateFull  from [ProductImportedCustomer] "+where+" order by sku desc");
                    return res;
            }
        }

        public IEnumerable<SkuCategoryBrand> GetProductAllSkusDirect()
        {
            using (var cn = new SqlConnection(ashleysql))
            {
               
                    var res = cn.ExecuteQuery<SkuCategoryBrand>("Select Sku,Category  from ProductImported  order by sku desc");
                    return res;
               
            }
        }

        public IEnumerable<ProductImportedDTO> GetProductDataAllDirect()
        {
            using (var cn = new SqlConnection(ashleysql))
            {

                var res = cn.ExecuteQuery<ProductImportedDTO>("Select " +
                    "[Sku],[Data],[LastUpdate], " +
                    " [SeriesId],[Category],[STATUS],Dimensions,ProductNameCustom,ComplexSku from ProductImported order by SeriesId");
                return res;
            }
        }

        public IEnumerable<ProductImportedDTO> GetProductFullDataAllDirect()
        {
            using (var cn = new SqlConnection(ashleysql))
            {

                var res = cn.ExecuteQuery<ProductImportedDTO>("Select " +
                    "[Sku],[FullData],[LastUpdateFull], " +
                    " [SeriesId],[Category],[Status],Dimensions,ProductNameCustom from ProductImported order by SeriesId,Sku");
                return res;
            }
        } 
         public IEnumerable<ProductImportedDTO> GetProductFullDataAllDirect(string[] skus)
        {
            using (var cn = new SqlConnection(ashleysql))
            {

                var res = cn.ExecuteQuery<ProductImportedDTO>("Select " +
                    "[Sku],[FullData],[LastUpdateFull], " +
                    " [SeriesId],[Category],[Status],Dimensions,ProductNameCustom,Boxes from ProductImported WHERE  [Sku] IN (@Skus)",
                        new { Skus = skus }
                    );
              
                return res;
            }
        }
         public IEnumerable<SkuBoxesDTO> GetSkuBoxesDTO(string[] skus)
        {
            using (var cn = new SqlConnection(ashleysql))
            {
                //var result = from p in ProductImported 
                //             where skus.Contains(p.ComplexSku)
                //             select new SkuBoxesDTO(){ Sku= p.ComplexSku, Boxes= p.Boxes };

                var res = cn.ExecuteQuery<SkuBoxesDTO>("Select " +
                    "[ComplexSku],Boxes,[CategoryWondersign] As Category, " +
                    " CASE WHEN (JSON_VALUE(CAST(FullData AS NVARCHAR(MAX)),'$.itemConsumerAssembly')='Assembly Required') THEN 1 ELSE 0 END AS [IsAssembly]  from ProductImported WHERE  [ComplexSku] IN (@Skus)",
                        new { Skus =  skus  }
                    );


                return res;
            }
        }
         public IEnumerable<SkuBoxesDTO> GetSkuBoxesDTOAll()
        {
            using (var cn = new SqlConnection(ashleysql))
            {
                var res = cn.ExecuteQuery<SkuBoxesDTO>("Select [ComplexSku],Boxes,[CategoryWondersign] As Category," +
                    " CASE WHEN (JSON_VALUE(CAST(FullData AS NVARCHAR(MAX)),'$.itemConsumerAssembly')='Assembly Required') THEN 1 ELSE 0 END AS [IsAssembly] "+
                    " from ProductImported" );
                return res;
            }
        }
         public IEnumerable<ProductImportedDTO> GetProductFullDataAllDirectCustomer(string[] skus,string customer)
        {
            using (var cn = new SqlConnection(ashleysql))
            {
                var res = cn.ExecuteQuery<ProductImportedDTO>("Select " +
                    "[Sku],[FullData],[LastUpdateFull], " +
                    " [SeriesId],[Category],[Status],Dimensions,ProductNameCustom,Boxes from ProductImported " +
                    " Where Customer=@Customer  and [Sku] IN (@Skus) ",
                        new { Skus = skus,Customer = customer }
                    );
              
                return res;
            }
        }
        
        public IEnumerable<ProductImportedDTO> GetProductFullDataAllDirectWithStatusNCCustomer(string customer)
        {
            using (var cn = new SqlConnection(ashleysql))
            {
                
                    var res = cn.ExecuteQuery<ProductImportedDTO>("Select [Sku],[FullData],[LastUpdateFull], " +
                        " [SeriesId],[Category],[Status],[BrandName],ProductName,[ComplexSku],[Sync2BC],[SyncError]," +
                        "[CategoryWondersign],Sync2BCdate,Dimensions,ProductNameCustom from ProductImportedCustomer " +
                        "Where Status in ('N','C') and Customer=@Customer order by SeriesId,Sku", new { Customer = customer });

                    return res;
            }
        }
        public IEnumerable<ProductImportedDTO> GetProductFullDataAllDirectWithStatusNC()
        {
            using (var cn = new SqlConnection(ashleysql))
            {
                
                    var res = cn.ExecuteQuery<ProductImportedDTO>("Select [Sku],[FullData],[LastUpdateFull], " +
                        " [SeriesId],[Category],[Status],[BrandName],ProductName,[ComplexSku],[Sync2BC],[SyncError],[CategoryWondersign],Sync2BCdate,Dimensions,ProductNameCustom from ProductImported " +
                        "Where Status in ('N','C') order by SeriesId");

                    return res;
            }
        }

        public (int, int?) GetQuantityChanged(string sku)
        {
            string q = "SELECT TOP(2) [Quantity]" +
             "FROM ProductAvailable where sku=@Sku order by [LastUpdate] desc";


            using (var cn = new SqlConnection(ashleysql))
            {

                var res = cn.ExecuteQuery<ProductAvailableDTO>(q, new { Sku = sku }).ToList();
                if (res != null)
                {
                    if(res.Count == 2)
                    {
                        int?  updaedQuantity = res[1].Quantity - res[0].Quantity;
                        return new NewStruct(1, updaedQuantity);
                    }
                }
            }

            return (0, 0);
        }

        public bool GetSubscribed(string sku)
        {
           
                ProductImportedDTO product = null;

                using (var cn = new SqlConnection(ashleysql))
                {
                    var res = cn.ExecuteQuery<ProductImportedDTO>("Select top 1 [Subscribe] from ProductImported where sku=@Sku", new { Sku = sku });
                    if (res != null)
                    {
                        product = res.FirstOrDefault();
                    }
                }

            return product.Subscribe;// == null ? false : product.Subscribe;
        }


        public int GetQuantity(string sku)
        {
            string q = "SELECT TOP(2) [Quantity]" +
             "FROM ProductAvailable where sku=@Sku order by [LastUpdate] desc";


            using (var cn = new SqlConnection(ashleysql))
            {

                var res = cn.ExecuteQuery<ProductAvailableDTO>(q, new { Sku = sku }).ToList();
                if (res != null)
                {
                    if (res.Count == 2)
                    {
                       // int? updaedQuantity = - res[0].Quantity;
                        return (int)res[1].Quantity;
                    }
                }
            }

            return 0;
        }

        #endregion

        #region API

        public async Task<int> ProductFullUpdateApi(string sku, string datajson, string category, string seriesId)
        {
            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
                res = await cn.ExecuteNonQueryAsync("UPDATE ProductImportedAPI SET [FullData] =@FullData, LastUpdateFull =GETDATE() , Category=@Category, SeriesId=@SeriesId where Sku=@Sku;  UPDATE [STATE] SET LastApiImportSku=@Sku; ", new { Sku = sku, FullData = datajson, Category = category, SeriesId = seriesId });
            }

            return res;
        }

        public async Task<int> ProductUpdateOrInsertApi(ProductAPI prod, string datajson,string complexSku,string productName, int page, string customer)
        {
            string cat = prod.navigableCategories.LastOrDefault();
            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
                res = await cn.ExecuteNonQueryAsync("UPDATE ProductImportedAPI SET Data =@Data, LastUpdate =GETDATE(),LastUpdateFull =GETDATE(),[Status]=@Status, Category=@Category," +
                    "BrandName=@Brand,ComplexSku=@ComplexSku,ProductName=@ProductName where Sku=@Sku; " +
                    "UPDATE [STATE] SET PageLoadProductAPI=@PageLoadProductAPI Where Customer=@Customer;",
                    new { Sku = prod.sku, Data = datajson,Status=prod.status,PageLoadProductAPI = page,Category=cat,
                        Brand=prod.brandName,ComplexSku=complexSku,ProductName=productName,Customer=customer });

                if (res <= 1)
                {
                    res = await cn.ExecuteNonQueryAsync("Insert into ProductImportedAPI (Sku, Data, LastUpdate,[Status],Category,BrandName,ComplexSku,ProductName,LastUpdateFull) " +
                              "values (@Sku, @Data, GETDATE(),@Status,@Category,@Brand,@ComplexSku,@ProductName,GETDATE());" +
                              " UPDATE [STATE] SET PageLoadProductAPI=@PageLoadProductAPI Where Customer=@Customer;", 
                              new { Sku = prod.sku, Data = datajson,Status=prod.status,PageLoadProductAPI = page,Category=cat, 
                                  Brand = prod.brandName, ComplexSku = complexSku, ProductName = productName,Customer=customer });
                }
            }

            return res;
        }

        public async Task<int> PackageUpdateOrInsertApi(PackageApiPaged prod, string datajson, string datafullJson,string brandName,string complexSku,string productName)
        {
            string cat = prod.navigableCategories.LastOrDefault();
            int res = 0;
            using (var cn = new SqlConnection(ashleysql))
            {
                res = await cn.ExecuteNonQueryAsync("UPDATE ProductImportedAPI SET Data =@Data,FullData=@FullData,LastUpdateFull=GETDATE(), LastUpdate =GETDATE(),[Status]=@Status, Category=@Category, SeriesId=@SeriesId, BrandName=@BrandName,ComplexSku=@ComplexSku,ProductName=@ProductName  where Sku=@Sku; ", new { Sku = prod.id, Data = datajson,FullData=datafullJson, Status = prod.status,  Category = cat, SeriesId=prod.packageSeries , BrandName =brandName, ComplexSku = complexSku, ProductName = productName });

                if (res < 1)
                {
                    res = await cn.ExecuteNonQueryAsync("Insert into ProductImportedAPI (Sku, Data, LastUpdate,[Status],Category,LastUpdateFull,FullData,SeriesId,BrandName,ComplexSku,ProductName) " +
                              "values (@Sku, @Data, GETDATE(),@Status,@Category,GETDATE(),@FullData,@SeriesId,@BrandName,@ComplexSku,@ProductName);  ", new { Sku = prod.id, Data = datajson, FullData=datafullJson, Status = prod.status,   Category = cat,SeriesId= prod.packageSeries,   BrandName = brandName, ComplexSku=complexSku,ProductName=productName });
                }
            }

            return res;
        }

        /// <summary>
        /// API
        /// </summary>
        /// <param name="selectAllnull"></param>
        /// <returns></returns>
        public  IEnumerable<SkuCategoryBrand> GetProductAllSkus(bool selectAllnull=false,string status= "where [status] in ('Current','New')")
        {

            using (var cn = new SqlConnection(ashleysql))
            {
                if (selectAllnull)
                {
                    var res = cn.ExecuteQuery<SkuCategoryBrand>("Select Sku,Category,BrandName,ComplexSku,ProductName from ProductImportedApi where [LastUpdateFull] is null;");
                    return res;
                }
                else
                {
                    var res = cn.ExecuteQuery<SkuCategoryBrand>("Select Sku,Category,BrandName,ComplexSku,ProductName from ProductImportedApi  " + status);
                    return res;
                }
            }
        }

          public List<FurnitureCommon.ProductDirect> GetProductFullAllCustomer(string customer)
        {
            List<FurnitureCommon.ProductDirect> prodDetailList = new List<FurnitureCommon.ProductDirect>();


            IEnumerable<ProductImportedDTO> prodsDTO = null;
            using (var cn = new SqlConnection(ashleysql))
            {
                prodsDTO = cn.ExecuteQuery<ProductImportedDTO>("Select " +
                    "pd.[Sku],pd.[Data],pd.[LastUpdate],pd.[FullData], pd.[ProductName]," +
                    "pd.[LastUpdateFull],pd.[SeriesId],pd.[Category],pd.[Status], pd.BrandName from ProductImportedCustomer pd " +
                     "  where Customer=@Customer  ",new { Customer=customer});//pd.status in ('C','N','T') ");

            }
            int cnt = 0;
            foreach (var prod in prodsDTO)
            {
                if (prod.FullData != null)
                {
                    var prodFull = JsonConvert.DeserializeObject<FurnitureCommon.ProductDirect>(prod.FullData);
                    prodFull.ComplexSku = prod.ComplexSku;
                    prodFull.ProductName = prod.ProductName;
                    prodFull.SyncError = prod.SyncError;
                    prodFull.Sync2BC = prod.Sync2BC;
                    prodFull.BrandName = prod.BrandName;
                    prodFull.Cnt = cnt;
                    prodFull.Sync2BC = prod.Sync2BC;
                    prodFull.SyncError = prod.SyncError;

                    prodDetailList.Add(prodFull);
                    cnt++;
                }
            }

            return prodDetailList;

        }


        public List<FurnitureCommon.ProductDirect> GetProductFullAll()
        {
            List<FurnitureCommon.ProductDirect> prodDetailList = new List<FurnitureCommon.ProductDirect>();


            IEnumerable<ProductImportedDTO> prodsDTO = null;
            using (var cn = new SqlConnection(ashleysql))
            {
                prodsDTO = cn.ExecuteQuery<ProductImportedDTO>("Select " +
                    "pd.[Sku],pd.[Data],pd.[LastUpdate],pd.[FullData], pd.[ProductName]," +
                    "pd.[LastUpdateFull],pd.[SeriesId],pd.[Category],pd.[Status], pd.BrandName from ProductImported pd ");
                // + " pd   where pd.status in ('C','N','T') ");

            }
            int cnt = 0;
            foreach (var prod in prodsDTO)
            {
                if (prod.FullData != null)
                {
                    var prodFull = JsonConvert.DeserializeObject<FurnitureCommon.ProductDirect>(prod.FullData);
                    prodFull.ComplexSku = prod.ComplexSku;
                    prodFull.ProductName = prod.ProductName;
                    prodFull.SyncError = prod.SyncError;
                    prodFull.Sync2BC = prod.Sync2BC;
                    prodFull.BrandName = prod.BrandName;
                    prodFull.Cnt = cnt;
                    prodFull.Sync2BC = prod.Sync2BC;
                    prodFull.SyncError = prod.SyncError;

                    prodDetailList.Add(prodFull);
                    cnt++;
                }
            }

            return prodDetailList;

        }

        public List<ProductImportedDTO> GetAllProductImportDetailByCustomer(string customer)
        {
            List<ProductImportedDTO> prodDetailList = new List<ProductImportedDTO>();


            IEnumerable<ProductImportedDTO> prodsDTO = null;
            using (var cn = new SqlConnection(ashleysql))
            {
                prodsDTO = cn.ExecuteQuery<ProductImportedDTO>("SELECT *  FROM [ProductImportedCustomer] Where Customer=@Customer",new { Customer=customer});
          

            }
            if (prodsDTO != null && prodsDTO.Count() > 0)
            {
                prodDetailList.AddRange(prodsDTO);
            }
           

            return prodDetailList;

        }


        public int ProductAPISetLastUpdatedFull(DateTime? fullUpdate, bool isPackage=false)
        {
            using (var cn = new SqlConnection(ashleysql))
            {
                if (isPackage)
                {
                    return cn.ExecuteNonQuery("UPDATE ProductImportedAPI SET [LastUpdateFull] =@fullUpdate Where sku LIKE 'PKG%'; ", new { fullUpdate = fullUpdate });
                }
                    
                    return cn.ExecuteNonQuery("UPDATE ProductImportedAPI SET [LastUpdateFull] =@fullUpdate Where sku not LIKE 'PKG%'; ", new { fullUpdate = fullUpdate });

            }
        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="sku"></param>
        /// <param name="status">Discontinued,New,Current</param>
        /// <returns></returns>
        public int ProductSetStatus(string sku,string status)
        {
            
            using (var cn = new SqlConnection(ashleysql))
            { 
                return cn.ExecuteNonQuery("UPDATE ProductImportedAPI SET [Status] =@status, LastUpdateFull=GETDATE(),[LastUpdate]=GEtDATE()  Where   sku=@sku; " +
                    "UPDATE ProductImported SET [Status] =@shortStatus, LastUpdateFull=GETDATE(),[LastUpdate]=GEtDATE()  Where   sku=@sku;", new { sku = sku,status=status,shortStatus=status.Substring(0,1) });
            }

        }
        public int ProductAPISetStatusDiscontinued(DateTime? fullUpdate, bool isPackage=false)
        {
            
            using (var cn = new SqlConnection(ashleysql))
            { 
                if (isPackage)
                {
                    return cn.ExecuteNonQuery("UPDATE ProductImportedAPI SET [Status] ='Discontinued' Where LastUpdateFull= @fullUpdate and  sku LIKE 'PKG%'; ", new { fullUpdate = fullUpdate });
                }
                return  cn.ExecuteNonQuery("UPDATE ProductImportedAPI SET [Status] ='Discontinued' Where LastUpdateFull= @fullUpdate and  sku not LIKE 'PKG%'; ",new { fullUpdate = fullUpdate }); 
            }

        }

        public List<FurnitureCommon.ProductDirect> GetProductAllLastUpdated()
        {
            List<FurnitureCommon.ProductDirect> prodDetailList = new List<FurnitureCommon.ProductDirect>();


            IEnumerable<ProductImportedDTO> prodsDTO = null;
            using (var cn = new SqlConnection(ashleysql))
            {
                prodsDTO = cn.ExecuteQuery<ProductImportedDTO>("Select " +
                    "pd.[Sku],pd.[Data],pd.[LastUpdate],pd.[FullData]," +
                    "pd.[LastUpdateFull],pd.[SeriesId],pd.[Category],pd.[Status],pd.ProductName, pd.BrandName from ProductImported  pd "); 
//                    " inner join[ProductImportedAPI] pa ON pd.sku = pa.sku where pa.lastupdate > pd.[LastUpdateFull]  and pa.status in ('Current','New') ");
               
            }
            int cnt = 0;
            foreach (var prod in prodsDTO)
            {
                if (prod.FullData != null)
                {
                    var prodFull = JsonConvert.DeserializeObject<FurnitureCommon.ProductDirect>(prod.FullData);
                    prodFull.ComplexSku = prod.ComplexSku;
                    prodFull.ProductName = prod.ProductName;
                    prodFull.SyncError = prod.SyncError;
                    prodFull.Sync2BC = prod.Sync2BC;
                    prodFull.BrandName = prod.BrandName;
                    prodFull.Cnt = cnt;
                    prodFull.Sync2BC = prod.Sync2BC;
                    prodFull.SyncError = prod.SyncError;

                    prodDetailList.Add(prodFull);
                    cnt++;
                }
            }

            return prodDetailList;

        }

        /// <summary>
        /// API
        /// </summary>
        /// <param name="selectAllnull"></param>
        /// <returns></returns>
        public IEnumerable<SkuCategoryBrand> GetProductAllSkusLastUpdated()
        {

            using (var cn = new SqlConnection(ashleysql))
            {
                    var res = cn.ExecuteQuery<SkuCategoryBrand>("SELECT pa.Sku,pa.Category,pa.BrandName,pd.ComplexSku,pd.ProductName "+
                "FROM[ProductImported] pd right join[ProductImportedAPI] pa ON pd.sku = pa.sku where(pa.lastupdate > pd.[LastUpdateFull] or  pd.sku is null) and pa.status in ('Current', 'New') "); /// 'Tentative'
                    return res;
            }
        }
         public IEnumerable<ProductImportedDTO> GetProductAllCustomer(string customer,bool includePKG=false)
        {
            string where = "";
            if(!includePKG)
            {
                where =" and  sku not like 'PKG%' ";
            }
            using (var cn = new SqlConnection(ashleysql))
            {
                    var res = cn.ExecuteQuery<ProductImportedDTO>("Select " +
                        "[Sku],[Data],[LastUpdate],[FullData]," +
                        "[LastUpdateFull],[SeriesId],[Category],[Status],ComplexSku,ProductName,ProductNameCustom from ProductImportedCustomer where Customer=@Customer "+where,new { Customer = customer } );
                
                return res;

            }
        }
       
        public CoasterProductImportedDTO GetCoasterProductByNumber(string productNumber)
        {
            using (var cn = new SqlConnection(ashleysql))
            {
                var res = cn.ExecuteQuery<CoasterProductImportedDTO>("Select top 1 * from CoasterProductImported where sku=@ProductNumber", new { ProductNumber = productNumber });
                return res.FirstOrDefault();
            }
        }
        public IEnumerable<CoasterProductImportedDTO> GetCoasterProductAll(string customer)
        {
            using (var cn = new SqlConnection(ashleysql))
            {
                var res = cn.ExecuteQuery<CoasterProductImportedDTO>("Select * from CoasterProductImported where Customer=@Customer OR 1=1", new { Customer = customer });
                return res;
            }
        }

        public async Task<IEnumerable<CoasterProductImportedDTO>> GetCoasterProductNotDiscontinued(string customer)
        {
            using (var cn = new SqlConnection(ashleysql))
            {
                return await cn.ExecuteQueryAsync<CoasterProductImportedDTO>("Select * from CoasterProductImported where isnull(isdiscontinued, 0)=0 AND (Customer=@Customer OR 1=1) ", new { Customer = customer });
            }
        }

        public IEnumerable<CoasterProductImportedDTO> GetCoasterProductAllOrderedBy(string customer, string fieldForGrouping)
        {
            using (var cn = new SqlConnection(ashleysql))
            {
                var res = cn.ExecuteQuery<CoasterProductImportedDTO>("Select * from CoasterProductImported where Customer=@Customer OR 1=1 order by " + fieldForGrouping, new { Customer = customer });
                return res;
            }
        }
        public IEnumerable<CoasterProductImportedDTO> GetCoasterProductDuplicated(string customer)
        {
            using (var cn = new SqlConnection(ashleysql))
            {
                var res = cn.ExecuteQuery<CoasterProductImportedDTO>("Select * from CoasterProductImported where (Customer=@Customer OR 1=1) AND isDuplicatedName=1 order by ProductName", new { Customer = customer });
                return res;
            }
        }
        public async Task<bool> IsCoasterProductAlreadyInDB(string sku)
        {
            using (var cn = new SqlConnection(ashleysql))
            {
                var res = await cn.ExecuteQueryAsync<int>("Select count(*) from CoasterProductImported where sku=@Sku", new { Sku=sku });                
                return res.First()>0;
            }
        }
        public async Task SetCoasterProductDiscontinued(string sku, bool isDiscontinued, string fullData)
        {
            using (var cn = new SqlConnection(ashleysql))
            {
                await cn.ExecuteNonQueryAsync("UPDATE CoasterProductImported SET isDiscontinued = @IsDiscontinued, FullData=@FullData where sku=@Sku", new { Sku = sku, IsDiscontinued= isDiscontinued, FullData = fullData });
            }
        }
        public async Task<int> SetCoasterProductFieldForGrouping(string sku, string fieldForGrouping)
        {
            using (var cn = new SqlConnection(ashleysql))
            {
                return await cn.ExecuteNonQueryAsync("UPDATE CoasterProductImported SET fieldForGrouping = @fieldForGrouping where sku=@Sku", new { Sku = sku, fieldForGrouping = fieldForGrouping });
            }
        }
        public async Task SetCoasterProductNameWithNoColor(string sku, string productNameNoColor)
        {
            using (var cn = new SqlConnection(ashleysql))
            {
                await cn.ExecuteNonQueryAsync("UPDATE CoasterProductImported SET ProductNameNoColor = @ProductNameNoColor where sku=@Sku", new { Sku = sku, ProductNameNoColor = productNameNoColor });
            }
        }
    
        public async Task<int> SetCoasterProductFieldForGroupingValue()
        {
            using (var cn = new SqlConnection(ashleysql))
            {
              return  await cn.ExecuteNonQueryAsync("UPDATE CoasterProductImported SET FieldForGrouping = Collection + '' + GroupNumber; ");
            }
        }

        public IEnumerable<ProductImportedDTO> GetProductAllApi(bool includePKG=false)
        {
            string where = "";
            if(!includePKG)
            {
                where ="  where sku not like 'PKG%' ";
            }
            using (var cn = new SqlConnection(ashleysql))
            {
               
                    var res = cn.ExecuteQuery<ProductImportedDTO>("Select " +
                        "[Sku],[Data],[LastUpdate],[FullData]," +
                        "[LastUpdateFull],[SeriesId],[Category],[Status],ComplexSku from ProductImportedApi "+where  );
                
                return res;

            }
        }
        public IEnumerable<ProductImportedDTO> GetProductAllApiReal()
        {
            using (var cn = new SqlConnection(ashleysql))
            {

                var res = cn.ExecuteQuery<ProductImportedDTO>("Select " +
                    "[Sku],[Data],[LastUpdate],[FullData]," +
                    "[LastUpdateFull],[SeriesId],[Category],[Status] from ProductImportedApi where sku not like 'PKG%' and ([Status] in ('Current','New'))");

                return res;

            }
        }
        public async Task<int> UpdateCoasterDuplicatedProductName(string sku, string newName)
        {
            using (var cn = new SqlConnection(ashleysql))
            {
                var sqlStr = "Select count(*) from CoasterProductImported where ProductName=@ProductName and sku<>@Sku ";
                var res = await cn.ExecuteScalarAsync<int>(sqlStr, new {ProductName= newName, Sku = sku });
                if (res == 0)
                {
                    await cn.ExecuteNonQueryAsync("UPDATE CoasterProductImported SET ProductName=@ProductName, ProductNameForDuplicate=@ProductName, LastUpdate=GETDATE(), isDuplicatedName = 0 where sku=@Sku", new { Sku = sku, ProductName = newName });
                    return 1;
                }
                return 2;
            }
        }

        /// <summary>
        /// deprecated
        /// </summary>
        /// <param name="coasterProduct"></param>
        /// <param name="freight"></param>
        /// <param name="sbLogg"></param>
        /// <returns></returns>
        public async Task<int> AddCoasterProductToProductDirect(CoasterProductImportedDTO coasterProduct, float freight , StringBuilder sbLogg)
        {
            if (coasterProduct.isDuplicatedName) return -1;
            
            ProductDirect productDirect = new ProductDirect();
            var coasterProductView = GetProcessedCoasterProduct(coasterProduct,sbLogg);
            var productFromAPI = coasterProductView.ProductFromAPI;
            string productName = (string.IsNullOrEmpty(coasterProduct.ProductNameForDuplicate)) ? coasterProduct.ProductName : coasterProduct.ProductNameForDuplicate;

            if (string.IsNullOrEmpty(coasterProductView.MainImageURL))
            {
                coasterProductView.MainImageURL = "http://furniture.orange5.com/Images/image-coming-soon.jpg";
            }

            productDirect.AllPrice = new ExtPriceProductAPI();
            productDirect.AllPrice.basePrice = (float)coasterProduct.Price;
            productDirect.AllPrice.sku = coasterProductView.Sku;
            productDirect.AllPrice.netPriceBeforeFreight = 0;
            productDirect.AllPrice.freight = freight;//using
            productDirect.AllPrice.expressFreight = 0;//using


            productDirect.itemStatusChangedDate = coasterProduct.LastUpdate.Value;
            productDirect.statusCode = coasterProduct.isDiscontinued ? "D" : "C";
            productDirect.statusDescription = coasterProduct.isDiscontinued ? "Discontinued" : "Current";

            productDirect.alternateDescription3 = coasterProduct.FieldForGrouping; // "short description"
            productDirect.BrandName = "Coaster";  // coasterProduct.SubBrandName;
            productDirect.defaultNavigableCategory = coasterProduct.Category;
            productDirect.color = productFromAPI.MainColor;
            productDirect.colorSet = new string[] { };
            productDirect.sku = coasterProductView.Sku;
            productDirect.ComplexSku = coasterProductView.Sku;
            productDirect.customStyle = coasterProduct.Style;
            productDirect.style = coasterProduct.Style;
            productDirect.Dimensions = coasterProduct.Dimensions;
            productDirect.standardShippingWeight = (float) productFromAPI.BoxWeight;
            productDirect.friendlyDescription = productName;
            productDirect.image = coasterProductView.MainImageURL;
            productDirect.imageSet = coasterProductView.ImageURLs.ToArray();
            productDirect.itemColorSwatch = "";// url to picture of texture.
            productDirect.isCommodity = true;
            productDirect.unitOfMeasure = "EA";
            productDirect.metricCubes = (float)productFromAPI.Cubes;
            productDirect.priceInfo = new Priceinfo[]
            {
               new Priceinfo(){ itemPrice = (float)coasterProduct.Price, 
                   itemNumber=coasterProductView.Sku}
            };
            productDirect.itemComponentQuantities = new Itemcomponentquantity[] { };

            productDirect.productAvailabilityInfo = new ProductavailabilityinfoDirect[]
            {
                new ProductavailabilityinfoDirect(){
                firstDate = coasterProduct.LastUpdate.Value,
                firstDateQty = coasterProduct.InventoryCount,
                itemNumber = coasterProduct.Sku
            }
            };

            var productSize = CoasterProductAPIUtils.GetSizeForProduct(productFromAPI);
            if (productSize != null)
            {
                productDirect.standardDepth = (float)productSize.Length;//need size
                productDirect.standardHeight = (float)productSize.Height;//need size
                productDirect.standardWidth = (float)productSize.Width;//need size
            }
            var boxSize = CoasterProductAPIUtils.GetBoxSizeForProduct(productFromAPI);
            if (boxSize != null)
            {
                productDirect.standardCartonDepth = (float)boxSize.Length;//need size
                productDirect.standardCartonHeight = (float)boxSize.Height;//need size
                productDirect.standardCartonWidth = (float)boxSize.Width;//need size
            }

            productDirect.itemDescription = coasterProductView.Description; //long description;
            productDirect.productDetails = null;

            productDirect.qtyPerBox = productFromAPI.PackQty;
            productDirect.seriesName = coasterProduct.Collection;
            productDirect.seriesID = coasterProduct.FieldForGrouping;
            productDirect.upc = productFromAPI.Upc;

            // dir.priceInfo = new [] Priceinfo;
            // Variantitem[] variantItems

            // public Itemcomponentquantity[] itemComponentQuantities { get; set; }
            //public Packageitemquantitylist[] packageItemQuantityList { get; set; }

           var updated = await ProductUpdateOrInsertDirectFull(new ProductAvailableDTO()
            {
                Sku = productDirect.sku,
                IsOutOfStock = coasterProduct.InventoryCount<=0,
                Quantity = coasterProduct.InventoryCount,
                Price = (float) coasterProduct.Price,
                Unavailable = coasterProduct.InventoryCount <= 0,
                Warehouse = ""
            }, JsonConvert.SerializeObject(productDirect, Formatting.Indented),coasterProduct.Category,
            productDirect.statusCode,coasterProduct.FieldForGrouping,productDirect.BrandName,
            productDirect.sku, productName);
 
            return updated;

        }
       
         
       

        public IEnumerable<ProductImportedDTO> GetPackageAllApi(string statusin="")
        {

            using (var cn = new SqlConnection(ashleysql))
            {

                if(!String.IsNullOrEmpty(statusin))
                {
                    statusin = " and([Status] in (" + statusin + ")) ";
                }

                var res = cn.ExecuteQuery<ProductImportedDTO>("Select " +
                    "[Sku],[Data],[LastUpdate],[FullData]," +
                    "[LastUpdateFull],[SeriesId],[Category],[Status] from ProductImportedApi where sku  like 'PKG%' "+statusin);

                return res;
            }
        }

        public IEnumerable<ProductImportedDTO> GetProductAll()
        {
            using (var cn = new SqlConnection(ashleysql))
            {
                var res = cn.ExecuteQuery<ProductImportedDTO>("Select " +
                    "[Sku],[Data],[LastUpdate],[FullData]," +
                    "[LastUpdateFull],[SeriesId],[Category],[Status],[ComplexSku], BrandName, [CategoryWondersign], [Subscribe] from ProductImported where [Status]='C' Or [Status]='N'");
                return res;
            }
        }

        public List<int> GetDiscontinuedProductAll()
        {
            using (var cn = new SqlConnection(ashleysql))
            {
                var res = cn.ExecuteQuery<int>("Select [Sync2BC] from ProductImported where [Status]='D' and Sync2bc is not null ");

                return new List<int>( res );
            }
        }
            public List<SkuCategoryBrand> GetDiscontinuedProductSkuAllCustomer(string customer)
        {
            using (var cn = new SqlConnection(ashleysql))
            {
                var res = cn.ExecuteQuery<SkuCategoryBrand>("Select [ComplexSKU],SKU from ProductImportedCustomer where [Status]='D' and Customer=@Customer ",
                    new { Customer=customer}
                    );

                return new List<SkuCategoryBrand>( res );
            }
        }
         public List<SkuCategoryBrand> GetDiscontinuedProductSkuAll()
        {
            using (var cn = new SqlConnection(ashleysql))
            {
                var res = cn.ExecuteQuery<SkuCategoryBrand>("Select [ComplexSKU],SKU from ProductImported where [Status]='D' ");

                return new List<SkuCategoryBrand>( res );
            }
        }
           public List<SkuCategoryBrand> GetDiscontinuedProductSkuAPIAll()
        {
            using (var cn = new SqlConnection(ashleysql))
            {
                var res = cn.ExecuteQuery<SkuCategoryBrand>("Select [ComplexSKU],SKU from ProductImportedAPI where [Status]='Discontinued' ");

                return new List<SkuCategoryBrand>( res );
            }
        }
        public async Task<List<string>> GetProductsImportedSKUOutOfStock()
        {
            using (var cn = new SqlConnection(ashleysql))
            {
                var sql = @"SELECT ProductImported.ComplexSku FROM ProductImported 
                            where 
                            (select top 1 pra.IsOutOfStock from ProductAvailable as pra where pra.sku = ProductImported.Sku order by LastUpdate desc) = 1
                            and (ProductImported.Status='C' Or ProductImported.Status='N')";
                var result =  await cn.ExecuteQueryAsync<string>(sql);
                return result.ToList();
            }
        }

        public void SetBrandNameForSku(string sku, string brandName)
        {
            using (var cn = new SqlConnection(ashleysql))
            {
                cn.Open();
                SqlCommand comm = new SqlCommand() { Connection = cn, CommandText= "UPDATE ProductImported SET BrandName=@BrandName WHERE sku=@sku;" } ;
                comm.Parameters.AddWithValue("@sku", sku);
                comm.Parameters.AddWithValue("@BrandName", brandName);
                comm.ExecuteNonQuery();
                cn.Close();
            }
        }

        public void UpdateBrandNamesForProductsImported()
        {
            var productsAPI = GetProductAllApi();
            Dictionary<string, string> skuBrand = new Dictionary<string, string>();
            foreach (var product in productsAPI)
            {
                var dataObject = Newtonsoft.Json.Linq.JObject.Parse(product.Data);
                if (dataObject["brandName"] != null)
                {
                    skuBrand.Add(product.Sku, dataObject["brandName"].ToString());
                }
            }

            foreach (var sku in skuBrand.Keys)
            {
                SetBrandNameForSku(sku, skuBrand[sku]);
            }
            var productsImported = GetProductAll();
            foreach (var prodWithNoBrand in productsImported.Where(x => string.IsNullOrEmpty(x.BrandName)).ToArray<ProductImportedDTO>())
            {
                
                string seria = prodWithNoBrand.Sku.Substring(0, 3);
                var prodWithBrand = productsImported.FirstOrDefault(x => x.Sku.StartsWith(seria) && !string.IsNullOrEmpty(x.BrandName));
                if (prodWithBrand != null)
                {
                    SetBrandNameForSku(prodWithNoBrand.Sku, prodWithBrand.BrandName);
                }
                else
                {
                    string brandKey = skuBrand.Keys.FirstOrDefault(x => x.StartsWith(seria));
                    if (!string.IsNullOrEmpty(brandKey))
                    {
                        SetBrandNameForSku(prodWithNoBrand.Sku, skuBrand[brandKey]);
                    }
                    else
                    {
                        SetBrandNameForSku(prodWithNoBrand.Sku, skuBrand[skuBrand.Keys.FirstOrDefault()]);
                    }
                }
            }
        }
        

        public IEnumerable<ProductAvailableDTO> GetProductsAvailable()
        {
            using (var cn = new SqlConnection(ashleysql))
            {
                var res = cn.ExecuteQuery<ProductAvailableDTO>("Select " +
                    "[ProductAvailableId],[Sku],[Quantity],[Price],[LastUpdate]," +
                    "[IsOutOfStock],[Unavailable],[Warehouse] from [ProductAvailable]");
                return res;

            }
        }

        public string ConvertComplexSkuToList(string complexSKU)
        {
            var retVal = "";
            var list = complexSKU.Split('/').OrderBy(q => q).ToList();
            foreach (var s in list)
            {
                if (!string.IsNullOrEmpty(s))
                {
                    retVal += s + "-";
                }
            }
            return retVal;
        }
        public bool IsEqualSKUs(string sku1, string sku2)
        {
            return ConvertComplexSkuToList(sku1) == ConvertComplexSkuToList(sku2);
        }

        #endregion

        public List<ProductShortData> GetSKUsWithNoImages()
        {
            List<ProductShortData> retList = new List<ProductShortData>();
            using (var cn = new SqlConnection(ashleysql))
            {
                var res = cn.ExecuteQuery<ProductImportedDTO>("SELECT Sku, FullData FROM ProductImported Where (Status='C' OR Status='N') AND not sku LIKE 'PKG%'  ");
                foreach(var product in res)
                {
                    var prodJson = Newtonsoft.Json.Linq.JObject.Parse(product.FullData);
                    if (prodJson["image"]==null || string.IsNullOrEmpty(prodJson["image"]+"") )
                    {
                        if (prodJson["imageSet"] == null || prodJson["imageSet"].Count()==0)
                        {
                            retList.Add(new ProductShortData() { Sku = product.Sku, Description = prodJson["friendlyDescription"] + "" });
                        }
                    }
                }
                return retList;
            }
        }

        public List<ProductImportedDTO> GetSKUsWhichAreInApiOnly()
        {
            using (var cn = new SqlConnection(ashleysql))
            {
                var res = cn.ExecuteQuery<ProductImportedDTO>("SELECT piapi.Sku, piapi.Category, piapi.Data FROM ProductImportedAPI as piapi where (select count(*) from ProductImported as pi where pi.sku=piapi.Sku)=0 and (piapi.Status='Current' OR piapi.Status='New') ");
                return res.ToList();
            }
        }

        public void GetOutOfStockToDay()
        {
            FurnitureDatabase.FDatabase db = new FurnitureDatabase.FDatabase();
            var prodsDTO = (List<ProductDirect>)db.LoadItemsProductDirect();
            var products = (List<ProductImportedDTO>)db.GetProductAll();

            foreach (var item in prodsDTO)
            {
                var productDirect = prodsDTO.Where(x => x.ComplexSku == item.ComplexSku).First();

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

                        if (!isOutOfStock && Convert.ToDateTime(outOfStockDate).Date ==  DateTime.Now.Date)
                        {
                           
                        }
                    }
                }
            }

          

        }

        string GetEmailHtml(string body)
        {
            string htmlStart = "<!DOCTYPE html><html><head><title></title></head><body>";
            string htmlEnd = "</body></html>";

            return htmlStart + body + htmlEnd;
        }
    }

    internal struct NewStruct
    {
        public int Item1;
        public int? updaedQuantity;

        public NewStruct(int item1, int? updaedQuantity)
        {
            Item1 = item1;
            this.updaedQuantity = updaedQuantity;
        }

        public override bool Equals(object obj)
        {
            return obj is NewStruct other &&
                   Item1 == other.Item1 &&
                   updaedQuantity == other.updaedQuantity;
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(Item1, updaedQuantity);
        }

        public void Deconstruct(out int item1, out int? updaedQuantity)
        {
            item1 = Item1;
            updaedQuantity = this.updaedQuantity;
        }

        public static implicit operator (int, int? updaedQuantity)(NewStruct value)
        {
            return (value.Item1, value.updaedQuantity);
        }

        public static implicit operator NewStruct((int, int? updaedQuantity) value)
        {
            return new NewStruct(value.Item1, value.updaedQuantity);
        }
    }
}
