using System.Net.Http.Json;

namespace Desapeguei.Web.Services
{
    public class AuthApiClient
    {
        private readonly HttpClient _http;

        public AuthApiClient(HttpClient http)
        {
            _http = http;
        }

        public async Task<(bool Sucesso, Guid? UsuarioId, string? Erro)>
            RegistrarAsync(
                string nome,
                string email,
                string telefone,
                string senha)
        {
            var dados = new
            {
                Nome = nome,
                Email = email,
                Telefone = telefone,
                Senha = senha
            };

            var resposta = await _http.PostAsJsonAsync(
                "api/auth/registro",
                dados);

            if (!resposta.IsSuccessStatusCode)
            {
                var erro = await resposta.Content
                    .ReadFromJsonAsync<RespostaErro>();

                return (
                    false,
                    null,
                    erro?.Mensagem ?? "Não foi possível cadastrar o usuário na API."
                );
            }

            var usuario = await resposta.Content
                .ReadFromJsonAsync<RespostaRegistro>();

            if (usuario == null || usuario.Id == Guid.Empty)
            {
                return (
                    false,
                    null,
                    "A API não retornou o ID do usuário."
                );
            }

            return (true, usuario.Id, null);
        }

        private class RespostaRegistro
        {
            public Guid Id { get; set; }
        }

        private class RespostaErro
        {
            public string? Mensagem { get; set; }
        }
    }
}