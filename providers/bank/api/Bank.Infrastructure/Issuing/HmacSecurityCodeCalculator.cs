using System.Buffers.Binary;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Bank.Application.Issuing;
using Microsoft.Extensions.Options;

namespace Bank.Infrastructure.Issuing;

// A keyed hash of PAN and expiry cut to 3 digits, like a card verification key.
internal sealed class HmacSecurityCodeCalculator(IOptions<IssuingKeysOptions> options) : ISecurityCodeCalculator
{
    private readonly byte[] _key = Encoding.UTF8.GetBytes(options.Value.SecurityCodeKey);

    public string Calculate(string pan, int expiryMonth, int expiryYear)
    {
        var input = string.Create(CultureInfo.InvariantCulture, $"{pan}{expiryMonth:D2}{expiryYear % 100:D2}");
        var hash = HMACSHA256.HashData(_key, Encoding.ASCII.GetBytes(input));
        var code = BinaryPrimitives.ReadUInt32BigEndian(hash) % 1000;

        return code.ToString("D3", CultureInfo.InvariantCulture);
    }
}
