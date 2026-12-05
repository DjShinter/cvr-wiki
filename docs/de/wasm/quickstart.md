---
title: Schnellstart
description: 'Schreib und bau dein erstes WASM-Skript für CVR und gib damit "Hello, world!" im Log aus.'
tags: [wasm, quickstart, tutorial]
sourceHash: "75bf8356393a"
---

Mit dieser Anleitung bringst du dein erstes WASM-Skript in CVR zum Laufen. Installiere das CCK-WASM-Paket, füge am Wurzelobjekt einen `CCKWasmProjectDescriptor` hinzu und schreib ein `WasmBehaviour`, das "Hello, world!" ins Log schreibt. Bau den Inhalt und lade ihn hoch. Wenn du schon einmal ein Unity-Skript geschrieben hast, dauert das weniger als fünf Minuten.

## Was du brauchst

Verwende die Unity-Version, die zum CVR CCK passt, und importiere das Paket `CVR.CCK.Wasm` in dein Projekt. Für den ersten Build brauchst du außerdem eine Internetverbindung. Die Build-Pipeline lädt das .NET 10 Preview SDK, das WASI SDK 25 und das CCK-WASM-Modul 0.0.86 nach `ChilloutVR/CVRBuildTools/` im Ordner für lokale Anwendungsdaten herunter.

## Status

WASM-Skripte laufen im Spiel bereits auf dem Branch public-scripting, der der stabilen Version folgt, und auf public-nightly. Das WASM-CCK, mit dem du sie baust, ist noch in geschlossenen Tests und nur auf Einladung verfügbar. Langfristig soll WASM das Lua-Skripting in CVR ablösen.

## Schritt 1: Skript erstellen

Wähle in Unity `Assets > Create > CVR Wasm Behavior (C#)` und nenne die Datei `HelloWorld.cs`. Unity legt sie mit dieser Vorlage an.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

In der Vorlage kommt es auf drei Stellen an.

| Teil der Vorlage | Bedeutung |
| --- | --- |
| `using WasmScripting;` | Bindet den Namensraum ein, in dem `WasmBehaviour` und die Serialisierungsattribute liegen. |
| `: WasmBehaviour` | Jedes WASM-Skript erbt von dieser Klasse und damit nur indirekt von `MonoBehaviour`. |
| `partial` | Ist Pflicht. Der Generator für die Serialisierung erzeugt beim Build einen weiteren Teil der Klasse. |

## Schritt 2: Eine Meldung ausgeben

Füge in `Start()` einen Logaufruf ein.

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

`Debug.Log(string)` ist an das Logsystem von CVR gebunden. Im Play Mode erscheint die Meldung in der Unity-Konsole, im Spiel steht sie im CVR-Log.

## Schritt 3: Skript einem GameObject hinzufügen

1. Erstelle einen Würfel in der Szene über `GameObject > 3D Object > Cube`.
2. Wähle den Würfel aus.
3. Klick im Inspector auf Add Component, such nach `HelloWorld` und füge die Komponente hinzu.

## Schritt 4: Projektdeskriptor hinzufügen

Das Wurzelobjekt deines Avatars, Props oder deiner Welt braucht einen `CCKWasmProjectDescriptor`. Nimm für den ersten Test ein Prop oder eine Welt. Im aktuellen Client lösen Avatarskripte bei jeder Zugriffsprüfung eine Ausnahme aus. Das betrifft fast alle Unity-Aufrufe (siehe [Berechtigungen](permissions.md#layer-2-the-script-context)). `Debug.Log` kommt ohne Zugriffsprüfung aus. Dieses Beispiel läuft daher auch auf einem Avatar, bei weiteren Aufrufen stößt du dort aber schnell an die Zugriffsgrenzen.

1. Wähle das Wurzelobjekt aus.
2. Wähle Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor.
3. Lass die Standardwerte stehen. Der Build-Prozessor findet deine `WasmBehaviour`-Komponenten automatisch.

Falls dein GameObject mit `HelloWorld` noch nicht unter dem Wurzelobjekt liegt, häng es dort ein.

## Schritt 5: Inhalt bauen

Bau den Inhalt wie gewohnt mit dem CCK. Wähle für ein Prop das `CVRSpawnable` aus und klick auf Upload. Bei einem Avatar oder einer Welt nimmst du den entsprechenden Upload-Button. Beim ersten Build zeigt die Unity-Konsole die Fortschrittsbalken `Installing .NET SDK` und `Installing WASI SDK` an. Diese einmalige Einrichtung dauert ein paar Minuten. Danach nutzt die Build-Pipeline den Cache und ein Build dauert nur ein paar Sekunden.

Das fertige Modul landet unter `Assets/WasmModule.wasm`. Das Wurzelobjekt erhält einen `WasmVMAnchor`, der auf die Datei verweist.

## Schritt 6: Log prüfen

Wenn du einer Instanz mit dem gebauten Inhalt beitrittst, lädt CVR das WASM-Modul und ruft `Start` auf. Im Client-Log oder beim Test im Play Mode in der Unity-Konsole sollte diese Zeile stehen.

```text
Hello, world!
```

## Zum Weiterlesen

Unter [Skripte schreiben](authoring.md) findest du den gesamten Ablauf, die Serialisierungsattribute und die Felder des Projektdeskriptors. Unter [Ereignisse](events.md) findest du weitere Einstiegspunkte (`Update`, `OnPlayerJoined`, Trigger und andere). Die Seite [Berechtigungen](permissions.md) erklärt, warum bestimmte Aufrufe Ausnahmen auslösen und wie du dein Skript innerhalb der Sandbox aufbaust.

Die [Beispiele](/wasm/examples/) führen Schritt für Schritt zu einem vollständigen Rennsystem. Unter [Performance](performance.md) erfährst du, wie dein Skript auch bei wachsendem Umfang schnell bleibt.

## Wenn etwas schiefläuft

Unter [Fehlerbehebung](troubleshooting.md) findest du Hilfe zu typischen Problemen beim Einstieg. Dazu gehören ein hängender Download beim ersten Build, `error CS0103` bei einem scheinbar importierten Typ, `WasmAccessDeniedException` und ein Skript, das sich kompilieren lässt, aber ohne Fehlermeldung wirkungslos bleibt.
