using System;
using System.Collections.Generic;

namespace FurnitureFeed
{
    /// <summary>The catalog read fails for good (after the source's own retries): the caller marks the category as not collected.</summary>
    public class CatalogReadException : Exception
    {
        public CatalogReadException(string message) : base(message) { }
        public CatalogReadException(string message, Exception inner) : base(message, inner) { }
    }

    /// <summary>Read side: the store's admin catalog. Implemented over the REST Admin API in FurnitureService.</summary>
    public interface ICatalogSource
    {
        /// <summary>Visible categories (parent id, name, page address).</summary>
        IList<CatalogCategory> GetCategories();

        IList<CatalogBrand> GetBrands();

        /// <summary>
        /// Ids of the products that are on some sales channel, or null when the store cannot say (then nothing is left out). A product
        /// on no channel is on no storefront: the shop's own search never returns it, so it would be a filter result without a card.
        /// </summary>
        ISet<int> GetSellableProductIds();

        /// <summary>Visible products attached directly to the category (not its subcategories), all pages.</summary>
        /// <exception cref="CatalogReadException">A page kept failing after the retries.</exception>
        IList<CatalogProduct> GetProducts(int categoryId);
    }

    /// <summary>
    /// Write side: files under the store's filter folder (".../content/OrangeFilters/"), paths relative to it with "/" separators.
    /// Implemented over WebDAV (FurnitureService) and over a local folder (checks).
    /// </summary>
    public interface IFeedStore
    {
        /// <summary>Creates or replaces a file (and its folders). Throws when the file was not stored.</summary>
        void Write(string path, string content);

        /// <summary>
        /// Creates or replaces a file with exactly these bytes (no re-encoding, no BOM), sent with this content type. Throws when the file
        /// was not stored.
        /// </summary>
        void WriteBytes(string path, byte[] content, string contentType);

        /// <summary>The file's text, or null when there is no such file.</summary>
        string Read(string path);

        /// <summary>Names of the folders directly under <paramref name="path"/> (empty when it does not exist).</summary>
        IList<string> ListFolders(string path);

        /// <summary>Deletes a folder with everything in it; no error when it does not exist.</summary>
        void DeleteFolder(string path);
    }
}
