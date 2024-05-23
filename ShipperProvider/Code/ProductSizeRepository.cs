using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using FurnitureDatabase;
using FurnitureDatabase.Model;
using Newtonsoft.Json;
 
using FurnitureCommon;
using static FurnitureCommon.Algo;
 

namespace ShipperProvider
{

    public class ProductSizeRepository
    {
        public TimeSpan InitTime { get; set; }
        public ProductSizeRepository() 
        { 
        
        }    


        public List<SkuBoxesDTO> GetAllDTO(string[] skus)
        {
            FDatabase db = new FDatabase(InitDB:false);
            InitTime = db.InitTime;
            var  prodsDTO = db.GetSkuBoxesDTO(skus);
            var listDTO =  prodsDTO.ToList();
            return listDTO;
        }

        public List<SkuBoxes> GetAll(List<SkuBoxesDTO> list)
        {
            
            List<SkuBoxes> lboxes=new List<SkuBoxes>(); 
            foreach (var item in list)
            {


                lboxes.Add(new SkuBoxes()
                {
                    Sku = item.ComplexSku,Category=GetSmartCategory(item.ComplexSku,item.Category),Boxes = JsonConvert.DeserializeObject<Algo.Box[]>( item.Boxes )
                });
            }

            return lboxes; 
        }

        public string GetSmartCategory(string sku="",string category="")
        {
            if(category.ToLower().StartsWith("mattresses") )
            {
                if (sku.StartsWith("CST-"))
                {
                    return FreightClubApi.Data.CategoryCONST.Mattress;
                }

                   return FreightClubApi.Data.CategoryCONST.BoxedMattress;
            }


            return FreightClubApi.Data.CategoryCONST.CasedGoodsFurniture;

        }


    }
}