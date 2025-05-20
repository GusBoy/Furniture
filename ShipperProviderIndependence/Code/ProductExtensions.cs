using BigCommerceAPI.Data;
using ShipperProviderIndependence.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace ShipperProviderIndependence
{
    public static class ProductExtensions
    {
        public static ProductViewModel ToViewModel(this ProductReturn product)
        {
            if (product == null) return null;

            return new ProductViewModel
            {
                id = product.id,
                name = product.name,
                price = product.price,
                weight = Math.Round(product.weight,2),
                sku = product.sku,
                width = Math.Round(product.width,2),
                depth = Math.Round(product.depth,2),
                height = Math.Round(product.height,2),
                cost_price =product.cost_price,
                upc = product.upc,
                custom_url = product.custom_url
            };
        }
    }

}