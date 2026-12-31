---
title: "Cubo giratório"
description: "Script de prop que gira um cubo em torno de um eixo aleatório e o desloca para um ponto próximo escolhido ao acaso a cada 10 segundos."
tags: [lua, example]
sourceHash: "c2ffbb3623db"
---

Este prop gira em torno de um eixo aleatório e, a cada 10 segundos, salta para um ponto escolhido ao acaso perto da posição inicial e passa a girar em torno de outro eixo. Foi o primeiro caso de teste da equipe de scripts e demonstra a estrutura básica da maioria dos scripts. A inicialização ocorre em `Start`, e a cada quadro `Update` faz uma pequena alteração no transform do próprio objeto.

## Configuração [#setup]

1. Crie um cubo e adicione um `CVR Spawnable` a ele, de modo que o cubo seja a raiz do prop.
2. Adicione um `CVR Lua ClientBehaviour` ao mesmo cubo. Mantenha a opção "Run only for Prop's Spawner" ativada.
3. Crie um CVR Lua Script com o nome `funnycube.lua`, insira o código a seguir e arraste o script para o campo Script Asset.
4. Envie o cubo como prop.

## Código [#code]

```lua
-- First use case from the scripting team's notes: a cube that spins on a random
-- axis and jumps to a random spot near its start every 10 seconds.
UnityEngine = require("UnityEngine")

local Time = UnityEngine.Time
local UnityRandom = UnityEngine.Random

local SPIN_DEGREES_PER_SECOND = 90
local AXES = {
    UnityEngine.Vector3(1, 0, 0), UnityEngine.Vector3(0, 1, 0), UnityEngine.Vector3(0, 0, 1),
    UnityEngine.Vector3(-1, 0, 0), UnityEngine.Vector3(0, -1, 0), UnityEngine.Vector3(0, 0, -1),
}

local originalPosition = nil
local rotationAxis = nil
local nextChange = 0.0

function Start()
    math.randomseed(math.floor(Time.realtimeSinceStartup))
    -- Reading a position gives a copy, so this keeps the starting point.
    originalPosition = transform.position
    print("Funny Cube started")
end

function Update()
    if Time.realtimeSinceStartup > nextChange then
        rotationAxis = AXES[math.random(1, #AXES)]
        transform.position = originalPosition + UnityRandom.insideUnitSphere
        nextChange = Time.realtimeSinceStartup + 10.0
    end
    -- Scale by deltaTime so the cube spins at the same speed at any frame rate.
    transform.Rotate(rotationAxis * (SPIN_DEGREES_PER_SECOND * Time.deltaTime))
end
```

## Funcionamento [#how-it-works]

O componente fica na raiz do prop, de modo que `transform` corresponde ao prop inteiro. Como ele faz parte do conteúdo do script, o script tem permissão para movê-lo. Se o componente estivesse em um GameObject filho, apenas esse filho se moveria.

`transform.position` é um valor. A leitura fornece uma cópia, por isso `originalPosition` conserva a posição inicial enquanto o cubo se move. Os vetores aceitam os operadores `+` e `*`. Assim, a nova posição corresponde à posição inicial somada a um deslocamento aleatório dentro de uma esfera de 1 m, e a rotação a cada quadro corresponde ao eixo multiplicado pelo número de graus a percorrer naquele quadro.

Tudo é declarado como `local`, exceto as funções de evento, que o jogo precisa localizar, e `UnityEngine`. Dessa forma, outros scripts não conseguem ler ou alterar o estado do cubo.

Versões anteriores do exemplo chamavam `ForceUpdate()` no componente `CVRSpawnable` do prop a cada quadro para forçar a sincronização. Na build atual do jogo, essa chamada não tem efeito e existe apenas para que scripts antigos continuem sendo carregados. Por esse motivo, ela foi omitida do exemplo.

## Teste [#test-it]

Coloque o prop na cena. O cubo começa a girar, salta a cada 10 segundos, e o console Lua no menu principal exibe `print: Funny Cube started` para o script `funnycube`.

Como a opção "Run only for Prop's Spawner" está ativada, só o cliente de quem colocou o prop na cena executa o script, mas todos veem o cubo se mover. Esse cliente move a raiz do prop, e a sincronização de posição transmite cada rotação e salto aos demais jogadores. Peça a um amigo que observe o prop para conferir. Mantenha a opção ativada para scripts desse tipo. Com ela desativada, cada jogador executa uma cópia do script que move o mesmo prop sincronizado com escolhas aleatórias próprias, e as cópias passam a sobrescrever continuamente as alterações umas das outras.
