using UniversitySIS.API.Services;
using UniversitySIS.Application.Interfaces.Services;
using UniversitySIS.Infrastructure;
using UniversitySIS.Application.Interfaces.Persistence;
using UniversitySIS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

builder.Services.AddAuthorization();

builder.Services.AddHttpContextAccessor();

builder.Services.AddScoped<ICurrentUser, CurrentUser>();

builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();

    var dbContext = scope.ServiceProvider
        .GetRequiredService<UniversityDbContext>();

    var unitOfWork = scope.ServiceProvider
        .GetRequiredService<IUnitOfWork>();

    Console.WriteLine(
        $"Same DbContext: {ReferenceEquals(dbContext, unitOfWork)}");

    var currentUser = scope.ServiceProvider
        .GetRequiredService<ICurrentUser>();

    Console.WriteLine(
        $"Is Authenticated: {currentUser.IsAuthenticated}");
    Console.WriteLine(
    $"SQL Server Connected: {await dbContext.Database.CanConnectAsync()}");
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();