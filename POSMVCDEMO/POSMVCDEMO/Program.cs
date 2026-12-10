
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using Microsoft.AspNetCore.Localization;
using System.Globalization;
using PuntoVenta.Data;

var builder = WebApplication.CreateBuilder(args);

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

// Add services to the container.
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

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

// IMPORTANTE: ANTES DE USE ROUTING
app.UseRequestLocalization(opcionesCultura);

app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
