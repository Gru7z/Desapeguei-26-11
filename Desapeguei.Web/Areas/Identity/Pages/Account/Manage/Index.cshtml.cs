using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;

namespace Desapeguei.Web.Areas.Identity.Pages.Account.Manage
{
    public class IndexModel : PageModel
    {
        public string? Email { get; set; }
        public string FotoUrl { get; set; } = "/img/avatar.png";

        [BindProperty]
        public IFormFile? Foto { get; set; }

        public void OnGet()
        {
            Email = User.Identity?.Name;

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!string.IsNullOrEmpty(userId))
            {
                var pasta = Path.Combine(
                    Directory.GetCurrentDirectory(),
                    "wwwroot",
                    "uploads",
                    "perfil"
                );

                var extensoes = new[] { ".jpg", ".jpeg", ".png", ".webp" };

                foreach (var ext in extensoes)
                {
                    var arquivo = Path.Combine(pasta, userId + ext);

                    if (System.IO.File.Exists(arquivo))
                    {
                        FotoUrl = $"/uploads/perfil/{userId}{ext}";
                        break;
                    }
                }
            }
        }

        public async Task<IActionResult> OnPostAsync()
        {
            Email = User.Identity?.Name;

            if (Foto == null || Foto.Length == 0)
            {
                ModelState.AddModelError("", "Selecione uma foto.");
                OnGet();
                return Page();
            }

            if (Foto.Length > 5 * 1024 * 1024)
            {
                ModelState.AddModelError("", "A imagem deve ter no máximo 5 MB.");
                OnGet();
                return Page();
            }

            var extensao = Path.GetExtension(Foto.FileName).ToLowerInvariant();
            var extensoesPermitidas = new[] { ".jpg", ".jpeg", ".png", ".webp" };

            if (!extensoesPermitidas.Contains(extensao))
            {
                ModelState.AddModelError("", "Formato de imagem inválido.");
                OnGet();
                return Page();
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var pasta = Path.Combine(
                Directory.GetCurrentDirectory(),
                "wwwroot",
                "uploads",
                "perfil"
            );

            Directory.CreateDirectory(pasta);

            var caminho = Path.Combine(pasta, userId + extensao);

            // Remove a foto anterior, caso tenha outra extensão.
            foreach (var ext in extensoesPermitidas)
            {
                var antigo = Path.Combine(pasta, userId + ext);

                if (System.IO.File.Exists(antigo))
                    System.IO.File.Delete(antigo);
            }

            using (var stream = new FileStream(caminho, FileMode.Create))
            {
                await Foto.CopyToAsync(stream);
            }

            return RedirectToPage();
        }
    }
}
