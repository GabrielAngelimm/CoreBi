# Validação

## Estado atual — revisão da 1.0 (2026-11-23)

O que cada mudança precisa passar está no [workflow Verify](https://github.com/GabrielAngelimm/CoreBi/actions/workflows/verify.yml), que roda em todo push:

- Varredura de segredos em todo o histórico, paleta do tema, chaves de recurso do XAML, restore bloqueado, formatação e build Release sem avisos.
- A suíte padrão (`.\tools\Test.ps1`): regras do Engine que viram veredito na tela (1% low, notas, saúde de disco, bateria e plano de energia, limites da rede e do equilíbrio, limites dos históricos, migração das configurações), política de downloads e de processos, rede e M-Lab contra servidores locais, RTSS em memória isolada, overlay e a construção e navegação das 14 páginas WPF. Não precisa de internet, administrador nem hardware específico.
- Licenças: `licenses/packages.json` contra o lock e `THIRD-PARTY.md` contra o `packages.json`.
- Capturas das 14 páginas e dos estados de demonstração, nos temas claro e escuro, publicadas no branch `capturas/<branch>`.
- Publicação e instalador.

A revisão da 1.0 mexeu no código sem mudar telas aprovadas: regras de temperatura num lugar só, carga das DLLs nativas restrita, falhas isoladas por página, contraste do texto apagado, foco de teclado, animações que respeitam o Windows e remoção de código morto. O teste completo no PC do mantenedor é o último passo antes da publicação.

Continua fora do alcance automático o que está na tabela de [falhas cobertas e limites](#falhas-cobertas-e-limites): FPS em jogos, cargas longas, instalações reais, notebook e acessibilidade de ponta a ponta. As seções abaixo são o histórico de validações, cada uma com a data em que foi feita; números de testes e de páginas nelas valem para aquela data.

## FPS do OverlayBi e proteções do teste de carga — 2026-12-23

- Relato: no Rainbow Six Siege (DirectX 12), o OverlayBi mostrava 240 a 250 FPS com o contador do jogo em 120 a 130, em vários PCs. Causa no código: o coletor ETW recebia os eventos sem campos (só `AllEvents`, sem parser), então não separava as swapchains, e contava o Present de teste, que o PresentMon descarta. Qual dos dois o jogo faz não foi medido no PC do relato; a correção cobre os dois.
- Regressões: eventos sintéticos de Present de teste, falha `DXGI_ERROR_WAS_STILL_DRAWING`, `DXGI_STATUS_OCCLUDED` e fim perdido; leitura do layout bruto; e uma captura ETW real com duas swapchains D3D11 (WARP) em janelas ocultas e um Present de teste por frame, que precisa medir o ritmo da swapchain principal (roda no CI, que é administrador; sem administrador fica como SKIP).
- Ainda falta a comparação no jogo: abrir o Rainbow Six Siege com o contador dele ligado e conferir o OverlayBi e o resumo `frames.summary` no log.
- Temperatura da CPU escolhida por nome (Package, Tdie, Tctl/Tdie, Tctl): nos Ryzen com deslocamento, a primeira da lista era o Tctl, até 20 °C acima do real.
- Teste de carga: para se o sensor de temperatura que respondia no início some por 5 s (ou fica em pausa pela troca de dispositivos) e se o tique dos sensores para por 10 s.

## Alternativa M-Lab e tela de Rede — 2026-10-28

- Alternativa M-Lab: regressões verificam a proteção da API do motor, escolha de servidores HTTPS seguros, resposta sem capacidade, contagem de upload confirmada e a troca automática após uma falha. Um servidor WebSocket local exercita transferências NDT7 e respostas de upload com AppInfo ou somente TCPInfo. Em 28/10/2026, um teste real de upload com limite de 100 MB confirmou aproximadamente 453 Mbps pelo contador TCP, que inclui sobrecarga de protocolo. Uma medição isolada não valida a precisão em 1 Gbps nem garante resultados futuros. Nesta versão pessoal a tela usa a autorização prévia do proprietário; a distribuição requer o consentimento informado dos demais usuários.
- A tela de Rede com resultado e oito dados do adaptador foi renderizada em 1120 × 800 unidades WPF; a verificação confirmou que o conteúdo coube sem rolagem nesse tamanho. Resultados com muitas mensagens ou janelas menores ainda podem exigir rolagem.

## Teste de rede — 2026-10-28

- Build Release e regressões locais abrangem o aquecimento do download, o cálculo de upload com respostas pendentes, falha, tempo esgotado e cancelamento, além da comparação de latência no mesmo alvo e de pings sem resposta.
- O diagnóstico foi executado na conexão Ethernet desta máquina e comparado, em execuções separadas, ao Fast.com. A página Rede mostrou o resultado e o aviso de consumo variável. Isso não calibra todas as rotas, velocidades ou condições de rede, e não torna os testes equivalentes.
- Na revisão seguinte, a implementação anterior recebeu 429 com `Retry-After: 3600` após 37 requisições de download; houve 87 requisições de upload. A instrumentação bloqueou novas tentativas de download ao detectar a limitação. A revisão usa blocos maiores, interrompe todos os fluxos ao receber 429 e guarda o prazo para os próximos testes, inclusive após reinício. As regressões simulam a resposta, envio recusado, prazo persistido, cancelamento e respostas vazias; um servidor HTTP local também exercita dois downloads consecutivos e um upload por conexões reais, sem tráfego externo. O novo método ainda precisa de uma medição externa após terminar o prazo solicitado pelo servidor; os testes locais não comprovam a velocidade da conexão real.
- No ensaio externo após a primeira pausa, blocos de 250 MB receberam 403. Uma sonda de 50 MB recebeu 200, mas o teste com esse tamanho recebeu novo 429 com espera de 3.600 s após 20 requisições de download. Nas duas ocorrências de 429, o volume de download estava próximo de 1 GB; não foi possível determinar a regra do servidor. O método passou então a limitar os dados de cada fase, mantendo a contagem de bytes reais e a espera solicitada. O ensaio externo dessa última versão permanece pendente até o fim da nova pausa.

## Integração de tela cheia RTSS — 2026-10-23

- As 36 regressões locais passaram, incluindo cinco cenários de integração RTSS com memória mapeada real isolada: ABI v2.14/v2.20, preservação do slot zero e de outros clientes, atualização/limpeza do próprio slot, lock ocupado sem espera, tamanho excessivo, NUL, servidor ausente/seção recriada, offsets inválidos, processo inativo, formatação das opções e histórico limitado a 120 pontos.
- Build Release sem avisos/erros e publicação Windows x64 executados. Nenhuma dependência NuGet ou DLL de RTSS adicionada. O painel WPF e os arquivos XAML foram preservados; permanecem passando as regressões de identidade dos elementos e estabilidade de medidas/posições.
- O contrato foi conferido no SDK instalado. A instalação local tem metadados divergentes: executável com versão 7.3.5.28314, documentação com recursos 7.3.7 e seção em execução ABI 2.21. A referência de compatibilidade desta apresentação é RTSS 7.3.7+, com `FNT` e barra arredondada `R`, descritos no ReadMe e no layout oficial `horizontal.ovl` instalados. O CoreBi não redistribui nenhum desses arquivos.
- As regressões padrão não iniciam RTSS nem alteram jogos. No ensaio interativo posterior, a pedido do usuário, RTSS e o executável publicado foram abertos; o For Honor reaberto passou a constar na seção real do RTSS. A primeira apresentação revelou fonte/zoom herdados e fundo/colunas desalinhados. A segunda passou a projetar o painel WPF em camadas de posição fixa e a controlar a fonte/zoom só do conteúdo.
- **O usuário confirmou a apresentação final no For Honor configurado em tela cheia: quadros arredondados, fontes e restante da aparência equivalentes ao desktop.** Observou somente um pequeno deslocamento vertical dos separadores no RTSS e considerou desnecessário alterá-lo; essa diferença foi preservada. O cenário confirma o modo de tela cheia selecionado no jogo, não identifica por instrumentação se o Windows usa FSE legado ou Fullscreen Optimizations. Hotkey, comparação controlada de FPS/frametimes, outros anticheats/APIs/drivers/DPI e sessões longas ainda requerem ensaio próprio.
- Coleta passiva inicial de 59 amostras por cerca de um minuto: 22 com o slot CoreBi ativo, mediana de FPS RTSS de 60,04 e mediana de CPU do processo CoreBi de 0,284% da máquina (16 processadores lógicos). Working set médio aproximado de 277,5 MiB do CoreBi completo e 46,65 MiB do processo RTSS nesse trecho. Isso inclui todos os serviços já existentes do app; não é o incremento de RAM da integração. A coleta contém abertura/menu/trocas de foco e não constitui comparação A/B de impacto: o hook e o desenho do RTSS também consomem recursos dentro do processo do jogo. Evidência local ignorada em `artifacts/profiling/rtss-live`.
- Perfil isolado final (500 atualizações, todas as opções, painel projetado e contorno arredondado): mediana 0,7291 ms, p95 1,0848 ms, aproximadamente 74 KiB de alocações temporárias por tick; exclui coleta de sensores/ETW, renderer RTSS e FPS do jogo. Evidência local em `artifacts/profiling/rtss-cost/results-rounded.json`; harness ignorado na mesma pasta.

Detalhes da implementação e limites em [OVERLAY.md](OVERLAY.md).

## Correções do OverlayBi — 2026-10-23

- Regressões WPF reproduziram recriação das linhas e variação de largura de aproximadamente 49 px no código anterior. Agora verificam a identidade dos elementos, atualização efetiva do texto, posições, dimensões constantes nas mudanças de dígitos e perda de FPS, além de troca de seleção e predefinições esparsas. Renderização de conferência: `artifacts/tests/overlay-after/overlay-layout.png`.
- Regressões de RAM verificam 24,4/32 GiB = 76,25%, dados ausentes/inválidos e sensores físicos/virtuais homônimos. GPU verifica soma por motor, máximo entre motores, isolamento de adaptadores/LUIDs de 64 bits, zero válido e dados ausentes/inválidos.
- O cálculo de RAM também foi testado com capacidades de 4, 8, 16, 24, 32, 64, 96, 128 e 1024 GiB e capacidade utilizável reduzida por reserva de hardware. Não depende de um total fixo de 32 GiB nem de marca de CPU/GPU. Essa matriz é uma regressão de cálculo, não um teste físico em nove computadores.
- `dotnet run --project tests/CoreBi.Tests -c Release -- artifacts/tests/overlay-telemetry --overlay-telemetry` consulta RAM física e os contadores PDH reais da RTX 4060 Ti sem abrir a janela. A fonte Windows e a fonte NVML podem divergir mais de 10 pontos; não medem a mesma definição de carga. Consultas em instantes/intervalos diferentes também podem divergir transitoriamente.
- Teste manual da versão corrigida confirmado pelo usuário em 2026-10-23, no For Honor em modo sem bordas: overlay estável e percentuais de RAM/GPU conferindo. Esta confirmação cobre o cenário testado; os testes automatizados certificam a estabilidade do layout e a coleta, não todos os caminhos de apresentação do Windows. Não houve implementação de overlay em tela cheia exclusiva.
- A documentação de design reside canonicamente em `docs/DESIGN.md`; a validação de recursos e sincronização da paleta é executada por `tools/check_resources.py` e `tools/sync_theme.py --check`.

Fontes técnicas: [sensores físicos](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/blob/3d331e3370efb858411f19511373eff65a218701/LibreHardwareMonitorLib/Hardware/Memory/TotalMemory.cs) e [virtuais](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/blob/3d331e3370efb858411f19511373eff65a218701/LibreHardwareMonitorLib/Hardware/Memory/VirtualMemory.cs) da versão 0.9.6 instalada; [definição de uso da GPU pelo Windows](https://devblogs.microsoft.com/directx/gpus-in-the-task-manager/).

## Revisão de organização — 2026-10-23

Verificações locais em 23/10/2026, Windows x64, SDK 10.0.402, Ryzen 7 5700X, RTX 4060 Ti, 32 GiB e SSD XPG GAMMIX S70 BLADE.

- As 24 regressões passaram, incluindo construção/navegação das 15 páginas, alternância de tema e exclusão entre cargas.
- A página de Rede recusou iniciar enquanto outra carga detinha o coordenador. Após fechar a janela, Disco/Energia/Rede recusaram novas coletas sem alterar os controles.
- O carregamento WPF real passou com administrador: 299 sensores, uma GPU, um cartão de disco e um de energia. Disco e Energia preencheram seus próprios controles usando o coletor compartilhado.
- O executor WPF usa os recursos reais da interface com um ciclo de aplicação isolado, sem disputar a instância única nem abrir outra janela do produto. A verificação passou com o CoreBi normal aberto.
- O build Release passou sem erros/avisos. Links relativos dos 12 documentos do projeto foram conferidos; avisos/licenças de terceiros permanecem preservados.

Os algoritmos de coleta e medição não foram alterados nesta revisão. As cargas gráficas/benchmarks e instalações externas não foram repetidas apenas por mudança de localização de arquivos. A compilação, as regressões e o carregamento real cobrem os fluxos reorganizados.

## Referência da versão 0.1.1

A [versão publicada](https://github.com/GabrielAngelimm/CoreBi/releases/tag/v0.1.1), commit `71d7cc9`, passou por **41 verificações distintas** na mesma máquina:

| Grupo | Resultado | Alcance |
| --- | --- | --- |
| Regressões e WPF | 24/24 | Regras, falhas e composição/navegação das páginas |
| Hardware administrativo | 4/4 | Sessão ETW inicia/para, inventário, sensores e armazenamento |
| Inicialização WPF | 1/1 | Coleta, binding e timer; ETW ocioso sem consumidor |
| Integrações | 4/4 | winget --version, metadados NVIDIA, busca de drivers WU, ACL e arquivo temporário próprio |
| Cargas reais reduzidas | 8/8 | Disco, simulação CPU, RAM, carregamento, D3D11, DXR e início/parada do stress GPU/CPU |

Os testes de disco usaram 64 MiB; raster usou 640 × 360 por 3 s; DXR, três passagens de 1 s a 320 × 180. São verificações funcionais, sem equivalência aos presets completos de outros utilitários. A consulta NuGet com transitivas não retornou vulnerabilidades conhecidas em 23/10/2026. O executável self-contained abriu e respondeu; seus ZIPs foram publicados com SHA256.

A [CI daquela versão](https://github.com/GabrielAngelimm/CoreBi/actions/runs/39909144675) passou. O estado do código atual está no [workflow Verify](https://github.com/GabrielAngelimm/CoreBi/actions/workflows/verify.yml), que repete varredura do histórico, validação de tema/recursos, restore bloqueado, formato, build, suíte de regressões/WPF e publicação Windows.

## Falhas cobertas e limites

As regressões verificam falha de gravação/serialização, backup antes da remoção, restauração canônica e conflitos, cancelamento e saída de processos, vida útil dos sensores, dados não finitos, política de domínio/publicador, parcialidade do Windows Update, configurações de versões anteriores e hardware sem referência. Operações de inicialização usam backend isolado e persistência real de teste; a ACL foi testada com administrador e arquivo próprio temporário.

| Área | Validação ainda necessária |
| --- | --- |
| Overlay e gargalo | Comparação de FPS em jogos, APIs/modos de tela e calibração da tabela de desempenho relativo de CPU/GPU |
| Stress e benchmarks | Sessões longas, presets completos, repetibilidade e outros equipamentos |
| Inicialização | Remover/restaurar entradas de teste controladas, falhas parciais e reboot em ambiente dedicado |
| Drivers/apps/PawnIO | Instalações reais NVIDIA/AMD/WU/winget, backup pnputil, cancelamento, falhas e reboot |
| Rede, bateria e USB | Tráfego completo/comparação externa, notebook e conexão/desconexão física |
| Interface | Teclado, leitor de tela, alto contraste, DPI e outras máquinas; construção XAML não certifica acessibilidade |

Nenhuma entrada pessoal de inicialização foi modificada e nenhum driver/app foi instalado pelos testes. Resultados brutos locais podem conter caminhos/identificadores e não são incluídos no código público. Os mecanismos e limites de cada ferramenta estão em [FEATURES.md](FEATURES.md).
