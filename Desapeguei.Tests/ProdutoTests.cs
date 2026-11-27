using System.ComponentModel.DataAnnotations;
using Desapeguei.Api.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Desapeguei.Tests
{
    [TestClass]
    public class ProdutoTests
    {
        // Cria um produto válido para usar de base nos testes
        private static Produto CriarProdutoValido() => new Produto
        {
            Titulo = "Bicicleta aro 26",
            Descricao = "Bicicleta em ótimo estado, pouco usada.",
            Categoria = "Esportes",
            Preco = 350m
        };

        // Roda as validações do model ([Required], [Range], [StringLength])
        private static List<ValidationResult> Validar(Produto produto)
        {
            var erros = new List<ValidationResult>();

            Validator.TryValidateObject(
                produto,
                new ValidationContext(produto),
                erros,
                validateAllProperties: true);

            return erros;
        }

        [TestMethod]
        public void ProdutoValido_NaoDeveTerErros()
        {
            var erros = Validar(CriarProdutoValido());

            Assert.AreEqual(0, erros.Count);
        }

        [TestMethod]
        public void PrecoZero_DeveSerInvalido()
        {
            var produto = CriarProdutoValido();
            produto.Preco = 0;

            var erros = Validar(produto);

            Assert.IsTrue(erros.Any(e => e.MemberNames.Contains("Preco")));
        }

        [TestMethod]
        public void TituloVazio_DeveSerInvalido()
        {
            var produto = CriarProdutoValido();
            produto.Titulo = "";

            var erros = Validar(produto);

            Assert.IsTrue(erros.Any(e => e.MemberNames.Contains("Titulo")));
        }

        [TestMethod]
        public void SemImagens_ListaDeveVirVazia()
        {
            var produto = CriarProdutoValido();

            Assert.AreEqual(0, produto.ImagensUrls.Count);
        }

        [TestMethod]
        public void ApenasImagemUrl_DeveVirNaLista()
        {
            var produto = CriarProdutoValido();
            produto.ImagemUrl = "/uploads/foto1.jpg";

            Assert.AreEqual(1, produto.ImagensUrls.Count);
            Assert.AreEqual("/uploads/foto1.jpg", produto.ImagensUrls[0]);
        }

        [TestMethod]
        public void NovoProduto_DeveComecarDisponivel()
        {
            var produto = new Produto();

            Assert.IsTrue(produto.Disponivel);
        }
    }
}