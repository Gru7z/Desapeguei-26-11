
using System.ComponentModel.DataAnnotations;

namespace Desapeguei.Api.Models
{
    public class Avaliacao
    {
        public Guid Id { get; set; }

        public Guid VendaId { get; set; }
        public Venda? Venda { get; set; }

        public Guid CompradorId { get; set; }
        public Usuario? Comprador { get; set; }

        public Guid VendedorId { get; set; }
        public Usuario? Vendedor { get; set; }

        [Range(1, 5, ErrorMessage = "A nota deve ser de 1 a 5.")]
        public int Nota { get; set; }

        [StringLength(500)]
        public string Comentario { get; set; } = string.Empty;

        public DateTime DataAvaliacao { get; set; } = DateTime.UtcNow;
    }
}
