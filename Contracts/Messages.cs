namespace Contracts;

public record OrderItemMessage(int ProductId, int Quantity);

// Sipariş servisi yayınlar: "yeni sipariş var, stoktan düşün"
public record OrderCreated(int OrderId, List<OrderItemMessage> Items);

// Stok servisi yayınlar: "stoktan düştüm"
public record StockReserved(int OrderId);

// Stok servisi yayınlar: "düşemedim, sebebi şu"
public record StockRejected(int OrderId, string Reason);