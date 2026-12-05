---
title: "Componente Lua"
description: "Membros da variável global Script (CVRLuaClientBehaviour) para identificar e interromper o script e para ler variáveis ou chamar funções globais de outro script."
tags: [lua, api]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "a2888ed76398"
---

A variável global `Script` é o próprio `CVRLuaClientBehaviour` em execução. Por ela, você pode interromper o script (`Crash`, `Destroy`), descobrir onde ele roda (`GetPath`, `GetOwnerID`, `GetObjectID`) e ler variáveis ou chamar funções globais de qualquer outro script ao qual você tenha uma referência.

## Como obter o componente

`Script` dá acesso ao componente do seu próprio script. Para acessar outro script, vincule o componente `CVRLuaClientBehaviour` dele em `BoundObjects` ou procure o componente com `GetComponent("ABI.CCK.Components.CVRLuaClientBehaviour")` em um GameObject ao qual você tenha acesso. As duas formas dão acesso aos mesmos membros.

O componente também oferece os membros habituais de um componente do Unity, como `gameObject`, `transform`, `name`, `tag`, `enabled` (que você só pode alterar em componentes do seu próprio conteúdo), `isActiveAndEnabled`, `CompareTag` e os métodos da família `GetComponent*`.

## Propriedades

| Nome | Descrição |
| --- | --- |
| `Hash : string` | Hash SHA-512 do texto do script, codificado em Base64. |
| `HashBytes : byte[]` | O mesmo hash em bytes. |
| `TypeLabel : string` | `"Client Lua"`. |
| `ScriptName : string` | Nome do recurso do script. |
| `PathArray : string[]` | Segmentos do caminho do componente na hierarquia. |
| `IsScriptInitialized : bool` | Indica se o script terminou de inicializar. |
| `Globals : Table` | Tabela de variáveis globais do script. |

## Métodos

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

Esse acesso se limita a variáveis e funções globais. Declare funções e variáveis como `local` para mantê-las privadas ao seu script. Veja [Segurança](../security#rule-1-scope) para entender o escopo.

## Exemplo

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
