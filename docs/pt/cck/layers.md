---
title: "Camadas"
description: "Camadas do Unity reservadas pelo ChilloutVR, camadas permitidas em props, tratamento das camadas reservadas ao carregar mundos, matriz de colisão e camada exclusiva da câmera."
tags: [cck, layers, worlds, props, avatars, physics]
source: "ABI_RC.Core.CVRLayers (Assembly-CSharp.dll)"
sourceHash: "085a62459203"
---

O ChilloutVR atribui uma função fixa à maioria das 32 camadas do Unity e transfere objetos que ocupam camadas não permitidas para o tipo de conteúdo em questão. Essas regras são importantes na configuração de colisões em mundos, de barreiras que só bloqueiam jogadores, de props que precisam permanecer em uma camada especial e de objetos que só devem aparecer na câmera portátil.

## Tabela de camadas [#the-layer-table]

O CCK grava os nomes das camadas no Tag Manager do projeto. As camadas 6 a 15 sempre voltam a receber os nomes do CCK, enquanto as camadas 16 a 31 mantêm os nomes definidos no projeto. Os scripts obtêm os números das camadas por meio de `CVRLayers` (`CVR.CVRLayers` em Lua, `CVRLayers` no namespace `CVR` em WASM). Como os nomes das camadas 13 a 15 diferem dos usados no CCK, a tabela apresenta as duas formas.

| Índice | Nome no projeto do CCK | Nome em `CVRLayers` nos scripts | Finalidade | Permitida em props |
|-------|-----------------------|---------------|----------------|---------------|
| 0 | `Default` | `Default` | Geometria comum. O jogo transfere para esta camada os objetos que ocupam camadas não permitidas. | sim |
| 1 | `TransparentFX` | `TransparentFX` | Camada integrada do Unity. | sim |
| 2 | `Ignore Raycast` | `IgnoreRaycast` | Raycasts não atingem esta camada. Os gatilhos de [Gravity Zone](/cck/components/gravity-zone) ficam nela. Partículas de avatares e props nunca colidem com ela. | sim |
| 3 | (vazio) | `Layer3` | Sem uso no jogo. | não |
| 4 | `Water` | `Water` | Camada dos gatilhos de [Fluid Volume](/cck/components/fluid-volume). | sim |
| 5 | `UI` | `UI` | Interface de mundos e props. A câmera portátil tem uma opção própria para alternar sua exibição. | sim |
| 6 | `PassPlayer` | `PassPlayer` | Bloqueia `Default`, mas permite a passagem de jogadores. | sim |
| 7 | `BlockPlayer` | `BlockPlayer` | Bloqueia jogadores, mas permite a passagem de `Default`. | sim |
| 8 | `PlayerLocal` | `PlayerLocal` | Avatar local e colisão do jogador local. | não |
| 9 | `PlayerClone` | `PlayerClone` | Reservada pelo jogo. | não |
| 10 | `PlayerNetwork` | `PlayerNetwork` | Avatares dos demais jogadores. | não |
| 11 | `MirrorReflection` | `MirrorReflection` | Incluída na predefinição Reflect Players dos espelhos. A câmera do jogador também renderiza esta camada. | sim |
| 12 | `Camera Only` | `CameraOnly` | Visível na câmera portátil, mas oculta na visão do jogador (consulte a seção abaixo). | sim |
| 13 | `CVRReserved1` | `CVRReserved2` | Volume de pós-processamento do jogo. | não |
| 14 | `CVRReserved2` | `CVRReserved3` | Espelhos do mundo, para evitar que reflitam uns aos outros. | não |
| 15 | `CVRReserved3` | `UIInternal` | Menus e outras interfaces internas do jogo. | não |
| 16 a 31 | `CVRContent1` a `CVRContent16` | `CVRContent1` a `CVRContent16` | Livres para uso em mundos e abrangidas pela matriz de colisão personalizada. | não |

O comportamento de `PassPlayer` e `BlockPlayer` é determinado pelas configurações de física do jogo, independentemente dos componentes. A câmera de terceira pessoa atravessa `PassPlayer` e as camadas 2, 4 e 8 a 14.

## Avatares [#avatars]

O jogo determina todas as camadas dos avatares. Ao filtrar uma cópia de um avatar, o jogo move todos os GameObjects para `PlayerLocal` (8) no avatar local ou para `PlayerNetwork` (10) nos avatares remotos. O [Lookalike](/avatars/lookalikes) ou a figura substituta exibida no lugar de um avatar usa as mesmas camadas. A camada `PlayerLocal` (8) é usada para a figura que o jogador local assume enquanto o avatar carrega ou durante a prévia do próprio Lookalike, e `PlayerNetwork` (10) para as figuras dos demais jogadores. A prévia do avatar nos menus fica em `Camera Only` (12), única camada renderizada pela câmera de prévia. A prévia do Lookalike nos detalhes do avatar segue a mesma regra.

## Props [#props]

Props só podem usar as camadas 0, 1, 2, 4, 5, 6, 7, 11 e 12. Ao carregar um prop, o jogo transfere para `Default` todos os objetos que ocupam outras camadas. Essa verificação ocorre uma única vez, sobre o prop tal como foi criado. Assim, o jogo não volta a verificar uma camada definida posteriormente por um script.

A lista de camadas permitidas na build atual inclui `MirrorReflection`, embora notas de versão antigas não a mencionem.

## Mundos [#worlds]

Mundos podem usar todas as camadas, exceto as quatro que o jogo considera internas (9, `PlayerClone`, 13, 14 e 15). Nos scripts, `CVRLayers.IsInternalLayer(layer)` retorna `true` exatamente para essas camadas. Ao carregar um mundo, o jogo transfere para `Default` todos os objetos nessas camadas, tanto na cena quanto nos prefabs que o mundo instancia depois e nos protótipos de árvores do terreno. O próprio componente de espelho coloca os espelhos do mundo na camada 14 (consulte [CVR Mirror](/cck/components/cvr-mirror)).

Em Lua, vale a mesma regra em tempo de execução. Atribuir uma camada interna a `GameObject.layer` lança `InternalLayerUsedException`. É possível atribuir qualquer outra camada em Lua, inclusive em props e avatares, pois as verificações desses tipos de conteúdo só ocorrem durante o carregamento. O método de escrita de `GameObject.layer` em WASM não faz essa verificação. Em scripts de mundos e props, ele funciona em objetos do próprio conteúdo e aceita qualquer camada. Por isso, verifique a camada com `CVRLayers.IsInternalLayer` antes de atribuí-la. Em scripts de avatar, o método lança uma exceção, assim como todas as chamadas com verificação de acesso (consulte [Permissões](/wasm/permissions#avatar-scripts)).

## Matriz de colisão [#the-collision-matrix]

O jogo só permite alterar colisões que envolvam pelo menos uma camada de conteúdo (16 a 31). As colisões entre as camadas 0 a 15 sempre seguem as configurações de física do próprio jogo e não podem ser alteradas.

Sem uma matriz personalizada, todas as camadas colidem com as camadas 16 a 31, exceto `UI` (5) e `UIInternal` (15). Com Use Advanced Settings e Use Custom Collision Matrix ativadas no [CVR World](/cck/components/cvr-world), o jogo usa a `collisionMatrix` do mundo para definir as colisões entre esses pares de camadas. O CCK preenche essa matriz a partir das configurações de Physics do projeto com Capture Collision Matrix. Configure primeiro a matriz em Project Settings no Unity e capture-a antes de enviar o mundo.

| Par de camadas na matriz | Efeito no jogo |
|------------|----------------|
| Qualquer camada com uma camada de 16 a 31 | A colisão ocorre ou não conforme a matriz definida no projeto. |
| `PlayerLocal` (8) com uma camada de 16 a 31 | Também determina se o controlador do jogador local e a câmera de terceira pessoa colidem com essa camada de conteúdo. |
| Pares entre as camadas 0 a 15 | A matriz personalizada é ignorada. As configurações do jogo continuam em vigor. |

O jogo aplica a matriz ao carregar o mundo e restaura a matriz padrão ao carregar um mundo sem configurações avançadas.

## Câmeras e camada Camera Only [#cameras-and-the-camera-only-layer]

Quando o mundo tem uma câmera de referência, o jogo ignora a máscara de descarte dessa câmera. A câmera do jogador renderiza todas as camadas, exceto 12 (`Camera Only`), 13 e 15. Na ausência de uma câmera de referência, o jogo usa a máscara padrão, que também exclui essas três camadas. O pós-processamento da câmera do jogador sempre inclui o volume do jogo na camada 13 e nunca lê volumes da camada 12.

A câmera portátil usa a máscara da câmera do jogador como base, inclui a camada 12 e exclui a 15. Ela mantém opções próprias para `UI` (5), `PlayerLocal` (8), `PlayerClone` (9) e `PlayerNetwork` (10) e lê volumes de pós-processamento na camada 12. A câmera de trajetória também inclui a camada 12 e exclui 5 e 15.

Tudo o que estiver em `Camera Only` fica visível apenas na câmera portátil e no modo de trajetória, como objetos auxiliares ocultos, fundos para fotos ou um volume de pós-processamento que só afeta as imagens capturadas. Os espelhos só refletem essa camada se ela estiver incluída na máscara de reflexão. O CCK emite um aviso quando um espelho a inclui.

## Tópicos relacionados [#related]

A página [Filtragem de conteúdo](/cck/content-filtering) descreve as etapas de carregamento que alteram as camadas dos objetos, e [CVR Mirror](/cck/components/cvr-mirror) explica como o espelho trata as camadas.
