---
title: "Parameters schrijven"
description: "Alle manieren om tijdens het uitvoeren Animator-parameters van avatars te schrijven (OSC, het AAS-menu, profielen, parameterstreams, Animator-drivers, contacten, sensoren, Lua en WASM) en welke daarvan synchroniseren."
tags: [avatars, animator, runtime, scripting]
source: "ABI_RC.Core.Player.PlayerSetup (Assembly-CSharp.dll)"
sourceHash: "5d923478d984"
---

Je kunt avatarparameters op verschillende manieren schrijven. Of een wijziging synchroniseert, hangt af van het mechanisme dat je gebruikt. De meeste komen uit bij `AvatarAnimatorManager.SetParameter`, dat kernparameters en parameters met een animatiecurve overslaat en op de client van de speler die de avatar draagt de AAS-payload bijwerkt. Voor de lokale avatar roept `PlayerSetup.ChangeAnimatorParam` die methode aan en werkt het ook de menu's bij. Contacten, sensoren en WASM roepen Unity's `Animator` rechtstreeks aan en wijzigen alleen de lokale Animator.

## Mechanismen

| Mechanisme | Spelcode | Aanroep en gedrag | Synchroniseert? |
| --- | --- | --- | --- |
| OSC `/avatar/parameters/<name>` | `ABI_RC.Systems.OSC.Modules.OSCAvatarModule` | `ChangeAnimatorParam(..., OSC)`. Accepteert waarden van het type int, float en bool. Een bericht zonder argument schrijft `1.0`. Floats worden ook gebruikt voor gezichtstracking, zie [Gezichtstracking via OSC](/avatars/osc-face-tracking/). | ja |
| AAS-menu | `ABI_RC.Core.InteractionSystem.CVR_MenuManager` (Quick Menu), `ABI_RC.Core.InteractionSystem.ViewManager` (Main Menu) | `ChangeAnimatorParam(..., QuickMenu)` of `ChangeAnimatorParam(..., MainMenu)`. | ja |
| Profielen | `ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager` | `ApplyAdvancedSettingsFileProfile` roept `SetParameter` aan voor elke opgeslagen waarde. | ja |
| `CVRParameterStream` | `ABI.CCK.Components.CVRParameterStreamEntry` | Het doel `AvatarAnimator` roept `ChangeAnimatorParam` alleen aan op de lokale avatar. Andere doelen schrijven naar een Unity-`Animator` of `CVRVariableBuffer`, of schrijven een waarde op een spawnable. Zie [Parameterstreams](/avatars/parameter-streams/). | alleen voor het doel `AvatarAnimator` |
| `CVRAnimatorDriver` | `ABI.CCK.Components.CVRAnimatorDriver` | Op de Animator van de lokale avatar roept de driver `AvatarAnimatorManager.SetParameter` aan. Op elke andere Animator roept hij rechtstreeks `Animator.SetFloat`/`SetInteger`/`SetBool` aan. | op de lokale avatar |
| Contacten (`ContactAnimator`) | `NAK.Contacts.ContactAnimator` | Schrijft de contactwaarde met `Animator.SetFloat`, `SetInteger` of `SetBool`. | nee |
| Sensoren (`Sensor`) | `Koneko.Sensors.Sensor` | Schrijft `Distance`, `BoxDistance`, afstands- en rotatiecomponenten met teken en waarden per doel met `Animator.Set*`. | nee |
| Lua | `ABI_RC.API.Avatar` | `Avatar.SetParameter` gebruikt `ChangeAnimatorParam` op de lokale avatar en `AvatarAnimatorManager.SetParameter` op kopieën van avatars van andere spelers (alleen lokaal). Zie [AvatarAPI](/lua/api/avatar-api#animator-parameters). | op de lokale avatar |
| WASM | naamruimte `WasmScripting.Bindings.UnityEngine` | Scripts roepen in Unity `Animator.SetBool`/`SetFloat`/`SetInteger`/`SetTrigger` aan op Animators waar ze toegang toe hebben. | nee |

Bij 'nee' gaat de wijziging niet via de AAS-payload. Voor contacten en sensoren werkt dat meestal prima, omdat ze normaal op elke client draaien en elke client zijn eigen waarde berekent.

## Centrale afhandeling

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

`ParameterChangeSource` is `Default`, `QuickMenu`, `MainMenu` of `OSC`. De bron bepaalt alleen welke menu's een melding krijgen. Zo krijgt een menu zijn eigen wijziging niet teruggestuurd. De parameter zelf wordt altijd geschreven via `AvatarAnimatorManager.SetParameter`.

## Bescherming van alleen-lezen parameters

Op de Animator-manager schrijft `SetParameter(name, value)` alleen als de parameter bestaat, geldig is en geschreven mag worden.

```csharp
if (Parameters.TryGetValue(name, out var p) && p.isValid && !p.IsReadOnly)
{
    ParameterChanged = true;
    SetParameter_Internal(p, value);
}
```

Een parameter is alleen-lezen als een animatiecurve hem aanstuurt of als het een van de 25 [kernparameters](/avatars/animator-parameters/) is. Daar horen nu ook `Swimming`, `AFK` en `IsAnimatorEnabled` bij. In oudere builds kon je deze parameters nog schrijven. Het spel schrijft kernparameters via getypeerde eigenschappen op `AvatarAnimatorManager` (bijvoorbeeld `MovementX = 1f`). Die omzeilen deze controle.

## Wat er bij synchronisatie gebeurt

`AvatarAnimatorManager` overschrijft de schrijfmethoden voor floats, ints en bools. Na het schrijven naar de Animator roept de manager `OnParameterChangedFloat`/`Int`/`Bool` aan, waarmee OSC uitgaande waarden verstuurt. Op de client van de speler die de avatar draagt, werkt de manager ook het slot van de parameter in de AAS-payload bij en markeert het als gewijzigd. Parameters die geen synchronisatieslot hebben, slaan die stap over. Dat geldt voor lokale namen met `#`, triggers, parameters buiten het budget en alle parameters op een avatar zonder Advanced Avatar Settings. Triggers komen nooit in de payload. Zie [Synchronisatie en opslag met AAS](/avatars/aas-bookkeeping/) voor de indeling.

:::note[Coming in public-nightly]
Sinds build 27075534 (2026-12-02) onthoudt het spel per parameter de laatste float-, int- of boolwaarde die het zelf heeft geschreven. Schrijf je diezelfde waarde opnieuw, dan slaat het spel de wijziging over zonder te kijken welke waarde nu in de Animator staat. Dit geldt totdat het spel zelf de Animator opnieuw instelt, bijvoorbeeld na een clipoverride. Als contacten, sensoren of een Lua-setter op de `Animator` de waarde intussen hebben aangepast, heeft het dus geen effect om de eerdere waarde nogmaals te schrijven via `SetParameter`, `ChangeAnimatorParam` of een Animator-driver. Triggers worden bij elke schrijfactie geactiveerd.
:::

## Afhandeling van OSC

`OSCAvatarModule` registreert één wachtrij per type waarde. Elke wachtrij zoekt de parameter op aan de hand van de hash van de naam en roept `ChangeAnimatorParam` aan met `ParameterChangeSource.OSC`.

```csharp
_avatarFloatParamQueue = OSCJobSystem.RegisterQueue(8192, payload =>
{
    if (AvatarAnimatorManager.ParametersHash.TryGetValue(payload.NameHash, out var p))
        PlayerSetup.Instance.ChangeAnimatorParam(p.name, payload.FloatValue, PlayerSetup.ParameterChangeSource.OSC);
});
```

Bools worden verstuurd als `1` of `0`. Wil je in een mod inkomende OSC-wijzigingen volgen, gebruik dan de statische callbacks `OnIncomingAvatarFloatOSCParameter`, `OnIncomingAvatarIntOSCParameter`, `OnIncomingAvatarBoolOSCParameter` en `OnIncomingAvatarNullOSCParameter`.
