using System.Text;
using ApiTesourariaAMA.context;
using ApiTesourariaAMA.Services;
using CloudinaryDotNet;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using ApiTesourariaAMA.Models;
using ApiTesourariaAMA.Enums;

LoadLocalGoogleOAuthEnvironment();
var builder = WebApplication.CreateBuilder(args);

static void LoadLocalGoogleOAuthEnvironment()
{
    var file = new[] {
        Path.Combine(AppContext.BaseDirectory, "GoogleOAuth.env"),
        Path.Combine(Directory.GetCurrentDirectory(), "GoogleOAuth.env"),
        Path.Combine(Directory.GetCurrentDirectory(), "Gerencia_AMA_Web", "GoogleOAuth.env")
    }.FirstOrDefault(File.Exists);
    if (file is null) return;

    foreach (var line in File.ReadLines(file))
    {
        var trimmed = line.Trim();
        if (trimmed.Length == 0 || trimmed.StartsWith('#')) continue;
        var separator = trimmed.IndexOf('=');
        if (separator <= 0) continue;

        var key = trimmed[..separator].Trim();
        var value = trimmed[(separator + 1)..].Trim().Trim('"');
        if (Environment.GetEnvironmentVariable(key) is null)
            Environment.SetEnvironmentVariable(key, value);
    }
}

// 1. Configurar Banco de Dados SQLite (Forçando a assinatura com tipo genérico)
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// 2. Configurar Cloudinary
var cloudinaryAccount = new Account(
    builder.Configuration["Cloudinary:CloudName"],
    builder.Configuration["Cloudinary:ApiKey"],
    builder.Configuration["Cloudinary:ApiSecret"]
);


var cloudinary = new Cloudinary(cloudinaryAccount);
builder.Services.AddSingleton(cloudinary);

// 3. Registrar Serviços Locais (Assinatura explícita de TService no .NET 10)
builder.Services.AddScoped<TokenService>();
builder.Services.AddScoped<CloudinaryService>();
builder.Services.AddScoped<MonthlyDebitGenerator>();
builder.Services.AddHostedService<MonthlyDebitGenerationWorker>();

// 4. Configurar Autenticação JWT
var jwtKey = builder.Configuration["Jwt:Key"] ?? "ChaveSeguraDeApenasTestesComPeloMenos32Caracteres!";
var key = Encoding.ASCII.GetBytes(jwtKey);

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false;
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(key),
        ValidateIssuer = false,
        ValidateAudience = false
    };
});

builder.Services.AddAuthorization();

// 5. Controllers e Swagger
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Description = "Informe o token JWT. Exemplo: Bearer eyJhbGciOiJIUzI1NiIs...",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecuritySchemeReference("Bearer", document, null),
            new List<string>()
        }
    });
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await DatabaseSchemaInitializer.EnsureDonationMonthAsync(db);
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// During local development, the mobile device uses the HTTP LAN endpoint.
// Keep HTTPS redirection enabled outside Development.
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// --- SEEDING INICIAL GARANTIDO ---
// using (var scope = app.Services.CreateScope())
// {
//     var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

//     context.Database.EnsureCreated();

//     if (!context.Usuarios.Any())
//     {
//         var tesoureiro = new Usuario
//         {
//             Nome = "Billy Grahan",
//             Email = "tesourariaiasdgenibau@gmail.com",
//             Senha = BCrypt.Net.BCrypt.HashPassword("Admin@123"),
//             Perfil = PerfilUsuario.Tesoureiro
//         };

//         context.Usuarios.Add(tesoureiro);
//         context.SaveChanges();
//     }
// }

app.Run();
