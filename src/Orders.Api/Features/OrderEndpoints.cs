using DotNetCore.CAP;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Orders.Api.Features.CreateOrder;
using Orders.Api.Models;
using Orders.Api.Persistence;
using Orders.Contracts.V1;

namespace Orders.Api.Features;

/// <summary>Maps order creation and lookup endpoints.</summary>
public static class OrderEndpoints
{
    /// <summary>Maps the order endpoints.</summary>
    /// <param name="app">The endpoint route builder.</param>
    public static void MapOrderEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/orders").WithTags("Orders");
        group.MapPost("/", CreateAsync).WithName("CreateOrder").WithSummary("Create an order")
            .ProducesValidationProblem();
        group.MapGet("/{orderId:guid}", GetAsync).WithName("GetOrder").WithSummary("Get an order");
    }

    private static async Task<Results<CreatedAtRoute<OrderResponse>, ValidationProblem>> CreateAsync(
        CreateOrderRequest request, IValidator<CreateOrderRequest> validator, OrdersDbContext db,
        ICapPublisher publisher, CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var errors = validation.Errors.GroupBy(x => x.PropertyName)
                .ToDictionary(x => x.Key, x => x.Select(error => error.ErrorMessage).ToArray());
            return TypedResults.ValidationProblem(errors);
        }

        var order = new Order
        {
            CustomerId = request.CustomerId!,
            Status = OrderStatus.Created,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            Lines = request.Lines!.Select(x => new OrderLine { Sku = x!.Sku!, Quantity = x.Quantity }).ToList()
        };
        await using var transaction = await db.Database.BeginTransactionAsync(publisher, cancellationToken: cancellationToken);
        db.Orders.Add(order);
        await db.SaveChangesAsync(cancellationToken);
        var message = new OrderSubmitted(Guid.NewGuid(), order.Id,
            order.Lines.Select(x => new OrderItem(x.Sku, x.Quantity)).ToArray());
        await publisher.PublishAsync(OrderEventNames.Submitted, message, cancellationToken: cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return TypedResults.CreatedAtRoute(ToResponse(order), "GetOrder", new { orderId = order.Id });
    }

    private static async Task<Results<Ok<OrderResponse>, NotFound>> GetAsync(
        Guid orderId, OrdersDbContext db, CancellationToken cancellationToken)
    {
        var order = await db.Orders.AsNoTracking().Include(x => x.Lines)
            .SingleOrDefaultAsync(x => x.Id == orderId, cancellationToken);
        return order is null ? TypedResults.NotFound() : TypedResults.Ok(ToResponse(order));
    }

    private static OrderResponse ToResponse(Order order) => new(order.Id, order.CustomerId, order.Status,
        order.CreatedAtUtc, order.CompletedAtUtc, order.RejectionReason,
        order.Lines.Select(x => new OrderLineResponse(x.Sku, x.Quantity)).ToArray());
}
