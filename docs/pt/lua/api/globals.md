---
title: "Variáveis globais"
description: "Referência das variáveis globais que o ChilloutVR registra para scripts Lua, incluindo require, funções auxiliares, sinalizadores de contexto, objetos do script e APIs do jogo."
tags: [lua, api, globals]
source: "ABI.Scripting.CVRSTL.Client.LuaScriptFactory (Assembly-CSharp.dll)"
sourceHash: "58d2b02271f1"
---

Ao inicializar cada script, `LuaScriptFactory.ForLuaBehaviour` configura o mesmo conjunto de variáveis globais de somente leitura. Fazem parte desse conjunto as funções `require`, `cast`, `typeof` e `IsValid`, os sinalizadores de contexto `Running*`, `IsWornByMe` e `IsSpawnedByMe`, os objetos do próprio script (`gameObject`, `transform`, `BoundObjects` e `Script`), `Storage` e seis objetos de API. Para obter os demais recursos, use `require(...)`.

## Módulos [#modules]

`require(moduleName)` registra no interpretador os tipos expostos pelo módulo e retorna o objeto correspondente. Se a função for chamada novamente para o mesmo módulo, retorna o mesmo objeto.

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

O retorno é `nil` para qualquer outro nome de módulo, inclusive `CVR.Network`. O jogo carrega automaticamente o módulo de que uma entrada em `BoundObjects` depende, como no caso de um `AudioSource` vinculado. Para acessar os membros estáticos e os construtores do módulo, ainda é preciso chamar `require`.

```lua
UnityEngine = require("UnityEngine")
CCK = require("CVR.CCK")

local coolVector = UnityEngine.NewVector3(1, 2, 3)
```

## Funções auxiliares [#helper-functions]

| Função | Descrição |
| --- | --- |
| `IsValid(object) : bool` | Retorna `false` para `nil`, objetos do Unity destruídos e objetos de API que perderam a validade, como um [jogador](./player-api#player) que saiu. Para objetos do Unity, usa a verificação de valor nulo do próprio Unity. |
| `typeof(object) : string` | Nome completo do tipo .NET do valor exposto pelo wrapper, como `"UnityEngine.Transform"`. Retorna `nil` para objetos do Unity destruídos e objetos de API inválidos. |
| `cast(wrapper, typeName) : value` | Expõe um valor em um novo wrapper com outro tipo, como em `cast(component, "UnityEngine.Collider")`. `typeName` é o nome completo do tipo. |
| `print(...)` | Escreve `print: <text>` no log do jogo e no console do script. |

## Sinalizadores de contexto [#context-flags]

| Variável global | Descrição |
| --- | --- |
| `RunningOnClient` | `true` quando o script roda em um cliente. Na build atual, sempre vale `true`. |
| `RunningOnServer` | `true` quando o script roda em um servidor. Na build atual, sempre vale `false`. |
| `RunningInAvatar` | Indica que o script está em um avatar. |
| `RunningInProp` | Indica que o script está em um prop. |
| `RunningInWorld` | Indica que o script está em um mundo. |
| `IsWornByMe` | Em avatares, vale `true` para quem usa o avatar e `false` para os demais jogadores. Fora de avatares, vale `nil`. |
| `IsSpawnedByMe` | Em props, vale `true` para quem colocou o prop na cena e `false` para os demais jogadores. Fora de props, vale `nil`. |

## Objetos do próprio script [#the-scripts-own-objects]

| Variável global | Descrição |
| --- | --- |
| `gameObject` | GameObject que contém o `CVRLuaClientBehaviour` (escopo `SELF`). |
| `transform` | Transform desse GameObject. |
| `name` | Nome do componente. |
| `Hash` | Hash SHA-512 do texto do script, codificado em Base64. |
| `BoundObjects` | Tabela de somente leitura com os objetos que você definiu em Bound Objects no componente, no editor. As chaves são os nomes que você atribuiu aos objetos. Veja a seção abaixo. |
| [`Script`](./lua-behaviour) | O `CVRLuaClientBehaviour` em execução. Um exemplo de uso é `Script.Destroy("done")`. |
| [`Storage`](./storage) | Persistência local de dados do conteúdo. |

### Bound Objects [#bound-objects]

Cada entrada pode apontar para um GameObject, um componente ou outro objeto do Unity, como um material ou uma textura. O jogo ignora as entradas sem nome e emite um aviso. O valor da entrada é `nil` quando a referência está vazia ou aponta para fora do conteúdo do próprio script (por exemplo, para um objeto fora do avatar ou do prop em que o script está). O mesmo vale quando o objeto é um prefab e o script está fora de um mundo, pois só scripts de mundo podem vincular prefabs, ou quando o tipo de objeto não tem bindings para Lua. Nos quatro casos, o log do script indica a causa.

## APIs do jogo [#game-apis]

| Variável global | Descrição | Exemplo |
| --- | --- | --- |
| [`PlayerAPI`](./player-api) | Jogadores na instância. | `PlayerAPI.LocalPlayer.Respawn()` |
| [`AvatarAPI`](./avatar-api) | O avatar local e o avatar do próprio script. | `print(AvatarAPI.LocalAvatar.AvatarID)` |
| [`InstancesAPI`](./instances-api) | A instância atual. | `print(InstancesAPI.Ping)` |
| [`SpawnableAPI`](./spawnable-api) | Props na instância. | `print(#SpawnableAPI.AllSpawnables)` |
| [`WorldAPI`](./world-api) | O mundo atual. | `print(WorldAPI.CurrentWorld.WorldID)` |
| [`DebugAPI`](./debug-api) | Gizmos em tempo de execução. | `DebugAPI.RuntimeGizmos.DrawSphere(pos, 0.1)` |

## Biblioteca padrão [#standard-library]

Dos módulos básicos do MoonSharp, o jogo disponibiliza aos scripts as funções básicas, as constantes globais, os iteradores de tabela, as metatabelas, `string`, `table`, `math`, `coroutine`, `bit32` e as funções de `os` para operações com data e hora. O jogo não carrega as funções de carregamento (`load`, `loadstring`, `dofile`), as funções de tratamento de erros (`pcall`, `xpcall`, `error`), `io`, o restante de `os`, `debug` nem `json`. O carregador de módulos do CVR, descrito acima, substitui o `require` padrão.
