using System.Globalization;
using GenericApi.Application.Exceptions;
using GenericApi.Application.Metadata;
using GenericApi.Domain.Common;

namespace GenericApi.Application.Querying;

/// <summary>
/// Turns a query string into <see cref="QueryOptions"/>, checked against the entity's metadata:
/// <c>?page=2&amp;pageSize=50&amp;sort=-price,name&amp;search=tea&amp;price.gte=10&amp;categoryId.in=1,2</c>
/// </summary>
public static class QueryOptionsParser
{
    private static readonly Dictionary<string, FilterOperator> Operators = new(StringComparer.OrdinalIgnoreCase)
    {
        ["eq"] = FilterOperator.Eq,
        ["ne"] = FilterOperator.Ne,
        ["gt"] = FilterOperator.Gt,
        ["gte"] = FilterOperator.Gte,
        ["lt"] = FilterOperator.Lt,
        ["lte"] = FilterOperator.Lte,
        ["contains"] = FilterOperator.Contains,
        ["startsWith"] = FilterOperator.StartsWith,
        ["endsWith"] = FilterOperator.EndsWith,
        ["in"] = FilterOperator.In,
    };

    public static QueryOptions Parse(EntityMetadata meta, IEnumerable<KeyValuePair<string, string?>> query)
    {
        var options = new QueryOptions { PageSize = meta.DefaultPageSize };
        var errors = new ValidationErrors();
        var sorted = false;

        foreach (var (key, raw) in query)
        {
            var value = raw ?? string.Empty;
            switch (key.ToLowerInvariant())
            {
                case "page":
                    if (int.TryParse(value, out var page) && page >= 1) options.Page = page;
                    else errors.Add("page", "Must be an integer of 1 or more.");
                    break;

                case "pagesize":
                    if (int.TryParse(value, out var size) && size is >= 1 and <= EntityMetadata.MaxPageSize) options.PageSize = size;
                    else errors.Add("pageSize", $"Must be an integer from 1 to {EntityMetadata.MaxPageSize}.");
                    break;

                case "search":
                    if (!meta.Fields.Any(f => f.IsSearchable))
                        errors.Add("search", $"{meta.Name} has no searchable fields.");
                    else if (!string.IsNullOrWhiteSpace(value))
                        options.Search = value.Trim();
                    break;

                case "sort":
                    sorted = true;
                    ParseSort(meta, value, options, errors);
                    break;

                default:
                    ParseFilter(meta, key, value, options, errors);
                    break;
            }
        }

        if (!sorted && meta.DefaultSort is not null)
            ParseSort(meta, meta.DefaultSort, options, errors);

        errors.ThrowIfAny();
        return options;
    }

    private static void ParseSort(EntityMetadata meta, string value, QueryOptions options, ValidationErrors errors)
    {
        foreach (var part in value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var descending = part.StartsWith('-');
            var name = part.TrimStart('-', '+');
            var field = meta.Find(name);

            if (field is { IsSortable: true } && field.In.HasFlag(ApiIn.Response))
                options.Sorts.Add(new SortClause(field, descending));
            else
                errors.Add("sort", $"Cannot sort by '{name}'. Sortable fields: {Names(meta, f => f.IsSortable)}.");
        }
    }

    private static void ParseFilter(EntityMetadata meta, string key, string value, QueryOptions options, ValidationErrors errors)
    {
        var name = key;
        var op = FilterOperator.Eq;

        var dot = key.LastIndexOf('.');
        if (dot > 0)
        {
            name = key[..dot];
            if (!Operators.TryGetValue(key[(dot + 1)..], out op))
            {
                errors.Add(key, $"Unknown operator. Use one of: {string.Join(", ", Operators.Keys)}.");
                return;
            }
        }

        var field = meta.Find(name);
        if (field is not { IsFilterable: true } || !field.In.HasFlag(ApiIn.Response))
        {
            errors.Add(key, $"Unknown filter. Filterable fields: {Names(meta, f => f.IsFilterable)}.");
            return;
        }

        var type = field.UnderlyingType;
        var isText = op is FilterOperator.Contains or FilterOperator.StartsWith or FilterOperator.EndsWith;
        var isRange = op is FilterOperator.Gt or FilterOperator.Gte or FilterOperator.Lt or FilterOperator.Lte;

        if (isText && type != typeof(string))
        {
            errors.Add(key, $"'{key[(dot + 1)..]}' only works on string fields.");
            return;
        }

        if (isRange && (type == typeof(string) || type == typeof(bool) || type == typeof(Guid) || type.IsEnum))
        {
            errors.Add(key, $"'{key[(dot + 1)..]}' only works on number and date fields.");
            return;
        }

        if (op == FilterOperator.In)
        {
            var parts = value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var array = Array.CreateInstance(field.Type, parts.Length);
            for (var i = 0; i < parts.Length; i++)
            {
                if (!TryConvert(parts[i], type, out var item))
                {
                    errors.Add(key, $"'{parts[i]}' is not valid. Expected {field.TypeName}.");
                    return;
                }

                array.SetValue(item, i);
            }

            options.Filters.Add(new FilterClause(field, op, array));
            return;
        }

        if (TryConvert(value, type, out var converted))
            options.Filters.Add(new FilterClause(field, op, converted));
        else
            errors.Add(key, $"'{value}' is not valid. Expected {field.TypeName}.");
    }

    private static string Names(EntityMetadata meta, Func<FieldMetadata, bool> predicate)
    {
        var names = meta.FieldsIn(ApiIn.Response).Where(predicate).Select(f => f.JsonName).ToArray();
        return names.Length == 0 ? "none" : string.Join(", ", names);
    }

    private static bool TryConvert(string text, Type type, out object value)
    {
        var culture = CultureInfo.InvariantCulture;
        try
        {
            if (type == typeof(string)) value = text;
            else if (type.IsEnum)
            {
                // Names only: "1" would otherwise parse as an (maybe undefined) numeric value.
                if (!Enum.TryParse(type, text, ignoreCase: true, out var parsed) || !Enum.IsDefined(type, parsed!) || char.IsAsciiDigit(text[0]))
                {
                    value = null!;
                    return false;
                }

                value = parsed!;
            }
            else if (type == typeof(Guid)) value = Guid.Parse(text);
            else if (type == typeof(DateTime)) value = DateTime.Parse(text, culture, DateTimeStyles.RoundtripKind);
            else if (type == typeof(DateTimeOffset)) value = DateTimeOffset.Parse(text, culture);
            else if (type == typeof(DateOnly)) value = DateOnly.Parse(text, culture);
            else if (type == typeof(TimeOnly)) value = TimeOnly.Parse(text, culture);
            else if (type == typeof(TimeSpan)) value = TimeSpan.Parse(text, culture);
            else value = Convert.ChangeType(text, type, culture);
            return true;
        }
        catch (Exception ex) when (ex is FormatException or InvalidCastException or OverflowException or ArgumentException)
        {
            value = null!;
            return false;
        }
    }
}
