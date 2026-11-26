
document.addEventListener("DOMContentLoaded", function () {

    // =====================================================
    // ELEMENTOS
    // =====================================================

    const inputImagem = document.getElementById("inputImagem");
    const inputVideo = document.getElementById("inputVideo");

    const btnAdicionarImagem = document.getElementById("btnAdicionarImagem");
    const previewImagens = document.getElementById("previewImagens");

    const imagemAtual = document.getElementById("imagemAtual");
    const btnImagemAnterior = document.getElementById("btnImagemAnterior");
    const btnProximaImagem = document.getElementById("btnProximaImagem");
    const contadorImagens = document.getElementById("contadorImagens");
    const semImagens = document.getElementById("semImagens");

    let imagensSelecionadas = new DataTransfer();
    let indiceImagem = 0;
    let urlImagemAtual = null;

    const iconeImagem = document.getElementById("iconeImagem");
    const textoImagem = document.getElementById("textoImagem");

    const iconeVideo = document.getElementById("iconeVideo");
    const textoVideo = document.getElementById("textoVideo");
    const previewVideo = document.getElementById("previewVideo");

    const precoProduto = document.getElementById("precoProduto");

    const form = document.getElementById("formVenderProduto");
    const mensagemVender = document.getElementById("mensagemVender");



    // PRÉVIA DO VÍDEO SELECIONADO

    inputVideo.addEventListener("change", function () {

        if (inputVideo.files.length > 0) {

            const arquivo = inputVideo.files[0];

            if (!arquivo.type.startsWith("video/")) {
                alert("Selecione um arquivo de vídeo válido.");
                inputVideo.value = "";
                return;
            }

            previewVideo.src = URL.createObjectURL(arquivo);
            previewVideo.style.display = "block";

            previewVideo.load();

            if (iconeVideo) {
                iconeVideo.style.display = "none";
            }

            if (textoVideo) {
                textoVideo.style.display = "none";
            }
        }

    });


    // =====================================================
    // BOTÃO ADICIONAR IMAGENS
    // =====================================================

    if (btnAdicionarImagem && inputImagem) {

        btnAdicionarImagem.addEventListener("click", function () {
            inputImagem.click();
        });

    }

    // =====================================================
    // ATUALIZA A PRÉVIA DAS IMAGENS
    // =====================================================

    function atualizarPreviewImagem() {

        const totalImagens = imagensSelecionadas.files.length;

        if (urlImagemAtual) {
            URL.revokeObjectURL(urlImagemAtual);
            urlImagemAtual = null;
        }

        if (totalImagens === 0) {

            imagemAtual.style.display = "none";
            btnImagemAnterior.style.display = "none";
            btnProximaImagem.style.display = "none";
            contadorImagens.textContent = "";

            if (semImagens) {
                semImagens.style.display = "block";
            }

            return;
        }

        if (semImagens) {
            semImagens.style.display = "none";
        }

        urlImagemAtual = URL.createObjectURL(
            imagensSelecionadas.files[indiceImagem]
        );

        imagemAtual.src = urlImagemAtual;
        imagemAtual.style.display = "block";

        contadorImagens.textContent =
            (indiceImagem + 1) + " / " + totalImagens;

        if (totalImagens > 1) {
            btnImagemAnterior.style.display = "block";
            btnProximaImagem.style.display = "block";
        } else {
            btnImagemAnterior.style.display = "none";
            btnProximaImagem.style.display = "none";
        }

    }

    // =====================================================
    // SELEÇÃO DE VÁRIAS IMAGENS
    // =====================================================

    inputImagem.addEventListener("change", function () {

        const arquivos = Array.from(inputImagem.files);

        for (let i = 0; i < arquivos.length; i++) {

            if (!arquivos[i].type.startsWith("image/")) {

                alert("Selecione apenas imagens válidas.");

                inputImagem.files = imagensSelecionadas.files;

                return;
            }

        }

        // Adiciona as novas imagens sem perder as anteriores

        for (let i = 0; i < arquivos.length; i++) {

            imagensSelecionadas.items.add(arquivos[i]);

        }

        // Atualiza o campo com todas as imagens

        inputImagem.files = imagensSelecionadas.files;

        // Volta para a primeira imagem

        indiceImagem = 0;

        atualizarPreviewImagem();

    });

    // =====================================================
    // BOTÃO IMAGEM ANTERIOR
    // =====================================================

    btnImagemAnterior.addEventListener("click", function () {

        const totalImagens = imagensSelecionadas.files.length;

        if (totalImagens > 0) {

            indiceImagem--;

            if (indiceImagem < 0) {
                indiceImagem = totalImagens - 1;
            }

            atualizarPreviewImagem();

        }

    });

    // =====================================================
    // BOTÃO PRÓXIMA IMAGEM
    // =====================================================

    btnProximaImagem.addEventListener("click", function () {

        const totalImagens = imagensSelecionadas.files.length;

        if (totalImagens > 0) {

            indiceImagem++;

            if (indiceImagem >= totalImagens) {
                indiceImagem = 0;
            }

            atualizarPreviewImagem();

        }

    });

    // =====================================================
    // MÁSCARA DE PREÇO
    // =====================================================

    precoProduto.addEventListener("input", function () {

        let valor = precoProduto.value.replace(/\D/g, "");

        valor = (Number(valor) / 100).toFixed(2);

        valor = valor.replace(".", ",");

        precoProduto.value = "R$ " + valor;

    });

    // =====================================================
    // ENVIO DO FORMULÁRIO
    // =====================================================

    form.addEventListener("submit", async function (event) {

        event.preventDefault();

        const categoriaSelecionada =
            document.querySelector("input[name=Categoria]:checked");

        // Verifica categoria

        if (!categoriaSelecionada) {

            mostrarMensagem(
                "Selecione uma categoria antes de publicar.",
                "danger"
            );

            return;
        }

        // =================================================
        // CONVERTE PREÇO
        // =================================================

        const precoNumerico = precoProduto.value
            .replace("R$", "")
            .trim()
            .replace(/\./g, "")
            .replace(",", ".");

        const precoFinal = Number(precoNumerico);

        // =================================================
        // CRIA FORMDATA
        // =================================================

        const dadosFormulario = new FormData();

        // Texto

        dadosFormulario.append(
            "Titulo",
            document.getElementById("tituloProduto").value
        );

        dadosFormulario.append(
            "Descricao",
            document.getElementById("descricaoProduto").value
        );

        dadosFormulario.append(
            "Categoria",
            categoriaSelecionada.value
        );

        dadosFormulario.append(
            "Preco",
            precoFinal
        );

        // =================================================
        // IMAGENS
        // =================================================

        for (let i = 0; i < imagensSelecionadas.files.length; i++) {

            dadosFormulario.append(
                "Imagens",
                imagensSelecionadas.files[i]
            );

        }

        // =================================================
        // VÍDEO
        // =================================================

        if (inputVideo.files.length > 0) {

            dadosFormulario.append(
                "Video",
                inputVideo.files[0]
            );

        }

        // =================================================
        // BOTÃO
        // =================================================

        const botaoPublicar =
            form.querySelector(".btn-publicar");

        botaoPublicar.disabled = true;

        botaoPublicar.textContent = "Publicando...";

        // =================================================
        // ENVIA PARA API
        // =================================================

        try {

            const tokenAntiforgery = form.querySelector(
                'input[name="__RequestVerificationToken"]'
            ).value;

            dadosFormulario.append(
                "__RequestVerificationToken",
                tokenAntiforgery
            );

            const resposta = await fetch("/Vender/Publicar", {
                method: "POST",
                body: dadosFormulario
            });

            // =============================================
            // SUCESSO
            // =============================================

            if (resposta.ok) {

                mostrarMensagem(
                    "Produto publicado com sucesso!",
                    "success"
                );

                form.reset();

                // Limpa as imagens selecionadas

                imagensSelecionadas = new DataTransfer();

                inputImagem.files = imagensSelecionadas.files;

                indiceImagem = 0;

                atualizarPreviewImagem();

                // Limpa preview do vídeo

                previewVideo.src = "";
                previewVideo.style.display = "none";

                // Mostra novamente o ícone

                if (iconeVideo) {
                    iconeVideo.style.display = "block";
                }

                if (textoVideo) {
                    textoVideo.textContent = "Adicionar vídeo";
                    textoVideo.style.display = "block";
                }

                setTimeout(function () {

                    window.location.href = "/Home/Index";

                }, 1200);

            }

            // =============================================
            // NÃO AUTORIZADO
            // =============================================

            else if (resposta.status === 401) {

                mostrarMensagem(
                    "Você precisa estar logado para publicar um produto.",
                    "danger"
                );

            }

            // =============================================
            // OUTRO ERRO
            // =============================================

            else {

                let erro;

                try {
                    erro = await resposta.json();
                }
                catch {
                    erro = {};
                }

                mostrarMensagem(
                    erro.mensagem ||
                    "Não foi possível publicar o produto. Verifique os campos.",
                    "danger"
                );

            }

        }

        // =================================================
        // ERRO DE CONEXÃO
        // =================================================

        catch (erro) {

            console.error(erro);

            mostrarMensagem(
                "Erro de conexão ao publicar o produto.",
                "danger"
            );

        }

        // =================================================
        // DEVOLVE BOTÃO
        // =================================================

        finally {

            botaoPublicar.disabled = false;

            botaoPublicar.textContent = "PUBLICAR";

        }

    });

    // =====================================================
    // MENSAGEM
    // =====================================================

    function mostrarMensagem(texto, tipo) {

        mensagemVender.innerHTML = `
            <div class="alert alert-${tipo}">
                ${texto}
            </div>
        `;

    }

});
