using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text.Json;
using Desapeguei.Web.Data;
using Desapeguei.Web.Models;
using Desapeguei.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Desapeguei.Web.Controllers
{
    [Authorize]
    public class PagamentoController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ProdutosApiClient _produtosApi;

        public PagamentoController(
            ApplicationDbContext context,
            ProdutosApiClient produtosApi)
        {
            _context = context;
            _produtosApi = produtosApi;
        }

        public IActionResult Index()
        {
            ViewData["TituloSite"] = "PAGAMENTO";
            return View();
        }

        public IActionResult CartaoCredito()
        {
            ViewData["TituloSite"] = "PAGAMENTO";
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Finalizar(
            [FromBody] FinalizarCompraRequest request)
        {
            if (request?.Produtos == null ||
                request.Produtos.Count == 0)
            {
                return BadRequest(new
                {
                    sucesso = false,
                    mensagem = "O carrinho está vazio."
                });
            }

            string? usuarioId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(usuarioId))
                return Unauthorized();

            if (request.FormaPagamento != "pix" &&
                request.FormaPagamento != "cartao" &&
                request.FormaPagamento != "boleto")
            {
                return BadRequest(new
                {
                    sucesso = false,
                    mensagem = "Forma de pagamento inválida."
                });
            }

            // Busca o ID correspondente do usuário na API
            var dadosPessoais = await _context.DadosPessoais
                .FirstOrDefaultAsync(d => d.UserId == usuarioId);

            if (dadosPessoais?.ApiUsuarioId == null)
            {
                return BadRequest(new
                {
                    sucesso = false,
                    mensagem = "Não foi possível identificar sua conta na API."
                });
            }

            decimal total = 0;
            var produtosVerificados = new List<object>();
            var idsUtilizados = new HashSet<Guid>();

            foreach (var item in request.Produtos)
            {
                if (!Guid.TryParse(item.Id, out Guid produtoId))
                {
                    return BadRequest(new
                    {
                        sucesso = false,
                        mensagem = "Identificação de produto inválida."
                    });
                }

                if (!idsUtilizados.Add(produtoId))
                {
                    return BadRequest(new
                    {
                        sucesso = false,
                        mensagem = "Produto duplicado no carrinho."
                    });
                }

                if (item.Quantidade != 1)
                {
                    return BadRequest(new
                    {
                        sucesso = false,
                        mensagem = "Cada anúncio representa uma unidade."
                    });
                }

                // Busca o produto verdadeiro na API
                var produto = await _produtosApi.ObterPorIdAsync(
                    produtoId);

                if (produto == null)
                {
                    return NotFound(new
                    {
                        sucesso = false,
                        mensagem = "Um dos produtos não foi encontrado."
                    });
                }

                if (!produto.Disponivel)
                {
                    return Conflict(new
                    {
                        sucesso = false,
                        mensagem = $"O produto {produto.Titulo} não está mais disponível."
                    });
                }

                // Ninguém pode comprar o próprio anúncio
                if (produto.VendedorId.HasValue &&
                    produto.VendedorId.Value == dadosPessoais.ApiUsuarioId.Value)
                {
                    return BadRequest(new
                    {
                        sucesso = false,
                        mensagem = $"Você não pode comprar o seu próprio produto ({produto.Titulo}). Remova-o do carrinho."
                    });
                }

                // Usa o preço cadastrado na API
                total += produto.Preco;

                produtosVerificados.Add(new
                {
                    Id = produto.Id,
                    Nome = produto.Titulo,
                    Preco = produto.Preco,
                    Quantidade = 1,
                    ImagemUrl = produto.ImagemUrl
                });
            }

            // Registra todos os produtos como vendas na API
            var resultadoVendas = await _produtosApi.RegistrarComprasAsync(
                idsUtilizados.ToList(),
                dadosPessoais.ApiUsuarioId.Value);

            if (!resultadoVendas.Sucesso)
            {
                return Conflict(new
                {
                    sucesso = false,
                    mensagem = resultadoVendas.Erro
                });
            }

            var compra = new Compra
            {
                UsuarioId = usuarioId,
                DataCompra = DateTime.Now,
                ValorTotal = total,
                FormaPagamento = request.FormaPagamento,
                ProdutosJson = JsonSerializer.Serialize(
                    produtosVerificados),
                Status = "Aprovada"
            };

            _context.Compras.Add(compra);

            await _context.SaveChangesAsync();

            return Ok(new
            {
                sucesso = true,
                mensagem = "Compra registrada com sucesso!",
                compraId = compra.Id,
                valorTotal = total
            });
        }
    }

    public class FinalizarCompraRequest
    {
        public string FormaPagamento { get; set; } = string.Empty;

        public List<ProdutoCompraRequest> Produtos { get; set; } = new();
    }

    public class ProdutoCompraRequest
    {
        public string Id { get; set; } = string.Empty;

        public string Nome { get; set; } = string.Empty;

        public decimal Preco { get; set; }

        public int Quantidade { get; set; }
    }
}