---
title: "Schrijfmogelijkheden voor avatarparameters"
description: "De mechanismen die tijdens het spelen Animator-parameters instellen, van OSC, het AAS-menu, profielen en parameterstreams tot Animator-drivers, contacten, sensoren, Lua en WASM, en de synchronisatie van hun wijzigingen."
tags: [avatars, animator, runtime, scripting]
source: "ABI_RC.Core.Player.PlayerSetup (Assembly-CSharp.dll)"
sourceHash: "28064f39525c"
---

Of een wijziging aan een avatarparameter andere spelers bereikt, hangt af van het mechanisme dat de waarde instelt. De meeste mechanismen roepen uiteindelijk `AvatarAnimatorManager.SetParameter` aan. Die methode slaat kernparameters en parameters die door een animatiecurve worden aangestuurd over en werkt op de client van de speler die de avatar draagt ook de AAS-payload bij. Voor de lokale avatar roept `PlayerSetup.ChangeAnimatorParam` die methode aan en werkt tegelijkertijd de menu's bij. Contacten, sensoren en WASM stellen waarden rechtstreeks in op de `Animator` van Unity, zodat de wijziging beperkt blijft tot de Animator op die client.

## Mechanismen [#mechanisms]

| Mechanisme | Spelcode | Aanroep en gedrag | Synchronisatie |
| --- | --- | --- | --- |
| OSC `/avatar/parameters/<name>` | `ABI_RC.Systems.OSC.Modules.OSCAvatarModule` | Het spel verwerkt ints, floats en bools via `ChangeAnimatorParam(..., OSC)`. Een bericht zonder argument stelt `1.0` in. Floats sturen ook de gezichtstracking aan (zie [Gezichtstracking via OSC](/avatars/osc-face-tracking/)). | ja |
| AAS-menu | `ABI_RC.Core.InteractionSystem.CVR_MenuManager` (Quick Menu), `ABI_RC.Core.InteractionSystem.ViewManager` (Main Menu) | `ChangeAnimatorParam(..., QuickMenu)` of `ChangeAnimatorParam(..., MainMenu)`, afhankelijk van het menu waar de wijziging vandaan komt. | ja |
| Profielen | `ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager` | Voor elke waarde in het profiel roept `ApplyAdvancedSettingsFileProfile` de methode `SetParameter` aan. | ja |
| `CVRParameterStream` | `ABI.CCK.Components.CVRParameterStreamEntry` | Met het doel `AvatarAnimator` roept de stream `ChangeAnimatorParam` alleen aan op de eigen avatar van de lokale speler. Met een ander doel stelt de stream een waarde in op een Unity-`Animator`, een `CVRVariableBuffer` of een spawnable. Zie [Parameterstreams](/avatars/parameter-streams/). | alleen voor het doel `AvatarAnimator` |
| `CVRAnimatorDriver` | `ABI.CCK.Components.CVRAnimatorDriver` | Voor de Animator van de lokale avatar gebruikt de driver `AvatarAnimatorManager.SetParameter`. Voor elke andere Animator roept de driver rechtstreeks `Animator.SetFloat`/`SetInteger`/`SetBool` aan. | op de lokale avatar |
| [State behaviour Animator Driver](/cck/state-behaviours/animator-driver) | `ABI.CCK.Components.AnimatorDriver` | Voor de hoofd-Animator van de lokale avatar roepen de taken bij het betreden en verlaten van een toestand `PlayerSetup.ChangeAnimatorParam` aan, langs dezelfde route als het menu. Op kopieën bij andere spelers en op Animators van props en werelden schrijft de driver rechtstreeks naar de Animator. | ja voor de hoofd-Animator van de lokale avatar, anders lokaal per client |
| Contacten (`ContactAnimator`) | `NAK.Contacts.ContactAnimator` | De component stelt de contactwaarde in via `Animator.SetFloat`, `SetInteger` of `SetBool`. | nee |
| Sensoren (`Sensor`) | `Koneko.Sensors.Sensor` | De component schrijft `Distance`, `BoxDistance`, afstands- en rotatiecomponenten met teken en waarden per doel naar de Animator via `Animator.Set*`. | nee |
| Lua | `ABI_RC.API.Avatar` | `Avatar.SetParameter` gebruikt `ChangeAnimatorParam` voor de lokale avatar en `AvatarAnimatorManager.SetParameter` voor kopieën van avatars van andere spelers. Wijzigingen op zulke kopieën blijven lokaal (zie [AvatarAPI](/lua/api/avatar-api#animator-parameters)). | op de lokale avatar |
| WASM | naamruimte `WasmScripting.Bindings.UnityEngine` | Voor elke Animator waartoe een script toegang heeft, kan het de Unity-methoden `Animator.SetBool`/`SetFloat`/`SetInteger`/`SetTrigger` aanroepen. | nee |

‘Nee’ in de laatste kolom geeft aan dat een wijziging buiten de AAS-payload om gaat. Voor contacten en sensoren is dat doorgaans voldoende, omdat ze normaal op alle clients draaien en elke client de waarde zelf berekent.

## Centrale afhandeling [#the-central-dispatcher]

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

Aan de hand van `ParameterChangeSource` (`Default`, `QuickMenu`, `MainMenu` of `OSC`) bepaalt de methode alleen welke menu's bericht krijgen. Zo krijgt een menu de eigen wijziging niet terug. De methode stelt de parameter zelf altijd in via `AvatarAnimatorManager.SetParameter`.

## Schrijfbeveiliging [#read-only-protection]

De Animator-manager stelt met `SetParameter(name, value)` alleen een waarde in als de parameter bestaat, geldig is en mag worden gewijzigd.

```csharp
if (Parameters.TryGetValue(name, out var p) && p.isValid && !p.IsReadOnly)
{
    ParameterChanged = true;
    SetParameter_Internal(p, value);
}
```

Een parameter is alleen-lezen als die door een animatiecurve wordt aangestuurd of tot de 25 [kernparameters](/avatars/animator-parameters/) behoort. Daar vallen nu ook `Swimming`, `AFK` en `IsAnimatorEnabled` onder, die in oudere builds nog schrijfbaar waren. Het spel stelt kernparameters in via getypeerde eigenschappen op `AvatarAnimatorManager` (bijvoorbeeld `MovementX = 1f`), waarvoor deze controle niet geldt.

## Bijwerking van de synchronisatiepayload [#sync-side-effects]

`AvatarAnimatorManager` overschrijft de schrijfmethoden voor floats, ints en bools. Na het instellen van een waarde op de Animator activeert de manager `OnParameterChangedFloat`/`Int`/`Bool`. OSC gebruikt deze gebeurtenissen om uitgaande waarden te versturen. Op de client van de speler die de avatar draagt, werkt de manager ook het bijbehorende synchronisatieslot in de AAS-payload bij en markeert het als gewijzigd. Die stap vervalt voor parameters zonder synchronisatieslot. Dat geldt voor lokale parameters met een naam die begint met `#`, triggers, parameters die buiten het budget vallen en alle parameters op avatars waarvoor Advanced Avatar Settings zijn uitgeschakeld. Triggers komen nooit in de payload terecht. De pagina [Synchronisatie en opslag met AAS](/avatars/aas-bookkeeping/) beschrijft hoe de payload is ingedeeld.

## Herhaalde parameterwaarden [#repeated-values-are-skipped]

Het spel onthoudt welke float-, int- of boolwaarde het als laatste naar elke parameter heeft geschreven. Tot het spel zelf de Animator opnieuw initialiseert, bijvoorbeeld na een clipoverride, slaat het een volgende schrijfactie met dezelfde waarde over zonder de huidige waarde in de Animator te controleren. Zo’n overgeslagen schrijfactie geeft geen wijzigingsgebeurtenis en werkt de AAS-payload niet bij. Als een contact, sensor of Lua-setter van `Animator` de Animator tussentijds wijzigt, heeft het opnieuw schrijven van de eerdere waarde via `SetParameter`, `ChangeAnimatorParam` of een Animator-driver dus geen effect. Triggers vormen een uitzondering en worden bij elke schrijfactie geactiveerd. Vóór 2026.4.0 bereikte elke schrijfactie de Animator.

## Afhandeling van OSC [#osc-dispatch]

`OSCAvatarModule` registreert per waardetype een wachtrij. Bij het verwerken van de wachtrij zoekt het spel de parameter op aan de hand van de hash van de naam en roept het `ChangeAnimatorParam` aan met `ParameterChangeSource.OSC`.

```csharp
_avatarFloatParamQueue = OSCJobSystem.RegisterQueue(8192, payload =>
{
    if (AvatarAnimatorManager.ParametersHash.TryGetValue(payload.NameHash, out var p))
        PlayerSetup.Instance.ChangeAnimatorParam(p.name, payload.FloatValue, PlayerSetup.ParameterChangeSource.OSC);
});
```

Boolwaarden worden als `1` of `0` verzonden. Voor mods die inkomende OSC-wijzigingen volgen, zijn de statische callbacks `OnIncomingAvatarFloatOSCParameter`, `OnIncomingAvatarIntOSCParameter`, `OnIncomingAvatarBoolOSCParameter` en `OnIncomingAvatarNullOSCParameter` beschikbaar.
