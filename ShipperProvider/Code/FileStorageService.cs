using BigCommerceAPI.Data;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Caching;

namespace ShipperProvider
{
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
        public List<string> ReadProducts(string sfile)
        {
            
            if (_cache.Contains(sfile))
            {
                return _cache.Get(sfile) as List<string>;
            }


            var path = GetFilePath(sfile);

            if (!File.Exists(path))
                return new List<string>();

            var content = File.ReadAllText(path);

            List<string> zips = new List<string>();
            if (!string.IsNullOrEmpty(content))
            {
                string[] lines = content.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                zips.AddRange(lines);
            }


            if (_cache.Contains(sfile))
            {
                _cache.Remove(sfile);
            }

            _cache.Add(sfile, zips, DateTimeOffset.MaxValue);

            return zips;
        }

        

        #endregion

        #region Helpers

        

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