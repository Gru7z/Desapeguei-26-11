
let chaveCarrinho = null;

document.addEventListener("DOMContentLoaded", function () {

    const carrinhoContainer = document.querySelector(".carrinho-container");

    const usuarioId = (carrinhoContainer.dataset.usuarioId || "").trim();

    if (!usuarioId) {
        document.getElementById("listaCarrinho").innerHTML =
            "<p>Não foi possível identificar sua conta.</p>";
        return;
    }

    chaveCarrinho = `carrinhoDesapeguei_${usuarioId}`;

    mostrarProdutos();
    atualizarResumo();

});


function obterCarrinho() {

    return JSON.parse(
        localStorage.getItem(chaveCarrinho)
    ) || [];

}


function salvarCarrinho(carrinho) {

    localStorage.setItem(
        chaveCarrinho,
        JSON.stringify(carrinho)
    );

}


function mostrarProdutos() {

    const listaCarrinho = document.getElementById("listaCarrinho");

    const carrinho = obterCarrinho();

    listaCarrinho.innerHTML = "";

    if (carrinho.length === 0) {

        listaCarrinho.innerHTML = "<p>Seu carrinho está vazio.</p>";

        return;
    }

    carrinho.forEach(function (produto, index) {

        const imagem = produto.imagem || produto.imagens?.[0] || "/img/produto1.jpg";

        listaCarrinho.innerHTML += `
            <div class="produto-carrinho">

                <img src="${imagem}"
                     class="imagem-produto"
                     alt="${produto.nome}">

                <div class="info-produto">

                    <h4>${produto.nome}</h4>

                    <p class="preco-produto">
                        ${Number(String(produto.preco).replace(",", ".")).toLocaleString("pt-BR", {
            style: "currency",
            currency: "BRL"
        })}
                    </p>

                </div>

                <button type="button"
                        class="btn-remover"
                        onclick="removerProduto(this)"
                        data-index="${index}">
                    🗑
                </button>

            </div>
        `;

    });

}


function removerProduto(botao) {

    if (!confirm("Deseja remover este produto do carrinho?")) {
        return;
    }

    let carrinho = obterCarrinho();

    const index = Number(botao.dataset.index);

    carrinho.splice(index, 1);

    salvarCarrinho(carrinho);

    mostrarProdutos();
    atualizarResumo();

}


function atualizarResumo() {

    const carrinho = obterCarrinho();

    let total = 0;

    carrinho.forEach(function (produto) {

        total += Number(String(produto.preco).replace(",", ".")) *
            Number(produto.quantidade || 1);

    });

    const valorFormatado = total.toLocaleString("pt-BR", {
        style: "currency",
        currency: "BRL"
    });

    document.getElementById("subtotal").textContent = valorFormatado;
    document.getElementById("total").textContent = valorFormatado;

}


function irParaPagamento() {

    const carrinho = obterCarrinho();

    if (carrinho.length === 0) {
        alert("Seu carrinho está vazio.");
        return;
    }

    window.location.href = "/Pagamento/Index";
}
w