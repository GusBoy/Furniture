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
                //if (p.Entities != null && p.Entities?.Count > 0)
                //{
                //    foreach (var dim in p.Entities)
                //    {
                //        p.Description += dim.Dimensions;
                //    }
                //}
                //else
                //{
                    p.Description += p.Info.Dimensions;
                //}

            }




            return Product2Show;
        }

        private bool? ConditionCheck( FurnitureCommon.ProductDirect ent, FurnitureCommon.ProductDirect prev)
        {
            bool conditionCheck = false;

            //if (ent.ComplexSku.StartsWith("CST-") )
            //{
            //    return conditionCheck;
            //}

            //if (ent.ComplexSku.StartsWith("CST-") && ent.ComplexSku.StartsWith("CST-"))
            //{
            //     conditionCheck = shortPrevSeriaId == shorSeriaId && ent.alternateDescription3==prev.alternateDescription3; //&& prev.itemClass == ent.itemClass;

            //}
            //else
            //{

                if (ent.statusCode != "C" && ent.statusCode != "N")
                {
                    return null;
                }

                if (prev == null) return true;

                var shortPrevSeriaId = prev.seriesID.ToLower().Substring(0, 3);
                var shorSeriaId = ent.seriesID.ToLower().Substring(0, 3);

                //  conditionCheck = shortPrevSeriaId == shorSeriaId && ent.alternateDescription3==prev.alternateDescription3; //&& prev.itemClass == ent.itemClass;
                conditionCheck = ent.alternateDescription3 == prev.alternateDescription3 && shortPrevSeriaId == shorSeriaId; //&& prev.itemClass == ent.itemClass;
            //}


            return conditionCheck;
        }

         public List<MainProductDirect> GroupByAll2All(List<MainProductDirect> mainsIntro, bool  addImages=true,StringBuilder errors=null)
        {
            List<MainProductDirect> mainsGroups = new List<MainProductDirect>();
            FurnitureCommon.MainProductDirect prev = null;
               var rDetectLeftRight = new System.Text.RegularExpressions.Regex("(-(?<side>[LR])\\d-[SI])|(-\\d(?<side>[LR])-[SI])");

            //  var mainsIntroGroup = mainsIntro.GroupBy( x=>x.Info.alternateDescription3 ).ToList();
            mainsIntro = mainsIntro.OrderByDescending(x => x.Info.alternateDescription3).ToList();
            int cnt = 0;

            foreach (var ent in mainsIntro)
            {
                RepairProductSwatch(ent);

                #region recalculate weight
                if (ent.Info.itemComponentQuantities!=null && ent.Info.itemComponentQuantities.Length>0 && ent.Info.standardShippingWeight==0)
                {
                    float sumWeight = 0;

                    foreach (var it in ent.Info.itemComponentQuantities)
                    {
                        var found = mainsIntro.FirstOrDefault(s => s.Info.sku == it.sku);
                        if (found != null)
                        {
                            sumWeight += found.Info.standardShippingWeight;
                        }

                    }

                    ent.Info.standardShippingWeight = sumWeight;
                }
                #endregion

                cnt++;

                if (prev == null)
                { 
                    var m = new MainProductDirect();
                    m.Info = ent.Info;
                    m.OptionSelected = ent.OptionSelected;
                    m.Entities.Add(ent.Info);
                    mainsGroups.Add(m);
                    prev = ent;

                    continue;
                }
                bool? conditionCheck = null;
                try
                {
                    conditionCheck = ConditionCheck(ent.Info, prev.Info);
                }catch(Exception ex)
                {
                    if (errors != null)
                    {
                        errors.AppendLine(ent.Info.sku+" "+ex.ToString());
                    }

                }


                if (conditionCheck == null) continue;
                 

                if (conditionCheck == true)
                {
                    var last = mainsGroups.Last();
                    if (last.Entities.FirstOrDefault(s => s.sku == ent.Info.sku) == null)
                    {
                        last.Entities.Add(ent.Info);
                    }

                }
                else
                {

                    var m = new MainProductDirect();
                    m.Info = ent.Info;
                    m.OptionSelected = ent.OptionSelected;
                    m.Entities.Add(ent.Info);
                    mainsGroups.Add(m);
                    prev = ent;
                }
            }

              Dictionary<string, int> countOpt = new Dictionary<string, int>();
            
              countOpt.Add("L", 0);
              countOpt.Add("R", 0);
            cnt = 0;

            foreach(var groupWithEqualName  in mainsGroups)
            {
                cnt++;

                if (groupWithEqualName.Entities.Count == 0) continue;

                 if (groupWithEqualName.Entities.Select(c => c.color).Distinct().Count() == 1)// один цвет у всех
                            {

                                    if (addImages)
                                    {
                                        FillProductWithPictures(groupWithEqualName.Entities, groupWithEqualName.Info);
                                    }
                              
                                
                               // GroupAdd(ref Product2Show,ref MainInfo, ready4Export);

                                 groupWithEqualName.Info.Side = IsLeft(rDetectLeftRight,  groupWithEqualName.Info);

                                if (groupWithEqualName.Info.Side == null)
                                {
                                    //diff options 
                                  
                                    groupWithEqualName.OptionSelected = "Options";
                                     
                                }

                                if (groupWithEqualName.Info.Side == "L")
                                {
                                  
                                    groupWithEqualName.OptionSelected = "Left/Right";
                                    foreach (var gVar in groupWithEqualName.Entities)
                                    {
                                        gVar.Side = IsLeft(rDetectLeftRight, gVar);

                                        
                                    }
                                }
                                if (groupWithEqualName.Info.Side == "R" )
                                {
                                  
                                    groupWithEqualName.OptionSelected = "Right/Left";
                                    foreach (var gVar in groupWithEqualName.Entities)
                                    {
                                        gVar.Side = IsLeft(rDetectLeftRight, gVar);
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
                                  if (addImages)
                                     {
                                       FillProductWithPictures(MainInfoColor.Entities, MainInfoColor.Info);
                                        }
                        groupWithEqualName.OptionSelected = MainInfoColor.OptionSelected;
                        
                                   // GroupAdd(ref Product2Show,ref MainInfoColor, ready4Export);
                                }

                            }

                

            }
             


            foreach(var m in mainsIntro)
            {
                var groupVar = mainsGroups.FirstOrDefault(p => p.Entities.Exists(pp => pp.sku == m.Info.sku));
                if (groupVar != null)
                {
                    if(groupVar.Entities.Count<=1)
                    {
                        m.OptionSelected = "Product";
                    }else
                    {
                        m.OptionSelected = groupVar.OptionSelected;
                    }
                    
                    foreach (var v in groupVar.Entities)
                    {
                        if (v.sku != m.Info.sku)
                        {
                            m.Entities.Add(v);

                        }
                    }
                    if (addImages)
                    {
                        FillProductWithPictures(groupVar.Entities, m.Info);
                    }
                }


            }



            foreach(var prod in mainsIntro)
            {
                if(prod.Entities.Count>0)
                {
                     var fullProdName = String.IsNullOrEmpty(prod.Info.ProductNameCustom) ? Utils.CreateProductName4ExportDirect(prod.Info) : prod.Info.ProductNameCustom;
                       
                     string  descriptionVar="<span class=\"hide prodvar\" data-name=\"" + fullProdName + "\" data-url=\""+ prod.Info.CustomBCUrl  +"\"></span>";
                     

                    foreach(var Ent in prod.Entities)
                    {
                       fullProdName = String.IsNullOrEmpty(Ent.ProductNameCustom) ? Utils.CreateProductName4ExportDirect(Ent) : Ent.ProductNameCustom;
                       
                       descriptionVar+="<span class=\"hide prodvar\" data-name=\"" + fullProdName + "\" data-url=\""+ Ent.CustomBCUrl  +"\"></span>";
                    }
                    
                    prod.Description+="<!--vars-->"+descriptionVar+"<!--/vars-->";
                    

                }
            }



             
            return mainsIntro;
        }


         public List<MainProductDirect> FillSingleProduct(List<MainProductDirect> mains, bool ready4Export = false,List<string> IgnoreCategoriesExport=null, List<string> IgnoreSeriesExport=null)
        {
            var Product2Show = new List<MainProductDirect>();

            //var rDetectLeftRight = new System.Text.RegularExpressions.Regex("(-(?<side>[LR])\\d-[SI])|(-\\d(?<side>[LR])-[SI])");
           
            foreach (var main in mains)
            {
                bool Ignore = false;
                if(!String.IsNullOrEmpty(  main.Info.defaultNavigableCategory))
                {
                    if (IgnoreCategoriesExport != null)
                    {
                        foreach (var sIgnore in IgnoreCategoriesExport)
                        {
                            if (main.Info.defaultNavigableCategory.StartsWith(sIgnore))
                            {
                                Ignore = true;
                                break;
                            }
                        }
                    }
                }

                if( IgnoreSeriesExport != null)
                {   
                        foreach (var sIgnore in IgnoreSeriesExport)
                        {
                            if (main.Info.seriesID==sIgnore)
                            {
                                Ignore = true;
                                break;
                            }
                        }
                }


                if (!Ignore)
                {
                    var MainInfo = new MainProductDirect() { Info = main.Info };
                    MainInfo.OptionSelected = "Product";
                    GroupAdd(ref Product2Show, ref MainInfo, ready4Export);
                }
            }

            string fullProdName = string.Empty;
            foreach (var p in  Product2Show)
            {
                fullProdName = String.IsNullOrEmpty(p.Info.ProductNameCustom) ? Utils.CreateProductName4ExportDirect(p.Info) : p.Info.ProductNameCustom;

                //p.Description ="<div class=\"descbox\" data-prod=\""+fullProdName+"\" data-sku=\""+p.Info.ComplexSku+"\">" +
                p.Description ="<div class=\"descbox\"><!--descbox-->" +
                    "<p>"+ p.Info.itemDescription + "</p>";
                if (!string.IsNullOrEmpty(p.Info.features))
                {
                    p.Description += "<h5>Features</h5><p>" + p.Info.features + "</p>";
                }
                
                if (p.Info.productDetails != null && p.Info.productDetails?.Length > 0)
                {
                    p.Description += "<h5>Details</h5><p><ul>";
                    foreach (var detail in p.Info.productDetails)
                    {
                        p.Description += "<li>" + detail + "</li>";
                    }
                    p.Description += "</ul></p>";
                }

                if(p.Info.itemMfgWarranty!=null )
                {
                    int days;
                    if (int.TryParse(p.Info.itemMfgWarranty, out days))
                    {
                         TimeSpan timeSpan = DateTime.Now.AddDays(days+1) - DateTime.Now;
                         DateTime age = DateTime.MinValue + timeSpan;
                         int years = age.Year - 1;
                         int months = age.Month - 1;
                         string sDate = (years!=0?(years.ToString() + " year/s "):("")) +(months!=0?(months.ToString() + " month/s "):(""));
                         if (years != 0 || months != 0)
                         { 
                            p.Description = p.Description + "<p>Manufacturer’s warranty " + sDate + " </p>";
                         }
                    }
                }
                try
                {
                    if (p.Info.productAvailabilityInfo != null && !p.Info.ComplexSku.StartsWith("CST-"))
                    {
                        var avail = p.Info.productAvailabilityInfo.FirstOrDefault();
                        if (avail != null && avail.firstDate != null)
                        {
                            p.Description = p.Description + "<p>Avalaible to ship by <span class=\"availdate\">" + avail.firstDate.Value.ToString("d MMM, yyyy") + "</span></p>";
                        }
                    }
                }catch(Exception exx) { 
                   //throw new Exception( p.Info.sku+ " "+ exx.ToString() );
                   Console.WriteLine(p.Info.sku+ " "+ exx.ToString());
                }

                if (p.Info.itemComponentQuantities != null && p.Info.itemComponentQuantities.Length > 0)
                {
                    if (!string.IsNullOrEmpty(p.Info.Dimensions))
                    {
                        p.Description += "<div class=\"dimbox\" data-sku=\"" + p.Info.ComplexSku + "\"><p>" + p.Info.Dimensions + "</p></div><!--/descbox--></div>";
                    }
                }
                else
                {
                    if (!string.IsNullOrEmpty(p.Info.Dimensions))
                    {
                        p.Description += "<div class=\"dimbox\" data-sku=\"" + p.Info.ComplexSku + "\"><b>" + fullProdName + "</b><p>" + p.Info.Dimensions + "</p></div><!--/descbox--></div>";
                    }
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

         private  void RepairProductSwatch( MainProductDirect  prodRepair)
        {
       
                if (String.IsNullOrEmpty(prodRepair.Info.itemColorSwatch))
                {
                    foreach (var im in prodRepair.Info.imageSet)
                    {
                        if (im.Contains("SWATCH"))
                        {
                            prodRepair.Info.itemColorSwatch = im;
                        }
                    }
              
            }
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
        public void FillProductWithPictures(List<ProductDirect> groupWithEqualName, ProductDirect prodG)
        {
            List<string> imList = new List<string>();
            //foreach (var im in prodG.imageSet)
            //{
            //    if (im.Length < 13) continue; //fixed for https://pict
            //    imList.Add(im);
            //}
             prodG.ImageByComplexSku = new Dictionary<string, string[]>();
            foreach (var groupProd in groupWithEqualName)
            {
                if (groupProd.imageSet != null && groupProd.imageSet.Count() > 0)
                {
                   
                    if (!prodG.ImageByComplexSku.ContainsKey(groupProd.ComplexSku))
                    {
                        prodG.ImageByComplexSku.Add(groupProd.ComplexSku, groupProd.imageSet);
                    }

                    foreach (var im in groupProd.imageSet)
                    {
                        if (im.Length < 13) continue; //fixed for https://pict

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

