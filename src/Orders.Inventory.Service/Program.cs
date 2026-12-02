using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Orders.Inventory.Service.Messaging;
using Orders.Inventory.Service.Persistence;

var builder = Host.CreateApplicationBuilder(args);
builder.Configuration.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true, reloadOnChange: true)
    .AddEnvironmentVariables()
    .AddUserSecrets<Program>(optional: true, reloadOnChange: true);
builder.Configuration.AddUserSecrets<Program>();
var connectionString = builder.Configuration.GetConnectionString("InventoryDb")
                       ?? throw new InvalidOperationException("ConnectionStrings:InventoryDb is required.");
var broker = builder.Configuration.GetConnectionString("AzureServiceBus")
             ?? throw new InvalidOperationException("ConnectionStrings:AzureServiceBus is required.");

builder.Services.AddDbContext<InventoryDbContext>(options => options.UseSqlServer(connectionString));
builder.Services.AddScoped<OrderSubmittedSubscriber>();
builder.Services.AddCap(options =>
{
    options.DefaultGroupName = "orders-inventory-service";
    options.UseSqlServer(sql =>
    {
        sql.ConnectionString = connectionString;
        sql.Schema = "cap_inventory";
    });
    options.UseAzureServiceBus(bus =>
    {
        bus.ConnectionString = broker;
        bus.TopicPath = "cap";
        bus.AutoProvision = false;
    });
});
await builder.Build().RunAsync();