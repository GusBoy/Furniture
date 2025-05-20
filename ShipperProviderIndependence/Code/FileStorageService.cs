using BigCommerceAPI.Data;
using Newtonsoft.Json;
using ShipperProviderIndependence.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Caching;

namespace ShipperProviderIndependence
{
    /// <summary>
    /// Service for reading and writing JSON files in the App_Data directory.
    /// </summary>
    public class FileStorageService
    {
        private readonly string _appDataPath;
        private readonly ObjectCache _cache = MemoryCache.Default;

        private readonly JsonSerializerSettings _jsonSettings = new JsonSerializerSettings
        {
            Formatting = Formatting.Indented,
            NullValueHandling = NullValueHandling.Ignore
        };

        /// <summary>
        /// Initializes a new instance of the <see cref="FileStorageService"/> class.
        /// </summary>
        /// <param name="appDataPath">Physical path to the App_Data folder.</param>
        public FileStorageService(string appDataPath)
        {
            if (string.IsNullOrWhiteSpace(appDataPath))
                throw new ArgumentException("Path cannot be null or whitespace.", nameof(appDataPath));

            _appDataPath = appDataPath;


        }

        #region Products

        /// <summary>
        /// Reads the list of products for the specified user from a JSON file.
        /// </summary>
        /// <param name="currUser">Current BigCommerce signed request containing user info and context.</param>
        /// <returns>List of <see cref="ProductViewModel"/> instances, or an empty list if file not found.</returns>
        public List<ProductViewModel> ReadProducts(string storeId)
        {
            string sfile = $"Products-{storeId}.bin";

            if(_cache.Contains(sfile))
            {
                return _cache.Get(sfile) as List<ProductViewModel>;
            }


            var path = GetFilePath(sfile);

            if (!File.Exists(path))
                return new List<ProductViewModel>();

            var json = File.ReadAllText(path);

            var products = JsonConvert.DeserializeObject<List<ProductViewModel>>(json, _jsonSettings) ?? new List<ProductViewModel>();

            if (_cache.Contains(sfile))
            {
                _cache.Remove(sfile);
            }

            _cache.Add(sfile, products, DateTimeOffset.MaxValue);

            return products;
        }

        /// <summary>
        /// Writes the list of products for the specified user into a JSON file.
        /// </summary>
        /// <param name="currUser">Current BigCommerce signed request containing user info and context.</param>
        /// <param name="products">List of products to serialize.</param>
        public void WriteProducts(string storeId, List<ProductViewModel> products)
        {

            string sfile = $"Products-{storeId}.bin";
            var path = GetFilePath(sfile);
            WriteToFile(path, products);

            if( _cache.Contains(sfile))
            {
                _cache.Remove(sfile);
            }

            _cache.Add(sfile, products, DateTimeOffset.MaxValue);
        }

        #endregion

        #region Shipping Settings

        /// <summary>
        /// Reads shipping settings from file based on user email and store ID.
        /// </summary>
        /// <param name="settings">Shipping settings object containing UserEmail and StoreId.</param>
        /// <returns><see cref="ShippingAppSettingsBigCommerce"/> instance, or null if not found.</returns>
        public ShippingAppSettingsBigCommerce ReadShippingSettings(BCVerifiedSignedRequest currUser)
        {
            var sfile= $"Settings-{currUser.user.email}-{currUser.context}.bin";


            if (_cache.Contains(sfile))
            {
              return (ShippingAppSettingsBigCommerce)_cache.Get(sfile);
            }

            var path = GetFilePath(sfile);
            if (!File.Exists(path))
                return null;

            var json = File.ReadAllText(path);
            var settings = JsonConvert.DeserializeObject<ShippingAppSettingsBigCommerce>(json, _jsonSettings);

            if (_cache.Contains(sfile))
            {
                _cache.Remove(sfile);
            }

            _cache.Add(sfile, settings, DateTimeOffset.MaxValue);

            return settings;
        }

        /// <summary>
        /// Writes shipping settings into a JSON file.
        /// </summary>
        /// <param name="settings">Settings object to serialize.</param>
        public void WriteShippingSettings(ShippingAppSettingsBigCommerce settings)
        {
            string sfile = $"Settings-{settings.UserEmail}-{settings.StoreId}.bin";
            var path = GetFilePath(sfile);
            WriteToFile(path, settings);

            if (_cache.Contains(sfile))
            {
                _cache.Remove(sfile);
            }

        }

        /// <summary>
        /// Renames the existing shipping settings file by appending a UTC timestamp.
        /// </summary>
        /// <param name="settings">Settings object whose file should be renamed.</param>
        public void RenameShippingSettings(ShippingAppSettingsBigCommerce settings)
        {
            string sfile = $"Settings-{settings.UserEmail}-{settings.StoreId}.bin";

            if (_cache.Contains(sfile))
            {
                _cache.Remove(sfile);
            }

            var oldPath = GetFilePath(sfile);
            if (!File.Exists(oldPath))
                return;

            var timestamp = DateTime.UtcNow.ToString("yyyy-dd-MM-HH_mm_ss_zzz");
            var newPath = GetFilePath($"Settings-{settings.UserEmail}-{settings.StoreId}_{timestamp}.bin");
            File.Move(oldPath, newPath);
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Serializes the given data object to JSON and writes it to the specified file path.
        /// </summary>
        /// <typeparam name="T">Type of the object to serialize.</typeparam>
        /// <param name="path">Absolute file path where JSON will be written.</param>
        /// <param name="data">Data object to serialize.</param>
        private void WriteToFile<T>(string path, T data)
        {
            var json = JsonConvert.SerializeObject(data, _jsonSettings);
            File.WriteAllText(path, json);
        }

        /// <summary>
        /// Constructs an absolute file path within the App_Data directory.
        /// </summary>
        /// <param name="fileName">Name of the file (with extension).</param>
        /// <returns>Combined absolute path.</returns>
        private string GetFilePath(string fileName)
        {
            return Path.Combine(_appDataPath, fileName);
        }

        #endregion
    }
}
