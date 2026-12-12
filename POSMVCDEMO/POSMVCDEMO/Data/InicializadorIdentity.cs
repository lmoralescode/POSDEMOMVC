
using Microsoft.AspNetCore.Identity;
using PuntoVenta.Models;

namespace PuntoVenta.Data
{
    public static class InicializadorIdentity
    {
        public static async Task InicializarAsync(
            IServiceProvider servicios,
            IConfiguration configuracion,
            ILogger logger)
        {
            using var scope = servicios.CreateScope();

            var roleManager = scope.ServiceProvider
                .GetRequiredService<RoleManager<IdentityRole>>();

            var userManager = scope.ServiceProvider
                .GetRequiredService<UserManager<Usuario>>();

            // CREAR ROLES
            string[] roles = { "Administrador", "Empleado" };

            foreach (var rol in roles)
            {
                if (!await roleManager.RoleExistsAsync(rol))
                {
                    var resultado = await roleManager.CreateAsync(
                        new IdentityRole(rol));

                    if (!resultado.Succeeded)
                    {
                        throw new InvalidOperationException(
                            "No se pudo crear el rol " + rol + ": " +
                            string.Join("; ",
                                resultado.Errors.Select(e => e.Description)));
                    }
                }
            }

            // OBTENER CREDENCIALES PRIVADAS
            var nombre = configuracion["Admin:NombreCompleto"];
            var email = configuracion["Admin:Email"];
            var password = configuracion["Admin:Password"];

            if (string.IsNullOrWhiteSpace(nombre) ||
                string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(password))
            {
                logger.LogWarning(
                    "Faltan las credenciales del administrador.");

                return;
            }

            email = email.Trim();

            // BUSCAR ADMINISTRADOR CON EL NUEVO CORREO
            var usuario = await userManager.FindByEmailAsync(email);

            // SI NO EXISTE, BUSCAR LA CUENTA ANTERIOR
            if (usuario == null)
            {
                usuario = await userManager.FindByEmailAsync(
                    "admin@tudominio.com");
            }

            // CREAR LA CUENTA SI TODAVÍA NO EXISTE
            if (usuario == null)
            {
                usuario = new Usuario
                {
                    UserName = email,
                    Email = email,
                    NombreCompleto = nombre,
                    Activo = true,
                    EmailConfirmed = true,
                    FechaRegistro = DateTime.Now
                };

                var resultado = await userManager.CreateAsync(
                    usuario, password);

                if (!resultado.Succeeded)
                {
                    throw new InvalidOperationException(
                        "No se pudo crear el administrador: " +
                        string.Join("; ",
                            resultado.Errors.Select(e => e.Description)));
                }

                logger.LogInformation(
                    "Se creó el administrador inicial.");
            }
            else
            {
                // ACTUALIZAR LA CUENTA EXISTENTE
                usuario.UserName = email;
                usuario.Email = email;
                usuario.NombreCompleto = nombre;
                usuario.Activo = true;
                usuario.EmailConfirmed = true;

                var resultado = await userManager.UpdateAsync(usuario);

                if (!resultado.Succeeded)
                {
                    throw new InvalidOperationException(
                        "No se pudo actualizar el administrador: " +
                        string.Join("; ",
                            resultado.Errors.Select(e => e.Description)));
                }
            }

            // ACTUALIZAR LA CONTRASEÑA
            var token = await userManager.GeneratePasswordResetTokenAsync(
                usuario);

            var resultadoPassword = await userManager.ResetPasswordAsync(
                usuario,
                token,
                password);

            if (!resultadoPassword.Succeeded)
            {
                throw new InvalidOperationException(
                    "No se pudo actualizar la contraseña: " +
                    string.Join("; ",
                        resultadoPassword.Errors.Select(e => e.Description)));
            }

            // ASEGURAR EL ROL DE ADMINISTRADOR
            if (!await userManager.IsInRoleAsync(
                usuario, "Administrador"))
            {
                var resultadoRol = await userManager.AddToRoleAsync(
                    usuario, "Administrador");

                if (!resultadoRol.Succeeded)
                {
                    throw new InvalidOperationException(
                        "No se pudo asignar el rol Administrador: " +
                        string.Join("; ",
                            resultadoRol.Errors.Select(e => e.Description)));
                }
            }

            logger.LogInformation(
                "La cuenta de administrador fue configurada correctamente.");
        }
    }
}
