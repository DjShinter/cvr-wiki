---
title: "Orientações de segurança para criadores"
description: "Modelo de ameaças e regras para scripts Lua no ChilloutVR. Trate o cliente como não confiável, restrinja o escopo ao mínimo e mantenha segredos fora do conteúdo enviado."
tags: [lua, security]
sourceHash: "597a856c13e2"
---

Cada cliente recebe o script em texto simples e o executa em um dispositivo sob controle do jogador, por isso o script não consegue guardar segredos nem confiar no próprio estado. O ambiente de execução impede que os scripts saiam da sandbox, mas não evita vazamentos causados pela forma como foram escritos.

## Modelo de ameaças [#threat-model]

O CVR executa Lua no cliente com o interpretador [MoonSharp](https://moonsharp.org) e controla o acesso conforme o modelo de permissões em quatro eixos descrito em [Contexto e permissões](/lua/api/context-and-permissions/). Todos os clientes que carregam o conteúdo recebem o script na íntegra. Como todas as variáveis ficam na memória de um dispositivo sob controle do jogador, ele pode ler ou alterar os valores, ou até substituir o script inteiro. A build atual do jogo também não oferece um módulo de rede para Lua, por isso não há um canal de comunicação entre scripts de clientes diferentes.

Essas limitações orientam as regras a seguir.

1. Nunca confie no cliente, pois qualquer dado que ele informe pode ser falsificado, incluindo entradas, parâmetros do Animator e dados armazenados. A [Regra 0](#rule-0-never-trust-the-client) ilustra esse risco.
2. Restrinja o escopo ao mínimo necessário. Outros scripts podem ler variáveis globais e chamar funções globais por meio de `CallGlobalFunction`, por isso use `local`, como explica a [Regra 1](#rule-1-scope).
3. Adote uma verificação compatível com a ação. Um efeito cosmético dispensa validação, mas uma ação que concede algo de valor exige uma fonte de dados confiável fora do script, à qual o Lua executado no cliente não tem acesso.

## Identidade e propriedade [#identity-and-ownership]

Use `Player.UserID` nas listas de permissões e nas verificações de ações reservadas ao proprietário, pois os nomes de usuário em `Player.Username` podem mudar e são mais fáceis de confundir.

Para executar operações reservadas ao proprietário em avatares e props, verifique as variáveis globais `IsWornByMe` e `IsSpawnedByMe`. As APIs de uso exclusivo do proprietário, como `SetFlight`, `Respawn`, `SwitchAvatar` e as operações de escrita no armazenamento, já lançam exceções em chamadas feitas fora do contexto de proprietário. Como cada cliente faz essas verificações localmente, um cliente modificado pode ignorá-las.

## Persistência de dados [#persistence]

`Storage.Public` é um arquivo JSON em texto simples que o usuário pode editar. Embora use criptografia, `Storage.Private` também fica no dispositivo do usuário. O jogo só permite gravar dados quando o jogador local é o proprietário do conteúdo, como descreve a página [Armazenamento](/lua/api/storage/). Não use os dados de nenhum dos dois compartimentos como prova de validade, pois o jogador pode excluir, copiar ou restaurar os próprios arquivos.

## Informações a excluir do script [#what-never-goes-in-a-script]

Mantenha chaves, tokens, senhas e outros segredos fora do código-fonte, pois qualquer pessoa que extraia o pacote de conteúdo pode lê-los. A ofuscação também não protege esses dados, como mostra a [Regra 0](#rule-0-never-trust-the-client).

Deixe de fora também qualquer informação cuja divulgação possa causar constrangimento, como sinalizadores de depuração, modos de teste ocultos ou comentários sobre outras pessoas.

## Medidas de proteção [#what-does-work]

Para verificar se o jogador digitou o código correto, compare o hash da entrada com o hash armazenado. Assim, a sequência correta fica fora do script.

Aceite apenas entradas pequenas e de formato fixo, pois a validação fica mais simples quanto menos formatos a função aceitar.

Como outros scripts podem chamar qualquer função global, defina também um limite para a frequência com que as operações de maior custo podem ser executadas.

## Regra 0. Cliente não confiável [#rule-0-never-trust-the-client]

:::caution
Um atacante suficientemente determinado pode modificar o próprio cliente. Parta sempre do princípio de que quem tem acesso ao cliente pode ler e alterar os scripts que ele executa.
:::

Um exemplo típico é o de uma porta que se abre com um código digitado em um teclado numérico.

### Código armazenado como constante [#the-wrong-way]

A primeira versão grava o código de acesso em uma constante diretamente no script.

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

Ao extrair o conteúdo, qualquer pessoa consegue ler o valor de `KEYCODE`.

### Ofuscação da constante [#slightly-less-wrong]

Ofuscar a constante, por exemplo, com uma longa sequência de operações aritméticas que resulte em `1234`, pode dar a impressão de segurança. Ainda assim, um jogador capaz de alterar o script só precisa acrescentar uma linha depois da expressão ofuscada.

```lua
print("KEYCODE=" .. tostring(KEYCODE))
```

A criptografia esbarra na mesma limitação, pois a chave também teria de ficar no script.

### Comparação de hashes [#better-compare-hashes]

Armazene um hash criptográfico do código e c entrada antes de comparar os dois valores. Como `require` só carrega os módulos do CVR, cole no script uma biblioteca de hash escrita inteiramente em Lua, como um dos módulos de hash da biblioteca [plc](https://github.com/philanc/plc/tree/master).

```lua
-- Blake2b, 64 bytes, hex encoded
KEYCODE_BLAKE2B_HEX = "da77bd2a1d857d88b31de27536b81df7f005027d4f847667df13a0569b6048e0454ce9480827789547cc174060c4f388866ebb0209929b0de414cc9ac571c421"

local function checkCode(input)
    return blake2b_hex(input) == KEYCODE_BLAKE2B_HEX -- blake2b_hex comes from the pasted library
end
```

A comparação de hashes mantém o código oculto para quem lê o script, mas um cliente modificado ainda pode ignorar a verificação e abrir a porta localmente. Por isso, nada de valor deve depender apenas de uma verificação no cliente.

## Regra 1. Escopo [#rule-1-scope]

Como explica a página [Componente Lua](/lua/api/lua-behaviour/), outros scripts podem chamar funções globais e ler variáveis globais. Declare com `local` tudo o que deve permanecer acessível apenas no próprio script.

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

Adote como prática limitar cada função e variável ao menor escopo necessário.
