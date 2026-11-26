using System.Security.Claims;                 
using Desapeguei.Web.Data;                    
using Desapeguei.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;          

namespace Desapeguei.Web.Controllers
{
    [Authorize]
    public class VenderController : Controller
    {
        private readonly ProdutosApiClient _produtosApi;
        private readonly ApplicationDbContext _context;   

        public VenderController(
            ProdutosApiClient produtosApi,
            ApplicationDbContext context)            
        {
            _produtosApi = produtosApi;
            _context = context;                         
        }

        [HttpGet]
        public IActionResult Index()
        {
            ViewData["TituloSite"] = "DESAPEGUEI";
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(110_000_000)]
        public async Task<IActionResult> Publicar(
            [FromForm] string Titulo,
            [FromForm] string Descricao,
            [FromForm] string Categoria,
            [FromForm] string Preco,
            [FromForm] List<IFormFile>? Imagens,
            [FromForm] IFormFile? Video)
        {
            if (string.IsNullOrWhiteSpace(Titulo) ||
                string.IsNullOrWhiteSpace(Descricao) ||
                string.IsNullOrWhiteSpace(Categoria))
            {
                return BadRequest(new
                {
                    mensagem = "Preencha título, descrição e categoria."
                });
            }

            var precoTexto = Preco
            .Replace("R$", "")
            .Replace(" ", "")
            .Trim();

            if (!decimal.TryParse(
                    precoTexto,
                    System.Globalization.NumberStyles.Number,
                    System.Globalization.CultureInfo.InvariantCulture,
                    out var preco) ||
                preco < 0.05m)
            {
                return BadRequest(new
                {
                    mensagem = "O preço mínimo para publicar é R$ 0,05"
                });
            }

            // descobre o nome de quem está logado
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var dadosVendedor = await _context.DadosPessoais
                .Where(d => d.UserId == userId)
                .Select(d => new
                {
                 d.Nome,
                 d.ApiUsuarioId
                })
                .FirstOrDefaultAsync();

            var nomeVendedor = dadosVendedor?.Nome ?? User.Identity?.Name;
            var vendedorId = dadosVendedor?.ApiUsuarioId;

            var produto = await _produtosApi.PublicarAsync(
                 Titulo,
                 Descricao,
                 Categoria,
                 preco,
                 Imagens,
                 Video,
                 nomeVendedor,
                  vendedorId);

            if (produto == null)
            {
                return StatusCode(502, new
                {
                    mensagem = "A API não conseguiu cadastrar o produto. Verifique a configuração e tente novamente."
                });
            }

            return Ok(new
            {
                mensagem = "Produto publicado com sucesso!",
                id = produto.Id
            });
        }
    }
}