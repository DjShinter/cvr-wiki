---
title: Adaptações de UdonSharp
description: Cinco pacotes UdonSharp da comunidade do VRChat adaptados para scripts CVR WASM, com observações sobre os recursos aproveitados e as mudanças necessárias em cada um.
tags: [wasm, ports, udonsharp, examples]
sourceHash: "bc40654b6ced"
---

Esta seção reúne cinco pacotes de UdonSharp da comunidade do VRChat adaptados para CVR WASM, com o código-fonte de cada adaptação e observações sobre os recursos preservados e os que precisaram mudar. Para quem vem de UdonSharp, consulte primeiro a referência das [correspondências entre UdonSharp e CVR WASM](/wasm/udonsharp-mapping/) para conhecer as APIs e depois use estas páginas para ver como aplicar os conceitos na prática.

## Trechos de código [#snippets]

Para adaptações rápidas de trechos específicos de código, sem migrar pacotes inteiros, a página de [trechos adaptados de UdonSharp](/wasm/examples/ports/snippets/) apresenta seis exemplos curtos da documentação do VRChat ao lado das versões para CVR WASM (cubo giratório, teletransporte, consulta à lista de jogadores, comunicação entre comportamentos, entre outros).

## Pacotes [#the-packages]

| Pacote | Mecânica principal | Compatibilidade |
| --- | --- | --- |
| [AAChair](/wasm/examples/ports/aachair/) | Cadeira que se ajusta automaticamente ao avatar | Parcial. A estação foi removida e o ajuste pela posição dos ossos foi substituído pelo ajuste por altura. |
| [OpenFlight](/wasm/examples/ports/openflight/) | Voo com detecção do bater de asas | Só a lógica básica. O voo com bater de asas depende do rastreamento das mãos. |
| [HnFClimbing](/wasm/examples/ports/hnfclimbing/) | Escalada de paredes com a empunhadura do controle | Parcial. O ponto de vista serve de aproximação para o transform da mão. |
| [PlayerPicker](/wasm/examples/ports/playerpicker/) | Pegar e mover outros jogadores | Adaptado para comunicação explícita por mensagens no CVR. |
| [UdonChat](/wasm/examples/ports/udonchat/) | Chat no mundo com teclado | Apenas o controlador. A implementação da interface do teclado fica como exercício. |

## Conceitos de Udon sem equivalente direto [#what-doesnt-translate-regardless-of-package]

Alguns conceitos de Udon não têm equivalente direto em CVR WASM. Os pacotes que dependem deles exigem mudanças na lógica, além da substituição dos nomes das chamadas.

| Conceito de Udon | Alternativa em CVR WASM |
| --- | --- |
| Estações do VRChat | Não há API de estações em WASM. Adicione um CVR Interactable com uma ação Sit At Position e vincule os eventos On Enter Seat e On Exit Seat a métodos do script com `[ExternallyVisible]`. |
| Transforms das mãos e dados de rastreamento | Não há equivalente a `VRCPlayerApi.GetTrackingData(LeftHand\|RightHand)`. Use o ponto de vista da cabeça obtido por `Player.GetViewPoint()` ou controle o movimento pelos eixos de `CVRInput`. |
| Posições dos ossos | Não há equivalente a `VRCPlayerApi.GetBonePosition(HumanBodyBones.X)`. Use o valor escalar de `Player.GetCurrentHeight()` ou dispense o recurso. |
| Campos `UdonSynced` | Toda sincronização em WASM é explícita. Substitua os campos por `Networking.SendMessage` e `Networking.OnReceiveMessage`, com os dados gravados e lidos por `BufferWriter` / `BufferReader`. |
| `OnDeserialization` / `RequestSerialization` | Não há equivalente. Reenvie o estado a todos quando ele mudar. |
| Funções auxiliares de download do VRChat | Não há funções para baixar strings ou imagens. As permissões de mundo incluem a opção HTTPS Requests (`HttpApiAllowed` com `HttpAllowedDomains`), mas o módulo atual do CCK não oferece uma API para os scripts fazerem as solicitações. |

A página de correspondências reúne a tabela completa.

## Configuração das adaptações [#running-the-ports]

O código-fonte de todas as adaptações está disponível em `/assets/examples/ports/<package>/`. Coloque os scripts do pacote na pasta `Assets/` do projeto do Unity e atribua as referências aos campos descritos na página de cada pacote. Os cinco foram escritos para mundos.

Build & Test no builder do CCK carrega o mundo no cliente local, o que basta para OpenFlight e HnFClimbing. AAChair, PlayerPicker e UdonChat enviam mensagens entre jogadores. Para testá-los, envie o mundo e use um segundo cliente na mesma instância (outro jogador ou uma segunda conta). Cada página indica o que verificar.
