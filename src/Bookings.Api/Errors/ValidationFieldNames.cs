using System.Text.Json;

namespace Bookings.Api.Errors;

internal static class ValidationFieldNames
{
    public static string Normalize(string propertyName)
    {
        return propertyName switch
        {
            "CustomerName" => "customer.name",
            "CustomerEmail" => "customer.email",

            "" or "$" => "body",

            _ => string.Join(
                ".",
                propertyName
                    .TrimStart('$', '.')
                    .Split('.')
                    .Select(JsonNamingPolicy.CamelCase.ConvertName))
        };
    }
}