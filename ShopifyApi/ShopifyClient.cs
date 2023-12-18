using ShopifySharp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ShopifyApi
{
    public class ShopifyClient
    {
        private string url = null;
        private string secret = null;
        private InventoryItemService serviceInventory = null;
        private ProductService productService=null;
        public ProductVariantService variantService= null;

          //catch (ShopifyRateLimitException e)
        public ShopifyClient(string url,string secret)
        {
            this.url = url;
            this.secret = secret;

                     serviceInventory  = new InventoryItemService(url, secret);

                   productService  = new ProductService(url, secret);

                   variantService  = new ProductVariantService(url, secret);

        }

        public async Task Run()
        {
             

              
             
                var product = new ShopifySharp.Product()
                {
                    Title = "Burton Custom Freestlye 151",
                    Vendor = "Burton",
                    BodyHtml = "<strong>Good snowboard!</strong>",
                    ProductType = "Snowboard"
                    /*,
                    Images = new List<ProductImage>
                    {
                    new ProductImage
                        {
                        ShopifySharp.Attachment = "R0lGODlhAQABAIAAAAAAAAAAACH5BAEAAAAALAAAAAABAAEAAAICRAEAOw=="
                        }
                    },*/
                };

            product.Variants = new ProductVariant[]
            { new ProductVariant() { Title="Default",
                    Price=111,
                    SKU="sku1",
                    InventoryManagement="shopify", Barcode="113232132",Weight=11,WeightUnit="LBS" } };

                
                product = await productService.CreateAsync(product);

                //var serviceCollection = new ShopifySharp.CustomCollectionService(url,secret);
                //var collects = await serviceCollection.CountAsync(0);
                //serviceCollection.ListProductsAsync()
               
                    //catch (ShopifyRateLimitException e)

                return;


        }

    }
}
