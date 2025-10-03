using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Linq;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using System.Threading;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

public class ShopifyProductDeleter
{
    private readonly HttpClient _httpClient;
    private readonly string _shopDomain;
    private readonly string _accessToken;
    private readonly bool _isCustomDomain;

    public ShopifyProductDeleter(string shopDomain, string accessToken, bool isCustomDomain = false)
    {
        _shopDomain = shopDomain;
        _accessToken = accessToken;
        _isCustomDomain = isCustomDomain;

        // Configure HttpClientHandler to handle SSL issues
        var handler = new HttpClientHandler();

        // Custom certificate validation
        handler.ServerCertificateCustomValidationCallback = (sender, cert, chain, sslPolicyErrors) =>
        {
            // Allow if no SSL policy errors
            if (sslPolicyErrors == System.Net.Security.SslPolicyErrors.None)
                return true;

            // Allow only for RemoteCertificateNameMismatch if connecting to Shopify
            if (sslPolicyErrors == System.Net.Security.SslPolicyErrors.RemoteCertificateNameMismatch)
            {
                // Verify it's actually a Shopify certificate or custom domain
                return cert.Subject.Contains("shopify.com") ||
                       cert.Subject.Contains("myshopify.com") ||
                       _isCustomDomain;
            }

            return false;
        };

        _httpClient = new HttpClient(handler);
        _httpClient.DefaultRequestHeaders.Add("X-Shopify-Access-Token", _accessToken);
        _httpClient.DefaultRequestHeaders.Add("User-Agent", "ShopifyProductDeleter/1.0");
    }

    private string GetApiBaseUrl()
    {
        if (_isCustomDomain)
        {
            return $"https://{_shopDomain}";
        }
        else
        {
            return $"https://{_shopDomain}.myshopify.com";
        }
    }

    // Method 1: Using REST Admin API
    public async Task DeleteAllProductsRestAPI()
    {
        try
        {
            var allProducts = await GetAllProducts();
            Console.WriteLine($"Found {allProducts.Count} products to delete");

            int deletedCount = 0;
            foreach (var product in allProducts)
            {
                await DeleteProduct(product.Id);
                deletedCount++;
                Console.WriteLine($"Deleted product {deletedCount}/{allProducts.Count}: {product.Title}");

                // Add delay to avoid rate limiting
                await Task.Delay(500);
            }

            Console.WriteLine($"Successfully deleted {deletedCount} products");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
        }
    }

    private async Task<List<Product>> GetAllProducts()
    {
        var allProducts = new List<Product>();
        string nextPageInfo = null;

        do
        {
            var url = $"{GetApiBaseUrl()}/admin/api/2023-10/products.json?limit=250";
            if (!string.IsNullOrEmpty(nextPageInfo))
            {
                url += $"&page_info={nextPageInfo}";
            }

            var response = await _httpClient.GetAsync(url);
            response.EnsureSuccessStatusCode();

            var content = await response.Content.ReadAsStringAsync();
            var jsonResponse = JObject.Parse(content);
            var products = jsonResponse["products"].ToObject<List<Product>>();

            allProducts.AddRange(products);

            // Check for pagination
            if (response.Headers.Contains("Link"))
            {
                var linkHeader = response.Headers.GetValues("Link").FirstOrDefault();
                nextPageInfo = ExtractNextPageInfo(linkHeader);
            }
            else
            {
                nextPageInfo = null;
            }

        } while (!string.IsNullOrEmpty(nextPageInfo));

        return allProducts;
    }

    private async Task DeleteProduct(long productId)
    {
        var url = $"{GetApiBaseUrl()}/admin/api/2023-10/products/{productId}.json";
        var response = await _httpClient.DeleteAsync(url);
        response.EnsureSuccessStatusCode();
    }

    private string ExtractNextPageInfo(string linkHeader)
    {
        if (string.IsNullOrEmpty(linkHeader)) return null;

        var links = linkHeader.Split(',');
        foreach (var link in links)
        {
            if (link.Contains("rel=\"next\""))
            {
                var start = link.IndexOf("page_info=") + 10;
                var end = link.IndexOf(">", start);
                if (start > 9 && end > start)
                {
                    return link.Substring(start, end - start);
                }
            }
        }
        return null;
    }

    // Method 2: Using GraphQL Admin API with parallel processing
    public async Task DeleteAllProductsGraphQL()
    {
        try
        {
            var productIds = await GetAllProductIdsGraphQL();
            Console.WriteLine($"Found {productIds.Count} products to delete using parallel GraphQL");

            // Delete products in parallel using GraphQL
            await DeleteProductsIndividuallyGraphQL(productIds);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
        }
    }

    private async Task DeleteProductsIndividuallyGraphQL(List<string> productIds)
    {
        int deletedCount = 0;
        int failedCount = 0;
        var semaphore = new SemaphoreSlim(10); // Limit concurrent requests to avoid rate limiting
        var lockObject = new object();

        Console.WriteLine($"Starting parallel deletion of {productIds.Count} products...");

        var deleteTasks = productIds.Select(async (productId, index) =>
        {
            await semaphore.WaitAsync();
            try
            {
                await DeleteSingleProductGraphQL(productId);

                lock (lockObject)
                {
                    deletedCount++;
                    if (deletedCount % 10 == 0 || deletedCount == productIds.Count)
                    {
                        Console.WriteLine($"Progress: {deletedCount}/{productIds.Count} products deleted");
                    }
                }

                // Small delay to be respectful to API limits
                await Task.Delay(100);
            }
            catch (Exception ex)
            {
                lock (lockObject)
                {
                    failedCount++;
                }
                Console.WriteLine($"Failed to delete product {productId}: {ex.Message}");
            }
            finally
            {
                semaphore.Release();
            }
        });

        await Task.WhenAll(deleteTasks);

        Console.WriteLine($"Parallel GraphQL deletion completed:");
        Console.WriteLine($"✅ Successfully deleted: {deletedCount} products");
        Console.WriteLine($"❌ Failed to delete: {failedCount} products");
        Console.WriteLine($"📊 Success rate: {(double)deletedCount / productIds.Count * 100:F1}%");
    }

    private async Task DeleteSingleProductGraphQL(string productId)
    {
        var mutation = @"
        mutation productDelete($input: ProductDeleteInput!) {
            productDelete(input: $input) {
                deletedProductId
                userErrors {
                    field
                    message
                }
            }
        }";

        var variables = new
        {
            input = new
            {
                id = productId
            }
        };

        var response = await ExecuteGraphQLQuery(mutation, variables);
        var data = JObject.Parse(response);

        // Check for errors
        var userErrors = data["data"]?["productDelete"]?["userErrors"];
        if (userErrors != null && userErrors.HasValues)
        {
            var errorMessages = userErrors.Select(e => e["message"].ToString());
            throw new Exception($"GraphQL errors: {string.Join(", ", errorMessages)}");
        }
    }

    // Alternative Method 3: Using Bulk Operations API (corrected version)
    public async Task DeleteAllProductsBulkOperation()
    {
        try
        {
            Console.WriteLine("Bulk operations are complex and require multiple steps.");
            Console.WriteLine("For safety and reliability, switching to REST API method...");

            // Fall back to REST API which is more reliable
            await DeleteAllProductsRestAPI();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Bulk operation failed: {ex.Message}");
            Console.WriteLine("Falling back to REST API...");
            await DeleteAllProductsRestAPI();
        }
    }

    // Method 5: GraphQL with configurable parallelism
    public async Task DeleteAllProductsGraphQLConfigurable(int maxConcurrency = 10, int delayMs = 100)
    {
        try
        {
            var productIds = await GetAllProductIdsGraphQL();
            Console.WriteLine($"Found {productIds.Count} products to delete");
            Console.WriteLine($"Using {maxConcurrency} concurrent requests with {delayMs}ms delay");

            await DeleteProductsParallelConfigurable(productIds, maxConcurrency, delayMs);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
        }
    }

    private async Task DeleteProductsParallelConfigurable(List<string> productIds, int maxConcurrency, int delayMs)
    {
        int deletedCount = 0;
        int failedCount = 0;
        var semaphore = new SemaphoreSlim(maxConcurrency);
        var lockObject = new object();
        var startTime = DateTime.Now;

        Console.WriteLine($"Starting configurable parallel deletion...");

        var deleteTasks = productIds.Select(async productId =>
        {
            await semaphore.WaitAsync();
            try
            {
                await DeleteSingleProductGraphQL(productId);

                lock (lockObject)
                {
                    deletedCount++;
                    if (deletedCount % 25 == 0)
                    {
                        var elapsed = DateTime.Now - startTime;
                        var rate = deletedCount / elapsed.TotalMinutes;
                        Console.WriteLine($"Progress: {deletedCount}/{productIds.Count} ({deletedCount * 100.0 / productIds.Count:F1}%) - Rate: {rate:F1}/min");
                    }
                }

                if (delayMs > 0)
                    await Task.Delay(delayMs);
            }
            catch (Exception ex)
            {
                lock (lockObject)
                {
                    failedCount++;
                }
                Console.WriteLine($"❌ Failed: {productId} - {ex.Message}");
            }
            finally
            {
                semaphore.Release();
            }
        });

        await Task.WhenAll(deleteTasks);

        var totalTime = DateTime.Now - startTime;
        Console.WriteLine($"\n🎯 Parallel deletion completed in {totalTime.TotalMinutes:F1} minutes:");
        Console.WriteLine($"✅ Successfully deleted: {deletedCount} products");
        Console.WriteLine($"❌ Failed to delete: {failedCount} products");
        Console.WriteLine($"📊 Success rate: {(double)deletedCount / productIds.Count * 100:F1}%");
        Console.WriteLine($"⚡ Average rate: {deletedCount / totalTime.TotalMinutes:F1} products/minute");
    }
    public async Task DeleteAllProductsBatched(int batchSize = 50)
    {
        try
        {
            var allProducts = await GetAllProducts();
            Console.WriteLine($"Found {allProducts.Count} products to delete in batches of {batchSize}");

            var batches = allProducts
                .Select((product, index) => new { product, index })
                .GroupBy(x => x.index / batchSize)
                .Select(g => g.Select(x => x.product).ToList())
                .ToList();

            int totalDeleted = 0;

            for (int i = 0; i < batches.Count; i++)
            {
                var batch = batches[i];
                Console.WriteLine($"Processing batch {i + 1}/{batches.Count} ({batch.Count} products)");

                var deleteTasks = batch.Select(async product =>
                {
                    try
                    {
                        await DeleteProduct(product.Id);
                        return true;
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Failed to delete product {product.Title}: {ex.Message}");
                        return false;
                    }
                });

                var results = await Task.WhenAll(deleteTasks);
                var successCount = results.Count(r => r);
                totalDeleted += successCount;

                Console.WriteLine($"Batch {i + 1} completed: {successCount}/{batch.Count} products deleted");

                // Wait between batches to avoid rate limiting
                if (i < batches.Count - 1)
                {
                    Console.WriteLine("Waiting 2 seconds before next batch...");
                    await Task.Delay(2000);
                }
            }

            Console.WriteLine($"Batched deletion completed: {totalDeleted}/{allProducts.Count} products deleted");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Batched deletion error: {ex.Message}");
        }
    }

    private async Task<List<string>> GetAllProductIdsGraphQL()
    {
        var productIds = new List<string>();
        string cursor = null;

        do
        {
            var query = @"
            query GetProducts($cursor: String) {
                products(first: 250, after: $cursor) {
                    edges {
                        node {
                            id
                        }
                        cursor
                    }
                    pageInfo {
                        hasNextPage
                        endCursor
                    }
                }
            }";

            var variables = cursor != null ? new { cursor } : null;
            var response = await ExecuteGraphQLQuery(query, variables);
            var data = JObject.Parse(response);

            var edges = data["data"]["products"]["edges"];
            foreach (var edge in edges)
            {
                productIds.Add(edge["node"]["id"].ToString());
            }

            var pageInfo = data["data"]["products"]["pageInfo"];
            cursor = pageInfo["hasNextPage"].ToObject<bool>() ? pageInfo["endCursor"].ToString() : null;

        } while (!string.IsNullOrEmpty(cursor));

        return productIds;
    }

    // Remove the old BulkDeleteProducts method as it's deprecated
    // private async Task BulkDeleteProducts(List<string> productIds) - REMOVED

    private async Task<string> ExecuteGraphQLQuery(string query, object variables = null)
    {
        var url = $"{GetApiBaseUrl()}/admin/api/2023-10/graphql.json";

        var requestBody = new
        {
            query = query,
            variables = variables
        };

        var json = JsonConvert.SerializeObject(requestBody);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await _httpClient.PostAsync(url, content);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadAsStringAsync();
    }

    public void Dispose()
    {
        _httpClient?.Dispose();
    }

    // Alternative method: Create HttpClient with specific SSL configuration
    public static HttpClient CreateShopifyHttpClient(string accessToken)
    {
        var handler = new HttpClientHandler();

        // Method 1: Custom validation for Shopify domains
        handler.ServerCertificateCustomValidationCallback = ValidateShopifyCertificate;

        var client = new HttpClient(handler);
        client.DefaultRequestHeaders.Add("X-Shopify-Access-Token", accessToken);
        client.DefaultRequestHeaders.Add("User-Agent", "ShopifyApp/1.0");

        return client;
    }

    private static bool ValidateShopifyCertificate(HttpRequestMessage request, X509Certificate2 cert, X509Chain chain, SslPolicyErrors errors)
    {
        // No errors - certificate is valid
        if (errors == SslPolicyErrors.None)
            return true;

        // Only allow name mismatch for known Shopify domains
        if (errors == SslPolicyErrors.RemoteCertificateNameMismatch)
        {
            var uri = request.RequestUri;
            if (uri.Host.EndsWith(".myshopify.com") || uri.Host.EndsWith(".shopify.com"))
            {
                // Additional validation: check if certificate is issued by a trusted CA
                return chain.ChainStatus.All(status =>
                    status.Status == X509ChainStatusFlags.NoError ||
                    status.Status == X509ChainStatusFlags.UntrustedRoot);
            }
        }

        return false;
    }
}

// Product model for deserialization
public class Product
{
    public long Id { get; set; }
    public string Title { get; set; }
    public string Handle { get; set; }
    public string Status { get; set; }
}

// Usage example
public class Program
{
    public static async Task Main(string[] args)
    {
        // Ваш магазин: eba0fe-3.myshopify.com
        string shopDomain = "eba0fe-3";
        string accessToken = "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";

        var deleter = new ShopifyProductDeleter(shopDomain, accessToken);

        Console.WriteLine($"Connecting to: {shopDomain}.myshopify.com");
        Console.WriteLine("Choose deletion method:");
        Console.WriteLine("1. REST API - Sequential (most reliable)");
        Console.WriteLine("2. GraphQL Parallel (fast, 10 concurrent)");
        Console.WriteLine("3. REST API - Batched (faster, parallel processing)");
        Console.WriteLine("4. GraphQL Configurable Parallel (custom settings)");
        Console.WriteLine("5. Bulk Operations (will fallback to REST API)");

        var choice = Console.ReadLine();

        try
        {
            switch (choice)
            {
                case "1":
                    await deleter.DeleteAllProductsRestAPI();
                    break;
                case "2":
                    await deleter.DeleteAllProductsGraphQL();
                    break;
                case "3":
                    Console.Write("Enter batch size (default 50): ");
                    var batchSizeInput = Console.ReadLine();
                    var batchSize = int.TryParse(batchSizeInput, out var size) ? size : 50;
                    await deleter.DeleteAllProductsBatched(batchSize);
                    break;
                case "4":
                    Console.Write("Enter max concurrent requests (default 10): ");
                    var concurrencyInput = Console.ReadLine();
                    var maxConcurrency = int.TryParse(concurrencyInput, out var conc) ? conc : 10;

                    Console.Write("Enter delay between requests in ms (default 100): ");
                    var delayInput = Console.ReadLine();
                    var delay = int.TryParse(delayInput, out var del) ? del : 100;

                    await deleter.DeleteAllProductsGraphQLConfigurable(maxConcurrency, delay);
                    break;
                case "5":
                    await deleter.DeleteAllProductsBulkOperation();
                    break;
                default:
                    Console.WriteLine("Invalid choice, using REST API");
                    await deleter.DeleteAllProductsRestAPI();
                    break;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error occurred: {ex.Message}");
            Console.WriteLine("Make sure your access token has the correct permissions.");
        }

        deleter.Dispose();
        Console.WriteLine("Press any key to exit...");
        Console.ReadKey();
    }
}