using Desapeguei.Api.Models;
using Desapeguei.Api.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Desapeguei.Api.Services
{
    public class VendaService
    {
        private readonly VendaRepository _vendaRepository;
        private readonly ProdutoRepository _produtoRepository;

        public VendaService(VendaRepository vendaRepository,
                            ProdutoRepository produtoRepository)
        {
            _vendaRepository = vendaRepository;
            _produtoRepository = produtoRepository;
        }

        // Devolve null se o produto não existe
        public async Task<Venda?> ComprarAsync(Guid produtoId, Guid compradorId)
        {
            var produto = await _produtoRepository.GetByIdAsync(produtoId);
            if (produto == null) return null;

            if (!produto.Disponivel)
                throw new ArgumentException("Este produto não está disponível.");

            if (produto.VendedorId.HasValue && produto.VendedorId.Value == compradorId)
                throw new ArgumentException("Você não pode comprar o seu próprio produto.");

            var venda = new Venda
            {
                ProdutoId = produto.Id,
                CompradorId = compradorId,
                Valor = produto.Preco,
                DataVenda = DateTime.UtcNow
            };

            produto.Disponivel = false; // fica indisponível direto
            await _vendaRepository.AddAsync(venda);

            try
            {
                await _vendaRepository.SaveChangesAsync(); // grava venda + produto juntos
            }
            catch (DbUpdateException)
            {
                throw new ArgumentException("Este produto acabou de ser vendido.");
            }

            return await _vendaRepository.GetByIdAsync(venda.Id); // já com os dados do comprador
        }


        // Registra todos os produtos de uma compra
        public async Task<List<Venda>> ComprarEmLoteAsync(
            List<Guid> produtosIds,
            Guid compradorId)
        {
            if (produtosIds == null || produtosIds.Count == 0)
                throw new ArgumentException("Nenhum produto informado.");

            if (produtosIds.Distinct().Count() != produtosIds.Count)
                throw new ArgumentException("Existem produtos duplicados.");

            // Verifica todos antes de começar a registrar
            foreach (var produtoId in produtosIds)
            {
                var produto = await _produtoRepository.GetByIdAsync(produtoId);

                if (produto == null)
                    throw new ArgumentException(
                        "Um dos produtos não foi encontrado.");

                if (!produto.Disponivel)
                    throw new ArgumentException(
                        $"O produto {produto.Titulo} não está disponível.");

                if (produto.VendedorId.HasValue && produto.VendedorId.Value == compradorId)
                    throw new ArgumentException(
                        $"Você não pode comprar o seu próprio produto ({produto.Titulo}).");
            }

            var vendas = new List<Venda>();

            foreach (var produtoId in produtosIds)
            {
                var venda = await ComprarAsync(produtoId, compradorId);

                if (venda == null)
                    throw new ArgumentException(
                        "Não foi possível registrar uma venda.");

                vendas.Add(venda);
            }

            return vendas;
        }

        public async Task<List<Venda>> MinhasComprasAsync(Guid compradorId)
        {
            return await _vendaRepository.GetByCompradorAsync(compradorId);
        }

        // Todas as vendas e quem comprou (o controller já garante que é admin)
        public async Task<List<Venda>> ListarTodasAsync()
        {
            return await _vendaRepository.GetAllAsync();
        }
    }
}