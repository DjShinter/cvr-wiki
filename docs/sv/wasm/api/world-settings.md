---
title: Världsinställningar
description: "Med CVR.WorldSettings kan ett världsskript dölja props eller fjärrspelare för den lokala spelaren."
tags: [wasm, api, world]
source: "CVR.WorldSettings (Assembly-CSharp.dll)"
sourceHash: "afa8fe9db9c4"
---

Med `CVR.WorldSettings` kan du dölja props eller andra spelare för den lokala spelaren, till exempel under ett skriptstyrt moment i en värld. De två metoderna `SetPropVisibility(bool)` och `SetPlayerVisibility(bool)` ändrar vad spelaren kan se och göra. Metoderna är bara bundna för världsskript. Anrop från propskript och avatarskript går till stubbar och får ingen effekt.

## API-signaturer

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

Stubben innehåller även de utkommenterade metoderna `SetPropUsability`, `SetPenVisibility` och `SetPenUsability`. De saknar värdbindningar och går därför inte att anropa.

## Värdbindningar

| Import (modulen `CVR`) | Ägare | Åtkomstomfång | Anrop i spelet |
| --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | Any | Any | `SpawnableManager.SetSpawnableVisibility(visible)` |
| `WorldSettings_fn_SetPlayerVisibility_1` | Any | Any | `CVRPlayerManager.Instance.SetRemotePlayerVisibility(visible)` |

`BindingManager.BindWorld` registrerar `WorldSettingsBindings` och `BindProp` hoppar över dem. Bindningarna är därför bara tillgängliga för världsskript. Se [API-referensen](index.md#world-linker-versus-prop-linker).

## Synlighet för props

```csharp
WorldSettings.SetPropVisibility(false);   // hide props, block spawning
WorldSettings.SetPropVisibility(true);    // restore
```

Enligt stubbens dokumentation kan den lokala spelaren varken spawna props eller se props som andra har spawnat så länge synligheten är avstängd. Props som redan har spawnats inaktiveras men förblir inlästa. Nedladdning och instansiering av props pausas.

Inställningen gäller per klient. Världsskriptet körs på varje klient, så om du anropar metoden utan villkor tillämpas ändringen för alla i instansen, var och en på sin egen dator.

## Synlighet för spelare

```csharp
WorldSettings.SetPlayerVisibility(false); // hide remote players and their voice
```

Enligt stubbens dokumentation kan den lokala spelaren varken se andra spelare eller använda röstchatt när synligheten är avstängd. Andra spelare kan fortfarande se den lokala spelaren. Props och pennor påverkas inte.

## Att tänka på

Båda inställningarna saknar läsmetod och händelse vid ändring. Spara därför själv vilka värden du sätter i skriptets fält.

När världen läses ur minnet återställer `WorldLoader` båda inställningarna så att props och spelare syns i nästa värld. I din värld gäller värdena tills du ändrar dem. Sätt därför tillbaka synligheten till `true` när det skriptstyrda momentet är över.

## Källa

| Typ | Roll |
| --- | --- |
| `CVR.WorldSettings` | C#-API:t och de utkommenterade metoderna. |
| `WasmScripting.WorldSettingsBindings` | Värdbindningen i CCK. |
| `WorldSettingsBindings` | Värdbindningen i spelet. |

## Relaterat

Se [CVR:s värdfunktioner](cvr-bindings.md) och [Behörigheter](../permissions.md).
