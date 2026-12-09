using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Psp.Application.Payments;
using Psp.Application.Payments.StartPayment;
using Psp.Domain.PaymentMethods;
using Psp.Domain.Payments;
using Psp.PaymentMethods.Card;
using Psp.PaymentMethods.Card.Bank;

namespace Psp.IntegrationTests;

// Takes a new transaction through the card choice, so it is Processing with a Bank PAYMENT_ID.
internal static class CardCheckout
{
    public static async Task<CardPayment> StartAsync(PostgresFixture database, Guid transactionId)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var stubBank = new StubBank();
        await using var db = database.CreateContext();
        var bank = new BankClient(new HttpClient(stubBank, disposeHandler: false) { BaseAddress = new Uri("https://bank.test") });
        await using var services = new ServiceCollection()
            .AddKeyedSingleton<IPaymentMethodPlugin>(
                PaymentMethodCodes.Card,
                new CardPaymentPlugin(db, bank, TimeProvider.System, NullLogger<CardPaymentPlugin>.Instance))
            .BuildServiceProvider();

        var result = await new StartPaymentHandler(db, services, TimeProvider.System)
            .HandleAsync(new StartPaymentCommand(transactionId, PaymentMethodCodes.Card), cancellationToken);
        Assert.Equal(StartPaymentOutcome.Redirect, result.Outcome);

        return await db.Set<CardPayment>()
            .Join(db.Set<PaymentAttempt>().Where(a => a.TransactionId == transactionId), p => p.PaymentAttemptId, a => a.Id, (p, _) => p)
            .AsNoTracking()
            .SingleAsync(cancellationToken);
    }
}
