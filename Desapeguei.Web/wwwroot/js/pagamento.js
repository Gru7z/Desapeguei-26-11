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

            const radio = opcao.querySelector("input[type=radio]");

            if (radio) {
                radio.checked = true;
            }
        });
    });

    if (opcoes.length > 0) {
        opcoes[0].classList.add("selecionada");
    }

    // GERAR CÓDIGO PIX DEMONSTRATIVO
    function gerarCodigoPix() {

        const codigo = `DESAPEGUEI-PAGAMENTO-${Date.now()}-${Math.random().toString(36).repeat(4).substring(2, 30).toUpperCase()}-COMPRA-${Date.now()}`;

        const areaPix = document.getElementById("areaPix");
        const campoCodigo = document.getElementById("codigoPix");
        const qrCode = document.getElementById("qrcodePix");

        campoCodigo.value = codigo;

        document.getElementById("opcoesPagamento").style.display = "none";
        areaPix.style.display = "block";

        qrCode.innerHTML = "";

        new QRCode(qrCode, {
            text: codigo,
            width: 200,
            height: 200
        });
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

    // CONTINUAR PARA A FORMA DE PAGAMENTO ESCOLHIDA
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

            const opcoesPagamento = document.getElementById("opcoesPagamento");
            const areaPix = document.getElementById("areaPix");
            const areaBoleto = document.getElementById("areaBoleto");

            // CARTÃO
            if (selecionado.value === "cartao") {
                window.location.href = "/Pagamento/CartaoCredito";
                return;
            }

            // PIX
            if (selecionado.value === "pix") {
                gerarCodigoPix();
                return;
            }

            // BOLETO
            if (selecionado.value === "boleto") {

                opcoesPagamento.style.display = "none";

                // esconde o painel vazio (o boleto fica fora dele)
                const painelPagamento = document.querySelector(".painel-pagamento");
                if (painelPagamento) painelPagamento.style.display = "none";

                areaBoleto.style.display = "block";

                const carrinho = obterCarrinho();

                const total = carrinho.reduce((soma, produto) => {
                    return soma +
                        (Number(produto.preco) * Number(produto.quantidade || 1));
                }, 0);

                // VENCIMENTO EM 3 DIAS ÚTEIS
                const vencimento = new Date();
                let diasAdicionados = 0;

                while (diasAdicionados < 3) {
                    vencimento.setDate(vencimento.getDate() + 1);

                    const dia = vencimento.getDay();

                    if (dia !== 0 && dia !== 6) {
                        diasAdicionados++;
                    }
                }

                document.getElementById("dataVencimento").textContent =
                    vencimento.toLocaleDateString("pt-BR");

                document.getElementById("valorBoleto").textContent =
                    total.toLocaleString("pt-BR", {
                        style: "currency",
                        currency: "BRL"
                    });

                document.getElementById("numeroBoleto").textContent =
                    "DEMO-" + Date.now();

                // LINHA DIGITÁVEL FICTÍCIA
                let numeroFalso = "";

                for (let i = 0; i < 60; i++) {
                    numeroFalso += Math.floor(Math.random() * 10);
                }

                document.getElementById("linhaDigitavel").value =
                    numeroFalso;

                return;
            }

        });
    }

    // VOLTAR DO PIX
    const btnVoltarPix = document.getElementById("btnVoltarPix");

    if (btnVoltarPix) {
        btnVoltarPix.addEventListener("click", function () {
            document.getElementById("areaPix").style.display = "none";
            document.getElementById("opcoesPagamento").style.display = "block";
        });
    }

    // CONFIRMAR COMPRA PELO PIX
    const btnConfirmarPix = document.getElementById("btnConfirmarPix");

    if (btnConfirmarPix) {
        btnConfirmarPix.addEventListener("click", function () {
            finalizarCompra("pix");
        });
    }

    // VOLTAR DO BOLETO
    const btnVoltarBoleto = document.getElementById("btnVoltarBoleto");

    if (btnVoltarBoleto) {
        btnVoltarBoleto.addEventListener("click", function () {
            document.getElementById("areaBoleto").style.display = "none";

            // mostra o painel de volta
            const painelPagamento = document.querySelector(".painel-pagamento");
            if (painelPagamento) painelPagamento.style.display = "";

            document.getElementById("opcoesPagamento").style.display = "block";
        });
    }

    // CONFIRMAR COMPRA NO BOLETO
    const btnConfirmarBoleto = document.getElementById("btnConfirmarBoleto");

    if (btnConfirmarBoleto) {
        btnConfirmarBoleto.addEventListener("click", function () {
            finalizarCompra("boleto");
        });
    }

    // COPIAR LINHA DIGITÁVEL DO BOLETO
    const btnCopiarBoleto = document.getElementById("btnCopiarBoleto");

    if (btnCopiarBoleto) {
        btnCopiarBoleto.addEventListener("click", async function () {

            const linha = document.getElementById("linhaDigitavel").value;

            try {
                await navigator.clipboard.writeText(linha);
                alert("Linha digitável copiada!");
            } catch {
                alert("Não foi possível copiar a linha digitável.");
            }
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

    // COPIAR CÓDIGO PIX
    const btnCopiarPix = document.getElementById("btnCopiarPix");

    if (btnCopiarPix) {
        btnCopiarPix.addEventListener("click", async function () {

            const codigo = document.getElementById("codigoPix").value;

            try {
                await navigator.clipboard.writeText(codigo);
                alert("Código copiado!");
            } catch {
                alert("Não foi possível copiar o código.");
            }
        });
    }

});