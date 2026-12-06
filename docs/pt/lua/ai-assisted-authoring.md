---
title: "Criação de scripts com auxílio de IA"
description: "Prompt de sistema, documentação de referência e verificações antes da publicação para que Claude, Gemini, ChatGPT ou modelos locais usem apenas a API Lua disponível no ChilloutVR."
tags: [lua, ai, workflow]
sourceHash: "3f5853db64f6"
---

Sem orientação, modelos de linguagem escrevem código em Lua padrão. Quando desconhecem a API do CVR, inventam chamadas e recorrem a recursos como `io.open`, `socket.http` ou `os.execute`. Para orientar o modelo, cole o bloco de restrições abaixo no prompt de sistema, indique as páginas de referência e, antes de publicar o script, confira cada chamada no [Catálogo de bindings](/lua/api/bindings/).

## Prompt de sistema [#system-prompt]

Inclua o bloco abaixo no espaço que a ferramenta usa para o prompt de sistema. Pode ser nas instruções de um projeto do Claude, em um Gem do Gemini, nas instruções personalizadas do ChatGPT ou na linha `SYSTEM` de um Modelfile do Ollama. Esse contexto mínimo basta para evitar a maioria das sugestões de recursos inexistentes.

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

## Páginas de referência para o modelo [#pages-to-give-the-model]

Solicite ao modelo que consulte as páginas abaixo ou cole o conteúdo na conversa.

| Página | Conteúdo de referência |
| --- | --- |
| `/lua/api/bindings/` e as páginas dos módulos indicadas no catálogo | Todos os tipos acessíveis em Lua, agrupados pelo módulo que os disponibiliza via `require()`. |
| `/lua/api/context-and-permissions/` | Regras de acesso que o modelo precisa conhecer para evitar chamadas que lançam exceções em tempo de execução. |
| `/lua/api/globals/` | Nomes das variáveis globais que a API disponibiliza. |
| `/lua/api/events/` | Funções de evento, com os respectivos nomes e argumentos. |
| `/lua/api/storage/` | Recursos de persistência de dados para que o modelo dispense `io.open`. |
| `/lua/security/` | Cole o conteúdo desta página na conversa se o modelo tentar «criptografar» uma senha gravada no código. |
| `/lua/examples/` e `/lua/recipes/` | Soluções demonstradas em exemplos práticos. |

Se a ferramenta permitir consultar a web, como no Claude com acesso a páginas, no Gemini com consulta a fontes ou no ChatGPT com navegação, peça ao modelo que abra esses endereços para embasar a resposta na documentação, sem depender do que aprendeu durante o treinamento.

## Configuração por ferramenta [#tool-notes]

| Ferramenta | Orientações |
| --- | --- |
| Claude | Insira o bloco nas instruções de um projeto e peça ao modelo que consulte as páginas de referência antes de escrever o script. Oriente o modelo a comentar o código apenas quando o motivo de uma decisão não for evidente. |
| Gemini | Use um Gem para guardar o bloco e reafirme as restrições em conversas longas, pois o Gemini tende a voltar mais depressa ao Lua padrão. |
| ChatGPT | Coloque o bloco nas instruções personalizadas ou em um projeto. Os modelos de raciocínio costumam responder bem a um pedido inicial para listar os bindings que pretendem usar. |
| Modelos locais | Mantenha o bloco no Modelfile breve e declarativo. Como modelos pequenos tendem a inventar APIs, ajuda dividir o pedido em duas etapas, com o planejamento antes da escrita do script. |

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

Peça ao modelo que primeiro liste os módulos e eventos e aguarde a confirmação. A lista ajuda a identificar a maioria das APIs inventadas antes que apareçam no código.

## Erros comuns [#common-mistakes]

| Erro | Comportamento da API |
| --- | --- |
| `require("socket")`, `require("http")`, `require("CVR.Network")` | Nenhum desses módulos pode ser carregado, pois Lua não tem acesso à rede no ChilloutVR. |
| `io.open`, `os.execute` | Nenhum dos dois está disponível. Para persistir dados, use `Storage`. Para consultar valores de tempo, use `UnityEngine.Time` ou `os.time()`. |
| `pcall` / `error` | Como a biblioteca de tratamento de erros não é carregada, verifique os valores antes de fazer a chamada, por exemplo com `IsValid`, em vez de tentar capturar a falha. |
| `debug.*`, `load`, `loadstring` | Recursos indisponíveis. |
| Nomes de variáveis globais em minúsculas ou inventados (`players`, `boundObjects`, `PublicBin`) | A página [Variáveis globais](/lua/api/globals/) reúne os nomes disponíveis. |
| Corrotinas longas para controlar o tempo | Prefira temporizadores em `Update()`, pois a execução do script é orientada a eventos. |
| Alteração de tipos expostos em tempo de execução | Os objetos expostos pelos wrappers do Unity e do CVR são userdata, por isso a chamada a `setmetatable` falha para esses objetos. |

## Lista de verificação antes da publicação [#checklist-before-you-ship]

1. Verifique se cada chamada a `require(...)` carrega um dos oito módulos disponíveis.
2. Verifique se cada chamada de método consta na referência de bindings. Para isso, cole o script novamente na conversa, junto com a página de bindings, e peça ao modelo que aponte as chamadas que não conseguir localizar.
3. Mantenha no nível superior do script apenas as declarações e as funções de evento.
4. Verifique se o código não traz segredos gravados diretamente nele (consulte as [orientações de segurança](/lua/security/)).
5. Use `IsWornByMe` ou `IsSpawnedByMe` para verificar a permissão antes de fazer chamadas reservadas ao proprietário.
6. Confirme que o script só grava nas chaves de armazenamento previstas, pois os dados do compartimento privado são mantidos entre sessões.

## Como proceder quando o modelo não consegue avançar? [#when-the-model-is-stuck]

Informe o nome da classe do wrapper. As páginas de bindings listam classes como `_LUAINSTANCE_ScriptedCamera`, e o nome exato ajuda mais o modelo a identificar a classe do que uma descrição.

Antes de o modelo escrever o script, peça que explique como verificar o funcionamento no jogo. Se a dificuldade persistir, tente outro modelo, pois cada um tem limitações diferentes.

## Tópicos relacionados [#see-also]

[Primeiros passos](/lua/getting-started/), [Referência da API](/lua/api/), [Contexto e permissões](/lua/api/context-and-permissions/) e [Orientações de segurança](/lua/security/).
