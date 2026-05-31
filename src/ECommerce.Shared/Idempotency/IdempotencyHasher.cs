using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace ECommerce.Shared.Idempotency;

public static class IdempotencyHasher
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public static string Hash<TRequest>(TRequest request)
    {
        var json = JsonSerializer.Serialize(request, SerializerOptions);
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(json));

        return Convert.ToHexString(hash);
    }
}
