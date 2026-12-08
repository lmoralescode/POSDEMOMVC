using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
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

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
