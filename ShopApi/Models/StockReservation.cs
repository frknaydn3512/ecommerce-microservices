namespace ShopApi.Models;

public class StockReservation
{
    public int OrderId { get; set; }
    public bool Succeeded { get; set; }
    public string? Reason { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}