---
title: Världsinställningar
description: "CVR.WorldSettings låter världsskript dölja props eller andra spelare för den lokala spelaren."
tags: [wasm, api, world]
source: "CVR.WorldSettings (Assembly-CSharp.dll)"
sourceHash: "afa8fe9db9c4"
---

Ett världsskript kan använda `CVR.WorldSettings` för att dölja props eller andra spelare för den lokala spelaren, till exempel under ett skriptstyrt moment. Både `SetPropVisibility(bool)` och `SetPlayerVisibility(bool)` påverkar vad den lokala spelaren kan se och göra. Metoderna har bara bindningar för världsskript, så anrop från prop- och avatarskript går till stubbar och får ingen effekt.

## API-signaturer [#shape]

```csharp
namespace CVR
{
    public static class WorldSettings
    {
        public static void SetPropVisibility(bool visible);
        public static void SetPlayerVisibility(bool visible);
    }
}
```

I stubben finns även `SetPropUsability`, `SetPenVisibility` och `SetPenUsability`, men metoderna är utkommenterade och saknar värdbindningar. Därför går de inte att anropa.

## Värdbindningar [#host-bindings]

| Import i modulen `CVR` | Ägare | Åtkomstomfång | Anrop i spelet |
| --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | Any | Any | `SpawnableManager.SetSpawnableVisibility(visible)` |
| `WorldSettings_fn_SetPlayerVisibility_1` | Any | Any | `CVRPlayerManager.Instance.SetRemotePlayerVisibility(visible)` |

`BindingManager.BindWorld` registrerar `WorldSettingsBindings`, vilket `BindProp` inte gör. Därför kommer bara världsskript åt bindningarna. Skillnaden mellan världslänkaren och proplänkaren beskrivs i [API-referensen](index.md#world-linker-versus-prop-linker).

## Synlighet för props [#prop-visibility]

```csharp
WorldSettings.SetPropVisibility(false);   // hide props, block spawning
WorldSettings.SetPropVisibility(true);    // restore
```

När props döljs kan den lokala spelaren enligt stubbens dokumentation varken spawna egna props eller se dem som andra har spawnat. Redan spawnade props inaktiveras men finns kvar i minnet, samtidigt som nedladdning och instansiering av props pausas.

Varje klient har en egen inställning. Eftersom världsskriptet körs på alla klienter får ändå alla i instansen samma ändring om skriptet anropar metoden utan villkor. Ändringen sker då lokalt på varje spelares dator.

## Synlighet för spelare [#player-visibility]

```csharp
WorldSettings.SetPlayerVisibility(false); // hide remote players and their voice
```

När andra spelare döljs kan den lokala spelaren enligt stubbens dokumentation varken se dem eller kommunicera via röstchatt. De andra spelarna ser fortfarande den lokala spelaren, och inställningen påverkar varken props eller pennor.

## Lagring och återställning av värden [#notes]

Eftersom inställningarna varken har läsmetoder eller utlöser händelser när de ändras behöver skriptet spara de värden det anger i egna fält.

När världen tas ur minnet återställer `WorldLoader` synligheten för både props och spelare så att inställningarna inte följer med till nästa värld. Så länge världen är inläst gäller värdena tills skriptet ändrar dem, så skriptet behöver återställa synligheten till `true` när det skriptstyrda momentet är över.

## Källa [#source]

| Typ | Innehåll |
| --- | --- |
| `CVR.WorldSettings` | C#-API med de utkommenterade metoderna. |
| `WasmScripting.WorldSettingsBindings` | Värdbindningen i CCK. |
| `WorldSettingsBindings` | Värdbindningen i spelet. |

## Vidare läsning [#related]

Mer om bindningarna och deras åtkomstregler finns i [CVR:s värdfunktioner](cvr-bindings.md) och [Behörigheter](../permissions.md).
