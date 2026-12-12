
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PuntoVenta.Data;
using PuntoVenta.Models;
using System.Globalization;

var builder = WebApplication.CreateBuilder(args);

Console.WriteLine("========== USER SECRETS ==========");
Console.WriteLine("Nombre: " +
    (!string.IsNullOrWhiteSpace(builder.Configuration["Admin:NombreCompleto"])
        ? "CARGADO" : "NO CARGADO"));

Console.WriteLine("Email: " +
    (!string.IsNullOrWhiteSpace(builder.Configuration["Admin:Email"])
        ? "CARGADO" : "NO CARGADO"));

Console.WriteLine("Password: " +
    (!string.IsNullOrWhiteSpace(builder.Configuration["Admin:Password"])
        ? "CARGADO" : "NO CARGADO"));

Console.WriteLine("=================================");

// CREAR CARPETA PARA LA BASE DE DATOS
var carpetaDatos = Path.Combine(
    builder.Environment.ContentRootPath,
    "App_Data"
);

Directory.CreateDirectory(carpetaDatos);

// CONFIGURAR RUTA DE SQLITE
var conexion = new SqliteConnectionStringBuilder(
    builder.Configuration.GetConnectionString("ConexionSQLite")
)
{
    DataSource = Path.Combine(carpetaDatos, "PuntoVenta.db")
}.ToString();

// REGISTRAR CONTEXTO DE BASE DE DATOS
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(conexion));

// CONFIGURAR ASP.NET CORE IDENTITY
builder.Services
    .AddIdentity<Usuario, IdentityRole>(options =>
    {
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireNonAlphanumeric = false;

        options.User.RequireUniqueEmail = true;

        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan =
            TimeSpan.FromMinutes(15);
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

// CONFIGURAR RUTAS DEL LOGIN
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Usuarios/Login";
    options.AccessDeniedPath = "/Usuarios/AccesoDenegado";
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
});

// SERVICIOS MVC
builder.Services.AddControllersWithViews();

var app = builder.Build();

// CONFIGURAR CULTURA PARA INTERPRETAR DECIMALES
var cultura = CultureInfo.GetCultureInfo("en-US");

var opcionesCultura = new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(cultura),
    SupportedCultures = new List<CultureInfo> { cultura },
    SupportedUICultures = new List<CultureInfo> { cultura }
};

// CONFIGURAR PIPELINE
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

// CULTURA
app.UseRequestLocalization(opcionesCultura);

app.UseRouting();

// AUTENTICACIÓN Y AUTORIZACIÓN
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// INICIALIZAR ROLES Y ADMINISTRADOR
using (var scope = app.Services.CreateScope())
{
    var servicios = scope.ServiceProvider;

    var logger = servicios.GetRequiredService<
        ILoggerFactory>().CreateLogger("InicializadorIdentity");

    await InicializadorIdentity.InicializarAsync(
        servicios,
        app.Configuration,
        logger);
}

app.Run();
