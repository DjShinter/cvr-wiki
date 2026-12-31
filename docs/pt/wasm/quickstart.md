---
title: Guia rápido de WASM
description: 'Criação, compilação e execução de um primeiro script WASM no ChilloutVR, com a mensagem "Hello, world!" no log do jogo.'
tags: [wasm, quickstart, tutorial]
sourceHash: "b4f1d141b8e6"
---

Este guia parte de um script vazio até chegar a uma mensagem no log do jogo. Crie um `WasmBehaviour`, adicione-o a um objeto de um mundo, gere a build com Build & Test e localize a mensagem no log. Para quem já escreveu scripts no Unity, o processo leva alguns minutos, além do download inicial das ferramentas, feito uma única vez.

## Requisitos [#what-you-need]

É necessário usar o ChilloutVR na branch beta public-scripting (public-nightly também funciona). Na branch padrão, o jogo remove os scripts WASM de todos os mundos, props e avatares que carrega, por isso o script nunca chega a ser executado. No Unity, é necessário um projeto com o CCK do ChilloutVR e o pacote de scripts WASM do CCK, em uma versão do editor entre 2021.3.19f1 e 2022.3.61f1 no Windows ou Linux, com Windows como plataforma de destino. O CCK recusa versões do editor fora desse intervalo com a mensagem "Unity version '...' is not supported." No Linux, adicione Windows Build Support conforme descrito em [Linux](/linux). O CCK para WASM ainda está em testes fechados, e a API continua mudando entre versões.

Na primeira build, o CCK baixa as ferramentas de compilação. Essa etapa exige conexão com a internet e leva alguns minutos. As builds seguintes levam segundos.

## Passo 1. Criação do script [#step-1-create-the-script]

Na janela Project, selecione Create > CVR Wasm Behavior (C#) e dê ao arquivo o nome `HelloWorld`. Abra o arquivo e adicione uma mensagem de log em `Start`:

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        Debug.Log("[HelloWorld] Hello, world!");
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
```

Três partes do modelo são importantes. `using WasmScripting;` dá acesso a `WasmBehaviour` e aos atributos. `: WasmBehaviour` substitui `MonoBehaviour`, que os scripts não podem usar. A palavra-chave `partial` é obrigatória porque a build gera a outra parte da classe. A tag `[HelloWorld]` no início da mensagem facilita a busca no log, pois o log não identifica qual script registrou cada linha.

## Passo 2. Adição do script ao conteúdo [#step-2-put-it-in-your-content]

Use um mundo no primeiro teste. Na build atual do jogo, Build & Test não coloca props na cena (o ChilloutVR mostra "Loading local test prop" e nada aparece), e os scripts de avatar lançam exceções em quase todas as chamadas (consulte [Scripts de avatar](permissions.md#avatar-scripts)). Para testar um script de prop, envie o prop e coloque-o na cena.

1. Selecione um objeto na cena do mundo. Pode ser um objeto vazio.
2. No Inspector, selecione Add Component, busque `HelloWorld` e adicione o componente.

Não é preciso fazer mais nenhuma configuração. O CCK encontra o script durante a build.

## Passo 3. Geração e teste da build [#step-3-build-and-test]

1. Abra o painel de controle do CCK e selecione o mundo.
2. Mude o modo de build para Local Test e pressione Build & Test.
3. Na primeira build, aguarde enquanto a barra de progresso mostra "Installing .NET SDK", "Installing WASI SDK" e "Installing CCK Wasm Module". Em seguida, ocorre a etapa "Compiling Wasm", e o ChilloutVR inicia com o conteúdo.

Se a build falhar, as linhas em vermelho no Console do Unity indicam o motivo. A página sobre o [pipeline de build](build-pipeline.md#where-build-errors-appear) explica como interpretá-las.

## Passo 4. Localização da mensagem [#step-4-find-your-message]

Não é necessário entrar em nenhuma instância. O ChilloutVR sai da instância atual e carrega o mundo em uma instância de teste local, sem outros jogadores, mostrando "Loading local test world". O script executa `Start` assim que o mundo termina de carregar. Abra o log do jogo e busque `[HelloWorld]`:

```text
[HelloWorld] Hello, world!
```

No Windows, o log é o arquivo `Player.log` em `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\`. Com Proton, fica na mesma pasta dentro do prefixo do Proton para o jogo, `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/`. No jogo, Settings > Support > Open Logs Folder abre essa pasta. O jogo cria um novo log a cada inicialização, então consulte-o antes de reiniciar. A página [Erros de compilação e depuração](errors-and-debugging.md) traz mais informações sobre como ler o log.

## Tópicos relacionados [#what-to-read-next]

A página [Criação de um script WASM](authoring.md) descreve as regras para as classes de scripts e como os scripts interagem entre si. [Eventos](events.md) reúne as situações às quais um script pode reagir, como `Update`, `OnPlayerJoined` e eventos de gatilho, e [Objetos acessíveis a um script](permissions.md) explica por que algumas chamadas lançam exceções. [Ciclo de vida em tempo de execução](runtime-lifecycle.md) mostra o que é executado, em que momento e em quais clientes.

Os [Exemplos](/wasm/examples/) avançam a partir daqui até um sistema de corrida completo, e [Solução de problemas](troubleshooting.md) aborda as dificuldades comuns no primeiro teste, como uma primeira build que parece travada, um tipo que compila no Unity mas não na build e um script que compila mas não tem efeito.
