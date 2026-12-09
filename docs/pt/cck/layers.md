---
title: "Camadas"
description: "Camadas do Unity reservadas pelo ChilloutVR, camadas permitidas em props, alterações no carregamento de mundos, matriz de colisão e camada exclusiva da câmera."
tags: [cck, layers, worlds, props, avatars, physics]
source: "ABI_RC.Core.CVRLayers (Assembly-CSharp.dll)"
sourceHash: "f09bd8328f57"
---

O ChilloutVR atribui funções fixas à maioria das 32 camadas do Unity e move objetos que ocupam camadas proibidas para aquele tipo de conteúdo. Essas regras afetam colisões em mundos, barreiras que só bloqueiam jogadores, props que precisam permanecer em uma camada específica e objetos que devem aparecer apenas na câmera portátil.

## Camadas do Unity no ChilloutVR [#the-layer-table]

O CCK grava os nomes das camadas no Tag Manager do projeto. As camadas 6 a 15 sempre voltam aos nomes do CCK, enquanto as camadas 16 a 31 preservam os nomes definidos no projeto. As constantes em `ABI_RC.Core.CVRLayers` têm nomes ligeiramente diferentes para as camadas 13 a 15. A tabela mostra as duas referências.

| Índice | Nome no projeto do CCK | Constante do jogo | Finalidade | Permitida em props |
|-------|-----------------------|---------------|----------------|---------------|
| 0 | `Default` | `Default` | Geometria comum. O jogo move objetos de camadas proibidas para esta camada. | sim |
| 1 | `TransparentFX` | `TransparentFX` | Camada integrada do Unity. | sim |
| 2 | `Ignore Raycast` | `IgnoreRaycast` | Raycasts não atingem a camada. Os gatilhos de [Gravity Zone](/cck/components/gravity-zone) ficam nela, e partículas de avatares e props nunca colidem com ela. | sim |
| 3 | (vazio) | `Layer3` | Sem uso no jogo. | não |
| 4 | `Water` | `Water` | Camada dos gatilhos de [Fluid Volume](/cck/components/fluid-volume). | sim |
| 5 | `UI` | `UI` | Interface de mundos e props. A câmera portátil tem uma opção própria para exibi-la. | sim |
| 6 | `PassPlayer` | `PassPlayer` | Bloqueia `Default` e permite a passagem de jogadores. | sim |
| 7 | `BlockPlayer` | `BlockPlayer` | Bloqueia jogadores e permite a passagem de `Default`. | sim |
| 8 | `PlayerLocal` | `PlayerLocal` | Avatar local e colisão do jogador local. | não |
| 9 | `PlayerClone` | `PlayerClone` | Reservada pelo jogo. | não |
| 10 | `PlayerNetwork` | `PlayerNetwork` | Avatares dos outros jogadores. | não |
| 11 | `MirrorReflection` | `MirrorReflection` | Parte da predefinição **Reflect Players** dos espelhos. A câmera do jogador também renderiza a camada. | sim |
| 12 | `Camera Only` | `CameraOnly` | Visível na câmera portátil e oculta na visão do jogador, conforme descrito abaixo. | sim |
| 13 | `CVRReserved1` | `CVRReserved2` | Volume de pós-processamento do jogo. | não |
| 14 | `CVRReserved2` | `CVRReserved3` | Camada dos espelhos do mundo, para evitar que reflitam uns aos outros. | não |
| 15 | `CVRReserved3` | `UIInternal` | Menus e outras interfaces internas do jogo. | não |
| 16 a 31 | `CVRContent1` a `CVRContent16` | `CVRContent1` a `CVRContent16` | Livres para uso em mundos e cobertas pela matriz de colisão personalizada. | não |

O comportamento de `PassPlayer` e `BlockPlayer` vem das configurações de física do jogo, que ficam fora do código dos componentes. Segundo as notas de versão, desde 2024r174 `PassPlayer` também colide com `Ignore Raycast`, e os menus do jogo deixaram de colidir com ambas as camadas. Assim, uma barreira nessas camadas não interfere nos menus. A câmera de terceira pessoa atravessa `PassPlayer` e as camadas 2, 4 e 8 a 14.

## Avatares [#avatars]

O jogo determina as camadas dos avatares durante a filtragem. Todos os GameObjects são movidos para `PlayerLocal` (8) no avatar local ou para `PlayerNetwork` (10) nos avatares dos outros jogadores. A mesma regra vale para o avatar substituto exibido no lugar de avatares bloqueados. As prévias de avatar dos menus ficam em `Camera Only` (12), única camada renderizada pela câmera de prévia.

## Props [#props]

Props só podem usar as camadas 0, 1, 2, 4, 5, 6, 7, 11 e 12, correspondentes à máscara `6391` em `ABI_RC.Core.Util.ContentFiltering.ComponentHandlers`. Durante a filtragem do bundle, o jogo move para `Default` qualquer objeto em outra camada. A filtragem ocorre uma vez no prefab e abrange tudo que foi incluído no prop.

A lista da build atual inclui `MirrorReflection`, embora notas de versão antigas não a mencionem.

## Mundos [#worlds]

Mundos podem usar qualquer camada, exceto as quatro internas do jogo, 9 (`PlayerClone`), 13, 14 e 15. `CVRLayers.IsInternalLayer` retorna `true` exatamente para essas camadas. Ao carregar um mundo, o jogo move para `Default` os objetos dessas camadas, inclusive na cena, nos prefabs que o mundo instancia depois e nos protótipos de árvores do terreno. O próprio componente de espelho coloca os espelhos do mundo na camada 14. Consulte [CVR Mirror](/cck/components/cvr-mirror).

Em tempo de execução, Lua segue a mesma regra. Atribuir uma camada interna a `GameObject.layer` lança `InternalLayerUsedException`. Lua pode atribuir qualquer outra camada, inclusive em props e avatares, pois as verificações específicas desses tipos só ocorrem durante o carregamento.

## Matriz de colisão [#the-collision-matrix]

O jogo só altera colisões que envolvem pelo menos uma camada de conteúdo, de 16 a 31. As colisões entre as camadas 0 a 15 sempre seguem as configurações de física do jogo.

Sem uma matriz personalizada, todas as camadas colidem com as camadas 16 a 31, exceto `UI` (5) e `UIInternal` (15). Com **Use Advanced Settings** e **Use Custom Collision Matrix** ativadas em [CVR World](/cck/components/cvr-world), o jogo aplica a `collisionMatrix` do mundo a esses pares. Configure primeiro a matriz em Physics, nas Project Settings do Unity, e clique em Capture Collision Matrix para copiá-la para o componente antes do envio.

| Par de camadas na matriz | Efeito no jogo |
|------------|----------------|
| Qualquer camada com uma camada de 16 a 31 | O jogo configura `Physics.IgnoreLayerCollision` a partir da matriz. |
| `PlayerLocal` (8) com uma camada de 16 a 31 | Também define se o controlador do jogador local e a câmera de terceira pessoa colidem com essa camada de conteúdo. |
| Pares entre as camadas 0 a 15 | A matriz personalizada é ignorada, e as configurações do jogo permanecem em vigor. |

O jogo aplica a matriz ao carregar o mundo e restaura a matriz padrão ao carregar um mundo sem configurações avançadas.

## Câmeras e camada Camera Only [#cameras-and-the-camera-only-layer]

Quando o mundo tem uma câmera de referência, o jogo ignora a máscara de culling dela. A câmera do jogador renderiza todas as camadas, exceto 12 (`Camera Only`), 13 e 15. Sem câmera de referência, a máscara padrão também exclui essas três camadas. O pós-processamento da câmera do jogador sempre inclui o volume do jogo na camada 13 e nunca lê volumes da camada 12.

A câmera portátil parte da máscara da câmera do jogador, inclui a camada 12 e exclui a 15. Ela mantém opções próprias para `UI` (5), `PlayerLocal` (8), `PlayerClone` (9) e `PlayerNetwork` (10) e lê volumes de pós-processamento na camada 12. A câmera de trajetória também inclui a camada 12 e exclui as camadas 5 e 15.

Objetos em `Camera Only` só aparecem na câmera portátil e no modo de trajetória. A camada pode conter objetos auxiliares ocultos, fundos para fotos ou volumes de pós-processamento que só afetam as imagens capturadas. Espelhos só refletem a camada quando ela faz parte da máscara de reflexão. O CCK exibe um aviso quando um espelho a inclui.

## Tópicos relacionados [#related]

A página [Filtragem de conteúdo](/cck/content-filtering) descreve as etapas de carregamento que mudam objetos de camada. A página [CVR Mirror](/cck/components/cvr-mirror) descreve como o componente trata as camadas do espelho.

## Código-fonte [#source]

`ABI_RC.Core.CVRLayers`, `ABI_RC.Core.Util.ContentFiltering.ComponentHandlers`, `ABI.CCK.Components.CVRWorld`, `ABI_RC.Core.Player.PlayerSetup` e `ABI_RC.Systems.Camera.PortableCamera` em `Assembly-CSharp.dll`.
