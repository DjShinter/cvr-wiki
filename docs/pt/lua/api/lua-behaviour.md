---
title: "Componente Lua"
description: "Membros da variável global Script (CVRLuaClientBehaviour) para identificar o script, interromper a execução ou destruir o componente, além de ler variáveis ou chamar funções globais de outro script."
tags: [lua, api]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "a2888ed76398"
---

A variável global `Script` representa o próprio `CVRLuaClientBehaviour` em execução. Ela permite interromper a execução com `Crash` ou `Destroy`, identificar o contexto do script com `GetPath`, `GetOwnerID` e `GetObjectID` e usar uma referência a outro script para ler as variáveis globais ou chamar as funções globais desse script.

## Acesso ao componente Lua [#getting-a-behaviour]

`Script` dá acesso ao componente do próprio script. Para obter o componente de outro script, vincule o `CVRLuaClientBehaviour` correspondente em `BoundObjects` ou localize-o com `GetComponent("ABI.CCK.Components.CVRLuaClientBehaviour")` em um GameObject que o script de origem possa acessar. Os mesmos membros ficam disponíveis nos dois casos.

Também estão disponíveis os membros comuns aos componentes do Unity, como `gameObject`, `transform`, `name`, `tag`, `enabled` (cujo valor só pode ser alterado em componentes do conteúdo do próprio script), `isActiveAndEnabled`, `CompareTag` e a família de métodos `GetComponent*`.

## Propriedades [#properties]

| Nome | Descrição |
| --- | --- |
| `Hash : string` | Hash SHA-512 do texto do script, codificado em Base64. |
| `HashBytes : byte[]` | O mesmo hash em bytes. |
| `TypeLabel : string` | `"Client Lua"`. |
| `ScriptName : string` | Nome do recurso do script. |
| `PathArray : string[]` | Segmentos do caminho do componente na hierarquia. |
| `IsScriptInitialized : bool` | Indica se o script terminou de inicializar. |
| `Globals : Table` | Tabela de variáveis globais do script. |

## Métodos [#methods]

| Método | Descrição |
| --- | --- |
| `Crash(string message) : void` | Registra `message` como erro no log, exibe uma janela de erro, desativa o componente e descarta o interpretador. O componente permanece no GameObject. |
| `Destroy(string message) : void` | Faz o mesmo que `Crash` e depois destrói o componente. |
| `GetPath() : string` | `/` seguido dos segmentos de `PathArray` unidos por `/`. |
| `GetOwnerID() : string` | ID de usuário de quem usa o avatar ou de quem colocou o prop na cena. Para mundos, retorna `"SYSTEM"`. |
| `GetObjectID() : string` | ID do recurso do avatar, do prop ou do mundo ao qual o script pertence. |
| `CallGlobalFunction(string name, ...) : value` | Chama a função global `name` com qualquer quantidade de argumentos e retorna o resultado. Gera um erro se você passar o nome de uma função de evento, como `Start`, `Update` ou `OnTriggerEnter`. |
| `GetGlobalBoolean(string name) : bool?` | Valor da variável global como booleano, ou `nil` se o script estiver fora de execução. |
| `GetGlobalNumber(string name) : number?` | Valor da variável global como número. |
| `GetGlobalString(string name) : string?` | Valor da variável global como string. |
| `GetGlobalTable(string name) : table?` | Tabela da variável global, de somente leitura. |

Esse acesso se limita a variáveis e funções globais, por isso a declaração `local` é o principal recurso para impedir que outros scripts leiam variáveis internas ou chamem funções de uso interno. A página [Segurança](../security#rule-1-scope) explica a função do escopo nesse isolamento.

## Exemplo [#example]

```lua
-- Caller: OtherScript is a CVRLuaClientBehaviour bound in BoundObjects
function OnMouseDown()
    BoundObjects.OtherScript.CallGlobalFunction("OnClicked", Script.Hash)
end
```

```lua
-- Receiver
function OnClicked(senderHash)
    print("Clicked by script " .. senderHash)
end
```
