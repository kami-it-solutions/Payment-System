using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Psp.Application.Merchants;

namespace Psp.Infrastructure.Merchants;

internal sealed class HmacApiKeyHasher(IOptions<ApiKeyOptions> options) : IApiKeyHasher
{
    private readonly byte[] _key = Encoding.UTF8.GetBytes(options.Value.HashKey);

    public byte[] Hash(string secret) => HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes(secret));
}
