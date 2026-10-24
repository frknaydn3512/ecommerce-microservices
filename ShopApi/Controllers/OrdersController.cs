using System.Security.Claims;
using Contracts;
using MassTransit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopApi.Data;
using ShopApi.Dtos;
using ShopApi.Models;

namespace ShopApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class OrdersController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IPublishEndpoint _bus;

    public OrdersController(AppDbContext db, IPublishEndpoint bus)
    {
        _db = db;
        _bus = bus;
    }

    private int GetUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private static OrderDto ToDto(Order o) => new()
    {
        Id = o.Id,
        Status = o.Status.ToString(),
        CancelReason = o.CancelReason,
        TotalAmount = o.TotalAmount,
        CreatedAt = o.CreatedAt,
        Items = o.Items.Select(i => new OrderItemDto
        {
            ProductId = i.ProductId,
            ProductName = i.ProductName,
            UnitPrice = i.UnitPrice,
            Quantity = i.Quantity
        }).ToList()
    };

    [HttpGet]
    public async Task<ActionResult<List<OrderDto>>> GetMine()
    {
        var userId = GetUserId();
        var orders = await _db.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync();

        return orders.Select(ToDto).ToList();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<OrderDto>> GetById(int id)
    {
        var order = await _db.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order is null) return NotFound();
        if (order.UserId != GetUserId() && !User.IsInRole("Admin")) return NotFound();

        return ToDto(order);
    }

    [HttpPost]
    public async Task<ActionResult<OrderDto>> Create(CreateOrderDto input)
    {
        var requested = input.Items
            .GroupBy(i => i.ProductId)
            .ToDictionary(g => g.Key, g => g.Sum(i => i.Quantity));

        var ids = requested.Keys.ToList();
        var products = await _db.Products
            .AsNoTracking()
            .Where(p => ids.Contains(p.Id))
            .ToListAsync();

        if (products.Count != ids.Count)
            return BadRequest("Sepetteki bazı ürünler bulunamadı.");

        var order = new Order { UserId = GetUserId(), Status = OrderStatus.Pending };

        foreach (var p in products)
        {
            order.Items.Add(new OrderItem
            {
                ProductId = p.Id,
                ProductName = p.Name,
                UnitPrice = p.Price,
                Quantity = requested[p.Id]
            });
        }

        order.TotalAmount = order.Items.Sum(i => i.UnitPrice * i.Quantity);
        _db.Orders.Add(order);
        await _db.SaveChangesAsync();

        await _bus.Publish(new OrderCreated(
            order.Id,
            order.Items.Select(i => new OrderItemMessage(i.ProductId, i.Quantity)).ToList()));

        return CreatedAtAction(nameof(GetById), new { id = order.Id }, ToDto(order));
    }
}