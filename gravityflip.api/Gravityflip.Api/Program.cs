using System.Diagnostics;
using System.Text;
using Gravityflip.Api.Adaptadores;
using Gravityflip.Api.Aplicacion;
using Gravityflip.Api.Infraestructura;
using Gravityflip.Api.Puertos;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

// ─────────────────────────────────────────────────────────────────────────────
// 1. Levantar contenedores Docker automaticamente antes de arrancar
// ─────────────────────────────────────────────────────────────────────────────
LevantarDocker();

var builder = WebApplication.CreateBuilder(args);

// ── Repositorios ──────────────────────────────────────────────────────────────
builder.Services.AddSingleton<IJugadorRepositorio, JugadorRepositorioEnMemoria>();
builder.Services.AddScoped<IResultadoRepositorio, ResultadoRepositorioSql>();      // PRIMARIO: SQL Server (escrituras)
builder.Services.AddScoped<IReplicaRepositorio, ReplicaRepositorioPostgres>();     // RÉPLICA: PostgreSQL (solo lectura)

// ── 2. Inicializador de base de datos: crea DB y tabla si no existen ─────────
builder.Services.AddHostedService<InicializadorBaseDatos>();

// ── 3. CRON: Sincronización automática cada 6 segundos ───────────────────────
builder.Services.AddHostedService<SincronizacionService>();

// ── JWT ───────────────────────────────────────────────────────────────────────
builder.Services.AddSingleton<JwtService>();

var (secretKey, issuer, audience) = JwtService.ObtenerConfiguracion();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer           = true,
            ValidateAudience         = true,
            ValidateLifetime         = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer              = issuer,
            ValidAudience            = audience,
            IssuerSigningKey         = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey))
        };
    });

builder.Services.AddAuthorization();

// ── Casos de uso ──────────────────────────────────────────────────────────────
builder.Services.AddScoped<CrearJugadorUseCase>();
builder.Services.AddScoped<GuardarScoreUseCase>();
builder.Services.AddScoped<RegistrarMuerteUseCase>();
builder.Services.AddScoped<ResetearJugadorUseCase>();
builder.Services.AddScoped<GuardarResultadoUseCase>();
builder.Services.AddScoped<ObtenerTablaUseCase>();
builder.Services.AddScoped<LoginUseCase>();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// ── CORS ──────────────────────────────────────────────────────────────────────
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors();

app.UseAuthentication();
app.UseAuthorization();

app.UseWebSockets(new WebSocketOptions
{
    KeepAliveInterval = TimeSpan.FromSeconds(30)
});

app.Map("/ws", async (HttpContext context) =>
{
    if (context.WebSockets.IsWebSocketRequest)
    {
        var socket = await context.WebSockets.AcceptWebSocketAsync();
        await GameWebSocketHandler.ManejarConexion(socket);
    }
    else context.Response.StatusCode = 400;
});

app.MapControllers();
await app.RunAsync();


// ─────────────────────────────────────────────────────────────────────────────
// Funcion para levantar los contenedores Docker
// ─────────────────────────────────────────────────────────────────────────────
static void LevantarDocker()
{
    Console.WriteLine("╔═══════════════════════════════════════════════════════════╗");
    Console.WriteLine("║  Iniciando contenedores Docker...                         ║");
    Console.WriteLine("╚═══════════════════════════════════════════════════════════╝");

    try
    {
        // Buscar el archivo docker-compose.yml
        string rutaCompose = Path.Combine(Directory.GetCurrentDirectory(), "..", "Docker");

        if (!File.Exists(Path.Combine(rutaCompose, "docker-compose.yml")))
        {
            Console.WriteLine("[Docker] No se encontro docker-compose.yml. Saltando...");
            return;
        }

        var psi = new ProcessStartInfo
        {
            FileName               = "docker-compose",
            Arguments              = "up -d",
            WorkingDirectory       = rutaCompose,
            RedirectStandardOutput = true,
            RedirectStandardError  = true,
            UseShellExecute        = false,
            CreateNoWindow         = true
        };

        using var proceso = Process.Start(psi);
        if (proceso == null)
        {
            Console.WriteLine("[Docker] No se pudo iniciar docker-compose.");
            return;
        }

        proceso.WaitForExit(60000);
        string salida = proceso.StandardOutput.ReadToEnd();
        string error  = proceso.StandardError.ReadToEnd();

        if (!string.IsNullOrEmpty(salida))
            Console.WriteLine($"[Docker] {salida}");
        if (!string.IsNullOrEmpty(error))
            Console.WriteLine($"[Docker] {error}");

        Console.WriteLine("[Docker] Contenedores listos. Esperando 15 segundos para que arranquen los servicios...");
        Thread.Sleep(15000);
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[Docker] Error al levantar contenedores: {ex.Message}");
        Console.WriteLine("[Docker] Asegurate de tener Docker Desktop abierto.");
    }
}