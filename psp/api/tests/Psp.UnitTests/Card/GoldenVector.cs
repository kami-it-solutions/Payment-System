namespace Psp.UnitTests.Card;

// The same vectors are checked by the Bank in Bank.UnitTests PspSignatureTests.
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

    public static class Callback
    {
        public const long Created = 1796725100;
        public const string Path = "/api/bank/payment-results";

        public const string Body =
            """{"merchantId":"384000000000001","stan":"000042","pspTimestamp":"2026-12-08T10:15:30.123456+00:00","paymentId":"5f0c8a2e-3b7d-4c1e-9a6f-2d8b7e4c1a90","status":"Approved","resultCode":null,"amount":"60.00","currency":"RSD","globalTransactionId":"019b0000-0000-7000-8000-000000000001","acquirerTimestamp":"2026-12-08T10:17:02.654321+00:00"}""";

        public const string ContentDigest = "sha-256=:jo213XDQYCYws00Flowmlqtx/emH2PtPERyRmPDS/sU=:";
        public const string SignatureInput =
            "sig1=(\"@method\" \"@path\" \"@query\" \"content-digest\");created=1796725100;keyid=\"psp-key-1\";alg=\"hmac-sha256\"";
        public const string Signature = "sig1=:v1CTHneHRCyo57yiAW9ZKRpN467g6Wfv5lU9BDmD7W4=:";
    }
}
