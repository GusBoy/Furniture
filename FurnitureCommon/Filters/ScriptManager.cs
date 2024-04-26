using BigCommerceAPI.Data;

namespace FurnitureCommon.Filters
{
    public class ScriptManager
    {
        public static Script GetScriptClassForJsonApi(string domainUrl)
        {
            return new Script()
            {
                name = "OrangeFilter",
                description = "OrangeFilter",
                auto_uninstall = true,
                src = domainUrl + "content/Filter/js/filterOrangeAppCat5.js",
                load_method = "default",
                location = "footer",
                visibility = "all_pages",
                kind = "src",
                consent_category = "essential"
            };
        }
    }
}