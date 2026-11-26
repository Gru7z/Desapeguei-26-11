
using System.Security.Cryptography;
using System.Text;
using Desapeguei.Api.Data;
using Desapeguei.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Desapeguei.Api.Controllers
{
    [ApiController]
    [Route("api/avaliacoes")]
    public class AvaliacoesController : ControllerBase
    {
        private readonly ProdutoContext _context;
        private readonly IConfiguration _configuration;

        public AvaliacoesController(
            ProdutoContext context,
            IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        // POST: api/avaliacoes/interno
        [HttpPost("interno")]
        public async Task<IActionResult> Avaliar(
            [FromHeader(Name = "X-Internal-Api-Key")] string? chave,
            [FromBody] AvaliacaoInput input)
        {
            if (!ValidarChave(chave))
                return Unauthorized();

            if (input.ProdutoId == Guid.Empty ||
                input.CompradorId == Guid.Empty)
            {
                return BadRequest(new
                {
                    mensagem = "Dados da avaliação inválidos."
                });
            }

            if (input.Nota < 1 || input.Nota > 5)
            {
                return BadRequest(new
                {
                    mensagem = "A nota deve ser de 1 a 5 estrelas."
                });
            }

            if (string.IsNullOrWhiteSpace(input.Comentario) ||
                input.Comentario.Trim().Length > 500)
            {
                return BadRequest(new
                {
                    mensagem = "Escreva um comentário de até 500 caracteres."
                });
            }

            var venda = await _context.Vendas
                .Include(v => v.Produto)
                .FirstOrDefaultAsync(v =>
                    v.ProdutoId == input.ProdutoId &&
                    v.CompradorId == input.CompradorId);

            if (venda == null)
            {
                return BadRequest(new
                {
                    mensagem = "Somente quem comprou o produto pode avaliar."
                });
            }

            if (venda.Produto?.VendedorId == null)
            {
                return BadRequest(new
                {
                    mensagem = "Não foi possível identificar o vendedor."
                });
            }

            var vendedorId = venda.Produto.VendedorId.Value;

            if (vendedorId == input.CompradorId)
            {
                return BadRequest(new
                {
                    mensagem = "Você não pode avaliar a si mesmo."
                });
            }

            var jaAvaliou = await _context.Avaliacoes
                .AnyAsync(a => a.VendaId == venda.Id);

            if (jaAvaliou)
            {
                return BadRequest(new
                {
                    mensagem = "Você já avaliou esta compra."
                });
            }

            var avaliacao = new Avaliacao
            {
                Id = Guid.NewGuid(),
                VendaId = venda.Id,
                CompradorId = input.CompradorId,
                VendedorId = vendedorId,
                Nota = input.Nota,
                Comentario = input.Comentario.Trim(),
                DataAvaliacao = DateTime.UtcNow
            };

            _context.Avaliacoes.Add(avaliacao);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                mensagem = "Avaliação enviada com sucesso!"
            });
        }

        // GET: api/avaliacoes/produto/{produtoId}
        [HttpGet("produto/{produtoId:guid}")]
        public async Task<IActionResult> AvaliacoesDoProduto(
            Guid produtoId,
            [FromQuery] Guid? compradorId)
        {
            var produto = await _context.Produtos
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == produtoId);

            if (produto == null)
                return NotFound();

            if (produto.VendedorId == null)
            {
                return Ok(new
                {
                    Media = 0,
                    Total = 0,
                    JaAvaliou = false,
                    Avaliacoes = new List<object>()
                });
            }

            var avaliacoes = await _context.Avaliacoes
                .Where(a => a.VendedorId == produto.VendedorId)
                .OrderByDescending(a => a.DataAvaliacao)
                .Select(a => new
                {
                    a.Nota,
                    a.Comentario,
                    a.DataAvaliacao,
                    Comprador = a.Comprador!.Nome
                })
                .ToListAsync();

            var jaAvaliou = false;

            if (compradorId.HasValue)
            {
                var venda = await _context.Vendas
                    .FirstOrDefaultAsync(v =>
                        v.ProdutoId == produtoId &&
                        v.CompradorId == compradorId.Value);

                if (venda != null)
                {
                    jaAvaliou = await _context.Avaliacoes
                        .AnyAsync(a => a.VendaId == venda.Id);
                }
            }

            var media = avaliacoes.Count == 0
                ? 0
                : Math.Round(
                    avaliacoes.Average(a => a.Nota), 1);

            return Ok(new
            {
                Media = media,
                Total = avaliacoes.Count,
                JaAvaliou = jaAvaliou,
                Avaliacoes = avaliacoes
            });
        }

        private bool ValidarChave(string? chave)
        {
            var chaveCorreta =
                _configuration["InternalApiKey"];

            if (string.IsNullOrWhiteSpace(chave) ||
                string.IsNullOrWhiteSpace(chaveCorreta))
                return false;

            return CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(chave),
                Encoding.UTF8.GetBytes(chaveCorreta));
        }
    }

    public class AvaliacaoInput
    {
        public Guid ProdutoId { get; set; }
        public Guid CompradorId { get; set; }
        public int Nota { get; set; }
        public string Comentario { get; set; } = string.Empty;
    }
}
