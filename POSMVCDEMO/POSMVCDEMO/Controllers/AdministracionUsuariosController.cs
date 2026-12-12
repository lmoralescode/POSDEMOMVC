
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PuntoVenta.Models;
using System.ComponentModel.DataAnnotations;

namespace POSMVCDEMO.Controllers
{
    [Authorize(Roles = "Administrador")]
    public class AdministracionUsuariosController : Controller
    {
        private readonly UserManager<Usuario> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public AdministracionUsuariosController(
            UserManager<Usuario> userManager,
            RoleManager<IdentityRole> roleManager)
        {
            _userManager = userManager;
            _roleManager = roleManager;
        }

        // LISTADO DE USUARIOS
        public async Task<IActionResult> Index()
        {
            var usuarios = await _userManager.Users
                .OrderBy(u => u.NombreCompleto)
                .ToListAsync();

            var resultado = new List<UsuarioListadoViewModel>();

            foreach (var usuario in usuarios)
            {
                var roles = await _userManager.GetRolesAsync(usuario);

                resultado.Add(new UsuarioListadoViewModel
                {
                    Id = usuario.Id,
                    NombreCompleto = usuario.NombreCompleto,
                    Email = usuario.Email ?? "",
                    UserName = usuario.UserName ?? "",
                    Activo = usuario.Activo,
                    FechaRegistro = usuario.FechaRegistro,
                    Rol = roles.FirstOrDefault() ?? "Sin rol"
                });
            }

            return View(resultado);
        }

        // MOSTRAR FORMULARIO DE REGISTRO
        [HttpGet]
        public IActionResult Crear()
        {
            return View();
        }

        // REGISTRAR NUEVO USUARIO
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Crear(CrearUsuarioViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            if (model.Rol != "Administrador" &&
                model.Rol != "Empleado")
            {
                ModelState.AddModelError(
                    nameof(model.Rol),
                    "Seleccione un rol válido.");

                return View(model);
            }

            var correo = model.Email.Trim();

            var existente = await _userManager.FindByEmailAsync(correo);

            if (existente != null)
            {
                ModelState.AddModelError(
                    nameof(model.Email),
                    "Este correo electrónico ya está registrado.");

                return View(model);
            }

            var usuario = new Usuario
            {
                NombreCompleto = model.NombreCompleto.Trim(),
                Email = correo,
                UserName = correo,
                Activo = true,
                FechaRegistro = DateTime.Now,
                EmailConfirmed = true
            };

            var resultado = await _userManager.CreateAsync(
                usuario,
                model.Password);

            if (!resultado.Succeeded)
            {
                foreach (var error in resultado.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);

                return View(model);
            }

            if (!await _roleManager.RoleExistsAsync(model.Rol))
            {
                await _userManager.DeleteAsync(usuario);

                ModelState.AddModelError(
                    string.Empty,
                    "El rol seleccionado no existe en el sistema.");

                return View(model);
            }

            var resultadoRol = await _userManager.AddToRoleAsync(
                usuario,
                model.Rol);

            if (!resultadoRol.Succeeded)
            {
                await _userManager.DeleteAsync(usuario);

                foreach (var error in resultadoRol.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);

                return View(model);
            }

            TempData["Mensaje"] = "Usuario registrado correctamente.";

            return RedirectToAction(nameof(Index));
        }

        // MOSTRAR FORMULARIO DE EDICIÓN
        [HttpGet]
        public async Task<IActionResult> Editar(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return NotFound();

            var usuario = await _userManager.FindByIdAsync(id);

            if (usuario == null)
                return NotFound();

            var roles = await _userManager.GetRolesAsync(usuario);

            var model = new EditarUsuarioViewModel
            {
                Id = usuario.Id,
                NombreCompleto = usuario.NombreCompleto,
                Email = usuario.Email ?? "",
                UserName = usuario.UserName ?? "",
                Rol = roles.FirstOrDefault() ?? "Empleado"
            };

            return View(model);
        }

        // GUARDAR CAMBIOS DEL USUARIO
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Editar(EditarUsuarioViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            if (model.Rol != "Administrador" &&
                model.Rol != "Empleado")
            {
                ModelState.AddModelError(
                    nameof(model.Rol),
                    "Seleccione un rol válido.");

                return View(model);
            }

            var usuario = await _userManager.FindByIdAsync(model.Id);

            if (usuario == null)
                return NotFound();

            var idActual = _userManager.GetUserId(User);

            bool esSuPropiaCuenta = usuario.Id == idActual;

            var rolesActuales = await _userManager.GetRolesAsync(usuario);

            bool esAdministrador = rolesActuales.Contains("Administrador");

            if (esSuPropiaCuenta && model.Rol != "Administrador")
            {
                ModelState.AddModelError(
                    nameof(model.Rol),
                    "No puedes quitarte tu propio rol de Administrador.");

                return View(model);
            }

            if (esAdministrador && model.Rol != "Administrador")
            {
                var administradores = await _userManager
                    .GetUsersInRoleAsync("Administrador");

                if (administradores.Count <= 1)
                {
                    ModelState.AddModelError(
                        nameof(model.Rol),
                        "No puedes quitar el último Administrador del sistema.");

                    return View(model);
                }
            }

            usuario.NombreCompleto = model.NombreCompleto.Trim();

            var resultadoUsuario = await _userManager.UpdateAsync(usuario);

            if (!resultadoUsuario.Succeeded)
            {
                foreach (var error in resultadoUsuario.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);

                return View(model);
            }

            var nuevoCorreo = model.Email.Trim();

            if (!string.Equals(
                usuario.Email,
                nuevoCorreo,
                StringComparison.OrdinalIgnoreCase))
            {
                var resultadoCorreo = await _userManager.SetEmailAsync(
                    usuario,
                    nuevoCorreo);

                if (!resultadoCorreo.Succeeded)
                {
                    foreach (var error in resultadoCorreo.Errors)
                        ModelState.AddModelError(nameof(model.Email), error.Description);

                    return View(model);
                }
            }

            var nuevoNombreUsuario = model.UserName.Trim();

            if (!string.Equals(
                usuario.UserName,
                nuevoNombreUsuario,
                StringComparison.OrdinalIgnoreCase))
            {
                var resultadoNombre = await _userManager.SetUserNameAsync(
                    usuario,
                    nuevoNombreUsuario);

                if (!resultadoNombre.Succeeded)
                {
                    foreach (var error in resultadoNombre.Errors)
                        ModelState.AddModelError(nameof(model.UserName), error.Description);

                    return View(model);
                }
            }

            if (!rolesActuales.Contains(model.Rol))
            {
                var quitarRoles = await _userManager.RemoveFromRolesAsync(
                    usuario,
                    rolesActuales);

                if (!quitarRoles.Succeeded)
                {
                    foreach (var error in quitarRoles.Errors)
                        ModelState.AddModelError(string.Empty, error.Description);

                    return View(model);
                }

                var agregarRol = await _userManager.AddToRoleAsync(
                    usuario,
                    model.Rol);

                if (!agregarRol.Succeeded)
                {
                    foreach (var error in agregarRol.Errors)
                        ModelState.AddModelError(string.Empty, error.Description);

                    return View(model);
                }
            }

            TempData["Mensaje"] = "Usuario actualizado correctamente.";

            return RedirectToAction(nameof(Index));
        }

        // ACTIVAR O DESACTIVAR USUARIO
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CambiarEstado(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return NotFound();

            var usuario = await _userManager.FindByIdAsync(id);

            if (usuario == null)
                return NotFound();

            var idActual = _userManager.GetUserId(User);

            if (usuario.Id == idActual && usuario.Activo)
            {
                TempData["Error"] =
                    "No puedes desactivar tu propia cuenta.";

                return RedirectToAction(nameof(Index));
            }

            if (usuario.Activo)
            {
                var roles = await _userManager.GetRolesAsync(usuario);

                if (roles.Contains("Administrador"))
                {
                    var administradores = await _userManager
                        .GetUsersInRoleAsync("Administrador");

                    var administradoresActivos = administradores
                        .Count(u => u.Activo);

                    if (administradoresActivos <= 1)
                    {
                        TempData["Error"] =
                            "No puedes desactivar al último Administrador activo del sistema.";

                        return RedirectToAction(nameof(Index));
                    }
                }
            }

            usuario.Activo = !usuario.Activo;

            var resultado = await _userManager.UpdateAsync(usuario);

            if (!resultado.Succeeded)
            {
                TempData["Error"] =
                    "No se pudo cambiar el estado del usuario.";

                return RedirectToAction(nameof(Index));
            }

            await _userManager.UpdateSecurityStampAsync(usuario);

            TempData["Mensaje"] = usuario.Activo
                ? "Usuario activado correctamente."
                : "Usuario desactivado correctamente.";

            return RedirectToAction(nameof(Index));
        }
    }

    // MODELO PARA CREAR USUARIOS
    public class CrearUsuarioViewModel
    {
        [Required(ErrorMessage = "El nombre completo es obligatorio.")]
        [StringLength(100)]
        public string NombreCompleto { get; set; } = string.Empty;

        [Required(ErrorMessage = "El correo es obligatorio.")]
        [EmailAddress(ErrorMessage = "Introduce un correo válido.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "La contraseña es obligatoria.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Confirma la contraseña.")]
        [DataType(DataType.Password)]
        [Compare(nameof(Password),
            ErrorMessage = "Las contraseñas no coinciden.")]
        public string ConfirmarPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Seleccione un rol.")]
        public string Rol { get; set; } = "Empleado";
    }

    // MODELO PARA MOSTRAR USUARIOS
    public class UsuarioListadoViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string NombreCompleto { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public bool Activo { get; set; }
        public DateTime FechaRegistro { get; set; }
        public string Rol { get; set; } = string.Empty;
    }

    // MODELO PARA EDITAR USUARIOS
    public class EditarUsuarioViewModel
    {
        [Required]
        public string Id { get; set; } = string.Empty;

        [Required(ErrorMessage = "El nombre completo es obligatorio.")]
        [StringLength(100)]
        public string NombreCompleto { get; set; } = string.Empty;

        [Required(ErrorMessage = "El correo es obligatorio.")]
        [EmailAddress(ErrorMessage = "Introduce un correo válido.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "El nombre de usuario es obligatorio.")]
        [StringLength(256)]
        public string UserName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Seleccione un rol.")]
        public string Rol { get; set; } = "Empleado";
    }
}
