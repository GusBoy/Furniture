using ShopifySharp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Threading;
using FurnitureCommon;

namespace ShopifyApi
{
    public class ShopifyResult
    {
        public string Result { get; set; }
        public object Data { get; set; }

        public string ProductUrl { get; set; }
    }

    public class ShopifyClient
    {
        private string url = null;
        private string secret = null;
        private InventoryItemService serviceInventory = null;
        private ProductService productService=null;
        private ProductVariantService variantService= null;
        private  ShopService  shopService= null;
        private SmartCollectionService smartCollectionService = null;
        private MetaFieldService metaFieldService = null;

        private int timePauseSeconds = 0;
        private int attempCount = 3;
        private static object lockObject = new object();
        private static DateTime lastShopifyRequest = DateTime.Now;
        
        public delegate string CreateProductName4ExportDirect(ProductDirect item);
          //catch (ShopifyRateLimitException e)

        ~ShopifyClient()
        {
            
        }
        public ShopifyClient(string url,string secret,int timePauseSeconds,int attempCount=3)
        {
            this.url = url;
            this.secret = secret;
            this.timePauseSeconds = timePauseSeconds;
            this.attempCount = attempCount;

            serviceInventory = new InventoryItemService(url, secret);
            productService = new ProductService(url, secret);
            variantService = new ProductVariantService(url, secret);
            shopService = new ShopService(url, secret);
            smartCollectionService = new SmartCollectionService(url, secret);
            metaFieldService = new MetaFieldService(url, secret);
        }
        public void RequestWait()
        {
            lock(lockObject)
            {
                double diffMills = (DateTime.Now-lastShopifyRequest).TotalMilliseconds;
                if(diffMills<1000)
                {
                    Thread.Sleep(1100-(int)diffMills); //+100mlseconds
                }
                lastShopifyRequest = DateTime.Now;
            }
        }
         public async Task<List<SmartCollection>> GetSmartCollections()
        {
            string sResult = "";
             
            int attemp = 0;
            List<SmartCollection> list = new List<SmartCollection>();
             ShopifySharp.Filters.ListFilter<SmartCollection> nextPageFilter = null;
            while(true)
            {
                attemp++;
                try
                {
                
                    do
                    {
                        RequestWait();
                        var collects = await smartCollectionService.ListAsync(nextPageFilter);
                        if (collects != null && collects.Items != null)
                        {
                            list.AddRange(collects.Items.ToArray());
                        }

                        if(collects.HasNextPage)
                        {
                          nextPageFilter=collects.GetNextPageFilter();
                        }else
                        {
                            break;
                        }

                    } while (true);

                }
                catch (ShopifyRateLimitException se)
                {
                    sResult += se.ToString()+"\r\n";

                    if (attemp < attempCount)
                    {
                        System.Threading.Thread.Sleep(timePauseSeconds * 1000);
                        continue;
                    }
                }
                
                break;
            }

            return list;
        }

         public async Task<string> CreateSmartCollection(string title, string tag)
        {
            string sResult = "";
            IEnumerable<SmartCollectionRules> rules = new[] {
            new SmartCollectionRules() { Column="tag", Relation="equals", Condition=tag  }
            };
            int attemp = 0;
            while(true)
            {
                attemp++;
                try
                {
                    RequestWait();
                    //var collects = await serviceCollection.CountAsync(0);
                    await smartCollectionService.CreateAsync(new SmartCollection()
                    {
                        Title = title,
                        Rules = rules,
                         PublishedScope = "published"
                    },true);
                }
                catch (ShopifyRateLimitException se)
                {
                    sResult += se.ToString()+"\r\n";

                    if (attemp < attempCount)
                    {
                        System.Threading.Thread.Sleep(timePauseSeconds * 1000);
                        continue;
                    }
                }
                
                break;
            }
            return sResult;

        }

         public async Task<string> UpdateProduct(long id,string title,string vendor, string bodyHtml,
            string productType,string []urlImages,string tag,
            string sku, decimal price, decimal weight,string barcode, DateTimeOffset? publishedAt,
            decimal? compareAtPrice=null)
        {
            string sResult = "";
            List<ProductImage> lim =  new List<ProductImage>();//null;
            if (urlImages != null)
            {
                foreach (var imurl in urlImages)
                {
                    lim.Add(new ProductImage()
                    {
                        Src = imurl,
                        Filename = imurl 
                        //Attachment = "R0lGODlhAQABAIAAAAAAAAAAACH5BAEAAAAALAAAAAABAAEAAAICRAEAOw=="
                         
                    });
                }
            }else
            {
                lim = null;
            }


            var product = new Product()
                {
                    Title = title,
                    Vendor = vendor,
                    BodyHtml = bodyHtml,
                    ProductType = productType,
                   PublishedAt = publishedAt,
                    Images = lim, 
                    Tags=tag,
                    PublishedScope = "published"
                };

            product.Variants = new ProductVariant[]
            { 
                new ProductVariant() { Title="Default",
                    Price=price, CompareAtPrice=compareAtPrice,
                    SKU=sku,
                    InventoryManagement="shopify", Barcode=barcode,Weight=weight,WeightUnit="lb",
            } };

            int attemp = 0;
            while(true)
            {
                attemp++;
                try
                {
                  

                      RequestWait();
            product = await productService.UpdateAsync(id,product);

                     }
                catch (ShopifyRateLimitException se)
                {
                    sResult +=se.ToString()+"\r\n";
                    if (attemp < attempCount)
                    {
                        
                        System.Threading.Thread.Sleep(timePauseSeconds * 1000);
                        continue;
                    }
                    
                }
                
                break;
            }

                   attemp = 0;
            while(true)
            {
                attemp++;
                try
                {
            var inventory = await serviceInventory.GetAsync(product.Variants.First().InventoryItemId.Value);

                inventory.Tracked = false;


                      RequestWait();
            await serviceInventory.UpdateAsync(inventory.Id.Value, inventory);

                             }
                catch (ShopifyRateLimitException)
                {
                    if (attemp < attempCount)
                    {
                        System.Threading.Thread.Sleep(timePauseSeconds * 1000);
                        continue;
                    }
                }
                break;
            }



            //                    catch (ShopifyRateLimitException e)

            return sResult;


        }
        
         public async Task<string> UpdateProduct(ShopifySharp.Product product)
        {
            string sResult = "";
       

            int attemp = 0;
            while(true)
            {
                attemp++;
                try
                { 
                      RequestWait();
                      product = await productService.UpdateAsync(product.Id.Value,product);

                     }
                catch (ShopifyRateLimitException se)
                {
                    sResult +=se.ToString()+"\r\n";
                    if (attemp < attempCount)
                    {
                        
                        System.Threading.Thread.Sleep(timePauseSeconds * 1000);
                        continue;
                    }
                    
                }
                
                break;
            }

                   attemp = 0;
            while(true)
            {
                attemp++;
                try
                {
            var inventory = await serviceInventory.GetAsync(product.Variants.First().InventoryItemId.Value);

                inventory.Tracked = false;


                      RequestWait();
            await serviceInventory.UpdateAsync(inventory.Id.Value, inventory);

                             }
                catch (ShopifyRateLimitException)
                {
                    if (attemp < attempCount)
                    {
                        System.Threading.Thread.Sleep(timePauseSeconds * 1000);
                        continue;
                    }
                }
                break;
            }



            //                    catch (ShopifyRateLimitException e)

            return sResult;


        }
        
        public async Task<List<MetaField>> GetMetafieldsByResourseId(long variantId,string resourseType="variants")
        {
            string sResult = "";
            
            int attemp = 0;
            while(true)
            {
                attemp++;
                try
                {
                      RequestWait();
                   var variantMetafields = await metaFieldService.ListAsync(variantId,resourseType);
                    return new List<MetaField>(variantMetafields.Items);

                     }
                catch (ShopifyRateLimitException se)
                {
                    sResult +=se.ToString()+"\r\n";
                    if (attemp < attempCount)
                    {
                        
                        System.Threading.Thread.Sleep(timePauseSeconds * 1000);
                        continue;
                    }
                    
                }
                
                break;
            }


            return null;
        }
 
        public async Task<List<ProductVariant>> GetVariants(long prodid)
        {
            string sResult = "";
            
            int attemp = 0;
            while(true)
            {
                attemp++;
                try
                {
                      RequestWait();
                   var productVariant = await variantService.ListAsync(prodid);
                    return new List<ProductVariant>(productVariant.Items);

                     }
                catch (ShopifyRateLimitException se)
                {
                    sResult +=se.ToString()+"\r\n";
                    if (attemp < attempCount)
                    {
                        
                        System.Threading.Thread.Sleep(timePauseSeconds * 1000);
                        continue;
                    }
                    
                }
                
                break;
            }


            return null;
        }

         public async Task<bool> DeleteVariant(long productId,long variantId)
        {
            string sResult = "";
            
            int attemp = 0;
            while(true)
            {
                attemp++;
                try
                {
                      RequestWait();
                    await variantService.DeleteAsync(productId,variantId);
                    return true;

                     }
                catch (ShopifyRateLimitException se)
                {
                    sResult +=se.ToString()+"\r\n";
                    if (attemp < attempCount)
                    {
                        
                        System.Threading.Thread.Sleep(timePauseSeconds * 1000);
                        continue;
                    }
                    
                }
                
                break;
            }


            return false;
        }


         public async Task<ProductVariant> GetVariant(long id)
        {
            string sResult = "";
            
            int attemp = 0;
            while(true)
            {
                attemp++;
                try
                {
                      RequestWait();
                   var productVariant = await variantService.GetAsync(id);
                    return productVariant;

                     }
                catch (ShopifyRateLimitException se)
                {
                    sResult +=se.ToString()+"\r\n";
                    if (attemp < attempCount)
                    {
                        
                        System.Threading.Thread.Sleep(timePauseSeconds * 1000);
                        continue;
                    }
                    
                }
                
                break;
            }


            return null;
        }
         public async Task<ProductVariant> UpdateVariant(ProductVariant variant)
        {
            string sResult = "";
            
            int attemp = 0;
            while(true)
            {
                attemp++;
                try
                {
                      RequestWait();
                   var productVariant = await variantService.UpdateAsync(variant.Id.Value,variant);
                    return productVariant;

                     }
                catch (ShopifyRateLimitException se)
                {
                    sResult +=se.ToString()+"\r\n";
                    if (attemp < attempCount)
                    {
                        
                        System.Threading.Thread.Sleep(timePauseSeconds * 1000);
                        continue;
                    }
                    
                }
                
                break;
            }


            return null;
        }

         public async Task<ProductVariant> CreateVariant(long prodId, ProductVariant variant)
        {
            string sResult = "";
            
            int attemp = 0;
            while(true)
            {
                attemp++;
                try
                {
                    RequestWait();
                    var productVariant = await variantService.CreateAsync(prodId,variant);
                    return productVariant;

                     }
                catch (ShopifyRateLimitException se)
                {
                    sResult +=se.ToString()+"\r\n";
                    if (attemp < attempCount)
                    {
                        
                        System.Threading.Thread.Sleep(timePauseSeconds * 1000);
                        continue;
                    }
                    
                }
                
                break;
            }


            return null;
        }

          public async Task<Product> GetProduct(long id,string fields=null)
        {
            string sResult = "";
            
            int attemp = 0;
            while(true)
            {
                attemp++;
                try
                {
                      RequestWait();
                   var product = await productService.GetAsync(id,fields);
                    return product;

                     }
                catch (ShopifyRateLimitException se)
                {
                    sResult +=se.ToString()+"\r\n";
                    if (attemp < attempCount)
                    {
                        
                        System.Threading.Thread.Sleep(timePauseSeconds * 1000);
                        continue;
                    }
                    
                }
                
                break;
            }


            return null;
        }
           public async Task<string> ProductDelete(long id)
        {
            string sResult = null;
            
            int attemp = 0;
            while(true)
            {
                attemp++;
                try
                {
                      RequestWait();
                   await productService.DeleteAsync(id);
                  

                     }
                catch (ShopifyRateLimitException se)
                {
                    sResult +=se.ToString()+"\r\n";
                    if (attemp < attempCount)
                    {
                        
                        System.Threading.Thread.Sleep(timePauseSeconds * 1000);
                        continue;
                    }
                    
                }
                
                break;
            }


            return sResult;
        }
       
        // public async Task<ShopifyResult> CreateProduct(string title,string vendor, string bodyHtml,
        //    string productType,string []urlImages,string tag,
        //    string sku, decimal price, decimal weight,string barcode, ProductDirect [] variants=null,
        //    decimal? compareAtPrice=null )
        //{
        //    string sResult = "";
        //    var lim = new List<ProductImage>();

        //    foreach(var imurl in urlImages)
        //    {
        //        lim.Add(new ProductImage()
        //        {
        //            Src = imurl,
        //            Filename = imurl
        //            //Attachment = "R0lGODlhAQABAIAAAAAAAAAAACH5BAEAAAAALAAAAAABAAEAAAICRAEAOw=="
        //        });
        //    }
        //        var product = new Product()
        //        {
        //            Title = title,
        //            Vendor = vendor,
        //            BodyHtml = bodyHtml,
        //            ProductType = productType
        //            ,
        //            Images = lim, 
        //            Tags=tag,
        //            PublishedScope = "published"
        //        };

        //    product.Variants = new ProductVariant[]
        //    { 
        //        new ProductVariant() { Title="Default",
        //            Price=price,CompareAtPrice=compareAtPrice,
        //            SKU=sku,
        //            InventoryManagement="shopify", Barcode=barcode,Weight=weight,WeightUnit="lb"
        //    } };

        //    int attemp = 0;
        //    while(true)
        //    {
        //        attemp++;
        //        try
        //        {
        //              RequestWait();
        //    product = await productService.CreateAsync(product,new ProductCreateOptions() {  Published=true });

        //             }
        //        catch (ShopifyRateLimitException se)
        //        {
        //            sResult +=se.ToString()+"\r\n";
        //            if (attemp < attempCount)
        //            {
                        
        //                System.Threading.Thread.Sleep(timePauseSeconds * 1000);
        //                continue;
        //            }
                    
        //        }
                
        //        break;
        //    }

        //           attemp = 0;
        //    while(true)
        //    {
        //        attemp++;
        //        try
        //        {
        //              RequestWait();
        //    var inventory = await serviceInventory.GetAsync(product.Variants.First().InventoryItemId.Value);

        //        inventory.Tracked = false;



        //    await serviceInventory.UpdateAsync(inventory.Id.Value, inventory);

        //                     }
        //        catch (ShopifyRateLimitException )
        //        {
        //            if (attemp < attempCount)
        //            {
        //                System.Threading.Thread.Sleep(timePauseSeconds * 1000);
        //                continue;
        //            }
        //        }
        //        break;
        //    }



        //    //                    catch (ShopifyRateLimitException e)
          
        //    return new ShopifyResult { Result=sResult,Data=product.Id };


        //}


        public async Task<ShopifyResult> CreateProduct(MainProductDirect  mainProdDirect)
        {
            string sResult = "";
            var lim = new List<ProductImage>();
            int pos = 0;
            foreach (var imurl in mainProdDirect.Info.imageSet)
            {
                lim.Add(new ProductImage()
                {
                    Position = ++pos,
                    Src = imurl,
                    Filename = imurl.Substring(imurl.LastIndexOf('/'))
                    //Attachment = "R0lGODlhAQABAIAAAAAAAAAAACH5BAEAAAAALAAAAAABAAEAAAICRAEAOw=="
                }) ;
            }

            //foreach (var prodIn in mainProdDirect.Entities)
            //{
            //    lim.Add(new ProductImage()
            //    {
            //        Position = ++pos,
            //        Src = prodIn.image,
            //        Filename = prodIn.image.Substring(prodIn.image.LastIndexOf('/'))
            //        //Attachment = "R0lGODlhAQABAIAAAAAAAAAAACH5BAEAAAAALAAAAAABAAEAAAICRAEAOw=="
            //    }); 
            //}

            string mainProdName = String.IsNullOrEmpty(mainProdDirect.Info.ProductNameCustom) ? Utils.CreateProductName4Export(mainProdDirect) : mainProdDirect.Info.ProductNameCustom;

            var product = new Product()
            {
                Title = mainProdName,
                Vendor = mainProdDirect.Info.BrandName,
                BodyHtml = mainProdDirect.Description,
                ProductType = mainProdDirect.Info.friendlyDescription,
                Images = lim,
                Tags = mainProdDirect.Info.CategoryWondersign.Replace(" - ", "-").ToLower(),
                PublishedScope = "published",
                Options = new List<ShopifySharp.ProductOption>
                                 {
                                 new ShopifySharp.ProductOption{  Name = "Options"  }
                                }
            };

            var baseVariant = new ProductVariant()
            {
                Title = mainProdName,
                Price = (decimal)mainProdDirect.Info.priceInfo.FirstOrDefault().itemPrice,
                CompareAtPrice = null,
                SKU = mainProdDirect.Info.ComplexSku,
                InventoryManagement = "shopify",
                Barcode = mainProdDirect.Info.upc,
                Weight = (decimal)mainProdDirect.Info.standardShippingWeight,
                Option1 = mainProdName,
                WeightUnit = "lb"
            };
            List<ProductVariant> variants = new List<ProductVariant>();
            variants.Add(baseVariant);

            foreach (var variant in mainProdDirect.Entities)
            {
                string ProdName = String.IsNullOrEmpty(variant.ProductNameCustom) ? Utils.CreateProductName4ExportDirect(variant) : variant.ProductNameCustom;

                int cntVars = variants.Count(v => v.Title == ProdName);
                
                if(cntVars>0)
                {
                    cntVars++;
                    
                    ProdName += " opt." + cntVars + "";
                }

                var newVariant = new ShopifySharp.ProductVariant()
                {
                    Title = ProdName,
                    Price = (decimal)variant.priceInfo.FirstOrDefault().itemPrice,
                    //CompareAtPrice=compareAtPrice,
                    Option1 = ProdName,
                    SKU = variant.ComplexSku,
                    InventoryManagement = "shopify",
                    Barcode = variant.upc,
                    Weight = Convert.ToDecimal(variant.standardShippingWeight),
                    WeightUnit = "lb"
                    //,

                    //Metafields = new ShopifySharp.MetaField[] {
                    //                        new ShopifySharp.MetaField() { Key = "variant_url", Namespace = "custom", Value = "#" },
                    //                        new ShopifySharp.MetaField() { Key = "variant_option_value", Namespace = "custom", Value = ProdName },
                    //                        new ShopifySharp.MetaField() { Key = "variant_swatch_image", Namespace = "custom", Value = "#" }
                    //                    }

                };

                variants.Add(newVariant);
            }


            product.Variants = variants.ToArray();

            int attemp = 0;
            while (true)
            {
                attemp++;
                try
                {
                    RequestWait();
                    product = await productService.CreateAsync(product, new ProductCreateOptions() { Published = true });

                }
                catch (ShopifyRateLimitException se)
                {
                    sResult += se.ToString() + "\r\n";
                    if (attemp < attempCount)
                    {

                        System.Threading.Thread.Sleep(timePauseSeconds * 1000);
                        continue;
                    }

                }

                break;
            }

            attemp = 0;
            while (true)
            {
                attemp++;
                try
                {
                    RequestWait();
                    var inventory = await serviceInventory.GetAsync(product.Variants.First().InventoryItemId.Value);

                    inventory.Tracked = false;



                    await serviceInventory.UpdateAsync(inventory.Id.Value, inventory);

                }
                catch (ShopifyRateLimitException)
                {
                    if (attemp < attempCount)
                    {
                        System.Threading.Thread.Sleep(timePauseSeconds * 1000);
                        continue;
                    }
                }
                break;
            }



            //                    catch (ShopifyRateLimitException e)

            return new ShopifyResult { Result = sResult, Data = product.Id, ProductUrl = product.Handle };


        }

        public async Task<ShopifyResult> CreateProduct(string title,string vendor, string bodyHtml,
            string productType,string []urlImages,string tag,
            string sku, decimal price, decimal weight,string barcode, MainProductDirect  mainProdDirect=null,
            decimal? compareAtPrice=null )
        {
            string sResult = "";
            var lim = new List<ProductImage>();

            foreach(var imurl in urlImages)
            {
                lim.Add(new ProductImage()
                {
                    Src = imurl,
                    Filename = imurl
                    //Attachment = "R0lGODlhAQABAIAAAAAAAAAAACH5BAEAAAAALAAAAAABAAEAAAICRAEAOw=="
                });
            }
                var product = new Product()
                {
                    Title = title,
                    Vendor = vendor,
                    BodyHtml = bodyHtml,
                    ProductType = productType,
                    Images = lim, 
                    Tags=tag,
                    PublishedScope = "published"
                };

            var baseVariant = new ProductVariant() { Title=title,
                    Price=price,CompareAtPrice=compareAtPrice,
                    SKU=sku,
                    InventoryManagement="shopify", Barcode=barcode,Weight=weight,WeightUnit="lb"
             };
               List<ProductVariant> variants = new List<ProductVariant>();
                variants.Add(baseVariant);

          
           
            product.Variants = variants.ToArray();



            int attemp = 0;
            while(true)
            {
                attemp++;
                try
                {
                      RequestWait();
            product = await productService.CreateAsync(product,new ProductCreateOptions() {  Published=true });

                     }
                catch (ShopifyRateLimitException se)
                {
                    sResult +=se.ToString()+"\r\n";
                    if (attemp < attempCount)
                    {
                        
                        System.Threading.Thread.Sleep(timePauseSeconds * 1000);
                        continue;
                    }
                    
                }
                
                break;
            }

                   attemp = 0;
            while(true)
            {
                attemp++;
                try
                {
                      RequestWait();
            var inventory = await serviceInventory.GetAsync(product.Variants.First().InventoryItemId.Value);

                inventory.Tracked = false;



            await serviceInventory.UpdateAsync(inventory.Id.Value, inventory);

                             }
                catch (ShopifyRateLimitException )
                {
                    if (attemp < attempCount)
                    {
                        System.Threading.Thread.Sleep(timePauseSeconds * 1000);
                        continue;
                    }
                }
                break;
            }



            //                    catch (ShopifyRateLimitException e)
          
            return new ShopifyResult { Result=sResult,Data=product.Id, ProductUrl=product.Handle };


        }
    }
}
