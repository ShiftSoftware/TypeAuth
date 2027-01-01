using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using MyShop;
using ShiftSoftware.TypeAuth.AspNetCore.EndpointFilters;
using ShiftSoftware.TypeAuth.AspNetCore.Extensions;
using ShiftSoftware.TypeAuth.Core;
using ShiftSoftware.TypeAuth.Core.Linq;

namespace ShiftSoftware.TypeAuth.AspNetCore.Tests.Docs;

/// <summary>
/// The ASP.NET Core examples of TypeAuth.Docs, in an app that runs in memory. See <see cref="CoreExamples"/>.
/// </summary>
public class WebExamples
{
    // Made for these tests only.
    private static readonly SymmetricSecurityKey Key = new(Encoding.UTF8.GetBytes("a key for the examples in the docs, not a secret"));

    public sealed record Role(string Name, string AccessTree);

    // --8<-- [start:token]
    static string CreateToken(string userId, IEnumerable<Role> roles, SigningCredentials credentials)
    {
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, userId) };

        // One claim for each role. TypeAuth reads all of them.
        foreach (var role in roles)
            claims.Add(new Claim(TypeAuthClaimTypes.AccessTree, role.AccessTree));

        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddMinutes(15),
            SigningCredentials = credentials,
        });
    }
    // --8<-- [end:token]

    private static async Task<WebApplication> StartAsync(Action<WebApplication>? map = null)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddControllers().AddApplicationPart(typeof(InvoicesController).Assembly);

        // --8<-- [start:setup]
        builder.Services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer();
        builder.Services.AddAuthorization();

        builder.Services.AddTypeAuth(options => options
            .AddActionTree<ShopActions>()
            .AddActionTree<ShopData>());
        // --8<-- [end:setup]

        builder.Services.Configure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options => options.TokenValidationParameters = new()
        {
            IssuerSigningKey = Key,
            ValidateIssuer = false,
            ValidateAudience = false,
        });

        var app = builder.Build();

        // --8<-- [start:pipeline]
        app.UseAuthentication();
        app.UseAuthorization();
        // --8<-- [end:pipeline]

        app.MapControllers();
        MapEndpoints(app);
        map?.Invoke(app);

        await app.StartAsync();

        return app;
    }

    // --8<-- [start:minimal]
    static void MapEndpoints(WebApplication app)
    {
        // Read for the whole group.
        var invoices = app.MapGroup("/invoices").RequireTypeAuthRead(ShopActions.Invoices);

        invoices.MapGet("/", () => new[] { "Invoice 1042" });
        invoices.MapPut("/{id}", (int id) => Results.Ok(id))
            .RequireTypeAuthWrite(ShopActions.Invoices);
        invoices.MapDelete("/{id}", (int id) => Results.NoContent())
            .RequireTypeAuthDelete(ShopActions.Invoices);

        // A yes or no action.
        app.MapGet("/cost-prices", () => new[] { 12.5m })
            .RequireTypeAuth(ShopActions.SeeCostPrice, Access.Maximum);
    }
    // --8<-- [end:minimal]

    private static async Task<HttpStatusCode> SendAsync(WebApplication app, HttpMethod method, string url, string[]? accessTrees, object? body = null)
    {
        using var request = new HttpRequestMessage(method, url);

        if (accessTrees != null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken("sara", accessTrees.Select(x => new Role("", x)), new SigningCredentials(Key, SecurityAlgorithms.HmacSha256)));

        if (body != null)
            request.Content = body is string text ? new StringContent(text, Encoding.UTF8, "application/json") : JsonContent.Create(body);

        return (await app.GetTestClient().SendAsync(request)).StatusCode;
    }

    [Theory]
    [InlineData("/invoices", "/invoices/1")]
    [InlineData("/api/invoices", "/api/invoices/1")]
    public async Task ThreeAnswers(string list, string one)
    {
        await using var app = await StartAsync();

        string[] none = ["{}"], reader = ["""{ "ShopActions": { "Invoices": ["r"] } }"""];
        string[] twoRoles = [reader[0], """{ "ShopActions": { "Invoices": ["d"] } }"""];

        Assert.Equal(HttpStatusCode.Unauthorized, await SendAsync(app, HttpMethod.Get, list, null));
        Assert.Equal(HttpStatusCode.Forbidden, await SendAsync(app, HttpMethod.Get, list, none));
        Assert.Equal(HttpStatusCode.OK, await SendAsync(app, HttpMethod.Get, list, reader));

        Assert.Equal(HttpStatusCode.Unauthorized, await SendAsync(app, HttpMethod.Delete, one, null));
        Assert.Equal(HttpStatusCode.Forbidden, await SendAsync(app, HttpMethod.Delete, one, reader));
        Assert.Equal(HttpStatusCode.NoContent, await SendAsync(app, HttpMethod.Delete, one, twoRoles));
    }

    [Fact]
    public async Task OtherEndpoints()
    {
        await using var app = await StartAsync();

        Assert.Equal(HttpStatusCode.OK, await SendAsync(app, HttpMethod.Get, "/cost-prices", ["""{ "ShopActions": { "SeeCostPrice": ["m"] } }"""]));
        Assert.Equal(HttpStatusCode.Forbidden, await SendAsync(app, HttpMethod.Get, "/cost-prices", ["""{ "ShopActions": ["r", "w", "d"] }"""]));
        Assert.Equal(HttpStatusCode.NoContent, await SendAsync(app, HttpMethod.Put, "/api/stock/counts", ["""{ "ShopActions": { "Stock": ["w"] } }"""]));
        Assert.Equal(HttpStatusCode.Forbidden, await SendAsync(app, HttpMethod.Put, "/api/stock/counts", ["""{ "ShopActions": { "Stock": ["r"] } }"""]));

        Assert.Equal(HttpStatusCode.Forbidden, await SendAsync(app, HttpMethod.Get, "/api/both", ["""{ "ShopActions": { "Invoices": ["r"] } }"""]));
        Assert.Equal(HttpStatusCode.Forbidden, await SendAsync(app, HttpMethod.Get, "/api/both", ["""{ "ShopActions": { "Orders": ["r"] } }"""]));
        Assert.Equal(HttpStatusCode.NoContent, await SendAsync(app, HttpMethod.Get, "/api/both", ["""{ "ShopActions": { "Invoices": ["r"], "Orders": ["r"] } }"""]));
    }

    [Fact]
    public async Task ChecksInTheCode()
    {
        await using var app = await StartAsync();

        string[] sara = ["""{ "ShopActions": { "MaxDiscount": 10 }, "ShopData": { "Warehouses": { "1": ["r", "w"], "3": ["r"] } } }"""];

        Assert.Equal(HttpStatusCode.OK, await SendAsync(app, HttpMethod.Get, "/api/orders", sara));
        Assert.Equal(HttpStatusCode.NoContent, await SendAsync(app, HttpMethod.Post, "/api/orders", sara, new Order(9, 1, 10)));
        Assert.Equal(HttpStatusCode.Forbidden, await SendAsync(app, HttpMethod.Post, "/api/orders", sara, new Order(9, 3, 0)));
        Assert.Equal(HttpStatusCode.Forbidden, await SendAsync(app, HttpMethod.Post, "/api/orders", sara, new Order(9, null, 0)));
        Assert.Equal(HttpStatusCode.BadRequest, await SendAsync(app, HttpMethod.Post, "/api/orders", sara, new Order(9, 1, 11)));
    }

    /// <summary>
    /// The docs say: a minimal API reads the body before the TypeAuth filter runs, and RequireAuthorization stops a caller
    /// who is not signed in before that.
    /// </summary>
    [Fact]
    public async Task AFilterRunsAfterTheBodyIsRead()
    {
        await using var app = await StartAsync(app =>
        {
            app.MapPost("/filter-only", (Order order) => Results.Ok()).RequireTypeAuthWrite(ShopActions.Invoices);
            // --8<-- [start:require-authorization]
            app.MapPost("/orders", (Order order) => Results.Ok())
                .RequireAuthorization()                        // 401 before the body is read
                .RequireTypeAuthWrite(ShopActions.Invoices);   // 403
            // --8<-- [end:require-authorization]
        });

        Assert.Equal(HttpStatusCode.BadRequest, await SendAsync(app, HttpMethod.Post, "/filter-only", null, "not JSON"));
        Assert.Equal(HttpStatusCode.Unauthorized, await SendAsync(app, HttpMethod.Post, "/orders", null, "not JSON"));
        Assert.Equal(HttpStatusCode.Unauthorized, await SendAsync(app, HttpMethod.Post, "/filter-only", null, new Order(1, 1, 0)));
    }

    /// <summary>
    /// The docs say: [TypeAuth] does not take an action with rows, and a wrong name is an error when the request comes.
    /// </summary>
    [Fact]
    public async Task WhatTheAttributeCannotDo()
    {
        await using var app = await StartAsync(app =>
        {
            app.MapGet("/rows", () => Results.Ok()).RequireTypeAuth(typeof(ShopData), nameof(ShopData.Warehouses), Access.Read);
            app.MapGet("/wrong-name", () => Results.Ok()).RequireTypeAuth(typeof(ShopActions), "Invocies", Access.Read);
        });

        string[] everything = ["""["r", "w", "d", "m"]"""];

        await Assert.ThrowsAsync<InvalidCastException>(() => SendAsync(app, HttpMethod.Get, "/rows", everything));
        Assert.Contains("No Such Action", (await Assert.ThrowsAsync<Exception>(() => SendAsync(app, HttpMethod.Get, "/wrong-name", everything))).Message);
    }
}

// The docs say: with one attribute on the class and one on the method, the user needs both.
[ApiController]
[Route("api/both")]
[TypeAuth<ShopActions>(nameof(ShopActions.Invoices), Access.Read)]
public class BothController : ControllerBase
{
    [HttpGet]
    [TypeAuth<ShopActions>(nameof(ShopActions.Orders), Access.Read)]
    public ActionResult Get() => NoContent();
}

// --8<-- [start:controller]
[ApiController]
[Route("api/invoices")]
public class InvoicesController : ControllerBase
{
    [HttpGet]
    [TypeAuth<ShopActions>(nameof(ShopActions.Invoices), Access.Read)]
    public ActionResult<string[]> List() => new[] { "Invoice 1042" };

    [HttpDelete("{id}")]
    [TypeAuth<ShopActions>(nameof(ShopActions.Invoices), Access.Delete)]
    public ActionResult Delete(int id) => NoContent();

    // A tree inside a tree.
    [HttpPut("/api/stock/counts")]
    [TypeAuth<ShopActions.Stock>(nameof(ShopActions.Stock.Counts), Access.Write)]
    public ActionResult SaveCounts() => NoContent();
}
// --8<-- [end:controller]

public sealed record Order(int Id, long? WarehouseId, decimal Discount);

public static class Db
{
    public static IQueryable<Order> Orders { get; } = new List<Order> { new(1, 1, 0), new(2, 2, 0), new(3, 3, 0) }.AsQueryable();
}

// --8<-- [start:inject]
[ApiController]
[Route("api/orders")]
[Authorize]
public class OrdersController(ITypeAuthService typeAuth) : ControllerBase
{
    [HttpGet]
    public ActionResult<List<Order>> List()
    {
        var readable = typeAuth.GetReadableItems(ShopData.Warehouses);

        return Db.Orders.WhereAccessible(readable, long.Parse, x => x.WarehouseId).ToList();
    }

    [HttpPost]
    public ActionResult Save(Order order)
    {
        // Which row? The id is known only here, so the check is here too.
        if (!typeAuth.CanWrite(ShopData.Warehouses, order.WarehouseId?.ToString()))
            return Forbid();

        if (order.Discount > typeAuth.AccessValue(ShopActions.MaxDiscount))
            return BadRequest("The discount is more than you can give.");

        return NoContent();
    }
}
// --8<-- [end:inject]
