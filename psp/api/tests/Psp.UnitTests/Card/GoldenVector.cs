namespace Psp.UnitTests.Card;

// The same vector is checked by the Bank's verifier in Bank.UnitTests PspSignatureTests.
internal static class GoldenVector
{
    public const string Secret = "golden-vector-secret-0123456789-abcdefghijklmnopqrstuvwxyz-ABCDEFGH";
    public const string KeyId = "psp-key-1";
    public const long Created = 1796725000;
    public const string Path = "/api/psp/payment-requests";

    public const string Body =
        """{"merchantId":"384000000000001","amount":"60.00","currency":"RSD","stan":"000042","pspTimestamp":"2026-12-08T10:15:30.123456+00:00","merchantDisplayName":"NS Parking System"}""";

    public const string ContentDigest = "sha-256=:fHlLjay9KLtht0AiJMNOCgKG1+LTfPmcDyz/sCYMVKA=:";
    public const string SignatureInput =
        "sig1=(\"@method\" \"@path\" \"@query\" \"content-digest\");created=1796725000;keyid=\"psp-key-1\";alg=\"hmac-sha256\"";
    public const string Signature = "sig1=:rx8DrS3J7M7dWIThXRNtMnKCCtIN5HoTyeFGmbEUqG8=:";
}
