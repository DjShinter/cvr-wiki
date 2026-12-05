---
title: "Criação de scripts com ajuda de IA"
description: "Oriente Claude, Gemini, ChatGPT ou modelos locais a usar a API Lua do ChilloutVR com um prompt de sistema, páginas de referência e uma lista de verificação antes da publicação."
tags: [lua, ai, workflow]
sourceHash: "3f5853db64f6"
---

Modelos de linguagem costumam escrever Lua padrão. Quando desconhecem a API do CVR, inventam chamadas e recorrem a recursos como `io.open`, `socket.http` ou `os.execute`. Para manter o modelo dentro da API, cole o bloco de restrições abaixo no prompt de sistema e indique as páginas de referência. Antes de publicar o script, confira cada chamada no [Catálogo de bindings](/lua/api/bindings/).

## Prompt de sistema

Cole o bloco abaixo nas instruções de um projeto do Claude, em um Gem do Gemini, nas instruções personalizadas do ChatGPT ou na linha `SYSTEM` de um Modelfile do Ollama. Esse contexto mínimo evita que o modelo invente a maioria dos recursos.

```text
You are helping write a Lua script for ChilloutVR (CVR). It runs in the CVR
client under a modified MoonSharp interpreter. Constraints you MUST respect:

1. Only these standard libraries exist: basic functions (print, type, pairs,
   tostring, select, ...), string, table, math, coroutine, bit32, metatables
   and os time functions (os.time, os.clock, os.date). There is NO io, NO
   os.execute, NO debug, NO load/loadstring/dofile, NO pcall/xpcall/error.
2. require() only loads these modules: "System", "UnityEngine",
   "UnityEngine.AI", "UnityEngine.UI", "CVR", "CVR.CCK", "TextMeshPro", "RCC".
   Anything else returns nil.
3. Globals that exist without require: PlayerAPI, AvatarAPI, InstancesAPI,
   SpawnableAPI, WorldAPI, DebugAPI, Storage, BoundObjects, Script,
   gameObject, transform, name, Hash, IsValid, cast, typeof, RunningOnClient,
   RunningOnServer, RunningInAvatar, RunningInProp, RunningInWorld,
   IsWornByMe (avatars only), IsSpawnedByMe (props only).
4. The script is client-side. Every player runs their own copy. There is no
   Lua networking API; do not invent one.
5. Entry points are global functions with Unity names (Start, Update,
   FixedUpdate, LateUpdate, OnTriggerEnter, ...) and CVR events
   (OnPlayerJoined, OnPlayerLeft, OnLocalPlayerAvatarLoaded,
   OnRemotePlayerAvatarLoaded, OnInstanceConnected, OnSpawnableCreated, ...).
6. Every wrapped member is gated by Environment x Object x Owner x Scope.
   Writes usually require the target to be inside the script's own content.
7. Persistence is Storage.Public / Storage.Private (Get*/Set*/HasValue/Clear).
   There is no Save() call; the game saves automatically.
8. Reference documentation lives at https://cvr.wiki/lua. Read those pages
   before answering API questions.

When you are unsure whether a function exists, say so instead of inventing it.
```

## Páginas para fornecer ao modelo

Peça ao modelo que abra estas páginas ou cole o conteúdo delas na conversa.

| Página | O que o modelo encontra |
| --- | --- |
| `/lua/api/bindings/` e as páginas de módulos vinculadas | Todos os tipos que Lua pode acessar, organizados pelo módulo que você carrega com `require()`. |
| `/lua/api/context-and-permissions/` | As regras de acesso. Sem elas, o modelo escreve chamadas que lançam exceções em tempo de execução. |
| `/lua/api/globals/` | Os nomes das variáveis globais disponíveis. |
| `/lua/api/events/` | Os nomes e os argumentos das funções de evento. |
| `/lua/api/storage/` | Como usar a persistência de dados para evitar que o modelo recorra a `io.open`. |
| `/lua/security/` | Vale a pena colar esta página quando o modelo tenta criptografar uma senha escrita diretamente no código. |
| `/lua/examples/` e `/lua/recipes/` | Exemplos de como resolver tarefas comuns. |

Se a sua ferramenta tiver acesso à web, como o Claude com busca na web, o Gemini com consulta a fontes ou o ChatGPT com navegação, peça ao modelo que abra esses endereços. Assim ele pode consultar a documentação diretamente.

## Configuração por ferramenta

| Ferramenta | Como usar |
| --- | --- |
| Claude | Cole o bloco nas instruções de um projeto. Peça ao modelo que abra as páginas de referência antes de escrever e só comente o código quando o motivo de uma decisão precisar de explicação. |
| Gemini | Cole o bloco em um Gem. O Gemini tende a voltar ao Lua padrão mais rápido, então repita as restrições em conversas longas. |
| ChatGPT | Use as instruções personalizadas ou um projeto. Com modelos de raciocínio, peça primeiro a lista de bindings que pretendem usar. |
| Modelos locais | Escreva instruções curtas e diretas no Modelfile. Modelos pequenos tendem a inventar APIs. Divida o pedido em duas etapas, uma para planejar e outra para escrever o script. |

## Modelo de solicitação

```text
Goal: <one sentence, for example "a button that teleports the local player to a spot when clicked">

Required behaviour:
- <bullet 1>
- <bullet 2>

Constraints:
- Runs as a CVRLuaClientBehaviour on a <world | avatar | prop>.
- Uses only the bindings listed on /lua/api/bindings/.

Output:
- One Lua file.

Before writing, list the modules you will require() and the events you will
define, and wait for me to confirm.
```

Peça ao modelo que liste os módulos e eventos e espere sua confirmação. Assim você consegue identificar a maioria das APIs inventadas antes que apareçam no código.

## Erros comuns

| Erro | Comportamento |
| --- | --- |
| `require("socket")`, `require("http")`, `require("CVR.Network")` | Nenhum desses módulos carrega, pois o Lua do ChilloutVR não oferece acesso à rede. |
| `io.open`, `os.execute` | Esses recursos estão indisponíveis. Use `Storage` para persistir dados e `UnityEngine.Time` ou `os.time()` para consultar o tempo. |
| `pcall` / `error` | A biblioteca de tratamento de erros fica desativada. Confira os valores antes de fazer a chamada, por exemplo com `IsValid`. |
| `debug.*`, `load`, `loadstring` | Esses recursos estão indisponíveis. |
| Variáveis globais com nomes só em minúsculas ou inventados (`players`, `boundObjects`, `PublicBin`) | Confira os nomes disponíveis em [Variáveis globais](/lua/api/globals/). |
| Corrotinas longas para controlar o tempo | Como o script reage a eventos, prefira temporizadores em `Update()`. |
| Alterar tipos expostos pelos bindings em tempo de execução (monkey patching) | Os wrappers de objetos do Unity e do CVR são userdata. Uma chamada a `setmetatable` nesses objetos falha. |

## Lista de verificação antes de publicar

1. Confira se cada `require(...)` usa um dos oito módulos disponíveis.
2. Confira se todas as chamadas de método aparecem na referência de bindings. Cole o script de volta na conversa junto com a página de bindings e peça ao modelo que indique as chamadas que não encontrar.
3. No nível superior do script, deixe apenas declarações e funções de evento.
4. Mantenha senhas e outros segredos fora do código (veja [Segurança](/lua/security/)).
5. Proteja com `IsWornByMe` ou `IsSpawnedByMe` as chamadas que só o proprietário pode fazer.
6. Confira se o script grava apenas nas chaves de armazenamento previstas, pois os dados do compartimento privado persistem entre sessões.

## Quando o modelo não consegue avançar

Informe o nome da classe do wrapper. As páginas de bindings listam classes como `_LUAINSTANCE_ScriptedCamera`. Com o nome exato, o modelo encontra a classe com mais facilidade.

Antes de o modelo escrever o script, pergunte como você pode testar o comportamento no jogo. Se isso ainda não ajudar, experimente outro modelo, pois cada um costuma ter dificuldades diferentes.

## Veja também

[Primeiros passos](/lua/getting-started/), [Referência da API](/lua/api/), [Contexto e permissões](/lua/api/context-and-permissions/) e [Orientações de segurança](/lua/security/).
