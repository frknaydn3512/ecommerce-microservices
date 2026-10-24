using Contracts;
using MassTransit;
using ShopApi.Data;
using ShopApi.Models;

namespace ShopApi.Consumers;

public class StockReservedConsumer : IConsumer<StockReserved>
{
    private readonly AppDbContext _db;

    public StockReservedConsumer(AppDbContext db) => _db = db;

    public async Task Consume(ConsumeContext<StockReserved> context)
    {
        var order = await _db.Orders.FindAsync(context.Message.OrderId);

        // Sipariş yoksa ya da zaten sonuçlanmışsa dokunma (mesaj tekrar gelmiş olabilir)
        if (order is null || order.Status != OrderStatus.Pending) return;

        order.Status = OrderStatus.Completed;
        await _db.SaveChangesAsync();
    }
}

public class StockRejectedConsumer : IConsumer<StockRejected>
{
    private readonly AppDbContext _db;

    public StockRejectedConsumer(AppDbContext db) => _db = db;

    public async Task Consume(ConsumeContext<StockRejected> context)
    {
        var order = await _db.Orders.FindAsync(context.Message.OrderId);

        if (order is null || order.Status != OrderStatus.Pending) return;

        order.Status = OrderStatus.Cancelled;
        order.CancelReason = context.Message.Reason;
        await _db.SaveChangesAsync();
    }
}