using FurnitureCommon;
using FurnitureDatabase.Model;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace FurnitureService
{

    public class ImportProducts
    {
        public class ExtPriceProductAPIValueComparer : ObjectsComparer.AbstractValueComparer<ExtPriceProductAPI>
        {
            public override bool Compare(ExtPriceProductAPI obj1, ExtPriceProductAPI obj2, ObjectsComparer.ComparisonSettings settings)
            {
                return ImportProducts.comparerExtPriceProductAPI.Compare(obj1, obj2); //Implement comparison logic here
            }

        }

        private FurnitureDatabase.FDatabase db = null;
        private ObjectsComparer.Comparer<ProductAPI> comparerProductAPI = null;
        private ObjectsComparer.Comparer<CoasterProductAPI> comparerCoasterProductAPI = null;
        public static ObjectsComparer.Comparer<ExtPriceProductAPI> comparerExtPriceProductAPI = new ObjectsComparer.Comparer<ExtPriceProductAPI>();
        private ObjectsComparer.Comparer<PackageApiPaged> comparerPackageApiPaged = null;
        private ObjectsComparer.Comparer<FurnitureCommon.Productdetail> comparerProductDirectDetail = null;
        private ObjectsComparer.Comparer<FurnitureCommon.ProductDirect> comparerProductDirect = null;

        private NotifyLog notifyLog = null;



        public ImportProducts(NotifyLog notifyLog)
        {
            db = new FurnitureDatabase.FDatabase();

            this.notifyLog = notifyLog;
           
            comparerProductAPI = new ObjectsComparer.Comparer<ProductAPI>();
            comparerPackageApiPaged = new ObjectsComparer.Comparer<PackageApiPaged>();

            comparerCoasterProductAPI = new ObjectsComparer.Comparer<CoasterProductAPI>();

            comparerProductAPI.AddComparerOverride<ExtPriceProductAPI>(new ExtPriceProductAPIValueComparer());
            comparerPackageApiPaged.AddComparerOverride<ExtPriceProductAPI>(new ExtPriceProductAPIValueComparer());


            comparerProductDirectDetail = new ObjectsComparer.Comparer<FurnitureCommon.Productdetail>();
            comparerProductDirect = new ObjectsComparer.Comparer<FurnitureCommon.ProductDirect>();

        }
        public async Task<int> SaveAllCoasterProductsToProductImported(string customer)
        {
            string log = "Coaster";
            Program.LogIt(Program.LogType.Info, "Begin SaveAllCoasterProductsToProductImported", log);
            try
            {
                var productDtoList = db.GetProductFullDataAllDirect();
                var productsList = db.GetCoasterProductAllOrderedBy(customer, "FieldForGrouping").ToList();
                StringBuilder logdb =  new StringBuilder();
                int countOfMoved = 0, cnt = 0;
     
                foreach (var product in productsList)
                {
                    var prodAPICoaster = db.GetProcessedCoasterProduct(product, logdb);
                    var prodDirect = db.GetProductBySkuDirect(prodAPICoaster.Sku);
                    CoasterProductAPI prodAPIDirect = null;
                    if (prodDirect != null)
                    {
                        prodAPIDirect = JsonConvert.DeserializeObject<CoasterProductAPI>(prodDirect.FullData);
                    }
                    else
                    {
                          Program.LogIt(Program.LogType.Info, prodAPICoaster.Sku + " new product", log);
                    }

                    var result = await AddCoasterProductToProductDirect(product, SSettings.CoasterFreight, productDtoList, logdb);
                    cnt++;
                    if (result > 0)
                    {
                            countOfMoved++;
                            Program.LogIt(Program.LogType.Info, cnt + " of " + productsList.Count + " sku:" + product.Sku, log);
                    }
                    else
                    {
                            Program.LogIt(Program.LogType.Info, cnt + " of " + productsList.Count + " IGNORE sku:" + product.Sku, log);
                    }
                }
              
                
                Program.LogIt(Program.LogType.Error, "Image problems:"+logdb.ToString(), log+"-Image");

                Program.LogIt(Program.LogType.Info, "Imported Coaster Products:"+countOfMoved, log);
                return countOfMoved;
            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, ex.ToString(), log);
            }

            return -1;
        }

         public async Task<int> AddCoasterProductToProductDirect(CoasterProductImportedDTO coasterProduct, float freight ,IEnumerable<ProductImportedDTO> productDtoList,StringBuilder sbLogg)
        {           
            if (coasterProduct.isDuplicatedName) return -1;

            ProductDirect productDirect = new ProductDirect();
            var coasterProductView = db.GetProcessedCoasterProduct(coasterProduct,sbLogg);
            var productFromAPI = coasterProductView.ProductFromAPI;
            string productName = (string.IsNullOrEmpty(coasterProduct.ProductNameForDuplicate)) ? coasterProduct.ProductName : coasterProduct.ProductNameForDuplicate;

            if (string.IsNullOrEmpty(coasterProductView.MainImageURL))
            {
                coasterProductView.MainImageURL = "https://furniture.orange5.com/Images/image-coming-soon.jpg";
            }

            productDirect.AllPrice = new ExtPriceProductAPI();
            productDirect.AllPrice.basePrice = (float)coasterProduct.Price;
            productDirect.AllPrice.sku = coasterProductView.Sku;
            productDirect.AllPrice.netPriceBeforeFreight = 0;
            productDirect.AllPrice.freight = freight;//using
            productDirect.AllPrice.expressFreight = 0;//using

              int updated = 0;
            var originalProductDto = productDtoList.FirstOrDefault(c => c.Sku == coasterProductView.Sku);
            ProductDirect originaProductDirect = null;
            if (originalProductDto != null)
            {
               originaProductDirect=AshleyApi.AshleyApiClient.Deserialize<ProductDirect>(originalProductDto.FullData);
            }
            
            productDirect.statusCode = coasterProduct.isDiscontinued ? "D" : "C";
            productDirect.statusDescription = coasterProduct.isDiscontinued ? "Discontinued" : "Current";


            if (originaProductDirect == null)
            {
                productDirect.itemStatusChangedDate = coasterProduct.LastUpdate.Value;
            }
            else
            {
               
                if (productDirect.statusCode != originaProductDirect.statusCode)
                {
                    productDirect.itemStatusChangedDate=coasterProduct.LastUpdate.Value;
                }else
                {
                    productDirect.itemStatusChangedDate = originaProductDirect.itemStatusChangedDate;
                }
            }

   
            

            productDirect.alternateDescription3 = coasterProduct.FieldForGrouping; // "short description"
            productDirect.BrandName = "Coaster";  // coasterProduct.SubBrandName;
            productDirect.defaultNavigableCategory = coasterProduct.Category;
            productDirect.color = productFromAPI.MainColor;
            productDirect.colorSet = new string[] { };
            productDirect.sku = coasterProductView.Sku;
            productDirect.ComplexSku = coasterProductView.Sku;
            productDirect.customStyle = coasterProduct.Style;
            productDirect.style = coasterProduct.Style;
            productDirect.Dimensions = coasterProduct.Dimensions;
            productDirect.standardShippingWeight = (float) productFromAPI.BoxWeight;
            productDirect.friendlyDescription = productName;
            productDirect.image = coasterProductView.MainImageURL;
            productDirect.imageSet = coasterProductView.ImageURLs.ToArray();
            productDirect.itemColorSwatch = "";// url to picture of texture.
            productDirect.isCommodity = true;
            productDirect.unitOfMeasure = "EA";
            productDirect.metricCubes = (float)productFromAPI.Cubes;
            productDirect.priceInfo = new Priceinfo[]
            {
               new Priceinfo(){ itemPrice = (float)coasterProduct.Price, 
                   itemNumber=coasterProductView.Sku}
            };
            productDirect.itemComponentQuantities = new Itemcomponentquantity[] { };

            productDirect.productAvailabilityInfo = new ProductavailabilityinfoDirect[]
            {
                new ProductavailabilityinfoDirect(){
                firstDate = productDirect.itemStatusChangedDate,//coasterProduct.LastUpdate.Value,
                firstDateQty = coasterProduct.InventoryCount,
                itemNumber = coasterProduct.Sku
            }
            };
                        
            var productSize = CoasterProductAPIUtils.GetSizeForProduct(productFromAPI);
            if (productSize != null)
            {
                productDirect.standardDepth = (float)productSize.Length;//need size
                productDirect.standardHeight = (float)productSize.Height;//need size
                productDirect.standardWidth = (float)productSize.Width;//need size
            }
            BoxSize boxSize = null;
            try
            {
                boxSize = CoasterProductAPIUtils.GetBoxSizeForProduct(productFromAPI);
            }catch(Exception exx)
            {
                  string sjson = JsonConvert.SerializeObject(coasterProduct);
                  Program.LogIt(Program.LogType.Error, exx.ToString()+"\r\n"+sjson, "Coaster");
            }

            if (boxSize == null)
            {
                boxSize = productSize;
            }
            if (boxSize != null)
            {
                productDirect.standardCartonDepth = (float)boxSize.Length;//need size
                productDirect.standardCartonHeight = (float)boxSize.Height;//need size
                productDirect.standardCartonWidth = (float)boxSize.Width;//need size
            }

            productDirect.itemDescription = coasterProductView.Description; //long description;
            productDirect.productDetails = null;

            productDirect.qtyPerBox = productFromAPI.PackQty;
            productDirect.seriesName = coasterProduct.Collection;
            productDirect.seriesID = coasterProduct.FieldForGrouping;
            productDirect.upc = productFromAPI.Upc;

            
           
            //productDirect.ComplexSku = "";
            //originaProductDirect.ComplexSku = "";
            if (!CompareProductDirect(productDirect, originaProductDirect,new List<string>() { "Dimensions","ComplexSku","BrandName","CustomBCUrl","productAvailabilityInfo[0].firstDate.Value" }))
            {
                updated = await db.ProductUpdateOrInsertDirectFull(new ProductAvailableDTO()
                {
                    Sku = productDirect.sku,
                    IsOutOfStock = coasterProduct.InventoryCount <= 0,
                    Quantity = coasterProduct.InventoryCount,
                    Price = (float)coasterProduct.Price,
                    Unavailable = coasterProduct.InventoryCount <= 0,
                    Warehouse = ""
                }, JsonConvert.SerializeObject(productDirect, Formatting.Indented), coasterProduct.Category,
                     productDirect.statusCode, coasterProduct.FieldForGrouping, productDirect.BrandName,
                     productDirect.sku, productName);
            }

            return updated;

        }
       
        public void AutoMapCustomCategory(string filterCategory = null, string filterSku = null)
        {
            try
            {
                Program.LogIt(Program.LogType.Info, "BeginAutoMap", "automap");
                var db1 = new FurnitureDatabase.FDatabase();

                List<ProductDirect> listSaved = db1.LoadItemsProductDirect();
                var mapCats = db1.GetListMapCategoryDTO();
                var mapCatsCoaster = db1.GetListMapCategoryCoasterDTOCustomer(SSettings.AshleyCustomer);

                if (!String.IsNullOrEmpty(filterCategory))
                {
                    listSaved = listSaved.FindAll(c => c.defaultNavigableCategory == filterCategory);
                }
                if (!String.IsNullOrEmpty(filterSku))
                {
                    listSaved = listSaved.FindAll(c => c.sku == filterSku);
                }

                foreach (var prod in listSaved)
                {
                    if (String.IsNullOrEmpty(prod.CategoryWondersign))
                    {
                        if (!string.IsNullOrEmpty(prod.ProductName))
                        {

                            MapCategoryDTO mapProdCategories = null;
                            if (prod.ComplexSku.StartsWith("CST"))
                            {
                               mapProdCategories= mapCatsCoaster.FirstOrDefault(c => c.AshleyCategory == prod.defaultNavigableCategory);
                            }else
                            {
                               mapProdCategories= mapCats.FirstOrDefault(c => c.AshleyCategory == prod.defaultNavigableCategory);
                            }

                            if (mapProdCategories != null)
                            {
                                if (prod.ComplexSku.StartsWith("CST"))
                                {
                                    db1.ProductMapCategoryToSize(prod, mapCatsCoaster);
                                }else
                                {
                                    db1.ProductMapCategoryToSize(prod, mapCats);
                                }
                            }
                            else
                            {
                                string catNew = prod.defaultNavigableCategory.Replace(" - ", "-");
                                Program.LogIt(Program.LogType.Error,prod.sku+ " Not found category " + catNew, "automapNew");
                                notifyLog.AddNotify(notifyLog.NotFoundCategory,prod.sku+":\""+ catNew+"\" name:"+prod.ProductName);

                                if (!(String.IsNullOrEmpty(catNew) || String.IsNullOrWhiteSpace(catNew)))
                                {
                                    if (prod.ComplexSku.StartsWith("CST"))
                                    {
                                        _ = db1.MapCoasterCategoryInsertCustomer(prod.defaultNavigableCategory, catNew, "", SSettings.AshleyCustomer);

                                        notifyLog.AddNotify(notifyLog.CoasterAPIAddedNewCategory, catNew);
                                    }
                                    else
                                    {
                                        _ = db1.MapCategoryInsert(prod.defaultNavigableCategory, catNew, "");
                                        notifyLog.AddNotify(notifyLog.AshleyAPIAddedNewCategory, catNew);
                                    }
                                    mapCats.Add(new MapCategoryDTO() { AshleyCategory = prod.defaultNavigableCategory, GregCategory = catNew });
                                }
                            }
                        }

                        if (string.IsNullOrEmpty(prod.CategoryWondersign))
                        {
                            Program.LogIt(Program.LogType.Error, prod.sku + " not found category", "automap");
                              notifyLog.AddNotify(notifyLog.NotFoundCategory,prod.sku+":\" name:"+prod.ProductName);

                        }
                        else
                        {
                            Program.LogIt(Program.LogType.Info, prod.sku + " " + prod.CategoryWondersign, "automap");
                        }

                    }
                }

                Program.LogIt(Program.LogType.Info, "EndAutoMap", "automap");
            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, ex.ToString(), "automap");
            }
        }

        public void AutoMapCustomCategoryCustomer(string filterCategory = null, string filterSku = null)
        {
            try
            {
                Program.LogIt(Program.LogType.Info, "BeginAutoMap", "automap");
                var db1 = new FurnitureDatabase.FDatabase();

                List<ProductDirect> listSaved = db1.LoadItemsProductDirectCustomer(SSettings.AshleyCustomer);
                var mapCats = db1.GetListMapCategoryDTOCustomer(SSettings.AshleyCustomer);

                //listSaved = listSaved.FindAll(c => c.sku == "PKG018853" || c.sku == "PKG018865");

                if (!String.IsNullOrEmpty(filterCategory))
                {
                    listSaved = listSaved.FindAll(c => c.defaultNavigableCategory == filterCategory);
                }
                if (!String.IsNullOrEmpty(filterSku))
                {
                    listSaved = listSaved.FindAll(c => c.sku == filterSku);
                }


                foreach (var prod in listSaved)
                {
                    if (SSettings.IgnoreCategoriesExport.FirstOrDefault(cat => prod.defaultNavigableCategory.StartsWith(cat)) != null)
                    {
                        continue;
                    }

                    if (String.IsNullOrEmpty(prod.CategoryWondersign))
                    {
                        if (!string.IsNullOrEmpty(prod.ProductName))
                        {

                            var mapProdCategories = mapCats.FirstOrDefault(c => c.AshleyCategory == prod.defaultNavigableCategory);
                            if (mapProdCategories != null)
                            {
                                db1.ProductMapCategoryToSize(prod, mapCats, SSettings.AshleyCustomer);
                            }
                            else
                            {
                                string catNew = prod.defaultNavigableCategory.Replace(" - ", "-");
                                Program.LogIt(Program.LogType.Error, "Not found category " + prod.defaultNavigableCategory, "automapNew");
                                _ = db1.MapCategoryInsertCustomer(prod.defaultNavigableCategory, catNew, "", SSettings.AshleyCustomer);
                                mapCats.Add(new MapCategoryDTO() { AshleyCategory = prod.defaultNavigableCategory, GregCategory = catNew });

                            }
                        }

                        if (string.IsNullOrEmpty(prod.CategoryWondersign))
                        {
                            Program.LogIt(Program.LogType.Info, prod.sku + " not found category", "automap");
                        }
                        else
                        {
                            Program.LogIt(Program.LogType.Info, prod.sku + " " + prod.CategoryWondersign, "automap");
                        }

                    }
                }

                Program.LogIt(Program.LogType.Info, "EndAutoMap", "automap");
            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, ex.ToString(), "automap");
            }
        }

        public async Task<ReturnExtPriceProductAPI> GetPrices(string skus)
        {
            using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
                SSettings.AshleyClientId, SSettings.AshleyUserPassword,
                SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey, SSettings.AshleyShipToAddress, SSettings.AshleyWarehouse))
            {

                return await api.GetPriceBySkuApiJson(skus);

            }
        }

        public void FillDirectItemFullDataByApisSku()
        {
            try
            {
                using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
                         SSettings.AshleyClientId, SSettings.AshleyUserPassword,
                         SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey, SSettings.AshleyShipToAddress, SSettings.AshleyWarehouse))
                {

                    var stateItem = db.GetState(SSettings.AshleyCustomer);

                    DateTime start = DateTime.Now;

                    var skusCats = new List<SkuCategoryBrand>(db.GetProductAllSkusLastUpdated());
                    //string[] arrayNoPrice = { "W775-48", "W267W12", "U94202S9", "U94202S8", "U94202S7", "U94202S6", "U94202S5", "U94202S4", "U94202S3", "U94202S2", "U94202S11", "U94202S10", "U94202S1", "U94138S3", "U94138S2", "U94138S1", "U94108S5", "U94108S4", "U94108S3", "U94108S2", "U94108S1", "U8530618", "U8530615", "U8530613", "U8530518", "U8530515", "U8530513", "U71605S7", "U71605S6", "U71605S5", "U71605S4", "U71605S3", "U71605S2", "U71605S1", "U7160582", "U71604S7", "U71604S6", "U71604S5", "U71604S4", "U71604S3", "U71604S2", "U71604S1", "U7160482", "U6480618", "U6480615", "U6480613", "U6480518", "U6480515", "U6480513", "U6460606", "U6370206", "U63405S7", "U63405S6", "U63405S5", "U63405S4", "U63405S3", "U63405S2", "U63405S1", "U6340513", "U63404S7", "U63404S6", "U63404S5", "U63404S4", "U63404S3", "U63404S2", "U63404S1", "U6340413", "U60900S7", "U60900S6", "U60900S5", "U60900S4", "U60900S2", "U60900S1", "U6090096", "U6090094", "U6090082", "U6090081", "U6090052", "U6090047", "U59604S6", "U59604S5", "U59604S3", "U59604S2", "U5960413", "U59603S7", "U59603S6", "U59603S3", "U59603S2", "U5960313", "U5950518", "U5950515", "U5950513", "U5950418", "U5950415", "U5950413", "U52402S2", "U4480561", "U4380898", "U4380887", "U4380874", "U43702S3", "U43702S2", "U43702S1", "U4370282", "U4370247", "U4370218", "U43701S3", "U43701S2", "U43701S1", "U3070547", "U3070514", "U3070513", "U28005S3", "U28005S2", "U28005S1", "U2800518", "U2800515", "U2800513", "U2570582", "U2570547", "U2570518", "U2550218", "U2550215", "U2550213", "U2540218", "U2540215", "U2540213", "U2540118", "U2540115", "U2540113", "U1520682", "U1520618", "U1520615", "U1520582", "U1520518", "U1520515", "U1280718", "U1280715", "U1280713", "U1280618", "U1280615", "U1280613", "T990-3", "T990-00", "T988-4", "T988-2", "T988-18", "T974-4", "T957-8", "T957-16", "T930-9", "T930-3", "T904-9", "T904-3", "T901-9", "T891-9", "T891-2", "T880-1", "T873-4", "T873-2", "T873-1", "T829-8", "T829-2", "T823-8", "T823-6", "T822-4", "T822-2", "T822-1", "T802-1", "T755-9", "T747-4", "T736-3", "T711-8", "T711-6", "T648-7", "T648-3", "T648-20", "T637-4", "T637-3", "T637-107", "T523-9", "T468-00", "T382-7", "T382-6", "T310-417", "T310-317", "T310-217", "T310-117", "T185-8", "T136-8", "T136-2", "T127-699", "T099-1", "T023-13", "R406182", "R406181", "R406172", "R406162", "R406161", "R406132", "R406131", "R406112", "R406111", "R406102", "R406101", "R406072", "R406071", "R406062", "R406061", "R406051", "R406042", "R406041", "R406032", "R406031", "R406022", "R406002", "R406001", "R405932", "R405912", "R405612", "R405602", "R405582", "R405432", "R405431", "R405372", "R405371", "R405352", "R405342", "R405341", "R405322", "R405312", "R405302", "R405301", "R405282", "R405281", "R405272", "R405271", "R405252", "R405251", "R405182", "R405181", "R405092", "R405091", "R405072", "R405031", "R404971", "R404922", "R404911", "R404901", "R404852", "R404622", "R404621", "R404512", "R404511", "R403742", "R402702", "R402701", "R402541", "R402131", "R402112", "R401962", "R400801", "R400502", "Q781003K", "Q780003K", "Q373003K", "Q371003K", "Q320001T", "PKG015461", "PKG014478", "PKG014477", "PKG013871", "PKG013057", "PKG013056", "PKG012999", "PKG012995", "PKG008824", "P801-838", "P801-835", "P801-820", "P791P17", "P791-815", "P784-821", "P784-815", "P465-822", "P465-820", "P465-625", "P358-615", "P358-601A", "P335-081", "P312-047", "P297-070", "P160-821", "P160-703", "M9X972", "M9X952", "M9X942", "M9X932", "M9X872", "M9X852", "M9X842", "M9X832", "M9X752", "M9X742", "M9X732", "M91X22", "M69731", "M69711", "M69511", "M674M8", "M674M7", "M674M6", "M674M5", "M674M4", "M674M3", "M674M2", "M674M1", "M62951", "M62941", "M62931", "M628M8", "M628M7", "M62851", "M62841", "M62831", "M50651", "M50551", "M50541", "M42751", "M42741", "M42731", "M42651", "M42641", "M42631", "M42621", "M42611", "M42551", "M42541", "M42531", "M42521", "M42511", "M41751", "M41741", "M41731", "M41721", "M41651", "M41641", "M41631", "M41621", "M41611", "M41551", "M41541", "M41531", "M41521", "M41511", "M40751", "M40741", "M40731", "M40721", "M40651", "M40641", "M40631", "M40621", "M40611", "M40551", "M40541", "M40531", "M40521", "M40511", "L725109", "L430784", "L428174", "L208344", "L208334", "L208324", "L208124", "L206082", "L206072", "L206062", "L204494", "L204474", "L204464", "L204424", "L204024", "L201944", "L180164", "L180124", "L177964", "L177944", "L123904", "L123874", "L100724", "L000138", "H755-44", "H755-17", "H755-11", "H675-44", "H675-17", "H675-11", "H675-01A", "H505-510", "H400-110", "EB5514-231", "EB3660-231", "EB3660-144", "EB3392-245", "EB2712-245", "EB2712-231", "EB2520-191", "EB2520-145", "EB2520-143", "EB2520-131", "EB2320-291", "EB2320-191", "EB2320-144", "EB2320-131", "EB2270B2", "EB2270B1", "EB2270-156", "EB2120-191", "EB2120-144", "EB2120-131", "EB1221-245", "EB1221-231", "EB1198B5", "EB1198B3", "D980D4", "D980-60", "D980-01", "D974-35", "D974-01", "D974-00", "D924D3", "D924-60", "D924-01", "D924-00", "D596-60", "D596-00", "D594-01", "D580-02", "D394-425", "D199-15", "D154-223", "D121-830", "D121-730", "D120-530", "B989-31", "B924-93", "B924-46", "B924-31", "B792B9", "B792B8", "B792B4", "B777B9", "B777B12", "B772-31", "B759B9", "B759B8", "B759B2", "B742B25", "B742B24", "B733-92", "B719-31", "B687-92", "B687-46", "B687-31", "B650-46", "B650-22", "B642-93", "B642-46", "B560-46", "B553B18", "B553-131", "B502-53", "B446-21", "B376-92", "B3487-31", "B331-46", "B3290-36", "B3290-245", "B3290-231", "B267-57", "B267-48", "B267-31", "B267-21", "B2588B4", "B2588B3", "B2588B2", "B2588B1", "B2588-92", "B2588-44", "B2588-31", "B248-92", "B248-46", "B248-31", "B211B1", "B2119B6", "B2119B3", "B2119-158", "B200B6", "B200-46", "B192B8", "B192B4", "B192B34", "B192B33", "B192B31", "B192B3", "B192B28", "B192B27", "B192B24", "B192B21", "B192B2", "B192B19", "B192B17", "B192B16", "B192B13", "B192B1", "B192-92", "B192-87", "B192-58", "B192-57", "B192-53", "B192-46", "B192-31", "B192-11", "B181-21", "B1446-92", "B1446-245", "B1446-231", "B1420B34", "B1420B3", "B1420B2", "B1420-58", "B1420-31", "B139-46", "B138-87", "B138-46", "B129-77", "B1290-92", "B1145-92", "B1145-57", "B1145-345", "B1145-231", "B1126-92", "B1126-87", "B1126-77", "B1126-46", "B1126-35", "B1126-31", "B106-59", "B1050B16", "B1050B14", "A8010298", "A8010297", "A8010293", "A8010292", "A8010291", "A8010281", "A8010275", "A8010274", "A8010273", "A8010264", "A8010241", "A8010222", "A8010215", "A8010214", "A8010211", "A8010207", "A8010154", "A8010149", "A8010127", "A8000356", "A8000352", "A8000348", "A8000342", "A8000329", "A8000325", "A8000320", "A8000318", "A8000265", "A4000359", "A4000358", "A4000357", "A4000225", "A4000139", "A4000137", "A4000110", "A4000074", "A3000343", "A3000341", "A3000330", "A3000326", "A3000325", "A3000265", "A3000256", "A3000250", "A3000241", "A3000202", "A3000174", "A3000135", "A3000111", "A3000081", "A3000052", "A2000583", "A2000542", "A2000535S", "A2000535", "A2000534S", "A2000534", "A2000517", "A2000516", "A2000514", "A2000513", "A2000508S", "A2000508", "A2000507S", "A2000507", "A2000506S", "A2000506", "A2000501S", "A2000500S", "A2000499S", "A2000498S", "A2000498", "A2000497S", "A2000497", "A2000496S", "A2000495S", "A2000494S", "A2000485J", "A2000485", "A2000484J", "A2000484", "A2000464", "A2000456", "A2000446", "A2000428", "A2000424", "A2000255", "A2000136", "A2000135", "A2000110", "A1001028P", "A1001028", "A1001025T", "A1001024T", "A1001023T", "A1001021P", "A1001021", "A1001020P", "A1001020", "A1001012P", "A1001012", "A1001010P", "A1001010", "A1001008P", "A1001008", "A1001005P", "A1001004P", "A1000967P", "A1000962P", "A1000961P", "A1000960P", "A1000959P", "A1000958P", "A1000957P", "A1000956P", "A1000942P", "A1000939P", "A1000937", "A1000936", "A1000930P", "A1000929P", "A1000928P", "A1000927P", "A1000926P", "A1000925P", "A1000918P", "A1000917P", "A1000916P", "A1000915P", "A1000914T", "A1000913T", "A1000912T", "A1000912", "A1000909T", "A1000899P", "A1000898P", "A1000897P", "A1000896P", "A1000895P", "A1000868P", "A1000867P", "A1000866P", "A1000866", "A1000863P", "A1000836P", "A1000830", "A1000810", "A1000769T", "A1000763P", "A1000761P", "A1000674", "A1000589", "A1000487T", "A1000476P", "A1000475P", "A1000422", "A1000388", "A1000356P", "98707S10", "98707S1", "9770439", "9760212", "9760112", "94003S3", "94002S2", "9400208", "9300318", "9300315", "9300313", "91902S4", "91902S2", "91902S1", "8790114", "87721S2", "87721S1", "8750339", "87214S3", "87213S3", "87213S1", "8550639", "8530612", "8530512", "8500118", "8500115", "8500113", "8460438", "8460414", "82404S1", "8230494", "8230489", "8230425", "8200213", "8110525", "80806S2", "80804S4", "80804S3", "80804S2", "80804S1", "8080425", "80305S2", "80305S1", "7930725", "78606S4", "78606S3", "78606S2", "78606S1", "77601S2", "77601S1", "7760196", "7760194", "7720425", "7710198", "7710196", "7710187", "77005S9", "77005S8", "77005S7", "77005S6", "77005S5", "77005S4", "77005S3", "77005S2", "77005S1", "7700513", "7680365", "7650596", "7591006", "7590906", "7550812", "7550712", "7550612", "7540718", "7540715", "7540713", "7520512", "7500836", "7500536", "75002S4", "75002S2", "7500236", "7471265", "74605S1", "7450294", "7450289", "7450225", "7360713", "73506S1", "70508S4", "6900445", "6800745", "6800645", "6800545", "6800445", "6610306", "6610206", "6570729", "6500582", "6500547", "6500518", "6500447", "6500418", "64902S2", "64902S1", "6360406", "6360374", "6360306", "6330794", "6330789", "6330725", "6330694", "6330689", "6330625", "62003S2", "62003S1", "62002S2", "62002S1", "6110518", "6110515", "6110513", "6110418", "6110415", "6110413", "6080718", "6080715", "6080713", "6080618", "6080615", "6080613", "6070318", "6070315", "6070313", "60509S9", "60509S8", "60509S7", "60509S6", "60509S5", "60509S4", "60509S3", "60509S2", "60509S12", "60509S11", "60509S10", "60509S1", "60508S9", "60508S8", "60508S7", "60508S6", "60508S5", "60508S4", "60508S3", "60508S2", "60508S12", "60508S11", "60508S10", "60508S1", "59704S2", "59704S1", "5970439", "5970425", "59703S2", "59703S1", "5970339", "5970325", "59702S2", "59702S1", "5970239", "5970225", "59603S2", "59603S1", "59302S3", "59302S2", "59302S1", "5930247", "5930218", "5930213", "59301S3", "59301S2", "59301S1", "5930147", "5930118", "5930113", "59006S4", "59006S3", "59006S2", "59006S1", "5900639", "5900625", "59005S4", "59005S3", "59005S2", "59005S1", "5900539", "5900525", "58703S4", "58703S3", "58703S2", "58703S1", "58605S2", "58605S1", "58505S9", "58505S8", "58505S7", "58505S6", "58505S5", "58505S4", "58505S3", "58505S2", "58505S10", "58505S1", "5850513", "58504S9", "58504S8", "58504S7", "58504S6", "58504S5", "58504S4", "58504S3", "58504S2", "58504S1", "5850413", "5840194", "5830094", "58103S9", "58103S8", "58103S7", "58103S6", "58103S5", "58103S4", "58103S3", "58103S2", "58103S10", "58103S1", "5810308", "5740408", "57201S2", "57201S1", "56103S6", "56103S5", "56103S4", "56103S3", "56103S2", "56103S1", "5540394", "5540389", "5540328", "55203S4", "55203S3", "55203S2", "55203S1", "55003S2", "55003S1", "54405S9", "54405S8", "54405S7", "54405S6", "54405S5", "54405S4", "54405S3", "54405S2", "54405S17", "54405S16", "54405S14", "54405S12", "54405S11", "54405S10", "54405S1", "5420496", "5420494", "5420488", "5420487", "5420482", "5420452", "5420396", "5420394", "5420388", "5420387", "5420382", "5420352", "5380498", "5380487", "5380474", "52304S3", "52304S2", "52304S1", "52204S9", "52204S8", "52204S7", "52204S6", "52204S5", "52204S4", "52204S3", "52204S2", "52204S10", "52204S1", "5190339", "5190338", "5190335", "5190323", "5190314", "51802S4", "51802S3", "51802S2", "51802S1", "51503S2", "51503S1", "51403S9", "51403S8", "51403S7", "51403S6", "51403S5", "51403S4", "51403S3", "51403S2", "51403S12", "51403S11", "51403S10", "51403S1", "5140382", "50505S2", "50505S1", "5050508", "50504S2", "50504S1", "5050408", "50302S9", "50302S8", "50302S7", "50302S6", "50302S5", "50302S4", "50302S3", "50302S14", "50302S13", "50302S11", "50302S10", "50301S9", "50301S8", "50301S7", "50301S6", "50301S5", "50301S4", "50301S3", "50301S2", "50301S13", "50301S12", "50301S11", "50301S10", "50301S1", "5020508", "48701S4", "48701S3", "48701S2", "48701S1", "47804S1", "4710312", "4710212", "4640461", "4610506", "4610406", "45221S2", "45221S1", "4522125", "45220S4", "45220S3", "45220S2", "45220S1", "4522025", "4450525", "4450425", "4240488", "4240486", "4240425", "41902S9", "41902S8", "41902S5", "41902S4", "41902S3", "41902S2", "41902S1", "41501S4", "41501S3", "41501S2", "41501S1", "41303S9", "41303S8", "41303S7", "41303S6", "41303S5", "41303S4", "41303S3", "41303S22", "41303S21", "41303S20", "41303S2", "41303S19", "41303S18", "41303S17", "41303S16", "41303S15", "41303S14", "41303S13", "41303S12", "41303S11", "41303S10", "41303S1", "40401S2", "40401S1", "39702S6", "39702S5", "39702S4", "39702S3", "39702S2", "39702S1", "39504S20", "39504S19", "39504S18", "39504S17", "39504S15", "39504S13", "39504S12", "39504S11", "39122S9", "39122S8", "39122S7", "39122S6", "39122S5", "39122S4", "39122S3", "39122S2", "39122S12", "39122S11", "39122S10", "39122S1", "3890139", "3850118", "3850115", "3850113", "3700418", "3700415", "3700413", "3700318", "3700315", "3700313", "36903S2", "36903S1", "36902S2", "36902S1", "36505S9", "36505S8", "36505S7", "36505S6", "36505S5", "36505S45", "36505S35", "36505S31", "36505S20", "36505S2", "36505S19", "36505S18", "36505S17", "36505S16", "36505S15", "36505S14", "36505S13", "36505S10", "36505S1", "36504S9", "36504S8", "36504S7", "36504S6", "36504S5", "36504S35", "36504S33", "36504S21", "36504S20", "36504S2", "36504S19", "36504S18", "36504S17", "36504S16", "36504S15", "36504S14", "36504S13", "36504S12", "36504S10", "36504S1", "3623260", "35504S4", "35504S3", "35504S2", "35504S1", "3550421", "3550408", "3500312", "3500212", "34303S2", "32222S2", "32222S1", "3222221", "32101S8", "32101S7", "32101S6", "32101S5", "3210111", "3190125", "31104S3", "31005S4", "31005S3", "31005S2", "31005S1", "2970394", "2970389", "2970329", "2970294", "2970289", "2970229", "29402S2", "29402S1", "29004S2", "29004S1", "29003S2", "29003S1", "28620S2", "28620S1", "27602S2", "27602S1", "27304S3", "27304S2", "27304S1", "26606S1", "26605S1", "26505S1", "26504S1", "25601S2", "25601S1", "25003S2", "25003S1", "2450518", "2450515", "2450513", "2400494", "2400489", "2400429", "23302S5", "2200318", "2200315", "2200313", "2170506", "2170406", "2170306", "2160412", "2150713", "2150613", "21105S8", "21105S7", "21105S6", "21105S5", "21105S4", "21105S3", "21105S2", "21105S1", "21104S9", "21104S2", "2080112", "19604S3", "19604S2", "19604S1", "1950439", "19202S4", "19202S3", "19202S2", "19202S1", "1900406", "1900306", "18603S2", "18603S1", "18403S2", "18403S1", "1840321", "17402S9", "17402S8", "17402S7", "17402S6", "17402S5", "17402S4", "17402S3", "17402S2", "17402S10", "17402S1", "1710325", "1710225", "1650325", "1650225", "16303S9", "16303S8", "16303S7", "16303S6", "16303S5", "16303S4", "16303S3", "16303S2", "16303S10", "16303S1", "15902S9", "15902S8", "15902S7", "15902S6", "15902S5", "15902S4", "15902S3", "15902S2", "15902S11", "15902S10", "15902S1", "1590213", "15901S9", "15901S8", "15901S7", "15901S6", "15901S5", "15901S4", "15901S3", "15901S2", "15901S11", "15901S10", "15901S1", "1590113", "1560214", "1550482", "1550474", "1550447", "15404S2", "15403S2", "15305S2", "15305S1", "1530521", "1480194", "1480189", "1480125", "14404S7", "14404S5", "14404S4", "14404S3", "14404S2", "14404S1", "13611S8", "13611S7", "13611S6", "13611S4", "13611S3", "13611S2", "13611S1", "13104S9", "13104S8", "13104S6", "13104S5", "13104S4", "13104S3", "12021S4", "12021S3", "12021S2", "12021S1", "1202136", "1202125", "12020S4", "12020S3", "12020S2", "12020S1", "1202036", "1202025", "1180818", "1180815", "1180813", "1180718", "1180715", "1180713", "1150371", "1150271", "1120313", "1120213", "11102S5", "11102S4", "11102S3", "11102S2", "11102S1", "1090112", "1090012", "B1420B20", "B1420B15", "B1420B18" };
                    //skusCats = skusCats.Where(c =>arrayNoPrice.Contains(c.Sku)).ToList();

                  //  skusCats = skusCats.Where(c => c.Sku.StartsWith("PKG")).ToList();
                    //skusCats = skusCats.Where(c => c.Sku.StartsWith("PKG014806")).ToList();
                    // skusCats = skusCats.FindAll(x=>x.ComplexSku=="T758-3");

                    var apiproducts = db.GetProductAllApi(includePKG: true);


                    //apiproducts = apiproducts.Where(c => c.).ToList();

                    int cntFillDirectItemFullDataByApisSku = 0;

                    int skusCount = skusCats.Count();
                    int i = 1;
                    //For(int j = 0; j < sum;)
                    int threadingCount = SSettings.ExportBigCommerceThreadCount;
                    Parallel.For(0, skusCount, new ParallelOptions() { MaxDegreeOfParallelism = threadingCount }, (j, state) =>
                    {

                        try
                        {
                            var skuCat = skusCats[j];

                            lock (stateItem)
                            {
                                if (stateItem.LastApiImportSku != null)
                                {
                                    if (skuCat.Sku != stateItem.LastApiImportSku)
                                    {
                                        i++;
                                        return; //continue;
                                    }
                                    else
                                    {
                                        stateItem.LastApiImportSku = null;
                                    }

                                }
                            }

                            foreach (var sIgnore in SSettings.IgnoreSKUs)
                            {
                                if (skuCat.Sku.StartsWith(sIgnore))
                                {
                                    return;
                                }
                            }

                            foreach (var sIgnore in SSettings.IgnoreCategories)
                            {
                                if (skuCat.Category.StartsWith(sIgnore))
                                {
                                    return;
                                }
                            }

                            Program.LogIt(Program.LogType.Info, "Try Load sku:" + skuCat.Sku, "apiByItem2Direct");
                            DateTime startUrl = DateTime.Now;

                            ProductDirectWithJson result = api.GetProductDetailsDirectWithJson(skuCat.Sku);

                            ProductAPI productAPI = null;
                            var prodAPIDTO = apiproducts.FirstOrDefault(s => s.Sku == skuCat.Sku);

                            if (prodAPIDTO != null)
                            {
                                productAPI = AshleyApi.AshleyApiClient.Deserialize<ProductAPI>(prodAPIDTO.Data);
                            }


                            Program.LogIt(Program.LogType.Info, "Loaded sku:" + skuCat.Sku + " seconds:" + (DateTime.Now - startUrl).TotalSeconds, "apiByItem2Direct");
                            startUrl = DateTime.Now;
                            if (result != null)
                            {

                                var availProd = new ProductAvailableDTO();
                                if (productAPI != null)
                                {
                                    ProductDirect productDirect = AshleyApi.AshleyApiClient.Deserialize<ProductDirect>(result.Json);

                                    productDirect.AllPrice = productAPI.AllPrice;

                                    string statusCode1 = (productAPI.status != null) ? productAPI.status.Substring(0, 1) : null;
                                    if (!string.IsNullOrEmpty(statusCode1))
                                    {
                                        productDirect.statusCode = statusCode1;
                                        result.Product.statusCode = statusCode1;
                                    }


                                    result.Json = api.Serialize(productDirect);
                                }


                                availProd.Sku = result.Product.sku;

                                if (result.Product.priceInfo != null)
                                {
                                    availProd.Price = result.Product.priceInfo.FirstOrDefault().itemPrice;
                                }

                                if (result.Product.productAvailabilityInfo != null)
                                {
                                    var avail = result.Product.productAvailabilityInfo.FirstOrDefault();

                                    availProd.Quantity = avail.firstDateQty;
                                    availProd.IsOutOfStock = avail.isOutOfStock;
                                    availProd.Unavailable = avail.unavailable;
                                    availProd.Warehouse = api.Warehouse;
                                }
                                bool bIgnore = false;
                                if (result.Product.defaultNavigableCategory != null)
                                {
                                    foreach (var sIgnore in SSettings.IgnoreCategories)
                                    {
                                        if (result.Product.defaultNavigableCategory.StartsWith(sIgnore))
                                        {
                                            Program.LogIt(Program.LogType.Info, "Ignore category:" + result.Product.defaultNavigableCategory, "apiByItem2Direct");
                                            bIgnore = true;
                                            break;
                                        }
                                    }
                                    if (bIgnore)
                                    {
                                        i++;

                                        return;
                                    }
                                }
                                string statusCode = (result.Product.statusCode != null) ? (result.Product.statusCode) : (result.Product.statusDescription?.Substring(0, 1));


                                db.ProductUpdateOrInsertDirectFull(availProd, result.Json,
                                    result.Product.defaultNavigableCategory,
                                 statusCode, result.Product.seriesID,
                                 skuCat.BrandName, skuCat.ComplexSku,
                                 result.Product.alternateDescription3).Wait();
                                cntFillDirectItemFullDataByApisSku++;
                                
                            }

                            Program.LogIt(Program.LogType.Info, "p:" + i + " of " + skusCount + "  sql secs:" + (DateTime.Now - startUrl).TotalSeconds, "apiByItem2Direct");
                            


                            i++;
                            //j++;
                        }
                        catch (Exception ex)
                        {
                            Program.LogIt(Program.LogType.Error, ex, "apiByItem2Direct");

                            return;
                        }
                    });//Parallel

                    notifyLog.AddNotify(notifyLog.FillDirectItemFullDataByApisSku, cntFillDirectItemFullDataByApisSku+ " time:"+Math.Round((DateTime.Now - start).TotalMinutes,2) + " minutes");

                    _ = db.StateLastApiImportSkuUpdate(null,SSettings.AshleyCustomer).Result;

                    Program.LogIt(Program.LogType.Info, "Finished: " +Math.Round((DateTime.Now - start).TotalMinutes,2) + " minutes", "apiByItem2Direct");

                }

                FillComplexSku();

                try
                {
                    Program.LogIt(Program.LogType.Info, "Try automap categories");

                    db.AutomapCategoriesToWondersignCategories();//.Wait();



                    Program.LogIt(Program.LogType.Info, "End automap categories");
                }
                catch (Exception ex)
                {
                    Program.LogIt(Program.LogType.Error, ex, "apiByItem2Direct");
                }


            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, ex, "apiByItem2Direct");
            }
        }

        public void FillComplexSku()
        {
            string log = "FillComplexSku"; 
            try
            {
                Program.LogIt(Program.LogType.Info, "Try rename complex skus and name", log);


                var products = db.GetProductFullAll();
                var api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
                SSettings.AshleyClientId, SSettings.AshleyUserPassword,
                SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey, SSettings.AshleyShipToAddress, SSettings.AshleyWarehouse);

                //var prodcol = products.FindAll(cc => cc.sku == "PKG015052");

                Parallel.ForEach(products, new ParallelOptions() { MaxDegreeOfParallelism = 1 }, insert =>
                {
                    try
                    {

                        var complex = db.GetComplexSkuAndNameByProductData(products, insert);


                        string dimensions = "";
                        if (complex.Products.Count > 0)
                        {
                            if ((insert.standardDepth + insert.standardWidth + insert.standardHeight) != 0.0)
                            {
                                dimensions = "<br/><b>" + insert.ProductName + "</b><br/>" + insert.standardWidth + "W x " + insert.standardDepth + "D x " + insert.standardHeight + "H " + insert.standardShippingWeight.ToString("0.0") + " lbs";
                            }
                            foreach (var comProd in complex.Products)
                            {
                                if ((comProd.standardDepth + comProd.standardWidth + comProd.standardHeight) != 0.0)
                                {
                                    dimensions += "<br/><b>" + comProd.ProductName + "</b><br/>";
                                    dimensions += comProd.standardWidth + "W x " + comProd.standardDepth + "D x " + comProd.standardHeight + "H " + comProd.standardShippingWeight.ToString("0.0") + " lbs";
                                }
                            }
                        }
                        else
                        {
                            if ((insert.standardDepth + insert.standardWidth + insert.standardHeight) != 0.0)
                            {
                                dimensions += "<br/><b>" + insert.ProductName + "</b><br/>";
                                dimensions = insert.standardWidth + "W x " + insert.standardDepth + "D x " + insert.standardHeight + "H " + insert.standardShippingWeight.ToString("0.0") + " lbs";
                            }
                        }


                       
                    
                          List<FurnitureCommon.Algo.Box> boxes = new List<FurnitureCommon.Algo.Box>();

                        Algo algo = new Algo();
                        algo.GetBoxesShipping(insert,products, boxes);
                        string boxesJson = api.Serialize(boxes).Replace("\r\n","").Replace(" ","");

                        if (boxesJson.Length<5)
                        {
                            Program.LogIt(Program.LogType.Error, insert.sku + " to " + complex.ComplexSKU + " boxes=0", log);
                            insert.standardCartonDepth =insert.standardDepth+1 ;
                            insert.standardCartonHeight = insert.standardHeight+1;
                            insert.standardCartonWidth =insert.standardWidth+1;
                          algo.GetBoxesShipping(insert,products, boxes);
                          
                            boxesJson = api.Serialize(boxes).Replace("\r\n","").Replace(" ","");
                        }

                        db.ProductDirectUpdateComplexSkuName(insert.sku, complex.ComplexSKU, complex.ProductName, dimensions, boxesJson );

                        Program.LogIt(Program.LogType.Info, insert.sku + " to " + complex.ComplexSKU, log);
                    }
                    catch (Exception exx)
                    {
                        Program.LogIt(Program.LogType.Error, exx.ToString(), log);
                    }
                });


                Program.LogIt(Program.LogType.Info, "End rename complex skus and name", log);
            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, ex.ToString(), log);
            }
        }

         public void FillComplexSkuByCustomer()
        {
            try
            {

                string log = "FillComplexSkuByCustomer";
                Program.LogIt(Program.LogType.Info, "Try rename complex skus and name", log);


                var products = db.GetProductFullAllCustomer(SSettings.AshleyCustomer);
                var api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
                SSettings.AshleyClientId, SSettings.AshleyUserPassword,
                SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey, SSettings.AshleyShipToAddress, SSettings.AshleyWarehouse);

                Parallel.ForEach(products, new ParallelOptions() { MaxDegreeOfParallelism = 1 }, insert =>
                {
                    try
                    {

                        var complex = db.GetComplexSkuAndNameByProductData(products, insert);


                        string dimensions = "";
                        if (complex.Products.Count > 0)
                        {
                            if ((insert.standardDepth + insert.standardWidth + insert.standardHeight) != 0.0)
                            {
                                dimensions = "<br/><b>" + insert.ProductName + "</b><br/>" + insert.standardWidth + "W x " + insert.standardDepth + "D x " + insert.standardHeight + "H " + insert.standardShippingWeight.ToString("0.0") + " lbs";
                            }
                            foreach (var comProd in complex.Products)
                            {
                                if ((comProd.standardDepth + comProd.standardWidth + comProd.standardHeight) != 0.0)
                                {
                                    dimensions += "<br/><b>" + comProd.ProductName + "</b><br/>";
                                    dimensions += comProd.standardWidth + "W x " + comProd.standardDepth + "D x " + comProd.standardHeight + "H " + comProd.standardShippingWeight.ToString("0.0") + " lbs";
                                }
                            }
                        }
                        else
                        {
                            if ((insert.standardDepth + insert.standardWidth + insert.standardHeight) != 0.0)
                            {
                                dimensions += "<br/><b>" + insert.ProductName + "</b><br/>";
                                dimensions = insert.standardWidth + "W x " + insert.standardDepth + "D x " + insert.standardHeight + "H " + insert.standardShippingWeight.ToString("0.0") + " lbs";
                            }
                        }

                       
                          List<FurnitureCommon.Algo.Box> boxes = new List<FurnitureCommon.Algo.Box>();

                        Algo algo = new Algo();
                        algo.GetBoxesShipping(insert,products, boxes);
                        string boxesJson = api.Serialize(boxes).Replace("\r\n","").Replace(" ","");

                        if (boxesJson.Length<5)
                        {
                            Program.LogIt(Program.LogType.Error, insert.sku + " to " + complex.ComplexSKU + " boxes=0", log);
                            insert.standardCartonDepth =insert.standardDepth+1 ;
                            insert.standardCartonHeight = insert.standardHeight+1;
                            insert.standardCartonWidth =insert.standardWidth+1;
                          algo.GetBoxesShipping(insert,products, boxes);
                          boxesJson = api.Serialize(boxes).Replace("\r\n","").Replace(" ","");
                        }


                        db.ProductDirectUpdateComplexSkuNameCustomer(insert.sku, complex.ComplexSKU, complex.ProductName, dimensions,boxesJson,SSettings.AshleyCustomer);

                        Program.LogIt(Program.LogType.Info, insert.sku + " to " + complex.ComplexSKU,log);
                    }
                    catch (Exception exx)
                    {
                        Program.LogIt(Program.LogType.Error, exx.ToString(), "apiByItem2Direct");
                    }
                });


                Program.LogIt(Program.LogType.Info, "End rename complex skus and name", "apiByItem2Direct");
            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, ex.ToString(), "apiByItem2Direct");
            }
        }


        public void FillComplexSkuPackageProductsCustomer()
        {
            var log = "FillComplexSkuProductsCustomer";
            try
            {
                Program.LogIt(Program.LogType.Info, "Try rename complex skus and name", log);

                var productsDTOs = db.GetProductAllCustomer(SSettings.AshleyCustomer,includePKG: true);

                List<ProductDirect> products = new List<ProductDirect>();
                
               
                foreach (var p in productsDTOs)
                {
                    if (p.FullData != null)
                    {
                        var prod = AshleyApi.AshleyApiClient.Deserialize<ProductDirect>(p.FullData);
                        prod.ProductName = p.ProductName;
                        prod.ProductNameCustom = p.ProductNameCustom;

                        products.Add(prod);
                    }
                }

                productsDTOs=Enumerable.Empty<ProductImportedDTO>();//clear memory

                var api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
                SSettings.AshleyClientId, SSettings.AshleyUserPassword,
                SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey, SSettings.AshleyShipToAddress, SSettings.AshleyWarehouse);

                // var arr = new string[] { "PKG018853","PKG016053" };

                var productsSelected = products;//.Where(c => arr.Contains(c.sku)).ToList();

                Parallel.ForEach(productsSelected, new ParallelOptions() { MaxDegreeOfParallelism = 1 }, insert =>
                {
                    try
                    {
                        var complex = db.GetComplexSkuAndNameByProductDataPackage(products, insert);

                        string dimensions = "";
                        if (complex.Products.Count > 0)
                        {
                            foreach (var comProd in complex.Products)
                            {
                                if ((comProd.standardDepth + comProd.standardWidth + comProd.standardHeight) != 0.0)
                                {
                                    // dimensions += "<br/><b>" + comProd.ProductName + "</b><br/>"
                                    dimensions = comProd.standardWidth + "W x " + comProd.standardDepth + "D x " + comProd.standardHeight + "H " + comProd.standardShippingWeight.ToString("0.0") + " lbs";
                                }
                            }
                        }
                        else
                        {
                            if ((insert.standardDepth + insert.standardWidth + insert.standardHeight) != 0.0)
                            {
                                //dimensions += "<br/><b>" + insert.ProductName + "</b><br/>"
                                dimensions = insert.standardWidth + "W x " + insert.standardDepth + "D x " + insert.standardHeight + "H " + insert.standardShippingWeight.ToString("0.0") + " lbs";
                            }
                        }
                           List<FurnitureCommon.Algo.Box> boxes = new List<FurnitureCommon.Algo.Box>();

                               Algo algo = new Algo();
                               algo.GetBoxes(insert,products, boxes);
                               string boxesJson = api.Serialize(boxes).Replace("\r\n","").Replace(" ","");

                        if (!string.IsNullOrEmpty(complex.Error))
                        {
                            db.ProductUpdateComplexSkuCustomer(insert.sku, null, SSettings.AshleyCustomer, null,boxesJson);
                            Program.LogIt(Program.LogType.Info, insert.sku + " to null ", log);
                        }

                        if (insert.sku != complex.ComplexSKU || insert.ComplexSku == null)
                        {

                            


                            db.ProductUpdateComplexSkuCustomer(insert.sku, complex.ComplexSKU, SSettings.AshleyCustomer, dimensions,boxesJson);
                            Program.LogIt(Program.LogType.Info, insert.sku + " to " + complex.ComplexSKU, log);
                        }
                        else
                        {

                            Program.LogIt(Program.LogType.Info, insert.sku + " Ignore ", log);
                        }

                    }
                    catch (Exception exx)
                    {
                        Program.LogIt(Program.LogType.Error, exx.ToString(), log);
                    }
                });

                products.Clear();

                Program.LogIt(Program.LogType.Info, "End rename complex skus and name", log);
            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, ex.ToString(), log);
            }
        }

        public void FillComplexSkuAPIProducts()
        {
            try
            {
                Program.LogIt(Program.LogType.Info, "Try rename complex skus and name", "FillComplexSkuAPIProducts");

                var productsDTOs = db.GetProductAllApi(includePKG: false);

                List<ProductAPI> products = new List<ProductAPI>();

                foreach (var p in productsDTOs)
                {
                    products.Add(AshleyApi.AshleyApiClient.Deserialize<ProductAPI>(p.Data));
                }

                var api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
                SSettings.AshleyClientId, SSettings.AshleyUserPassword,
                SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey, SSettings.AshleyShipToAddress, SSettings.AshleyWarehouse);

                Parallel.ForEach(products, new ParallelOptions() { MaxDegreeOfParallelism = 1 }, insert =>
                {
                    try
                    {

                        var complex = db.GetComplexSkuAndNameByProductData(products, insert, api);
                        //var complex = db.GetComplexSkuAndNameByPackageData(products, insert.sku, insert.friendlyDescription , insert.pa)

                        if (insert.sku != complex.ComplexSKU)
                        {
                            db.ProductAPIUpdateComplexSku(insert.sku, complex.ComplexSKU);
                            Program.LogIt(Program.LogType.Info, insert.sku + " to " + complex.ComplexSKU, "FillComplexSkuAPIProducts");
                        }
                        else
                        {
                            Program.LogIt(Program.LogType.Info, insert.sku + " Ignore ", "FillComplexSkuAPIProducts");
                        }

                    }
                    catch (Exception exx)
                    {
                        Program.LogIt(Program.LogType.Error, exx.ToString(), "FillComplexSkuAPIProducts");
                    }
                });


                Program.LogIt(Program.LogType.Info, "End rename complex skus and name", "FillComplexSkuAPIProducts");
            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, ex.ToString(), "FillComplexSkuAPIProducts");
            }
        }

        //public void FillComplexSkuAPIPackageProducts()
        //{ var log = "FillComplexSkuAPIPackageProducts";
        //    try
        //    {

        //        Program.LogIt(Program.LogType.Info, "Try rename complex skus and name", log);

        //        var productsDTOs = db.GetProductAllApi();

        //        List<ProductAPI> products = new List<ProductAPI>();
        //        foreach (var p in productsDTOs)
        //        {
        //            products.Add(AshleyApi.AshleyApiClient.Deserialize<ProductAPI>(p.Data));
        //        }
        //         var packages = new List<PackageApi>();
        //        var packsDTO = db.GetPackageAllApi();
        //        foreach (var p in packsDTO)
        //        {
        //           var package=  AshleyApi.AshleyApiClient.Deserialize<PackageApi>(p.Data);
        //           packages.Add(package);
        //        }

        //        var api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
        //        SSettings.AshleyClientId, SSettings.AshleyUserPassword,
        //        SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey, SSettings.AshleyShipToAddress, SSettings.AshleyWarehouse);

        //        Parallel.ForEach(packages, new ParallelOptions() { MaxDegreeOfParallelism = 1 }, insert =>
        //        {
        //            try
        //            {

        //                var complex = db.GetComplexSkuAndNameByPackageData(products, insert.sku,insert.alternateDescription3,insert.packageItemQuantityList);

        //                db.ProductAPIUpdateComplexSku(insert.sku, complex.ComplexSKU);

        //                Program.LogIt(Program.LogType.Info, insert.sku + " to " + complex.ComplexSKU, log);
        //            }
        //            catch (Exception exx)
        //            {
        //                Program.LogIt(Program.LogType.Error, exx.ToString(), log);
        //            }
        //        });


        //        Program.LogIt(Program.LogType.Info, "End rename complex skus and name", log);
        //    }
        //    catch (Exception ex)
        //    {
        //        Program.LogIt(Program.LogType.Error, ex.ToString(), log);
        //    }
        //}

        public async Task AuditDBviaAPI()
        {
            try
            {
                DateTime start = DateTime.Now;
                using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
                    SSettings.AshleyClientId, SSettings.AshleyUserPassword,
                    SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey, SSettings.AshleyShipToAddress, SSettings.AshleyWarehouse))
                {

                    //var packagesApi = db.GetPackageAllApi("'Current','New'");
                    var packagesApi = db.GetPackageAllApi("'Discontinued'");

                    int length = packagesApi.Count();
                    int cnt = 0;

                    //packagesApi = packagesApi.Where(cc => cc.Sku == "PKG014251").ToArray();

                    foreach (var prodPKG in packagesApi)
                    {
                        try
                        {
                            cnt++;

                            var prodFull = AshleyApi.AshleyApiClient.Deserialize<FurnitureCommon.PackageApiFull>(prodPKG.Data);
                            var itemsSku = prodFull.GetAllSku(prodFull.packageItemQuantityList, new List<string>());

                            var price = api.GetPriceBySkuApiJson(String.Join(",", itemsSku)).Result;

                            // var price = api.GetPackagePriceBySkuJson(prodPKG.Sku).Result;

                            string noExistPKGsku = "";
                            foreach (var sku in itemsSku)
                            {
                                if (price.entities.FirstOrDefault(c => c.sku == sku) == null)
                                {
                                    noExistPKGsku += "," + sku;
                                }
                            }

                            if (noExistPKGsku != string.Empty)
                            {
                                Program.LogIt(Program.LogType.Info, prodPKG.Sku + " i:" + noExistPKGsku + " " + cnt + " of " + length, "AuditPKG-No-ExistInAPI");
                                db.ProductSetStatus(prodPKG.Sku, "Discontinued");
                            }
                            else
                            {
                                Program.LogIt(Program.LogType.Info, prodPKG.Sku + " " + cnt + " of " + length, "AuditPKGExistInAPI");
                                if (prodPKG.Status == "Discontinued")
                                {

                                    var sProduct = await api.GetPackageBySkuJson(prodPKG.Sku);

                                    PackageApiFull packageApiFull = AshleyApi.AshleyApiClient.Deserialize<PackageApiFull>(sProduct);

                                    if (packageApiFull != null)
                                    {
                                        if (packageApiFull.status != "Discontinued")
                                        {
                                            db.ProductSetStatus(prodPKG.Sku, packageApiFull.status);
                                        }
                                    }
                                }
                            }






                        }
                        catch (Exception ex)
                        {
                            Program.LogIt(Program.LogType.Error, prodPKG.Sku + " " + cnt + " of " + length, "AuditPKG-No-ExistInAPI");

                            Program.LogIt(Program.LogType.Error, prodPKG.Sku + "\r\n" + ex, "AuditDBviaAPI-pkg-Error");
                        }

                    }




                    var prodsapi = db.GetProductAllApiReal();
                    length = prodsapi.Count();
                    cnt = 0;
                    foreach (var prod in prodsapi)
                    //Parallel.ForEach(prodsapi, new ParallelOptions() { MaxDegreeOfParallelism = SSettings.ExportBigCommerceThreadCount },  prod =>
                    {
                        cnt++;
                        try
                        {

                            var Prod = AshleyApi.AshleyApiClient.Deserialize<ProductAPI>(prod.Data);

                            ReturnExtPriceProductAPI price = null;

                            string sku = "";
                            if (Prod.kitIncludes.Length > 0)
                            {
                                sku = String.Join(",", Prod.kitIncludes.Select(c => c.sku).ToArray());
                            }
                            else
                            {
                                sku = prod.Sku;
                            }

                            price = api.GetPriceBySkuApiJson(sku).Result;

                            System.Threading.Thread.Sleep(300);
                            string noExist = "";
                            if (Prod.kitIncludes.Length == 0)
                            {
                                if (price.entities.FirstOrDefault(c => c.sku == Prod.sku) == null)
                                {
                                    noExist = prod.Sku;
                                }
                            }
                            else
                            {
                                foreach (var kit in Prod.kitIncludes)
                                {
                                    if (price.entities.FirstOrDefault(c => c.sku == kit.sku) == null)
                                    {
                                        noExist += "," + kit.sku;
                                    }
                                }
                            }

                            if (noExist != string.Empty)
                            {
                                Program.LogIt(Program.LogType.Info, prod.Sku + " i:" + noExist + " " + cnt + " of " + length, "AuditProduct-No-ExistInAPI");
                                db.ProductSetStatus(prod.Sku, "Discontinued");
                            }
                            else
                            {
                                Program.LogIt(Program.LogType.Info, prod.Sku + " " + cnt + " of " + length, "AuditProductExistInAPI");

                            }


                        }
                        catch (Exception ex)
                        {
                            Program.LogIt(Program.LogType.Info, prod.Sku + " " + cnt + " of " + length, "AuditPKG-No-ExistInAPI");

                            Program.LogIt(Program.LogType.Error, prod.Sku + "\r\n" + ex, "AuditDBviaAPI-prod-Error");
                        }
                    }//);



                    Program.LogIt(Program.LogType.Info, "Finished: " + Math.Round((DateTime.Now - start).TotalMinutes,2) + " minutes", "AuditDBviaAPI");


                }
            }
            catch (Exception exx)
            {
                Program.LogIt(Program.LogType.Error, exx, "AuditDBviaAPI-Error");

            }

        }
        //public async Task FillAshleyPackageApiByPageV2(bool saveonlypageinfo)
        //{
        //    try
        //    {
        //        using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
        //            SSettings.AshleyClientId, SSettings.AshleyUserPassword,
        //            SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey, SSettings.AshleyShipToAddress))
        //        {
        //            DateTime? lastImport = db.GetLastPkgProductImportedDesc();

        //            List<ProductAPI> skusCatalog = new List<ProductAPI>();

        //            var prodsapi = db.GetProductAllApiReal();
        //            foreach (var p in prodsapi)
        //            {
        //                skusCatalog.Add(AshleyApi.AshleyApiClient.Deserialize<ProductAPI>(p.Data));
        //            }
        //            prodsapi = null;

        //            FurnitureCommon.PackageList result = null;

        //            int i = 1, sum = (i - 1) * SSettings.AshleyGetItems;
        //            DateTime start = DateTime.Now;



        //             db.ProductAPISetLastUpdatedFull(null,isPackage:true);

        //            do
        //            {
        //                try
        //                {
        //                    Program.LogIt(Program.LogType.Info, "Try Load Pkg page:" + i+" lastImport:"+lastImport, "apiPackByPage");
        //                    DateTime startUrl = DateTime.Now;
        //                    result = await api.GetPackagesAsync(i, SSettings.AshleyGetItems, null);


        //                    Program.LogIt(Program.LogType.Info, "Loaded page:" + i + " seconds:" + (DateTime.Now - startUrl).TotalSeconds, "apiPackByPage");


        //                    if (result != null && result.entities != null)
        //                    {

        //                        startUrl = DateTime.Now;

        //                        //foreach (var insert in result.entities)
        //                        //{

        //                        Parallel.ForEach(result.entities, new ParallelOptions() { MaxDegreeOfParallelism = SSettings.ExportBigCommerceThreadCount }, insert =>
        //                        {

        //                            try
        //                            {
        //                                if (insert.navigableCategories != null)
        //                                {
        //                                    foreach (var c in insert.navigableCategories)
        //                                    {
        //                                        if (SSettings.IgnoreCategories.Contains(c.Trim()))
        //                                        {
        //                                            return;
        //                                        }
        //                                    }
        //                                }
        //                                foreach (var sIgnore in SSettings.IgnoreSKUs)
        //                                {
        //                                    if (insert.id.StartsWith(sIgnore))
        //                                    {
        //                                        return;
        //                                    }
        //                                }

        //                                if (!insert.status.StartsWith("D"))
        //                                {

        //                                    ExtPriceProductAPI jsonPrice = api.GetPackagePriceBySkuJson(insert.id).Result;

        //                                    Program.LogIt(Program.LogType.Info, "s:" + insert.id + " " + insert.status, "apiPackByPage");

        //                                    var packFullInfo = "";
        //                                    ProductDirect ProductToSave = null;
        //                                    if (!saveonlypageinfo)
        //                                    {
        //                                        packFullInfo = api.GetPackageBySkuJson(insert.id).Result;

        //                                        ProductToSave= AshleyApi.AshleyApiClient.Deserialize<ProductDirect>(packFullInfo);
        //                                        ProductToSave.AllPrice = jsonPrice;

        //                                        packFullInfo = api.Serialize(ProductToSave);


        //                                    }

        //                                    //var exist = AshleyApi.AshleyApiClient.Deserialize<FurnitureCommon.Pricepkg>(jsonPrice);
        //                                    insert.AllPrice = jsonPrice;
        //                                    string shortData = api.Serialize(insert);


        //                                    string brandName = null;
        //                                    var includedSku = insert.packageItemQuantityList?.FirstOrDefault();
        //                                    if (includedSku != null)
        //                                    {
        //                                        var skuOb = skusCatalog.FirstOrDefault(s => s.sku == includedSku.sku);
        //                                        if (skuOb != null)
        //                                        {
        //                                            brandName = skuOb.brandName;
        //                                        }
        //                                    } 

        //                                    db.PackageUpdateOrInsertApi(insert, shortData, packFullInfo, brandName, ""/*skuAndName.ComplexSKU*/, insert.packageName).Wait();


        //                                }
        //                                else
        //                                {
        //                                    Program.LogIt(Program.LogType.Info, "s:" + insert.id + " " + insert.status, "apiPackByPage");
        //                                    db.PackageUpdateOrInsertApi(insert, api.Serialize(insert), "", null, null, insert.packageName).Wait();
        //                                }

        //                            }
        //                            catch (Exception ex)
        //                            {
        //                                Program.LogIt(Program.LogType.Error, "id:" + insert.id + "\r\n" + ex.ToString(), "apiPackByPage");
        //                            }

        //                        });//ParallelForeach
        //                           //}//foreach

        //                        sum += result.entities.Length;

        //                    }

        //                    Program.LogIt(Program.LogType.Info, "p:" + i + " " + sum + " of " + result.metadata.totalRecords + " seconds:" + (DateTime.Now - startUrl).TotalSeconds, "apiPackByPage");

        //                    if (result.entities == null) break;
        //                    if (result.entities.Count() == 0) break;

        //                    i++;
        //                }
        //                catch (Exception ex)
        //                {
        //                    Program.LogIt(Program.LogType.Error, ex, "apiPackByPage");
        //                }

        //                if (result.entities.Count() < SSettings.AshleyGetItems) break;

        //            } while (result.entities.Count() <= SSettings.AshleyGetItems);


        //             db.ProductAPISetStatusDiscontinued(null,isPackage:true);



        //            Program.LogIt(Program.LogType.Info, "Finished: " + Math.Round((DateTime.Now - start).TotalMinutes,2) + " minutes", "apiPackByPage");


        //        }
        //    }catch(Exception exx)
        //    {
        //         Program.LogIt(Program.LogType.Error, exx, "apiPackByPage");

        //    }
        //}

        public async Task FillAshleyPackageApiByPage(bool saveonlypageinfo,bool updateAll=false)
        {
            try
            {
                using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
                    SSettings.AshleyClientId, SSettings.AshleyUserPassword,
                    SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey, SSettings.AshleyShipToAddress, SSettings.AshleyWarehouse))
                {

                    DateTime? lastImport = null;
                    if (!updateAll)
                    {
                     lastImport=db.GetLastPkgProductImportedDesc();
                    }

                    if (lastImport != null)
                    {
                        lastImport = lastImport.Value.AddDays(-7);
                    }

                    notifyLog.AddNotify(notifyLog.LastImportedDatePKG, lastImport.ToString());
                    List<ProductAPI> skusCatalog = new List<ProductAPI>();

                    var prodsapi = db.GetProductAllApiReal();
                    foreach (var p in prodsapi)
                    {
                        skusCatalog.Add(AshleyApi.AshleyApiClient.Deserialize<ProductAPI>(p.Data));
                    }
                    prodsapi = null;

                    List<PackageApiPaged> packageAPIfromDB = new List<PackageApiPaged>();

                    var productApisDTOs = db.GetPackageAllApi();
                    Program.LogIt(Program.LogType.Info, "Loaded  db.GetPackageAllApi() Count=" + productApisDTOs.Count(), "apiPackByPage");
                    
                    notifyLog.AddNotify(notifyLog.AllAPIDBPKG, productApisDTOs.Count());

                    foreach (var p in productApisDTOs)
                    {
                        try
                        {
                            var prod = AshleyApi.AshleyApiClient.Deserialize<PackageApiPaged>(p.Data);

                            packageAPIfromDB.Add(prod);
                        }
                        catch (Exception ex)
                        {
                            Program.LogIt(Program.LogType.Error, "Deserialize error sku=" + p.Sku + "\r\n" + ex.ToString(), "apiPackByPage");
                        }
                    }


                    FurnitureCommon.PackageList result = null;
                    int i = 1, sum = (i - 1) * SSettings.AshleyGetItems;
                    DateTime start = DateTime.Now;

                    int cntTotalPKGApiRealByPage = 0;
                    int errorWebCount = 0;
                    do
                    {
                    NetworkError:
                        try
                        {


                            Program.LogIt(Program.LogType.Info, "Try Load Pkg page:" + i + " lastImport:" + lastImport, "apiPackByPage");
                            DateTime startUrl = DateTime.Now;
                            result = await api.GetPackagesAsync(i, SSettings.AshleyGetItems, lastImport);
                            errorWebCount = 0;

                            Program.LogIt(Program.LogType.Info, "Loaded page:" + i + " seconds:" + (DateTime.Now - startUrl).TotalSeconds, "apiPackByPage");


                            if (result != null && result.entities != null)
                            {
                                if (notifyLog.IfNotExist(notifyLog.TotalPKGApiByPage))
                                {
                                    notifyLog.AddNotify(notifyLog.TotalPKGApiByPage, result.metadata.totalRecords);
                                }

                                startUrl = DateTime.Now;

                                //foreach (var insert in result.entities)
                                //{
                                int threadcount = SSettings.ExportBigCommerceThreadCount;
                                Parallel.ForEach(result.entities, new ParallelOptions() { MaxDegreeOfParallelism = threadcount }, insert =>
                                {

                                    try
                                    {
                                        if (insert.navigableCategories != null)
                                        {
                                            foreach (var c in insert.navigableCategories)
                                            {
                                                if (SSettings.IgnoreCategories.Contains(c.Trim()))
                                                {
                                                    return;
                                                }
                                            }
                                        }
                                        foreach (var sIgnore in SSettings.IgnoreSKUs)
                                        {
                                            if (insert.id.StartsWith(sIgnore))
                                            {
                                                return;
                                            }
                                        }

                                        var existDBProduct = packageAPIfromDB.FirstOrDefault(p => p.id == insert.id);


                                        if (!insert.status.StartsWith("D"))
                                        {

                                            ExtPriceProductAPI jsonPrice = api.GetPackagePriceBySkuJson(insert.id).Result;


                                            Program.LogIt(Program.LogType.Info, "s:" + insert.id + " " + insert.status, "apiPackByPage");

                                            var packFullInfo = "";
                                            ProductDirect ProductToSave = null;
                                            if (!saveonlypageinfo)
                                            {
                                                packFullInfo = api.GetPackageBySkuJson(insert.id).Result;

                                                ProductToSave = AshleyApi.AshleyApiClient.Deserialize<ProductDirect>(packFullInfo);
                                                ProductToSave.AllPrice = jsonPrice;
                                                //int indexT = packFullInfo.LastIndexOf('}');
                                                //packFullInfo = packFullInfo.Insert(indexT, ",\"PricePKG\":" + jsonPrice);

                                                packFullInfo = api.Serialize(ProductToSave);


                                            }



                                            //var exist = AshleyApi.AshleyApiClient.Deserialize<FurnitureCommon.Pricepkg>(jsonPrice);
                                            insert.AllPrice = jsonPrice;
                                            string shortData = api.Serialize(insert);




                                            string brandName = null;
                                            var includedSku = insert.packageItemQuantityList?.FirstOrDefault();
                                            if (includedSku != null)
                                            {
                                                var skuOb = skusCatalog.FirstOrDefault(s => s.sku == includedSku.sku);
                                                if (skuOb != null)
                                                {
                                                    brandName = skuOb.brandName;
                                                }
                                            }

                                            if (!ComparePackageApiPaged(insert, existDBProduct))
                                            {
                                                if( insert.navigableCategories != null )
                                                {
                                                    db.PackageUpdateOrInsertApi(insert, shortData, packFullInfo, brandName, ""/*skuAndName.ComplexSKU*/, insert.packageName).Wait();
                                                    cntTotalPKGApiRealByPage++;
                                                }else
                                                {
                                                    Program.LogIt(Program.LogType.Warning, "No Categories package id:" + insert.id , "apiPackByPage");

                                                }

                                        }
                                        }
                                        else
                                        {
                                            Program.LogIt(Program.LogType.Info, "s:" + insert.id + " " + insert.status, "apiPackByPage");
                                            if (existDBProduct != null)
                                            {
                                                if (!ComparePackageApiPaged(insert, existDBProduct))
                                                {
                                                    db.PackageUpdateOrInsertApi(insert, api.Serialize(insert), "", null, null, insert.packageName).Wait();
                                                    cntTotalPKGApiRealByPage++;
                                                }
                                            }
                                        }


                                    }
                                    catch (Exception ex)
                                    {
                                        Program.LogIt(Program.LogType.Error, "id:" + insert.id + "\r\n" + ex.ToString(), "apiPackByPage");
                                    }

                                });//ParallelForeach
                                   //}//foreach

                                sum += result.entities.Length;

                            }

                            Program.LogIt(Program.LogType.Info, "p:" + i + " " + sum + " of " + result.metadata.totalRecords + " seconds:" + (DateTime.Now - startUrl).TotalSeconds, "apiPackByPage");

                            if (result.entities == null) break;
                            if (result.entities.Count() == 0) break;

                            i++;
                        }
                        catch (Exception ex)
                        {
                            errorWebCount++;

                            Program.LogIt(Program.LogType.Error, "Counter:" + errorWebCount + " " + ex, "apiPackByPage");

                            System.Threading.Thread.Sleep(3000);

                            if (errorWebCount < 3) goto NetworkError;
                        }

                        if (result.entities.Count() < SSettings.AshleyGetItems) break;

                    } while (result.entities.Count() <= SSettings.AshleyGetItems);

                    notifyLog.AddNotify(notifyLog.TotalPKGApiRealByPage, cntTotalPKGApiRealByPage+" time:"+Math.Round((DateTime.Now - start).TotalMinutes,2));

                    Program.LogIt(Program.LogType.Info, "Finished: " + Math.Round((DateTime.Now - start).TotalMinutes,2) + " minutes", "apiPackByPage");

                }
            }
            catch (Exception exx)
            {
                 Program.LogIt(Program.LogType.Error, exx, "apiPackByPage");
            }
        }

        /// <summary>
        /// api
        /// </summary>
        /// <returns></returns>
        public async Task FillAshleyProductsByPageV2()
        {
            DateTime? lastImported = null;

            using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
                    SSettings.AshleyClientId, SSettings.AshleyUserPassword,
                    SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey, SSettings.AshleyShipToAddress, SSettings.AshleyWarehouse))
            {

                FurnitureCommon.EntityList result = null;
                var StateDTO = db.GetState(SSettings.AshleyCustomer);
                int i = StateDTO.PageLoadProductAPI, sum = (i - 1) * SSettings.AshleyGetItems;
                DateTime start = DateTime.Now;

                var dbProducts = db.GetProductAllLastUpdated();

                db.ProductAPISetLastUpdatedFull(null);


                lastImported = db.GetLastProductImportedDesc();

                string lastResultJson = "";

                do
                {

                    try
                    {
                        Program.LogIt(Program.LogType.Info, "Try Load page:" + i, "apiByPage");
                        DateTime startUrl = DateTime.Now;



                        lastResultJson = await api.GetProductAllApiJson(i, SSettings.AshleyGetItems, null);
                        result = JsonConvert.DeserializeObject<EntityList>(lastResultJson);


                        if (result.entities == null) break;


                        Program.LogIt(Program.LogType.Info, "Loaded page:" + i + " seconds:" + (DateTime.Now - startUrl).TotalSeconds, "apiByPage");


                        if (result != null && result.entities != null)
                        {

                            startUrl = DateTime.Now;

                            //foreach (var insert in result.entities)
                            //{
                            var resSkus = result.entities.Select(s => s.sku).ToArray();
                            var freightCosts = await GetPrices(String.Join(",", resSkus));

                            Parallel.ForEach(result.entities, new ParallelOptions() { MaxDegreeOfParallelism = 5 }, insert =>
                            {

                                if (insert.navigableCategories != null)
                                {
                                    foreach (var c in insert.navigableCategories)
                                    {
                                        // .StartsWith("Component SKUs")|| c.Trim().StartsWith("Uncategorized")
                                        if (SSettings.IgnoreCategories.Contains(c.Trim()))
                                        {
                                            return;
                                        }
                                    }
                                }
                                foreach (var sIgnore in SSettings.IgnoreSKUs)
                                {
                                    if (insert.sku.StartsWith(sIgnore))
                                    {
                                        return;
                                    }
                                }

                                var extprice = freightCosts.entities.FirstOrDefault(x => x.sku == insert.sku);
                                insert.AllPrice = extprice;

                                db.ProductUpdateOrInsertApi(insert, api.Serialize(insert), insert.sku, insert.itemName, i, SSettings.AshleyCustomer).Wait();


                            });//ParallelForeach
                               //}//foreach

                            sum += result.entities.Length;

                        }

                        Program.LogIt(Program.LogType.Info, "p:" + i + " " + sum + " of " + result.metadata.totalRecords + " seconds:" + (DateTime.Now - startUrl).TotalSeconds, "apiByPage");

                        if (result.entities == null) break;
                        if (result.entities.Count() == 0) break;

                        i++;
                    }
                    catch (Exception ex)
                    {
                        Program.LogIt(Program.LogType.Error, lastResultJson + "\r\n" + ex.ToString(), "apiByPage");
                        if (result == null) break;
                        else
                        {
                            continue;
                        }
                    }

                    if (result == null)
                    {
                        Program.LogIt(Program.LogType.Error, "No data result==null " + lastResultJson, "apiByPage");
                        break;
                    }

                    //if (result.entities.Count() < SSettings.AshleyGetItems) break;

                } while (result.entities.Count() <= SSettings.AshleyGetItems);


                db.ProductAPISetStatusDiscontinued(null);

                _ = await db.StateLoadPageAPIUpdate(1, SSettings.AshleyCustomer);

                Program.LogIt(Program.LogType.Info, "Finished: " + Math.Round((DateTime.Now - start).TotalMinutes,2) + " minutes", "apiByPage");
            }

        }



        /// <summary>
        /// 
        /// </summary>
        /// <param name="prod"></param>
        /// <param name="prodDB"></param>
        /// <returns>return false if products are different </returns>
        public bool CompareProductAPI(ProductAPI prod, ProductAPI prodDB)
        {
            IEnumerable<ObjectsComparer.Difference> differences;
            bool isEqual = false;

            isEqual = comparerProductAPI.Compare(prod, prodDB, out differences);

            if (differences.Count() > 0)
            {
                 isEqual = true;
                string result = "";
                foreach (var d in differences)
                {
                    if (SSettings.AshleyIgnoreChangedFields.FirstOrDefault(w => w == d.MemberPath) != null)
                    {
                        continue;
                    }

                    if (d.MemberPath == "lastModifiedDateTime" || d.MemberPath.StartsWith("lastModifiedFields")) continue;
                     isEqual = false;
                    result = "\"" + d.MemberPath + "\",\"" + d.Value1 + "\",\"" + d.Value2 + "\"\r\n";
                    Program.LogItRaw(Program.LogType.Info, "\"" + prod.sku + "\"," + result, "CompareProductAPI.csv");
                }


            }

            return isEqual;
        }
        public bool CompareProductDirect(FurnitureCommon.ProductDirect prod, FurnitureCommon.ProductDirect prodDB,List<string> ignoreChangedFields=null)
        {
            IEnumerable<ObjectsComparer.Difference> differences;
            bool isEqual = false;

            isEqual = comparerProductDirect.Compare(prod, prodDB, out differences);

            if (differences.Count() > 0)
            {
                isEqual = true;
                string result = "";
                foreach (var d in differences)
                {
                    if (SSettings.AshleyIgnoreChangedFields.FirstOrDefault(w => w == d.MemberPath) != null)
                    {
                        continue;
                    }
                    if(ignoreChangedFields!=null)
                    {
                        if(ignoreChangedFields.FirstOrDefault(w => w == d.MemberPath) != null)
                        {
                           continue;
                        }
                    }
                    if (d.MemberPath == "lastModifiedDateTime" || d.MemberPath.StartsWith("lastModifiedFields")) continue;

                    isEqual = false;

                    result = "\"" + d.MemberPath + "\",\"" + d.Value1 + "\",\"" + d.Value2 + "\"\r\n";
                    Program.LogItRaw(Program.LogType.Info, "\"" + prod.sku + "\"," + result, "CompareProductDirectOnCoasterSaving.csv");
                }


            }

            return isEqual;
        }
        public bool CompareProductdetail(FurnitureCommon.Productdetail prod, FurnitureCommon.Productdetail prodDB)
        {
            IEnumerable<ObjectsComparer.Difference> differences;
            bool isEqual = false;

            isEqual = comparerProductDirectDetail.Compare(prod, prodDB, out differences);

            if (differences.Count() > 0)
            {
                 isEqual = true;
                string result = "";
                foreach (var d in differences)
                {
                    if (SSettings.AshleyIgnoreChangedFields.FirstOrDefault(w => w == d.MemberPath) != null)
                    {
                        continue;
                    }

                    if (d.MemberPath == "lastModifiedDateTime" || d.MemberPath.StartsWith("lastModifiedFields")) continue;
                   
                    isEqual = false;
                    result = "\"" + d.MemberPath + "\",\"" + d.Value1 + "\",\"" + d.Value2 + "\"\r\n";
                    Program.LogItRaw(Program.LogType.Info, "\"" + prod.sku + "\"," + result, "CompareProductAPI.csv");
                }


            }

            return isEqual;
        }

        public bool CompareCoasterProductAPI(CoasterProductAPI prod, CoasterProductAPI prodDB)
        {
            IEnumerable<ObjectsComparer.Difference> differences;
            bool isEqual = false;
             
            isEqual = comparerCoasterProductAPI.Compare(prod, prodDB, out differences);

            if (differences.Count() > 0)
            {
                  isEqual = true;
                string result = "";
                foreach (var d in differences)
                {
                    if (SSettings.CoasterIgnoreChangedFields.FirstOrDefault(w => w == d.MemberPath) != null)
                    {
                        continue;
                    }

                 isEqual = false;
                    result = "\"" + d.MemberPath + "\",\"" + d.Value1 + "\",\"" + d.Value2 + "\"\r\n";
                    Program.LogItRaw(Program.LogType.Info, "\"" + prod.ProductNumber + "\"," + result, "CompareCoasterProductAPI.csv");
                }
            }
            return isEqual;
        }

        public bool ComparePackageApiPaged(PackageApiPaged prod, PackageApiPaged prodDB)
        {
            IEnumerable<ObjectsComparer.Difference> differences;
            bool isEqual = false;

            isEqual = comparerPackageApiPaged.Compare(prod, prodDB, out differences);

            if (differences.Count() > 0)
            {
                  isEqual = true;
                string result = "";
                foreach (var d in differences)
                {
                    if (SSettings.AshleyIgnoreChangedFields.FirstOrDefault(w => w == d.MemberPath) != null)
                    {
                        continue;
                    }

                    if (d.MemberPath == "lastModifiedDateTime" || d.MemberPath.StartsWith("lastModifiedFields")) continue;
                    isEqual = false;
                    result = "\"" + d.MemberPath + "\",\"" + d.Value1 + "\",\"" + d.Value2 + "\"\r\n";
                    Program.LogItRaw(Program.LogType.Info, "\"" + prod.id + "\"," + result, "ComparePackageApiPaged.csv");
                }
            }

            return isEqual;
        }

        /// <summary>
        /// api
        /// </summary>
        /// <returns></returns>
        public async Task FillAshleyProductsByPage(bool AllUpdate=false)
        {
            DateTime? lastImported = null;

            using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
                    SSettings.AshleyClientId, SSettings.AshleyUserPassword,
                    SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey, SSettings.AshleyShipToAddress, SSettings.AshleyWarehouse))
            {

                  _ = await db.StateLoadPageAPIUpdate(1,SSettings.AshleyCustomer);
                 _ = await db.StateLastApiImportSkuUpdate(null,SSettings.AshleyCustomer);

                FurnitureCommon.EntityList result = null;
                var StateDTO = db.GetState(SSettings.AshleyCustomer);
                int i = StateDTO.PageLoadProductAPI, sum = (i - 1) * SSettings.AshleyGetItems;
                DateTime start = DateTime.Now;

              


                List<FurnitureCommon.ProductDirect> dbProducts = db.GetProductAllLastUpdated();

                Program.LogIt(Program.LogType.Info, "Loaded  db.dbProducts() Count=" + dbProducts.Count(), "apiByPage");

                    List<ProductAPI> productAPIfromDB = new List<ProductAPI>();
                    
                    var productApisDTOs = db.GetProductAllApi();
                    
                    Program.LogIt(Program.LogType.Info, "Loaded  db.GetProductAllApi() Count="+productApisDTOs.Count(), "apiByPage");
 
                notifyLog.AddNotify(notifyLog.AllAPIDBProducts, productApisDTOs.Count());
                notifyLog.AddNotify(notifyLog.AllDBProducts, productApisDTOs.Count());
                int cntProducts = 0;
                foreach (var p in productApisDTOs)
                {
                    try
                    {
                        var prod = AshleyApi.AshleyApiClient.Deserialize<ProductAPI>(p.Data);

                        productAPIfromDB.Add(prod);
                    }
                    catch (Exception ex)
                    {
                        Program.LogIt(Program.LogType.Error, "Deserialize error sku=" + p.Sku + "\r\n" + ex.ToString(), "apiByPage");
                    }
                }

                lastImported = db.GetLastProductImportedDesc();


                if (lastImported == DateTime.MinValue) { lastImported = DateTime.Now.AddYears(-3); }
                else
                {
                    lastImported.Value.AddDays(-7);
                }

              


                notifyLog.AddNotify(notifyLog.LastImportedDate, lastImported.ToString());

                string lastResultJson = "";

                  if(AllUpdate)
                {
                    lastImported = null;
                }

                do
                {

                    try
                    {
                        Program.LogIt(Program.LogType.Info, "Try Load page:" + i+" lastImported:"+lastImported.ToString(), "apiByPage");
                        DateTime startUrl = DateTime.Now;


                        //  lastResultJson = await api.GetProductAllApiJson(i, SSettings.AshleyGetItems, lastImported);
                        lastResultJson = await api.GetProductAllApiJson(i, SSettings.AshleyGetItems, lastImported);
                        if (lastResultJson=="Unauthorized")
                        {
                            throw new UnException("Unauthorized");
                        }
                        result = JsonConvert.DeserializeObject<EntityList>(lastResultJson);


                        if (result.entities == null)
                        {
                            notifyLog.AddNotify(notifyLog.TotalProductsApiByPage, "0- no results");
                            break;
                        }

                        cntProducts += result.entities.Length;

                        Program.LogIt(Program.LogType.Info, "Loaded page:" + i + " seconds:" + (DateTime.Now - startUrl).TotalSeconds+" Total products:"+result.metadata.totalRecords, "apiByPage");

                            if (notifyLog.IfNotExist(notifyLog.TotalProductsApiByPage))
                            {
                                notifyLog.AddNotify(notifyLog.TotalProductsApiByPage, result.metadata.totalRecords+" first page time:"+Math.Round((DateTime.Now - startUrl).TotalSeconds,2)+" sec");
                            }
                            
                        
                            if (result != null && result.entities != null)
                            {

                            startUrl = DateTime.Now;

                            //foreach (var insert in result.entities)
                            //{
                            var resSkus = result.entities.Select(s => s.sku).ToArray();
                            var freightCosts = await GetPrices(String.Join(",", resSkus));

                             Parallel.ForEach(result.entities, new ParallelOptions() { MaxDegreeOfParallelism = SSettings.ExportBigCommerceThreadCount },  insert => { 
                              
                                    if (insert.navigableCategories!=null)
                                    {
                                        foreach(var c in insert.navigableCategories)
                                        {
                                            // .StartsWith("Component SKUs")|| c.Trim().StartsWith("Uncategorized")
                                            if (SSettings.IgnoreCategories.Contains(c.Trim()) )
                                            {
                                             return;
                                            }
                                        }
                                    }
                                    foreach (var sIgnore in SSettings.IgnoreSKUs)
                                    {
                                       if (insert.sku.StartsWith(sIgnore))
                                       {
                                        return;
                                       }
                                    }

                                    if (insert.status == "New")
                                    {
                                     return;
                                    }

                                 var extprice = freightCosts.entities.FirstOrDefault(x => x.sku == insert.sku);
                                insert.AllPrice = extprice;

                                var existDBProduct = productAPIfromDB.FirstOrDefault(p => p.sku == insert.sku);

                                if (existDBProduct != null && existDBProduct.AllPrice != null)
                                {
                                    if (insert.AllPrice.expressFreight == 0)
                                    {
                                        insert.AllPrice.expressFreight = existDBProduct.AllPrice.expressFreight;
                                    }
                                }


                                if (!CompareProductAPI(insert, existDBProduct))
                                {
                                    db.ProductUpdateOrInsertApi(insert, api.Serialize(insert), insert.sku, insert.itemName, i, SSettings.AshleyCustomer).Wait();
                                }

                                 Program.LogIt(Program.LogType.Info, "sku:" + insert.sku + " status:" + insert.status , "apiByPage");


                             });//ParallelForeach
                               //}//foreach

                            sum += result.entities.Length;

                        }

                        Program.LogIt(Program.LogType.Info, "p:" + i + " " + sum + " of " + result.metadata.totalRecords + " seconds:" + (DateTime.Now - startUrl).TotalSeconds, "apiByPage");

                        if (result.entities == null) break;
                        if (result.entities.Count() == 0) break;

                        i++;
                    }
                    catch(UnException exx)
                    {
                        throw exx;
                    }
                    catch (Exception ex)
                    {
                        Program.LogIt(Program.LogType.Error, lastResultJson + "\r\n" + ex.ToString(), "apiByPage");
                        if (result == null) break;
                        else
                        {
                            continue;
                        }
                    }

                    if (result == null)
                    {
                        Program.LogIt(Program.LogType.Error, "No data result==null " + lastResultJson, "apiByPage");
                        break;
                    }

                    //if (result.entities.Count() < SSettings.AshleyGetItems) break;

                } while (result.entities.Count() <= SSettings.AshleyGetItems);

                    _ = await db.StateLoadPageAPIUpdate(1,SSettings.AshleyCustomer);
                        
                    
                     notifyLog.AddNotify(notifyLog.TotalProductsApiRealByPage, cntProducts+" Finished:" + Math.Round((DateTime.Now - start).TotalMinutes,2) + " minutes");
                        
                    

                    Program.LogIt(Program.LogType.Info, "Finished: " + Math.Round((DateTime.Now - start).TotalMinutes,2) + " minutes","apiByPage");
                }







        }



        public async Task FillAshleyProductsByDivisions()
        {
            string log = "DirectByDivisions";

            using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
                    SSettings.AshleyClientId, SSettings.AshleyUserPassword,
                    SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey, SSettings.AshleyShipToAddress, SSettings.AshleyWarehouse))
            {

                DateTime start = DateTime.Now;
                List<ItemStatusWeeklyResultsDirect> items = new List<ItemStatusWeeklyResultsDirect>();
                foreach (var div in api.divisions)
                {
                    var prods = api.GetAllProductDirectByDivisions(SSettings.AshleyCustomer, SSettings.AshleyWarehouse, div);

                    Program.LogIt(Program.LogType.Info, "Load division: " + div + " " + prods.totalRecordCount + " records", log);

                    if (prods.itemStatusWeeklyResults != null && prods.itemStatusWeeklyResults.Length > 0)
                    {
                        items.AddRange(prods.itemStatusWeeklyResults);
                    }
                    foreach (var p in prods.itemStatusWeeklyResults)
                    {
                        var prod = new ItemStatusWeeklyResultsDirectDB()
                        {
                            DateUpdated = DateTime.Now,
                            Sku = p.itemNumber,
                            Customer = SSettings.AshleyCustomer,
                            description = p.description,
                            status = p.status,
                            itemCubesFt = p.itemCubesFt,
                            itemCubesM = p.itemCubesM,
                            itemFreight = p.itemFreight,
                            itemSellPrice = p.itemSellPrice,
                            Warehouse = p.warehouse,
                            week1Date = p.week1Date,
                            week1Qty = p.week1Qty,
                            week2Date = p.week2Date,
                            week2Qty = p.week2Qty,
                            week3Date = p.week3Date,
                            week3Qty = p.week3Qty,
                            week4Date = p.week4Date,
                            week4Qty = p.week4Qty,
                            week5Date = p.week5Date,
                            week5Qty = p.week5Qty,
                            week6Date = p.week6Date,
                            week6Qty = p.week6Qty,
                            week7Date = p.week7Date,
                            week7Qty = p.week7Qty
                        };


                        await db.ProductUpdateListDirect(prod);
                    }
                }





                Program.LogIt(Program.LogType.Info, "Finished: " + Math.Round((DateTime.Now - start).TotalMinutes,2) + " minutes", log);
            }
        }


        /// <summary>
        /// api
        /// </summary>
        /// <returns></returns>
        public void FillAshleyProductsByItem()
        {

            using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
                     SSettings.AshleyClientId, SSettings.AshleyUserPassword,
                     SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey, SSettings.AshleyShipToAddress, SSettings.AshleyWarehouse))
            {

                var stateItem = db.GetState(SSettings.AshleyCustomer);

                DateTime start = DateTime.Now;
                var skusCats = new List<SkuCategoryBrand>(db.GetProductAllSkus());
                int sum = skusCats.Count();
                int i = 1;
                //For(int j = 0; j < sum;)
                Parallel.For(0, sum, new ParallelOptions() { MaxDegreeOfParallelism = 3 }, (j, state) =>
                {

                    try
                    {
                        var skuCat = skusCats[j];

                        lock (stateItem)
                        {
                            if (stateItem.LastApiImportSku != null)
                            {
                                if (skuCat.Sku != stateItem.LastApiImportSku)
                                {
                                    return; //continue;
                                }
                                else
                                {
                                    stateItem.LastApiImportSku = null;
                                }

                            }
                        }



                        foreach (var sIgnore in SSettings.IgnoreSKUs)
                        {
                            if (skuCat.Sku.StartsWith(sIgnore))
                            {
                                return;
                            }
                        }

                        foreach (var sIgnore in SSettings.IgnoreCategories)
                        {
                            if (skuCat.Category.StartsWith(sIgnore))
                            {
                                return;
                            }
                        }


                        Program.LogIt(Program.LogType.Info, "Try Load sku:" + skuCat.Sku, "apiByItem");
                        DateTime startUrl = DateTime.Now;

                        var result = api.GetProductBySkuApi(skuCat.Sku).Result;

                        Program.LogIt(Program.LogType.Info, "Loaded sku:" + skuCat.Sku + " seconds:" + (DateTime.Now - startUrl).TotalSeconds, "apiByItem");
                        startUrl = DateTime.Now;
                        if (result.Product != null)
                        {
                            var cat = string.Empty;
                            if (result.Product.navigableCategories != null)
                            {
                                cat = result.Product.navigableCategories.LastOrDefault();
                            }

                            db.ProductFullUpdateApi(result.Product.sku, result.Json, cat, result.Product.seriesId).Wait();

                        }

                        Program.LogIt(Program.LogType.Info, "p:" + i + " of " + sum + "  sql secs:" + (DateTime.Now - startUrl).TotalSeconds, "apiByItem");



                        i++;
                        //j++;
                    }
                    catch (Exception ex)
                    {
                        Program.LogIt(Program.LogType.Error, ex, "apiByItem");

                        return;
                    }
                });//Parallel

                _ = db.StateLastApiImportSkuUpdate(null, SSettings.AshleyCustomer).Result;

                Program.LogIt(Program.LogType.Info, "Finished: " + Math.Round((DateTime.Now - start).TotalMinutes,2) + " minutes", "apiByItem");

            }


        }



        public void FillAshleyDirectUpdateProductsByItem()
        {
            using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
                  SSettings.AshleyClientId, SSettings.AshleyUserPassword,
                  SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey, SSettings.AshleyShipToAddress, SSettings.AshleyWarehouse))
            {

                var stateItem = db.GetState(SSettings.AshleyCustomer);

                DateTime start = DateTime.Now;
                var skusCats = new List<SkuCategoryBrand>(db.GetProductAllSkusDirect());
                int i = 1, skusLength = skusCats.Count();

                Parallel.ForEach(skusCats, new ParallelOptions() { MaxDegreeOfParallelism = 3 }, insert =>
                {
                    try
                    {


                        lock (stateItem)
                        {
                            if (stateItem.LastDirectImportSku != null)
                            {
                                if (insert.Sku != stateItem.LastDirectImportSku)
                                {
                                    i++;
                                    return;
                                }
                                else
                                {
                                    stateItem.LastDirectImportSku = null;
                                }
                            }
                        }




                        bool bIgnore = false;
                        foreach (var sIgnore in SSettings.IgnoreSKUs)
                        {
                            if (insert.Sku.StartsWith(sIgnore))
                            {
                                Program.LogIt(Program.LogType.Info, "Ignore sku:" + insert.Sku, "DirByItem");
                                bIgnore = true;
                                break;
                            }
                        }
                        if (bIgnore)
                        {
                            i++;
                            return;
                        }
                        if (insert.Category != null)
                        {
                            foreach (var sIgnore in SSettings.IgnoreCategories)
                            {
                                if (insert.Category.StartsWith(sIgnore))
                                {
                                    bIgnore = true;
                                    Program.LogIt(Program.LogType.Info, "Ignore category:" + insert.Category, "DirByItem");
                                    break;
                                }
                            }
                            if (bIgnore)
                            {
                                i++;
                                return;
                            }
                        }

                        Program.LogIt(Program.LogType.Info, "Try Load sku:" + insert.Sku, "DirByItem");
                        DateTime startUrl = DateTime.Now;



                        var result = api.GetProductDetailsDirectWithJson(insert.Sku);

                        Program.LogIt(Program.LogType.Info, "Loaded sku:" + insert.Sku + " seconds:" + (DateTime.Now - startUrl).Seconds, "DirByItem");
                        if (result != null)
                        {
                            var availProd = new FurnitureDatabase.Model.ProductAvailableDTO();
                            availProd.Sku = result.Product.sku;
                            if (result.Product.priceInfo != null)
                            {
                                availProd.Price = result.Product.priceInfo.FirstOrDefault().itemPrice;
                            }

                            if (result.Product.productAvailabilityInfo != null)
                            {
                                var avail = result.Product.productAvailabilityInfo.FirstOrDefault();

                                availProd.Quantity = avail.firstDateQty;
                                availProd.IsOutOfStock = avail.isOutOfStock;
                                availProd.Unavailable = avail.unavailable;
                                availProd.Warehouse = api.Warehouse;
                            }

                            if (insert.Category != null)
                            {
                                foreach (var sIgnore in SSettings.IgnoreCategories)
                                {
                                    if (result.Product.defaultNavigableCategory.StartsWith(sIgnore))
                                    {
                                        Program.LogIt(Program.LogType.Info, "Ignore category:" + insert.Category, "DirByItem");
                                        bIgnore = true;
                                        break;
                                    }
                                }
                                if (bIgnore)
                                {
                                    i++;

                                    return;
                                }
                            }

                            string statusCode = String.IsNullOrEmpty(result.Product.statusCode) ? (result.Product.statusDescription?.Substring(0, 1)) : (result.Product.statusCode);

                            new FurnitureDatabase.FDatabase().ProductUpdateFullDirect(availProd, result.Json, result.Product.defaultNavigableCategory, statusCode, result.Product.seriesID).Wait(0);

                        }

                        Program.LogIt(Program.LogType.Info, "prod:" + i + " of " + skusLength, "DirByItem");

                        i++;

                    }
                    catch (Exception ex)
                    {
                        Program.LogIt(Program.LogType.Error, ex, "DirByItem");
                        if (ex.Message.Contains("HttpStatus:404"))
                        {
                            i++;
                        }
                        return;
                    }


                });

                #region old code
                //for (int j = 0; j < skusLength;)
                //{
                //    try
                //    {
                //        string sku = skusCats[j].Sku;

                //        if(!sku.Contains("PKG"))
                //        {
                //            j++;
                //            continue;
                //        }

                //        lock (stateItem)
                //        {
                //            if (stateItem.LastDirectImportSku != null)
                //            {
                //                if (sku != stateItem.LastDirectImportSku)
                //                {
                //                    j++;i++;
                //                    continue;
                //                }
                //                else
                //                {
                //                    stateItem.LastDirectImportSku = null;
                //                }

                //            }
                //        }



                //        string category = skusCats[j].Category;
                //        bool bIgnore = false;
                //        foreach (var sIgnore in SSettings.IgnoreSKUs)
                //        {
                //            if (sku.StartsWith(sIgnore))
                //            {
                //                Program.LogIt(Program.LogType.Info, "Ignore sku:" + sku, "DirByItem");
                //                bIgnore = true;
                //                break;
                //            }
                //        }
                //        if (bIgnore)
                //        {
                //            i++;
                //            j++;
                //            continue;
                //        }
                //        if (category != null)
                //        {
                //            foreach (var sIgnore in SSettings.IgnoreCategories)
                //            {
                //                if (category.StartsWith(sIgnore))
                //                {
                //                    bIgnore = true;
                //                    Program.LogIt(Program.LogType.Info, "Ignore category:" + category, "DirByItem");
                //                    break;
                //                }
                //            }
                //            if (bIgnore)
                //            {
                //                i++;
                //                j++;
                //                continue;
                //            }
                //        }

                //        Program.LogIt(Program.LogType.Info, "Try Load sku:" + sku, "DirByItem");
                //        DateTime startUrl = DateTime.Now;



                //        var result = api.GetProductDetailsDirectWithJson(sku);

                //        Program.LogIt(Program.LogType.Info, "Loaded sku:" + sku + " seconds:" + (DateTime.Now - startUrl).Seconds, "DirByItem");
                //        if (result != null)
                //        {
                //            var availProd = new FurnitureDatabase.Model.ProductAvailableDTO();
                //            availProd.Sku = result.Product.sku;
                //            if (result.Product.priceInfo != null)
                //            {
                //                availProd.Price = result.Product.priceInfo.FirstOrDefault().itemPrice;
                //            }

                //            if (result.Product.productAvailabilityInfo != null)
                //            {
                //                var avail = result.Product.productAvailabilityInfo.FirstOrDefault();

                //                availProd.Quantity = avail.firstDateQty;
                //                availProd.IsOutOfStock = avail.isOutOfStock;
                //                availProd.Unavailable = avail.unavailable;
                //                availProd.Warehouse = api.Warehouse;
                //            }

                //            if (category != null)
                //            {
                //                foreach (var sIgnore in SSettings.IgnoreCategories)
                //                {
                //                    if (result.Product.defaultNavigableCategory.StartsWith(sIgnore))
                //                    {
                //                        Program.LogIt(Program.LogType.Info, "Ignore category:" + category, "DirByItem");
                //                        bIgnore = true;
                //                        break;
                //                    }
                //                }
                //                if (bIgnore)
                //                {
                //                    i++;
                //                    j++;
                //                    continue;
                //                }
                //            }

                //            string statusCode = (result.Product.statusCode != null) ? (result.Product.statusCode) : (result.Product.statusDescription?.Substring(0, 1));

                //            await db.ProductUpdateFullDirect(availProd, result.Json, result.Product.defaultNavigableCategory, statusCode, result.Product.seriesID);

                //        }

                //        Program.LogIt(Program.LogType.Info, "prod:" + i + " of " + skusLength , "DirByItem");

                //        i++;
                //        j++;
                //    }
                //    catch (Exception ex)
                //    {
                //        Program.LogIt(Program.LogType.Error, ex, "DirByItem");
                //        if (ex.Message.Contains("HttpStatus:404"))
                //        {
                //            i++;
                //            j++;

                //        }
                //        continue;
                //    }
                //}
                #endregion

                _ = db.StateLastDirectImportSkuUpdate(null, SSettings.AshleyCustomer);


                Program.LogIt(Program.LogType.Info, "Finished: " + Math.Round((DateTime.Now - start).TotalMinutes,2) + " minutes", "DirByItem");

            }






            try
            {
                Program.LogIt(Program.LogType.Info, "AddAllMissingInDirectProducts started", "DirByItem");
                new ImportProducts(notifyLog).AddAllMissingInDirectProducts().Wait();
                Program.LogIt(Program.LogType.Info, "AddAllMissingInDirectProducts finished", "DirByItem");
            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, "Update AddAllMissingInDirectProducts " + ex.ToString(), "DirByItem");
            }


            try
            {
                Program.LogIt(Program.LogType.Info, "Update Brands started", "DirByItem");

                new FurnitureDatabase.FDatabase().UpdateBrandNamesForProductsImported();

                Program.LogIt(Program.LogType.Info, "Update Brands finished", "DirByItem");
            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, "Update Brands " + ex.ToString(), "DirByItem");
            }

        }


        #region ByCustomer
        public async Task FillAshleyDirectUpdateProductsByPageAndCustomer(bool isPkg = false)
        {
            string log = "DirectProdByPage";
            if (isPkg) log = "DirectPkgByPage";

            using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
                 SSettings.AshleyClientId, SSettings.AshleyUserPassword,
                 SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey, SSettings.AshleyShipToAddress,
                 SSettings.AshleyWarehouse
                 ))
            {
                FurnitureCommon.ProductDirectSearchResult result = null;
                var StateDTO = db.GetState(SSettings.AshleyCustomer);
                int i = StateDTO.PageLoadProductDirect, sum = (i - 1) * SSettings.AshleyGetItems;
                DateTime start = DateTime.Now;

                var productdetailfromDB = db.GetAllProductImportDetailByCustomer(SSettings.AshleyCustomer);

                do
                {
                    try
                    {
                        Program.LogIt(Program.LogType.Info, "Try Load page:" + i, log);
                        DateTime startUrl = DateTime.Now;
                        if (isPkg)
                        {
                            result = api.GetAllProductPackagesDirect(i, SSettings.AshleyGetItems, SSettings.AshleyCustomer, api.Warehouse);
                        }
                        else
                        {
                            result = api.GetAllProductDirect(i, SSettings.AshleyGetItems, SSettings.AshleyCustomer, api.Warehouse);
                        }
                        Program.LogIt(Program.LogType.Info, "Loaded page:" + i + " seconds:" + (DateTime.Now - startUrl).Seconds, log);

                        if (result != null && result.productDetails != null)
                        {
                            var skuss = result.productDetails.Select(c => c.sku + "-" + c.itemStatus?.Substring(0, 1)).ToArray();
                            Program.LogIt(Program.LogType.Info, "Loaded:" + String.Join(",", skuss), log);



                            for (var j = 0; j < result.productDetails.Length; j++)
                            {
                                var availProd = new ProductAvailableDTO();

                                var prodT = result.productDetails[j];
                                bool bSkip = false;
                                foreach (var sIgnore in SSettings.IgnoreSKUs)
                                {
                                    if (prodT.sku.StartsWith(sIgnore))
                                    {
                                        bSkip = true;
                                        break;
                                    }
                                }

                                if (bSkip) continue;

                                availProd.Sku = prodT.sku;

                                if (prodT.priceInfo != null)
                                {
                                    availProd.Price = prodT.priceInfo.FirstOrDefault().itemPrice;
                                }

                                if (prodT.productAvailabilityInfo != null)
                                {
                                    var avail = prodT.productAvailabilityInfo.FirstOrDefault();
                                    if (avail != null)
                                    {
                                        availProd.Quantity = avail.firstDateQty;
                                        availProd.IsOutOfStock = avail.isOutOfStock;
                                        availProd.Unavailable = avail.unavailable;
                                        availProd.Warehouse = api.Warehouse;
                                    }
                                }

                                var existDBProduct = productdetailfromDB.FirstOrDefault(p => p.Sku == prodT.sku);


                                List<string> newSkuPkgs = new List<string>();
                                Productdetail existProdDetail = null;
                                if (existDBProduct != null)
                                {
                                    existProdDetail = AshleyApi.AshleyApiClient.Deserialize<Productdetail>(existDBProduct.Data);
                                }

                                if (!CompareProductdetail(prodT, existProdDetail))
                                {
                                    _ = await db.ProductUpdateOrInsertDirectCustomer(availProd, result.Json[j], i, SSettings.AshleyCustomer, SSettings.AshleyWarehouse, prodT.alternateDescription3);
                                    Program.LogIt(Program.LogType.Info, "Saved:" + availProd.Sku, log);

                                    #region  InternalItems

                                    foreach (var t in prodT.itemComponentQuantityList)
                                    {
                                        var prodFound = productdetailfromDB.FirstOrDefault(p => p.Sku == t.sku);
                                        if (prodFound == null)
                                        {
                                            newSkuPkgs.Add(t.sku);
                                        }
                                    }

                                    foreach (var tt in prodT.packageItemQuantityList)
                                    {
                                        newSkuPkgs.Add(tt.sku);
                                        if (tt.includes != null && tt.includes.Length > 0)
                                        {
                                            foreach (var ttt in tt.includes)
                                            {
                                                newSkuPkgs.Add(ttt.sku);
                                            }
                                        }

                                    }

                                    foreach (var itemPKG in newSkuPkgs)
                                    {
                                        var prodFound = productdetailfromDB.FirstOrDefault(p => p.Sku == itemPKG);
                                        if (prodFound != null)
                                        {
                                            continue;
                                        }
                                        Program.LogIt(Program.LogType.Info, "New found :" + itemPKG, log);
                                        var resultPKG = api.GetAllProductDirect(1, SSettings.AshleyGetItems, SSettings.AshleyCustomer, api.Warehouse, itemPKG);
                                        if (resultPKG.productDetails != null)
                                        {
                                            for (int ii = 0; ii < resultPKG.productDetails.Length; ii++)
                                            {
                                                if (resultPKG.productDetails[ii].sku == itemPKG)
                                                {
                                                    var availP = new ProductAvailableDTO();
                                                    var comPkg = resultPKG.productDetails[ii];

                                                    availP.Sku = comPkg.sku;

                                                    _ = await db.ProductUpdateOrInsertDirectCustomer(availP, resultPKG.Json[ii], 1, SSettings.AshleyCustomer, SSettings.AshleyWarehouse,
                                                             resultPKG.productDetails[ii].alternateDescription3);
                                                    productdetailfromDB.Add(db.GetProductBySkuDirectCustomer(comPkg.sku));
                                                    Program.LogIt(Program.LogType.Info, "Saved found :" + comPkg.sku, log);
                                                }
                                            }
                                        }

                                    }

                                    #endregion

                                }
                                else
                                {
                                    Program.LogIt(Program.LogType.Info, "Ignore:" + availProd.Sku, log);
                                }
                            }

                        }
                        sum = (i - 1) * SSettings.AshleyGetItems;
                        Program.LogIt(Program.LogType.Info, "p:" + i + " " + sum + " of " + result.totalSearchCount, log);

                        if (result.productDetails == null) break;

                        i++;
                    }
                    catch (Exception ex)
                    {
                        Program.LogIt(Program.LogType.Error, ex, log);

                        continue;
                    }

                    if (result.productDetails.Count() < SSettings.AshleyGetItems) break;

                } while (result.productDetails.Count() <= SSettings.AshleyGetItems);

                _ = await db.StateLoadPageDirectUpdate(1, SSettings.AshleyCustomer);

                Program.LogIt(Program.LogType.Info, "Finished: " + Math.Round((DateTime.Now - start).TotalMinutes,2) + " minutes", log);
                //new FurnitureDatabase.FDatabase().UpdateBrandNamesForProductsImported();
            }

        }

        public void FillAshleyDirectUpdateProductsByCustomer()
        {
            string log = "DirectUpdateProductsByCustomer";

            using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
                  SSettings.AshleyClientId, SSettings.AshleyUserPassword,
                  SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey, SSettings.AshleyShipToAddress, SSettings.AshleyWarehouse))
            {

                var stateItem = db.GetState(SSettings.AshleyCustomer);

                DateTime start = DateTime.Now;
                var skusCats = new List<SkuCategoryBrand>(db.GetProductAllSkusDirectCustomer($"Where Customer='{SSettings.AshleyCustomer}'  "));//and FullData is null
                int i = 1, skusLength = skusCats.Count();
                int threadsCount = SSettings.ExportBigCommerceThreadCount;

                //DateTime dtOld = DateTime.Parse("2023-11-29");
                Parallel.ForEach(skusCats, new ParallelOptions() { MaxDegreeOfParallelism = threadsCount }, async insert =>
                {

                    //if (insert.LastUpdateFull > dtOld)
                    //{
                    //    Program.LogIt(Program.LogType.Info, "Ignore sku:" + insert.Sku+" due date", log);
                    //    return;
                    //}

                    string workingSku = "";
                    try
                    {
                        lock (stateItem)
                        {
                            if (stateItem.LastDirectImportSku != null)
                            {
                                if (insert.Sku != stateItem.LastDirectImportSku)
                                {
                                    i++;
                                    return;
                                }
                                else
                                {
                                    stateItem.LastDirectImportSku = null;
                                }
                            }
                        }


                        bool bIgnore = false;
                        foreach (var sIgnore in SSettings.IgnoreSKUs)
                        {
                            if (insert.Sku.StartsWith(sIgnore))
                            {
                                Program.LogIt(Program.LogType.Info, "Ignore sku:" + insert.Sku, log);
                                bIgnore = true;
                                break;
                            }
                        }
                        if (bIgnore)
                        {
                            i++;
                            return;
                        }
                        if (insert.Category != null)
                        {
                            foreach (var sIgnore in SSettings.IgnoreCategories)
                            {
                                if (insert.Category.StartsWith(sIgnore))
                                {
                                    bIgnore = true;
                                    Program.LogIt(Program.LogType.Info, "Ignore category:" + insert.Category, "DirByItem");
                                    break;
                                }
                            }
                            if (bIgnore)
                            {
                                i++;
                                return;
                            }
                        }

                        Program.LogIt(Program.LogType.Info, "Try Load sku:" + insert.Sku, log);
                        DateTime startUrl = DateTime.Now;
                        workingSku = insert.Sku;
                        var result = api.GetProductDetailsDirectWithJson(insert.Sku);

                        Program.LogIt(Program.LogType.Info, "Loaded sku:" + insert.Sku + " seconds:" + (DateTime.Now - startUrl).Seconds, log);
                        if (result != null)
                        {
                            var availProd = new FurnitureDatabase.Model.ProductAvailableDTO();
                            availProd.Sku = result.Product.sku;
                            

                            if (result.Product.priceInfo != null)
                            {
                                availProd.Price = result.Product.priceInfo.FirstOrDefault().itemPrice;
                            }

                            if (result.Product.productAvailabilityInfo != null)
                            {
                                var avail = result.Product.productAvailabilityInfo.FirstOrDefault();

                                availProd.Quantity = avail.firstDateQty;
                                availProd.IsOutOfStock = avail.isOutOfStock;
                                availProd.Unavailable = avail.unavailable;
                                availProd.Warehouse = api.Warehouse;
                                availProd.Customer = SSettings.AshleyCustomer;
                            }

                            if (insert.Category != null)
                            {
                                foreach (var sIgnore in SSettings.IgnoreCategories)
                                {
                                    if (result.Product.defaultNavigableCategory.StartsWith(sIgnore))
                                    {
                                        Program.LogIt(Program.LogType.Info, "Ignore category:" + insert.Category, log);
                                        bIgnore = true;
                                        break;
                                    }
                                }
                                if (bIgnore)
                                {
                                    i++;

                                    return;
                                }
                            }

                           
                            string statusCode = String.IsNullOrEmpty(result.Product.statusCode) ? (result.Product.statusDescription?.Substring(0, 1)) : (result.Product.statusCode);

                            ProductDirect productDirect = AshleyApi.AshleyApiClient.Deserialize<ProductDirect>(result.Json);
                            
                            productDirect.AllPrice = new ExtPriceProductAPI() { 
                                basePrice = availProd.Price,
                                sku=availProd.Sku,
                                netPriceBeforeFreight=0,
                                freight = 0,
                                expressFreight=0
                            };
                            
                            result.Json = api.Serialize(productDirect);


                            int res = await new FurnitureDatabase.FDatabase().ProductUpdateFullDirectCustomer(
                                availProd, result.Json,
                                result.Product.defaultNavigableCategory, statusCode, result.Product.seriesID,
                                result.Product.seriesShowroom, SSettings.AshleyCustomer);

                        }

                        Program.LogIt(Program.LogType.Info, "prod:" + i + " of " + skusLength, log);

                        i++;

                    }
                    catch (Exception ex)
                    {
                        Program.LogIt(Program.LogType.Error, "sku:" + workingSku + " " + ex, log);
                        if (ex.Message.Contains("HttpStatus:404"))
                        {
                            i++;
                        }
                        return;
                    }


                });

                _ = db.StateLastDirectImportSkuUpdate(null, SSettings.AshleyCustomer);

                Program.LogIt(Program.LogType.Info, "Finished: " + Math.Round((DateTime.Now - start).TotalMinutes,2) + " minutes", log);
            }

        }

        #endregion

        public async Task<int> AddCosterProduct(CoasterProductAPI c)
        {
                ProductDirect dir = new ProductDirect();
            
            //    dir.AllPrice = new ExtPriceProductAPI();
            //    dir.AllPrice.basePrice = 0;//c.price;
            //    dir.alternateDescription3 = "short description";
            //    dir.BrandName = "brand";
            //    dir.defaultNavigableCategory =dir.CategoryWondersign = "cat";
            //    dir.color = "";
            //    dir.sku = CoasterProductAPI.SkuPrefix + "-" + c.ProductNumber;
            //    dir.ComplexSku = CoasterProductAPI.SkuPrefix + "-" + c.ProductNumber;//need generate
            //    dir.customStyle = "";
            //    dir.Dimensions = "";
            //    dir.friendlyDescription = "";
            //    dir.image = "url";
            //    dir.imageSet = c.ListNextGenImages.Split(',');
            //    dir.itemColorSwatch = "";// url to picture of texture.
            //    dir.itemDescription = ""; //long description;
            //dir.standardDepth = 0;//need size
            //dir.standardHeight = 0;////need size
            //dir.standardWidth = 0;//need size
            //dir.productDetails = null;
          
            // dir.standardCartonDepth = 0;//need size
            //dir.standardCartonHeight = 0;////need size
            //dir.standardCartonWidth = 0;//need size

            //dir.qtyPerBox = 1;

            //dir.seriesName = "";

             //dir.priceInfo = new [] Priceinfo;
             // Variantitem[] variantItems

        //    public Itemcomponentquantity[] itemComponentQuantities { get; set; }
        //public Packageitemquantitylist[] packageItemQuantityList { get; set; }

            //upc { get; set; }

                //await db.ProductUpdateOrInsertDirect(new ProductAvailableDTO()
                //{
                //    Sku = c,
                //    IsOutOfStock = isOutOfStock,
                //    Quantity = qnty,
                //    Price = price,
                //    Unavailable = unavailable,
                //    Warehouse = warehouse
                //}, Serialize(dir), 1);

                //await db.UpdateProductDirectCategoryBrandSeria(sku,
                //     Serialize(dir),
                //    category,
                //    productJSON["seriesID"].ToString() != null ? productJSON["seriesID"].ToString() : "",
                //    brandName,
                //    productJSON["statusCode"] != null ? productJSON["statusCode"].ToString() : "");

                return 1;
            
        }

        public async Task<int> AddDirectProductFromAshleyDirect(string sku, string category, string brandName)
        {
            using (AshleyApi.AshleyApiClient api = new AshleyApi.AshleyApiClient(SSettings.AshleyBaseUrl, SSettings.AshleyCustomer,
                SSettings.AshleyClientId, SSettings.AshleyUserPassword,
                SSettings.AshleyDirectApiClientId, SSettings.AshleyDirectApiKey, SSettings.AshleyShipToAddress, SSettings.AshleyWarehouse))
            {
                var productFromDirect = api.GetProductDetailsDirectWithJson(sku);
                if (string.IsNullOrEmpty(productFromDirect.Json)) return 0;

                var productJSON = Newtonsoft.Json.Linq.JObject.Parse(productFromDirect.Json);
                int qnty = 0;
                bool isOutOfStock = false, unavailable = false;
                float price = 0;
                string warehouse = "";
                if (productJSON["productAvailabilityInfo"] != null && productJSON["productAvailabilityInfo"].FirstOrDefault() != null)
                {
                    var prodAvailInfo = productJSON["productAvailabilityInfo"].FirstOrDefault();
                    if (prodAvailInfo["firstDateQty"] != null)
                    {
                        qnty = Int32.Parse(prodAvailInfo["firstDateQty"].ToString());
                    }
                    if (prodAvailInfo["isOutOfStock"] != null)
                    {
                        isOutOfStock = Boolean.Parse(prodAvailInfo["isOutOfStock"].ToString());
                    }
                    if (prodAvailInfo["warehouse"] != null)
                    {
                        warehouse = prodAvailInfo["warehouse"].ToString();
                    }
                    if (prodAvailInfo["unavailable"] != null)
                    {
                        unavailable = Boolean.Parse(prodAvailInfo["unavailable"].ToString());
                    }
                }
                if (productJSON["priceInfo"] != null && productJSON["priceInfo"].FirstOrDefault() != null
                    && productJSON["priceInfo"].FirstOrDefault()["itemPrice"] != null)
                {
                    price = float.Parse(productJSON["priceInfo"].FirstOrDefault()["itemPrice"].ToString());
                }

                //var firstDateQty=productJSON["productAvailabilityInfo"].FirstOrDefault()["firstDateQty"];
                await db.ProductUpdateOrInsertDirect(new ProductAvailableDTO()
                {
                    Sku = sku,
                    IsOutOfStock = isOutOfStock,
                    Quantity = qnty,
                    Price = price,
                    Unavailable = unavailable,
                    Warehouse = warehouse
                }, productFromDirect.Json, 1);
                await db.UpdateProductDirectCategoryBrandSeria(sku,
                    productFromDirect.Json,
                    category,
                    productJSON["seriesID"].ToString() != null ? productJSON["seriesID"].ToString() : "",
                    brandName,
                    productJSON["statusCode"] != null ? productJSON["statusCode"].ToString() : "");

                return 1;
            }
        }

        public async Task<int> AddAllMissingInDirectProducts()
        {
            int newProdCount = 0;

            var prodsNotExisted = db.GetSKUsWhichAreInApiOnly();

            Program.LogIt(Program.LogType.Info, "ImportProducts AddAllMissingInDirectProducts Start", "DirByItem");

            //foreach (var sku in prodsNotExisted)
            Parallel.ForEach(prodsNotExisted, new ParallelOptions() { MaxDegreeOfParallelism = 3 }, sku =>
            {
                try
                {
                    var productAPIJSON = Newtonsoft.Json.Linq.JObject.Parse(sku.Data);

                    var res = this.AddDirectProductFromAshleyDirect(sku.Sku, sku.Category, (productAPIJSON["brandName"] != null) ? productAPIJSON["brandName"].ToString() : "").Result;

                    newProdCount += res;

                    Program.LogIt(Program.LogType.Info, "sku:" + sku.Sku + " added " + newProdCount, "DirByItem");
                }
                catch (Exception ex)
                {
                    Program.LogIt(Program.LogType.Error, "sku:" + sku.Sku + " " + ex.ToString(), "DirByItem");
                }
            });

            Program.LogIt(Program.LogType.Info, "ImportProducts AddAllMissingInDirectProducts Finish", "DirByItem");
            return newProdCount;
        }

        public async Task CoasterAPIProductsFillToDatabase()
        {
            var logName = "CoasterAPI";
            try
            {
                int updatedCount = 0, insertedCount = 0, disontinuedCount = 0, disontinuedANdNotInDBCount = 0;
                var start = DateTime.Now;
                using (CoasterAPI.CoasterApiClient api = new CoasterAPI.CoasterApiClient(SSettings.CoasterBaseUrl, SSettings.CoasterKeyCode))
                {
                    Program.LogIt(Program.LogType.Info, "CoasterAPI products loading start", logName);

                    var categoryListAPI = await api.GetCategoriesAll();
                    var priceListAPI = await api.GetPrices();
                    var inventoryListAPI = await api.GetInventoryList();
                    var collectionListAPI = await api.GetCollections();
                    var mainInGroupListAPI = (await api.GetGroups()).Select(x => x.MainProductNumber).Distinct().ToList();

                    var stylesListAPI = await api.GetStyles();

                    //var productListAPI = await api.GetProductsAll(1, 1);
                    var productListAPI = await api.GetProductsAll();
                    Program.LogIt(Program.LogType.Info, "products from API count=" + productListAPI.Count(), logName);
                    //var changedProducts = await api.GetProductChanges();  - does not return actual data
                    //Program.LogIt(Program.LogType.Info, "Changed products count=" + changedProducts.Items.Count, logName);
                    foreach (var productAPI in productListAPI)
                    {
                        var sku = productAPI.ProductNumber;
                        var productSavedInDatabase = db.GetCoasterProductByNumber(sku);
                        bool isProductInDB = (productSavedInDatabase != null);
                        //bool isProductInChanged = changedProducts.Items.FirstOrDefault(x => x.ItemNo == sku) != null;
                        /* bool isProductInChanged = false;
                        if (isProductInDB)
                        {
                            var productSavedInDatabaseAPI = JsonConvert.DeserializeObject<CoasterProductAPI>(productSavedInDatabase.FullData);
                            isProductInChanged = !comparerCoasterProductAPI.Compare(productAPI, productSavedInDatabaseAPI);
                        }
                        else
                        {
                            ;
                        }
                        Program.LogIt(Program.LogType.Info, "in process sku=" + sku + " isInDatabase=" + isProductInDB + "  isProductInChanged=" + isProductInChanged, logName);
                        if (isProductInDB && !isProductInChanged)
                        {
                            continue;
                        } */
                        if (productAPI.IsDiscontinued)
                        {
                            if (isProductInDB)
                            {
                                await db.SetCoasterProductDiscontinued(sku, true, api.Serialize(productAPI));
                                disontinuedCount++;
                                Program.LogIt(Program.LogType.Info, "sku=" + sku + " was set discontinued ", logName);
                            }
                            disontinuedANdNotInDBCount++;
                            continue;
                        }

                        double price = -1;
                        string categoryFullName = "";
                        int inventoryCount = 0;
                        string collectionName = "";
                        string styleName = "";
                        string subBrand = productAPI.SubBrand;
                        string groupNumber = productAPI.GroupNumber;
                        double weight = productAPI.BoxWeight;
                        string dimensions = "";
                        var boxSize = CoasterProductAPIUtils.GetSizeForProduct(productAPI);
                        if (boxSize != null)
                        {
                            dimensions = boxSize.Length + "W x " + boxSize.Length + "D x " + boxSize.Height + "H " + productAPI.BoxWeight + " lbs";
                        }

                        var categoryAPI = categoryListAPI.FirstOrDefault(x => x.CategoryCode == productAPI.CategoryCode);
                        if (categoryAPI != null)
                        {
                            categoryFullName = categoryAPI.CategoryName;
                            var subCategoryAPI = categoryAPI.SubCategoryList.FirstOrDefault(x => x.SubCategoryCode == productAPI.SubCategoryCode);
                            if (subCategoryAPI != null)
                            {
                                categoryFullName += " - " + subCategoryAPI.SubCategoryName;
                            }
                        }
                        if (priceListAPI.Length > 0 && priceListAPI[0].PriceList != null)
                        {
                            var priceAPI = priceListAPI[0].PriceList.FirstOrDefault(x => x.ProductNumber == productAPI.ProductNumber);
                            if (priceAPI != null)
                            {
                                price = priceAPI.Price;
                            }
                        }
                        if (inventoryListAPI.Length > 0 && inventoryListAPI[0].InventoryList != null)
                        {
                            var inventoryAPI = inventoryListAPI[0].InventoryList.FirstOrDefault(x => x.ProductNumber == productAPI.ProductNumber);
                            if (inventoryAPI != null)
                            {
                                inventoryCount = inventoryAPI.QtyAvail;
                            }
                        }
                        if (collectionListAPI.Length > 0)
                        {
                            var collectionAPI = collectionListAPI.FirstOrDefault(x => x.CollectionCode == productAPI.CollectionCode);
                            if (collectionAPI != null)
                            {
                                collectionName = collectionAPI.CollectionName;
                            }
                        }
                        if (stylesListAPI.Length > 0)
                        {
                            var styleAPI = stylesListAPI.FirstOrDefault(x => x.StyleCode == productAPI.StyleCode);
                            if (styleAPI != null)
                            {
                                styleName = styleAPI.StyleName;
                            }
                        }
                        bool isMainProduct = mainInGroupListAPI.Contains(sku);

                        //generate name
                        //if( string.IsNullOrEmpty(productAPI.Name))
                        //{
                        //    if(productAPI.Components!=null && productAPI.Components.Count()>1)
                        //    {
                        //        foreach(var c in productAPI.Components)
                        //        {
                        //            productAPI.Name += c.Name + ",";
                        //        }

                        //        if( !string.IsNullOrEmpty(productAPI.Name) && productAPI.Name.Length>1)
                        //        {
                        //            productAPI.Name=productAPI.Name.Remove(productAPI.Name.Length - 1, 1);  
                        //        }
                        //    }
                        //}

                        if (isProductInDB)
                        {
                            var name2Update = productAPI.Name;
                            if (productSavedInDatabase != null)
                            {
                                if (!string.IsNullOrEmpty(productSavedInDatabase.ProductNameForDuplicate))
                                {
                                    name2Update = productSavedInDatabase.ProductNameForDuplicate;
                                }
                            }
                            await db.CoasterProductUpdate(sku, name2Update, api.Serialize(productAPI), subBrand, categoryFullName, collectionName, dimensions, price, inventoryCount, SSettings.AshleyCustomer, groupNumber, isMainProduct, styleName);
                            updatedCount++;
                        }
                        else
                        {
                            await db.CoasterProductInsert(sku, productAPI.Name, api.Serialize(productAPI), subBrand, categoryFullName, collectionName, dimensions, price, inventoryCount, SSettings.AshleyCustomer, groupNumber, isMainProduct, styleName);
                            insertedCount++;
                        }
                    }

                    // processing of products from DB which do not exist in API
                    var productsFromDB = await db.GetCoasterProductNotDiscontinued(SSettings.AshleyCustomer);
                    foreach (var productDB in productsFromDB)
                    {
                        if (productListAPI.FirstOrDefault(x => x.ProductNumber == productDB.Sku) == null)   //need to mark discontinued
                        {
                            Program.LogIt(Program.LogType.Info, productDB.Sku, logName + "_DiscontinuedNotExistedInAPI");

                            await db.SetCoasterProductDiscontinued(productDB.Sku, true, productDB.FullData);
                            disontinuedCount++;
                        }
                    }
                }

                await db.CoasterMarkDuplicatedNames();

               var updatedRecords=  await SetCoasterProductFieldForGroupingValue();
                Program.LogIt(Program.LogType.Info, "Execute SetCoasterProductFieldForGroupingValue="+updatedRecords, logName);

                

                await CoasterAutoProcessDuplicatedNames();

                Program.LogIt(Program.LogType.Info, "Finished: " + (DateTime.Now - start).TotalMinutes + " minutes", logName);
                Program.LogIt(Program.LogType.Info, "Discontinued: " + disontinuedCount + "(+not in DB:" + disontinuedANdNotInDBCount + ") Inserted: " + insertedCount + "Updated: " + updatedCount, logName);
                //notifyLog.AddNotify(notifyLog.CoasterAPIProductsDiscontinued, disontinuedCount);
                //notifyLog.AddNotify(notifyLog.CoasterAPIProductsInserted, insertedCount);
                //notifyLog.AddNotify(notifyLog.CoasterAPIProductsUpdated, updatedCount);
            }
            catch (Exception exception)
            {
                Program.LogIt(Program.LogType.Error, exception.ToString(), logName);
            }
        }

        public async Task<int> SetCoasterProductFieldForGroupingValue()
        {
            var products = db.GetCoasterProductAll(SSettings.AshleyCustomer);
            int cnt = 0;
            foreach (var product in products)
            {
                var prodFromJson = JsonConvert.DeserializeObject<CoasterProductAPI>(product.FullData);
                string prodName = prodFromJson.Name+"";
                //for(int i = 0; i < 10; i++)
                //{
                //    prodName = prodName.Replace(i + " PC ", "");
                //}
                prodName = Regex.Replace(prodName, @"\b(\d+-piece|\d+\sPC)\b","");

                string resultWithoutColors = "";
                foreach (var word in prodName.Split(' '))
                {
                        
                        if (Utils.Lib(word.ToLower()) == null)
                        {
                            resultWithoutColors += word + " ";
                        }
                }
                prodName = resultWithoutColors + " " + product.GroupNumber;

                if (product.FieldForGrouping != prodName)
                {
                    cnt += await db.SetCoasterProductFieldForGrouping(product.Sku, prodName);
                }
            }

            return cnt;
        }

        public async Task CoasterAutoProcessDuplicatedNames()
        {
            var duplicatedProducts = db.GetCoasterProductDuplicated(SSettings.AshleyCustomer);
            StringBuilder sBlog = new StringBuilder();
            foreach(var product in duplicatedProducts)
            {
                var procProduct = db.GetProcessedCoasterProduct(product, sBlog);
                string prodName = procProduct.ProductFromAPI.Name;
                string collection = procProduct.Product.Collection;
                string color = procProduct.ProductFromAPI.MainColor;
                string style = procProduct.Product.Style;
                string mainMaterial = procProduct.ProductFromAPI.MainMaterial;

                if (!string.IsNullOrEmpty(collection) && !prodName.StartsWith(collection))
                {
                    prodName = collection + " " + prodName;
                    if (await db.UpdateCoasterDuplicatedProductName(product.Sku, prodName) == 1)
                    {
                        continue;
                    }
                }
                if (!string.IsNullOrEmpty(color) && !prodName.Contains(color))
                {
                    prodName += " " + color;
                    if(await db.UpdateCoasterDuplicatedProductName(product.Sku, prodName) == 1)
                    {
                        continue;
                    }
                }
                if (!string.IsNullOrEmpty(style) && !prodName.Contains(style))
                {
                    prodName += " " + style.Replace("/", " and ");
                    if (await db.UpdateCoasterDuplicatedProductName(product.Sku, prodName) == 1)
                    {
                        continue;
                    }
                }
                if (procProduct.ProductFromAPI.AdditionalFieldList != null)
                {
                    var shapeField = procProduct.ProductFromAPI.AdditionalFieldList.FirstOrDefault(x => x.Field == "SHAPE");
                    if (shapeField != null)
                    {
                        prodName += " " + FurnitureService.Code.Utils.FirstCharToUpper(shapeField.Value);
                        if (await db.UpdateCoasterDuplicatedProductName(product.Sku, prodName) == 1)
                        {
                            continue;
                        }
                    }
                    var sizeField = procProduct.ProductFromAPI.AdditionalFieldList.FirstOrDefault(x => x.Field == "SIZE");
                    if (sizeField != null)
                    {
                        prodName += " " + FurnitureService.Code.Utils.FirstCharToUpper(sizeField.Value);
                        if (await db.UpdateCoasterDuplicatedProductName(product.Sku, prodName) == 1)
                        {
                            continue;
                        }
                    }
                }
                if (!string.IsNullOrEmpty(mainMaterial) && !prodName.Contains(mainMaterial))
                {
                    prodName += " " + mainMaterial;
                    if (await db.UpdateCoasterDuplicatedProductName(product.Sku, prodName) == 1)
                    {
                        continue;
                    }
                }
                string endWIthS = "";
                if(product.Sku.Substring(product.Sku.Length - 3).StartsWith("-S"))
                {
                    endWIthS = product.Sku.Substring(product.Sku.Length - 3);
                }
                if (product.Sku.Substring(product.Sku.Length - 4, 3).StartsWith("-S"))
                {
                    endWIthS = product.Sku.Substring(product.Sku.Length - 4, 3);
                }

                if (!string.IsNullOrEmpty(endWIthS))
                {
                    var numberOfSet = endWIthS.Replace("-S", "");
                    int resultNum;
                    if (Int32.TryParse(numberOfSet, out resultNum) && !prodName.Contains("(Set of "))
                    {
                        prodName += " (Set of " + resultNum + ")";
                        if (await db.UpdateCoasterDuplicatedProductName(product.Sku, prodName) == 1)
                        {
                            continue;
                        }
                    }
                }
                
                if (endWIthS.StartsWith("-S"))
                {
                    var numberOfSet = endWIthS.Replace("-S", "");
                    int resultNum;
                    if (Int32.TryParse(numberOfSet, out resultNum) && !prodName.Contains("(Set of "))
                    {
                        prodName += " (Set of " + resultNum + ")";
                        if (await db.UpdateCoasterDuplicatedProductName(product.Sku, prodName) == 1)
                        {
                            continue;
                        }
                    }
                }

            }

            await db.CoasterMarkDuplicatedNames();
        }
    }
}
