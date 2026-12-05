---
title: "Orientações de segurança para criadores"
description: "Modelo de ameaças e regras para escrever scripts Lua no ChilloutVR. Nunca confie no cliente, mantenha o escopo restrito e deixe segredos fora do conteúdo enviado."
tags: [lua, security]
sourceHash: "597a856c13e2"
---

Cada cliente recebe seu script em texto simples e o executa em um dispositivo que o jogador controla. Por isso, o script não consegue guardar segredos nem confiar no próprio estado. O ambiente de execução impede que scripts saiam do sandbox, mas só você pode decidir quais dados o seu script expõe.

## Modelo de ameaças

O CVR executa Lua no cliente por meio do [MoonSharp](https://moonsharp.org) e controla o acesso com a política em quatro eixos descrita em [Contexto e permissões](/lua/api/context-and-permissions/). Cada byte do seu script chega a todos os clientes que carregam seu conteúdo. Como as variáveis ficam na memória do dispositivo que o jogador controla, ele pode ler e alterar os valores ou até substituir o script inteiro. A build atual do jogo também não oferece um módulo de rede para Lua, então os scripts não têm um canal para se comunicar entre clientes.

Dessas limitações vêm algumas regras.

1. Nunca confie no cliente. Considere que qualquer dado informado pelo cliente pode ser falsificado, incluindo entradas, parâmetros do Animator e dados armazenados. A [Regra 0](#rule-0-never-trust-the-client) mostra um exemplo.
2. Use o menor escopo possível. Outros scripts podem ler suas variáveis globais e chamar suas funções globais com `CallGlobalFunction`, então use `local`. Veja a [Regra 1](#rule-1-scope).
3. Use uma verificação adequada à ação. Um efeito visual não precisa de validação. Qualquer ação que conceda algo de valor precisa de uma fonte confiável fora do script, e o Lua no cliente não tem acesso a uma fonte assim.

## Identidade e propriedade

Em listas de permissões e verificações de ações reservadas ao proprietário, use `Player.UserID` em vez de `Player.Username`. Nomes de usuário podem mudar e são mais fáceis de confundir.

Para executar lógica reservada ao proprietário em avatares e props, verifique as variáveis globais `IsWornByMe` e `IsSpawnedByMe`. APIs restritas ao proprietário já lançam exceções para os demais jogadores. É o caso de `SetFlight`, `Respawn`, `SwitchAvatar` e das operações de escrita no armazenamento. Cada cliente faz essas verificações localmente e um cliente modificado pode ignorá-las.

## Persistência de dados [#persistence]

`Storage.Public` é um arquivo JSON em texto simples que o usuário pode editar. `Storage.Private` é criptografado, mas também fica no dispositivo do usuário. Só é possível gravar dados se o jogador local for o proprietário do conteúdo (veja [Armazenamento](/lua/api/storage/)). Evite usar qualquer um dos compartimentos como prova, pois o jogador pode excluir, copiar ou restaurar os próprios arquivos.

## O que deve ficar fora de um script

Deixe chaves, tokens, senhas e outros segredos fora do código. Qualquer pessoa que extraia o pacote de conteúdo pode lê-los. Ofuscar esses dados também não resolve, como mostra a [Regra 0](#rule-0-never-trust-the-client).

Deixe de fora também tudo o que você não gostaria de ver divulgado, como sinalizadores de depuração, modos de teste ocultos e comentários sobre outras pessoas.

## O que funciona

Para verificar se o jogador digitou o código certo, use hashes. Compare o hash da entrada com o hash armazenado. Assim, o código em si fica fora do script.

Limite o tamanho e os formatos das entradas. Quanto menos formatos uma função aceitar, mais fácil será validar os dados.

Limite também a frequência das chamadas. Outro script pode chamar qualquer função global, então defina um limite para a frequência com que operações mais custosas podem rodar.

## Regra 0. Nunca confie no cliente [#rule-0-never-trust-the-client]

:::caution
Um atacante determinado pode modificar o próprio cliente. Sempre parta do princípio de que as pessoas podem ler e alterar scripts executados no cliente.
:::

Um teclado numérico que abre uma porta é o exemplo clássico.

### A abordagem ingênua

A versão ingênua guarda o código no script como constante.

```lua
KEYCODE = "1234"

function Start()
    BoundObjects.Text.text = ""
end

-- Called by each key, for example through Script.CallGlobalFunction("Receive", "7")
function Receive(key)
    local t = BoundObjects.Text
    if key == "C" then
        t.text = ""
        BoundObjects.DoorHandle.enabled = false
        return
    end
    if key == "E" and t.text == KEYCODE then
        BoundObjects.DoorHandle.enabled = true
        t.text = ""
        return
    end
    t.text = t.text .. key
end
```

Qualquer pessoa que extraia o conteúdo pode ler `KEYCODE`.

### Ofuscar ainda é insuficiente

Ofuscar a constante pode dar uma falsa sensação de segurança. Por exemplo, mesmo que você use uma longa sequência de operações aritméticas para chegar a `1234`, basta que um jogador capaz de modificar o script acrescente uma linha depois da expressão ofuscada.

```lua
print("KEYCODE=" .. tostring(KEYCODE))
```

A criptografia tem o mesmo problema, pois a chave também precisa estar no script.

### Compare hashes

Armazene um hash criptográfico do código e calcule o hash da entrada antes de comparar. Como `require` só carrega os módulos do CVR, você precisa colar no seu script uma biblioteca de hash escrita inteiramente em Lua. Você pode usar um dos módulos de hash da biblioteca [plc](https://github.com/philanc/plc/tree/master).

```lua
-- Blake2b, 64 bytes, hex encoded
KEYCODE_BLAKE2B_HEX = "da77bd2a1d857d88b31de27536b81df7f005027d4f847667df13a0569b6048e0454ce9480827789547cc174060c4f388866ebb0209929b0de414cc9ac571c421"

local function checkCode(input)
    return blake2b_hex(input) == KEYCODE_BLAKE2B_HEX -- blake2b_hex comes from the pasted library
end
```

Essa técnica esconde o código de quem lê o script. Um cliente modificado ainda pode pular a verificação e abrir a porta localmente. Por isso, nada de valor deve depender só de uma verificação no cliente.

## Regra 1. Escopo [#rule-1-scope]

Outros scripts podem chamar suas funções globais e ler suas variáveis globais, como explica a página [Componente Lua](/lua/api/lua-behaviour/). Declare com `local` tudo que deve ficar restrito ao seu script.

```lua
-- Any script that has a reference to this behaviour can call this:
function IncrementMoney(amount)
    money = money + amount
end

-- Only code in this file can call this:
local function SaferIncrementMoney(amount)
    money = money + amount
end
```

Crie o hábito de dar a cada função e variável só o escopo de que ela precisa.
