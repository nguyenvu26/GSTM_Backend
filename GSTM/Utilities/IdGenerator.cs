using GSTM.Constants;
using GSTM.Data;
using Microsoft.EntityFrameworkCore;

namespace GSTM.Utilities
{
    public class IdGenerator
    {
        private readonly ApplicationDbContext _context;

        public IdGenerator(ApplicationDbContext context)
        {
            _context = context;
        }

        public string GenerateId<T>(string prefix) where T : class
        {
            var count = _context.Set<T>().Count() + 1;
            return $"{prefix}_{count:D8}";
        }

        public async Task<string> GenerateIdAsync<T>(string prefix, string idPropertyName) where T : class
        {
            var lastId = await _context.Set<T>()
                .OrderByDescending(e => EF.Property<string>(e, idPropertyName))
                .Select(e => EF.Property<string>(e, idPropertyName))
                .FirstOrDefaultAsync();

            return CreateNewIdFromPrefix(prefix, lastId);
        }

        public string CreateNewIdFromPrefix(string prefix, string? lastId)
        {
            if (string.IsNullOrEmpty(lastId) || !lastId.StartsWith(prefix))
            {
                return $"{prefix}_00000001";
            }

            string numberPart = lastId.Substring(prefix.Length + 1);
            if (!long.TryParse(numberPart, out long number))
            {
                throw new InvalidOperationException($"Invalid ID format for lastId: {lastId}");
            }

            number++;
            string newNumberPart = number.ToString("D8");

            return $"{prefix}_{newNumberPart}";
        }
    }
}