using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Orders.Inventory.Service.Messaging;
using Orders.Inventory.Service.Persistence;

var builder = Host.CreateApplicationBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("Inventory")
    ?? throw new InvalidOperationException("ConnectionStrings:Inventory is required.");
var broker = builder.Configuration["AzureServiceBus:ConnectionString"]
    ?? throw new InvalidOperationException("AzureServiceBus:ConnectionString is required.");

builder.Services.AddDbContext<InventoryDbContext>(options => options.UseSqlServer(connectionString));
builder.Services.AddScoped<OrderSubmittedSubscriber>();
builder.Services.AddCap(options =>
{
    options.DefaultGroupName = "orders-inventory-service";
    options.UseSqlServer(sql => { sql.ConnectionString = connectionString; sql.Schema = "cap_inventory"; });
    options.UseAzureServiceBus(bus =>
    {
        bus.ConnectionString = broker;
        bus.TopicPath = "cap";
        bus.AutoProvision = false;
    });
});
await builder.Build().RunAsync();
