namespace Bank.Application.Issuing;

public enum AuthorizationDecision
{
    Approved,
    Declined,
    Error,
}

public sealed record CardAuthorization(AuthorizationDecision Decision, string? ResultCode, Guid? CardId)
{
    public static CardAuthorization Approved(Guid cardId) => new(AuthorizationDecision.Approved, null, cardId);

    public static CardAuthorization Declined(string resultCode, Guid? cardId) =>
        new(AuthorizationDecision.Declined, resultCode, cardId);

    public static CardAuthorization Failed(string resultCode, Guid cardId) =>
        new(AuthorizationDecision.Error, resultCode, cardId);
}
