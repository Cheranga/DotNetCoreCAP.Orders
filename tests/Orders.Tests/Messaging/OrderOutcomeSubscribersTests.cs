using System.Data;
using System.Data.Common;
using System.Reflection;
using DotNetCore.CAP;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Orders.Api.Features.AwaitingStock;
using Orders.Api.Features.FullfilledOrder;
using Orders.Api.Features.RejectedOrder;
using Orders.Api.Infrastructure.Persistence;
using Orders.Contracts.V1;

namespace Orders.Tests.Messaging;

public sealed class OrderOutcomeSubscribersTests
{
    [Theory]
    [InlineData(typeof(OrderAwaitingStockSubscriber), OrderEventNames.AwaitingStock)]
    [InlineData(typeof(OrderFulfilledSubscriber), OrderEventNames.Fulfilled)]
    [InlineData(typeof(OrderRejectedSubscriber), OrderEventNames.Rejected)]
    public void Subscriber_UsesExpectedCapEventName(Type subscriberType, string expectedName)
    {
        var attribute = subscriberType.GetMethod("HandleAsync")!.GetCustomAttribute<CapSubscribeAttribute>();

        Assert.NotNull(attribute);
        Assert.Equal(expectedName, attribute.Name);
        Assert.Null(attribute.Group);
    }

    [Theory]
    [InlineData("waiting", "AwaitingStock")]
    [InlineData("fulfilled", "Fulfilled")]
    [InlineData("rejected", "Rejected")]
    public async Task HandleAsync_UpdatesExpectedStatusAndFields(string kind, string expectedStatus)
    {
        var interceptor = new RecordingInterceptor { RowsAffected = 1 };
        await using var db = CreateContext(interceptor);
        var orderId = Guid.NewGuid();

        await HandleAsync(kind, db, orderId);

        var update = Assert.Single(interceptor.Commands);
        Assert.Contains("UPDATE", update.Sql);
        Assert.Contains("Created", update.Sql);
        Assert.Equal(kind != "waiting", update.Sql.Contains("AwaitingStock", StringComparison.Ordinal));
        Assert.Contains(expectedStatus, update.Values);
        Assert.Contains(orderId, update.Values);
        Assert.Contains("CompletedAtUtc", update.Sql);
        Assert.Contains("RejectionReason", update.Sql);
        if (kind == "rejected")
            Assert.Contains("Not available", update.Values);
        if (kind == "waiting")
            Assert.DoesNotContain(update.Values, value => value is DateTimeOffset);
        else
            Assert.Contains(update.Values, value => value is DateTimeOffset);
    }

    [Theory]
    [InlineData("waiting", true)]
    [InlineData("fulfilled", true)]
    [InlineData("rejected", true)]
    [InlineData("waiting", false)]
    [InlineData("fulfilled", false)]
    [InlineData("rejected", false)]
    public async Task HandleAsync_NoUpdate_AcknowledgesExistingOrderOrThrowsForMissingOrder(string kind, bool exists)
    {
        var interceptor = new RecordingInterceptor { RowsAffected = 0, OrderExists = exists };
        await using var db = CreateContext(interceptor);
        var orderId = Guid.NewGuid();

        if (exists)
            await HandleAsync(kind, db, orderId);
        else
        {
            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => HandleAsync(kind, db, orderId));
            Assert.Contains(orderId.ToString(), exception.Message);
        }

        Assert.Equal(2, interceptor.Commands.Count);
    }

    private static OrdersDbContext CreateContext(RecordingInterceptor interceptor)
    {
        var options = new DbContextOptionsBuilder<OrdersDbContext>()
            .UseSqlServer("Server=localhost;Database=Orders;Integrated Security=true;TrustServerCertificate=true")
            .AddInterceptors(interceptor, new SuppressConnectionInterceptor())
            .Options;
        return new OrdersDbContext(options);
    }

    private static Task HandleAsync(string kind, OrdersDbContext db, Guid orderId) => kind switch
    {
        "waiting" => new OrderAwaitingStockSubscriber(db)
            .HandleAsync(new OrderAwaitingStock(Guid.NewGuid(), orderId), CancellationToken.None),
        "fulfilled" => new OrderFulfilledSubscriber(db)
            .HandleAsync(new OrderFulfilled(Guid.NewGuid(), orderId), CancellationToken.None),
        "rejected" => new OrderRejectedSubscriber(db)
            .HandleAsync(new OrderRejected(Guid.NewGuid(), orderId, "Not available"), CancellationToken.None),
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    private sealed class RecordingInterceptor : DbCommandInterceptor
    {
        public int RowsAffected { get; init; }
        public bool OrderExists { get; init; }
        public List<(string Sql, object?[] Values)> Commands { get; } = [];

        public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            Record(command);
            return ValueTask.FromResult(InterceptionResult<int>.SuppressWithResult(RowsAffected));
        }

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            Record(command);
            var table = new DataTable();
            table.Columns.Add("Exists", typeof(bool));
            table.Rows.Add(OrderExists);
            return ValueTask.FromResult(InterceptionResult<DbDataReader>.SuppressWithResult(table.CreateDataReader()));
        }

        private void Record(DbCommand command) =>
            Commands.Add((command.CommandText, command.Parameters.Cast<DbParameter>().Select(p => p.Value).ToArray()));
    }

    private sealed class SuppressConnectionInterceptor : DbConnectionInterceptor
    {
        public override ValueTask<InterceptionResult> ConnectionOpeningAsync(
            DbConnection connection, ConnectionEventData eventData, InterceptionResult result,
            CancellationToken cancellationToken = default) =>
            ValueTask.FromResult(InterceptionResult.Suppress());
    }
}
