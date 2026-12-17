using System;
using System.IO;
using System.Linq;
using System.Threading;
using FurnitureService.Checks;
using Newtonsoft.Json.Linq;

// Usage: FilterSandbox <out-dir>. Writes <out-dir>/endpoints.json, then copies the received WebDAV files to <out-dir>/dav/
// every second until stopped. Test data only; the DAV user and password are the stub's own constants.
var outDir = Path.GetFullPath(args.Length > 0 ? args[0] : "out");
Directory.CreateDirectory(outDir);

using var rest = new RestStub();
using var dav = new DavStub();

rest.Categories = new JArray
{
    RestStub.Category(1, null, "Bedroom", "/bedroom/", sortOrder: 1),
    RestStub.Category(2, 1, "Beds", "/bedroom/beds/", sortOrder: 1),
    RestStub.Category(3, 1, "Dressers", "/bedroom/dressers/", sortOrder: 2),
    RestStub.Category(4, null, "Living Room", "/living-room/", sortOrder: 2),
    RestStub.Category(5, 4, "Sofas", "/living-room/sofas/", sortOrder: 1),
};
rest.Brands = new JArray
{
    new JObject { ["id"] = 10, ["name"] = "Oakline" },
    new JObject { ["id"] = 11, ["name"] = "Softhaus" },
};

JObject Item(int id, string name, string sku, int category, int brand, decimal price, string color, string size)
{
    var p = RestStub.Product(id, name, sku, new[] { category });
    p["brand_id"] = brand;
    p["price"] = price;
    p["custom_fields"] = new JArray { new JObject { ["id"] = id * 10, ["name"] = "Color", ["value"] = color } };
    p["options"] = new JArray
    {
        new JObject
        {
            ["id"] = id * 10 + 1, ["product_id"] = id, ["name"] = "Size", ["display_name"] = "Size", ["type"] = "dropdown",
            ["option_values"] = new JArray { new JObject { ["id"] = id * 100, ["label"] = size } },
        },
    };
    return p;
}

rest.Products[2] = new JArray
{
    Item(101, "Harbor Bed", "HB-01", 2, 10, 899m, "Walnut", "Queen"),
    Item(102, "Linden Bed", "LB-02", 2, 11, 1199m, "White", "King"),
    Item(103, "Cove Bed", "CB-03", 2, 10, 649m, "Grey", "Full"),
};
rest.Products[3] = new JArray
{
    Item(201, "Ridge Dresser", "RD-01", 3, 10, 499m, "Walnut", "6 drawer"),
    Item(202, "Bay Dresser", "BD-02", 3, 11, 579m, "White", "8 drawer"),
};
rest.Products[5] = new JArray
{
    Item(301, "Dune Sofa", "DS-01", 5, 11, 1299m, "Sand", "3 seat"),
    Item(302, "Mesa Sofa", "MS-02", 5, 11, 1499m, "Grey", "4 seat"),
};
// A parent category holds its children's products too, as in a store.
rest.Products[1] = new JArray(rest.Products[2].Concat(rest.Products[3]));
rest.Products[4] = new JArray(rest.Products[5]);
rest.ChannelAssignments = new JArray(new[] { 101, 102, 103, 201, 202, 301, 302 }.Select(id => new JObject { ["product_id"] = id, ["channel_id"] = 1 }));

var davRoot = dav.BaseUrl.Substring(0, dav.BaseUrl.TrimEnd('/').LastIndexOf('/') + 1); // .../dav/content/
File.WriteAllText(Path.Combine(outDir, "endpoints.json"), new JObject
{
    ["restBaseUrl"] = rest.BaseUrl,
    ["webDavPath"] = davRoot,
    ["webDavUser"] = DavStub.User,
    ["webDavPassword"] = DavStub.Password,
}.ToString());
Console.WriteLine("REST " + rest.BaseUrl);
Console.WriteLine("DAV  " + dav.BaseUrl);

var davOut = outDir; // the stub keys files by their full path: /dav/content/OrangeFilters/...
using var stop = new ManualResetEventSlim();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; stop.Set(); };
AppDomain.CurrentDomain.ProcessExit += (_, _) => stop.Set();
while (!stop.Wait(1000))
{
    (string Key, byte[] Value)[] files;
    try { files = dav.Files.Select(f => (f.Key, f.Value)).ToArray(); }
    catch (InvalidOperationException) { continue; } // a PUT came in while copying; next second
    {
        foreach (var (path, body) in files)
        {
            var target = Path.Combine(davOut, path.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            File.WriteAllBytes(target, body);
        }
    }

    File.WriteAllLines(Path.Combine(outDir, "rest-requests.log"), rest.Requests.ToArray());
    File.WriteAllLines(Path.Combine(outDir, "rest-writes.log"), rest.Writes.ToArray());
}
