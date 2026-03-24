using System.Globalization;
using System.Text.Json;

namespace UnifiedPlatform.Common.Services
{
    /// <summary>
    /// Evaluates AG Grid filter models against collections of data.
    /// </summary>
    public static class AgGridFilterEvaluator
    {
        /// <summary>
        /// Applies AG Grid filters to a collection of items.
        /// </summary>
        /// <typeparam name="T">The type of items being filtered</typeparam>
        /// <param name="data">The items to filter</param>
        /// <param name="filterModel">The AG Grid filter model (nullable)</param>
        /// <param name="columnAccessors">Dictionary mapping column field names to accessor functions</param>
        /// <returns>Filtered list where all items pass all filters</returns>
        public static List<T> ApplyFilters<T>(
            List<T> data,
            Dictionary<string, JsonElement>? filterModel,
            Dictionary<string, Func<T, object?>> columnAccessors)
        {
            if (filterModel == null || filterModel.Count == 0)
                return data;

            return data.Where(item => PassesAllFilters(item, filterModel, columnAccessors)).ToList();
        }

        /// <summary>
        /// Checks if an item passes all filters (AND logic).
        /// </summary>
        private static bool PassesAllFilters<T>(
            T item,
            Dictionary<string, JsonElement> filterModel,
            Dictionary<string, Func<T, object?>> columnAccessors)
        {
            foreach (var (columnName, filterSpec) in filterModel)
            {
                if (!columnAccessors.TryGetValue(columnName, out var accessor))
                    continue;

                var value = accessor(item);

                if (!PassesFilter(value, filterSpec))
                    return false;
            }

            return true;
        }

        /// <summary>
        /// Checks if a value passes a single filter specification.
        /// </summary>
        private static bool PassesFilter(object? value, JsonElement filterSpec)
        {
            try
            {
                if (filterSpec.TryGetProperty("operator", out _)
                    && filterSpec.TryGetProperty("conditions", out var conditions)
                    && conditions.ValueKind == JsonValueKind.Array)
                {
                    return PassesCombinedConditionsFilter(value, filterSpec, conditions);
                }

                if (filterSpec.TryGetProperty("operator", out _)
                    && filterSpec.TryGetProperty("condition1", out var condition1)
                    && filterSpec.TryGetProperty("condition2", out var condition2))
                {
                    return PassesCombinedFilter(value, filterSpec, condition1, condition2);
                }

                var filterType = filterSpec.TryGetProperty("filterType", out var ftElement)
                    ? ftElement.GetString()
                    : null;

                return filterType switch
                {
                    "text" => PassesTextFilter(value, filterSpec),
                    "number" => PassesNumberFilter(value, filterSpec),
                    "date" => PassesDateFilter(value, filterSpec),
                    "set" => PassesSetFilter(value, filterSpec),
                    _ => true // Unknown filter type, pass through
                };
            }
            catch
            {
                return true; // If filter evaluation fails, pass through
            }
        }

        /// <summary>
        /// Evaluates text filters.
        /// </summary>
        private static bool PassesTextFilter(object? value, JsonElement filterSpec)
        {
            var type = filterSpec.TryGetProperty("type", out var typeElement)
                ? typeElement.GetString()
                : null;

            var stringValue = value?.ToString() ?? "";
            if (type == "blank")
                return string.IsNullOrWhiteSpace(stringValue);

            if (type == "notBlank")
                return !string.IsNullOrWhiteSpace(stringValue);

            if (string.IsNullOrWhiteSpace(stringValue))
                return false;

            var filter = filterSpec.TryGetProperty("filter", out var filterElement)
                ? filterElement.GetString() ?? ""
                : "";

            return type switch
            {
                "contains" => stringValue.Contains(filter, StringComparison.OrdinalIgnoreCase),
                "equals" => stringValue.Equals(filter, StringComparison.OrdinalIgnoreCase),
                "notEqual" => !stringValue.Equals(filter, StringComparison.OrdinalIgnoreCase),
                "startsWith" => stringValue.StartsWith(filter, StringComparison.OrdinalIgnoreCase),
                "endsWith" => stringValue.EndsWith(filter, StringComparison.OrdinalIgnoreCase),
                "notContains" => !stringValue.Contains(filter, StringComparison.OrdinalIgnoreCase),
                _ => true
            };
        }

        /// <summary>
        /// Evaluates number filters.
        /// </summary>
        private static bool PassesNumberFilter(object? value, JsonElement filterSpec)
        {
            var type = filterSpec.TryGetProperty("type", out var typeElement)
                ? typeElement.GetString()
                : null;

            var rawValue = value?.ToString();
            if (type == "blank")
                return string.IsNullOrWhiteSpace(rawValue);

            if (type == "notBlank")
                return !string.IsNullOrWhiteSpace(rawValue);

            if (string.IsNullOrWhiteSpace(rawValue))
                return false;

            if (!decimal.TryParse(rawValue, NumberStyles.Number, CultureInfo.InvariantCulture, out var decimalValue) &&
                !decimal.TryParse(rawValue, out decimalValue))
                return false;

            decimal filterValue = 0;
            decimal filterToValue = 0;
            var hasFilterValue = filterSpec.TryGetProperty("filter", out var filterElement) &&
                TryParseDecimalFilterValue(filterElement, out filterValue);
            var hasFilterToValue = filterSpec.TryGetProperty("filterTo", out var filterToElement) &&
                TryParseDecimalFilterValue(filterToElement, out filterToValue);

            return type switch
            {
                "equals" => hasFilterValue && decimalValue == filterValue,
                "notEqual" => hasFilterValue && decimalValue != filterValue,
                "greaterThan" => hasFilterValue && decimalValue > filterValue,
                "greaterThanOrEqual" => hasFilterValue && decimalValue >= filterValue,
                "lessThan" => hasFilterValue && decimalValue < filterValue,
                "lessThanOrEqual" => hasFilterValue && decimalValue <= filterValue,
                "inRange" => hasFilterValue && hasFilterToValue && decimalValue >= filterValue && decimalValue <= filterToValue,
                _ => true
            };
        }

        /// <summary>
        /// Evaluates date filters.
        /// </summary>
        private static bool PassesDateFilter(object? value, JsonElement filterSpec)
        {
            var type = filterSpec.TryGetProperty("type", out var typeElement)
                ? typeElement.GetString()
                : null;

            if (type == "blank")
                return value == null || string.IsNullOrWhiteSpace(value.ToString());

            if (type == "notBlank")
                return value != null && !string.IsNullOrWhiteSpace(value.ToString());

            if (value == null)
                return false;

            DateOnly dateValue;
            if (value is DateOnly d)
            {
                dateValue = d;
            }
            else if (DateTime.TryParse(value.ToString(), out var dt))
            {
                dateValue = DateOnly.FromDateTime(dt);
            }
            else
            {
                return false;
            }

            var dateFrom = filterSpec.TryGetProperty("dateFrom", out var dateFromElement)
                ? dateFromElement.GetString()
                : null;

            var dateTo = filterSpec.TryGetProperty("dateTo", out var dateToElement)
                ? dateToElement.GetString()
                : null;

            return type switch
            {
                "equals" => TryParseDate(dateFrom) == dateValue,
                "notEqual" => TryParseDate(dateFrom) != dateValue,
                "greaterThan" => dateValue > TryParseDate(dateFrom),
                "greaterThanOrEqual" => dateValue >= TryParseDate(dateFrom),
                "lessThan" => dateValue < TryParseDate(dateFrom),
                "lessThanOrEqual" => dateValue <= TryParseDate(dateFrom),
                "inRange" => dateValue >= TryParseDate(dateFrom) && dateValue <= TryParseDate(dateTo),
                _ => true
            };
        }

        /// <summary>
        /// Evaluates set filters.
        /// </summary>
        private static bool PassesSetFilter(object? value, JsonElement filterSpec)
        {
            if (value == null)
                return false;

            if (!filterSpec.TryGetProperty("values", out var valuesElement) ||
                valuesElement.ValueKind != JsonValueKind.Array)
                return true;

            var stringValue = value.ToString() ?? "";

            foreach (var item in valuesElement.EnumerateArray())
            {
                if (item.GetString() == stringValue)
                    return true;
            }

            return false;
        }

        private static bool PassesCombinedFilter(object? value, JsonElement filterSpec, JsonElement condition1, JsonElement condition2)
        {
            var firstCondition = PassesFilter(value, condition1);
            var secondCondition = PassesFilter(value, condition2);
            var filterOperator = filterSpec.TryGetProperty("operator", out var operatorElement)
                ? operatorElement.GetString()
                : "AND";

            return string.Equals(filterOperator, "OR", StringComparison.OrdinalIgnoreCase)
                ? firstCondition || secondCondition
                : firstCondition && secondCondition;
        }

        private static bool PassesCombinedConditionsFilter(object? value, JsonElement filterSpec, JsonElement conditions)
        {
            var filterOperator = filterSpec.TryGetProperty("operator", out var operatorElement)
                ? operatorElement.GetString()
                : "AND";
            var conditionResults = conditions.EnumerateArray()
                .Select(condition => PassesFilter(value, condition))
                .ToList();

            if (conditionResults.Count == 0)
                return true;

            return string.Equals(filterOperator, "OR", StringComparison.OrdinalIgnoreCase)
                ? conditionResults.Any(result => result)
                : conditionResults.All(result => result);
        }

        private static bool TryParseDecimalFilterValue(JsonElement valueElement, out decimal value)
        {
            value = 0;

            if (valueElement.ValueKind == JsonValueKind.Number)
            {
                return valueElement.TryGetDecimal(out value);
            }

            if (valueElement.ValueKind == JsonValueKind.String)
            {
                var rawValue = valueElement.GetString();
                return decimal.TryParse(rawValue, NumberStyles.Number, CultureInfo.InvariantCulture, out value) ||
                    decimal.TryParse(rawValue, out value);
            }

            return false;
        }

        /// <summary>
        /// Tries to parse a date string, returning a default value if it fails.
        /// </summary>
        private static DateOnly TryParseDate(string? dateString)
        {
            if (string.IsNullOrWhiteSpace(dateString))
                return DateOnly.MinValue;

            if (DateOnly.TryParse(dateString, out var date))
                return date;

            return DateOnly.MinValue;
        }
    }
}
