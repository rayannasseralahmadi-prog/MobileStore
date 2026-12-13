using Microsoft.EntityFrameworkCore;
using ItemsService.Models;

namespace ItemsService.Data;

public class ItemsDbContext : DbContext
{
    public ItemsDbContext(
        DbContextOptions<ItemsDbContext> options)
        : base(options)
    {
    }

    public DbSet<Item> Items => Set<Item>();
    public DbSet<StockPurchase> StockPurchases => Set<StockPurchase>();
}
