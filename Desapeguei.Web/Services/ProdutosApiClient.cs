
using System.Globalization;
using System.Net.Http.Headers;
using System.Text.Json;
using Desapeguei.Web.Models;
using System.Net.Http.Json;

namespace Desapeguei.Web.Services
{
    public class ProdutosApiClient
    {
        private readonly HttpClient _http;
        private readonly string _apiKey;

        private static readonly JsonSerializerOptions _json =
            new(JsonSerializerDefaults.Web);

        public ProdutosApiClient(
            HttpClient http,
            IConfiguration configuration)
        {
            _http = http;

            _apiKey = configuration["InternalApiKey"]
                ?? throw new InvalidOperationException(
                    "InternalApiKey não configurada.");
        }

        public string? ObterUrlImagem(string? imagemUrl)
        {
            if (string.IsNullOrWhiteSpace(imagemUrl))
                return null;

            if (Uri.TryCreate(imagemUrl, UriKind.Absolute, out var urlCompleta))
                return urlCompleta.ToString();

            return new Uri(_http.BaseAddress!, imagemUrl).ToString();
        }

        // =========================================================
        // CHAVE INTERNA
        // =========================================================


        private void AdicionarChaveInterna()
        {
            _http.DefaultRequestHeaders.Remove(
                "X-Internal-Api-Key");

            _http.DefaultRequestHeaders.Add(
                "X-Internal-Api-Key",
                _apiKey);
        }

        // =========================================================
        // LISTAR TODOS - ADMIN
        // =========================================================

        public async Task<List<Produto>> ListarTodosAsync(
            string? busca)
        {
            AdicionarChaveInterna();

            var url = "api/produtos/admin";

            if (!string.IsNullOrWhiteSpace(busca))
            {
                url +=
                    $"?busca={Uri.EscapeDataString(busca)}";
            }

            var resposta = await _http.GetAsync(url);

            if (!resposta.IsSuccessStatusCode)
                return new List<Produto>();

            var stream = await resposta.Content.ReadAsStreamAsync();

            return await JsonSerializer.DeserializeAsync<List<Produto>>(
                stream, _json) ?? new List<Produto>();
        }

        // =========================================================
        // BUSCAR PRODUTO
        // =========================================================

        public async Task<Produto?> ObterPorIdAsync(Guid id)
        {
            AdicionarChaveInterna();

            var resposta = await _http.GetAsync(
                $"api/produtos/{id}");

            if (!resposta.IsSuccessStatusCode)
                return null;

            var stream = await resposta.Content.ReadAsStreamAsync();

            return await JsonSerializer.DeserializeAsync<Produto>(
                stream, _json);
        }

        // =========================================================
        // EDITAR PRODUTO - ADMIN
        // =========================================================

        public async Task<(bool Sucesso, string? Erro, Produto? Produto)>
            AtualizarAsync(
                Guid id,
                Produto produto,
                IFormFile? novaImagem)
        {
            AdicionarChaveInterna();

            using var form = new MultipartFormDataContent();

            form.Add(new StringContent(produto.Titulo ?? ""), "Titulo");
            form.Add(new StringContent(produto.Descricao ?? ""), "Descricao");
            form.Add(new StringContent(produto.Categoria ?? ""), "Categoria");

            form.Add(
                new StringContent(
                    produto.Preco.ToString(CultureInfo.InvariantCulture)),
                "Preco");

            form.Add(
                new StringContent(produto.Disponivel ? "true" : "false"),
                "Disponivel");

            if (novaImagem != null && novaImagem.Length > 0)
            {
                var arquivo = new StreamContent(
                    novaImagem.OpenReadStream());

                if (!string.IsNullOrWhiteSpace(novaImagem.ContentType))
                {
                    arquivo.Headers.ContentType =
                        new MediaTypeHeaderValue(novaImagem.ContentType);
                }

                form.Add(arquivo, "Imagem", novaImagem.FileName);
            }

            var resposta = await _http.PutAsync(
                $"api/produtos/{id}", form);

            if (!resposta.IsSuccessStatusCode)
            {
                var erro = await resposta.Content.ReadAsStringAsync();

                return (
                    false,
                    string.IsNullOrWhiteSpace(erro)
                        ? $"Erro HTTP {(int)resposta.StatusCode}"
                        : erro,
                    null);
            }

            var stream = await resposta.Content.ReadAsStreamAsync();

            var produtoAtualizado =
                await JsonSerializer.DeserializeAsync<Produto>(
                    stream, _json);

            return (true, null, produtoAtualizado);
        }

        // =========================================================
        // EXCLUIR - ADMIN
        // =========================================================

        public async Task<(bool Sucesso, string? Erro)> ApagarAsync(Guid id)
        {
            AdicionarChaveInterna();

            var resposta = await _http.DeleteAsync(
                $"api/produtos/{id}");

            if (resposta.IsSuccessStatusCode)
                return (true, null);

            var erro = await resposta.Content.ReadAsStringAsync();

            return (
                false,
                string.IsNullOrWhiteSpace(erro)
                    ? $"Erro HTTP {(int)resposta.StatusCode}"
                    : erro);
        }

        // =========================================================
        // OCULTAR / REATIVAR - ADMIN
        // =========================================================

        public async Task<(bool Sucesso, string? Erro)>
            AlternarDisponibilidadeAsync(Guid id)
        {
            AdicionarChaveInterna();

            var resposta = await _http.PatchAsync(
                $"api/produtos/{id}/disponibilidade",
                content: null);

            if (resposta.IsSuccessStatusCode)
                return (true, null);

            var erro = await resposta.Content.ReadAsStringAsync();

            return (
                false,
                string.IsNullOrWhiteSpace(erro)
                    ? $"Erro HTTP {(int)resposta.StatusCode}"
                    : erro);
        }

        // =========================================================
        // PUBLICAR PRODUTO
        // =========================================================

        public async Task<Produto?> PublicarAsync(
            string titulo,
            string descricao,
            string categoria,
            decimal preco,
            List<IFormFile>? imagens,
            IFormFile? video,
            string? vendedor,
            Guid? vendedorId)
        {
            using var form = new MultipartFormDataContent();

            form.Add(new StringContent(titulo), "Titulo");
            form.Add(new StringContent(descricao), "Descricao");
            form.Add(new StringContent(categoria), "Categoria");

            form.Add(
                new StringContent(
                    preco.ToString(CultureInfo.InvariantCulture)),
                "Preco");

            if (!string.IsNullOrWhiteSpace(vendedor))
                form.Add(new StringContent(vendedor), "Vendedor");

            if (vendedorId.HasValue)
            {
                form.Add(
                    new StringContent(vendedorId.Value.ToString()),
                    "VendedorId");
            }

            if (imagens != null)
            {
                foreach (var imagem in imagens)
                {
                    if (imagem != null && imagem.Length > 0)
                    {
                        var arquivo = new StreamContent(
                            imagem.OpenReadStream());

                        if (!string.IsNullOrWhiteSpace(imagem.ContentType))
                        {
                            arquivo.Headers.ContentType =
                                new MediaTypeHeaderValue(imagem.ContentType);
                        }

                        form.Add(arquivo, "Imagens", imagem.FileName);
                    }
                }
            }

            if (video != null && video.Length > 0)
            {
                var arquivo = new StreamContent(
                    video.OpenReadStream());

                if (!string.IsNullOrWhiteSpace(video.ContentType))
                {
                    arquivo.Headers.ContentType =
                        new MediaTypeHeaderValue(video.ContentType);
                }

                form.Add(arquivo, "Video", video.FileName);
            }

            using var requisicao = new HttpRequestMessage(
                HttpMethod.Post,
                "api/produtos/upload");

            requisicao.Headers.Add("X-Internal-Key", _apiKey);
            requisicao.Content = form;

            using var resposta = await _http.SendAsync(requisicao);

            if (!resposta.IsSuccessStatusCode)
                return null;

            var stream = await resposta.Content.ReadAsStreamAsync();

            return await JsonSerializer.DeserializeAsync<Produto>(
                stream, _json);
        }

        // =========================================================
        // REGISTRAR COMPRA EM LOTE NA API
        // =========================================================

        public async Task<(bool Sucesso, string? Erro)>
            RegistrarComprasAsync(
                List<Guid> produtosIds,
                Guid compradorId)
        {
            AdicionarChaveInterna();

            var dados = new
            {
                CompradorId = compradorId,
                ProdutosIds = produtosIds
            };

            using var resposta = await _http.PostAsJsonAsync(
                "api/vendas/interno/lote",
                dados);

            if (!resposta.IsSuccessStatusCode)
            {
                var erro = await resposta.Content.ReadAsStringAsync();

                return (
                    false,
                    string.IsNullOrWhiteSpace(erro)
                        ? $"Erro HTTP {(int)resposta.StatusCode}"
                        : erro);
            }

            return (true, null);
        }

        // =========================================================
        // PRODUTOS DISPONÍVEIS - SITE
        // =========================================================

        public async Task<List<Produto>> ListarDisponiveisAsync(
            string? categoria = null)
        {
            var url = "api/produtos";

            if (!string.IsNullOrWhiteSpace(categoria))
            {
                url +=
                    $"?categoria={Uri.EscapeDataString(categoria)}";
            }

            var resposta = await _http.GetAsync(url);

            if (!resposta.IsSuccessStatusCode)
                return new List<Produto>();

            var stream = await resposta.Content.ReadAsStreamAsync();

            return await JsonSerializer.DeserializeAsync<List<Produto>>(
                stream, _json) ?? new List<Produto>();
        }

        // =========================================================
        // MINHAS VENDAS
        // =========================================================

        public async Task<List<Produto>> ListarMinhasVendasAsync(
            Guid vendedorId)
        {
            AdicionarChaveInterna();

            var url =
                $"api/produtos/minhas-vendas?vendedorId={vendedorId}";

            using var resposta = await _http.GetAsync(url);

            if (!resposta.IsSuccessStatusCode)
                return new List<Produto>();

            var stream = await resposta.Content.ReadAsStreamAsync();

            return await JsonSerializer.DeserializeAsync<List<Produto>>(
                stream, _json) ?? new List<Produto>();
        }

        // =========================================================
        // ENVIAR AVALIAÇÃO DO VENDEDOR
        // =========================================================

        public async Task<(bool Sucesso, string? Erro)>
            EnviarAvaliacaoAsync(
                Guid produtoId,
                Guid compradorId,
                int nota,
                string comentario)
        {
            AdicionarChaveInterna();

            var dados = new
            {
                ProdutoId = produtoId,
                CompradorId = compradorId,
                Nota = nota,
                Comentario = comentario
            };

            using var resposta = await _http.PostAsJsonAsync(
                "api/avaliacoes/interno",
                dados);

            if (!resposta.IsSuccessStatusCode)
            {
                var erro = await resposta.Content.ReadAsStringAsync();

                return (
                    false,
                    string.IsNullOrWhiteSpace(erro)
                        ? $"Erro HTTP {(int)resposta.StatusCode}"
                        : erro);
            }

            return (true, null);
        }

        // =========================================================
        // BUSCAR AVALIAÇÕES DE UM PRODUTO / VENDEDOR
        // =========================================================

        public async Task<ResumoAvaliacoesApi?>
            ObterAvaliacoesProdutoAsync(
                Guid produtoId,
                Guid? compradorId)
        {
            var url = $"api/avaliacoes/produto/{produtoId}";

            if (compradorId.HasValue)
                url += $"?compradorId={compradorId.Value}";

            using var resposta = await _http.GetAsync(url);

            if (!resposta.IsSuccessStatusCode)
                return null;

            return await resposta.Content.ReadFromJsonAsync
                <ResumoAvaliacoesApi>(_json);
        }
    }

    // =========================================================
    // MODELOS DAS AVALIAÇÕES
    // =========================================================

    public class ResumoAvaliacoesApi
    {
        public decimal Media { get; set; }
        public int Total { get; set; }
        public bool JaAvaliou { get; set; }

        public List<AvaliacaoApiItem> Avaliacoes { get; set; } = new();
    }

    public class AvaliacaoApiItem
    {
        public int Nota { get; set; }
        public string Comentario { get; set; } = "";
        public DateTime DataAvaliacao { get; set; }
        public string Comprador { get; set; } = "";
    }
}
