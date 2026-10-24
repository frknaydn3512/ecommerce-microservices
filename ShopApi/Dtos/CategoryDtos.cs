using System.ComponentModel.DataAnnotations;

namespace ShopApi.Dtos;

public class CategoryInputDto
{
    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;
}

public class CategoryDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}