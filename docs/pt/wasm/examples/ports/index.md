---
title: Adaptações de UdonSharp
description: Adaptações para CVR WASM de cinco pacotes de UdonSharp da comunidade do VRChat, com detalhes sobre os recursos preservados e as mudanças necessárias em cada pacote.
tags: [wasm, ports, udonsharp, examples]
sourceHash: "5292c6fe3e4b"
---

Esta seção reúne cinco pacotes de UdonSharp da comunidade do VRChat adaptados para CVR WASM. Cada página traz o código-fonte da adaptação e explica quais recursos foram aproveitados e quais exigiram mudanças. Para quem já trabalha com UdonSharp, a referência de [correspondências entre UdonSharp e CVR WASM](/wasm/udonsharp-mapping/) é o ponto de partida para consultar as APIs. Em seguida, use os exemplos desta seção para ver como aplicar essas correspondências na prática.

## Trechos de código [#snippets]

Para adaptar um trecho específico sem precisar migrar um pacote inteiro, consulte os [trechos adaptados de UdonSharp](/wasm/examples/ports/snippets/). A página apresenta seis exemplos curtos da documentação do VRChat ao lado das versões para CVR WASM, entre eles um cubo giratório, teletransporte, consulta à lista de jogadores e comunicação entre comportamentos.

## Pacotes [#the-packages]

| Pacote | Mecânica principal | Como ficou a adaptação |
| --- | --- | --- |
| [AAChair](/wasm/examples/ports/aachair/) | Cadeira que se ajusta automaticamente ao avatar | Parcial. A estação ficou de fora e o ajuste usa a altura do avatar em vez da posição dos ossos. |
| [OpenFlight](/wasm/examples/ports/openflight/) | Voo com detecção do bater de asas | Só a lógica básica. O voo com bater de asas depende do rastreamento das mãos. |
| [HnFClimbing](/wasm/examples/ports/hnfclimbing/) | Escalada de paredes com a empunhadura do controle | Parcial. O ponto de vista serve de aproximação para o transform da mão. |
| [PlayerPicker](/wasm/examples/ports/playerpicker/) | Pegar e mover outros jogadores | Adaptado para usar mensagens explícitas no CVR. |
| [UdonChat](/wasm/examples/ports/udonchat/) | Chat no mundo com teclado | Só o controlador. A interface do teclado fica como exercício. |

## Conceitos de Udon sem equivalente direto [#what-doesnt-translate-regardless-of-package]

Alguns conceitos de Udon não têm equivalente direto em CVR WASM. Quando um pacote depende deles, é preciso adaptar a lógica, pois trocar os nomes das chamadas não é suficiente.

| Conceito de Udon | O que fazer em CVR WASM |
| --- | --- |
| Estações do VRChat | O WASM não tem API para estações. Use o componente `CVRSeat` do CCK e seus UnityEvents `onEnterSeat` / `onExitSeat`. |
| Transforms das mãos e dados de rastreamento | Não há equivalente a `VRCPlayerApi.GetTrackingData(LeftHand\|RightHand)`. Use o ponto de vista da cabeça obtido com `Player.GetViewPoint()` ou controle o movimento pelos eixos de `CVRInput`. |
| Posições dos ossos | Não há equivalente a `VRCPlayerApi.GetBonePosition(HumanBodyBones.X)`. Use a altura retornada por `Player.GetCurrentHeight()` ou dispense o recurso. |
| Campos `UdonSynced` | No WASM, toda sincronização é explícita. Use `Networking.SendMessage` e `Networking.OnReceiveMessage` e grave e leia os dados com `BufferWriter` / `BufferReader`. |
| `OnDeserialization` / `RequestSerialization` | Não há equivalente. Reenvie o estado a todos quando ele mudar. |
| Funções auxiliares de download do VRChat | As permissões de mundo do CVR incluem um sinalizador de HTTP (`HttpApiAllowed` com `HttpAllowedDomains`) que o usuário precisa aprovar. Não há um componente para baixar strings ou imagens. |

A página de correspondências reúne a tabela completa.

## Configuração das adaptações [#running-the-ports]

O código-fonte de todas as adaptações está disponível em `/assets/examples/ports/<package>/`. Copie os arquivos `.cs` da adaptação para a pasta `Assets/` do projeto do Unity com CVR WASM e atribua as referências aos GameObjects nos campos indicados na página do pacote.
