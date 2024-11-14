using BigCommerceAPI.Data;
using BigCommerceAPI.Data.Script;

namespace FurnitureCommon.Filters
{
    public class ScriptManager
    {
        public static Script GetOranFiltersScriptClassForJsonApi(string domainUrl)
        {
            return new Script()
            {
                name = "OrangeFilter",
                description = "OrangeFilter",
                auto_uninstall = true,
                src = domainUrl + "content/OrangeFilters/js/filterOrangeAppCat5.js",
                load_method = "default",
                location = "footer",
                visibility = "storefront",
                kind = "src",
                consent_category = "essential"
            };
        }

        public static Script GetJqueryScriptClassForJsonApi()
        {
            return new Script()
            {
                name = "Jquery",
                description = "Jquery",
                auto_uninstall = true,
                src = "https://ajax.googleapis.com/ajax/libs/jquery/3.6.0/jquery.min.js",
                load_method = "default",
                location = "HEAD",
                visibility = "storefront",
                kind = "src",
                consent_category = "essential"
            };
        }
    }
}