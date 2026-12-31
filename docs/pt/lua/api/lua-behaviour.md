---
title: "Componente Lua"
description: "Membros da variável global Script (CVRLuaClientBehaviour): identificação, interrupção de scripts, leitura de variáveis globais e chamadas a funções globais de outro script."
tags: [lua, api]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "2b20db67a9ba"
---

A variável global `Script` representa o próprio componente `CVR Lua ClientBehaviour` em execução. Por meio dela, é possível interromper o script (`Crash`, `Destroy`), identificar onde ele é executado (`GetPath`, `GetOwnerID`, `GetObjectID`) e consultar variáveis globais ou chamar funções globais de outro script para o qual se tenha uma referência. Esse último recurso permite a comunicação entre scripts, pois Lua não dispõe de um sistema próprio de mensagens.

## Obtenção de um componente Lua [#getting-a-behaviour]

`Script` representa o componente do próprio script. Para acessar outro script, vincule o componente `CVR Lua ClientBehaviour` correspondente em [Bound Objects](./globals#bound-objects) (use o botão C para selecionar o componente em vez do GameObject) ou localize-o com `GetComponent("ABI.CCK.Components.CVRLuaClientBehaviour")` em um GameObject. As duas formas dão acesso aos mesmos membros.

Além dos membros abaixo, o componente Lua oferece os membros comuns de componentes do Unity: `gameObject`, `transform`, `name`, `tag`, `enabled` (só é possível alterar o valor em componentes Lua do mesmo conteúdo que o script), `isActiveAndEnabled`, `CompareTag` e os métodos da família `GetComponent`.

## Propriedades [#properties]

| Nome | Descrição |
| --- | --- |
| `Hash : string` | Hash SHA-512 do texto do script, codificado em Base64. |
| `HashBytes : byte[]` | O mesmo hash em bytes. |
| `TypeLabel : string` | `"Client Lua"`. |
| `ScriptName : string` | Nome do asset de script, exibido no console Lua. |
| `PathArray : string[]` | Nomes dos GameObjects, desde o objeto logo abaixo do nível superior da cena até o GameObject do componente Lua. O próprio objeto de nível superior fica de fora. O caminho de um prop começa no objeto raiz do prop (aquele com o componente `CVR Spawnable`). O caminho de um avatar começa nos objetos do próprio jogo acima da raiz do avatar (`[PlayerAvatar]` para jogadores remotos), seguidos da raiz do avatar. Quando o componente Lua está em um objeto de nível superior, contém apenas o nome do próprio GameObject. |
| `IsScriptInitialized : bool` | Indica se o script terminou de carregar. |
| `Globals : Table` | Tabela de variáveis globais do script. |

## Métodos [#methods]

| Método | Descrição |
| --- | --- |
| `Crash(string message) : void` | Registra `message` como erro e interrompe o script. O jogo desabilita o componente e deixa de chamar os eventos do script. O componente permanece no GameObject. Os jogadores não veem uma mensagem. O erro aparece no log e no console Lua. |
| `Destroy(string message) : void` | Funciona como `Crash` e depois remove o componente. |
| `GetPath() : string` | `/` seguido dos elementos de `PathArray` separados por `/`. |
| `GetOwnerID() : string` | ID de usuário de quem usa o avatar ou de quem colocou o prop na cena. Retorna `"SYSTEM"` para mundos. |
| `GetObjectID() : string` | ID do recurso (avatar, prop ou mundo) ao qual o script pertence. |
| `CallGlobalFunction(string name, ...) : value` | Chama a função global `name` desse script com qualquer quantidade de argumentos e retorna o resultado. Veja abaixo. |
| `GetGlobalBoolean(string name) : bool?` | O valor da variável global como booleano, ou `nil` se o script não estiver em execução. |
| `GetGlobalNumber(string name) : number?` | O valor da variável global como número, ou `nil` se o script não estiver em execução. |
| `GetGlobalString(string name) : string?` | O valor da variável global como string, ou `nil` se o script não estiver em execução. |
| `GetGlobalTable(string name) : table?` | A tabela global, de somente leitura, ou `nil` se o script não estiver em execução. |

`Crash` e `Destroy` são úteis quando o script detecta que não pode cumprir sua função, por exemplo, porque falta uma entrada em Bound Objects ou porque ele está em um tipo de conteúdo incompatível. Sem uma mensagem, `Crash` registra `The Lua Script called the Crash(msg) function.` e `Destroy` registra `The Lua Script called the $Destroy`. Um script interrompido permanece nesse estado até que o conteúdo seja carregado novamente.

## Chamadas a outro script [#calling-another-script]

`CallGlobalFunction` executa imediatamente a função no outro script e retorna o resultado dessa função. Os dois scripts são executados no mesmo cliente, portanto nada é enviado a outros jogadores. Algumas regras se aplicam.

| Situação | Resultado |
| --- | --- |
| O outro script não tem uma função global com esse nome | Nada é executado e a chamada retorna `nil`. |
| O outro script foi interrompido | Nada é executado e a chamada retorna `nil`. |
| A função gera um erro ou demora mais de 1 segundo | O outro script é interrompido, da mesma forma que ocorreria se um de seus eventos falhasse. O script que fez a chamada continua em execução e recebe `nil`. |
| `name` corresponde a uma função de evento do outro script (`Start`, `Update`, `OnTriggerEnter` etc.) | O jogo recusa a chamada e interrompe o outro script com `... is a Game Event function, and can't be manually called!` |

Dessa forma, só é possível acessar membros globais. Outro script não pode chamar funções nem ler variáveis declaradas como `local`, o principal recurso para manter privados os detalhes internos de um script. Qualquer script que obtenha uma referência ao componente Lua, inclusive scripts em outros avatares, props ou no mundo, pode chamar as funções globais, ler as variáveis globais por meio de `Globals`, interromper o script com `Crash` e remover o componente com `Destroy`. Nenhuma dessas chamadas se restringe ao conteúdo do script que faz a chamada. Por isso, verifique os argumentos recebidos e mantenha os estados que precisam permanecer privados em variáveis `local` (consulte [Segurança](../security#rule-1-scope)).

## Exemplo [#example]

```lua
-- Caller: OtherScript is a CVRLuaClientBehaviour bound in BoundObjects
function OnMouseDown()
    local other = BoundObjects.OtherScript
    if not IsValid(other) then return end
    other.CallGlobalFunction("OnClicked", Script.Hash)
end
```

```lua
-- Receiver
function OnClicked(senderHash)
    print("Clicked by script " .. senderHash)
end
```

O exemplo [Envio de eventos personalizados a um script](../examples/sending-events-to-a-script) mostra a configuração passo a passo.
