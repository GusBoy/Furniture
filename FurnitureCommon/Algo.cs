using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FurnitureCommon
{
    public class Algo
    {
       
        public class Box
        {
            public float Height { get; set; }
            public float Width { get; set; }
            public float Depth { get; set; }
            public float Weight { get; set; }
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
        public void GetBoxes(ProductDirect prod, List<ProductDirect> listSaved, List<Box> boxes)
        {
            if (prod.standardShippingDepth != 0 && prod.standardShippingWidth != 0 && prod.standardShippingHeight != 0)
            {
                boxes.Add(new Algo.Box()
                {
                    Height = prod.standardShippingHeight,
                    Width = prod.standardShippingWidth,
                    Depth = prod.standardShippingDepth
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
                        Depth = found.standardShippingDepth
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
