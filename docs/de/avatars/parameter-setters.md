---
title: "Schreibzugriffe auf Avatar-Parameter"
description: "Schreibzugriffe auf Animator-Parameter zur Laufzeit (OSC, AAS-Menü, Profile, Parameter-Streams, Animator-Driver, Kontakte, Sensoren, Lua und WASM) und ihre Auswirkungen auf die Synchronisierung."
tags: [avatars, animator, runtime, scripting]
source: "ABI_RC.Core.Player.PlayerSetup (Assembly-CSharp.dll)"
sourceHash: "5d923478d984"
---

Wie ein Avatar-Parameter gesetzt wird, bestimmt, ob die Änderung synchronisiert wird. Die meisten Schreibzugriffe laufen über `AvatarAnimatorManager.SetParameter`, das Kernparameter und von Animationskurven gesteuerte Parameter überspringt und auf dem Client des Avatarträgers die AAS-Nutzdaten aktualisiert. Beim lokalen Avatar ruft `PlayerSetup.ChangeAnimatorParam` diese Methode auf und aktualisiert zusätzlich die Menüs. Kontakte, Sensoren und WASM greifen direkt auf den `Animator` in Unity zu, sodass ihre Änderungen auf den jeweiligen Client beschränkt bleiben.

## Schreibzugriffe nach Quelle [#mechanisms]

| Quelle | Code im Spiel | Schreibzugriff | Synchronisierung |
| --- | --- | --- | --- |
| OSC `/avatar/parameters/<name>` | `ABI_RC.Systems.OSC.Modules.OSCAvatarModule` | Aufruf von `ChangeAnimatorParam(..., OSC)` mit einem Int-, Float- oder Bool-Wert. Fehlt das Argument, wird `1.0` gesetzt. Float-Werte werden auch für das Face-Tracking verarbeitet (siehe [Face-Tracking per OSC](/avatars/osc-face-tracking/)). | ja |
| AAS-Menü | `ABI_RC.Core.InteractionSystem.CVR_MenuManager` (Quick Menu), `ABI_RC.Core.InteractionSystem.ViewManager` (Main Menu) | `ChangeAnimatorParam(..., QuickMenu)` oder `ChangeAnimatorParam(..., MainMenu)`. | ja |
| Profile | `ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager` | Beim Anwenden eines Profils setzt `ApplyAdvancedSettingsFileProfile` jeden gespeicherten Wert über `SetParameter`. | ja |
| `CVRParameterStream` | `ABI.CCK.Components.CVRParameterStreamEntry` | Ist `AvatarAnimator` als Ziel eingestellt, wird `ChangeAnimatorParam` ausschließlich für den Avatar des lokalen Spielers aufgerufen. Bei anderen Zielen wird ein Wert in einem `Animator` von Unity, in einem `CVRVariableBuffer` oder am Spawnable gesetzt (siehe [Parameter-Streams](/avatars/parameter-streams/)). | nur beim Ziel `AvatarAnimator` |
| `CVRAnimatorDriver` | `ABI.CCK.Components.CVRAnimatorDriver` | Für den Animator des lokalen Avatars wird `AvatarAnimatorManager.SetParameter` aufgerufen. An jedem anderen Animator wird der Wert direkt über `Animator.SetFloat`/`SetInteger`/`SetBool` gesetzt. | beim lokalen Avatar |
| Kontakte (`ContactAnimator`) | `NAK.Contacts.ContactAnimator` | Der Kontaktwert wird direkt über `Animator.SetFloat`, `SetInteger` oder `SetBool` gesetzt. | nein |
| Sensoren (`Sensor`) | `Koneko.Sensors.Sensor` | `Distance`, `BoxDistance`, vorzeichenbehaftete Abstands- und Rotationskomponenten sowie die Werte für einzelne Ziele werden über `Animator.Set*` gesetzt. | nein |
| Lua | `ABI_RC.API.Avatar` | `Avatar.SetParameter` ruft beim lokalen Avatar `ChangeAnimatorParam` auf. Bei Kopien der Avatare anderer Spieler setzt `AvatarAnimatorManager.SetParameter` den Wert nur auf dem ausführenden Client (siehe [AvatarAPI](/lua/api/avatar-api#animator-parameters)). | beim lokalen Avatar |
| WASM | Namespace `WasmScripting.Bindings.UnityEngine` | An zugänglichen Animatoren können Skripte die Unity-Methoden `Animator.SetBool`/`SetFloat`/`SetInteger`/`SetTrigger` aufrufen. | nein |

Bei einem Eintrag mit „nein“ wird die Änderung nicht in die AAS-Nutzdaten übernommen. Kontakte und Sensoren benötigen diese Übertragung in der Regel nicht, da sie normalerweise auf jedem Client laufen und ihre Werte dort selbst berechnen.

## Zentraler Aufruf für Parameteränderungen [#the-central-dispatcher]

```csharp
public void ChangeAnimatorParam(string parameterName, float value,
                                ParameterChangeSource source = ParameterChangeSource.Default)
{
    AnimatorManager.SetParameter(parameterName, value);
    if (source != ParameterChangeSource.QuickMenu)
        CVR_MenuManager.Instance.SendAdvancedAvatarUpdate(parameterName, value);
    if (source != ParameterChangeSource.MainMenu)
    {
        ViewManager.Instance.OnAdvancedAvatarUpdate(parameterName, value);
        AvatarSettingsPreview.Instance.OnLocalParameterChanged(parameterName, value);
    }
}
```

Für `ParameterChangeSource` sind `Default`, `QuickMenu`, `MainMenu` und `OSC` zulässig. Die Angabe bestimmt ausschließlich, welche Menüs eine Änderungsmeldung erhalten, damit ein Menü seine eigene Änderung nicht zurückgemeldet bekommt. Der Schreibzugriff selbst läuft stets über `AvatarAnimatorManager.SetParameter`.

## Schreibschutz [#read-only-protection]

Im Animator-Manager setzt `SetParameter(name, value)` nur vorhandene und gültige Parameter, die nicht schreibgeschützt sind.

```csharp
if (Parameters.TryGetValue(name, out var p) && p.isValid && !p.IsReadOnly)
{
    ParameterChanged = true;
    SetParameter_Internal(p, value);
}
```

Der Schreibschutz gilt für alle Parameter, die von einer Animationskurve gesteuert werden oder zu den 25 [Kernparametern](/avatars/animator-parameters/) gehören. Er gilt damit auch für `Swimming`, `AFK` und `IsAnimatorEnabled`, die sich in älteren Spiel-Builds noch setzen ließen. Wenn das Spiel Kernparameter über die typisierten Eigenschaften von `AvatarAnimatorManager` setzt (etwa mit `MovementX = 1f`), greift diese Prüfung nicht.

## Aktualisierung der AAS-Nutzdaten [#sync-side-effects]

`AvatarAnimatorManager` überschreibt die Methoden zum Setzen von Float-, Int- und Bool-Werten. Nach dem Schreibzugriff auf den Animator löst er `OnParameterChangedFloat`/`Int`/`Bool` aus. Über diese Ereignisse verschickt OSC die neuen Werte. Auf dem Client des Avatarträgers aktualisiert der Manager außerdem den zugehörigen Eintrag in den AAS-Nutzdaten und markiert ihn als geändert. Das setzt voraus, dass der Parameter einen Platz im Synchronisierungslayout hat. Für lokale Parameter mit dem Präfix `#` entfällt dieser Schritt ebenso wie für Parameter, die nicht mehr ins Bitbudget passen, und für sämtliche Parameter eines Avatars ohne Advanced Avatar Settings. Trigger bleiben grundsätzlich von den Nutzdaten ausgeschlossen. Der Aufbau der Nutzdaten ist unter [AAS-Synchronisierung und Profile](/avatars/aas-bookkeeping/) beschrieben.

:::note[Vorschau in public-nightly]
Seit Build 27075534 (2026-12-02) speichert das Spiel für jeden Float-, Int- und Bool-Parameter den zuletzt gesetzten Wert. Bis das Spiel den Animator selbst zurücksetzt, etwa nach einem Clip-Override, überspringt es Zugriffe mit demselben Wert, ohne den aktuellen Wert im Animator abzufragen. Ändert sich der Wert in der Zwischenzeit durch einen Kontakt, einen Sensor oder einen direkten Schreibzugriff aus Lua auf den `Animator`, bleibt daher jeder Versuch wirkungslos, den zuvor gespeicherten Wert über `SetParameter`, `ChangeAnimatorParam` oder einen Animator-Driver erneut zu setzen. Trigger werden bei jedem Schreibzugriff ausgelöst.
:::

## Verarbeitung eingehender OSC-Werte [#osc-dispatch]

`OSCAvatarModule` registriert eine eigene Warteschlange pro Werttyp. Bei der Verarbeitung eines Eintrags wird der Parameter anhand des Namenshashs ermittelt und über `ChangeAnimatorParam` mit `ParameterChangeSource.OSC` gesetzt.

```csharp
_avatarFloatParamQueue = OSCJobSystem.RegisterQueue(8192, payload =>
{
    if (AvatarAnimatorManager.ParametersHash.TryGetValue(payload.NameHash, out var p))
        PlayerSetup.Instance.ChangeAnimatorParam(p.name, payload.FloatValue, PlayerSetup.ParameterChangeSource.OSC);
});
```

Bei der Übertragung entspricht ein Bool-Wert entweder `1` oder `0`. Mods können eingehende OSC-Schreibzugriffe über die statischen Callbacks `OnIncomingAvatarFloatOSCParameter`, `OnIncomingAvatarIntOSCParameter`, `OnIncomingAvatarBoolOSCParameter` und `OnIncomingAvatarNullOSCParameter` beobachten.
