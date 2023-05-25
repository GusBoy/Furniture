using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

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
        public double Height { get; set; }
        public double Diameter { get; set; }
        public double Weight { get; set; }
    }

    public class CoasterProductAPI
    {
        public static string SkuPrefix = "CST";
        public string ProductNumber { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string StyleCode { get; set; }
        public string CollectionCode { get; set; }
        public string ProductLineCode { get; set; }
        public double BoxWeight { get; set; }
        public double Cubes { get; set; }
        public BoxSize BoxSize { get; set; }
        public string GroupNumber { get; set; }
        public string TypeOfPackaging { get; set; }
        public string CatalogYear { get; set; }
        public string SubBrand { get; set; }
        public string Upc { get; set; }
        public string CategoryCode { get; set; }
        public string SubCategoryCode { get; set; }
        public string PieceCode { get; set; }
        public string CountryOfOrigin { get; set; }
        public bool AssemblyRequired { get; set; }
        public bool IsDiscontinued { get; set; }
        public int NumImages { get; set; }
        public int NumBoxes { get; set; }
        public int PackQty { get; set; }
        public string CatalogPage { get; set; }
        public List<MeasurementList> MeasurementList { get; set; }
        public List<MaterialList> MaterialList { get; set; }
        public List<AdditionalFieldList> AdditionalFieldList { get; set; }
        public List<Component> Components { get; set; }
        public List<string> RelatedProductList { get; set; }
        public int NumHDImages { get; set; }
        public int NumNextGenImages { get; set; }
        public string ListNextGenImages { get; set; }
        public string PictureFullURLs { get; set; }
        public string LGE { get; set; }
    }       
    
}
