using Contracts;
using StockService.Data;
using StockService.Services;

namespace StockService.Tests;

public class StockPolicyTests
{
    // Her testte uzun uzun ürün yazmamak için küçük bir yardımcı
    private static Product Urun(int id, int stock, string name = "Klavye")
        => new() { Id = id, Name = name, Stock = stock };

    [Fact]
    public void Check_EnoughStock_ReturnsNull()
    {
        // Arrange: stokta 10 klavye var, 3 tane isteniyor
        var products = new List<Product> { Urun(1, stock: 10) };
        var items = new List<OrderItemMessage> { new(ProductId: 1, Quantity: 3) };

        // Act
        var result = StockPolicy.Check(products, items);

        // Assert: sorun yok, null dönmeli
        Assert.Null(result);
    }

    [Fact]
    public void Check_NotEnoughStock_ReturnsError()
    {
        // Arrange: stokta 2 var, 5 isteniyor
        var products = new List<Product> { Urun(1, stock: 2) };
        var items = new List<OrderItemMessage> { new(1, 5) };

        // Act
        var result = StockPolicy.Check(products, items);

        // Assert: hata mesajı dönmeli ve içinde kalan stok yazmalı
        Assert.NotNull(result);
        Assert.Contains("yeterli stok yok", result);
        Assert.Contains("Kalan: 2", result);
    }

    [Fact]
    public void Check_ProductNotFound_ReturnsError()
    {
        // Arrange: veritabanında hiç ürün yok
        var products = new List<Product>();
        var items = new List<OrderItemMessage> { new(99, 1) };

        var result = StockPolicy.Check(products, items);

        Assert.Equal("Siparişteki bazı ürünler bulunamadı.", result);
    }

    [Theory]
    [InlineData(5, 4, true)]    // stok fazla → geçmeli
    [InlineData(5, 5, true)]    // TAM SINIR: son 5 ürün satılabilmeli
    [InlineData(5, 6, false)]   // 1 fazla → reddedilmeli
    public void Check_BoundaryValues(int stock, int quantity, bool shouldSucceed)
    {
        var products = new List<Product> { Urun(1, stock) };
        var items = new List<OrderItemMessage> { new(1, quantity) };

        var result = StockPolicy.Check(products, items);

        Assert.Equal(shouldSucceed, result is null);
    }

    [Fact]
    public void Check_SameProductInTwoLines_ChecksTotalQuantity()
    {
        // Arrange: stok 5, sipariş 3 + 3 = 6 → toplamda yetmiyor
        var products = new List<Product> { Urun(1, stock: 5) };
        var items = new List<OrderItemMessage> { new(1, 3), new(1, 3) };

        var result = StockPolicy.Check(products, items);

        Assert.NotNull(result);
    }
}