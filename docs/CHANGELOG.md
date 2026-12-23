# Mudanças

## 1.0.1 — 2026-12-23

Correção do FPS do OverlayBi, que em alguns jogos aparecia com quase o dobro do valor real, e duas proteções a mais nos sensores e no teste de carga. Para atualizar, rode o instalador novo por cima: configurações e históricos continuam.

### OverlayBi e Gargalo

- **FPS certo em jogos com mais de uma swapchain ou com o Present de teste a cada frame.** No Rainbow Six Siege, por exemplo, o overlay mostrava 240 a 250 FPS com o contador do jogo em 120 a 130. A contagem agora segue as regras do PresentMon (Intel): separa as swapchains e mede só a principal, ignora o Present de teste, que não mostra frame, e não conta as chamadas que falharam.
- Frametime e 1% low ficam estáveis pelo mesmo motivo: os intervalos falsos de quase 0 ms saíram da conta.
- O log local (`Logs\corebi.log`, na pasta de dados do CoreBi) registra por jogo quantas swapchains ele usa e quantos Present ficaram fora da conta, para conferir depois de jogar. Os detalhes estão em [OVERLAY.md](https://github.com/GabrielAngelimm/CoreBi/blob/main/docs/OVERLAY.md#como-o-fps-é-medido).

### Sensores

- **Temperatura do processador nos Ryzen 1000 e 2000 X:** a leitura principal passa a ser o Tdie. Antes vinha o Tctl, que marca 10 a 20 °C a mais só para o controle das ventoinhas.

### Teste de carga

- O teste para sozinho se o sensor de temperatura que respondia no início deixar de responder por 5 s, ou se as leituras dos sensores pararem de chegar por 10 s. Antes a carga seguia sem o corte por temperatura nesses casos.

## 1.0.0 — 2026-11-23

A primeira versão do CoreBi: monitoramento, diagnóstico e testes de hardware para Windows num app só, sem conta e sem servidor próprio. São 14 páginas em quatro grupos, com tema claro e escuro, e tudo roda no seu PC.

### Visão geral

- O PC numa tela só: uso do processador e da placa de vídeo, anéis de RAM, VRAM e disco, saúde do sistema, últimos testes e dispositivos conectados. Cada item leva à página dele.

### Monitoramento

- **Ficha técnica:** as especificações completas do computador em seis abas (sistema operacional, processador, placa de vídeo, memória RAM, placa-mãe e BIOS, armazenamento). Exporta um relatório em HTML, PDF (A4) ou JSON com as partes que você escolher, sem números de série nem o nome do usuário.
- **Sensores:** todos os sensores do hardware com valor atual, mínimo e máximo, filtrados por componente, por tipo ou pela busca.
- **Placa de vídeo:** a placa ao vivo numa tela (uso, clocks, temperatura, consumo, memória e o que limita o clock) e a ficha técnica completa.
- **Armazenamento:** saúde, vida útil, temperatura e espaço de cada SSD e HD, com SMART, odômetro (horas ligado, total gravado e lido) e régua térmica.
- **Energia:** consumo da sessão, plano de energia com troca na hora, bateria (capacidade, desgaste e ciclos) e tensões.
- **Rede:** latência, jitter e perda até o roteador e a internet, tempo de DNS, velocidade sustentada de download e upload (Cloudflare, com o M-Lab de reserva), latência sob carga e histórico dos testes.

### Jogos e desempenho

- **OverlayBi:** FPS, processador, placa de vídeo, VRAM e RAM por cima do jogo, com a posição escolhida numa prévia do monitor. Funciona também em tela cheia exclusiva com o RTSS, e **Ctrl + Shift + O** liga e desliga mesmo com o jogo aberto.
- **Teste de carga:** estabilidade de processador, RAM e placa de vídeo, com duração escolhida e corte automático por temperatura.
- **Benchmark:** render no processador, cena de jogo e ray tracing na placa de vídeo, simulação de jogo, memória e carregamento, e disco (sequencial com 8 pedidos na fila, como os benchmarks de disco conhecidos, e 4K aleatório). Cada teste guarda o seu histórico.
- **Gargalo:** durante o jogo, estima o que está segurando o FPS (processador, placa de vídeo, memória ou temperatura) e explica o porquê.

### Ferramentas

- **Instalar apps:** catálogo de 73 apps em 13 categorias, com ícones oficiais, kits prontos, busca e instalação em pacote pelo winget.
- **Drivers:** o driver da placa de vídeo com download oficial e assinatura conferida, as atualizações do Windows Update e backup e restauração de todos os drivers.
- **Inicialização:** os programas que abrem com o Windows, inclusive os da Microsoft Store, para ativar, desativar ou remover com backup.

### No app todo

- Paleta de comandos (**Ctrl + K**) que leva a qualquer página e às ações mais usadas.
- Tema claro e escuro, cada peça com a sua cor em todas as telas e animações que seguem o "Mostrar animações" do Windows.
- Leituras honestas: o que o hardware não informa aparece como ausente, nunca como zero.
- Sem conta, sem telemetria e sem servidor próprio. A internet só é usada quando você pede: testar a conexão, buscar drivers ou instalar apps.

### Instalação

- Instalador no tema claro ou escuro do Windows. Ele oferece o PawnIO (sensores internos do processador) e o RTSS (overlay em tela cheia exclusiva), baixados pelo winget das fontes oficiais. Também há uma versão portátil.
- O runtime do .NET vai junto e o programa vem pré-compilado, para abrir mais rápido.
- Código aberto em C# com .NET 10 e WPF, sob a licença MIT.

## 0.2.6 — 2026-11-20 (sem tag)

- FPS estimado removido do app: saem a página, o item do menu Jogos, as tabelas de FPS por jogo e a integração opcional com a API HowManyFPS, com o campo da chave. Uma chave que estivesse salva é descartada na próxima gravação das configurações, e o pacote System.Security.Cryptography.ProtectedData, que só servia para cifrá-la, saiu do projeto. O FPS medido continua igual no OverlayBi (inclusive pelo RTSS), no Gargalo e nos benchmarks.
- Dependências: System.Management e System.Diagnostics.EventLog 11.0.0.
- Fechamento ao trocar o driver de vídeo com o CoreBi aberto: o app não cai mais. Enquanto o Windows troca dispositivos, as leituras pausam; se o driver de vídeo mudou, a placa sai das leituras até o CoreBi ser aberto de novo, e um aviso explica isso.
- Ferramentas (Inicialização, Instalar apps e Drivers) com um padrão só: console de tarefa ao lado do título, textos alinhados pela linha de base e uma linha curta dizendo o que é cada lista. Listas longas rolam dentro do painel, e a página cabe na tela.
- Benchmark e Teste de carga viraram uma bancada de teste: a peça testada, as leituras ao vivo e a régua de resultado ficam alinhados; FPS e 1% low ganham o nome por extenso ("quadros por segundo", "quadros mais lentos").
- Placa de vídeo e Gargalo redesenhados: os instrumentos da placa têm número e unidade na mesma linha de base; o Gargalo diz o nome por extenso de cada sigla (placa de vídeo, processador, memória) e explica o que mostra quando nenhum jogo está aberto.
- Visão geral, OverlayBi, Discos e Rede com o alinhamento revisado. O OverlayBi mostra o nome por extenso embaixo de cada grupo (quadros por segundo, placa de vídeo, memória da placa de vídeo, processador, memória), e a Rede explica cada leitura na dica.
- Energia, Sistema e Sensores com o alinhamento revisado. Tensões ganha uma linha explicando o que é a faixa âmbar; os clocks dos núcleos dizem "velocidade em MHz".
- Barra lateral e barra de título alinhadas: a central de monitoramento e a busca de páginas ficam na mesma linha de base dos textos vizinhos.
- Padrão das telas: o subtítulo da página fica só para estado vivo; o cartão principal pode ter uma linha dizendo o que a página faz; siglas de grupo podem vir com o nome por extenso.

## 0.2.5 — 2026-10-31

- Refino da identidade visual: cor chapada, sem degradês nem brilhos. A página aberta no menu tem fundo fixo em verde-água escuro. Cada peça do computador tem a sua cor em todas as telas (processador verde escuro, placa de vídeo laranja, memória violeta, memória física e virtual em violeta mais escuro, armazenamento azul, placa-mãe bege, rede amarelo), e a placa de Sistema e o cabeçalho de Sensores ganham fundo claro na cor do componente.
- Ícones sem fundo e maiores em todo o app, inclusive no OverlayBi. As peças têm desenho próprio (processador, placa de vídeo, memória, VRAM, SSD, placa-mãe, rede, roteador, ventoinha).
- Texto de filtros, segmentos, opções, teclas e abas centralizado na vertical.
- Rede reorganizada: download e upload grandes à esquerda, latência e métricas à direita, caminho até a internet ocupando o espaço que sobra; cabe em 1120 × 800.

## 0.2.4 — 2026-10-31

- Identidade visual nova, a "Bancada iluminada" (docs/DESIGN.md): a interface deixa de ter verde-água em tudo e ganha cor com intenção. O que se clica acende no verde-água da marca (o botão principal de cada tela, o item escolhido no menu, numa pílula que desliza até a página aberta, interruptores, caixas marcadas, filtros e o foco do teclado). Cada peça do computador tem a sua cor, a mesma em todas as telas (processador verde-água, placa de vídeo cobre, memória lavanda, armazenamento azul, conferidas para daltonismo): gráficos com área que acende e some para baixo, anéis e medidores que acendem até a ponta, o ícone da peça num ladrilho da cor dela (Sistema, Sensores, Visão geral, Discos) e uma luz suave atrás do instrumento principal de cada tela. Saudável continua discreto (LED verde); só atenção e crítico ganham cor cheia. Títulos, menu, botões e rótulos passam para a letra DIN do logo, com títulos maiores. Movimento curto e com função: a seleção desliza, os anéis da Visão geral enchem ao abrir a página e o ponto ao vivo dos gráficos pulsa a cada leitura (só com a janela em primeiro plano e sem benchmark ou teste de carga rodando, para não pesar na medição). No OverlayBi os ícones dos grupos ficam todos na mesma cor.
- Rede: testa com a Cloudflare e, se a medição ficar incompleta, tenta automaticamente o M-Lab; o relatório identifica o servidor de velocidade. Nesta versão pessoal, o proprietário autorizou a publicação dos dados do M-Lab; a distribuição requer adequação ao consentimento informado exigido pelo serviço.
- Rede: o upload M-Lab aceita medições confirmadas via TCPInfo quando AppInfo está ausente, identifica a sobrecarga de protocolo e ignora amostras sem progresso relevante após o envio.
- Rede: o download desconsidera o aquecimento quando há tráfego e usa blocos maiores, com limite de dados por teste; o upload adapta os blocos, limita os dados e espera pelos envios em andamento antes de calcular a média. Ao receber 429, o teste é interrompido e respeita o prazo do servidor mesmo após reiniciar, sem exibir medidas parciais como definitivas. A latência sob carga compara o mesmo destino com e sem tráfego. Alvos sem resposta ficam inconclusivos, o adaptador prioriza a rota IPv4 e a dica informa o consumo variável de dados.

## 0.2.3 — 2026-10-26

- Sensores reformulado como um monitor de hardware. À esquerda, o índice funciona como filtro: "Visão geral" mostra todos os componentes e escolher um deles mostra só os sensores dele (os outros somem da lista). Ordem de uso: processador, placa de vídeo, armazenamento, placa-mãe, cada módulo de RAM instalado ("módulo 1 de 2"), rede e, por último, a memória física e a memória virtual do Windows (poucos dados, com uma dica explicando cada uma). Cada item mostra o nome inteiro, em até duas linhas. Cada item tem ícone próprio num bloco centralizado, que acende em azul-ciano quando está selecionado. Os filtros por tipo ficam acima do cartão de sensores, num grupo com o rótulo "Filtrar por tipo de sensor", e o índice e o cartão de sensores começam e terminam na mesma linha. Os sensores ficam num cartão só, com um cabeçalho por componente em duas faixas de tons diferentes: o nome em destaque com o tipo e a quantidade de sensores, e logo abaixo os nomes das colunas Atual, Mín., Média e Máx. A barra de rolagem começa abaixo do cabeçalho fixo e nunca fica escondida. O cabeçalho do componente à vista fica fixo no topo durante a rolagem; na Visão geral ele é empurrado e trocado pelo do próximo componente, sem sobrepor nem dar salto. Cada grupo tem título maior, com filete azul-ciano, e os sensores entram recuados embaixo, com leitura atual e mínimo, média e máximo da sessão alinhados pela vírgula; temperatura alta fica em âmbar ou vermelha. Cada leitura aparece uma vez só, na linha dela. Nomes técnicos viraram português claro ("CPU Core Max" → "Núcleo mais exigido", "GPU Hot Spot" → "Ponto mais quente", "Fan #2" → "Ventoinha 2"), com o nome original na dica. Filtros por tipo ("Todos os tipos", Temperaturas, Uso, Clocks, Consumo, Ventoinhas, Tensões e correntes, Dados) com a quantidade de sensores do componente escolhido, e só os tipos que ele tem; busca por sensor ou componente, cartões que recolhem e o botão "Zerar estatísticas". Placas de rede virtuais, Wi-Fi Direct, switches do Hyper-V, camadas de filtro dos drivers e o adaptador do depurador de kernel não são mais lidos nem listados; sensores que nunca responderam não aparecem e contadores (total lido, gravado) não mostram estatísticas. A página rola e solta os cartões quando sai de vista, para não gastar nada durante jogos.
- Sistema: a placa do componente e o botão escolhido ganharam o mesmo tom forte dos cabeçalhos de Sensores, e a faixa dos botões o tom intermediário. Os atalhos do processador, da memória RAM e da placa-mãe abrem Sensores já filtrado no componente certo (antes, o do processador abria a visão geral; RAM e placa-mãe não tinham atalho).
- Refinos finais: nas buscas (Sensores, Ctrl K e demais campos com texto de exemplo) o texto de exemplo some quando o campo recebe o foco, então o cursor pisca sozinho e nunca em cima da primeira letra. Energia mantém todos os cartões na mesma altura em qualquer plano (inclusive Economia de Energia): a prévia da troca ganhou o título curto "Prévia da troca" (o nome longo do plano quebrava em duas linhas) e o aviso de máximo abaixo de 100 % virou a cor âmbar do valor, com a explicação na dica, sem linha extra. O título de Rede começa na mesma altura das outras páginas. No OverlayBi saíram o selo "Prévia com FPS de exemplo" e o aviso de overlay desligado; os controles de posição, opacidade e tamanho formam uma faixa de medidas fixas, os subtítulos de "Posição e tamanho" e "O que mostrar" ficaram mais explicativos, e a temperatura da VRAM saiu de "O que mostrar" (não havia sensor confiável; ficam o uso em % e os GB usados, e seleções salvas com ela são migradas). A busca de Sensores solta o foco (cursor e seleção) com um clique em qualquer lugar fora dela. Trocar entre Pequeno, Médio e Grande (ou qualquer outro botão de segmento do aplicativo) não move mais os vizinhos.

## 0.2.2 — 2026-10-26

- Sistema reformulado como a ficha técnica do computador, num painel só. Em cima, seis botões com ícone, um por categoria (processador, placa de vídeo, memória RAM, placa-mãe e BIOS, armazenamento e sistema operacional). Embaixo, a ficha da escolhida: o nome da peça com quatro leituras grandes e, na largura toda, os dados em grupos com títulos fortes, cada um com uma frase que explica o assunto. Tudo em texto, sem LEDs nem etiquetas: os vereditos (virtualização, XMP/EXPO, dual channel, taxa da tela, Secure Boot, TPM, requisitos do Windows 11, modo de jogo, ativação) ficam no valor e, quando há o que fazer, a explicação vem embaixo; campos que o Windows não preenche não aparecem; clicar numa linha copia o valor. Processador: núcleos e threads (desempenho e eficiência nos híbridos), caches L1, L2 e L3 exatos, família, modelo e stepping, microcódigo, clock de referência e as instruções suportadas (AVX2, AVX-512...). Memória: velocidade em MT/s e MHz reais, perfil XMP/EXPO e dual channel estimados, memória utilizável e reservada, tipo de módulo (sem buffer ou registrada), os slots com os vazios e o canal de cada um, o arquivo de paginação e os módulos lado a lado com fabricante, part number, ranks, tensão e faixa aceita e posição. Placa de vídeo: chip, arquitetura, processo, lançamento, VRAM (tipo, barramento, largura de banda, Resizable BAR, quanto pode usar da RAM), unidades de processamento, clocks e TDP de referência, limite de energia, interface PCIe máxima e em uso, driver no formato que a NVIDIA divulga (566.36), BIOS da placa e DirectX; cada tela com taxa e o máximo aceito, cabo (HDMI, DisplayPort) e mês de fabricação. Placa-mãe: soquete, slots de memória e capacidade máxima, tipo de computador, BIOS com idade e o grupo de segurança com o tipo e o firmware do TPM. Armazenamento: o espaço livre aparece uma vez só (nas leituras); cada disco com interface, tipo, rotação (HDD), se é o disco do Windows, tabela e número de partições, setores, firmware, número de série, BitLocker, saúde informada pelo Windows e as unidades dele em proporção, com o sistema de arquivos. Windows: versão, build com a revisão, ativação, última atualização instalada, há quanto tempo está ligado, fuso horário e os ajustes que pesam em jogos (modo de jogo, agendamento de GPU por hardware, integridade da memória, inicialização rápida, plano de energia, captura em segundo plano e aceleração do mouse). O atalho para as leituras ao vivo fica no rodapé do card. A página mostra o hardware, não o uso ao vivo. A placa no topo é o resumo da peça e os grupos são a ficha completa: os dados de identificação (nome completo do processador, modelo da placa de vídeo, VRAM, versão do driver, resolução, fabricante e modelo da placa-mãe, versão da BIOS, RAM instalada e tipo, edição, arquitetura e idioma do Windows) aparecem no resumo e de novo no grupo deles; o que não se repete é um dado entre dois grupos. Valores crus do WMI ("True", "AuthenticAMD", cache em KB, textos de fábrica como "Default string") deram lugar a nomes legíveis, também no relatório.

- Relatório exportado refeito como um documento técnico: capa com o nome do computador, sumário com as seis categorias e a mesma ficha da página Sistema para cada uma (sistema operacional, processador, placa de vídeo, memória RAM, placa-mãe e BIOS, armazenamento com as unidades em barras), seguida do diagnóstico de discos, energia, rede, sensores e benchmarks. O logo do CoreBi abre a capa e fecha o documento; cada peça tem o resumo num painel próprio, com as leituras, antes da ficha. O HTML abre no tema do aplicativo e tem botões para alternar entre claro e escuro e para imprimir ou salvar em PDF; a impressão sai sempre clara, em A4, com cabeçalho, rodapé numerado ("Página X de Y"), grupos que não se partem e diagnóstico em página nova. Novo formato PDF na exportação, gerado pelo Microsoft Edge sem abrir janela (o mesmo motor da impressão, sem biblioteca nova); HTML e JSON continuam. Números de série e o nome do usuário ficam fora do arquivo. O JSON ganha as fichas (`fichas`). O botão "Exportar relatório" ganhou destaque: preenchido em verde-água, com ícone, estados de mouse e clique e o aviso "Gerando relatório…" (ou "Gerando PDF…"); o nome sugerido traz a data e a hora.

- OverlayBi: o controle de opacidade ficou mais fácil e fluido: clique no trilho leva o botão direto ao ponto, a roda do mouse ajusta de 5 em 5 (Shift: de 1 em 1) sem rolar a página, o passo é de 1 ponto e a área de pegar é maior. O overlay acompanha a mudança na hora, e a configuração só é gravada em disco quando o movimento para (antes cada passo gravava e reposicionava a janela, o que travava).

- Navegação instantânea: ao abrir Sensores, Discos, Sistema, Energia, Inicialização ou Instalar apps pela primeira vez, a página troca no mesmo instante e mostra um esqueleto de carregamento enquanto monta e lê os dados em segundo plano. A leitura NVMe de Discos saiu da thread da janela.

- Energia redesenhada: painel de alimentação (tomada, bateria ou nobreak) com os planos instalados e troca em um clique, com prévia dos valores do plano novo e confirmação antes de aplicar; ajustes do plano ativo (preferência e faixa do processador, turbo, tela e suspensão); consumo ao vivo do processador e da placa de vídeo, com a divisão em watts e histórico de 5 minutos; tensões (trilhos ATX com tolerância de ±5 % e tensões do processador, memória e placa de vídeo) e o uso do computador nos últimos 7 dias pelo registro de eventos do Windows, com os desligamentos bruscos marcados. Cabe numa tela com a janela maximizada.
- Visão geral: a atividade recente mostra até 5 linhas e "Ver histórico" abre a lista rolável dentro do próprio cartão, sem cobrir os outros; títulos e detalhes mais claros (ray tracing, memória, disco e render de CPU) e o detalhe do benchmark de memória fica mais curto ("Leitura 36 GB/s · mapa em 0,19 s").
- Discos: o odômetro (tempo ligado, ciclos, total gravado e lido) ganhou destaque ao lado da temperatura e a integridade virou uma faixa compacta em toda a largura.

## 0.2.1 — 2026-10-24

- Página do overlay: ícones dos grupos em cor neutra com glifos próprios (placa de vídeo, memória, processador), e a faixa "Detecção de FPS" enxuta, sem a lista de compatibilidade, só como funciona e o estado ("Aguardando o jogo").

- O limitador de desempenho NVIDIA (`gpu_perfcap`) saiu do OverlayBi; seleções salvas com ele são migradas sem perder os demais itens.
- O instalador ganhou explicação por componente e o componente RTSS, instalado em silêncio pelo winget junto do PawnIO (ambos marcados; a instalação "Somente o aplicativo" os dispensa). Nada de terceiros é incluído no setup.

- OverlayBi integra opcionalmente com RTSS aberto para apresentar o OSD dentro de jogos em tela cheia, inclusive exclusiva quando o jogo/driver/anticheat permitem. Usa memória compartilhada a 2 Hz, slot próprio, publicação não bloqueante e retorno ao painel WPF em falhas; sem novos pacotes, injeção própria ou alteração de perfis. Projeta as medidas do painel atual, com fonte/zoom próprios e cartão arredondado, preservando dados, cores, seleção e controles. Guia e limites em `docs/OVERLAY.md`.

- OverlayBi atualiza os textos e o gráfico sem recriar os elementos a cada amostra; os campos reservam espaço para a troca de dígitos e a janela só reaplica a posição quando necessário. Cores, fontes, tamanhos de texto, ordem e controles mantidos.
- RAM do overlay usa a mesma amostra física do Windows para GB e percentual: sensores de memória física e virtual do LibreHardwareMonitor têm o mesmo nome e podiam selecionar a memória virtual. Carga da GPU passa a usar os contadores de motores do Windows (motor mais ocupado, processos somados por motor e adaptador), compartilhada com a Visão geral, barra lateral e análise de gargalo. Temperaturas, clocks e demais sensores preservados.
- Janela maximizada respeita a barra de tarefas: antes ocupava a tela inteira e o rodapé de todas as páginas ficava escondido.
- O CoreBi abre sempre maximizado (com a barra de tarefas visível); Restaurar volta à janela de 1360 × 860 centralizada.
- Selo "ao vivo" da barra de título removido; o tema virou uma chave animada ("Modo escuro") acima da telemetria na barra lateral.
- Central de monitoramento na barra lateral com CPU, GPU, RAM e disco (no lugar do estado do teste de carga), oculta na Visão geral; marca maior no topo e a versão, só o número, na barra de título ao lado do botão de minimizar.
- Seleção da navegação e das listas sem o traço lateral: fundo elevado e ícone em verde-água, com transição curta.
- Visão geral cabe numa tela com a janela maximizada. Cartões de uso para processador e placa de vídeo e mostrador de anéis para RAM, VRAM e disco com uso e espaço livre, sem campos vazios. Setas levam a Sistema (processador, memória), Placa de vídeo e Discos; o gráfico principal mostra a leitura exata sob o mouse e pausa enquanto o mouse está sobre ele. Saúde do PC com selo de resumo e altura conforme o conteúdo; a atividade recente mostra quantos eventos couberem.
- Overlay cabe numa tela com a janela maximizada. O interruptor e o atalho ficam no cabeçalho; o monitor redesenhado mostra cantos tracejados clicáveis e uma prévia viva do overlay (a mesma caixa do jogo, com os itens marcados e os sensores ao vivo; o FPS é de exemplo quando não há jogo na frente). "O que mostrar" fica ao lado, com uma linha por componente (FPS, GPU, VRAM, CPU, RAM, Outros), itens em pílulas com visto, contagem e a predefinição atual marcada. A detecção de FPS desce para uma faixa com estado colorido e selos de compatibilidade. Opacidade ajustável (30% a 100%, 100% = totalmente opaco), três tamanhos maiores, traços verticais entre os dados de cada linha e dois novos presets: Gargalo e Térmico. A página passa a se chamar OverlayBi e abre a seção Jogos; "Padrão" virou "Essencial" (primeiro preset, também o padrão para quem nunca escolheu itens), com dicas específicas em cada preset. Nova opção Nome do hardware (ligada no Essencial): as linhas mostram o modelo, como CPU Ryzen 7 5700X, GPU RTX 4060 Ti e RAM 32 GB.
- Discos reformulada numa tela só com a janela maximizada. À esquerda, um rack com uma baia compacta por disco (nome, características e veredito em LED). À direita, o disco escolhido: placa com modelo, veredito, especificação e espaço por unidade; vida útil num arco em gomos com as faixas de atenção e crítica, desgaste, blocos de reserva e resistência estimada; temperatura ao vivo numa régua térmica com faixas, máxima registrada e histórico de 5 minutos; integridade (S.M.A.R.T., saúde do Windows e erros) e um odômetro com horas ligado, ciclos, total gravado e lido. SSDs NVMe passam a informar os blocos de reserva, o aviso crítico, os erros de mídia, os desligamentos inesperados, as horas ligado e os ciclos lidos direto do relatório de saúde do próprio disco (o Windows nem sempre repassa), também no relatório.
- Rede redesenhada e numa tela só com a janela maximizada. O botão do teste ganhou destaque num console ao lado do título, com a barra de progresso, que acompanha o trabalho real (pings enviados e segundos medidos de cada fase), as três etapas marcadas e a porcentagem. O diagnóstico virou um instrumento: download e upload em dois arcos espelhados com números grandes, latência no centro, leituras parciais durante o teste e jitter, perda, latência sob carga e DNS logo abaixo, sem textos de apoio. O caminho PC → roteador → internet mostra onde está o atraso, um traço compara os pings em repouso e durante o download, e os dados do adaptador aparecem antes mesmo do teste. O download deixou de ser pulado quando o servidor da Cloudflare recusa conexões logo após um teste anterior: o motor espera e tenta de novo e, se ainda assim falhar, diz o motivo no diagnóstico em vez de mostrar só um travessão. O relatório exportado continua com os mesmos campos.

## 0.2.0 — 2026-10-23

- Instalador `CoreBi-0.2.0-win-x64-setup.exe` (Inno Setup): instala em `Program Files`, cria atalhos e desinstalador e traz o driver PawnIO como componente marcado, instalado pelo winget. A desinstalação pergunta antes de apagar configurações e backups.
- Reformulação completa da interface (direção "Bancada"): novo design system com paleta de dois canais (verde-água para CPU e leitura ao vivo, cobre para GPU), cores de veredito reservadas a estados, Bahnschrift com algarismos tabulares para leituras, medidores segmentados, tema claro e escuro revisados e textos em caixa de frase.
- Shell novo: marca vetorial, navegação com ícones, telemetria permanente na barra lateral, pílula de estado dos sensores, cantos arredondados do Windows 11 e paleta de comandos (Ctrl + K) com busca sem acento.
- As 15 páginas redesenhadas: Visão geral com osciloscópio de dois canais, Benchmark com ladrilhos por teste, Teste de carga com cartões de componente e limites com unidade, Overlay com seletor de posição na prévia do monitor, selos de veredito coloridos em Discos, Energia, Rede e FPS estimado.
- Botões de iniciar e parar trocam cor, glifo e texto juntos; estados de alerta acompanham a troca de tema.
- Toast e overlay de jogo em grafite com números de largura fixa.
- `tools/check_resources.py` valida as chaves de recurso de XAML e C#.

- TraceEvent 4.0.0, System.Management e EventLog 10.0.13; locks completos e licenças de dependências sincronizados.

- Documentação concentrada em docs, com somente README na raiz; licenças centralizadas em licenses e referências de apresentação à base removidas.

- Disco, Energia e Rede com estado/handlers próprios, tarefas aguardáveis e proteção contra atualizações após fechamento.
- Tema, benchmark de disco e exportação separados nos diretórios correspondentes; remoção de encaminhamentos e método sem uso no shell.
- Executor WPF isolado da instância única do produto; cobertura de exclusão entre cargas e vida útil das páginas.
- Resumo de saúde de disco distingue falta de dados de ausência de problemas detectados.
- README exclusivamente técnico; contrato da interface movido para docs e documentação organizada por responsabilidade.
- Exclusões de artefatos ancoradas na raiz para não ocultar fontes em Features/Reports.

## 0.1.1 — 2026-10-23

- Isolamento de handlers/estado das três ferramentas administrativas em suas páginas, com contexto mínimo de vida útil.
- Inicialização com backup durável antes da remoção e restauração por registro canônico protegido; conflitos/falhas preservam a recuperação.
- Download de driver com domínio/redirecionamento validado, publicador exato, Authenticode e proteção contra substituição do arquivo.
- Windows Update com identidades por revisão, liberação de objetos COM e resultado individual/possibilidade de reboot.
- Processos com argumentos separados, saída limitada e cancelamento da árvore criada pelo aplicativo.
- Abertura/fechamento de sensores idempotentes, snapshots imutáveis, isolamento de dispositivo e ETW sob demanda.
- Benchmarks/stress com validação, cancelamento/limpeza e propagação de falhas de workers; HLSL separado em recursos incorporados.
- Configurações atômicas/normalizadas, diagnóstico local limitado, tratamento de falhas de gravação e cache de API validado/limitado.
- Hardware sem referência não produz FPS inventado; rede distingue ICMP bloqueado de ausência de conexão.
- 24 regressões lógicas/WPF e modos separados para hardware, integração e cargas reais; CI Windows, dependências/ações fixadas, varredura de segredos e documentação revisada.

## 0.1.0 — 2026-10-23

Primeira base independente CoreBi: marca autoral, divisão Engine/Desktop, 15 páginas mantidas, remoção do escopo excluído e correções iniciais de dados/concorrência. Créditos MIT e licenças de terceiros preservados.
