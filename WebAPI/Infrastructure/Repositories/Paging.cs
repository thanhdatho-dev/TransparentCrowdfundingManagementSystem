namespace Infrastructure.Repositories
{
    /// <summary>Shared paging clamp used by the read repositories.</summary>
    internal static class Paging
    {
        public static (int Page, int Size) Normalize(int page, int pageSize)
        {
            var p = page < 1 ? 1 : page;
            var size = pageSize is < 1 or > 100 ? 20 : pageSize;
            return (p, size);
        }
    }
}
