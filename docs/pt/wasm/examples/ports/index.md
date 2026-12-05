---
title: Adaptações de UdonSharp
description: Cinco pacotes de UdonSharp da comunidade do VRChat adaptados para CVR WASM, com notas sobre o que foi mantido e o que precisou mudar em cada um.
tags: [wasm, ports, udonsharp, examples]
sourceHash: "5292c6fe3e4b"
---

Estes cinco pacotes de UdonSharp da comunidade do VRChat foram adaptados para CVR WASM. Cada adaptação inclui o código-fonte e explica o que foi mantido e o que precisou mudar. Se você vem do UdonSharp, comece pelas [Correspondências entre UdonSharp e CVR WASM](/wasm/udonsharp-mapping/) para consultar as APIs. Depois, use estas páginas para ver como aplicar as correspondências na prática.

## Trechos de código

Se você quer adaptar um padrão específico, consulte os [trechos adaptados de UdonSharp](/wasm/examples/ports/snippets/). A página compara seis trechos curtos da documentação do VRChat com suas versões para CVR WASM, incluindo um cubo giratório, teletransporte, consulta de jogadores e comunicação entre comportamentos.

## Pacotes

| Pacote | Mecânica principal | Como ficou a adaptação |
| --- | --- | --- |
| [AAChair](/wasm/examples/ports/aachair/) | Cadeira que se ajusta automaticamente ao avatar | Parcial. A estação ficou de fora e o ajuste usa a altura do avatar em vez da posição dos ossos. |
| [OpenFlight](/wasm/examples/ports/openflight/) | Voo com detecção do bater de asas | Só a lógica básica. O voo com bater de asas depende do rastreamento das mãos. |
| [HnFClimbing](/wasm/examples/ports/hnfclimbing/) | Escalada de paredes com a empunhadura do controle | Parcial. O ponto de vista serve de aproximação para o transform da mão. |
| [PlayerPicker](/wasm/examples/ports/playerpicker/) | Pegar e mover outros jogadores | Adaptado para usar mensagens explícitas no CVR. |
| [UdonChat](/wasm/examples/ports/udonchat/) | Chat no mundo com teclado | Só o controlador. A interface do teclado fica como exercício. |

## O que exige mudanças em qualquer pacote

Alguns conceitos de Udon não têm equivalente direto em CVR WASM. Se um pacote depende deles, você vai precisar adaptar seu funcionamento.

| Conceito de Udon | O que fazer em CVR WASM |
| --- | --- |
| Estações do VRChat | O WASM não tem API para estações. Use o componente `CVRSeat` do CCK e seus UnityEvents `onEnterSeat` / `onExitSeat`. |
| Transforms das mãos e dados de rastreamento | Não há equivalente a `VRCPlayerApi.GetTrackingData(LeftHand\|RightHand)`. Use o ponto de vista da cabeça obtido com `Player.GetViewPoint()` ou controle o movimento pelos eixos de `CVRInput`. |
| Posições dos ossos | Não há equivalente a `VRCPlayerApi.GetBonePosition(HumanBodyBones.X)`. Use a altura retornada por `Player.GetCurrentHeight()` ou dispense o recurso. |
| Campos `UdonSynced` | No WASM, toda sincronização é explícita. Use `Networking.SendMessage` e `Networking.OnReceiveMessage` e grave e leia os dados com `BufferWriter` / `BufferReader`. |
| `OnDeserialization` / `RequestSerialization` | Não há equivalente. Reenvie o estado a todos quando ele mudar. |
| Funções auxiliares de download do VRChat | As permissões de mundo do CVR incluem um sinalizador de HTTP (`HttpApiAllowed` com `HttpAllowedDomains`) que o usuário precisa aprovar. Não há um componente para baixar strings ou imagens. |

Consulte a tabela completa na página de correspondências.

## Como usar as adaptações

O código-fonte das adaptações fica em `/assets/examples/ports/<package>/`. Copie os arquivos `.cs` que você precisa para a pasta `Assets/` do seu projeto CVR WASM no Unity e atribua os GameObjects aos campos descritos na página do pacote.
