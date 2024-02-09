using ShopifySharp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Threading;

namespace ShopifyApi
{
    public class ShopifyResult
    {
        public string Result { get; set; }
        public object Data { get; set; }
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
        private int timePauseSeconds = 0;
        private int attempCount = 3;
        private static object lockObject = new object();
        private static DateTime lastShopifyRequest = DateTime.Now;
        
          //catch (ShopifyRateLimitException e)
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

          public async Task<Product> GetProduct(long id)
        {
            string sResult = "";
            
            int attemp = 0;
            while(true)
            {
                attemp++;
                try
                {
                      RequestWait();
                   var product = await productService.GetAsync(id);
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
        public async Task<ShopifyResult> CreateProduct(string title,string vendor, string bodyHtml,
            string productType,string []urlImages,string tag,
            string sku, decimal price, decimal weight,string barcode,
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
                    ProductType = productType
                    ,
                    Images = lim, 
                    Tags=tag,
                    PublishedScope = "published"
                };

            product.Variants = new ProductVariant[]
            { 
                new ProductVariant() { Title="Default",
                    Price=price,CompareAtPrice=compareAtPrice,
                    SKU=sku,
                    InventoryManagement="shopify", Barcode=barcode,Weight=weight,WeightUnit="lb"
            } };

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
          
            return new ShopifyResult { Result=sResult,Data=product.Id };


        }

    }
}
