using System.Collections.Generic;

namespace FurnitureCommon
{
    public class PieceList
    {
        public string PieceCode { get; set; }
        public string PieceName { get; set; }
    }

    public class CoasterCategoryAPI
    {
        public string CategoryCode { get; set; }
        public string CategoryName { get; set; }
        public List<SubCategoryList> SubCategoryList { get; set; }
    }

    public class SubCategoryList
    {
        public string SubCategoryCode { get; set; }
        public string SubCategoryName { get; set; }
        public List<PieceList> PieceList { get; set; }
    }

}
