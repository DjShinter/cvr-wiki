---
title: "Criação de scripts com auxílio de IA"
description: "Prompt de sistema, páginas de referência e lista de verificação antes da publicação para orientar Claude, Gemini, ChatGPT ou modelos locais a usar a API Lua disponível no ChilloutVR."
tags: [lua, ai, workflow]
sourceHash: "08177fa872e5"
---

Por padrão, os modelos de linguagem escrevem em Lua padrão e, quando desconhecem a API do CVR, inventam uma, recorrendo a recursos como `io.open`, `socket.http` ou `os.execute`. Três práticas ajudam a orientar o modelo. Cole o bloco de restrições abaixo no prompt de sistema, indique as páginas de referência e confira cada chamada no [Catálogo de bindings](/lua/api/bindings/) antes de publicar o script.

## Prompt de sistema [#system-prompt]

Insira o bloco abaixo no local destinado ao prompt de sistema da ferramenta em uso, seja um projeto do Claude, um Gem do Gemini, as instruções personalizadas do ChatGPT ou a linha `SYSTEM` de um Modelfile do Ollama. Esse contexto mínimo evita a maioria das sugestões de recursos inexistentes.

```text
You are helping write a Lua script for ChilloutVR (CVR). It runs in the CVR
client under a modified MoonSharp interpreter. Constraints you MUST respect:

1. The interpreter follows Lua 5.2. Only these standard libraries exist:
   basic functions (print, type, pairs, tostring, select, error, assert,
   ...), string, table, math, coroutine, bit32, metatables and os time
   functions (os.time, os.clock, os.date). There is NO io, NO os.execute,
   NO debug, NO load/loadstring/dofile and NO pcall/xpcall: errors cannot
   be caught. An error inside an event stops the script for good, and an
   error in top-level code skips the rest of the file. There are no // or
   bitwise operators; use math.floor and bit32.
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
5. Entry points are global functions defined at the top level of the
   file, with Unity names (Start, Update, FixedUpdate, LateUpdate,
   OnTriggerEnter, ...) and CVR events (OnPlayerJoined, OnPlayerLeft,
   OnLocalPlayerAvatarLoaded, OnRemotePlayerAvatarLoaded,
   OnInstanceConnected, OnSpawnableCreated, ...). Each call has a 1 second
   limit; never loop for long in one frame.
   A script that handles events with Unity arguments (collisions,
   triggers) must load UnityEngine = require("UnityEngine") first.
6. A script can read almost anything but can only change objects inside
   its own avatar, prop or world. Some calls only work for the content's
   owner (IsWornByMe / IsSpawnedByMe) or only in worlds. A denied call
   raises an error and stops the script, so check before calling.
7. Persistence is Storage.Public / Storage.Private (Get*/Set*/HasValue/Clear).
   There is no Save() call; the game saves automatically.
8. Reference documentation lives at https://cvr.wiki/lua. Read those pages
   before answering API questions.

When you are unsure whether a function exists, say so instead of inventing it.
```

## Páginas de referência para o modelo [#pages-to-give-the-model]

Peça ao modelo que consulte as páginas abaixo ou cole o conteúdo diretamente na conversa.

| Página | Informações para o modelo |
| --- | --- |
| `/lua/api/bindings/` e as páginas de módulos vinculadas ao catálogo | Todos os tipos acessíveis em Lua, organizados por módulo carregado com `require()`, com os membros mais comuns de cada tipo. |
| `/lua/api/context-and-permissions/` | O que um script pode alterar e quem o executa. Sem essas informações, o modelo escreve chamadas que falham em tempo de execução e interrompem o script. |
| `/lua/api/globals/` | Os nomes das variáveis globais disponíveis. |
| `/lua/api/events/` | Nomes e argumentos das funções de evento. |
| `/lua/api/storage/` | Recursos de persistência de dados para evitar que o modelo recorra a `io.open`. |
| `/lua/security/` | Vale a pena fornecer esta página quando o modelo tenta "criptografar" uma senha gravada diretamente no código. |
| `/lua/examples/` e `/lua/recipes/` | Soluções demonstradas em exemplos práticos. |

Se a ferramenta puder consultar a web (Claude com acesso a páginas, Gemini com fundamentação em fontes ou ChatGPT com navegação), peça que abra esses endereços em vez de depender do que aprendeu durante o treinamento.

## Orientações por ferramenta [#tool-notes]

| Ferramenta | Orientações |
| --- | --- |
| Claude | Inclua o bloco nas instruções de um projeto. Peça ao modelo que abra os endereços de referência antes de escrever o código e que só inclua comentários quando o motivo de uma decisão não for evidente. |
| Gemini | Use um Gem para armazenar o bloco. O Gemini tende a voltar mais rapidamente ao Lua padrão, então reafirme as restrições em conversas longas. |
| ChatGPT | Use instruções personalizadas ou um projeto. Os modelos de raciocínio costumam ter bons resultados quando recebem primeiro a tarefa de listar os bindings que pretendem usar. |
| Modelos locais | Mantenha o bloco breve e declarativo no Modelfile. Modelos pequenos tendem a inventar APIs, por isso ajuda dividir a solicitação em duas etapas, com o planejamento antes da escrita. |

## Modelo de solicitação [#request-template]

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

Pedir ao modelo que liste primeiro os módulos e eventos e aguarde a confirmação permite identificar a maioria das APIs inventadas antes que apareçam no código.

## Erros comuns [#common-mistakes]

| Erro | Comportamento da API |
| --- | --- |
| `require("socket")`, `require("http")`, `require("CVR.Network")` | Nenhum desses módulos carrega, pois Lua não dispõe de acesso à rede. |
| `io.open`, `os.execute` | Indisponíveis. Use `Storage` para persistir dados e `UnityEngine.Time` ou `os.time()` para consultar valores de tempo. |
| `pcall` / `xpcall` | Indisponíveis. As funções `error` e `assert` existem, mas os erros que geram não podem ser capturados e interrompem o script. Em vez disso, verifique os valores antes de fazer a chamada, por exemplo, com `IsValid`. |
| `debug.*`, `load`, `loadstring` | Indisponíveis. |
| Variáveis globais com nomes em minúsculas ou inventados (`players`, `boundObjects`, `PublicBin`) | A página [Variáveis globais](/lua/api/globals/) lista os nomes disponíveis. |
| Loops longos ou corrotinas para controlar o tempo | Cada chamada de função de evento tem limite de 1 segundo, e ultrapassá-lo interrompe o script. Em vez disso, acumule o tempo em `Update()` com `UnityEngine.Time.deltaTime`. |
| Modificação de objetos do Unity ou do jogo em tempo de execução | Esses objetos são userdata, e `setmetatable` só funciona com tabelas. |

## Lista de verificação antes da publicação [#checklist-before-you-ship]

1. Confirme que cada chamada de `require(...)` usa um dos oito módulos disponíveis.
2. Verifique se todos os tipos usados pelo script constam nas páginas de bindings e teste no jogo cada membro que não encontrar nessas páginas. Elas listam apenas os membros mais comuns. Um membro inexistente gera um erro que aparece no console de Lua.
3. Mantenha apenas declarações e funções de evento no nível superior do script e defina todas as funções de evento como globais nesse nível.
4. Verifique se não há segredos gravados diretamente no código (consulte [Segurança](/lua/security/)).
5. Proteja as chamadas reservadas ao proprietário com verificações de `IsWornByMe` ou `IsSpawnedByMe`.
6. Confirme que o script grava apenas nas chaves de armazenamento previstas, pois os dados do compartimento privado persistem entre sessões.

## Dificuldades do modelo [#when-the-model-is-stuck]

Forneça os nomes exatos dos tipos e membros que constam nas páginas de bindings, por exemplo, `UnityEngine.Camera` com `fieldOfView`, ou `Player.TeleportPlayerTo` junto da lista de argumentos. Um nome real orienta o modelo muito melhor que uma descrição.

Antes que o modelo escreva o script, peça que explique como verificar seu funcionamento no jogo. Se isso também não ajudar, tente outro modelo, pois cada um tem limitações diferentes.

## Tópicos relacionados [#see-also]

[Primeiros passos](/lua/getting-started/), [Referência da API](/lua/api/), [Contexto e permissões](/lua/api/context-and-permissions/) e [Orientações de segurança](/lua/security/).
