---
title: "Olá, mundo em Lua"
description: "Escreva seu primeiro script Lua do ChilloutVR, que imprime \"Hello, world!\" a partir de um prop, e conheça os termos básicos de Lua."
tags: [lua, tutorial]
sourceHash: "b842d4249a8b"
---

Seu primeiro script vai rodar em um cubo e imprimir "Hello, world!" quando você colocar o cubo na cena. Você vai adicionar um `CVRLuaClientBehaviour` ao cubo, atribuir a ele um novo CVR Lua Script que chama `print("Hello, world!")` em `Start()` e enviar o cubo como prop. Ao longo do exemplo, você vai conhecer os termos de Lua usados no script.

## O componente

O componente `CVRLuaClientBehaviour` recebe e executa o script.

1. No editor do Unity, selecione *GameObject* > *3D Object* > *Cube* para criar um cubo.
2. Selecione o cubo.
3. Clique em *Add Component* na parte inferior do Inspector, busque por `cvrlua` e selecione *CVR Lua Client Behaviour*.

## O script

1. Crie uma pasta para organizar seus scripts, por exemplo `Lua/Hello World`. Essa pasta é opcional.
2. Clique com o botão direito na pasta e selecione *Create* > *CVR Lua Script*.
3. Dê ao arquivo o nome `helloworld.lua` e atribua-o ao campo de script do componente.
4. Abra a pasta do projeto (a pasta que contém `Assets`) no VSCode e abra `helloworld.lua`. Se você ainda não configurou o VSCode, consulte [Primeiros passos](/lua/getting-started/).

## O que vem no modelo

```lua
-- Start is called before the first frame update
function Start()

end

-- Update is called once per frame
function Update()

end
```

O modelo já usa dois recursos de Lua, as funções e os comentários.

Uma *função* começa com a palavra-chave `function`, seguida de um nome sem espaços e que não comece com um algarismo. Depois do nome, vêm zero ou mais *argumentos* entre parênteses, as *instruções* que a função executa e, por fim, `end`. Uma função pode receber argumentos de vários tipos, como *números*, *strings* (texto) e *tabelas* (listas ou estruturas de chave e valor). Ela também pode *retornar* um valor.

Dois hifens (`--`) iniciam um *comentário*. O interpretador ignora comentários. Eles servem para quem lê o código.

Assim como um `MonoBehaviour` do Unity, um componente Lua começa a rodar quando o CVR instancia seu avatar, prop ou objeto de mundo e só deixa de existir quando esse objeto é destruído. O CVR chama `Start()` uma vez quando o script começa e depois chama `Update()` a cada quadro enquanto o componente está ativo. A página [Eventos](/lua/api/events/) lista todas as funções que o CVR pode chamar.

## Imprima a mensagem

Adicione uma chamada a `print` dentro de `Start()`.

```lua
-- Start is called before the first frame update
function Start()
    print("Hello, world!")
end

-- Update is called once per frame
function Update()

end
```

`print` é uma função nativa de Lua. No CVR, ela escreve a mensagem no log do jogo e no console de scripts dentro do jogo.

Quando o único argumento é um literal de string, Lua permite omitir os parênteses. Assim, `print "Hello, world!"` faz a mesma chamada. Atalhos como esse são conhecidos como *açúcar sintático*.

Os argumentos são *posicionais*. O primeiro valor que você passa vai para o primeiro parâmetro da função, o segundo vai para o segundo, e assim por diante.

## Envie o prop

Adicione um `CVRSpawnable` ao cubo e envie-o como prop. Ao colocar o cubo na cena dentro do jogo, você verá "Hello, world!" no log do jogo e no console de scripts.
