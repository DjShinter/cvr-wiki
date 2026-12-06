---
title: Umschalten von Avatar-Zubehör
description: "Im aktuellen Spiel-Build lässt sich Avatar-Zubehör über einen Toggle in Advanced Settings oder über ein tragbares Prop umschalten, dessen Skript die Zubehörteile der Reihe nach aktiviert und die Auswahl für alle Spieler synchronisiert."
tags: [wasm, examples, avatar]
source: docs/examples/avatar/AccessoryToggle.cs
sourceHash: "50a9e356ae9d"
---

Im aktuellen Spiel-Build lässt sich Zubehör durch ein Skript direkt auf dem Avatar weder ein- noch ausblenden. Dieses Beispiel nutzt daher zwei andere Wege. Unter **Advanced Settings** der Komponente `CVR Avatar` lässt sich ein Toggle einrichten, der das Zubehör ohne Skript umschaltet. Das Spiel synchronisiert den Zustand. Die Skriptvariante bringt das Zubehör in einem Prop unter, das am Avatar befestigt wird. Der Spieler, der das Prop gespawnt hat, schaltet mit der Sprinttaste durch die Zubehörteile. Das Skript überträgt die Auswahl per `Reliable`, und Clients, auf denen die Kopie später geladen wird, fragen den aktuellen Zustand beim Client dieses Spielers ab.

## Einschränkungen für Skripte auf Avataren [#why-the-script-is-not-on-the-avatar]

Im aktuellen Spiel-Build scheitert das Umschalten von Zubehör per Avatarskript an drei voneinander unabhängigen Einschränkungen.

Weil dem Wurzelobjekt eines Avatars kein Besitzerkontext zugeordnet ist, lösen alle API-Elemente mit Zugriffsprüfung eine `WasmAccessDeniedException` aus. Das gilt für `GameObject.SetActive`, `Renderer.enabled` und `transform`, sodass das Skript die untergeordneten GameObjects des Avatars nicht ändern kann.

Da `WasmUtils.GetOwnerContext()` auf jedem Client `None` zurückgibt, lässt sich daran nicht erkennen, ob der lokale Spieler den Avatar trägt oder ihn nur sieht. Über den Vergleich von `Avatar.GetCurrentAvatar().GetWearer()` mit `LocalPlayer.PlayerObject` lässt sich der Avatarträger dagegen erkennen, weil beide Aufrufe ohne Zugriffsprüfung auskommen.

Nachrichten des Avatarträgers erreichen die übrigen Kopien des Avatars nicht, weil sich die Netzwerk-ID jeder VM vom Namen ihres Wurzelobjekts ableitet. Auf den anderen Clients ist der Avatar einem Spielerobjekt untergeordnet, das nach der Benutzer-ID des Avatarträgers benannt ist. Auf dessen eigenem Client liegt er unter `_PLAYERLOCAL`, weshalb die lokale Kopie eine andere ID erhält als die übrigen Kopien. Die vom Avatarträger gesendeten Nachrichtenbündel tragen diese abweichende ID und werden auf den anderen Clients entweder verworfen oder an ein Skript auf dem eigenen Avatar des Empfängers zugestellt, sofern dort eines vorhanden ist. Die anderen Clients können einander weiterhin Nachrichten zu diesem Avatar senden, da ihre Kopien dieselbe ID haben.

Die [Beispiele im Avatarkontext](index.md#current-state-on-402-preview3-wasm44) führen alle Aufrufe auf, die derzeit in einem Avatar ausgeführt werden können.

## Toggle in Advanced Settings [#without-a-script-advanced-settings-toggle]

Wenn es allein darum geht, Zubehör ein- und auszublenden, genügt ein Toggle. Auf diesem Weg lässt sich beliebig viel Zubehör ohne Code einrichten.

Zunächst wird am Wurzelobjekt des Avatars die Komponente `CVR Avatar` geöffnet. Nach dem Aufklappen von **Advanced Settings** wird ein Eintrag vom Typ **Toggle** mit einem Namen wie `Hat` angelegt. Soll der Hut zunächst ausgeblendet sein, bleibt **Default Value** deaktiviert. Unter **Autogeneration Options** wird der Hut in **GameObject Targets** aufgenommen. Nach der Einrichtung aller Zubehörteile werden die Animator-Layer und Animator-Parameter über **Create Controller** vom CCK erzeugt.

Im Spiel erscheint der Toggle unter Advanced Settings des Avatars im Quick Menu. Weil das Spiel den Parameter synchronisiert, sehen auch später beitretende Spieler denselben Zustand. Soll jeweils nur ein Zubehörteil sichtbar sein, eignet sich stattdessen ein **Dropdown**-Eintrag mit einer Option pro Teil.

## Tragbares Prop mit Skript [#with-a-script-a-wearable-accessory-prop]

Ein Skript bietet sich an, wenn das Zubehör per Taste oder Timer durchgeschaltet werden oder auf andere Spieler reagieren soll. Beim Prop lautet der Besitzerkontext auf dem Client des Spielers, der es gespawnt hat, `Self` und auf allen übrigen Clients `Other`. Zudem lässt sich `SetActive` auf jedem Client für die untergeordneten GameObjects des Props aufrufen, und alle Kopien des Props haben dieselbe Netzwerk-ID.

### Szeneneinrichtung und Prop-Hierarchie [#scene-setup-prop-hierarchy]

Die Einrichtung beginnt mit einem leeren Wurzelobjekt mit der Komponente `CVR Spawnable`. Zubehör wie Hüte, Brillen oder ein Schwanz wird als untergeordnetes GameObject angelegt und bleibt beim Upload inaktiv, da das Skript das Objekt mit dem jeweils ausgewählten Index aktiviert. Dem Wurzelobjekt wird eine `CVR Attachment` hinzugefügt, deren **Attachment Type** auf Bone und deren **Bone Type** auf Head oder den für das Zubehör vorgesehenen Knochen gesetzt wird. Mit einem Collider und einem `CVR Pickup Object` am Wurzelobjekt lässt sich das Prop greifen und am betreffenden Knochen ablegen. Zum Schluss wird die Komponente `AccessoryToggle` am Wurzelobjekt ergänzt und `accessories[]` befüllt.

Nach dem Spawnen lässt sich das Prop greifen und befestigen, indem es an den vorgesehenen Knochen gehalten wird. Anschließend folgt es dem Avatar auf allen Clients.

### Codeausschnitt [#code-highlights]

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

### Erkennung des Tastendrucks im Skript [#why-the-press-is-detected-by-hand]

Im aktuellen CCK-Modul geben `WasPressedThisFrame` und `WasReleasedThisFrame` bei jedem Wechsel des Tastenzustands true zurück. Ein kurzer Tastendruck würde daher beim Drücken und beim Loslassen jeweils zum nächsten Zubehörteil wechseln. Das Skript speichert den Zustand des vorigen Frames in `_wasDown` und reagiert nur in dem Frame, in dem die Taste gedrückt wird. Die [Besonderheiten von CVR Input](/wasm/api/cvr-input/#caveats-in-module-0086) beschreiben dieses Verhalten im Detail.

### Eingabeverarbeitung auf dem Client des Besitzers [#why-only-the-spawner-reads-input]

`CVRInput` enthält in jeder VM die Eingaben des jeweiligen lokalen Spielers. Auf einem anderen Client erfasst die VM daher den Druck auf die Sprinttaste durch den dortigen Spieler. `Update` beendet die Verarbeitung vorzeitig, wenn der Besitzerkontext von `Self` abweicht. Da dieser Kontext nur auf dem Client des Spielers gilt, der das Prop gespawnt hat, kann nur dieser Spieler das Zubehör umschalten.

### Absenderprüfung [#why-verify-the-sender]

Zwar kann jeder Client `MSG_SET_INDEX` senden, doch jede Kopie akzeptiert die Nachricht nur von `Prop.GetCurrentProp().GetSpawner()`. Damit können andere Spieler das Zubehör nicht umschalten.

### Zustandsabfrage durch später beitretende Clients [#why-viewers-ask-for-the-state]

Wenn ein Spieler später beitritt, lädt sein Client das Prop erst, nachdem der aktuelle Zustand zuletzt an alle Clients gesendet wurde. Die Kopie sendet daher `MSG_REQUEST` aus `Start` an den Client des Spielers, der das Prop gespawnt hat. Dieser antwortet nur dem anfragenden Client. Da die eigene VM des anfragenden Clients die Anfrage sendet, kann sie erst beim Empfänger eintreffen, wenn diese VM auch die Antwort empfangen kann.

## Hinweise zur Umsetzung und häufige Fehler [#tips-and-common-mistakes]

Der Besitzerkontext wird einmal in `Start` abgefragt und bestimmt, ob Eingaben verarbeitet werden. Für Nachrichten empfiehlt sich `Reliable`, da eine verlorene Änderung am Zubehör schnell auffällt und sich mit geringem Aufwand erneut senden lässt. Bei jedem Empfang von `MSG_SET_INDEX` wird der Absender geprüft und der Index vor der Verwendung auf den gültigen Bereich begrenzt. Das Attribut `[WasmSerialized]` an `activeIndex` sorgt dafür, dass die im Inspector ausgewählte Startkonfiguration zur Laufzeit übernommen wird. Da `Cycle` mit `[ExternallyVisible]` markiert ist, lässt sich die Methode auch über ein `CVR Interactable` oder eine Schaltfläche am Prop aufrufen. Wirksam ist der Aufruf nur auf dem Client des Spielers, der das Prop gespawnt hat.

Im aktuellen Spiel-Build muss das Skript auf dem Prop bleiben. Am Wurzelobjekt eines Avatars würde `SetActive` eine Ausnahme auslösen, die Prüfung des Besitzerkontexts würde stets fehlschlagen und die Nachrichten des Avatarträgers würden verworfen. Auch Objekte außerhalb des Props lassen sich wegen der Prüfung des Geltungsbereichs nicht umschalten. Um den Nachrichtenverkehr gering zu halten, sendet das Skript nur aus `Cycle` und als Antwort auf Anfragen, nie bei jedem Aufruf von `Update`. In häufig ausgeführtem Code sollte `Debug.Log` vermieden werden, da jeder Logeintrag einen Hostaufruf verursacht.

## Prüfung im Skriptvalidator [#validator]

Das Skript lässt sich im [Skriptvalidator](../../validator.mdx) mit dem Kontext **Prop** prüfen, da es keine Aufrufe verwendet, die Welten vorbehalten sind. Im Kontext **Avatar** meldet der Validator, dass `GameObject.SetActive` eine Ausnahme auslöst. Deshalb ist das Skript auf dem Prop untergebracht.

## Erweiterungen des Beispiels [#extending-it]

Für benannte Outfits lässt sich `int activeIndex` durch eine Outfit-Nummer ersetzen, die jeweils einer Gruppe untergeordneter GameObjects zugeordnet ist. Zum Umschalten per Handgeste lassen sich `CVRInput.GripLeft` und `CVRInput.GripRight` abfragen, damit `Cycle` bei einer frei wählbaren Kombination aufgerufen wird. Für einen eigenen Ton je Zubehörteil lässt sich eine `AudioSource` auf einem untergeordneten GameObject einrichten, über die das Skript den Ton in `Apply` einmal abspielt.

## Vollständiger Quellcode [#full-source]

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

## Verwandte Themen [#related]

Die [Beispiele im Avatarkontext](/wasm/examples/avatar/) führen die derzeit für Avatarskripte verfügbaren Aufrufe auf. Der [Leitfaden zum Prop-Skripting](/wasm/prop-scripting/) behandelt die Eingaben und den Besitz von Props. Das [Würfelbeispiel](/wasm/examples/prop/dice-roller/) nutzt dieselbe Synchronisierung auf Anfrage. [CVR Input](../../api/cvr-input.md) beschreibt die Regeln für Lese- und Schreibzugriffe auf Eingaben, während [Berechtigungen](../../permissions.md) das Zugriffsmodell erläutert.
