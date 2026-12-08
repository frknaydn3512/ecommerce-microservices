using Contracts;
using StockService.Data;

namespace StockService.Services;

// Tadım kaşığı: veritabanı yok, RabbitMQ yok, sadece karar
public static class StockPolicy
{
    // Sorun yoksa null, sorun varsa hata mesajı döner
    public static string? Check(IReadOnlyList<Product> products, IReadOnlyList<OrderItemMessage> items)
    {
        // Aynı ürün siparişte iki satır olarak gelirse adetlerini topla (3 + 3 = 6)
        var requested = items
            .GroupBy(i => i.ProductId)
            .Select(g => new { ProductId = g.Key, Quantity = g.Sum(i => i.Quantity) });

        foreach (var item in requested)
        {
            var product = products.FirstOrDefault(p => p.Id == item.ProductId);

            if (product is null)
                return "Siparişteki bazı ürünler bulunamadı.";

            if (product.Stock < item.Quantity)
                return $"'{product.Name}' için yeterli stok yok. Kalan: {product.Stock}";
        }

        return null;   // her şey yolunda
    }
}