namespace Desapeguei.Web.Models
{
    public class UsuarioAdminViewModel
    {
        public string Id { get; set; } = "";
        public string Email { get; set; } = "";
        public string Nome { get; set; } = "";
        public string Telefone { get; set; } = "";
        public bool Admin { get; set; }
        public bool Ativo { get; set; }
        public bool EhVoceMesmo { get; set; }
    }
}