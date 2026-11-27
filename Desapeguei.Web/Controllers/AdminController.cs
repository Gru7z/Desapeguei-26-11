using Desapeguei.Web.Data;
using Desapeguei.Web.Models;
using Desapeguei.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace Desapeguei.Web.Controllers
{
    // Painel exclusivo do administrador: só quem estiver no papel "Admin"
    // consegue ver, editar ou apagar qualquer produto cadastrado no site.
    //
    // Antes esse controller acessava o banco de produtos direto (EF).
    // Agora os produtos vivem na Desapeguei.Api, então tudo aqui passa
    // pelo ProdutosApiClient (chamadas HTTP para a API).
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ProdutosApiClient _api;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly ApplicationDbContext _db;

        public AdminController(
            ProdutosApiClient api,
            UserManager<IdentityUser> userManager,
            ApplicationDbContext db)
        {
            _api = api;
            _userManager = userManager;
            _db = db;
        }

        // GET /Admin
        // Lista TODOS os produtos cadastrados (inclusive os indisponíveis/ocultos)
        public async Task<IActionResult> Index(string? busca)
        {
            ViewData["TituloSite"] = "PAINEL ADMIN";

            var produtos = await _api.ListarTodosAsync(busca);

            ViewData["Busca"] = busca;
            ViewData["TotalProdutos"] = produtos.Count;

            return View(produtos);
        }

        // GET /Admin/Editar/{id}
        public async Task<IActionResult> Editar(Guid id)
        {
            ViewData["TituloSite"] = "EDITAR PRODUTO";

            var produto = await _api.ObterPorIdAsync(id);
            if (produto == null) return NotFound();

            return View(produto);
        }

        // POST /Admin/Editar/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Editar(Guid id, Produto produtoEditado, IFormFile? novaImagem)
        {
            if (id != produtoEditado.Id) return NotFound();


            // Corrige a leitura do preço na edição
            var precoTexto = Request.Form["Preco"].ToString();

            if (precoTexto.Contains(","))
            {
                decimal.TryParse(
                    precoTexto,
                    NumberStyles.Number,
                    new CultureInfo("pt-BR"),
                    out var precoCorrigido);

                produtoEditado.Preco = precoCorrigido;
            }
            else
            {
                decimal.TryParse(
                    precoTexto,
                    NumberStyles.Number,
                    CultureInfo.InvariantCulture,
                    out var precoCorrigido);

                produtoEditado.Preco = precoCorrigido;
            }

            // Remove a validação de campos que não fazem parte do formulário de edição
            ModelState.Remove(nameof(Produto.CriadoPor));
            ModelState.Remove(nameof(Produto.ImagemUrl));
            ModelState.Remove(nameof(Produto.Preco)); // o preço já foi lido manualmente acima

            if (produtoEditado.Preco < 0.01m || produtoEditado.Preco > 999999m)
                ModelState.AddModelError(nameof(Produto.Preco), "O preço deve ser maior que zero.");

            if (!ModelState.IsValid)
            {
                ViewData["TituloSite"] = "EDITAR PRODUTO";
                return View(produtoEditado);
            }

            var resultado = await _api.AtualizarAsync(
    id,
    produtoEditado,
    novaImagem);

            if (!resultado.Sucesso)
            {
                ModelState.AddModelError(
                    string.Empty,
                    $"Não foi possível atualizar o produto: {resultado.Erro}");

                ViewData["TituloSite"] = "EDITAR PRODUTO";
                return View(produtoEditado);
            }

            TempData["MensagemAdmin"] =
                $"Produto \"{resultado.Produto?.Titulo ?? produtoEditado.Titulo}\" atualizado com sucesso.";

            return RedirectToAction(nameof(Index));
        }

        // POST /Admin/Apagar/{id}
        // POST /Admin/Apagar/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Apagar(Guid id)
        {
            var produto = await _api.ObterPorIdAsync(id);

            var (sucesso, erro) = await _api.ApagarAsync(id);

            if (sucesso)
                TempData["MensagemAdmin"] = $"Produto \"{produto?.Titulo}\" apagado com sucesso.";
            else
                TempData["ErroAdmin"] = $"Não foi possível apagar o produto: {erro}";

            return RedirectToAction(nameof(Index));
        }

        // POST /Admin/AlternarDisponibilidade/{id}
        // Oculta/exibe o produto no site sem precisar apagar
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AlternarDisponibilidade(Guid id)
        {
            await _api.AlternarDisponibilidadeAsync(id);

            return RedirectToAction(nameof(Index));
        }

        // GET /Admin/Usuarios
        public async Task<IActionResult> Usuarios(string? busca)
        {
            ViewData["TituloSite"] = "PAINEL ADMIN";
            ViewData["AbaAtiva"] = "Usuarios";
            ViewData["Busca"] = busca;

            var idLogado = _userManager.GetUserId(User);

            var contas = await _userManager.Users
                .OrderBy(u => u.Email)
                .ToListAsync();

            var dados = (await _db.DadosPessoais.ToListAsync())
                .GroupBy(d => d.UserId)
                .ToDictionary(g => g.Key, g => g.First());

            var admins = (await _userManager.GetUsersInRoleAsync(Desapeguei.Web.Data.Admin.AdminRole))
                .Select(a => a.Id)
                .ToHashSet();

            var agora = DateTimeOffset.UtcNow;

            var usuarios = contas.Select(c =>
            {
                dados.TryGetValue(c.Id, out var d);

                return new UsuarioAdminViewModel
                {
                    Id = c.Id,
                    Email = c.Email ?? c.UserName ?? "",
                    Nome = d?.Nome ?? "",
                    Telefone = d?.Telefone ?? "",
                    Admin = admins.Contains(c.Id),
                    Ativo = !(c.LockoutEnabled && c.LockoutEnd.HasValue && c.LockoutEnd > agora),
                    EhVoceMesmo = c.Id == idLogado
                };
            }).ToList();

            if (!string.IsNullOrWhiteSpace(busca))
            {
                var termo = busca.Trim();

                usuarios = usuarios.Where(u =>
                    u.Email.Contains(termo, StringComparison.OrdinalIgnoreCase) ||
                    u.Nome.Contains(termo, StringComparison.OrdinalIgnoreCase) ||
                    u.Telefone.Contains(termo, StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            return View(usuarios);
        }

        // POST /Admin/AlternarUsuario/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AlternarUsuario(string id, string? busca)
        {
            var usuario = await _userManager.FindByIdAsync(id);

            if (usuario == null)
            {
                TempData["ErroAdmin"] = "Usuário não encontrado.";
                return RedirectToAction(nameof(Usuarios), new { busca });
            }

            if (usuario.Id == _userManager.GetUserId(User))
            {
                TempData["ErroAdmin"] = "Você não pode desativar a sua própria conta.";
                return RedirectToAction(nameof(Usuarios), new { busca });
            }

            var estavaAtivo = !await _userManager.IsLockedOutAsync(usuario);
            IdentityResult resultado;

            if (estavaAtivo)
            {
                await _userManager.SetLockoutEnabledAsync(usuario, true);
                resultado = await _userManager.SetLockoutEndDateAsync(usuario, DateTimeOffset.MaxValue);

                if (resultado.Succeeded)
                    await _userManager.UpdateSecurityStampAsync(usuario);
            }
            else
            {
                resultado = await _userManager.SetLockoutEndDateAsync(usuario, null);
                await _userManager.ResetAccessFailedCountAsync(usuario);
            }

            if (!resultado.Succeeded)
            {
                TempData["ErroAdmin"] = "Não foi possível alterar o status do usuário.";
                return RedirectToAction(nameof(Usuarios), new { busca });
            }

            TempData["MensagemAdmin"] = estavaAtivo
                ? $"Conta de \"{usuario.Email}\" desativada com sucesso."
                : $"Conta de \"{usuario.Email}\" reativada com sucesso.";

            return RedirectToAction(nameof(Usuarios), new { busca });
        }

        // POST /Admin/AlternarAdmin/{id}
        // Dá ou remove o papel "Admin" de um usuário
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AlternarAdmin(string id, string? busca)
        {
            var usuario = await _userManager.FindByIdAsync(id);

            if (usuario == null)
            {
                TempData["ErroAdmin"] = "Usuário não encontrado.";
                return RedirectToAction(nameof(Usuarios), new { busca });
            }

            if (usuario.Id == _userManager.GetUserId(User))
            {
                TempData["ErroAdmin"] = "Você não pode alterar o seu próprio acesso de admin.";
                return RedirectToAction(nameof(Usuarios), new { busca });
            }

            var papel = Desapeguei.Web.Data.Admin.AdminRole;
            var eraAdmin = await _userManager.IsInRoleAsync(usuario, papel);

            if (!eraAdmin && await _userManager.IsLockedOutAsync(usuario))
            {
                TempData["ErroAdmin"] = "Reative a conta antes de torná-la admin.";
                return RedirectToAction(nameof(Usuarios), new { busca });
            }

            var resultado = eraAdmin
                ? await _userManager.RemoveFromRoleAsync(usuario, papel)
                : await _userManager.AddToRoleAsync(usuario, papel);

            if (!resultado.Succeeded)
            {
                TempData["ErroAdmin"] = "Não foi possível alterar o acesso de admin.";
                return RedirectToAction(nameof(Usuarios), new { busca });
            }

            TempData["MensagemAdmin"] = eraAdmin
                ? $"\"{usuario.Email}\" não é mais admin."
                : $"\"{usuario.Email}\" agora é admin.";

            return RedirectToAction(nameof(Usuarios), new { busca });
        }
    }
}
