using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FurnitureCommon
{
    //POST https://apigw3.ashleyfurniture.com/ashley-direct-catalog-experience/Catalog/product-categories-with-image HTTP/1.1
    //request {"customerNumber":"3753000","shipTo":"","allShipTo":true,"environment":"AFI","warehouse":["ECR"],"checkWarehouseOverrides":true,"noShowPricing":false,"securityAccesses":{"customerEdiAuthorization":true,"customerServiceAuthorization":false,"marketingSpecialistAuthorization":false,"homeStoreAuthorization":false,"aTPAuthorization":true,"mSEdiAuthorization":false,"hasPricingAuthorization":true,"isITAdmin":false,"wishListAuthorization":false,"isMasterUser":false}}
    public class RootCategorieslist
    {
        public Categorieslist[] categoriesList { get; set; }
    }

    public class Categorieslist
    {
        public string mainCategoryName { get; set; }
        public string[] divisionKeys { get; set; }
        public Subcategorylist[] subCategoryList { get; set; }
        public int categoryType { get; set; }
    }

    public class Subcategorylist
    {
        public string categoryName { get; set; }
        public string categoryImage { get; set; }
        public int categoryType { get; set; }
        public string categoryFullPath { get; set; }
        public Childcategory[] childCategories { get; set; }
        public string[] divisionKeys { get; set; }
        public bool isPackageParent { get; set; }
    }

    public class Childcategory
    {
        public string categoryName { get; set; }
        public string categoryImage { get; set; }
        public int categoryType { get; set; }
        public string categoryFullPath { get; set; }
        public string[] divisionKeys { get; set; }
        public bool isPackageParent { get; set; }
    }

}
