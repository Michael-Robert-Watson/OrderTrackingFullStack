using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrderTracking.Application;
using OrderTracking.Domain;
using OrderTracking.Infrastructure;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AngularDev", policy =>
        policy.WithOrigins("http://localhost:4200")
              .AllowAnyHeader()
              .AllowAnyMethod());
});

var connectionString = builder.Configuration.GetConnectionString("OrdersDb")
    ?? "Data Source=orders.db";

builder.Services.AddDbContext<OrderDbContext>(options =>
    options.UseSqlite(connectionString));

builder.Services.AddScoped<IOrderRepository, EfOrderRepository>();
builder.Services.AddScoped<IProductRepository, EfProductRepository>();
builder.Services.AddScoped<ICustomerRepository, EfCustomerRepository>();
builder.Services.AddScoped<OrderService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
    db.Database.EnsureCreated();
}

app.UseExceptionHandler(exceptionApp =>
{
    exceptionApp.Run(async context =>
    {
        var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;
        var (statusCode, title) = exception switch
        {
            KeyNotFoundException => (StatusCodes.Status404NotFound, "Resource Not Found"),
            ArgumentException or InvalidOperationException => (StatusCodes.Status400BadRequest, "Validation or State Error"),
            _ => (StatusCodes.Status500InternalServerError, "Unexpected Error")
        };

        context.Response.StatusCode = statusCode;
        await context.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = exception?.Message
        });
    });
});

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("AngularDev");

app.MapGet("/api/orders", async (OrderService service, CancellationToken ct) =>
{
    var orders = await service.GetRecentOrdersAsync(25, ct);
    return Results.Ok(orders);
});

app.MapPost("/api/orders", async ([FromBody] CreateOrderRequest req, OrderService service, CancellationToken ct) =>
{
    var order = await service.IntakeOrderAsync(req, ct);
    return Results.Created($"/api/orders/{order.Id}", order);
})
.WithName("CreateOrder")
.WithOpenApi();

app.MapGet("/api/orders/{id:guid}", async (Guid id, OrderService service, CancellationToken ct) =>
{
    var order = await service.GetTrackingAsync(id, ct);
    return order is not null ? Results.Ok(order) : Results.NotFound();
})
    .WithName("GetOrderTracking")
.WithOpenApi();

app.MapPatch("/api/orders/{id:guid}/status", async (Guid id, [FromBody] UpdateStatusRequest req, OrderService service, CancellationToken ct) =>
{
    var updated = await service.AdvanceOrderStatusAsync(id, req, ct);
    return Results.Ok(updated);
}).WithName("UpdateOrderStatus")
.WithOpenApi();

app.MapGet("/api/products", async (OrderDbContext db, CancellationToken ct) =>
{
    var products = await db.Products.AsNoTracking().OrderBy(p => p.Name).ToListAsync(ct);
    return Results.Ok(products);
}).WithName("GetProducts")
.WithOpenApi();

app.MapGet("/api/orders/recent", async (OrderService service, CancellationToken ct) =>
{
    var orders = await service.GetRecentOrdersAsync();
    return Results.Ok(orders);
})
.WithName("GetRecentOrders")
.WithOpenApi();

app.MapGet("/api/customers", async (string? search, OrderDbContext db, CancellationToken ct) =>
{
    var query = db.Customers.AsNoTracking();

    if (!string.IsNullOrWhiteSpace(search))
    {
        var term = search.Trim().ToLower();
        query = query.Where(c => c.Name.ToLower().Contains(term) || c.Email.ToLower().Contains(term));
    }

    var results = await query.OrderBy(c => c.Name).Take(25).ToListAsync(ct);
    return Results.Ok(results);
})
.WithName("GetCustomers")
.WithOpenApi();


app.MapPost("/api/customers", async ([FromBody] CreateCustomerRequest req, OrderDbContext db, CancellationToken ct) =>
{
    var normalizedEmail = req.Email.Trim().ToLowerInvariant();
    var existing = await db.Customers.FirstOrDefaultAsync(c => c.Email == normalizedEmail, ct);
    if (existing is not null)
        return Results.Conflict(new ProblemDetails { Status = 409, Title = "Duplicate Customer", Detail = "A customer with this email already exists." });

    var customer = new Customer(req.Name, req.Email);
    await db.Customers.AddAsync(customer, ct);
    await db.SaveChangesAsync(ct);

    return Results.Created($"/api/customers/{customer.Id}", customer);
})
.WithName("CreateCustomer")
.WithOpenApi();


app.Run();
