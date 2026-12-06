using System.Security.Cryptography;
using System.Text;
using Bank.Application.Issuing;
using Microsoft.Extensions.Options;

namespace Bank.Infrastructure.Issuing;

internal sealed class HmacPanHasher(IOptions<IssuingKeysOptions> options) : IPanHasher
{
    private readonly byte[] _key = Encoding.UTF8.GetBytes(options.Value.PanHashKey);

    public byte[] Hash(string pan) => HMACSHA256.HashData(_key, Encoding.ASCII.GetBytes(pan));
}
