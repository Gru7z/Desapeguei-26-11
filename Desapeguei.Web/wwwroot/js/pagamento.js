
document.addEventListener("DOMContentLoaded", function () {

    // IDENTIFICA O USUÁRIO E O CARRINHO
    const painel = document.querySelector("[data-usuario-id]");
    const usuarioId = painel?.dataset.usuarioId;

    const chaveCarrinho = usuarioId
        ? `carrinhoDesapeguei_${usuarioId}`
        : null;

    function obterCarrinho() {
        if (!chaveCarrinho) return [];

        try {
            return JSON.parse(localStorage.getItem(chaveCarrinho)) || [];
        } catch {
            return [];
        }
    }

    // SELEÇÃO DA FORMA DE PAGAMENTO
    const opcoes = document.querySelectorAll(".opcao-pagamento");

    opcoes.forEach(opcao => {
        opcao.addEventListener("click", function () {
            opcoes.forEach(o => o.classList.remove("selecionada"));

            opcao.classList.add("selecionada");

            opcao.querySelector("input[type=radio]").checked = true;
        });
    });

    if (opcoes.length > 0) {
        opcoes[0].classList.add("selecionada");
    }

    // FINALIZAR COMPRA
    async function finalizarCompra(formaPagamento) {

        const carrinho = obterCarrinho();

        if (!usuarioId || !chaveCarrinho) {
            alert("Não foi possível identificar seu usuário.");
            return;
        }

        if (carrinho.length === 0) {
            alert("Seu carrinho está vazio.");
            return;
        }

        const produtos = carrinho.map(produto => ({
            id: String(produto.id),
            nome: produto.nome,
            preco: Number(produto.preco),
            quantidade: Number(produto.quantidade || 1)
        }));

        try {

            const resposta = await fetch("/Pagamento/Finalizar", {
                method: "POST",
                headers: {
                    "Content-Type": "application/json"
                },
                body: JSON.stringify({
                    formaPagamento: formaPagamento,
                    produtos: produtos
                })
            });

            const resultado = await resposta.json();

            if (!resposta.ok || !resultado.sucesso) {
                alert(resultado.mensagem || "Não foi possível finalizar a compra.");
                return;
            }

            // LIMPA O CARRINHO APÓS O REGISTRO
            localStorage.removeItem(chaveCarrinho);

            alert("Compra registrada com sucesso!");

            window.location.href = "/Home/Index";

        } catch (erro) {

            console.error("Erro ao finalizar compra:", erro);

            alert("Ocorreu um erro ao processar sua compra.");
        }
    }

    // CONFIRMAR FORMA DE PAGAMENTO
    const btnConfirmar = document.getElementById("btnConfirmarPagamento");

    if (btnConfirmar) {
        btnConfirmar.addEventListener("click", function () {

            const selecionado = document.querySelector(
                "input[name=formaPagamento]:checked"
            );

            if (!selecionado) {
                alert("Selecione uma forma de pagamento.");
                return;
            }

            if (selecionado.value === "cartao") {
                window.location.href = "/Pagamento/CartaoCredito";
                return;
            }

            finalizarCompra(selecionado.value);
        });
    }

    // CONFIRMAR PAGAMENTO NO CARTÃO
    const btnConfirmarCartao = document.getElementById("btnConfirmarCartao");

    if (btnConfirmarCartao) {
        btnConfirmarCartao.addEventListener("click", async function () {

            const numero = document.getElementById("numeroCartao").value.trim();
            const validade = document.getElementById("validadeCartao").value.trim();
            const cvv = document.getElementById("cvvCartao").value.trim();
            const nome = document.getElementById("nomeCartao").value.trim();

            if (!numero || !validade || !cvv || !nome) {
                alert("Preencha todos os campos do cartão.");
                return;
            }

            if (numero.replace(/\D/g, "").length < 13 ||
                !/^\d{2}\/\d{2}$/.test(validade) ||
                !/^\d{3,4}$/.test(cvv)) {
                alert("Confira os dados informados.");
                return;
            }

            btnConfirmarCartao.disabled = true;

            await finalizarCompra("cartao");

            btnConfirmarCartao.disabled = false;
        });
    }

    // MÁSCARA DO NÚMERO DO CARTÃO
    const numeroCartao = document.getElementById("numeroCartao");

    if (numeroCartao) {
        numeroCartao.addEventListener("input", function () {
            numeroCartao.value = numeroCartao.value
                .replace(/\D/g, "")
                .slice(0, 16)
                .replace(/(.{4})/g, "$1 ")
                .trim();
        });
    }

    // MÁSCARA DA VALIDADE
    const validadeCartao = document.getElementById("validadeCartao");

    if (validadeCartao) {
        validadeCartao.addEventListener("input", function () {
            validadeCartao.value = validadeCartao.value
                .replace(/\D/g, "")
                .slice(0, 4)
                .replace(/(\d{2})(\d)/, "$1/$2");
        });
    }

});
