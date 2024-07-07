using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FurnitureCommon
{
    public class Algo
    {
       public class SkuBoxes
        {
            public string Sku { get; set; }

            public string Category { get; set; }
            
            public  Box [] Boxes { get; set; }
        }



        public class Box
        {
            public float Height { get; set; }
            public float Width { get; set; }
            public float Depth { get; set; }
            public float Weight { get; set; }
            public float BasePrice { get; set; }
        }

        public float GetWeightsSumBoxes(ProductDirect prod, List<ProductDirect> listSaved)
        {
            float sum = 0;
            if ( prod.standardShippingWeight!=0)
            {
                return prod.standardShippingWeight;
            }

            foreach (var it in prod.itemComponentQuantities)
            {
                var found = listSaved.FirstOrDefault(s => s.sku == it.sku);
                if (found != null)
                {
                   var tempSum = GetWeightsSumBoxes(found, listSaved);

                    sum += tempSum;
                }
            }

            return sum;
        }
        public void GetBoxesShipping(ProductDirect prod, List<ProductDirect> listSaved, List<Box> boxes)
        {
            if (prod.standardCartonDepth != 0 && prod.standardCartonWidth != 0 && prod.standardCartonHeight != 0)
            {
                 
                    float price = prod.AllPrice == null ? prod.priceInfo[0].itemPrice : prod.AllPrice.basePrice.Value;
                    boxes.Add(new Algo.Box()
                    {
                        Height = prod.standardCartonHeight,
                        Width = prod.standardCartonWidth,
                        Depth = prod.standardCartonDepth,
                        Weight = prod.standardShippingWeight
                       ,
                        BasePrice = price,
                       
                    });
                
            }

            foreach (var it in prod.itemComponentQuantities)
            {
                ProductDirect found = listSaved.FirstOrDefault(s => s.sku == it.sku);
                if (found == null && it.sku.EndsWith("C"))
                {
                    it.sku = it.sku.TrimEnd('C');
                    found = listSaved.FirstOrDefault(s => s.sku == it.sku);
                }

                if (found != null)
                {
                    float price = found.AllPrice == null ? (found.priceInfo.FirstOrDefault().itemPrice) : (found.AllPrice.basePrice.Value);
                    var albox = new Algo.Box()
                    {
                        Height = found.standardCartonHeight,
                        Width = found.standardCartonWidth,
                        Depth = found.standardCartonDepth,
                        Weight = found.standardShippingWeight
                        ,BasePrice = price
                    };

                    if (found.standardCartonHeight == 0 &&
                        found.standardCartonWidth == 0 &&
                        found.standardCartonDepth == 0 && found.itemComponentQuantities != null)
                    {
                        GetBoxesShipping(found, listSaved, boxes);
                    }

                    if (albox.Height != 0 &&
                        albox.Width != 0 &&
                        albox.Depth != 0)
                    {
                       
                            int qty = int.Parse(it.quantity);
                            for (int i = 0; i < qty; i++)
                            {
                                boxes.Add(albox);
                            }
                        
                    }
                }
            }
        }

        public void GetBoxes(ProductDirect prod, List<ProductDirect> listSaved, List<Box> boxes)
        {
            if (prod.standardShippingDepth != 0 && prod.standardShippingWidth != 0 && prod.standardShippingHeight != 0)
            {
                boxes.Add(new Algo.Box()
                {
                    Height = prod.standardShippingHeight,
                    Width = prod.standardShippingWidth,
                    Depth = prod.standardShippingDepth,
                    Weight = prod.standardShippingWeight
                });
            }

            foreach (var it in prod.itemComponentQuantities)
            {
                var found = listSaved.FirstOrDefault(s => s.sku == it.sku);
                if (found != null)
                {
                    var albox = new Algo.Box()
                    {
                        Height = found.standardShippingHeight,
                        Width = found.standardShippingWidth,
                        Depth = found.standardShippingDepth,
                        Weight = found.standardShippingWeight
                    };

                    if (found.standardShippingHeight == 0 &&
                        found.standardShippingWidth == 0 &&
                        found.standardShippingDepth == 0 && found.itemComponentQuantities != null)
                    {
                        GetBoxes(found, listSaved, boxes);

                    }

                    if (albox.Height != 0 &&
                        albox.Width != 0 &&
                        albox.Depth != 0)
                    {
                           int qty = int.Parse(it.quantity);
                            for (int i = 0; i < qty; i++)
                            {
                                boxes.Add(albox);
                            }
                        
                    }
                }
            }
        }

        public Box CalculateOptimalSpace(ProductDirect prod, List<ProductDirect> listSaved)
        {
            List<Box> boxes = new List<Box>();

            GetBoxes(prod, listSaved, boxes);

            float totalVolume = 0;
            foreach (var box in boxes)
            {
                float volume = box.Height * box.Width * box.Depth;

                totalVolume += volume;
            }

            float sideLengthX = (int)Math.Ceiling(Math.Pow(totalVolume, 1.0 / 3.0));
            float sideLengthY = sideLengthX;
            float sideLengthZ = sideLengthX;

            var box1 = new Box() { Height = sideLengthY, Width = sideLengthX, Depth = sideLengthZ };

            return box1;

           
        }
       


    }
}
