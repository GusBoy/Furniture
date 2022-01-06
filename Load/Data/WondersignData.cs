using CsvHelper.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Load.Data
{
    
    public class WondersignData
    {
        public string SerialId { get; set; }
        public string productType { get; set; }

        public string brand { get; set; }
        public string sku { get; set; }
        public string name { get; set; }
        public string image { get; set; }
        public string additionalImages { get; set; }
        public string category { get; set; }
        public string collection { get; set; }
        public string color0 { get; set; }
        public string color1 { get; set; }
        public string color2 { get; set; }
        public string color3 { get; set; }
        public string consumerBrand { get; set; }
        public DateTime? createdAt { get; set; }
        public string description { get; set; }
        public bool isDirectShipping { get; set; }
        public bool isPackage { get; set; }
        public bool isSoldIndividually { get; set; }
        public Single? itemDepthInches { get; set; }
        public Single? itemHeightInches { get; set; }
        public Single? itemLengthInches { get; set; }
        public Single? itemWeightLbs { get; set; }
        public string material0 { get; set; }
        public string material1 { get; set; }
        public string material2 { get; set; }
        public string material3 { get; set; }
        public string material4 { get; set; }
        public string packageProductType { get; set; }
        public string packageProducts0optional { get; set; }
        public int? packageProducts0quantity { get; set; }
        public string packageProducts0sku { get; set; }
        public string packageProducts1optional { get; set; }
        public string packageProducts1quantity { get; set; }
        public string packageProducts1sku { get; set; }
        public string packageProducts2optional { get; set; }
        public int? packageProducts2quantity { get; set; }
        public string packageProducts2sku { get; set; }
        public string packageProducts3optional { get; set; }
        public string packageProducts3quantity { get; set; }
        public string packageProducts3sku { get; set; }
        public string packageProducts4optional { get; set; }
        public int? packageProducts4quantity { get; set; }
        public string packageProducts4sku { get; set; }
        public string packageProducts5optional { get; set; }
        public int? packageProducts5quantity { get; set; }
        public string packageProducts5sku { get; set; }
        public string packageProducts6optional { get; set; }
        public int? packageProducts6quantity { get; set; }
        public string packageProducts6sku { get; set; }
        public string packageProducts7optional { get; set; }
        public string packageProducts7quantity { get; set; }
        public string packageProducts7sku { get; set; }
        public string packageProducts8optional { get; set; }
        public string packageProducts8quantity { get; set; }
        public string packageProducts8sku { get; set; }
        public string packageProducts9optional { get; set; }
        public string packageProducts9quantity { get; set; }
        public string packageProducts9sku { get; set; }
        public Single? packagingdimensionsheight { get; set; }
        public Single? packagingdimensionslength { get; set; }
        public Single? packagingdimensionswidth { get; set; }
        public string packagingdimensionsUnitOfMeasure { get; set; }
        public Single? packagingpurchaseUnitOfMeasure { get; set; }
        public int? packagingquantityForSale { get; set; }
        public int? packagingquantityPerPackage { get; set; }
        public string packagingtype { get; set; }
        public Single? packagingweight { get; set; }
        public string packagingweightUnitOfMeasure { get; set; }
        public Single? pricecost { get; set; }
        public Single? pricelistPrice { get; set; }
        public Single? priceratesDirectToConsumer { get; set; }
        public Single? priceretailPrice { get; set; }
      
        public string relatedProductscompleteYourCollection0brand { get; set; }
        public string relatedProductscompleteYourCollection0skus { get; set; }
        public string relatedProductscrossSell0brand { get; set; }
        public string relatedProductscrossSell0skus { get; set; }
        public string relatedProductsseries0brand { get; set; }
        public string relatedProductsseries0skus { get; set; }
        public string size0 { get; set; }
        public string size1 { get; set; }
        public string style0 { get; set; }
        public string style1 { get; set; }
        public string upc { get; set; }
        public DateTime? updatedAt { get; set; }

        
       //public string ItemClass { get; set; }
    }

    public class WondersignDataMap : ClassMap<WondersignData>
    {
        public WondersignDataMap()
        {
            Map(m => m.SerialId).Ignore();
            //Map(m => m.ItemClass).Ignore();

            Map(m => m.brand).Name("brand");
            Map(m => m.sku).Name("sku");
            Map(m => m.name).Name("name");
            Map(m => m.image).Name("image");
            Map(m => m.additionalImages).Name("additionalImages");
            Map(m => m.category).Name("category");
            Map(m => m.collection).Name("collection");
            Map(m => m.color0).Name("color.0");
            Map(m => m.color1).Name("color.1");
            Map(m => m.color2).Name("color.2");
            Map(m => m.color3).Name("color.3");
            Map(m => m.consumerBrand).Name("consumerBrand");
            Map(m => m.createdAt).Name("createdAt");
            Map(m => m.description).Name("description");
            Map(m => m.isDirectShipping).Name("isDirectShipping");
            Map(m => m.isPackage).Name("isPackage");
            Map(m => m.isSoldIndividually).Name("isSoldIndividually");
            Map(m => m.itemDepthInches).Name("itemDepthInches");
            Map(m => m.itemHeightInches).Name("itemHeightInches");
            Map(m => m.itemLengthInches).Name("itemLengthInches");
            Map(m => m.itemWeightLbs).Name("itemWeightLbs");
            Map(m => m.material0).Name("material.0");
            Map(m => m.material1).Name("material.1");
            Map(m => m.material2).Name("material.2");
            Map(m => m.material3).Name("material.3");
            Map(m => m.material4).Name("material.4");
            Map(m => m.packageProductType).Name("packageProductType");
            Map(m => m.packageProducts0optional).Name("packageProducts.0.optional");
            Map(m => m.packageProducts0quantity).Name("packageProducts.0.quantity");
            Map(m => m.packageProducts0sku).Name("packageProducts.0.sku");
            Map(m => m.packageProducts1optional).Name("packageProducts.1.optional");
            Map(m => m.packageProducts1quantity).Name("packageProducts.1.quantity");
            Map(m => m.packageProducts1sku).Name("packageProducts.1.sku");
            Map(m => m.packageProducts2optional).Name("packageProducts.2.optional");
            Map(m => m.packageProducts2quantity).Name("packageProducts.2.quantity");
            Map(m => m.packageProducts2sku).Name("packageProducts.2.sku");
            Map(m => m.packageProducts3optional).Name("packageProducts.3.optional");
            Map(m => m.packageProducts3quantity).Name("packageProducts.3.quantity");
            Map(m => m.packageProducts3sku).Name("packageProducts.3.sku");
            Map(m => m.packageProducts4optional).Name("packageProducts.4.optional");
            Map(m => m.packageProducts4quantity).Name("packageProducts.4.quantity");
            Map(m => m.packageProducts4sku).Name("packageProducts.4.sku");
            Map(m => m.packageProducts5optional).Name("packageProducts.5.optional");
            Map(m => m.packageProducts5quantity).Name("packageProducts.5.quantity");
            Map(m => m.packageProducts5sku).Name("packageProducts.5.sku");
            Map(m => m.packageProducts6optional).Name("packageProducts.6.optional");
            Map(m => m.packageProducts6quantity).Name("packageProducts.6.quantity");
            Map(m => m.packageProducts6sku).Name("packageProducts.6.sku");
            Map(m => m.packageProducts7optional).Name("packageProducts.7.optional");
            Map(m => m.packageProducts7quantity).Name("packageProducts.7.quantity");
            Map(m => m.packageProducts7sku).Name("packageProducts.7.sku");
            Map(m => m.packageProducts8optional).Name("packageProducts.8.optional");
            Map(m => m.packageProducts8quantity).Name("packageProducts.8.quantity");
            Map(m => m.packageProducts8sku).Name("packageProducts.8.sku");
            Map(m => m.packageProducts9optional).Name("packageProducts.9.optional");
            Map(m => m.packageProducts9quantity).Name("packageProducts.9.quantity");
            Map(m => m.packageProducts9sku).Name("packageProducts.9.sku");
            Map(m => m.packagingdimensionsheight).Name("packaging.dimensions.height");
            Map(m => m.packagingdimensionslength).Name("packaging.dimensions.length");
            Map(m => m.packagingdimensionswidth).Name("packaging.dimensions.width");
            Map(m => m.packagingdimensionsUnitOfMeasure).Name("packaging.dimensionsUnitOfMeasure");
            Map(m => m.packagingpurchaseUnitOfMeasure).Name("packaging.purchaseUnitOfMeasure");
            Map(m => m.packagingquantityForSale).Name("packaging.quantityForSale");
            Map(m => m.packagingquantityPerPackage).Name("packaging.quantityPerPackage");
            Map(m => m.packagingtype).Name("packaging.type");
            Map(m => m.packagingweight).Name("packaging.weight");
            Map(m => m.packagingweightUnitOfMeasure).Name("packaging.weightUnitOfMeasure");
            Map(m => m.pricecost).Name("price.cost");
            Map(m => m.pricelistPrice).Name("price.listPrice");
            Map(m => m.priceratesDirectToConsumer).Name("price.rates.DirectToConsumer");
            Map(m => m.priceretailPrice).Name("price.retailPrice");
            Map(m => m.productType).Name("productType");
            Map(m => m.relatedProductscompleteYourCollection0brand).Name("relatedProducts.completeYourCollection.0.brand");
            Map(m => m.relatedProductscompleteYourCollection0skus).Name("relatedProducts.completeYourCollection.0.skus");
            Map(m => m.relatedProductscrossSell0brand).Name("relatedProducts.crossSell.0.brand");
            Map(m => m.relatedProductscrossSell0skus).Name("relatedProducts.crossSell.0.skus");
            Map(m => m.relatedProductsseries0brand).Name("relatedProducts.series.0.brand");
            Map(m => m.relatedProductsseries0skus).Name("relatedProducts.series.0.skus");
            Map(m => m.size0).Name("size.0");
            Map(m => m.size1).Name("size.1");
            Map(m => m.style0).Name("style.0");
            Map(m => m.style1).Name("style.1");
            Map(m => m.upc).Name("upc");
            Map(m => m.updatedAt).Name("updatedAt");
        }
    }

}
