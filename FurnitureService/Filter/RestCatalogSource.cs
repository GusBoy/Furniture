using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;
using BigCommerceAPI;
using BigCommerceAPI.Data;
using FurnitureFeed;

namespace FurnitureService.Filter
{
    /// <summary>
    /// The store's catalog over the REST Admin API (<see cref="BcApi"/>, the OAuth app's token): visible categories with their parent and
    /// address, brands, and the visible products of a category page by page. Reads only. A failed request is repeated (a few times, after a
    /// pause; BcApi itself waits out 429); a category whose page keeps failing raises <see cref="CatalogReadException"/> instead of looping.
    /// </summary>
    public class RestCatalogSource : ICatalogSource
    {
        public const int PageSize = 50;
        private const int MaxPages = 2000;

        private readonly BcApi api;
        private readonly int retries;
        private readonly int retryPauseMs;
        private readonly Action<string> log;

        public RestCatalogSource(BcApi api, int retries = 3, int retryPauseMs = 3000, Action<string> log = null)
        {
            this.api = api;
            this.retries = retries;
            this.retryPauseMs = retryPauseMs;
            this.log = log ?? (message => { });
        }

        public IList<CatalogCategory> GetCategories()
        {
            var response = WithRetries("categories", () => api.CategoryGetAll());
            return (response.data ?? new Category[0])
                .Where(c => c.is_visible)
                .Select(c => new CatalogCategory
                {
                    Id = c.id,
                    ParentId = c.parent_id > 0 ? c.parent_id : null, // the platform writes 0 for a top-level category
                    Name = c.name,
                    Path = c.custom_url == null ? null : c.custom_url.url,
                    SortOrder = c.sort_order,
                })
                .ToList();
        }

        public IList<CatalogBrand> GetBrands()
        {
            var response = WithRetries("brands", () => api.BrandGetAll());
            return (response.data ?? new Brand[0]).Select(b => new CatalogBrand { Id = b.id, Name = b.name }).ToList();
        }

        public ISet<int> GetSellableProductIds()
        {
            try
            {
                return WithRetries("channel assignments", () => api.ProductIdsOnAnyChannel());
            }
            catch (CatalogReadException ex)
            {
                log("channel assignments not read, products are not filtered by channel: " + ex.Message);
                return null;
            }
        }

        public IList<CatalogProduct> GetProducts(int categoryId)
        {
            var products = new List<CatalogProduct>();
            var seen = new HashSet<int>();
            for (var page = 1; ; page++)
            {
                if (page > MaxPages) throw new CatalogReadException("category " + categoryId + ": more than " + MaxPages + " pages");
                var current = page;
                var response = WithRetries("products of category " + categoryId + ", page " + current,
                    () => api.ProductGetPageByCategory(current, PageSize, categoryId));

                foreach (var p in response.data ?? new ProductReturnByCategory[0])
                {
                    if (!p.is_visible || !seen.Add(p.id)) continue;
                    products.Add(Convert(p));
                }

                var pagination = response.meta == null ? null : response.meta.pagination;
                if (pagination == null || pagination.total_pages <= pagination.current_page || (response.data ?? new ProductReturnByCategory[0]).Length == 0) break;
            }
            return products;
        }

        internal static CatalogProduct Convert(ProductReturnByCategory p)
        {
            var product = new CatalogProduct
            {
                Id = p.id,
                Name = p.name,
                Sku = p.sku,
                Price = p.price ?? 0f,
                SalePrice = p.sale_price ?? 0f,
                RetailPrice = p.retail_price ?? 0f,
                Width = p.width,
                Height = p.height,
                Depth = p.depth,
                Weight = p.weight,
                BrandId = p.brand_id,
                ImageUrl = ImageOf(p),
                DetailsUrl = p.custom_url == null ? "" : p.custom_url.url,
                CategoryIds = p.categories ?? new int[0],
                InventoryLevel = p.inventory_level,
                InventoryWarningLevel = p.inventory_warning_level,
                InventoryTracking = p.inventory_tracking,
                IsFeatured = p.is_featured,
                SortOrder = p.sort_order,
                TotalSold = p.total_sold,
            };
            foreach (var option in p.options ?? new Option[0])
            {
                product.Options.Add(new CatalogOption
                {
                    DisplayName = option.display_name,
                    Labels = (option.option_values ?? new Option_Values1[0]).Select(v => v.label).ToList(),
                });
            }
            foreach (var field in p.custom_fields ?? new BigCommerceAPI.Data.CustomField[0])
            {
                product.CustomFields.Add(new CatalogField { Name = field.name, Value = field.value });
            }
            return product;
        }

        /// <summary>The thumbnail, else the first image by its order in the store.</summary>
        private static string ImageOf(ProductReturnByCategory p)
        {
            var images = p.images ?? new Image[0];
            var chosen = images.FirstOrDefault(i => i.is_thumbnail && !string.IsNullOrEmpty(i.url_standard))
                         ?? images.Where(i => !string.IsNullOrEmpty(i.url_standard)).OrderBy(i => i.sort_order).FirstOrDefault();
            return chosen == null ? null : chosen.url_standard;
        }

        private T WithRetries<T>(string what, Func<T> request)
        {
            for (var attempt = 0; ; attempt++)
            {
                try
                {
                    return request();
                }
                catch (Exception ex)
                {
                    if (!IsTransient(ex)) throw new CatalogReadException(what + ": " + FirstLine(ex), ex);
                    if (attempt >= retries)
                    {
                        throw new CatalogReadException(what + ": failed after " + (attempt + 1) + " attempts: " + FirstLine(ex), ex);
                    }
                    log("retry " + (attempt + 1) + " of " + retries + " - " + what + ": " + FirstLine(ex));
                    if (retryPauseMs > 0) Thread.Sleep(retryPauseMs * (attempt + 1));
                }
            }
        }

        /// <summary>No answer, timeouts, rate limit and server errors may pass; a refusal (401, 403, 404) or a bad answer will not.</summary>
        private static bool IsTransient(Exception ex)
        {
            var api = ex as BcApiException;
            if (api != null)
            {
                var status = (int)api.Status;
                return status == 0 || status == 408 || status == 429 || status >= 500;
            }
            return ex is WebException || ex is IOException || ex is TimeoutException;
        }

        private static string FirstLine(Exception ex)
        {
            var text = ex.Message ?? ex.GetType().Name;
            var line = text.Split('\r', '\n')[0];
            return line.Length > 300 ? line.Substring(0, 300) : line;
        }
    }
}
