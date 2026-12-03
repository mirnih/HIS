using LIS.Api.Data;
using LIS.Api.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

if (OperatingSystem.IsMacOS())
{
    AppContext.SetSwitch("System.Net.Security.UseNetworkFramework", true);
}

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddDbContext<LisDbContext>(options =>
    options.UseSqlite(
        builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddDataProtection()
    .SetApplicationName("HIS.LIS");
builder.Services.AddSingleton<HisTokenSession>();
builder.Services.AddHttpClient<HisFhirClient>();
builder.Services.AddScoped<ConnectionConfigurationService>();
builder.Services.AddScoped<LaboratoryIntegrationService>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("Client", policy => policy
        .WithOrigins("https://localhost:7352")
        .AllowAnyHeader()
        .AllowAnyMethod());
});

var app = builder.Build();
app.UseCors("Client");
app.MapControllers();
app.Run();
