using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrderTracking.Application;
using OrderTracking.Application.Interface;
using OrderTracking.Application.Repository;
using OrderTracking.Application.Service;
using OrderTracking.Domain;
using OrderTracking.Infrastructure;
using OrderTracking.Infrastructure.Dto;
using OrderTracking.Infrastructure.Interface;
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
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<IOrderService, OrderService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
    db.Database.EnsureCreated();
}

app.UseCors("AngularDev");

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

app.MapGet("/api/orders", async (IOrderService service, CancellationToken ct) =>
{
    var orders = await service.GetRecentOrdersAsync(25, ct);
    return Results.Ok(orders);
});

app.MapPost("/api/orders", async ([FromBody] CreateOrderRequest req, IOrderService service, CancellationToken ct) =>
{
    var order = await service.IntakeOrderAsync(req, ct);
    return Results.Created($"/api/orders/{order.Id}", order);
})
.WithName("CreateOrder")
.WithOpenApi();

app.MapGet("/api/orders/{id:guid}", async (Guid id, IOrderService service, CancellationToken ct) =>
{
    var order = await service.GetTrackingAsync(id, ct);
    return order is not null ? Results.Ok(order) : Results.NotFound();
})
    .WithName("GetOrderTracking")
.WithOpenApi();

app.MapPatch("/api/orders/{id:guid}/status", async (Guid id, [FromBody] UpdateStatusRequest req, IOrderService service, CancellationToken ct) =>
{
    var updated = await service.AdvanceOrderStatusAsync(id, req, ct);
    return Results.Ok(updated);
}).WithName("UpdateOrderStatus")
.WithOpenApi();

app.MapGet("/api/products", async (IProductService service, CancellationToken ct) =>
{
    var products = await service.GetProductsAsync();
    return Results.Ok(products);
}).WithName("GetProducts")
.WithOpenApi();

app.MapGet("/api/orders/recent", async (IOrderService service, CancellationToken ct) =>
{
    var orders = await service.GetRecentOrdersAsync();
    return Results.Ok(orders);
})
.WithName("GetRecentOrders")
.WithOpenApi();

app.MapGet("/api/customers", async (string? search, ICustomerService service, CancellationToken ct) =>
{
    var customers = await service.GetCustomers(search, 25, ct);
    return Results.Ok(customers);
})
.WithName("GetCustomers")
.WithOpenApi();

app.MapPost("/api/customers", async ([FromBody] CreateCustomerRequest req, ICustomerService service, CancellationToken ct) =>
{
    var customer = await service.CreateCustomerAsync(req, ct);
    return Results.Created($"/api/customers/{customer.Id}", customer);
})
.WithName("CreateCustomer")
.WithOpenApi();

app.Run();
