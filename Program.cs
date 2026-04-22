using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Secretaria.Api.Configuration;
using Secretaria.Api.Data;
using Secretaria.Api.Hubs;
using Secretaria.Api.Services;
using Secretaria.Api.Services.Interfaces;

var builder = WebApplication.CreateBuilder(args);

// Configurações tipadas
var appSettings = builder.Configuration.GetSection("AppSettings").Get<AppSettings>()!;
builder.Services.AddSingleton(appSettings);

// Controllers
builder.Services.AddControllers();

// Cache em memória (equivalente ao CACHE_PERIODOS/CACHE_CURSOS do Node)
builder.Services.AddMemoryCache();

// SignalR
builder.Services.AddSignalR();

// Compressão (equivalente ao compression do Node)
builder.Services.AddResponseCompression();

// JWT Authentication
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(appSettings.JwtSecret)),
            ValidateIssuer = false,
            ValidateAudience = false,
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();

// Injeção de dependência
builder.Services.AddSingleton<SqlConnectionFactory>();
builder.Services.AddHttpClient<TotvsService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ICursosService, CursosService>();
builder.Services.AddScoped<ICreditosService, CreditosService>();
builder.Services.AddScoped<IEstadoService, EstadoService>();

var app = builder.Build();

app.UseResponseCompression();
app.UseStaticFiles();         // serve wwwroot/index.html e assets
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<EstadoHub>("/hubs/estado");

// Fallback para o SPA (qualquer rota não-API devolve o index.html)
app.MapFallbackToFile("index.html");

app.Run();
