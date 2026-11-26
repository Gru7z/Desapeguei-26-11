
using Desapeguei.Web.Data;
using Desapeguei.Web.Models;
using Desapeguei.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System.Security.Claims;

namespace Desapeguei.Web.Areas.Identity.Pages.Account.Manage
{
    [Authorize]
    public class MinhasVendasModel : PageModel
    {
        private readonly ProdutosApiClient _produtosApi;
        private readonly IConfiguration _configuration;
        private readonly ApplicationDbContext _context;

        public MinhasVendasModel(
            ProdutosApiClient produtosApi,
            IConfiguration configuration,
            ApplicationDbContext context)
        {
            _produtosApi = produtosApi;
            _configuration = configuration;
            _context = context;
        }

        public List<Produto> Produtos { get; set; } = new();

        public async Task OnGetAsync()
        {
            var usuarioId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(usuarioId))
                return;

            // Na API o vendedor é identificado pelo ID do usuário da API
            // (o mesmo usado nas compras e avaliações), e não pelo ID do Identity.
            var apiUsuarioId = await _context.DadosPessoais
                .Where(d => d.UserId == usuarioId)
                .Select(d => d.ApiUsuarioId)
                .FirstOrDefaultAsync();

            if (apiUsuarioId == null)
                return;

            Produtos = await _produtosApi.ListarMinhasVendasAsync(
                apiUsuarioId.Value);
        }

        public string? ObterImagemUrl(string? imagemUrl)
        {
            if (string.IsNullOrWhiteSpace(imagemUrl))
                return null;

            if (Uri.TryCreate(
                imagemUrl,
                UriKind.Absolute,
                out _))
            {
                return imagemUrl;
            }

            var apiBaseUrl = _configuration["ApiBaseUrl"];

            if (string.IsNullOrWhiteSpace(apiBaseUrl))
                return imagemUrl;

            return $"{apiBaseUrl.TrimEnd('/')}/{imagemUrl.TrimStart('/')}";
        }
    }
}
