using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using FurnitureDatabase;
using FurnitureDatabase.Model;
using Newtonsoft.Json;
 
using FurnitureCommon;
using static FurnitureCommon.Algo;
using System.Net.Http;
using System.Threading.Tasks;
using System.Text;
using Azure.Core;
using BigCommerceAPI.Data;
using System.IdentityModel;


namespace ShipperProvider
{

    public class ProductSizeRepository
    {
        public TimeSpan InitTime { get; set; }
        public ProductSizeRepository() 
        { 
        
        }     
          public async Task<List<SkuBoxesDTO>> GetCachedAllDTO(string[] skus)
        {
            string content = "";
            try { 
                HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post,WebSettings.ServiceApiUrl + "/api/Work/GetBoxes");
               
                request.Headers.Add("Client_Id", WebSettings.SecretKeyToRunFurnitureService);
                request.Headers.Add("Login","orange5");

              var jsonSkus = JsonConvert.SerializeObject(skus);
                request.Content = new StringContent(jsonSkus, Encoding.UTF8, "application/json");


            using (HttpClient client = new HttpClient())
            {
                HttpResponseMessage response =  client.SendAsync(request).Result;
                content = await response.Content.ReadAsStringAsync();

                 if(content== "Can not find domain")
                    {
                        return new List<SkuBoxesDTO>();
                    }


                        List<SkuBoxesDTO> list = JsonConvert.DeserializeObject<List<SkuBoxesDTO>>(content);

                
                return list;

            }
             }catch(Exception ex)
                {
                       throw new Exception(ex.ToString()+" DATA:"+"\r\n"+content);
                    
                }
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