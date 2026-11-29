document.addEventListener("DOMContentLoaded", function () {

    const produtosContainer = document.getElementById("produtosContainer");

    // Se não estiver na página do marketplace, não executa.
    if (!produtosContainer) return;

    const categoriaFiltro = (produtosContainer.dataset.categoria || "").trim();
    const usuarioId = (produtosContainer.dataset.usuarioId || "").trim();
    const apiUsuarioId = (produtosContainer.dataset.apiUsuarioId || "").trim().toLowerCase();

    // Verdadeiro se o produto foi anunciado pelo usuário logado.
    function ehProdutoProprio(produto) {
        return !!apiUsuarioId &&
            !!produto.vendedorId &&
            String(produto.vendedorId).toLowerCase() === apiUsuarioId;
    }

    // Cada usuário terá seu próprio carrinho.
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

    function salvarCarrinho(carrinho) {
        if (!chaveCarrinho) return;

        localStorage.setItem(chaveCarrinho, JSON.stringify(carrinho));
    }

    // Verifica se o produto já está no carrinho.
    function produtoEstaNoCarrinho(produtoId) {
        return obterCarrinho().some(
            p => String(p.id).toLowerCase() === String(produtoId).toLowerCase()
        );
    }

    // Redireciona para o login quando necessário.
    function exigirLogin() {
        if (!usuarioId) {
            window.location.href =
                "/Identity/Account/Login?ReturnUrl=%2FHome%2FIndex";

            return false;
        }

        return true;
    }

    const inputPesquisa = document.querySelector(".barra-pesquisa input");

    let todosProdutos = [];
    let produtosExibidos = [];
    let temporizadorImagens = null;

    // ---------- EXIBE OS PRODUTOS ----------
    function mostrarProdutos(lista) {

        produtosExibidos = lista;
        produtosContainer.innerHTML = "";

        // Reinicia a troca automática quando a lista mudar.
        if (temporizadorImagens) {
            clearInterval(temporizadorImagens);
            temporizadorImagens = null;
        }

        if (lista.length === 0) {
            produtosContainer.innerHTML =
                `<p class="text-center text-white">Nenhum produto encontrado.</p>`;
            return;
        }

        lista.forEach((produto, index) => {

            produtosContainer.innerHTML += `
                <div class="col-6 col-md-4 col-lg-3">

                    <div class="card card-produto h-100 shadow"
                         style="cursor: pointer;"
                         data-produto-index="${index}">

                        <img
                         src="${produto.imagem}"
                         alt="${produto.nome}"
                         class="card-img-top imagem-produto-card"
                         data-imagem-atual="0"
                         style="width: 100%; height: 220px; object-fit: contain;"
                         onerror="this.closest('.col-6').remove()">

                        <div class="card-body text-center">
                            <h5>${produto.nome}</h5>

                            <p>
                                R$ ${Number(String(produto.preco).replace(",", "."))
                    .toLocaleString("pt-BR", {
                        minimumFractionDigits: 2,
                        maximumFractionDigits: 2
                    })}
                            </p>

                            <button type="button"
                                    class="btn btn-success btn-detalhes">
                                Ver detalhes
                            </button>
                        </div>

                    </div>
                </div>
            `;
        });

        // Troca as fotos dos produtos a cada 8 segundos.
        temporizadorImagens = setInterval(function () {

            const cards = produtosContainer.querySelectorAll(".card-produto");

            cards.forEach(card => {

                const index = Number(card.dataset.produtoIndex);
                const produto = produtosExibidos[index];
                const imagem = card.querySelector(".imagem-produto-card");

                if (!produto || !imagem || produto.imagens.length <= 1) return;

                let proximaImagem = Number(imagem.dataset.imagemAtual) + 1;

                if (proximaImagem >= produto.imagens.length) {
                    proximaImagem = 0;
                }

                imagem.dataset.imagemAtual = proximaImagem;
                imagem.src = produto.imagens[proximaImagem];
            });

        }, 8000);
    }

    // ---------- FILTROS ----------
    function aplicarFiltros() {

        const texto = inputPesquisa
            ? inputPesquisa.value.toLowerCase().trim()
            : "";

        let filtrados = todosProdutos;

        if (categoriaFiltro) {
            filtrados = filtrados.filter(p =>
                p.categoria.toLowerCase() === categoriaFiltro.toLowerCase()
            );
        }

        if (texto) {
            filtrados = filtrados.filter(p =>
                p.nome.toLowerCase().includes(texto) ||
                p.categoria.toLowerCase().includes(texto)
            );
        }

        mostrarProdutos(filtrados);
    }

    // ---------- CARREGA PRODUTOS DA API ----------
    async function carregarProdutosDaApi() {

        try {
            const resposta = await fetch(`${API_BASE}/api/produtos`);

            if (!resposta.ok) {
                throw new Error(`Erro HTTP: ${resposta.status}`);
            }

            const produtosApi = await resposta.json();

            const produtosConvertidos = produtosApi.map(p => {

                const caminhosImagens = Array.isArray(p.imagensUrls) && p.imagensUrls.length > 0
                    ? p.imagensUrls
                    : (p.imagemUrl ? [p.imagemUrl] : []);

                const imagens = caminhosImagens.map(caminho => {
                    if (/^https?:\/\//i.test(caminho)) return caminho;
                    return `${API_BASE}/${caminho.replace(/^\/+/, "")}`;
                });

                let video = p.caminhoVideo || "";

                if (video && !/^https?:\/\//i.test(video)) {
                    video = `${API_BASE}/${video.replace(/^\/+/, "")}`;
                }

                return {
                    id: p.id,
                    nome: p.titulo || "Produto sem nome",
                    preco: p.preco,
                    categoria: p.categoria || "",
                    imagem: imagens[0] || "/img/produto1.jpg",
                    imagens: imagens,
                    video: video,
                    descricao: p.descricao || "",
                    vendedorId: p.vendedorId || null
                };
            });

            // Somente produtos reais da API, sem duplicar demonstrações.
            todosProdutos = produtosConvertidos;

            aplicarFiltros();

        } catch (erro) {

            console.error("Erro ao carregar produtos da API:", erro);

            todosProdutos = [];
            aplicarFiltros();
        }
    }

    // ---------- PESQUISA ----------
    if (inputPesquisa) {
        inputPesquisa.addEventListener("input", aplicarFiltros);
    }

    // ---------- DETALHES DO PRODUTO ----------
    produtosContainer.addEventListener("click", function (evento) {

        const card = evento.target.closest(".card-produto");

        if (!card) return;

        const index = Number(card.dataset.produtoIndex);
        const produto = produtosExibidos[index];

        if (!produto) return;

        const modalAntigo = document.getElementById("modalDetalhesProduto");

        if (modalAntigo) {
            modalAntigo.remove();
        }

        const modal = document.createElement("div");
        const midiasProduto = (produto.imagens && produto.imagens.length > 0
            ? produto.imagens
            : [produto.imagem]
        ).map(url => ({
            tipo: "imagem",
            url: url
        }));

        if (produto.video) {
            midiasProduto.push({
                tipo: "video",
                url: produto.video
            });
        }
        modal.id = "modalDetalhesProduto";

        modal.style.cssText = `
            position: fixed;
            top: 0;
            left: 0;
            width: 100%;
            height: 100%;
            background: rgba(0, 0, 0, 0.65);
            display: flex;
            align-items: center;
            justify-content: center;
            z-index: 9999;
            padding: 20px;
        `;


        modal.innerHTML = `
    <div style="
        background: #fffaf5;
        width: 100%;
        max-width: 900px;
        max-height: 90vh;
        overflow-y: auto;
        padding: 30px;
        border-radius: 18px;
        display: flex;
        flex-wrap: wrap;
        align-items: center;
        gap: 24px;
        position: relative;
        color: #4a2c17;
        box-shadow: 0 8px 30px rgba(0,0,0,0.3);
    ">

        <button type="button"
                id="fecharDetalhes"
                style="
                    position: absolute;
                    top: 12px;
                    right: 16px;
                    border: none;
                    background: transparent;
                    font-size: 28px;
                    cursor: pointer;
                    z-index: 20;
                ">
            &times;
        </button>

        <!-- GALERIA -->
        <div style="
            flex: 1 1 320px;
            min-width: 0;
            max-width: 350px;
            margin: 0 auto;
        ">

            <div style="position: relative; width: 100%;">

                <div id="areaMidiaDetalhes"></div>

                ${midiasProduto.length > 1 ? `
                    <button type="button"
                            id="imagemAnterior"
                            class="seta-imagem imagem-anterior">
                        &#10094;
                    </button>

                    <button type="button"
                            id="proximaImagem"
                            class="seta-imagem imagem-proxima">
                        &#10095;
                    </button>
                ` : ""}

                <p id="contadorImagens"
                   class="contador-imagens">
                    1 / ${midiasProduto.length}
                </p>

            </div>
        </div>

        <!-- INFORMAÇÕES -->
        <div style="
            flex: 1 1 350px;
            min-width: 0;
            display: flex;
            flex-direction: column;
            justify-content: center;
            gap: 12px;
            padding: 10px 5px;
        ">

            <h2 style="margin: 0;">
                ${produto.nome}
            </h2>

            <h3 style="color: #a85f2d;">
                R$ ${Number(String(produto.preco).replace(",", "."))
                .toLocaleString("pt-BR", {
                    minimumFractionDigits: 2,
                    maximumFractionDigits: 2
                })}
            </h3>

            <p style="overflow-wrap: anywhere;
                      word-break: break-word;
                      white-space: pre-wrap;
                      margin: 0;
                    ">${produto.descricao || "Sem descrição disponível."}</p>

            <p style="font-size: 0.85rem;
                      color: #6c757d;
                      margin: 0;
                    ">
                Desapeguei não se responsabiliza pela qualidade dos produtos,
                devolução apenas entrando em contato com o vendedor.
                Boas compras!
            </p>

            <div style="
                display: flex;
                flex-wrap: wrap;
                gap: 8px;
            ">
                <button type="button"
                        id="comprarAgora"
                        class="btn btn-success">
                    Comprar agora
                </button>

                <button type="button"
                        id="adicionarAoCarrinho"
                        class="btn btn-outline-success">
                    Adicionar ao carrinho
                </button>
            </div>

        </div>
    </div>
`;


        document.body.appendChild(modal);

        // Navegação entre as fotos do produto
        // Navegação entre fotos e vídeo
        let imagemAtual = 0;

        const areaMidia = document.getElementById("areaMidiaDetalhes");
        const contadorImagens = document.getElementById("contadorImagens");

        function mostrarMidia() {

            const midia = midiasProduto[imagemAtual];

            if (midia.tipo === "video") {

                areaMidia.innerHTML = `
            <video controls
                   style="width: 100%; height: 260px; object-fit: contain; background: #f4ede6; border-radius: 8px;">
                <source src="${midia.url}">
                Seu navegador não suporta vídeos.
            </video>
        `;

            } else {

                areaMidia.innerHTML = `
            <img src="${midia.url}"
                 alt="${produto.nome}"
                 style="width: 100%; height: 260px; object-fit: contain; background: #f4ede6; border-radius: 8px;">
        `;
            }

            contadorImagens.textContent =
                `${imagemAtual + 1} / ${midiasProduto.length}`;
        }

        mostrarMidia();

        const botaoAnterior = document.getElementById("imagemAnterior");
        const botaoProximo = document.getElementById("proximaImagem");

        if (botaoAnterior && botaoProximo) {

            botaoAnterior.addEventListener("click", function () {

                imagemAtual--;

                if (imagemAtual < 0) {
                    imagemAtual = midiasProduto.length - 1;
                }

                mostrarMidia();
            });

            botaoProximo.addEventListener("click", function () {

                imagemAtual++;

                if (imagemAtual >= midiasProduto.length) {
                    imagemAtual = 0;
                }

                mostrarMidia();
            });
        }
        document.getElementById("fecharDetalhes")
            .addEventListener("click", function () {
                modal.remove();
            });

        modal.addEventListener("click", function (eventoModal) {
            if (eventoModal.target === modal) {
                modal.remove();
            }
        });

        // ---------- BLOQUEIO: NÃO COMPRAR O PRÓPRIO PRODUTO ----------
        const produtoProprio = ehProdutoProprio(produto);

        if (produtoProprio) {
            const botoesCompra = document.getElementById("comprarAgora").parentElement;

            botoesCompra.innerHTML = `
                <div class="alert alert-warning w-100 mb-0">
                    Este anúncio é seu, por isso você não pode comprá-lo.
                </div>
            `;
        }

        // ---------- COMPRAR AGORA ----------
        const botaoComprarAgora = document.getElementById("comprarAgora");

        if (botaoComprarAgora) botaoComprarAgora
            .addEventListener("click", function () {

                if (!exigirLogin()) return;

                // Comprar agora: inicia um carrinho somente com o produto escolhido
                let carrinho = [];

                carrinho.push({
                    id: produto.id,
                    nome: produto.nome,
                    preco: produto.preco,
                    imagem: produto.imagem,
                    imagens: produto.imagens,
                    video: produto.video,
                    descricao: produto.descricao,
                    quantidade: 1
                });

                salvarCarrinho(carrinho);

                window.location.href = "/Pagamento/Index";
            });

        // ---------- ADICIONAR AO CARRINHO ----------
        const botaoCarrinho = document.getElementById("adicionarAoCarrinho");

        if (!botaoCarrinho) return;

        if (!usuarioId) {
            botaoCarrinho.textContent = "Entre para adicionar";
        } else if (produtoEstaNoCarrinho(produto.id)) {
            botaoCarrinho.disabled = true;
            botaoCarrinho.textContent = "Já está no carrinho";
        }

        botaoCarrinho.addEventListener("click", function () {

            if (!exigirLogin()) return;

            let carrinho = obterCarrinho();

            if (produtoEstaNoCarrinho(produto.id)) {
                alert("Este produto já está no seu carrinho. Só é permitida uma unidade por usuário.");
                return;
            }

            carrinho.push({
                id: produto.id,
                nome: produto.nome,
                preco: produto.preco,
                imagem: produto.imagem,
                imagens: produto.imagens,
                video: produto.video,
                descricao: produto.descricao,
                quantidade: 1
            });

            salvarCarrinho(carrinho);

            botaoCarrinho.disabled = true;
            botaoCarrinho.textContent = "Já está no carrinho";

            alert("Produto adicionado ao carrinho!");
        });
    });

    // Inicia o carregamento.
    carregarProdutosDaApi();
});

function comprarProduto(index) {
    window.location.href = "/Pagamento/Index";
}