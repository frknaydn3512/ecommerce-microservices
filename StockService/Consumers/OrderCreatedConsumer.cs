using Contracts;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using StockService.Data;

namespace StockService.Consumers;

public class OrderCreatedConsumer : IConsumer<OrderCreated>
{
    private readonly StockDbContext _db;
    private readonly ILogger<OrderCreatedConsumer> _logger;

    public OrderCreatedConsumer(StockDbContext db, ILogger<OrderCreatedConsumer> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<OrderCreated> context)
    {
        var msg = context.Message;

        // Bu sipariş daha önce işlendiyse stoğa dokunma, sonucu tekrar bildir
        var existing = await _db.StockReservations.FindAsync(msg.OrderId);
        if (existing is not null)
        {
            _logger.LogInformation("Sipariş {OrderId} zaten işlenmiş, sonuç tekrar yayınlanıyor.", msg.OrderId);
            await PublishResult(context, msg.OrderId, existing.Succeeded, existing.Reason);
            return;
        }

        var ids = msg.Items.Select(i => i.ProductId).ToList();
        var products = await _db.Products.Where(p => ids.Contains(p.Id)).ToListAsync();

        string? failure = null;

        if (products.Count != ids.Count)
        {
            failure = "Siparişteki bazı ürünler bulunamadı.";
        }
        else
        {
            foreach (var item in msg.Items)
            {
                var product = products.First(p => p.Id == item.ProductId);
                if (product.Stock < item.Quantity)
                {
                    failure = $"'{product.Name}' için yeterli stok yok. Kalan: {product.Stock}";
                    break;
                }
            }
        }

        if (failure is null)
        {
            foreach (var item in msg.Items)
                products.First(p => p.Id == item.ProductId).Stock -= item.Quantity;
        }

        _db.StockReservations.Add(new StockReservation
        {
            OrderId = msg.OrderId,
            Succeeded = failure is null,
            Reason = failure
        });

        // Stok düşme ve "işlendi" kaydı tek işlemde. Çakışma olursa exception fırlar, MassTransit tekrar dener
        await _db.SaveChangesAsync();

        _logger.LogInformation("Sipariş {OrderId} işlendi. Başarılı: {Ok}", msg.OrderId, failure is null);
        await PublishResult(context, msg.OrderId, failure is null, failure);
    }

    private static Task PublishResult(ConsumeContext context, int orderId, bool ok, string? reason)
        => ok
            ? context.Publish(new StockReserved(orderId))
            : context.Publish(new StockRejected(orderId, reason ?? "Bilinmeyen neden"));
}