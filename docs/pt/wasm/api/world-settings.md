---
title: Configurações do mundo
description: "CVR.WorldSettings em scripts de mundos: ocultação local de props ou outros jogadores em espetáculos ou salas silenciosas e o que o jogador vê."
tags: [wasm, api, world]
source: "CVR.WorldSettings (Assembly-CSharp.dll)"
sourceHash: "1ab004f43061"
---

`CVR.WorldSettings` permite que um script de mundo oculte props ou outros jogadores para o jogador local, por exemplo em uma sala de cinema, durante um espetáculo ou em um quebra-cabeça que precisa ser resolvido individualmente. As duas chamadas afetam apenas o que aparece no cliente local e funcionam exclusivamente em scripts de mundo.

## Membros [#members]

```csharp
namespace CVR
{
    public static class WorldSettings
    {
        public static void SetPropVisibility(bool visibility);
        public static void SetPlayerVisibility(bool visibility);
    }
}
```

A cópia da classe no CCK também contém `SetPropUsability`, `SetPenVisibility` e `SetPenUsability`, mas esses métodos estão comentados e não existem para o script.

Em scripts de prop ou avatar, as duas chamadas compilam e não têm efeito. Nenhuma delas tem um método de consulta ou evento, então registre os valores definidos nos próprios campos do script. Uma chamada com o valor que já está em vigor não tem efeito nem exibe mensagem.

## Visibilidade de props [#prop-visibility]

`SetPropVisibility(false)` tem quatro efeitos no cliente. Se o jogador colocou props na cena, eles são excluídos para todos, e o HUD exibe "Your props were removed" com "This world hides props for you". Os props dos demais jogadores são desativados, mas continuam carregados, de modo que reaparecem imediatamente quando reativados. Não é possível colocar props na cena, e o jogo informa o motivo da recusa com a mensagem "This world hides props for you". Os props que outros jogadores colocam na cena enquanto estão ocultos só são baixados quando voltam a ficar visíveis.

`SetPropVisibility(true)` reativa os props e permite o download e a exibição dos props pendentes. Os props excluídos do jogador não reaparecem. É preciso colocá-los na cena novamente.

## Visibilidade de jogadores [#player-visibility]

`SetPlayerVisibility(false)` desativa todos os outros jogadores nesse cliente, incluindo o avatar e a voz, e mantém ocultos também os jogadores que entram na instância ou trocam de avatar posteriormente. O HUD exibe "Player visibility changed by world!" com "Other players are now hidden for you". `SetPlayerVisibility(true)` volta a exibi-los, com a mensagem "Other players are now visible for you".

Os demais jogadores ainda conseguem ver e ouvir o jogador local, pois a configuração afeta apenas esse cliente. Os props não são afetados.

## Jogadores afetados [#who-it-affects]

Um script de mundo é executado em todos os clientes, então uma chamada sem condição oculta os props ou jogadores para todos na instância, cada um no próprio computador. Para afetar um único jogador, faça a verificação no cliente dele, por exemplo quando o jogador local entra em um gatilho.

Este script de mundo, associado a um collider configurado como gatilho, oculta os demais jogadores para quem estiver dentro da zona e volta a exibi-los quando o jogador sai:

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class QuietZone : WasmBehaviour
{
    bool hidden;

    void OnPlayerTriggerEnter(Player player)
    {
        if (player != LocalPlayer.PlayerObject || hidden) return;
        WorldSettings.SetPlayerVisibility(false);
        hidden = true;
    }

    void OnPlayerTriggerExit(Player player)
    {
        if (player != LocalPlayer.PlayerObject || !hidden) return;
        WorldSettings.SetPlayerVisibility(true);
        hidden = false;
    }

    void OnDisable()
    {
        if (!hidden) return;
        WorldSettings.SetPlayerVisibility(true);
        hidden = false;
    }
}
```

## Configuração sem script [#without-a-script]

O componente `CVRWorld` do mundo tem dois métodos públicos com a mesma função, `SetPlayerPropVisibility(bool)` e `SetPlayerRemotePlayerVisibility(bool)`. O jogo aceita os dois em UnityEvents de mundos, então um botão ou objeto interativo pode chamá-los sem código.

## Restauração da visibilidade [#when-it-resets]

As duas configurações voltam ao estado visível quando o jogador sai do mundo, sem afetar o próximo mundo. Dentro do mundo, elas permanecem com os valores definidos até que sejam alteradas. Por isso, restaure sempre a visibilidade quando terminar a cena que exigia a ocultação, inclusive em `OnDisable`, como no exemplo acima.

## Testes [#testing]

Um mundo executado com Build & Test coloca o jogador sozinho em uma instância de teste local, à qual nenhum segundo cliente pode se conectar. Envie o mundo e entre na mesma instância a partir de um segundo cliente. Verifique se a mensagem do HUD aparece uma vez por alteração, se um prop colocado na cena pelo segundo cliente desaparece e reaparece e se o segundo cliente continua vendo o primeiro mesmo enquanto os jogadores estão ocultos para este último. Nada disso aparece no Play Mode do Unity, pois os props, os jogadores e o HUD existem apenas no jogo.

## Tópicos relacionados [#related]

Consulte a [API do CVR](cvr-bindings.md#worldsettings) para os demais recursos da API do ChilloutVR e [Eventos](../events.md) para `OnPlayerTriggerEnter` e `OnPlayerTriggerExit`.
