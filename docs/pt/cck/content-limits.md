---
title: "Limites de conteúdo"
description: "Limites que a build atual do jogo aplica ao carregar avatares, props e mundos, com os valores e os efeitos de excedê-los."
tags: [cck, avatars, props, worlds, limits, reference]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "42c587c92313"
---

Antes de exibir um avatar, prop ou mundo, o jogo aplica um filtro que remove componentes proibidos e impõe limites fixos. Os limites por tipo de conteúdo ajudam a evitar configurações que só funcionam no editor.

Os valores foram conferidos na build estável 2026.4.0 (public, build 27217636) e na build correspondente com scripts (public-scripting, build 27217775). A lista de tipos que podem existir em cada conteúdo consta em [Componentes permitidos](/cck/allowed-components).

## Aplicação dos limites pelo filtro [#how-the-filter-applies-limits]

O filtro (`ABI_RC.Core.Util.ContentFiltering.ContentFilter`) percorre todos os componentes abaixo da raiz do conteúdo, inclusive os de objetos inativos, na ordem de `GetComponentsInChildren` do Unity. Quando um componente falha em uma verificação, o jogo o remove junto com qualquer componente do mesmo GameObject que o exija por `[RequireComponent]`. Ao atingir um limite de quantidade, os primeiros componentes nessa ordem são preservados e os seguintes são removidos. Assim, uma fonte em um filho mais profundo ou mais adiante na hierarquia pode desaparecer.

Avatares e props passam por duas filtragens, uma na preparação do prefab do bundle e outra a cada cópia instanciada. Em mundos, as duas etapas são executadas juntas no carregamento da cena. A criação de instâncias de materiais e a verificação dos limites por cópia ocorrem ao longo de vários quadros, com orçamento compartilhado de 3 ms por quadro entre todos os carregamentos em andamento. Para identificar por que um componente desapareceu no jogo, ative o log detalhado experimental do filtro de conteúdo. O jogo registra cada componente removido e o motivo.

## Avatares [#avatars]

| Limite | Valor | Efeito |
|-------|-------|----------------------|
| Fontes de áudio | 100 por avatar | A partir do 101º `AudioSource`, todos os componentes excedentes são removidos. |
| Filtros de áudio | 100 por avatar | A contagem inclui os seis filtros de áudio do Unity e `SteamAudioSource`. Os excedentes são removidos. |
| Ponteiros e gatilhos ativos | 256 no avatar local e 64 em cada avatar remoto | O registro mais antigo do avatar é removido para abrir espaço. Consulte [Ponteiros e gatilhos](#pointers-and-triggers). |
| Câmeras | Target Texture obrigatória | Câmeras sem textura de destino são removidas. A profundidade fica entre 1 e 99. |
| `RectTransform` | Proibido | O GameObject inteiro é excluído, inclusive os filhos, pois o filtro remove um transform proibido destruindo o GameObject que o contém. |
| Camadas | Fixadas pelo jogo | Todos os objetos passam para a camada 8 (PlayerLocal) no avatar local ou para 10 (PlayerNetwork) nos avatares dos outros jogadores. |
| Tags | Redefinidas | Todos os GameObjects passam a `Untagged`. |
| Ordenação de renderizadores | Camada padrão e ordem de no máximo 1 | O jogo redefine `sortingLayerID` e limita `sortingOrder` a 1. |
| Colliders que não são gatilhos | Abaixo do osso do quadril do avatar local | O jogo remove esses colliders. Os que permanecem recebem um `Rigidbody` cinemático se ainda não tiverem um. A regra preserva os colliders de gatilho do avatar local. |
| Colisão de partículas | Nunca atinge a camada 2 (Ignore Raycast) | O jogo retira a camada de `collidesWith` e limita `colliderForce` a 1.000.000. |
| Inicialização de scripts | 30 segundos | Na build com scripts, os scripts Lua do avatar precisam terminar a inicialização dentro de `ContentLoadMeta.TaskTimeoutSeconds`. Caso contrário, o carregamento falha com Async Error. |

Componentes permitidos apenas no avatar local, como [FPR Exclusion](/cck/components/fpr-exclusion) e [CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger), são removidos das cópias que outros jogadores veem.

## Props [#props]

| Limite | Valor | Efeito |
|-------|-------|----------------------|
| Fontes de áudio | 100 por prop | Os componentes `AudioSource` excedentes são removidos. |
| Filtros de áudio | 100 por prop | A contagem segue a mesma regra dos avatares. |
| Reprodutores de vídeo | 1 por prop | Apenas o primeiro [CVR Video Player](/cck/components/cvr-video-player) é preservado. |
| Ponteiros e gatilhos ativos | 64 por prop | O registro mais antigo do prop é removido. |
| Componentes Canvas | Apenas World Space | Um `Canvas` em Screen Space Overlay ou Screen Space Camera é excluído junto com o GameObject e seus filhos. |
| Câmeras | Target Texture obrigatória | Câmeras sem textura de destino são removidas. A profundidade fica entre 1 e 99. |
| Camadas | 0, 1, 2, 4, 5, 6, 7, 11 e 12 | Qualquer outra camada é alterada para 0 (Default). |
| Tags | Redefinidas | Todos os GameObjects passam a `Untagged`. |
| Ordenação de renderizadores | Camada padrão e ordem de no máximo 1 | A mesma regra dos avatares. |
| Raízes de conteúdo aninhadas | Proibidas | O [CVR Spawnable](/cck/components/cvr-spawnable) da raiz representa o próprio prop. Um segundo `CVRSpawnable` ou um `CVRAvatar` inserido no prop é removido. |
| [CVR Interactable](/cck/components/cvr-interactable) | Apenas gatilhos permitidos em props | O jogo remove os gatilhos fora da lista de props, muda todas as ações para Local Not Networked e remove as operações Spawn Object. |
| Scripts Lua com Local Only | Apenas para quem colocou o prop na cena | Um `CVRLuaClientBehaviour` com Local Only ativado é removido para os demais jogadores. |
| Colisão de partículas | Mesma regra dos avatares | O jogo retira a camada 2 e limita `colliderForce` a 1.000.000. |
| Inicialização de scripts | 30 segundos | Como em avatares, o carregamento do prop falha com Async Error se o tempo acabar. |

As camadas permitidas são Default (0), TransparentFX (1), Ignore Raycast (2), Water (4), UI (5), PassPlayer (6), BlockPlayer (7), MirrorReflection (11) e CameraOnly (12).

## Mundos [#worlds]

| Limite | Valor | Efeito |
|-------|-------|----------------------|
| Fontes de áudio, filtros e reprodutores de vídeo | Sem limite | O perfil de mundos não limita a quantidade desses componentes. |
| Ponteiros e gatilhos ativos | Saldo do limite de 4096 | Mundos não têm limite próprio e compartilham o total da cena com avatares e props. |
| Camadas reservadas | 9, 13, 14 e 15 | Objetos em PlayerClone (9), nas duas camadas reservadas do CVR (13 e 14) ou em UIInternal (15) são movidos para a camada 0. A mesma regra vale para prefabs de árvores em um `Terrain`. |
| Tags | Redefinidas | Todos os GameObjects passam a `Untagged`. |
| Câmeras | Profundidade de 1 a 99 | A profundidade é ajustada à faixa. Câmeras sem Target Texture são mantidas, mas ficam desativadas. |
| `CVRWorld` | Exatamente um, obrigatório | Se a cena não tiver um [CVR World](/cck/components/cvr-world), o carregamento falha. |
| Fator de LOD | 2 com campo de visão de 60 graus | O jogo aplica `2 * tan(fov / 2) / tan(30)` a cada carregamento de mundo, em função do campo de visão da câmera ativa. |

## Ponteiros e gatilhos [#pointers-and-triggers]

O [CVR Pointer](/cck/components/cvr-pointer) e os componentes de gatilho deixaram de usar colliders do Unity. Cada um se torna um emissor ou receptor de contato em `NAK.Contacts.ContactManager`, cujas capacidades fixas vêm de `NAK.Contacts.ContactLimits`.

| Limite | Valor | Efeito |
|-------|-------|----------------------|
| Contatos na cena | 4096 | Quando a cena atinge o limite, o jogo deixa de registrar ponteiros e gatilhos ativados a partir desse ponto. |
| Avatar local | 256 | Ao ativar outro contato, o jogo cancela o registro do contato mais antigo desse avatar. |
| Avatares de outros jogadores | 64 cada | A mesma regra de remoção do registro mais antigo. |
| Cada prop | 64 | A mesma regra de remoção do registro mais antigo. |
| Mundo | Sem limite próprio | Usa apenas o limite total de 4096. |
| Ponteiros que o jogo adiciona aos jogadores | Fora da contagem por avatar | Os ponteiros automáticos Head, Hand, Finger, Foot, Torso e Mouth pertencem ao jogador. Eles não contam para os limites de 256 ou 64 do avatar, mas contam para o total de 4096. |
| Tipos por gatilho | 16 | Só as primeiras 16 entradas da lista de tipos permitidos são usadas. Se houver uma lista de ponteiros permitidos, ela substitui a de tipos e também fica limitada às primeiras 16 entradas. |
| Ponteiros de partículas | 2 contatos cada | Um ponteiro em um Particle System usa um pool de dois emissores esféricos. Aceita até 2 partículas que entram a cada evento de gatilho, e cada emissor permanece ativo por 10 quadros. |
| Novos pares de colisão | 512 por quadro | Pares além dos primeiros 512 ficam fora da coleta naquele quadro. |

A contagem só inclui contatos habilitados. Um ponteiro cujo registro foi removido só volta a ser registrado após desativar e reativar o GameObject ou o componente. As tags são comparadas em minúsculas, de modo que `Hand` e `hand` correspondem ao mesmo tipo.

## Renderização e texturas [#rendering-and-textures]

| Configuração | Valor | Efeito |
|---------|-------|--------|
| Pesos de skinning | 4 ossos por vértice | Os dois níveis de qualidade do jogo (Low PC e High PC) usam quatro pesos de skinning, por isso os pesos a partir do quinto são descartados. |
| Streaming de mipmaps | Ativado por padrão | O orçamento de texturas corresponde a 80% da memória da placa de vídeo em MB. Abaixo de 2048 MB, o streaming é desativado. O jogador também pode desativá-lo nas configurações experimentais. |
| Redução de nível de mipmap | No máximo 2 | As configurações de qualidade permitem reduzir uma textura em até dois níveis de mipmap. |
| Fila de renderização de placas de identificação | 3010 | O texto das placas de identificação, as placas indicadoras e os balões de bate-papo são renderizados na fila 3010. Um material com fila mais alta é desenhado depois e pode encobri-los. |
| Profundidade da câmera | 1 a 99 | Aplica-se a câmeras de todos os tipos de conteúdo. |

O streaming de mipmaps só afeta texturas importadas com Streaming Mipmaps ativado. A quantidade de pesos de skinning e a redução de níveis de mipmap vêm das configurações de qualidade do jogo.

## Escala do jogador e limites do mundo [#player-scaling-and-world-bounds]

| Limite | Valor | Efeito |
|-------|-------|----------------------|
| Altura do avatar definida pelo jogador | 0,2 m a 5 m | O ajuste por gesto ou pelo menu fica entre `UniversalScaling.UserMinHeight` e `UserMaxHeight`. |
| Altura do avatar de outras origens | 0,01 m a 10.000 m | `AbsoluteMinHeight` e `AbsoluteMaxHeight` limitam as alturas definidas via OSC e pelo próprio jogo. |
| Distância da origem do mundo | 50.000 m | `CVRTools.MaxWorldBounds`. O jogo recusa teletransportes ou deslocamentos que terminariam fora do limite e faz o jogador reaparecer se ele ultrapassar essa distância ou se sentar em um assento além dela. |

A altura de reaparecimento é verificada separadamente, conforme descrito em [CVR World](/cck/components/cvr-world).

## Limites definidos por quem vê o conteúdo [#limits-viewers-set]

Algumas remoções dependem das configurações de quem vê a cena. Cada jogador escolhe separadamente, para amigos e para as demais pessoas, se categorias como áudio, filtros de áudio, áudio de longo alcance, partículas, câmeras, luzes, colliders, ossos dinâmicos, scripts ou shaders personalizados são removidas de avatares e props. A página [Componentes permitidos](/cck/allowed-components) lista a categoria de cada componente. Áudio de longo alcance é uma fonte com Spatial Blend abaixo de 1.

O jogador também pode definir um tamanho máximo de download. Esse limite só vale para avatares, vem desativado por padrão (0) e nunca se aplica ao avatar local. Um avatar acima do limite aparece como Blocked by Max Size.

A opção experimental Advanced Safety, desativada por padrão, impõe outros limites a avatares e props. Ela só se aplica a amigos quando o jogador ativa essa opção. A tabela mostra os valores padrão.

| Limite de Advanced Safety | Padrão |
|-----------------------|---------|
| Componentes Transform | 3000 |
| Profundidade da hierarquia | 50 |
| Fontes de áudio | 128 |
| Componentes Rigidbody | 32 |
| Constraints | 512 |
| Colliders | 256 |
| Componentes Animator | 64 |
| Luzes (exceto as marcadas como Not Important) | 2 |
| Partículas | 1.000.000 |
| Faixas de partículas | 10.000 |
| Malhas | 100 |
| Polígonos | 2.000.000 |
| Projetores | 20 |

Com Advanced Safety ativado, o jogo também limita as rajadas de partículas a 10.000, as formas de colisão de partículas a 256, os polígonos de partículas de malha a 100.000, os materiais a 750 e os valores de juntas de mola a 512.000. O jogo prioriza os componentes de objetos ativos e mais próximos da raiz da hierarquia e remove os demais.

## Limites de versões anteriores [#limits-from-older-release-notes]

Alguns limites anunciados em versões anteriores já não existem na build atual. O limite de 1000 renderizadores por avatar ou prop (2025r181) foi removido, e o código de carregamento e filtragem deixou de contá-los. A regra de RectMask2D em props (um por prop com até 250 renderizadores abaixo dele, de 2022r170) também foi removida. `RectMask2D` é permitido em props e mundos. O limite de 256 ponteiros para avatares, anunciado na versão 2026r181, só vale para o avatar local. Cada avatar remoto tem limite de 64.

## Tópicos relacionados [#related]

A implementação fica em `ABI_RC.Core.Util.ContentFiltering.ContentFilter`, `ABI_RC.Core.Util.ContentFiltering.ComponentHandlers`, `ABI_RC.Core.Util.ContentFiltering.ContentProfiles`, `ABI_RC.Core.Util.ContentFiltering.ContentPermissions`, `ABI_RC.Core.Util.ContentFiltering.AdvancedSafety`, `ABI_RC.Systems.ContentLoading.ContentLoadMeta`, `NAK.Contacts.ContactManager`, `NAK.Contacts.ContactLimits`, `ABI_RC.Systems.AvatarScaling.UniversalScaling` e `ABI_RC.Core.CVRTools`, em `Assembly-CSharp.dll`. Consulte [Componentes permitidos](/cck/allowed-components) para os componentes que o filtro preserva e [Limites do WASM](/wasm/limits) para os orçamentos dos scripts.
