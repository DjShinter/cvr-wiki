---
title: Guia rápido de WASM
description: 'Criação, compilação e execução de um primeiro script WASM no CVR, com a mensagem "Hello, world!" no log.'
tags: [wasm, quickstart, tutorial]
sourceHash: "75bf8356393a"
---

Para executar um primeiro script WASM no CVR, instale o pacote CCK Wasm, adicione um `CCKWasmProjectDescriptor` à raiz do conteúdo e escreva um `WasmBehaviour` que registre "Hello, world!" no log. Em seguida, gere a build e envie o conteúdo. Para quem já escreveu scripts no Unity, o processo leva menos de cinco minutos.

## Requisitos [#what-you-need]

Use a versão do Unity compatível com o CCK do CVR e importe o pacote `CVR.CCK.Wasm` para o projeto. A primeira build exige conexão com a internet porque, nessa etapa, o pipeline baixa a versão prévia do SDK do .NET 10, o WASI SDK 25 e o módulo WASM 0.0.86 do CCK para `ChilloutVR/CVRBuildTools/`, na pasta de dados locais de aplicativos.

## Status [#status]

O jogo já executa scripts WASM nas branches public-scripting, que acompanha a versão estável, e public-nightly. O CCK para WASM, necessário para compilar esses scripts, ainda está em testes fechados com acesso por convite. O plano a longo prazo é substituir o sistema de scripts em Lua do CVR pelo WASM.

## Passo 1. Criação do script [#step-1-create-the-script]

No Unity, selecione `Assets > Create > CVR Wasm Behavior (C#)` e dê ao arquivo gerado o nome `HelloWorld.cs`. O Unity inclui o código abaixo no arquivo.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

Observe estes três elementos do modelo.

| Parte | Função |
| --- | --- |
| `using WasmScripting;` | Dá acesso ao namespace em que ficam `WasmBehaviour` e os atributos de serialização. |
| `: WasmBehaviour` | É a classe base de todos os scripts WASM, que só herdam de `MonoBehaviour` indiretamente. |
| `partial` | É obrigatório para que o gerador de serialização produza a outra parte da classe durante a build. |

## Passo 2. Registro da mensagem [#step-2-say-hello]

Em `Start()`, acrescente a chamada que registra a mensagem.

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

Como `Debug.Log(string)` tem um binding para o sistema de logs do CVR, a mensagem aparece no Console do Unity durante o Play Mode e no log do CVR durante a execução no jogo.

## Passo 3. Associação do script a um GameObject [#step-3-attach-to-a-gameobject]

1. Adicione à cena o cubo primitivo pelo menu `GameObject > 3D Object > Cube`.
2. Selecione o cubo recém-criado.
3. No Inspector, clique em Add Component, busque `HelloWorld` e adicione o componente.

## Passo 4. Configuração do descritor de conteúdo [#step-4-wire-a-content-descriptor]

O GameObject raiz do avatar, prop ou mundo precisa de um `CCKWasmProjectDescriptor`. Para o primeiro teste, use um prop ou um mundo, pois, no cliente atual, qualquer verificação de acesso em um script de avatar lança uma exceção, o que afeta quase todas as chamadas ao Unity (consulte [Permissões](permissions.md#layer-2-the-script-context)). Como `Debug.Log` dispensa essa verificação, o exemplo também funciona em um avatar, embora seja provável que a próxima chamada testada encontre essa restrição.

1. Selecione a raiz do conteúdo.
2. Selecione Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor.
3. Mantenha os valores padrão, pois o processador de build encontra automaticamente os componentes `WasmBehaviour`.

Se o GameObject com `HelloWorld` ainda não for filho da raiz do conteúdo, mova-o para essa posição na hierarquia.

## Passo 5. Geração da build [#step-5-build]

Gere a build pelo fluxo habitual do CCK. Para um prop, selecione o componente `CVRSpawnable` e clique em Upload. Para um avatar ou mundo, use o botão de envio correspondente. Na primeira build, o Console do Unity exibe as barras de progresso `Installing .NET SDK` e `Installing WASI SDK` enquanto o CCK faz a configuração inicial, que leva alguns minutos e só ocorre uma vez. Nas builds seguintes, o pipeline usa o cache e conclui o processo em poucos segundos.

O arquivo resultante fica em `Assets/WasmModule.wasm`, e a build adiciona à raiz do conteúdo um `WasmVMAnchor` com uma referência a esse arquivo.

## Passo 6. Verificação do log [#step-6-see-the-log]

Quando um jogador entra em uma instância com o conteúdo da build, o CVR carrega o módulo WASM e dispara `Start`. A mensagem abaixo deve aparecer no log do cliente ou, se o teste tiver sido feito em Play Mode, no Console do Unity.

```text
Hello, world!
```

## Tópicos relacionados [#what-to-read-next]

O fluxo completo, com os atributos de serialização e os campos do descritor, está em [Criação de um script WASM](authoring.md). A lista de [Eventos](events.md) inclui outras opções para os scripts, como `Update`, `OnPlayerJoined` e eventos de gatilho. Para entender por que algumas chamadas lançam exceções e como estruturar o código para execução na sandbox, consulte [Permissões](permissions.md).

A seção de [Exemplos](/wasm/examples/) apresenta a montagem de um sistema de corrida completo passo a passo, e [Desempenho](performance.md) explica como manter o script rápido à medida que o código cresce.

## Solução de problemas [#if-something-went-wrong]

Para diagnosticar falhas comuns no primeiro teste, consulte [Solução de problemas](troubleshooting.md). A página trata de downloads que travam na primeira build, de `error CS0103` em tipos aparentemente importados, da exceção `WasmAccessDeniedException` e de scripts que compilam sem erro, porém não têm efeito nem registram falhas.
