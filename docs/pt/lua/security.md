---
title: "Orientações de segurança para criadores"
description: "Modelo de ameaças e regras para scripts Lua no ChilloutVR, com foco em tratar o cliente como não confiável, limitar o escopo e manter segredos fora do conteúdo enviado."
tags: [lua, security]
sourceHash: "12e5c9537102"
---

Cada cliente recebe o script em texto simples e o executa em um dispositivo sob controle do jogador. Por isso, um script não consegue guardar segredos nem confiar no próprio estado. O jogo impede que os scripts acessem arquivos e a rede e bloqueia a maioria das alterações no conteúdo de outras pessoas. Um script não pode definir propriedades de objetos fora do conteúdo ao qual pertence, e a maioria dos métodos que alteram o estado tem a mesma restrição. Alguns ainda funcionam em outros conteúdos, como reproduzir um som com `AudioSource`, aplicar uma força a um `Rigidbody`, alterar um material por meio de `renderer.material` e chamar ou interromper outro script (consulte a [Regra 1](#rule-1-scope)). Essas restrições não evitam vazamentos de dados nem o uso de valores não confiáveis causados pela forma como o script foi escrito.

## Modelo de ameaças [#threat-model]

O script é enviado junto com o avatar, prop ou mundo ao qual pertence. Todos os clientes que carregam esse conteúdo recebem cada byte do script, mesmo que não o executem. Todas as variáveis ficam na memória de um dispositivo sob controle do jogador, que pode ler ou alterar os valores e até substituir o script inteiro. A build atual do jogo não oferece recursos de rede para Lua, por isso não há um canal de comunicação entre clientes que permita verificar os dados de um cliente com base nos de outro.

Três regras decorrem dessas condições. Nunca confie no cliente. Considere que qualquer dado informado por ele (entradas, parâmetros do Animator e dados armazenados) pode ser falsificado, como mostra a [Regra 0](#rule-0-never-trust-the-client). Restrinja o escopo ao mínimo necessário. Outros scripts podem ler variáveis globais e chamar funções globais, por isso use `local` (consulte a [Regra 1](#rule-1-scope)). Adote uma verificação compatível com a ação. Um efeito cosmético dispensa validação, mas qualquer ação que conceda algo de valor exige uma fonte de dados confiável fora do script, à qual Lua no cliente não tem acesso.

## Identidade e propriedade [#identity-and-ownership]

Para listas de permissões e verificações de ações reservadas ao proprietário, use `Player.UserID` em vez de `Player.Username`. Os nomes de usuário podem mudar e são mais fáceis de confundir.

Para executar lógica reservada ao proprietário em avatares e props, mantenha a opção de execução do componente ativada, de modo que apenas quem usa o avatar ou colocou o prop na cena execute o script. Se a opção estiver desativada, verifique as variáveis globais `IsWornByMe` e `IsSpawnedByMe`. Chamadas reservadas ao proprietário, como `SetFlight`, `Respawn`, `SwitchAvatar` e operações de escrita no armazenamento, já geram um erro para os demais jogadores (consulte [Contexto e permissões](/lua/api/context-and-permissions/)). Cada cliente faz essas verificações localmente, portanto um cliente modificado pode ignorá-las.

## Persistência de dados [#persistence]

`Storage.Public` é um arquivo JSON em texto simples que o usuário pode editar. Embora seja criptografado, `Storage.Private` também fica no computador do usuário. O jogo só permite operações de escrita quando o jogador local é o proprietário do conteúdo (consulte [Armazenamento](/lua/api/storage/)). Não use nenhum dos compartimentos como comprovação de dados, pois o jogador pode excluir, copiar ou restaurar os próprios arquivos.

## Informações a excluir do script [#what-never-goes-in-a-script]

Nunca inclua segredos (chaves, tokens ou senhas) diretamente no código, pois qualquer pessoa que extraia o bundle de conteúdo pode lê-los. A ofuscação também não protege esses dados, como mostra a [Regra 0](#rule-0-never-trust-the-client).

Mantenha fora do script também informações cuja divulgação possa causar constrangimento, como sinalizadores de depuração, modos de teste ocultos ou comentários sobre outras pessoas.

## Medidas de proteção [#what-does-work]

Para verificar se o jogador digitou o código correto, use hashes. Compare o hash da entrada com um hash armazenado, de modo que o código de acesso nunca apareça no script.

Aceite entradas pequenas e de formato fixo. Quanto menor a variedade de formatos de dados aceitos por uma função, mais simples é validá-los.

Defina também limites de frequência. Qualquer função global pode ser chamada por outro script, por isso limite a frequência com que operações de alto custo podem ser executadas. Cada chamada ao script também tem um limite de 1 segundo. Se ultrapassar esse tempo, o jogo interrompe a execução do script, de modo que uma função que percorre dados fornecidos por quem a chama pode ser usada para interrompê-lo.

## Regra 0. Cliente não confiável [#rule-0-never-trust-the-client]

:::caution
Um atacante suficientemente determinado pode modificar o próprio cliente. Parta sempre do princípio de que os jogadores podem ler e modificar os scripts executados no cliente.
:::

Uma porta que se abre com um código digitado em um teclado numérico é um exemplo clássico.

### Código armazenado como constante [#the-wrong-way]

Na implementação mais simples e insegura, o código de acesso fica em uma constante no script.

```lua
KEYCODE = "1234"

function Start()
    BoundObjects.Text.text = ""
end

-- Called by each key's script, for example BoundObjects.Keypad.CallGlobalFunction("Receive", "7")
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

### Ofuscação da constante [#slightly-less-wrong]

Ofuscar a constante, por exemplo, obtendo `1234` a partir de uma longa sequência de operações aritméticas, dá uma falsa impressão de segurança. Um jogador capaz de modificar o script só precisa adicionar uma linha após a expressão ofuscada.

```lua
print("KEYCODE=" .. tostring(KEYCODE))
```

A criptografia tem a mesma limitação, pois a chave também precisaria estar no script.

### Comparação de hashes [#better-compare-hashes]

Armazene um hash criptográfico do código de acesso e calcule o hash da entrada antes de comparar os valores. Como `require` só carrega os módulos do jogo, é preciso colar no script uma implementação de hash escrita inteiramente em Lua. Escolha uma implementação para Lua 5.2 que use a biblioteca `bit32`, pois o interpretador não oferece suporte aos operadores bit a bit de Lua 5.3.

```lua
-- Blake2b, 64 bytes, hex encoded
KEYCODE_BLAKE2B_HEX = "da77bd2a1d857d88b31de27536b81df7f005027d4f847667df13a0569b6048e0454ce9480827789547cc174060c4f388866ebb0209929b0de414cc9ac571c421"

local function checkCode(input)
    return blake2b_hex(input) == KEYCODE_BLAKE2B_HEX -- blake2b_hex comes from the pasted library
end
```

A comparação de hashes mantém o código de acesso oculto para quem lê o script. Um cliente modificado ainda pode ignorar a verificação e abrir a porta localmente, por isso nada de valor deve depender apenas de uma verificação no cliente.

## Regra 1. Escopo [#rule-1-scope]

Qualquer script que obtenha uma referência ao `CVR Lua ClientBehaviour` pode chamar as funções globais do script associado, ler as variáveis globais, obter a própria tabela global por meio de `Globals` e interromper definitivamente a execução com `Crash` ou `Destroy` (consulte [Componente Lua](/lua/api/lua-behaviour/)). Nenhuma dessas operações verifica a qual conteúdo pertence o script que faz a chamada. Isso inclui scripts em avatares, props e mundos de outras pessoas, pois a busca de componentes funciona em qualquer objeto acessível ao script. Use `local` para tudo que deve permanecer restrito ao próprio script.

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

Adote como prática limitar cada função e variável ao menor escopo necessário e verificar o tipo e o intervalo de valores de cada argumento recebido por uma função global. Como outro script pode interromper a execução, planeje o comportamento de forma que a interrupção deixe o conteúdo em um estado seguro, por exemplo, com uma porta que permanece fechada.
