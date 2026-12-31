---
title: "Olá, mundo em Lua"
description: "Criação do primeiro script Lua no ChilloutVR, que imprime \"Hello, world!\" em um prop, com envio, consulta do resultado no jogo e apresentação dos termos básicos."
tags: [lua, tutorial]
sourceHash: "2d783b45639c"
---

O primeiro script deste tutorial será executado em um prop em forma de cubo e imprimirá "Hello, world!" quando ele for colocado na cena. O exemplo usa um `CVR Lua ClientBehaviour` no cubo, com um novo CVR Lua Script que chama `print("Hello, world!")` em `Start()`. Depois de enviar o cubo como prop, será possível ler a mensagem no jogo. Os conceitos básicos de Lua são apresentados conforme aparecem no exemplo.

## Configuração do cubo [#set-up-the-cube]

1. No editor do Unity, crie um cubo pelo menu *GameObject* > *3D Object* > *Cube*.
2. Selecione o cubo, pressione *Add Component* e adicione o *CVR Spawnable*. Esse componente transforma o cubo em um prop.
3. Pressione *Add Component* novamente, busque `Lua` e selecione *CVR Lua ClientBehaviour* (na categoria *ChilloutVR*). O componente recebe e executa o script.

O componente tem duas seções. Lua Script contém a opção "Run only for Prop's Spawner", ativada por padrão para que apenas quem colocou o prop na cena execute o script, o campo Script Asset e uma prévia do código. Em Bound Objects, são associados outros objetos de que o script precisa. Este exemplo não precisa de nenhum.

## Criação do script [#create-the-script]

1. Crie uma pasta para organizar os scripts, por exemplo `Lua/Hello World`. Essa etapa é opcional.
2. Clique com o botão direito na pasta e selecione *Create* > *CVR Lua Script*.
3. Nomeie o arquivo `helloworld.lua` e arraste-o até o campo Script Asset do componente.
4. Abra a pasta do projeto (a pasta que contém `Assets`) no VSCode e, em seguida, abra `helloworld.lua`. Caso o VSCode ainda não esteja configurado, consulte [Primeiros passos](/lua/getting-started/).

## Estrutura do modelo [#what-the-template-contains]

```lua
-- Start is called before the first frame update
function Start()

end

-- Update is called once per frame
function Update()

end
```

O modelo já inclui dois recursos da linguagem Lua, funções e comentários.

A declaração de uma *função* começa com a palavra-chave `function` e um nome que não pode conter espaços nem começar com um algarismo. Depois do nome vêm os parênteses, que podem conter zero ou mais *argumentos*, seguidos das *instruções* a executar e, por fim, de `end`. As funções podem receber argumentos de vários tipos, como *números*, *strings* (texto) e *tabelas* (listas ou estruturas de chave e valor), e podem *retornar* um valor.

Dois hifens (`--`) iniciam um *comentário*. O interpretador ignora os comentários, que servem apenas para quem lê o código.

`Start` e `Update` são *eventos*, ou seja, funções com nomes especiais que o jogo chama automaticamente. Assim como um `MonoBehaviour` do Unity, o script começa a ser executado quando o jogo carrega o avatar, o prop ou o objeto do mundo ao qual ele pertence e existe até a destruição desse objeto. O jogo chama `Start()` uma vez, no início da execução do script, e depois chama `Update()` a cada quadro enquanto o componente estiver habilitado. A página [Eventos](/lua/api/events/) lista todas as funções que o jogo pode chamar.

## Impressão da mensagem [#print-the-message]

Adicione uma chamada a `print` dentro de `Start()` e exclua a função vazia `Update()`, pois este script não precisa dela.

```lua
-- Start is called before the first frame update
function Start()
    print("Hello, world!")
end
```

`print` é uma função nativa da linguagem. No ChilloutVR, ela registra a mensagem no log do script, disponível para consulta dentro do jogo.

Quando o único argumento é um literal de string, Lua permite omitir os parênteses, de modo que `print "Hello, world!"` faz a mesma chamada. Atalhos como esse são chamados de *açúcar sintático*.

Os argumentos são *posicionais*. O primeiro valor passado corresponde ao primeiro parâmetro da função, o segundo corresponde ao segundo e assim por diante.

Salve o arquivo e volte ao Unity. A nova linha aparece na prévia do script no componente, indicando que o Unity reconheceu a alteração.

## Envio e teste [#upload-and-test]

1. Confirme que o jogo está na branch public-scripting ou public-nightly do Steam. A branch padrão não executa scripts.
2. Envie o cubo como prop pelo CCK.
3. Dentro do jogo, coloque o prop na cena.
4. Abra o menu principal e consulte o console Lua. Ele lista os scripts em execução pelo nome do asset de script. Selecione `helloworld` e confira a mensagem `print: Hello, world!` no log correspondente.

A mesma linha aparece no arquivo `Player.log` do jogo, após o prefixo `[Lua]` com o caminho e o nome do cubo.

```text
[Lua] /<path of the object>:Client Lua[<object name>]: print: Hello, world!
```

A página [Logs do jogo](/logs/) indica onde fica o arquivo `Player.log`.

Como a opção "Run only for Prop's Spawner" está ativada, apenas o cliente de quem colocou o prop na cena executa o script. Um amigo que vê o cubo não executa o script nem recebe a mensagem no log. Desative a opção para que cada jogador cujo filtro de conteúdo permite scripts nos props de quem colocou o cubo na cena execute uma cópia do script e imprima a própria mensagem. Por padrão, isso se limita aos amigos, pois o filtro Scripts para props bloqueia scripts em props de jogadores que não são amigos.

## Por que a mensagem não aparece? [#if-nothing-shows-up]

Confira se o campo Script Asset do componente está preenchido, se a prévia mostra o código e se o jogo está em uma branch com suporte a scripts. Depois, procure no console Lua uma entrada que comece com `Syntax Error:` (no `Player.log`, o mesmo texto aparece após o prefixo `[Lua] ...:`). Esse erro indica que o interpretador não conseguiu analisar o script, de modo que nenhuma instrução foi executada. Uma entrada que começa com `Script Runtime Exception (Deferred):` indica que o código foi analisado, mas ocorreu um erro durante um evento como `Start`, por exemplo, ao chamar uma função com o nome escrito incorretamente, como `prnt`. A mensagem informa o caminho do script e a linha, e a execução permanece interrompida até que o jogador coloque o prop na cena novamente. Os scripts dos próprios props passam pelo filtro de conteúdo, a menos que o filtro Scripts para props esteja configurado para bloquear todos os jogadores.
