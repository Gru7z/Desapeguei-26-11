using Desapeguei.Web.Data;
using Desapeguei.Web.Models;
using Desapeguei.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using System.Security.Claims;

namespace Desapeguei.Web.Controllers
{
    public class HomeController : Controller
    {
        private readonly ProdutosApiClient _produtosApi;
        private readonly IConfiguration _configuration;
        private readonly ApplicationDbContext _context;

        public HomeController(
            ProdutosApiClient produtosApi,
            IConfiguration configuration,
            ApplicationDbContext context)
        {
            _produtosApi = produtosApi;
            _configuration = configuration;
            _context = context;
        }

        public async Task<IActionResult> Index(string? categoria)
        {
            ViewData["TituloSite"] = string.IsNullOrWhiteSpace(categoria)
                ? "DESAPEGUEI"
                : categoria.ToUpper();

            ViewData["CategoriaFiltro"] = categoria;
            ViewData["ApiBaseUrl"] = _configuration["ApiBaseUrl"];

            // Id do usuário logado na API (usado para bloquear a compra do próprio anúncio)
            var identityId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!string.IsNullOrEmpty(identityId))
            {
                ViewData["ApiUsuarioId"] = await _context.DadosPessoais
                    .Where(d => d.UserId == identityId)
                    .Select(d => d.ApiUsuarioId)
                    .FirstOrDefaultAsync();
            }

            var produtos =
                await _produtosApi.ListarDisponiveisAsync(categoria);

            return View(produtos);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(
            Duration = 0,
            Location = ResponseCacheLocation.None,
            NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id
                    ?? HttpContext.TraceIdentifier
            });
        }
    }
}