---
title: "Variáveis globais"
description: "Tudo que o ChilloutVR registra para um script Lua no escopo global, incluindo require, funções auxiliares, sinalizadores de contexto, objetos do script e APIs do jogo."
tags: [lua, api, globals]
source: "ABI.Scripting.CVRSTL.Client.LuaScriptFactory (Assembly-CSharp.dll)"
sourceHash: "58d2b02271f1"
---

Todo script começa com o mesmo conjunto de variáveis globais de somente leitura, configurado por `LuaScriptFactory.ForLuaBehaviour`. Você tem acesso a `require`, `cast`, `typeof` e `IsValid`, aos sinalizadores de contexto `Running*`, a `IsWornByMe` e `IsSpawnedByMe`, aos objetos do próprio script (`gameObject`, `transform`, `BoundObjects` e `Script`), a `Storage` e a seis objetos de API. Para acessar os demais recursos, use `require(...)`.

## Módulos

`require(moduleName)` retorna o objeto do módulo e registra no interpretador os tipos que ele expõe. Se você chamar a função de novo para o mesmo módulo, ela retorna o mesmo objeto.

| Nome do módulo | Conteúdo | Referência |
| --- | --- | --- |
| `System` | `System.ValueType` | [Catálogo de bindings](./bindings#system) |
| `UnityEngine` | Tipos básicos do Unity, estruturas matemáticas, física, renderização, áudio e partículas | [Bindings do UnityEngine](./bindings-unityengine) |
| `UnityEngine.AI` | `NavMesh`, `NavMeshAgent` e tipos relacionados | [Bindings do UnityEngine](./bindings-unityengine#unityengineai) |
| `UnityEngine.UI` | Componentes do uGUI | [Bindings do UnityEngine](./bindings-unityengine#unityengineui) |
| `CVR` | `ControllerRay`, `CVRLayers`, `CVRContentType`, `CVRHand` | [Catálogo de bindings](./bindings#cvr) |
| `CVR.CCK` | Componentes do CCK e seus enums | [Bindings do CCK e do RCC](./bindings-cck) |
| `TextMeshPro` | `TMP_Text`, `TextMeshPro`, `TextMeshProUGUI` | [Catálogo de bindings](./bindings#textmeshpro) |
| `RCC` | Realistic Car Controller | [Bindings do CCK e do RCC](./bindings-cck#rcc-realistic-car-controller) |

Qualquer outro nome retorna `nil`, inclusive `CVR.Network`. Quando uma entrada em `BoundObjects` precisa de um módulo, como no caso de um `AudioSource` vinculado, o jogo carrega esse módulo para você. Para acessar os membros estáticos e os construtores do módulo, ainda é preciso usar `require`.

```lua
UnityEngine = require("UnityEngine")
CCK = require("CVR.CCK")

local coolVector = UnityEngine.NewVector3(1, 2, 3)
```

## Funções auxiliares

| Função | Descrição |
| --- | --- |
| `IsValid(object) : bool` | Retorna `false` para `nil`, objetos do Unity destruídos e objetos de API que perderam a validade, como um [jogador](./player-api#player) que saiu. Para objetos do Unity, usa a verificação de valor nulo do próprio Unity. |
| `typeof(object) : string` | Nome completo do tipo .NET do valor exposto pelo wrapper, como `"UnityEngine.Transform"`. Retorna `nil` para objetos do Unity destruídos e objetos de API inválidos. |
| `cast(wrapper, typeName) : value` | Expõe um valor em um novo wrapper com outro tipo, como em `cast(component, "UnityEngine.Collider")`. `typeName` é o nome completo do tipo. |
| `print(...)` | Escreve `print: <text>` no log do jogo e no console do script. |

## Sinalizadores de contexto

| Variável global | Descrição |
| --- | --- |
| `RunningOnClient` | `true` quando o script roda em um cliente. Na build atual, sempre vale `true`. |
| `RunningOnServer` | `true` quando o script roda em um servidor. Na build atual, sempre vale `false`. |
| `RunningInAvatar` | Indica que o script está em um avatar. |
| `RunningInProp` | Indica que o script está em um prop. |
| `RunningInWorld` | Indica que o script está em um mundo. |
| `IsWornByMe` | Em avatares, vale `true` para quem usa o avatar e `false` para os demais jogadores. Fora de avatares, vale `nil`. |
| `IsSpawnedByMe` | Em props, vale `true` para quem colocou o prop na cena e `false` para os demais jogadores. Fora de props, vale `nil`. |

## Objetos do próprio script

| Variável global | Descrição |
| --- | --- |
| `gameObject` | GameObject que contém o `CVRLuaClientBehaviour` (escopo `SELF`). |
| `transform` | Transform desse GameObject. |
| `name` | Nome do componente. |
| `Hash` | Hash SHA-512 do texto do script, codificado em Base64. |
| `BoundObjects` | Tabela de somente leitura com os objetos que você definiu em Bound Objects no componente, no editor. As chaves são os nomes que você atribuiu aos objetos. Veja a seção abaixo. |
| [`Script`](./lua-behaviour) | O `CVRLuaClientBehaviour` em execução. Um exemplo de uso é `Script.Destroy("done")`. |
| [`Storage`](./storage) | Persistência local de dados do conteúdo. |

### Bound Objects

Uma entrada pode ser um GameObject, um componente ou outro objeto do Unity, como um material ou uma textura. O jogo ignora entradas sem nome e registra um aviso. Uma entrada fica como `nil` em quatro casos. A referência está vazia, aponta para fora do conteúdo do script (por exemplo, para algo fora do seu avatar ou prop), aponta para um prefab e o script está fora de um mundo (só scripts de mundo podem vincular prefabs), ou o tipo da referência não tem bindings para Lua. Se isso acontecer, o log do script informa o motivo.

## APIs do jogo

| Variável global | Descrição | Exemplo |
| --- | --- | --- |
| [`PlayerAPI`](./player-api) | Jogadores na instância. | `PlayerAPI.LocalPlayer.Respawn()` |
| [`AvatarAPI`](./avatar-api) | O avatar local e o avatar do próprio script. | `print(AvatarAPI.LocalAvatar.AvatarID)` |
| [`InstancesAPI`](./instances-api) | A instância atual. | `print(InstancesAPI.Ping)` |
| [`SpawnableAPI`](./spawnable-api) | Props na instância. | `print(#SpawnableAPI.AllSpawnables)` |
| [`WorldAPI`](./world-api) | O mundo atual. | `print(WorldAPI.CurrentWorld.WorldID)` |
| [`DebugAPI`](./debug-api) | Gizmos em tempo de execução. | `DebugAPI.RuntimeGizmos.DrawSphere(pos, 0.1)` |

## Biblioteca padrão

Entre os módulos básicos do MoonSharp, os scripts recebem funções básicas, constantes globais, iteradores de tabela, metatabelas, `string`, `table`, `math`, `coroutine`, `bit32` e as funções de tempo de `os`. O jogo deixa de fora as funções de carregamento (`load`, `loadstring`, `dofile`), as funções de tratamento de erros (`pcall`, `xpcall`, `error`), `io`, o restante de `os`, `debug` e `json`. O `require` do CVR carrega os módulos conforme descrito acima.
