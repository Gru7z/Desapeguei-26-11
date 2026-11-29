
using Desapeguei.Web.Data;
using Desapeguei.Web.Models;
using Desapeguei.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text.Json;

namespace Desapeguei.Web.Areas.Identity.Pages.Account.Manage
{
    public class MinhasComprasModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly ProdutosApiClient _produtosApi;

        public List<CompraExibicao> Compras { get; set; } = new();

        public MinhasComprasModel(
            ApplicationDbContext context,
            ProdutosApiClient produtosApi)
        {
            _context = context;
            _produtosApi = produtosApi;
        }

        public async Task OnGetAsync()
        {
            var usuarioId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(usuarioId))
                return;

            var dadosPessoais = await _context.DadosPessoais
                .FirstOrDefaultAsync(d => d.UserId == usuarioId);

            var apiUsuarioId = dadosPessoais?.ApiUsuarioId;

            var compras = await _context.Compras
                .Where(c => c.UsuarioId == usuarioId)
                .OrderByDescending(c => c.DataCompra)
                .ToListAsync();

            foreach (var compra in compras)
            {
                var produtos = JsonSerializer.Deserialize
                    <List<ProdutoComprado>>(compra.ProdutosJson) ?? new();

                foreach (var produto in produtos)
                {
                    produto.ImagemUrl = _produtosApi.ObterUrlImagem(produto.ImagemUrl);
                    var resumo = await _produtosApi
                        .ObterAvaliacoesProdutoAsync(
                            produto.Id,
                            apiUsuarioId);

                    if (resumo != null)
                    {
                        produto.MediaAvaliacoes = resumo.Media;
                        produto.TotalAvaliacoes = resumo.Total;
                        produto.JaAvaliou = resumo.JaAvaliou;
                        produto.Avaliacoes = resumo.Avaliacoes;
                    }
                }

                Compras.Add(new CompraExibicao
                {
                    DataCompra = compra.DataCompra,
                    ValorTotal = compra.ValorTotal,
                    Produtos = produtos
                });
            }
        }

        public async Task<IActionResult> OnPostAvaliarAsync(
            Guid produtoId,
            int nota,
            string comentario)
        {
            if (produtoId == Guid.Empty ||
                nota < 1 || nota > 5 ||
                string.IsNullOrWhiteSpace(comentario) ||
                comentario.Trim().Length > 500)
            {
                TempData["MensagemAvaliacao"] =
                    "Confira a nota e escreva um comentário de até 500 caracteres.";

                return RedirectToPage();
            }

            var usuarioId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(usuarioId))
                return Challenge();

            var dadosPessoais = await _context.DadosPessoais
                .FirstOrDefaultAsync(d => d.UserId == usuarioId);

            if (dadosPessoais?.ApiUsuarioId == null)
            {
                TempData["MensagemAvaliacao"] =
                    "Não foi possível identificar sua conta para avaliar.";

                return RedirectToPage();
            }

            var resultado = await _produtosApi.EnviarAvaliacaoAsync(
                produtoId,
                dadosPessoais.ApiUsuarioId.Value,
                nota,
                comentario.Trim());

            TempData["MensagemAvaliacao"] = resultado.Sucesso
                ? "Sua avaliação foi enviada com sucesso!"
                : resultado.Erro;

            return RedirectToPage();
        }
    }

    public class CompraExibicao
    {
        public DateTime DataCompra { get; set; }
        public decimal ValorTotal { get; set; }
        public List<ProdutoComprado> Produtos { get; set; } = new();
    }

    public class ProdutoComprado
    {
        public Guid Id { get; set; }
        public string Nome { get; set; } = "";
        public decimal Preco { get; set; }
        public int Quantidade { get; set; }
        public string? ImagemUrl { get; set; }

        public decimal MediaAvaliacoes { get; set; }
        public int TotalAvaliacoes { get; set; }
        public bool JaAvaliou { get; set; }

        public List<AvaliacaoApiItem> Avaliacoes { get; set; } = new();
    }
}
