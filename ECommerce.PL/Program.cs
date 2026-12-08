using ECommerce.BLL;
using ECommerce.DAL.Identity;
using ECommerce.PL.Configuration;
using ECommerce.PL.Extensions;
using ECommerce.PL.Filters;
using ECommerce.PL.Middleware;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddBusinessLogic(connectionString);
builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddAuthorizationPolicies();
builder.Services.AddApiRateLimiting();
builder.Services.AddSwaggerDocumentation();
builder.Services.AddHostedService<ReservationExpirationService>();

builder.Services.AddControllers(options =>
{
    options.Filters.Add<FluentValidationFilter>();
});

var app = builder.Build();

// Migrate database and seed Roles + optional bootstrap Admin user
using (var scope = app.Services.CreateScope())
{
    var adminEmail = builder.Configuration["AdminSeed:Email"];
    var adminPassword = builder.Configuration["AdminSeed:Password"];
    await IdentitySeed.InitializeDatabaseAsync(scope.ServiceProvider, adminEmail, adminPassword);
}

app.UseMiddleware<GlobalExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "E-Commerce API v1");
    });
}
else
{
    app.UseHttpsRedirection();
}

app.UseMiddleware<RequestLoggingMiddleware>();

app.UseRouting();
app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapGet("/", () => Results.Redirect("/swagger"));

app.Run();

public partial class Program { }
