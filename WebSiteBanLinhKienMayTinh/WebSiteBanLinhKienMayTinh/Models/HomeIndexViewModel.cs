using System.Collections.Generic;

namespace WebSiteBanLinhKienMayTinh.Models;

public class HomeIndexViewModel
{
    public List<Banner> Banners { get; set; } = new();
    public List<Category> Categories { get; set; } = new();
    public List<Product> FeaturedProducts { get; set; } = new();
}