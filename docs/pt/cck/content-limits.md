---
title: "Limites de conteúdo"
description: "Todos os limites fixos que a build atual do jogo aplica ao carregar avatares, props e mundos, com os valores e as consequências de excedê-los."
tags: [cck, avatars, props, worlds, limits, reference]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "1c1a7abab867"
---

Antes de exibir um avatar, prop ou mundo, o jogo remove os componentes que não permite e impõe alguns limites fixos. Esta página apresenta os limites de cada tipo de conteúdo para ajudar a evitar configurações que só funcionam no editor.

As informações desta página foram conferidas na build 27800784 da branch public (31 de dezembro de 2026). Os dados sobre inicialização de scripts foram conferidos na build com suporte a scripts (public-scripting, build 27800895). A lista de componentes que podem existir em cada tipo de conteúdo é apresentada separadamente em [Componentes permitidos](/cck/allowed-components).

## Aplicação dos limites [#how-limits-are-applied]

O jogo verifica todos os componentes abaixo da raiz do conteúdo, inclusive os de objetos inativos, na ordem em que o método `GetComponentsInChildren` do Unity os retorna (busca em profundidade, na ordem da hierarquia). Quando um componente falha em uma verificação, o jogo o remove junto com todos os componentes do mesmo GameObject que dependam dele por meio de `[RequireComponent]`. Ao atingir um limite de quantidade, o jogo preserva os primeiros componentes nessa ordem e remove os seguintes. Assim, uma fonte de áudio em um objeto filho mais profundo ou mais adiante na hierarquia é que acaba desaparecendo.

Os limites de quantidade são aplicados a cada cópia de um avatar ou prop quando entra na cena, em todos os clientes, de modo que as cópias de todos os jogadores estão sujeitas aos mesmos valores. O jogo não exibe nenhuma indicação ao jogador quando remove algo. Para identificar o que foi removido, ative Enable Verbose Logging em Content Filter, nas configurações Experimental, e consulte o log, conforme descrito em [Identificação dos componentes removidos](/cck/allowed-components#finding-out-what-was-removed).

## Avatares [#avatars]

| Limite | Valor | Efeito ao exceder o limite |
|-------|-------|----------------------|
| Fontes de áudio | 100 por avatar | O 101º componente `AudioSource` e todos os seguintes são removidos. |
| Filtros de áudio | 100 por avatar | A contagem inclui os seis componentes de filtro de áudio do Unity e `SteamAudioSource`. Os excedentes são removidos. |
| Ponteiros e gatilhos ativos | 256 no avatar local e 64 em cada avatar remoto | O jogo remove o registro mais antigo do avatar para abrir espaço. Consulte [Ponteiros e gatilhos](#pointers-and-triggers). |
| Câmeras | Target Texture obrigatória | Câmeras sem textura de destino são removidas. O valor de Depth é limitado à faixa de 1 a 99. |
| `RectTransform` | Proibido | O GameObject inteiro é excluído, inclusive os filhos, pois o filtro remove um transform proibido destruindo o GameObject ao qual pertence. |
| Camadas | Fixadas pelo jogo | Todos os objetos passam para a camada 8 (PlayerLocal) no avatar local e para a camada 10 (PlayerNetwork) nos avatares dos outros jogadores. |
| Tags | Redefinidas | Todos os GameObjects recebem a tag `Untagged`. |
| Ordenação de renderizadores | Camada de ordenação padrão, ordem de no máximo 1 | O jogo redefine `sortingLayerID` e limita `sortingOrder` a 1. |
| Colliders que não são gatilhos | Abaixo do osso do quadril do avatar local | São removidos. Os colliders que permanecem recebem um `Rigidbody` cinemático caso ainda não tenham um. Os colliders configurados como gatilhos no avatar local não são afetados por essa regra. |
| Colisão de partículas | Nunca atinge a camada 2 (Ignore Raycast) | O jogo retira essa camada de `collidesWith` e limita `colliderForce` a 1.000.000. |
| Inicialização de scripts | 30 segundos | Na build com suporte a scripts, os scripts Lua e WASM do avatar precisam concluir a inicialização em até 30 segundos. Caso contrário, o avatar não carrega naquele cliente e o log registra `Async tasks of ... did not finish in 30 seconds`. Quem visualiza o avatar passa a ver a figura substituta como um holograma vermelho, com o status Failed to load na placa de identificação. Se a falha ocorrer no cliente de quem usa o avatar, esse jogador também assume a figura substituta vermelha. Uma exceção durante a inicialização de um script Lua também impede o carregamento do avatar. Um erro de inicialização do WASM só é registrado no log, e o avatar carrega com os scripts WASM interrompidos. |
| Parâmetros sincronizados | 3200 bits | Os parâmetros que excedem o limite permanecem locais, sem aviso. Consulte [Sincronização e perfis do AAS](/avatars/aas-bookkeeping/). |

Componentes permitidos apenas no avatar local, como [FPR Exclusion](/cck/components/fpr-exclusion) e [CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger), são removidos das cópias que os outros jogadores veem.

## Props [#props]

| Limite | Valor | Efeito ao exceder o limite |
|-------|-------|----------------------|
| Fontes de áudio | 100 por prop | Os componentes `AudioSource` que excedem o limite são removidos. |
| Filtros de áudio | 100 por prop | A contagem segue a mesma regra dos avatares. |
| Reprodutores de vídeo | 1 por prop | Apenas o primeiro [CVR Video Player](/cck/components/cvr-video-player) é preservado. |
| Ponteiros e gatilhos ativos | 64 por prop | O jogo remove o registro mais antigo do prop. |
| Componentes Canvas | Apenas World Space | Um `Canvas` no modo Screen Space Overlay ou Screen Space Camera é excluído junto com o GameObject e seus filhos. |
| Câmeras | Target Texture obrigatória | Câmeras sem textura de destino são removidas. O valor de Depth é limitado à faixa de 1 a 99. |
| Camadas | 0, 1, 2, 4, 5, 6, 7, 11 e 12 | Qualquer outra camada é alterada para 0 (Default). |
| Tags | Redefinidas | Todos os GameObjects recebem a tag `Untagged`. |
| Ordenação de renderizadores | Camada de ordenação padrão, ordem de no máximo 1 | A mesma regra dos avatares. |
| Raízes de conteúdo aninhadas | Proibidas | O [CVR Spawnable](/cck/components/cvr-spawnable) da raiz representa o próprio prop. Um segundo componente `CVRSpawnable` ou um `CVRAvatar` dentro do prop é removido. |
| [CVR Interactable](/cck/components/cvr-interactable) | Apenas gatilhos permitidos em props | O jogo remove os gatilhos que não constam da lista de props, muda todas as ações para Local Not Networked e remove as operações Spawn Object. |
| Scripts Lua com Local Only | Apenas para quem colocou o prop na cena | Um [CVR Lua Client Behaviour](/cck/components/cvr-lua-client-behaviour) com Local Only ativado é removido para todos os jogadores, exceto quem colocou o prop na cena. |
| Colisão de partículas | Mesma regra dos avatares | O jogo retira a camada 2 e limita `colliderForce` a 1.000.000. |
| Inicialização de scripts | 30 segundos | A mesma regra dos avatares, verificada em cada cliente. Se a falha ocorrer no cliente de quem colocou o prop na cena, o HUD exibe Prop Failed to Load com o motivo Async Error, e o prop é excluído para todos. Nos demais clientes, o prop simplesmente não aparece e ninguém recebe uma mensagem. A lista de props do Quick Menu indica `Prop failed to load` quando está configurada para mostrar todos os props conhecidos, em vez de apenas os que estão na cena. |
| Valores sincronizados e sincronizações secundárias | 160 bytes, no máximo 160 entradas em cada lista | Os valores sincronizados são contabilizados primeiro, seguidos das sincronizações secundárias. A partir da primeira entrada que não cabe no limite, nenhuma das seguintes é sincronizada, e o log registra `<prop name> is over the sync limit, only the first <n> of its <total> sync values will sync` (ou sub-syncs). Uma lista com mais de 160 entradas é descartada por inteiro. Consulte [CVR Spawnable](/cck/components/cvr-spawnable). |

As camadas permitidas são Default (0), TransparentFX (1), Ignore Raycast (2), Water (4), UI (5), PassPlayer (6), BlockPlayer (7), MirrorReflection (11) e CameraOnly (12).

## Mundos [#worlds]

| Limite | Valor | Efeito ao exceder o limite |
|-------|-------|----------------------|
| Fontes de áudio, filtros e reprodutores de vídeo | Sem limite | O perfil de mundos não limita a quantidade desses componentes. |
| Ponteiros e gatilhos ativos | O que restar do limite de 4096 | Mundos não têm limite próprio e compartilham o total da cena com todos os avatares e props. |
| Camadas reservadas | 9, 13, 14 e 15 | Objetos em PlayerClone (9), nas duas camadas reservadas do CVR (13 e 14) ou em UIInternal (15) são transferidos para a camada 0. A mesma regra vale para os prefabs de árvores de um `Terrain`. |
| Tags | Redefinidas | Todos os GameObjects recebem a tag `Untagged`. |
| Câmeras | Depth de 1 a 99 | O valor de Depth é limitado a essa faixa. Câmeras sem Target Texture são preservadas, mas ficam desativadas. |
| `CVRWorld` | Exatamente um, obrigatório | Se a cena não tiver um [CVR World](/cck/components/cvr-world), o carregamento falha e o log registra `The world scene has no CVRWorld!`. |
| [Game Instance Controller](/cck/components/game-instance-controller) | 5 por mundo, 16 equipes cada | Um controlador com mais de 16 equipes é removido ao carregar o mundo. Após registrar cinco controladores, o jogo ignora os demais e registra `Ignoring game instance controller <id>, the world already has 5` no log. |
| Fator de LOD | 2 com campo de visão de 60 graus | O jogo define esse fator a cada carregamento de mundo pela fórmula `2 * tan(fov / 2) / tan(30)`, em função do campo de visão da câmera ativa. |
| Tamanho de download e tamanho descomprimido | Não se aplicam | Os limites de tamanho definidos pelos jogadores só se aplicam a avatares e props. |

## Sons pontuais [#one-shot-sounds]

Os componentes [CVR Particle Sound](/cck/components/cvr-particle-sound) e [Gun Controller](/cck/components/gun-controller) reproduzem seus clipes como sons pontuais. O jogo limita, por categoria, a quantidade desses sons que podem ser reproduzidos simultaneamente em todo o conteúdo carregado.

| Categoria | Sons simultâneos |
|----------|----------------|
| Avatares | 10 |
| Props | 25 |
| Mundos | 50 |

Quando uma categoria atinge o limite, o jogo procura outro avatar, prop ou mundo da mesma categoria que detenha mais sons pontuais do que o solicitante teria com a inclusão do novo som. Se encontrar, o jogo interrompe o som mais antigo do conteúdo com o maior número de sons e reproduz o novo. Caso contrário, descarta o novo som. Um som à espera do atraso correspondente à velocidade do som já entra na contagem. Cada som libera sua vaga quando termina a reprodução ou quando transcorre, desde o início programado, um período igual à duração do clipe dividida pelo valor absoluto do tom (considerado como no mínimo 0,1), mais um segundo, o que ocorrer primeiro. Destruir o componente de som de partículas ou a arma que iniciou o som interrompe sua reprodução.

Na prática, um único avatar não consegue monopolizar todas as vagas em detrimento dos demais, mas cada cliente reproduz no máximo 10 sons pontuais de avatares ao mesmo tempo, compartilhados entre todos os avatares carregados. Use clipes curtos para sons pontuais e evite disparar muitos de uma vez, pois alguns podem ser interrompidos ou nem chegar a ser ouvidos.

## Ponteiros e gatilhos [#pointers-and-triggers]

O [CVR Pointer](/cck/components/cvr-pointer) e os componentes de gatilho deixaram de usar colliders do Unity. O jogo registra cada ponteiro e gatilho ativo em um sistema próprio de contatos com capacidades fixas.

| Limite | Valor | Efeito ao exceder o limite |
|-------|-------|----------------------|
| Contatos na cena | 4096 | Quando a cena atinge o limite, os ponteiros e gatilhos ativados a partir desse ponto deixam de ser registrados. |
| Avatar local | 256 | Ao ativar outro contato, o jogo cancela o registro do contato mais antigo desse avatar. |
| Avatares de outros jogadores | 64 cada | A mesma regra de remoção do registro mais antigo. |
| Cada prop | 64 | A mesma regra de remoção do registro mais antigo. |
| Mundo | Sem limite próprio | Sujeito apenas ao limite total de 4096. |
| Ponteiros que o jogo adiciona aos jogadores | Fora da contagem por avatar | Os ponteiros automáticos Head, Hand, Finger, Foot, Torso e Mouth pertencem ao jogador. Eles não entram no limite de 256 ou 64 do avatar, mas contam para o total de 4096. |
| Tipos por gatilho | 16 | Apenas as primeiras 16 entradas da lista de tipos permitidos do gatilho são usadas. Se o gatilho tiver uma lista de ponteiros permitidos, ela substitui a lista de tipos e também fica limitada às primeiras 16 entradas. |
| Ponteiros de partículas | 2 contatos cada | Um ponteiro em um Particle System toca gatilhos com no máximo 2 partículas por vez. A cada evento Enter do módulo Trigger do sistema de partículas, ele seleciona até 2 partículas, posiciona uma esfera na posição de cada uma, com tamanho igual ao da partícula multiplicado por Radius Scale do módulo Trigger, e mantém a esfera ativa por 10 quadros. |
| Sobreposições verificadas | 512 por quadro | O jogo verifica no máximo 512 sobreposições entre ponteiros e gatilhos por quadro em toda a cena. Os pares que já estavam em contato mantêm sua vaga, e os novos que excedem o limite não são detectados naquele quadro. |

A contagem inclui apenas contatos ativos. Um ponteiro cujo registro tenha sido removido só volta a ser registrado depois que o GameObject ou o componente for desativado e reativado. O jogo compara as tags em minúsculas, portanto `Hand` e `hand` correspondem entre si.

## Renderização e texturas [#rendering-and-textures]

| Configuração | Valor | Efeito |
|---------|-------|--------|
| Pesos de skinning | 4 ossos por vértice | Os dois níveis de qualidade disponíveis no jogo (Low PC e High PC) usam quatro pesos de skinning, de modo que os pesos a partir do quinto são descartados. |
| Streaming de mipmaps | Ativado por padrão | O limite de memória para texturas corresponde a 80% da memória da placa de vídeo em MB. Se esse valor for inferior a 2048 MB, o streaming é desativado. Os jogadores também podem desativá-lo nas configurações experimentais. |
| Redução de nível de mipmap | No máximo 2 | As configurações de qualidade do jogo permitem que o streaming reduza uma textura em no máximo dois níveis de mipmap. |
| Fila de renderização de placas de identificação | 3010 | O texto das placas de identificação, as placas indicadoras e os balões de bate-papo são renderizados na fila 3010. Um material com fila mais alta é desenhado depois e pode encobri-los. |
| Profundidade da câmera | 1 a 99 | Aplica-se às câmeras de todos os tipos de conteúdo. |

O streaming de mipmaps só afeta as texturas importadas com Streaming Mipmaps ativado. Os pesos de skinning e a redução de nível de mipmap são determinados pelas configurações de qualidade do jogo, independentemente de scripts.

## Escala do jogador e limites do mundo [#player-scaling-and-world-bounds]

| Limite | Valor | Efeito ao exceder o limite |
|-------|-------|----------------------|
| Altura do avatar definida pelo próprio jogador | 0,2 m a 5 m | O ajuste de escala por gestos ou pelo menu fica restrito a essa faixa. |
| Altura do avatar definida por qualquer outra fonte | 0,01 m a 10.000 m | As alturas definidas via OSC ou pelo próprio jogo ficam restritas a essa faixa. |
| Distância da origem do mundo | 50.000 m | O jogo recusa teletransportes ou movimentos que terminariam além desse limite, impede o uso de assentos que estejam além dele e faz o jogador reaparecer se ele acabar ultrapassando essa distância. |

A altura de reaparecimento é verificada separadamente, conforme descrito em [CVR World](/cck/components/cvr-world).

## Limites definidos pelos jogadores [#limits-viewers-set]

Algumas remoções dependem de quem visualiza o conteúdo. Cada jogador define nas configurações do filtro de conteúdo, separadamente para amigos e para as demais pessoas, se categorias como áudio, filtros de áudio, áudio de longo alcance, partículas, câmeras, luzes, colliders, ossos dinâmicos, scripts ou shaders personalizados são removidas de avatares e props. A página [Componentes permitidos](/cck/allowed-components) indica a categoria de cada componente. A categoria de áudio de longo alcance não remove componentes. Ela marca o áudio de avatares e props como áudio de curto alcance, conforme descrito em [Filtragem de conteúdo](/cck/content-filtering#audio).

Cada jogador também dispõe de dois limites de tamanho, configurados separadamente para avatares e props: o tamanho de download, de 200 MB por padrão, e o tamanho descomprimido, de 500 MB por padrão. O tamanho de download corresponde ao tamanho do arquivo. O tamanho descomprimido é o valor que os servidores do ChilloutVR informam para o conteúdo enviado e que as notas de versão da 2026.6.0 descrevem como estimativa de uso de memória. O jogo verifica primeiro o tamanho de download. Um conteúdo enviado sem tamanho descomprimido informado sempre passa na segunda verificação, e o valor 0 indica ausência de limite. Quem já tinha definido um limite na antiga configuração única de tamanho (Max Avatar Size ou Max Prop Size) conserva esse valor como limite de download. Para os demais jogadores, o limite de download começa em 200 MB, e o limite de tamanho descomprimido começa em 500 MB para todos.

Há algumas exceções a esses limites. O avatar local nunca é verificado em relação aos limites definidos pelo próprio jogador, inclusive os avatares de Build & Test. Avatares e props cuja exibição o jogador força pela moderação pessoal também ficam isentos. Mundos não têm limites de tamanho.

Se um avatar exceder qualquer um dos limites de outro jogador, o cliente desse jogador não o baixa. O jogador vê o [Lookalike](/avatars/lookalikes) do avatar, caso exista e a exibição do Lookalike esteja habilitada para quem usa o avatar. Caso contrário, vê a figura substituta. A placa de identificação exibe o status Download size ou Decompressed size. Para saber qual limite impediu o carregamento do avatar, procure no log desse jogador por `Blocked download for <avatar id> - MaxDownloadSize` (ou `MaxDecompressedSize`).

Um prop que excede algum limite não entra na cena do cliente desse jogador. A lista de props do Quick Menu indica `Prop was filtered: Blocked by Download Size` (ou `Blocked by Decompressed Size`) quando está configurada para mostrar todos os props conhecidos, em vez de apenas os que estão na cena. Os próprios props do jogador ficam sujeitos aos limites que ele definiu enquanto a filtragem de props locais (`PlayerLocalPropFiltering`, ativada por padrão) estiver ativa. Nesse caso, a solicitação para colocar um prop na cena inclui os limites de tamanho de props do jogador. Se o prop exceder um deles, o jogo recusa a solicitação e o HUD exibe Prop spawn refused com a mensagem "Over your max download size" ou "Over your max decompressed size". Se um prop do próprio jogador ainda assim chegar ao cliente acima de algum limite, o jogo o remove e o HUD exibe Your prop was removed e Blocked by Download Size ou Blocked by Decompressed Size. Com essa configuração desativada, os props do próprio jogador ficam isentos dos dois limites.

A opção experimental Advanced Safety (desativada por padrão e aplicada a amigos apenas se o jogador habilitar essa possibilidade) acrescenta seus próprios limites a avatares e props. A tabela apresenta os valores padrão.

| Limite de Advanced Safety | Padrão |
|-----------------------|---------|
| Componentes Transform | 3000 |
| Profundidade da hierarquia | 50 |
| Fontes de áudio | 128 |
| Corpos rígidos | 32 |
| Restrições | 512 |
| Colliders | 256 |
| Componentes Animator | 64 |
| Luzes (sem contar as marcadas como Not Important) | 2 |
| Partículas | 1.000.000 |
| Fitas de partículas | 10.000 |
| Malhas | 100 |
| Polígonos | 2.000.000 |
| Projetores | 20 |

Com Advanced Safety ativado, o jogo também limita as rajadas de partículas a 10.000, as formas de colisão de partículas a 256, os polígonos de partículas de malha a 100.000, os materiais a 750 e os valores de juntas de mola a 512.000. O jogo preserva primeiro os componentes de objetos ativos e mais próximos da raiz da hierarquia e remove os demais.

## Limites de versões anteriores [#limits-from-older-release-notes]

Alguns limites anunciados em versões anteriores já não existem na build atual. O limite de 1000 renderizadores por avatar e por prop (2025r181) deixou de valer. A build atual só limita renderizadores por meio dos limites opcionais de Advanced Safety apresentados acima. A antiga regra de RectMask2D para props (um por prop com no máximo 250 renderizadores abaixo dele, da versão 2022r170) também foi removida. O componente `RectMask2D` é permitido em props e mundos. O limite de 256 ponteiros para avatares anunciado na versão 2026r181 só se aplica ao avatar local, enquanto cada avatar remoto tem limite de 64.

## Tópicos relacionados [#related]

Para saber quais componentes são preservados, consulte [Componentes permitidos](/cck/allowed-components). As configurações de filtro dos jogadores são descritas em [Filtragem de conteúdo](/cck/content-filtering), e os limites de execução de scripts em [Limites do WASM](/wasm/limits).
