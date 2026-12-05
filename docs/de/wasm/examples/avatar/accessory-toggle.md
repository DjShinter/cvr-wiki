---
title: "Avatar: Zubehör umschalten"
description: "Im aktuellen Spielbuild kannst du Avatar-Zubehör auf zwei Arten umschalten. Verwende einen Toggle in den Advanced Settings oder ein tragbares Prop mit einem Skript, das durch das Zubehör schaltet und die Auswahl für alle synchronisiert."
tags: [wasm, examples, avatar]
source: docs/examples/avatar/AccessoryToggle.cs
sourceHash: "50a9e356ae9d"
---

Ein Skript auf dem Avatar selbst kann im aktuellen Spielbuild keine Objekte ein- oder ausblenden. Dieses Beispiel zeigt zwei Wege, die funktionieren. Ohne Code schaltet ein Toggle in den Advanced Settings der Komponente `CVR Avatar` das Zubehör um, und das Spiel synchronisiert den Zustand. Mit Code steckt das Zubehör in einem Prop, das du am Avatar befestigst. Wer das Prop gespawnt hat, schaltet mit der Sprinttaste durch das Zubehör. Die Auswahl wird per `Reliable` übertragen. Lädt ein anderer Client das Prop später, fragt er den aktuellen Zustand beim Spieler ab, der das Prop gespawnt hat.

## Warum das Skript auf einem Prop sitzt

Im aktuellen Spielbuild gibt es drei Einschränkungen, die ein Skript direkt auf dem Avatar am Umschalten hindern. Jede davon würde für sich allein ausreichen.

Erstens erhält das Wurzelobjekt des Avatars keinen Besitzerkontext. Deshalb löst jeder Member mit Zugriffsprüfung eine `WasmAccessDeniedException` aus. Die Prüfung gilt für `GameObject.SetActive`, `Renderer.enabled` und `transform`. Das Skript kann daher die eigenen Kindobjekte nicht ändern.

Zweitens liefert `WasmUtils.GetOwnerContext()` auf jedem Client `None`. Das Skript kann darüber also nicht erkennen, wer den Avatar trägt und wer ihn nur sieht. Du kannst aber `Avatar.GetCurrentAvatar().GetWearer()` mit `LocalPlayer.PlayerObject` vergleichen, da beide Aufrufe ohne Zugriffsprüfung auskommen.

Drittens erreichen die Nachrichten des Trägers die anderen Kopien des Avatars nicht. Jede VM erhält eine Netzwerk-ID aus dem Namen ihres Wurzelobjekts. Auf den anderen Clients liegt dein Avatar unter einem Spielerobjekt, das nach deiner Benutzer-ID benannt ist. Auf deinem Client liegt er unter `_PLAYERLOCAL`. Dadurch hat deine Kopie eine andere ID als die Kopien der anderen Spieler. Die vom Träger gesendeten Nachrichtenpakete tragen diese ID. Andere Clients verwerfen sie, oder sie landen beim Skript auf dem eigenen Avatar des Empfängers, falls dieser eines hat. Clients, die den Avatar nur sehen, können sich gegenseitig erreichen, da ihre Kopien dieselbe ID haben.

Unter [Beispiele im Avatarkontext](index.md#current-state-on-402-preview3-wasm44) findest du alle Aufrufe, die auf einem Avatar funktionieren.

## Ohne Skript mit einem Toggle in den Advanced Settings

Wenn du Objekte einfach ein- und ausblenden willst, reicht ein Toggle. Das funktioniert für beliebig viele Zubehörteile und braucht keinen Code.

Wähle das Wurzelobjekt des Avatars aus und öffne die Komponente `CVR Avatar`. Klappe **Advanced Settings** auf und füge einen Eintrag hinzu. Wähle **Toggle** als Typ und gib dem Eintrag einen Namen wie `Hat`. Lass **Default Value** ausgeschaltet, wenn der Hut anfangs ausgeblendet sein soll. Füge den Hut unter **Autogeneration Options** zu **GameObject Targets** hinzu. Wiederhole das für jedes Zubehörteil und klicke dann auf **Create Controller**, damit das CCK die Animator-Layer und Animator-Parameter erstellt.

Im Spiel findest du den Toggle im Quick Menu unter den Advanced Settings des Avatars. Das Spiel synchronisiert den Parameter, sodass alle denselben Zustand sehen, auch Spieler, die später beitreten. Soll immer nur ein Zubehörteil sichtbar sein, verwende einen **Dropdown**-Eintrag mit einer Option pro Teil.

## Mit Skript auf einem tragbaren Prop

Ein Skript bietet sich an, wenn du das Zubehör per Taste oder Timer durchschalten oder auf andere Spieler reagieren willst. Ein Prop erhält auf dem Client des Spielers, der es gespawnt hat, den Besitzerkontext `Self` und auf den übrigen Clients `Other`. `SetActive` funktioniert auf jedem Client für die eigenen Kindobjekte des Props, und alle Kopien teilen sich dieselbe Netzwerk-ID.

### Szene einrichten (Prop-Hierarchie)

Erstelle ein leeres Wurzelobjekt mit einer Komponente `CVR Spawnable` und hänge das Zubehör als Kindobjekte darunter, etwa Hüte, Brillen oder einen Schwanz. Lass sie beim Upload inaktiv. Das Skript aktiviert das Objekt am ausgewählten Index. Füge dem Wurzelobjekt ein `CVR Attachment` hinzu. Setze **Attachment Type** auf Bone und **Bone Type** auf Head oder auf den Knochen, an den das Zubehör gehört. Gib dem Wurzelobjekt einen Collider und ein `CVR Pickup Object`, damit du es greifen und am Knochen ablegen kannst. Füge dem Wurzelobjekt dann die Komponente `AccessoryToggle` hinzu und fülle `accessories[]`.

Sobald du das Prop gespawnt hast, greif es und halte es an den Knochen, um es zu befestigen. Danach folgt es deinem Avatar auf allen Clients.

### Ausschnitt aus dem Code

```csharp
void Update()
{
    if (!_isSpawner) return;
    // Detect the press from this frame and the last, see the note below.
    bool down = CVRInput.GetButtonDown(CVRButton.Sprint);
    if (down && !_wasDown) Cycle();
    _wasDown = down;
}

private void HandleMessage(Player sender, Span<byte> message)
{
    if (message.Length < 1 || sender == null) return;
    var r = new BufferReader(message);
    r.Read(out byte tag);
    if (tag == MSG_REQUEST)
    {
        if (_isSpawner) SendIndex(activeIndex, new short[] { sender.GetNetworkId() });
        return;
    }
    if (tag != MSG_SET_INDEX) return;
    Player spawner = GetSpawner();
    if (spawner == null || sender != spawner) return;
    r.Read(out int idx);
    Apply(idx);
}
```

### Warum das Skript den Tastendruck selbst erkennt

Im aktuellen CCK-Modul liefern `WasPressedThisFrame` und `WasReleasedThisFrame` bei jedem Wechsel des Tastenzustands beide den Wert true, also beim Drücken und noch einmal beim Loslassen. Ein kurzer Tastendruck würde deshalb zweimal weiterschalten. Das Skript speichert den Zustand aus dem letzten Frame in `_wasDown` und reagiert nur im Frame, in dem du die Taste drückst. Mehr dazu findest du unter [Einschränkungen der CVR-Eingabe](/wasm/api/cvr-input/#caveats-in-module-0086).

### Warum nur der Spieler, der das Prop gespawnt hat, es steuert

In jeder VM liefert `CVRInput` die Eingaben des lokalen Spielers. Drückt ein anderer Spieler auf seinem Client die Sprinttaste, sieht seine VM also dessen Tastendruck. `Update` bricht ab, wenn der Besitzerkontext von `Self` abweicht. Nur der Client des Spielers, der das Prop gespawnt hat, hat diesen Kontext. So behältst du die Kontrolle über dein Zubehör.

### Warum das Skript den Absender prüft

Jeder Client kann `MSG_SET_INDEX` senden. Jede Kopie akzeptiert die Nachricht nur von `Prop.GetCurrentProp().GetSpawner()`. So können andere Spieler dein Zubehör nicht umschalten.

### Warum andere Clients den Zustand abfragen

Wer später beitritt, lädt das Prop erst nach deiner letzten Nachricht und hat sie verpasst. Die Kopie auf diesem Client sendet deshalb `MSG_REQUEST` an den Spieler, der das Prop gespawnt hat. Sie schickt die Anfrage direkt aus `Start`. Dessen Client antwortet nur dem anfragenden Spieler. Wenn die Anfrage beim Empfänger ankommt, läuft die VM des anfragenden Spielers bereits und kann die Antwort verarbeiten.

## Tipps und häufige Fehler

Lies den Besitzerkontext einmal in `Start` und verarbeite Eingaben nur im passenden Kontext. Sende per `Reliable`, denn eine verpasste Änderung am Zubehör fällt schnell auf, und sie erneut zu senden kostet wenig. Prüfe bei jeder Nachricht vom Typ `MSG_SET_INDEX` den Absender und begrenze den Index vor der Verwendung auf den gültigen Bereich. `[WasmSerialized]` auf `activeIndex` übernimmt die Startauswahl aus dem Inspector in die Laufzeit. `Cycle` ist mit `[ExternallyVisible]` markiert. Ein `CVR Interactable` oder ein UI-Button am Prop kann die Methode daher ebenfalls aufrufen. Wirksam ist nur der Aufruf auf dem Client des Spielers, der das Prop gespawnt hat.

Lass das Skript im aktuellen Spielbuild auf dem Prop. Auf dem Avatar-Wurzelobjekt löst `SetActive` eine Ausnahme aus, die Prüfung des Besitzerkontexts schlägt fehl und die Nachrichten des Trägers werden verworfen. Die Prüfung des Geltungsbereichs blockiert auch das Umschalten von Objekten außerhalb des Props. Sende sparsam. Das Skript sendet nur aus `Cycle` und als Antwort auf eine Anfrage, nie bei jedem `Update`. Vermeide `Debug.Log` in häufig ausgeführtem Code, weil jede Logausgabe einen Hostaufruf auslöst.

## Validator

Füge das Skript in den [Validator](../../validator.mdx) ein und wähle den Kontext **Prop**. Das Skript braucht keine Aufrufe, die Welten vorbehalten sind. Wechselst du zu **Avatar**, meldet der Validator, dass `GameObject.SetActive` eine Ausnahme auslöst. Deshalb läuft das Skript auf einem Prop.

## Das Beispiel erweitern

Für Outfits mit eigenen Namen kannst du `int activeIndex` durch eine Outfit-Nummer ersetzen, die jeweils eine Gruppe von Kindobjekten auswählt. Wenn du per Handgeste umschalten willst, lies `CVRInput.GripLeft` und `CVRInput.GripRight` und ruf `Cycle` bei einer Kombination deiner Wahl auf. Soll jedes Zubehörteil einen eigenen Ton haben, verwende ein Kindobjekt mit `AudioSource` und spiele den Ton in `Apply` einmalig ab.

## Vollständiger Quellcode

```csharp
using System;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class AccessoryToggle : WasmBehaviour
{
    public GameObject[] accessories;

    [WasmSerialized] private int activeIndex = -1;

    private const byte MSG_SET_INDEX = 1;
    private const byte MSG_REQUEST = 2;

    private bool _isSpawner;
    private bool _wasDown;

    void Start()
    {
        // Self on the spawner's client, Other on every viewer.
        _isSpawner = WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
        Networking.OnReceiveMessage += HandleMessage;
        Apply(activeIndex);
        // A viewer whose copy of the prop just loaded asks the spawner for the current accessory.
        if (!_isSpawner) RequestState();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    void Update()
    {
        if (!_isSpawner) return;
        // WasPressedThisFrame also fires on release in the current module, so detect the press here.
        bool down = CVRInput.GetButtonDown(CVRButton.Sprint);
        if (down && !_wasDown) Cycle();
        _wasDown = down;
    }

    [ExternallyVisible]
    public void Cycle()
    {
        if (!_isSpawner || accessories == null || accessories.Length == 0) return;
        int next = activeIndex + 1;
        if (next >= accessories.Length) next = -1; // -1 means nothing is shown
        Apply(next);
        SendIndex(next, null);
    }

    private void Apply(int idx)
    {
        if (accessories == null) return;
        if (idx < -1 || idx >= accessories.Length) return;
        activeIndex = idx;
        for (int i = 0; i < accessories.Length; i++)
        {
            if (accessories[i] != null) accessories[i].SetActive(i == idx);
        }
    }

    private void SendIndex(int idx, short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MSG_SET_INDEX);
        w.Write(idx);
        Networking.SendMessage(w, targets, SendType.Reliable);
    }

    private void RequestState()
    {
        Player spawner = GetSpawner();
        if (spawner == null) return;
        using var w = new BufferWriter(4);
        w.Write(MSG_REQUEST);
        Networking.SendMessage(w, new short[] { spawner.GetNetworkId() }, SendType.Reliable);
    }

    private void HandleMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1 || sender == null) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);

        if (tag == MSG_REQUEST)
        {
            // Only the spawner answers, and only to the player who asked.
            if (_isSpawner) SendIndex(activeIndex, new short[] { sender.GetNetworkId() });
            return;
        }

        if (tag != MSG_SET_INDEX) return;

        // Accept changes only from the prop's spawner.
        Player spawner = GetSpawner();
        if (spawner == null || sender != spawner) return;

        r.Read(out int idx);
        Apply(idx);
    }

    private static Player GetSpawner()
    {
        Prop current = Prop.GetCurrentProp();
        return current != null ? current.GetSpawner() : null;
    }
}
```

## Siehe auch

Unter [Beispiele im Avatarkontext](/wasm/examples/avatar/) steht, was Avatarskripte derzeit aufrufen können. Im [Leitfaden zum Prop-Skripting](/wasm/prop-scripting/) findest du die Regeln für Eingaben und Besitz. Das [Würfelbeispiel](/wasm/examples/prop/dice-roller/) synchronisiert den Zustand ebenfalls auf Anfrage. Unter [CVR-Eingabe](../../api/cvr-input.md) stehen die Regeln zum Lesen und Schreiben von Eingaben. Unter [Berechtigungen](../../permissions.md) findest du das Zugriffsmodell.
