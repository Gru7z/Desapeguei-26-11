
using System.ComponentModel.DataAnnotations;

namespace Desapeguei.Web.Models
{
    public class Compra
    {
        [Key]
        public Guid Id { get; set; } = Guid.NewGuid();

        [Required]
        public string UsuarioId { get; set; } = string.Empty;

        public DateTime DataCompra { get; set; } = DateTime.Now;

        public decimal ValorTotal { get; set; }

        public string FormaPagamento { get; set; } = string.Empty;

        public string ProdutosJson { get; set; } = string.Empty;

        public string Status { get; set; } = "Aprovada";
    }
}
