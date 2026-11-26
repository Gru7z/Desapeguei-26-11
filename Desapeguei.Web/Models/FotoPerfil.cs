using System.ComponentModel.DataAnnotations;

namespace Desapeguei.Web.Models
{
    public class FotoPerfil
    {
        [Key]
        public Guid Id { get; set; } = Guid.NewGuid();

        public string UserId { get; set; } = string.Empty;

        public string CaminhoFoto { get; set; } = string.Empty;
    }
}