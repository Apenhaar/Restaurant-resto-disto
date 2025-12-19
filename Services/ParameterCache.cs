using System.Collections.Generic;
using System.Linq;
using Restaurant.Data;

namespace Restaurant
{
    public static class ParameterCache
    {
        private static Dictionary<string, string> _values = new();

        public static IReadOnlyDictionary<string, string> Values => _values;

        public static void Reload(RestaurantContext context)
        {
            var all = context.Parameters
                .AsEnumerable()
                .Where(p => !string.IsNullOrEmpty(p.Naam))
                .ToDictionary(p => p.Naam!, p => p.Waarde ?? string.Empty, System.StringComparer.OrdinalIgnoreCase);

            _values = new Dictionary<string, string>(all, System.StringComparer.OrdinalIgnoreCase);
        }

        public static string? Get(string name)
        {
            if (name == null) return null;
            return _values.TryGetValue(name, out var v) ? v : null;
        }
    }
}