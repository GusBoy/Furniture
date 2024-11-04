using FurnitureService;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FurnitureCommon.Filters
{
    public class Init
    {   
        public static void GenerateFolderOnWebDav(string siteName, string topFolderName, string baseSitePath, string localPath, string userName, string password)
        {
            try
            {               
                string cssFolderName = "css/";
                string jsFolderName = "js/";
                string imgFolderName = "img/";
                string templateFolderName = "producttemplate/";
                /* string categoryFolderName = "Category";
                 string allProductsFolderName = "AllProducts";
                 string jsBrands = "Brands";*/

                string baseSitePathAndOrageFilters = baseSitePath + topFolderName + "/";
                WebDavClient.CreateDirectory(baseSitePath, topFolderName, userName, password);

                string[] folders = { "css", "js", "img", "Category", "AllProducts", "Brands", "producttemplate" };

                foreach (var folder in folders)
                {
                    try
                    {
                        WebDavClient.CreateDirectory(baseSitePathAndOrageFilters, folder, userName, password);
                        Program.LogIt(Program.LogType.Info, "Created Folder-  " + folder, "GenerateFolderOnWebDav_" + siteName);
                    }
                    catch(Exception ex)
                    {
                        Program.LogIt(Program.LogType.Error, "GenerateFolderOnWebDav -  " + ex.Message, "GenerateFolderOnWebDav - " + siteName);
                    }

                }

                // createFolders
                /*    WebDavClient.CreateDirectory(baseSitePath, topFolderName, userName, password);

                    WebDavClient.CreateDirectory(baseSitePathAndOrageFilters, cssFolderName, userName, password);

                    WebDavClient.CreateDirectory(baseSitePathAndOrageFilters, jsFolderName, userName, password);

                    WebDavClient.CreateDirectory(baseSitePathAndOrageFilters, imgFolderName, userName, password);

                    WebDavClient.CreateDirectory(baseSitePathAndOrageFilters, categoryFolderName, userName, password);

                    WebDavClient.CreateDirectory(baseSitePathAndOrageFilters, allProductsFolderName, userName, password);

                    WebDavClient.CreateDirectory(baseSitePathAndOrageFilters, jsBrands, userName, password);

             */

                //css
                try
                {
                    var fileCssName = "filterApp2.css";
                    var cssSitePath = baseSitePathAndOrageFilters + cssFolderName + fileCssName;
                    var cssSiteLacalPath = localPath + cssFolderName + fileCssName;
                    Program.LogIt(Program.LogType.Info, cssSitePath + "-" + cssSiteLacalPath, "GenerateFolderOnWebDav_cssSitePath" + siteName);
                    WebDavClient.UploadFile(cssSitePath, cssSiteLacalPath, userName, password);
                    Program.LogIt(Program.LogType.Info, "Upload File -  " + fileCssName, "GenerateFolderOnWebDav_" + siteName);

                    //js
                    var fileJsName = "filterOrangeAppCat5.js";
                    var jsSitePath = baseSitePathAndOrageFilters + jsFolderName + fileJsName;
                    var jsSiteLacalPath = localPath + jsFolderName + fileJsName;
                    WebDavClient.UploadFile(jsSitePath, jsSiteLacalPath, userName, password);
                    Program.LogIt(Program.LogType.Info, "Upload File -  " + fileJsName, "GenerateFolderOnWebDav_" + siteName);

                    //img
                    string[] images = { "loader.svg", "close_icon.png", "hourglass3.svg", "brand-logo-direct-express-cropped.jpg" };

                    foreach (var fileImgName in images)
                    {
                        // var fileImgName = "loader.svg";
                        var imgSitePath = baseSitePathAndOrageFilters + imgFolderName + fileImgName;
                        var imgSiteLacalPath = localPath + imgFolderName + fileImgName;
                        WebDavClient.UploadFile(imgSitePath, imgSiteLacalPath, userName, password);
                        Program.LogIt(Program.LogType.Info, "Upload File -  " + fileImgName, "GenerateFolderOnWebDav_" + siteName);
                    }

                    //template
                    var fileTemplate = "jaxcofurnitureTemplate.txt";
                    var templateSitePath = baseSitePathAndOrageFilters + templateFolderName + fileTemplate;
                    var templateSiteLacalPath = localPath + templateFolderName + fileTemplate;
                    WebDavClient.UploadFile(templateSitePath, templateSiteLacalPath, userName, password);
                    Program.LogIt(Program.LogType.Info, "Upload File -  " + fileTemplate, "GenerateFolderOnWebDav_" + siteName);
                }
                catch (Exception ex) {
                    Program.LogIt(Program.LogType.Error, "GenerateFolderOnWebDav -  " + ex.Message, "filter");
                }                    
            }
            catch(Exception ex)
            {
                Program.LogIt(Program.LogType.Error, "GenerateFolderOnWebDav -  " + ex.Message, "filter");
            }
        }
    }
}
