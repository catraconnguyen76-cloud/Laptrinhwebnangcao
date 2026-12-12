using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using PetCareHub.Api.Auth;
using PetCareHub.Api.Data;
using PetCareHub.Api.Repositories;
using PetCareHub.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    });

builder.Services.AddDbContext<PetCareDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.Configure<JwtSettings>(
    builder.Configuration.GetSection(JwtSettings.SectionName));
builder.Services.AddSingleton<JwtTokenService>();
builder.Services.AddSingleton<PetCareMlService>();

// Module Khách sạn thú cưng: Controller -> Service -> Repository
builder.Services.AddScoped<IPetRoomRepository, PetRoomRepository>();
builder.Services.AddScoped<IBoardingRepository, BoardingRepository>();
builder.Services.AddScoped<IBoardingService, BoardingService>();

// Module Thanh toán / Hóa đơn: Controller -> Service -> Repository
builder.Services.AddScoped<IInvoiceRepository, InvoiceRepository>();
builder.Services.AddScoped<IInvoiceService, InvoiceService>();

builder.Services.AddAuthentication(JwtAuthenticationHandler.SchemeName)
    .AddScheme<AuthenticationSchemeOptions, JwtAuthenticationHandler>(
        JwtAuthenticationHandler.SchemeName, _ => { });
builder.Services.AddAuthorization();

builder.Services.AddProblemDetails();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.SetIsOriginAllowed(origin =>
                Uri.TryCreate(origin, UriKind.Absolute, out var uri) && uri.IsLoopback)
            .AllowAnyHeader()
            .AllowAnyMethod());
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "PetCare Hub API",
        Version = "v1",
        Description = "RESTful API for PetCare Hub - Veterinary Clinic, Grooming, Spa & Pet Hotel"
    });

    options.AddSecurityDefinition(JwtAuthenticationHandler.SchemeName, new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Description = "Nhập JWT Bearer token (ví dụ: Bearer {token})",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference(JwtAuthenticationHandler.SchemeName, document)] = []
    });
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PetCareDbContext>();
    await DbInitializer.InitializeAsync(db);
    await HotelSchemaInitializer.InitializeAsync(db);
    await InvoiceSchemaInitializer.InitializeAsync(db);
}

app.Services.GetRequiredService<PetCareMlService>().EnsureInitialized();

app.UseExceptionHandler();

app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "PetCare Hub API v1");
});

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
