---
title: "Olá, mundo em Lua"
description: "O primeiro script Lua no ChilloutVR apresenta os termos básicos da linguagem com um prop que imprime \"Hello, world!\"."
tags: [lua, tutorial]
sourceHash: "b842d4249a8b"
---

O primeiro script do tutorial imprime "Hello, world!" quando um cubo é colocado na cena. Para montar o exemplo, adicione ao cubo um `CVRLuaClientBehaviour`, atribua ao componente um novo CVR Lua Script que chama `print("Hello, world!")` em `Start()` e envie o cubo como prop. O tutorial apresenta os termos de Lua à medida que aparecem no script.

## Componente Lua [#the-component]

O `CVRLuaClientBehaviour` é o componente que recebe e executa o script.

1. No editor do Unity, selecione *GameObject* > *3D Object* > *Cube* para criar um cubo.
2. Selecione o cubo.
3. Na parte inferior do Inspector, clique em *Add Component*, busque `cvrlua` e selecione *CVR Lua Client Behaviour*.

## Criação do script [#the-script]

1. Para manter os scripts organizados, crie uma pasta opcional, como `Lua/Hello World`.
2. Na pasta, clique com o botão direito e selecione *Create* > *CVR Lua Script*.
3. Nomeie o arquivo `helloworld.lua` e atribua-o ao campo de script do componente.
4. No VSCode, abra a pasta do projeto que contém `Assets` e, em seguida, abra `helloworld.lua`. Se o editor ainda precisar de configuração, consulte [Primeiros passos com Lua](/lua/getting-started/).

## Estrutura do modelo [#what-the-template-contains]

```lua
-- Start is called before the first frame update
function Start()

end

-- Update is called once per frame
function Update()

end
```

O modelo já traz funções e comentários, dois recursos da linguagem Lua.

Na declaração de uma *função*, a palavra-chave `function` vem antes do nome, que não pode conter espaços nem começar com um algarismo. Após o nome, aparecem os parênteses, com ou sem *argumentos*, seguidos das *instruções* a executar e da palavra-chave `end`, que encerra a função. A função pode receber argumentos de vários tipos, como *números*, *strings* (texto) e *tabelas* (listas ou estruturas de chave e valor), e pode *retornar* um valor.

Os dois hifens (`--`) marcam o início de um *comentário*, que o interpretador ignora e que serve apenas para quem lê o código.

Assim como um `MonoBehaviour` do Unity, o componente Lua inicia a execução quando o CVR instancia o avatar, prop ou objeto do mundo ao qual ele pertence e continua a existir até a destruição desse objeto. O CVR chama `Start()` uma vez, no início da execução do script, e depois chama `Update()` a cada quadro enquanto o componente está ativo. A referência de [eventos](/lua/api/events/) lista todas as funções que o CVR pode chamar.

## Impressão da mensagem [#print-the-message]

Inclua uma chamada a `print` no corpo de `Start()`.

```lua
-- Start is called before the first frame update
function Start()
    print("Hello, world!")
end

-- Update is called once per frame
function Update()

end
```

`print` é uma função nativa de Lua que, no CVR, registra a mensagem tanto no log do jogo quanto no console de scripts do próprio jogo.

Lua permite omitir os parênteses quando a chamada tem um único argumento e esse argumento é um literal de string. A forma `print "Hello, world!"` faz a mesma chamada e exemplifica o que se chama de *açúcar sintático*.

Os argumentos são *posicionais*, ou seja, o primeiro valor da chamada corresponde ao primeiro parâmetro da função, o segundo corresponde ao segundo, e assim por diante.

## Envio do prop [#upload]

Adicione um `CVRSpawnable` ao cubo e envie o cubo como prop. Quando o prop for colocado na cena dentro do jogo, a mensagem "Hello, world!" aparecerá no log do jogo e no console de scripts.
