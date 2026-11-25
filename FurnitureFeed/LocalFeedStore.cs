using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace FurnitureFeed
{
    /// <summary>A folder on disk as the store's filter folder: for checks and for building the files by hand (parity run).</summary>
    public class LocalFeedStore : IFeedStore
    {
        private readonly string root;

        public LocalFeedStore(string root)
        {
            this.root = root;
            Directory.CreateDirectory(root);
        }

        public string Root { get { return root; } }

        private string Full(string path)
        {
            var full = Path.GetFullPath(Path.Combine(root, path.Replace('/', Path.DirectorySeparatorChar)));
            if (!full.StartsWith(Path.GetFullPath(root), StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("Path leaves the store folder: " + path);
            return full;
        }

        public void Write(string path, string content)
        {
            WriteBytes(path, new UTF8Encoding(false).GetBytes(content), null);
        }

        /// <summary>The content type has no meaning on disk.</summary>
        public void WriteBytes(string path, byte[] content, string contentType)
        {
            var full = Full(path);
            Directory.CreateDirectory(Path.GetDirectoryName(full));
            // write beside, then replace: a reader never sees half a file
            var temp = full + ".tmp";
            File.WriteAllBytes(temp, content);
            if (File.Exists(full)) File.Delete(full);
            File.Move(temp, full);
        }

        /// <summary>The file's bytes as stored, or null when there is no such file (checks).</summary>
        public byte[] ReadBytes(string path)
        {
            var full = Full(path);
            return File.Exists(full) ? File.ReadAllBytes(full) : null;
        }

        public string Read(string path)
        {
            var full = Full(path);
            return File.Exists(full) ? File.ReadAllText(full, Encoding.UTF8) : null;
        }

        public IList<string> ListFolders(string path)
        {
            var full = Full(path);
            return Directory.Exists(full) ? Directory.GetDirectories(full).Select(Path.GetFileName).ToList() : new List<string>();
        }

        public void DeleteFolder(string path)
        {
            var full = Full(path);
            if (Directory.Exists(full)) Directory.Delete(full, true);
        }
    }
}
