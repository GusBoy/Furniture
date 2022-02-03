using CsvHelper.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Furniture5.Models
{
    public class EntityListWondersignViewModelOriginal
    {
        public List<MainWondersignOriginal> EntityList { get; set; }
        public PageViewModel PageViewModel { get; set; }
    }

    public class MainWondersignOriginal
    {
        public MainWondersignOriginal()
        {
            Entities = new List<WondersignDataOriginal>();
        }
        public WondersignDataOriginal Info { get; set; }
        public List<WondersignDataOriginal> Entities { get; set; }
    }


    
    public class WondersignDataOriginal
    {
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

        public int cnt { get; set; }

        public string SerialId { get; set; }

        public string AshleyApi { get; set; }
        public string AshleyDirect { get; set; }

    }

    public class WondersignDataMapOriginal : ClassMap<WondersignDataOriginal>
    {
        public WondersignDataMapOriginal()
        {
            Map(m => m.SerialId).Ignore();
            Map(m => m.cnt).Ignore();

            Map(m => m.AshleyApi).Ignore();
            Map(m => m.AshleyDirect).Ignore();


            Map(m => m.brand).Name("brand");
            Map(m => m.sku).Name("sku");
            Map(m => m.name).Name("name");
            Map(m => m.image).Name("image");
            Map(m => m.additionalImages).Name("additionalImages");
            Map(m => m.category).Name("category");
            Map(m => m.collection).Name("collection");
            Map(m => m.color0).Name("color0");
            Map(m => m.color1).Name("color1");
            Map(m => m.color2).Name("color2");
            Map(m => m.color3).Name("color3");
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
            Map(m => m.material0).Name("material0");
            Map(m => m.material1).Name("material1");
            Map(m => m.material2).Name("material2");
            Map(m => m.material3).Name("material3");
            Map(m => m.material4).Name("material4");
            Map(m => m.packageProductType).Name("packageProductType");
            Map(m => m.packageProducts0optional).Name("packageProducts0optional");
            Map(m => m.packageProducts0quantity).Name("packageProducts0quantity");
            Map(m => m.packageProducts0sku).Name("packageProducts0sku");
            Map(m => m.packageProducts1optional).Name("packageProducts1optional");
            Map(m => m.packageProducts1quantity).Name("packageProducts1quantity");
            Map(m => m.packageProducts1sku).Name("packageProducts1sku");
            Map(m => m.packageProducts2optional).Name("packageProducts2optional");
            Map(m => m.packageProducts2quantity).Name("packageProducts2quantity");
            Map(m => m.packageProducts2sku).Name("packageProducts2sku");
            Map(m => m.packageProducts3optional).Name("packageProducts3optional");
            Map(m => m.packageProducts3quantity).Name("packageProducts3quantity");
            Map(m => m.packageProducts3sku).Name("packageProducts3sku");
            Map(m => m.packageProducts4optional).Name("packageProducts4optional");
            Map(m => m.packageProducts4quantity).Name("packageProducts4quantity");
            Map(m => m.packageProducts4sku).Name("packageProducts4sku");
            Map(m => m.packageProducts5optional).Name("packageProducts5optional");
            Map(m => m.packageProducts5quantity).Name("packageProducts5quantity");
            Map(m => m.packageProducts5sku).Name("packageProducts5sku");
            Map(m => m.packageProducts6optional).Name("packageProducts6optional");
            Map(m => m.packageProducts6quantity).Name("packageProducts6quantity");
            Map(m => m.packageProducts6sku).Name("packageProducts6sku");
            Map(m => m.packageProducts7optional).Name("packageProducts7optional");
            Map(m => m.packageProducts7quantity).Name("packageProducts7quantity");
            Map(m => m.packageProducts7sku).Name("packageProducts7sku");
            Map(m => m.packageProducts8optional).Name("packageProducts8optional");
            Map(m => m.packageProducts8quantity).Name("packageProducts8quantity");
            Map(m => m.packageProducts8sku).Name("packageProducts8sku");
            Map(m => m.packageProducts9optional).Name("packageProducts9optional");
            Map(m => m.packageProducts9quantity).Name("packageProducts9quantity");
            Map(m => m.packageProducts9sku).Name("packageProducts9sku");
            Map(m => m.packagingdimensionsheight).Name("packagingdimensionsheight");
            Map(m => m.packagingdimensionslength).Name("packagingdimensionslength");
            Map(m => m.packagingdimensionswidth).Name("packagingdimensionswidth");
            Map(m => m.packagingdimensionsUnitOfMeasure).Name("packagingdimensionsUnitOfMeasure");
            Map(m => m.packagingpurchaseUnitOfMeasure).Name("packagingpurchaseUnitOfMeasure");
            Map(m => m.packagingquantityForSale).Name("packagingquantityForSale");
            Map(m => m.packagingquantityPerPackage).Name("packagingquantityPerPackage");
            Map(m => m.packagingtype).Name("packagingtype");
            Map(m => m.packagingweight).Name("packagingweight");
            Map(m => m.packagingweightUnitOfMeasure).Name("packagingweightUnitOfMeasure");
            Map(m => m.pricecost).Name("pricecost");
            Map(m => m.pricelistPrice).Name("pricelistPrice");
            Map(m => m.priceratesDirectToConsumer).Name("priceratesDirectToConsumer");
            Map(m => m.priceretailPrice).Name("priceretailPrice");

            Map(m => m.relatedProductscompleteYourCollection0brand).Name("relatedProductscompleteYourCollection0brand");
            Map(m => m.relatedProductscompleteYourCollection0skus).Name("relatedProductscompleteYourCollection0skus");
            Map(m => m.relatedProductscrossSell0brand).Name("relatedProductscrossSell0brand");
            Map(m => m.relatedProductscrossSell0skus).Name("relatedProductscrossSell0skus");
            Map(m => m.relatedProductsseries0brand).Name("relatedProductsseries0brand");
            Map(m => m.relatedProductsseries0skus).Name("relatedProductsseries0skus");
            Map(m => m.size0).Name("size0");
            Map(m => m.size1).Name("size1");
            Map(m => m.style0).Name("style0");
            Map(m => m.style1).Name("style1");
            Map(m => m.upc).Name("upc");
            Map(m => m.updatedAt).Name("updatedAt");
        }
    }
   
    
    
    
    public class WondersignDataMap : ClassMap<WondersignData>
    {
        public WondersignDataMap()
        {
            // Map(m => m.SerialId).Ignore();
            Map(m => m.cnt).Ignore();

            //Map(m => m.SerialId).Ignore();

            Map(m => m.SerialId).Name("SerialId");
            Map(m => m.productType).Name("productType");

            Map(m => m.brand).Name("brand");
            Map(m => m.sku).Name("sku");
            Map(m => m.name).Name("name");
            Map(m => m.image).Name("image");
            Map(m => m.additionalImages).Name("additionalImages");
            Map(m => m.category).Name("category");
            Map(m => m.collection).Name("collection");
            Map(m => m.color0).Name("color0");
            Map(m => m.color1).Name("color1");
            Map(m => m.color2).Name("color2");
            Map(m => m.color3).Name("color3");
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
            Map(m => m.material0).Name("material0");
            Map(m => m.material1).Name("material1");
            Map(m => m.material2).Name("material2");
            Map(m => m.material3).Name("material3");
            Map(m => m.material4).Name("material4");
            Map(m => m.packageProductType).Name("packageProductType");
            Map(m => m.packageProducts0optional).Name("packageProducts0optional");
            Map(m => m.packageProducts0quantity).Name("packageProducts0quantity");
            Map(m => m.packageProducts0sku).Name("packageProducts0sku");
            Map(m => m.packageProducts1optional).Name("packageProducts1optional");
            Map(m => m.packageProducts1quantity).Name("packageProducts1quantity");
            Map(m => m.packageProducts1sku).Name("packageProducts1sku");
            Map(m => m.packageProducts2optional).Name("packageProducts2optional");
            Map(m => m.packageProducts2quantity).Name("packageProducts2quantity");
            Map(m => m.packageProducts2sku).Name("packageProducts2sku");
            Map(m => m.packageProducts3optional).Name("packageProducts3optional");
            Map(m => m.packageProducts3quantity).Name("packageProducts3quantity");
            Map(m => m.packageProducts3sku).Name("packageProducts3sku");
            Map(m => m.packageProducts4optional).Name("packageProducts4optional");
            Map(m => m.packageProducts4quantity).Name("packageProducts4quantity");
            Map(m => m.packageProducts4sku).Name("packageProducts4sku");
            Map(m => m.packageProducts5optional).Name("packageProducts5optional");
            Map(m => m.packageProducts5quantity).Name("packageProducts5quantity");
            Map(m => m.packageProducts5sku).Name("packageProducts5sku");
            Map(m => m.packageProducts6optional).Name("packageProducts6optional");
            Map(m => m.packageProducts6quantity).Name("packageProducts6quantity");
            Map(m => m.packageProducts6sku).Name("packageProducts6sku");
            Map(m => m.packageProducts7optional).Name("packageProducts7optional");
            Map(m => m.packageProducts7quantity).Name("packageProducts7quantity");
            Map(m => m.packageProducts7sku).Name("packageProducts7sku");
            Map(m => m.packageProducts8optional).Name("packageProducts8optional");
            Map(m => m.packageProducts8quantity).Name("packageProducts8quantity");
            Map(m => m.packageProducts8sku).Name("packageProducts8sku");
            Map(m => m.packageProducts9optional).Name("packageProducts9optional");
            Map(m => m.packageProducts9quantity).Name("packageProducts9quantity");
            Map(m => m.packageProducts9sku).Name("packageProducts9sku");
            Map(m => m.packagingdimensionsheight).Name("packagingdimensionsheight");
            Map(m => m.packagingdimensionslength).Name("packagingdimensionslength");
            Map(m => m.packagingdimensionswidth).Name("packagingdimensionswidth");
            Map(m => m.packagingdimensionsUnitOfMeasure).Name("packagingdimensionsUnitOfMeasure");
            Map(m => m.packagingpurchaseUnitOfMeasure).Name("packagingpurchaseUnitOfMeasure");
            Map(m => m.packagingquantityForSale).Name("packagingquantityForSale");
            Map(m => m.packagingquantityPerPackage).Name("packagingquantityPerPackage");
            Map(m => m.packagingtype).Name("packagingtype");
            Map(m => m.packagingweight).Name("packagingweight");
            Map(m => m.packagingweightUnitOfMeasure).Name("packagingweightUnitOfMeasure");
            Map(m => m.pricecost).Name("pricecost");
            Map(m => m.pricelistPrice).Name("pricelistPrice");
            Map(m => m.priceratesDirectToConsumer).Name("priceratesDirectToConsumer");
            Map(m => m.priceretailPrice).Name("priceretailPrice");
           
            Map(m => m.relatedProductscompleteYourCollection0brand).Name("relatedProductscompleteYourCollection0brand");
            Map(m => m.relatedProductscompleteYourCollection0skus).Name("relatedProductscompleteYourCollection0skus");
            Map(m => m.relatedProductscrossSell0brand).Name("relatedProductscrossSell0brand");
            Map(m => m.relatedProductscrossSell0skus).Name("relatedProductscrossSell0skus");
            Map(m => m.relatedProductsseries0brand).Name("relatedProductsseries0brand");
            Map(m => m.relatedProductsseries0skus).Name("relatedProductsseries0skus");
            Map(m => m.size0).Name("size0");
            Map(m => m.size1).Name("size1");
            Map(m => m.style0).Name("style0");
            Map(m => m.style1).Name("style1");
            Map(m => m.upc).Name("upc");
            Map(m => m.updatedAt).Name("updatedAt");
        }
    }
    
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

        public int cnt{get;set;}
        
       //public string ItemClass { get; set; }
    }

    public class MainWondersign
    {
        public MainWondersign()
        {
            Entities = new List<WondersignData>();
        }
        public WondersignData Info { get; set; }
        public List<WondersignData> Entities { get; set; }
    }
    
    public class EntityListWondersignViewModel
    {
        public List<MainWondersign> EntityList { get; set; }
        public PageViewModel PageViewModel { get; set; }
    }

}
