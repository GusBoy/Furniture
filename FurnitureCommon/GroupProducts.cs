using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FurnitureCommon
{
    struct GroupProd
    {
        public string Key { get; set; }
        public List<ProductDirect> Entities { get; set; }
    }

    public  class GroupProducts
    {
        private void GroupAdd(ref List<MainProductDirect> Product2Show,ref MainProductDirect MainInfoKpg,bool ready4Export)
        {
            if (ready4Export)
            {
                foreach(var ent in MainInfoKpg.Entities )
                {
                    if(ent.Sync2BCdate < ent.LastUpdateFull  || ent.Sync2BCdate==null)
                    {
                        Product2Show.Add(MainInfoKpg);
                        break;
                    }
                }
                
            }
            else
            {
                Product2Show.Add(MainInfoKpg);
            }
        }

        public List<MainProductDirect> Convert(List<MainProductDirect> mains, bool ready4Export = false)
        {
            var Product2Show = new List<MainProductDirect>();

            var rDetectLeftRight = new System.Text.RegularExpressions.Regex("(-(?<side>[LR])\\d-[SI])|(-\\d(?<side>[LR])-[SI])");
            int cnt = -1;

            foreach (var main in mains)
            {
               
                if (main.Entities.Count > 1)
                {
                    //foreach (var ent in main.Entities.FindAll(cc => cc.itemComponentQuantities.Length > 0))
                    //{
                    //    cnt++;

                    //    var MainInfoKpg = new MainProductDirect() { Info = ent };
                    //    MainInfoKpg.Info.ProductName += " " + ent.color;
                    //    MainInfoKpg.OptionSelected = "Product";

                    //    GroupAdd(ref Product2Show, ref MainInfoKpg, ready4Export);
                    //}

                    //main.Entities.RemoveAll(p => p.itemComponentQuantities.Length > 0);




                    //var GroupsWithDiffName = main.Entities.GroupBy(e => e.alternateDescription3).ToList();//
                    var GroupsWithDiffName = from ent in main.Entities group ent by ent.alternateDescription3 into g select new GroupProd { Key = g.Key, Entities = g.ToList() };

                    Dictionary<string, int> countOpt = new Dictionary<string, int>();

                    countOpt.Add("L", 0);
                    countOpt.Add("R", 0);

                    foreach (var groupWithEqualName in GroupsWithDiffName)
                    {
                         
                        RepairProductSwatch(groupWithEqualName);
                         
                        if (groupWithEqualName.Entities.Count> 1 )// C одинаковым именем много продуктов.
                        {
                            var prodG = groupWithEqualName.Entities.FirstOrDefault();
                            
                            if (groupWithEqualName.Entities.Select(c => c.color).Distinct().Count() == 1)// один цвет у всех
                            {

                                cnt++;
                                FillProductWithPictures(groupWithEqualName, prodG);
                                var MainInfo = new MainProductDirect() { Info = prodG };
                                
                                GroupAdd(ref Product2Show,ref MainInfo, ready4Export);

                                prodG.Side = IsLeft(rDetectLeftRight, prodG);

                                if (prodG.Side == null)
                                {
                                    //diff options 
                                  
                                    MainInfo.OptionSelected = "Options";
                                    foreach (var gVar in groupWithEqualName.Entities)
                                    {

                                        cnt++;
                                        MainInfo.Entities.Add(gVar);
                                    }
                                }

                                if (prodG.Side == "L")
                                {
                                  
                                    MainInfo.OptionSelected = "Left/Right";
                                    foreach (var gVar in groupWithEqualName.Entities)
                                    {
                                        gVar.Side = IsLeft(rDetectLeftRight, gVar);

                                        MainInfo.Entities.Add(gVar);
                                    }
                                }
                                if (prodG.Side == "R" )
                                {
                                  
                                    MainInfo.OptionSelected = "Right/Left";
                                    foreach (var gVar in groupWithEqualName.Entities)
                                    {
                                        gVar.Side = IsLeft(rDetectLeftRight, gVar);
                                        MainInfo.Entities.Add(gVar);
                                    }
                                }

                            }
                            else //multicolors
                            {
                               var colorsGroup = groupWithEqualName.Entities.GroupBy(c => new { c.color ,c.groupingID }).ToList();

                   

                                var MainInfoColor = new MainProductDirect();// { Info = prodG1 };

                             
                                var MainInfoOption = new MainProductDirect();

                                
                                foreach (var cGProd in colorsGroup)
                                {
                                   

                                    foreach (var cProd in cGProd)
                                    {
                                        cProd.Side = IsLeft(rDetectLeftRight, cProd);

                                        if (cProd.Side == null)
                                        {
                                            //diff options 
                                            MainInfoColor.OptionSelected = "Colors";
                                            
                                            if (MainInfoColor.Info == null) MainInfoColor.Info = cProd;

                                            MainInfoColor.Entities.Add(cProd);
                                            
                                        }
                                        else
                                        {
                                            if (cProd.Side == "L")
                                            {
                                                countOpt["L"] = countOpt["L"] + 1;

                                                if (MainInfoOption.Info == null) MainInfoOption.Info = cProd;

                                                if (MainInfoOption!=null) MainInfoOption.OptionSelected = "Left/Right-Colors";

                                                MainInfoOption.Entities.Add(cProd);
                                               
                                            }else
                                            {
                                                countOpt["R"] = countOpt["R"] + 1;

                                                if (MainInfoOption.Info == null) MainInfoOption.Info = cProd;

                                                if (MainInfoOption != null)  MainInfoOption.OptionSelected = "Right/Left-Colors";

                                                MainInfoOption.Entities.Add(cProd);
                                               
                                            }
                                        }
                                    }

                                }

                                if (countOpt["L"] > 1 || countOpt["R"]>1)
                                {
                                    MainInfoOption.OptionSelected = "Options";
                                }

                              
                                if (MainInfoColor.Info != null)
                                {
                                    FillProductWithPictures(MainInfoColor.Entities, MainInfoColor.Info);
                            
                                    GroupAdd(ref Product2Show,ref MainInfoColor, ready4Export);
                                }

                            }


                          

                            //variants create 



                        }
                        else
                        {
                            //one product
                            var MainInfo = new MainProductDirect() { Info = groupWithEqualName.Entities.FirstOrDefault() };
                            MainInfo.OptionSelected = "Product";
                          
                            GroupAdd(ref Product2Show,ref MainInfo, ready4Export);

                        }
                    }

                }
                else
                {
                    //one product
                    var MainInfo = new MainProductDirect() { Info = main.Info };
                    MainInfo.OptionSelected = "Product";

                    
                    GroupAdd(ref Product2Show,ref MainInfo, ready4Export);
                }

            }

            foreach (var p in  Product2Show)
            {

                p.Description = p.Info.itemDescription + "<br/>";
                if (!string.IsNullOrEmpty(p.Info.features))
                {
                    p.Description += "<b>Features</b><br/>" + p.Info.features + "<br/>";
                }

                if (p.Info.productDetails != null && p.Info.productDetails?.Length > 0)
                {
                    p.Description += "<ul>";
                    foreach (var detail in p.Info.productDetails)
                    {
                        p.Description += "<li>" + detail + "</li>";
                    }
                    p.Description += "</ul>";
                }
                if (p.Entities != null && p.Entities?.Count > 0)
                {
                    foreach (var dim in p.Entities)
                    {
                        p.Description += dim.Dimensions;
                    }
                }
                else
                {
                    p.Description += p.Info.Dimensions;
                }

            }




            return Product2Show;
        }

       

        private  string IsLeft(System.Text.RegularExpressions.Regex rDetectLeftRight, ProductDirect prodG)
        {
            string isLeftSide = null;
            var ma = rDetectLeftRight.Match(prodG.itemScene7ImageSet + "");
            if (ma.Success)
            {
                isLeftSide = ma.Groups["side"].Value == "L" ? "L" : "R";
            }

            return isLeftSide;
        }

        private  void RepairProductSwatch( GroupProd  groupWithEqualName)
        {
       
                foreach(var prodRepair in groupWithEqualName.Entities)
                if (String.IsNullOrEmpty(prodRepair.itemColorSwatch))
                {
                    foreach (var im in prodRepair.imageSet)
                    {
                        if (im.Contains("SWATCH"))
                        {
                            prodRepair.itemColorSwatch = im;
                        }
                    }
              
            }
        }
        private void FillProductWithPictures(List<ProductDirect> groupWithEqualName, ProductDirect prodG)
        {
            List<string> imList = new List<string>();
            foreach (var groupProd in groupWithEqualName)
            {
                if (groupProd.imageSet != null && groupProd.imageSet.Count() > 0)
                {
                    foreach (var im in groupProd.imageSet)
                    {
                        if (imList.FirstOrDefault(mm => mm == im) == null)
                        {
                            imList.Add(im);
                        }
                    }
                }
            }
            prodG.imageSet = imList.ToArray();
        }
        private  void FillProductWithPictures(GroupProd groupWithEqualName, ProductDirect prodG)
        {
            List<string> imList = new List<string>();
            foreach (var groupProd in groupWithEqualName.Entities)
            {
                if (groupProd.imageSet != null && groupProd.imageSet.Count() > 0)
                {
                    foreach (var im in groupProd.imageSet)
                    {
                        if (imList.FirstOrDefault(mm => mm == im) == null)
                        {
                            imList.Add(im);
                        }
                    }
                }
            }
            prodG.imageSet = imList.ToArray();
        }
    }
}

