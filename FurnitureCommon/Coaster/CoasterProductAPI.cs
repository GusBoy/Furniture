using System;
using System.Collections.Generic;
using System.Linq;

namespace FurnitureCommon
{
    public class AdditionalFieldList
    {
        public string Field { get; set; }
        public string Value { get; set; }
    }

    public class BoxSize
    {
        public double Length { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }
    }

    public class Component
    {
        public string ProductNumber { get; set; }
        public string Name { get; set; }
        public BoxSize BoxSize { get; set; }
        public double BoxWeight { get; set; }
        public double Cubes { get; set; }
        public double Qty { get; set; }
    }

    public class MaterialList
    {
        public string Field { get; set; }
        public string Value { get; set; }
    }

    public class MeasurementList
    {
        public string PieceName { get; set; }
        public double Length { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }
        public double Diameter { get; set; }
        public double Weight { get; set; }
    }

    public class CoasterProductAPI
    {
        public string ProductNumber { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string StyleCode { get; set; }
        public string CollectionCode { get; set; }
        public string ProductLineCode { get; set; }
        public string GroupNumber { get; set; }
        public string TypeOfPackaging { get; set; }
        public string CatalogYear { get; set; }
        public string SubBrand { get; set; }
        public string Upc { get; set; }
        public string CategoryCode { get; set; }
        public string SubCategoryCode { get; set; }
        public string PieceCode { get; set; }
        public string CountryOfOrigin { get; set; }
        public string ListNextGenImages { get; set; }
        public string PictureFullURLs { get; set; }
        public int NumImages { get; set; }
        public int NumHDImages { get; set; }
        public int NumNextGenImages { get; set; }
        public int NumBoxes { get; set; }
        public int PackQty { get; set; }
        public string CatalogPage { get; set; }
        public string MainColor { get; set; }
        public string MainFinish { get; set; }
        public string MainMaterial { get; set; }
        public double BoxWeight { get; set; }
        public double Cubes { get; set; }
        public List<MaterialList> MaterialList { get; set; }
        public List<MeasurementList> MeasurementList { get; set; }
        public List<AdditionalFieldList> AdditionalFieldList { get; set; }
        public string ShippingFreight { get; set; }
        public List<Component> Components { get; set; }
        public List<string> RelatedProductList { get; set; }
        public string LGE { get; set; }
        public bool AssemblyRequired { get; set; }
        public string AssemblyType { get; set; }
        public string AssemblyURL { get; set; }
        public bool IsDiscontinued { get; set; }
    }
    
    public class CoasterProductAPIUtils
    {
        public static string SkuPrefix = "CST";
        public static BoxSize GetSizeForProduct(CoasterProductAPI product)
        {
            if (product.MeasurementList != null && product.MeasurementList.Count > 0)
            {
                var retVal = new BoxSize();
                retVal.Length = Math.Round(product.MeasurementList.Max(x => x.Length), 2);
                retVal.Height = Math.Round(product.MeasurementList.Max(x => x.Height), 2);
                retVal.Width = Math.Round(product.MeasurementList.Max(x => x.Width), 2);
                return retVal;
            }

            return null;
        }



        public static BoxSize GetBoxSizeForProduct(CoasterProductAPI product)
        {            
            if (product.Components != null && product.Components.Count > 0)
            {
                var retVal = new BoxSize();
                retVal.Length =  Math.Round(product.Components.Max(x => x.BoxSize.Length), 2);
                retVal.Height = Math.Round(product.Components.Max(x => x.BoxSize.Height), 2);
                retVal.Width = Math.Round(product.Components.Max(x => x.BoxSize.Width), 2);
                return retVal;
            }
            
            return null;
            
        }
    }
}
