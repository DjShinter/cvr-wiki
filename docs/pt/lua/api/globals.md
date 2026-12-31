---
title: "Variáveis globais"
description: "Variáveis globais disponíveis desde o início em scripts Lua do ChilloutVR: require, funções auxiliares, sinalizadores de contexto, objetos do script, Bound Objects, APIs do jogo e biblioteca padrão."
tags: [lua, api, globals]
source: "ABI.Scripting.CVRSTL.Client.LuaScriptFactory (Assembly-CSharp.dll)"
sourceHash: "abab6e93d630"
---

Todos os scripts começam com o mesmo conjunto de variáveis globais, que inclui `require`, as funções auxiliares `cast`, `typeof` e `IsValid`, os sinalizadores que indicam onde o script é executado, os objetos do próprio script `gameObject`, `transform`, `BoundObjects` e `Script`, a persistência local em `Storage` e seis objetos de API do jogo. Evite reutilizar esses nomes para outras variáveis. Os demais recursos são obtidos por meio de `require(...)`.

## Módulos [#modules]

`require(moduleName)` carrega um módulo e o retorna. Uma nova chamada retorna o mesmo módulo.

| Nome do módulo | Conteúdo | Referência |
| --- | --- | --- |
| `System` | `System.ValueType` | [Catálogo de bindings](./bindings#system) |
| `UnityEngine` | Tipos básicos do Unity, estruturas matemáticas, física, renderização, áudio e partículas | [Bindings do UnityEngine](./bindings-unityengine) |
| `UnityEngine.AI` | `NavMesh`, `NavMeshAgent` e tipos relacionados | [Bindings do UnityEngine](./bindings-unityengine#unityengineai) |
| `UnityEngine.UI` | Componentes do uGUI | [Bindings do UnityEngine](./bindings-unityengine#unityengineui) |
| `CVR` | `CVRLayers`, `CVRContentType`, `CVRHand`, `ControllerRay` | [Catálogo de bindings](./bindings#cvr) |
| `CVR.CCK` | Componentes do CCK e os respectivos enums | [Bindings do CCK e do RCC](./bindings-cck) |
| `TextMeshPro` | `TMP_Text`, `TextMeshPro`, `TextMeshProUGUI` | [Catálogo de bindings](./bindings#textmeshpro) |
| `RCC` | Realistic Car Controller | [Bindings do CCK e do RCC](./bindings-cck#rcc-realistic-car-controller) |

Qualquer outro nome retorna `nil`, inclusive `CVR.Network` e todas as bibliotecas padrão de Lua que não estejam carregadas. Quando uma entrada em `BoundObjects` depende de um módulo (por exemplo, um `AudioSource` vinculado), o jogo carrega o módulo automaticamente. Ainda é necessário usar `require` para acessar seus membros estáticos, enums e construtores.

```lua
UnityEngine = require("UnityEngine")
CCK = require("CVR.CCK")

local coolVector = UnityEngine.NewVector3(1, 2, 3)
```

## Funções auxiliares [#helper-functions]

| Função | Descrição |
| --- | --- |
| `IsValid(object) : bool` | Retorna `false` para `nil`, objetos do Unity destruídos e objetos de API que perderam a validade (por exemplo, um [jogador](./player-api#player) que saiu da instância). Use a função antes de acessar um objeto cuja referência foi guardada anteriormente. |
| `typeof(object) : string` | Nome completo do tipo do valor, por exemplo, `"UnityEngine.Transform"`. Retorna `nil` para objetos do Unity destruídos e objetos de API inválidos. |
| `cast(object, typeName) : value` | Retorna o mesmo objeto como outro tipo, por exemplo, `cast(component, "UnityEngine.Collider")`. `typeName` é o nome completo do tipo. |
| `print(...)` | Escreve `print: <text>` no log do script (veja abaixo). A função remove quebras de linha e outros caracteres de controle, de modo que cada `print` ocupa uma linha. |
| `error(message)`, `assert(value, message)` | Geram um erro de Lua. Como os scripts não podem capturar erros, uma falha dentro de um evento interrompe o script. Consulte [Eventos](./events#when-something-goes-wrong). |

A saída de `print`, os avisos do jogo e os erros do script aparecem em dois lugares. No arquivo `Player.log` do jogo, cada linha começa com `[Lua]`, o caminho do objeto que contém o script e o nome desse objeto. No console Lua do menu principal do jogo, cada script em execução aparece na lista com o nome do asset de script. A página [Logs do jogo](/logs/) explica onde encontrar `Player.log`.

## Sinalizadores de contexto [#context-flags]

| Variável global | Descrição |
| --- | --- |
| `RunningOnClient` | `true` quando o script é executado em um cliente. Atualmente, sempre vale `true`. |
| `RunningOnServer` | `true` quando o script é executado em um servidor. Atualmente, sempre vale `false`. |
| `RunningInAvatar` | O script está em um avatar. |
| `RunningInProp` | O script está em um prop. |
| `RunningInWorld` | O script está em um mundo. |
| `IsWornByMe` | Em avatares, vale `true` para quem usa o avatar e `false` para os demais jogadores. Fora de avatares, vale `nil`. |
| `IsSpawnedByMe` | Em props, vale `true` para quem colocou o prop na cena e `false` para os demais jogadores. Fora de props, vale `nil`. |

Com a opção de execução do componente ativada (valor padrão), só quem usa o avatar ou quem colocou o prop na cena executa o script correspondente. Assim, nesses casos, `IsWornByMe` e `IsSpawnedByMe` sempre valem `true`. Os sinalizadores passam a ser relevantes quando essa opção é desativada. A página [Contexto e permissões](./context-and-permissions#which-players-run-your-script) explica a opção.

## Objetos do próprio script [#the-scripts-own-objects]

| Variável global | Descrição |
| --- | --- |
| `gameObject` | GameObject que contém o `CVR Lua ClientBehaviour`. Faz parte do mesmo conteúdo que o script e, por isso, pode ser alterado. |
| `transform` | O transform desse GameObject. |
| `name` | Nome do GameObject. |
| `Hash` | Hash SHA-512 do texto do script, codificado em Base64. |
| `BoundObjects` | Tabela de somente leitura dos objetos definidos em Bound Objects no componente, com os nomes atribuídos como chaves. Veja abaixo. |
| [`Script`](./lua-behaviour) | O `CVRLuaClientBehaviour` em execução. Um exemplo de uso é `Script.Destroy("done")`. |
| [`Storage`](./storage) | Persistência local de dados desse conteúdo. |

### Bound Objects [#bound-objects]

Por meio de Bound Objects, o script acessa outros objetos do mesmo conteúdo. No componente, clique em Add Bound Object, digite um nome na coluna da esquerda e arraste o objeto para a coluna da direita. O botão C ao lado de um GameObject permite selecionar um dos componentes em vez do próprio GameObject. No script, a entrada é acessada por `BoundObjects.<name>`.

Uma entrada pode ser um GameObject, um componente ou outro objeto do Unity, como um material, uma textura ou um clipe de áudio. O script recebe um componente vinculado com o tipo do próprio componente. Assim, vincule o próprio `MeshRenderer` para acessar os membros do renderizador. Se duas entradas tiverem o mesmo nome, prevalece a última.

Algumas entradas chegam ao script como `nil`, e o log do script indica o motivo.

| Caso | Registro no log |
| --- | --- |
| O nome está vazio ou contém apenas espaços. | O jogo ignora a entrada e emite um aviso. |
| A referência está vazia. | `Found a null reference assigned to BoundObjects.<name>` |
| O GameObject ou componente está fora do avatar ou prop do script. | `You're probably trying to access something you shouldn't, like a prefab, or something outside of your avatar or prop.` |
| O objeto é um prefab e o script não está em um mundo. | Apenas scripts de mundo podem vincular prefabs. O log do jogo registra que o prefab foi ignorado. |
| Lua não oferece suporte ao tipo do objeto. | `There are currently no bindings for <type>.` |

Verifique cada entrada antes de usá-la, por exemplo, com `if not BoundObjects.Door then return end`, para evitar que a ausência de um binding interrompa o script com um erro.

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

Os scripts são executados no MoonSharp, um interpretador de Lua 5.2, com parte da biblioteca padrão.

| Recursos disponíveis | Funções |
| --- | --- |
| Funções básicas | `print`, `type`, `tostring`, `tonumber`, `select`, `assert`, `error`, `collectgarbage`, `ipairs`, `pairs`, `next`, `unpack`, `pack` |
| Metatabelas | `setmetatable`, `getmetatable`, `rawget`, `rawset`, `rawequal`, `rawlen` |
| Bibliotecas | `string`, `table`, `math`, `coroutine`, `bit32` |
| Data e hora | `os.time`, `os.clock`, `os.date`, `os.difftime` |
| Constantes | `_G`, `_VERSION` |

Não estão disponíveis `pcall` e `xpcall`, as funções de carregamento (`load`, `loadstring`, `loadfile`, `dofile`), `io`, o restante de `os`, `debug` e `json`. O carregador de módulos descrito acima substitui o `require` padrão. Sem `pcall`, o script não consegue capturar um erro. Por isso, verifique os valores com `IsValid` ou testes de `nil` antes de usá-los.
