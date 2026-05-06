namespace OrderProcessingService.Infrastructure.Caching
{
    public static class CacheKeys
    {
        public const string AllProducts = "products:all";
        public static string Product(string id) => $"products:{id}";
    }
}
