---
title: Welteinstellungen
description: "CVR.WorldSettings: Ausblenden von Props oder anderen Spielern per Weltskript für Shows oder Ruheräume und dessen Auswirkung auf die lokale Spielersicht."
tags: [wasm, api, world]
source: "CVR.WorldSettings (Assembly-CSharp.dll)"
sourceHash: "1ab004f43061"
---

Mit `CVR.WorldSettings` kann ein Weltskript Props oder andere Spieler für den lokalen Spieler ausblenden, etwa in einem Kinosaal, während einer Vorstellung oder bei einem Rätsel, das allein gelöst werden soll. Beide Aufrufe ändern ausschließlich die Darstellung auf dem jeweiligen Client und sind nur in Weltskripten wirksam.

## API-Elemente [#members]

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

Die Klasse im CCK enthält außerdem `SetPropUsability`, `SetPenVisibility` und `SetPenUsability`. Diese Methoden sind jedoch auskommentiert und für Skripte nicht verfügbar.

In Prop- und Avatarskripten lassen sich beide Aufrufe kompilieren, bleiben aber wirkungslos. Da es weder Getter noch Ereignisse für diese Einstellungen gibt, muss der gesetzte Zustand in eigenen Feldern gespeichert werden. Wird eine Methode mit dem bereits gesetzten Wert aufgerufen, ändert sich nichts und es erscheint keine Meldung.

## Sichtbarkeit von Props [#prop-visibility]

`SetPropVisibility(false)` hat auf dem lokalen Client vier Auswirkungen. Hat der Spieler Props gespawnt, werden diese für alle Spieler gelöscht. Im HUD erscheinen die Meldung „Your props were removed“ und der Hinweis „This world hides props for you“. Die Props aller anderen Spieler werden deaktiviert, bleiben aber geladen, sodass sie sich später sofort wieder einblenden lassen. Das Spawnen von Props wird mit der Begründung „This world hides props for you“ verweigert. Props, die andere Spieler währenddessen spawnen, werden erst heruntergeladen, wenn Props wieder sichtbar sind.

`SetPropVisibility(true)` aktiviert die Props wieder und ermöglicht den Download und die Anzeige der noch ausstehenden Props. Die gelöschten Props des lokalen Spielers müssen erneut gespawnt werden.

## Sichtbarkeit von Spielern [#player-visibility]

`SetPlayerVisibility(false)` blendet auf dem lokalen Client alle anderen Spieler einschließlich ihrer Avatare und Stimmen aus. Auch später beitretende Spieler und Spieler, die den Avatar wechseln, bleiben ausgeblendet. Im HUD erscheinen „Player visibility changed by world!“ und „Other players are now hidden for you“. Mit `SetPlayerVisibility(true)` werden die Spieler wieder eingeblendet. Dabei erscheint die Meldung „Other players are now visible for you“.

Die anderen Spieler können den lokalen Spieler weiterhin sehen und hören, da die Einstellung nur auf dessen Client wirkt. Props sind davon nicht betroffen.

## Betroffene Spieler [#who-it-affects]

Ein Weltskript läuft auf jedem Client. Ein Aufruf ohne vorherige Prüfung blendet daher Props oder Spieler für alle Teilnehmer der Instanz auf ihrem jeweiligen Client aus. Soll nur ein bestimmter Spieler betroffen sein, muss die Entscheidung auf dessen Client getroffen werden, etwa beim Betreten eines Triggers durch den lokalen Spieler.

Das folgende Weltskript an einem Trigger-Collider blendet andere Spieler für den Spieler aus, der sich in der Zone aufhält, und beim Verlassen der Zone wieder ein.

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

## Verwendung ohne Skript [#without-a-script]

Die Komponente `CVRWorld` der Welt enthält zwei öffentliche Methoden mit derselben Wirkung, `SetPlayerPropVisibility(bool)` und `SetPlayerRemotePlayerVisibility(bool)`. Das Spiel erlaubt beide in UnityEvents in Welten, sodass sie sich auch ohne Code über eine Schaltfläche oder ein interaktives Objekt aufrufen lassen.

## Zurücksetzen der Einstellungen [#when-it-resets]

Beim Verlassen der Welt setzt das Spiel beide Einstellungen auf sichtbar zurück, sodass sie sich nicht auf die nächste Welt auswirken. Innerhalb der Welt bleiben die Einstellungen bis zur nächsten Änderung bestehen. Deshalb muss die Sichtbarkeit am Ende der Szene, für die sie geändert wurde, wiederhergestellt werden, auch in `OnDisable` wie im Beispiel oben.

## Testen [#testing]

Bei Build & Test läuft die Welt in einer lokalen Testinstanz, der kein zweiter Client beitreten kann. Für den Test muss die Welt hochgeladen und dieselbe Instanz mit einem zweiten Client betreten werden. Dabei ist zu prüfen, ob die HUD-Meldung einmal pro Änderung erscheint, ob ein auf dem zweiten Client gespawntes Prop verschwindet und wieder erscheint und ob der zweite Client den ersten weiterhin sieht, während dort die anderen Spieler ausgeblendet sind. Im Play Mode von Unity lässt sich dieses Verhalten nicht beobachten, da die Props, Spieler und das HUD nur im Spiel existieren.

## Verwandte Themen [#related]

Die übrige ChilloutVR-API ist unter [CVR-API](cvr-bindings.md#worldsettings) beschrieben, die Ereignisse `OnPlayerTriggerEnter` und `OnPlayerTriggerExit` unter [Ereignisse](../events.md).
