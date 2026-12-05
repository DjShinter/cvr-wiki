---
title: "Parameter-Schreibzugriffe"
description: "Auf welchen Wegen sich Animator-Parameter eines Avatars zur Laufzeit schreiben lassen (OSC, AAS-Menü, Profile, Parameter-Streams, Animator-Driver, Contacts, Sensors, Lua und WASM) und welche davon synchronisieren."
tags: [avatars, animator, runtime, scripting]
source: "ABI_RC.Core.Player.PlayerSetup (Assembly-CSharp.dll)"
sourceHash: "5d923478d984"
---

Ob eine Änderung an einem Avatar-Parameter synchronisiert wird, hängt davon ab, wie der Wert geschrieben wird. Die meisten Schreibzugriffe laufen über `AvatarAnimatorManager.SetParameter`. Die Methode übergeht Kernparameter und Parameter, die von Animationskurven gesteuert werden. Auf dem Client des Spielers, der den Avatar trägt, aktualisiert sie außerdem die AAS-Nutzdaten. Beim lokalen Avatar ruft `PlayerSetup.ChangeAnimatorParam` diese Methode auf und aktualisiert zusätzlich die Menüs. Wer wie Contacts, Sensors und WASM direkt in den Unity-`Animator` schreibt, ändert den Wert nur auf dem jeweiligen Client.

## Schreibwege

| Mechanismus | Code im Spiel | Schreibzugriff | Synchronisierung |
| --- | --- | --- | --- |
| OSC `/avatar/parameters/<name>` | `ABI_RC.Systems.OSC.Modules.OSCAvatarModule` | `ChangeAnimatorParam(..., OSC)`. Akzeptiert Int-, Float- und Bool-Werte. Eine Nachricht ohne Argument schreibt `1.0`. Floats gehen auch ans Gesichtstracking (siehe [Gesichtstracking per OSC](/avatars/osc-face-tracking/)). | ja |
| AAS-Menü | `ABI_RC.Core.InteractionSystem.CVR_MenuManager` (Quick Menu), `ABI_RC.Core.InteractionSystem.ViewManager` (Main Menu) | `ChangeAnimatorParam(..., QuickMenu)` oder `ChangeAnimatorParam(..., MainMenu)`. | ja |
| Profile | `ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager` | `ApplyAdvancedSettingsFileProfile` ruft für jeden gespeicherten Wert `SetParameter` auf. | ja |
| `CVRParameterStream` | `ABI.CCK.Components.CVRParameterStreamEntry` | Das Ziel `AvatarAnimator` ruft `ChangeAnimatorParam` nur auf dem eigenen Avatar des lokalen Spielers auf. Andere Ziele schreiben in einen Unity-`Animator`, einen `CVRVariableBuffer` oder einen Wert am Spawnable. Siehe [Parameter-Streams](/avatars/parameter-streams/). | nur beim Ziel `AvatarAnimator` |
| `CVRAnimatorDriver` | `ABI.CCK.Components.CVRAnimatorDriver` | Beim Animator des lokalen Avatars läuft der Zugriff über `AvatarAnimatorManager.SetParameter`, bei allen anderen Animatoren direkt über `Animator.SetFloat`/`SetInteger`/`SetBool`. | beim lokalen Avatar |
| Contacts (`ContactAnimator`) | `NAK.Contacts.ContactAnimator` | Schreibt den Kontaktwert mit `Animator.SetFloat`, `SetInteger` oder `SetBool`. | nein |
| Sensors (`Sensor`) | `Koneko.Sensors.Sensor` | Schreibt `Distance`, `BoxDistance`, vorzeichenbehaftete Abstands- und Rotationskomponenten sowie Werte für einzelne Ziele mit `Animator.Set*`. | nein |
| Lua | `ABI_RC.API.Avatar` | `Avatar.SetParameter` verwendet beim lokalen Avatar `ChangeAnimatorParam` und bei Kopien anderer Avatare `AvatarAnimatorManager.SetParameter` (nur auf dem eigenen Client). Siehe [AvatarAPI](/lua/api/avatar-api#animator-parameters). | beim lokalen Avatar |
| WASM | Namespace `WasmScripting.Bindings.UnityEngine` | Skripte rufen die Unity-Methoden `Animator.SetBool`/`SetFloat`/`SetInteger`/`SetTrigger` an Animatoren auf, auf die sie Zugriff haben. | nein |

„Nein“ bedeutet, dass der Schreibzugriff nicht in die AAS-Nutzdaten eingeht. Bei Contacts und Sensors ist das normalerweise in Ordnung, da sie üblicherweise auf jedem Client laufen und dort ihre Werte selbst berechnen.

## Zentraler Aufruf für Parameteränderungen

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

`ParameterChangeSource` ist `Default`, `QuickMenu`, `MainMenu` oder `OSC`. Der Wert legt nur fest, welche Menüs über eine Änderung informiert werden. So bekommt ein Menü seine eigene Änderung nicht noch einmal gemeldet. Den Parameter schreibt immer `AvatarAnimatorManager.SetParameter`.

## Schreibschutz

Im Animator-Manager schreibt `SetParameter(name, value)` den Wert nur, wenn der Parameter existiert, gültig ist und nicht schreibgeschützt ist.

```csharp
if (Parameters.TryGetValue(name, out var p) && p.isValid && !p.IsReadOnly)
{
    ParameterChanged = true;
    SetParameter_Internal(p, value);
}
```

Ein Parameter ist schreibgeschützt, wenn ihn eine Animationskurve steuert oder wenn er zu den 25 [Kernparametern](/avatars/animator-parameters/) gehört. Dazu zählen inzwischen auch `Swimming`, `AFK` und `IsAnimatorEnabled`, die in älteren Builds noch beschreibbar waren. Das Spiel selbst schreibt Kernparameter über typisierte Eigenschaften von `AvatarAnimatorManager` (zum Beispiel `MovementX = 1f`). Diese Zugriffe umgehen die Prüfung.

## Was bei der Synchronisierung passiert

`AvatarAnimatorManager` überschreibt die Methoden, die Floats, Ints und Bools schreiben. Nach dem Schreibzugriff auf den Animator löst er `OnParameterChangedFloat`/`Int`/`Bool` aus. OSC versendet darüber ausgehende Werte. Auf dem Client des Spielers, der den Avatar trägt, aktualisiert der Manager außerdem den Eintrag des Parameters in den AAS-Nutzdaten und markiert ihn als geändert. Dieser Schritt entfällt bei Parametern ohne Synchronisierungsslot. Dazu zählen lokale Namen mit `#`, Trigger, Parameter außerhalb des Budgets und alle Parameter eines Avatars ohne Advanced Avatar Settings. Trigger gehen nie in die Nutzdaten ein. Wie das Layout aufgebaut ist, findest du unter [AAS-Synchronisierung und Profile](/avatars/aas-bookkeeping/).

:::note[Coming in public-nightly]
Seit Build 27075534 (2026-12-02) merkt sich das Spiel für jeden Float-, Int- und Bool-Parameter den zuletzt geschriebenen Wert. Ein erneuter Schreibzugriff mit demselben Wert wird übersprungen, ohne den aktuellen Wert im Animator zu prüfen. Das gilt, bis das Spiel den Animator selbst zurücksetzt, etwa nach einem Clip-Override. Wenn Contacts, Sensors oder ein direkter Schreibzugriff auf den `Animator` aus Lua den Wert zwischendurch ändern, kannst du ihn daher nicht über `SetParameter`, `ChangeAnimatorParam` oder einen Animator-Driver auf den zuvor geschriebenen Wert zurücksetzen. Trigger sind davon ausgenommen und lösen bei jedem Schreibzugriff aus.
:::

## Verarbeitung eingehender OSC-Werte

`OSCAvatarModule` registriert für jeden Werttyp eine eigene Warteschlange. Jede Warteschlange sucht den Parameter über den Hash seines Namens und ruft `ChangeAnimatorParam` mit `ParameterChangeSource.OSC` auf.

```csharp
_avatarFloatParamQueue = OSCJobSystem.RegisterQueue(8192, payload =>
{
    if (AvatarAnimatorManager.ParametersHash.TryGetValue(payload.NameHash, out var p))
        PlayerSetup.Instance.ChangeAnimatorParam(p.name, payload.FloatValue, PlayerSetup.ParameterChangeSource.OSC);
});
```

Bool-Werte werden als `1` oder `0` gesendet. Wenn du eingehende OSC-Schreibzugriffe in einem Mod beobachten willst, kannst du die statischen Callbacks `OnIncomingAvatarFloatOSCParameter`, `OnIncomingAvatarIntOSCParameter`, `OnIncomingAvatarBoolOSCParameter` und `OnIncomingAvatarNullOSCParameter` verwenden.
