using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FurnitureCommon.Filters
{
    public class Init
    {
        public Init()
        {

        }

        public static void GenerateFolderOnWebDav(string baseSitePath, string localPath, string userName, string password)
        {
            try
            {
                string topFolderName = "OrageFilters";
                string cssFolderName = "css/";
                string jsFolderName = "js/";
                string imgFolderName = "img/";
                string categoryFolderName = "Category";
                string allProductsFolderName = "AllProducts";
                string jsBrands = "Brands";

                string baseSitePathAndOrageFilters = baseSitePath + topFolderName + "/";

                // createFolders
                WebDavClient.CreateDirectory(baseSitePath, topFolderName, userName, password);
                WebDavClient.CreateDirectory(baseSitePathAndOrageFilters, cssFolderName, userName, password);
                WebDavClient.CreateDirectory(baseSitePathAndOrageFilters, jsFolderName, userName, password);
                WebDavClient.CreateDirectory(baseSitePathAndOrageFilters, imgFolderName, userName, password);
                WebDavClient.CreateDirectory(baseSitePathAndOrageFilters, categoryFolderName, userName, password);
                WebDavClient.CreateDirectory(baseSitePathAndOrageFilters, allProductsFolderName, userName, password);
                WebDavClient.CreateDirectory(baseSitePathAndOrageFilters, jsBrands, userName, password);

                //css
                var fileCssName = "filterApp.css";
                var cssSitePath = baseSitePathAndOrageFilters + cssFolderName + fileCssName;
                var cssSiteLacalPath = localPath + cssFolderName + fileCssName;
                WebDavClient.UploadFile(cssSitePath, cssSiteLacalPath, userName, password);

                //js
                var fileJsName = "filterOrangeAppCat5.js";
                var jsSitePath = baseSitePathAndOrageFilters + jsFolderName + fileJsName;
                var jsSiteLacalPath = localPath + jsFolderName + fileJsName;
                WebDavClient.UploadFile(jsSitePath, jsSiteLacalPath, userName, password);

                //img
                var fileImgName = "loader.svg";
                var imgSitePath = baseSitePathAndOrageFilters + imgFolderName + fileImgName;
                var imgSiteLacalPath = localPath + imgFolderName + fileImgName;
                WebDavClient.UploadFile(imgSitePath, imgSiteLacalPath, userName, password);
            }
            catch(Exception ex)
            {

            }
        }
    }
}
