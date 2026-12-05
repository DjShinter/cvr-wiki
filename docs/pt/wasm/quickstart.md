---
title: Guia rápido
description: 'Escreva, compile e execute seu primeiro script WASM no CVR para registrar "Hello, world!" no log.'
tags: [wasm, quickstart, tutorial]
sourceHash: "75bf8356393a"
---

Neste guia, você começa do zero. Instale o pacote CCK Wasm, adicione um `CCKWasmProjectDescriptor` à raiz do conteúdo e escreva um `WasmBehaviour` que registre "Hello, world!" no log. Depois, gere a build e envie o conteúdo. Se você já escreveu um script no Unity, leva menos de cinco minutos.

## O que você precisa

Use a versão do Unity compatível com o CCK do CVR e importe o pacote `CVR.CCK.Wasm` no seu projeto. A primeira build também precisa de uma conexão com a internet, pois o pipeline baixa a prévia do SDK do .NET 10, o WASI SDK 25 e o módulo WASM 0.0.86 do CCK para `ChilloutVR/CVRBuildTools/`, dentro da pasta de dados locais de aplicativos.

## Status

Os scripts WASM já rodam no jogo na branch public-scripting, que acompanha a versão estável, e na public-nightly. O WASM CCK que você precisa para compilá-los ainda está em testes fechados, com acesso por convite. No longo prazo, o plano é que esse sistema substitua os scripts Lua no CVR.

## Passo 1. Crie o script

No Unity, use `Assets > Create > CVR Wasm Behavior (C#)` e dê ao arquivo o nome `HelloWorld.cs`. O Unity gera este modelo:

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

O modelo tem três partes importantes:

| Parte | Para que serve |
| --- | --- |
| `using WasmScripting;` | Importa o namespace que contém `WasmBehaviour` e os atributos de serialização. |
| `: WasmBehaviour` | Todo script WASM herda dessa classe, sem herdar diretamente de `MonoBehaviour`. |
| `partial` | É obrigatório. Durante a build, o gerador de serialização cria outra parte da mesma classe. |

## Passo 2. Escreva a mensagem

Adicione uma chamada de log em `Start()`.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    void Start()
    {
        Debug.Log("Hello, world!");
    }

    void Update() { }
}
```

`Debug.Log(string)` tem um binding para o sistema de logs do CVR. A string aparece no Console do Unity durante o Play Mode e no log do CVR quando o script roda no jogo.

## Passo 3. Adicione o script a um GameObject

1. Adicione uma primitiva à cena pelo menu `GameObject > 3D Object > Cube`.
2. Selecione o cubo.
3. No Inspector, clique em Add Component, procure por `HelloWorld` e adicione o componente.

## Passo 4. Configure o descritor de conteúdo

O GameObject raiz do seu conteúdo, seja um avatar, prop ou mundo, precisa de um `CCKWasmProjectDescriptor`. Use um prop ou um mundo para o primeiro teste. No cliente atual, scripts de avatar lançam uma exceção sempre que uma chamada faz uma verificação de acesso, o que inclui quase todas as chamadas do Unity (veja [Permissões](permissions.md#layer-2-the-script-context)). Como `Debug.Log` não faz essa verificação, este exemplo também roda em um avatar, mas o próximo script que você testar pode falhar.

1. Selecione a raiz do conteúdo.
2. Escolha Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor.
3. Mantenha os valores padrão. O processador de build encontra seus componentes `WasmBehaviour` automaticamente.

Se o GameObject com `HelloWorld` ainda não for filho do GameObject raiz, coloque-o nessa posição na hierarquia.

## Passo 5. Gere a build

Siga o fluxo normal do CCK para gerar a build. Para um prop, selecione `CVRSpawnable` e clique em Upload. Para um avatar ou mundo, use o botão de envio correspondente. Na primeira build, o Console do Unity mostra as barras de progresso `Installing .NET SDK` e `Installing WASI SDK`. Essa configuração inicial leva alguns minutos e só acontece uma vez. Depois, o pipeline usa o cache e a build termina em poucos segundos.

A build gera `Assets/WasmModule.wasm` e adiciona à raiz do conteúdo um `WasmVMAnchor` que aponta para esse arquivo.

## Passo 6. Confira o log

Quando você entra em uma instância com o conteúdo da build, o CVR carrega o módulo WASM e dispara `Start`. O log do cliente, ou o Console do Unity se você testou em Play Mode, deve mostrar a mensagem abaixo.

```text
Hello, world!
```

## O que ler a seguir

[Criação de um script WASM](authoring.md) cobre o fluxo completo, os atributos de serialização e os campos do descritor. [Eventos](events.md) mostra quais outros eventos você pode tratar, como `Update`, `OnPlayerJoined` e eventos de gatilho. [Permissões](permissions.md) explica por que certas chamadas lançam exceções e como organizar seu código para rodar na sandbox.

[Exemplos](/wasm/examples/) ensina a montar um sistema de corrida completo passo a passo. [Desempenho](performance.md) explica como manter seu script rápido à medida que ele cresce.

## Se algo der errado

[Solução de problemas](troubleshooting.md) cobre os problemas mais comuns no primeiro teste. Entre eles estão o download que trava na primeira build, o `error CS0103` para um tipo que parece já estar importado, a exceção `WasmAccessDeniedException` e o script que compila, mas não faz nada nem registra um erro.
