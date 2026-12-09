using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PlataformaCreditosWeb.Data;
using PlataformaCreditosWeb.Models;

var builder = WebApplication.CreateBuilder(args);


var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddDefaultIdentity<IdentityUser>(options => options.SignIn.RequireConfirmedAccount = true)
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();
builder.Services.AddControllersWithViews();

builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = builder.Configuration["Redis:ConnectionString"];
    options.InstanceName = "CreditosApp_";
});

builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

builder.Services.AddHttpContextAccessor();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");

    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
app.UseSession();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapRazorPages();


// SCRIPT DE DATOS INICIALES (Analista, Clientes y Solicitudes)
using (var scope = app.Services.CreateScope())
{
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

    // La contraseña de los usuarios de demo se lee de la configuración (user-secrets o variable de entorno Seed__Password).
    // Si no está definida, no se crean usuarios de demo.
    var seedPassword = app.Configuration["Seed:Password"];
    var crearUsuariosDemo = !string.IsNullOrWhiteSpace(seedPassword);

    // 1. Crear rol Analista
    if (!await roleManager.RoleExistsAsync("Analista"))
        await roleManager.CreateAsync(new IdentityRole("Analista"));


    if (crearUsuariosDemo && await userManager.FindByEmailAsync("analista@banco.com") == null)
    {
        var analista = new IdentityUser { UserName = "analista@banco.com", Email = "analista@banco.com", EmailConfirmed = true };
        await userManager.CreateAsync(analista, seedPassword!);
        await userManager.AddToRoleAsync(analista, "Analista");
    }


    if (crearUsuariosDemo && !dbContext.Clientes.Any())
    {

        var c1User = new IdentityUser { UserName = "cliente1@banco.com", Email = "cliente1@banco.com", EmailConfirmed = true };
        await userManager.CreateAsync(c1User, seedPassword!);
        var cliente1 = new Cliente { UsuarioId = c1User.Id, IngresosMensuales = 2000, Activo = true };
        dbContext.Clientes.Add(cliente1);


        var c2User = new IdentityUser { UserName = "cliente2@banco.com", Email = "cliente2@banco.com", EmailConfirmed = true };
        await userManager.CreateAsync(c2User, seedPassword!);
        var cliente2 = new Cliente { UsuarioId = c2User.Id, IngresosMensuales = 5000, Activo = true };
        dbContext.Clientes.Add(cliente2);

        await dbContext.SaveChangesAsync();


        dbContext.SolicitudesCredito.Add(new SolicitudCredito { ClienteId = cliente1.Id, MontoSolicitado = 1500, Estado = "Pendiente", FechaSolicitud = DateTime.Now });
        dbContext.SolicitudesCredito.Add(new SolicitudCredito { ClienteId = cliente2.Id, MontoSolicitado = 10000, Estado = "Aprobado", FechaSolicitud = DateTime.Now.AddDays(-2) });

        await dbContext.SaveChangesAsync();
    }
}

app.Run();
