---
title: "Envio de eventos personalizados a um script"
description: "Chamada de uma função global de outro script Lua com CallGlobalFunction e uso do valor retornado."
tags: [lua, example]
sourceHash: "0b14f24bdf3d"
---

Um script pode chamar uma função de outro script vinculando o `CVR Lua ClientBehaviour` do receptor em Bound Objects e chamando `CallGlobalFunction("Name", ...)` nessa referência. Dessa forma, é possível dividir um projeto maior em scripts menores, como no caso de vários botões que se comunicam com um único controlador. Basta que o script receptor declare uma função global com o nome indicado, no nível superior do script, como `RECEIVE_Touch` abaixo. O jogo registra as funções globais uma única vez, logo após a primeira execução do script. Por isso, uma função criada posteriormente (por exemplo, dentro de `Start`) nunca é chamada e o emissor recebe `nil`.

Neste exemplo, uma zona de gatilho comunica a entrada de cada collider a um script contador, que retorna quantos colliders já entraram. Os dois scripts precisam estar no mesmo conteúdo (avatar, prop ou mundo), e o teste é mais simples em um mundo.

## Configuração [#setup]

1. Crie um GameObject chamado `Counter`, adicione um `CVR Lua ClientBehaviour` e atribua a ele o script receptor abaixo.
2. Crie um GameObject chamado `Zone` com um `BoxCollider` e a opção Is Trigger ativada. Adicione um `CVR Lua ClientBehaviour` e atribua a ele o script emissor abaixo.
3. No componente de `Zone`, adicione uma entrada em Bound Objects chamada `OtherScript`, arraste `Counter` para ela e use o botão C para selecionar o componente `CVRLuaClientBehaviour`.

## Script receptor [#receiving-script]

```lua
local touches = 0

-- Global, so other scripts can call it. Everything else stays local.
function RECEIVE_Touch(whoName)
    touches = touches + 1
    print("Touched by " .. whoName .. ", " .. touches .. " times in total")
    return touches
end
```

## Script emissor [#sending-script]

```lua
-- Load the Unity types that the trigger event passes in.
UnityEngine = require("UnityEngine")

-- Called by Unity when a collider enters this trigger
function OnTriggerEnter(other)
    local counter = BoundObjects.OtherScript
    if not IsValid(counter) then return end

    local total = counter.CallGlobalFunction("RECEIVE_Touch", other.gameObject.name)
    print("The counter has seen " .. tostring(total) .. " touches")
end
```

## Funcionamento [#how-it-works]

`CallGlobalFunction` executa a função do receptor imediatamente e retorna seu resultado. Assim, `total` contém a contagem atual do receptor. Somente funções globais podem ser chamadas dessa forma. Como `touches` é `local`, o emissor não pode ler nem alterar essa variável, o que permite manter o estado de um script privado.

Quando não é possível executar a chamada, ela falha sem gerar erro no emissor, que recebe `nil` se o receptor não tiver a função indicada ou tiver deixado de executar. Se a função do receptor gerar um erro, o receptor é encerrado e o emissor recebe `nil` e continua a execução. O tempo de execução do receptor também conta para o limite de um segundo do próprio emissor. Assim, se o receptor ultrapassar um segundo, ele é encerrado primeiro, e o emissor é encerrado assim que executa a linha seguinte. Não é possível chamar funções de evento por nome dessa forma, como `Update` ou `OnTriggerEnter`. Se o receptor definir a função, a chamada encerra o receptor e registra uma mensagem no log, como `Update is a Game Event function, and can't be manually called!`. Se a função não estiver definida, a chamada apenas retorna `nil`.

Os dois scripts são executados no mesmo cliente e nenhum dado é enviado aos outros jogadores. A página [Componente Lua](../api/lua-behaviour) lista os demais membros disponíveis na referência ao componente.

## Teste [#test-it]

Entre na zona de gatilho. O console Lua no menu principal mostra a mensagem do contador sob o nome do script receptor e o total sob o nome do script emissor. Os dois valores aumentam a cada collider que entra na zona.
