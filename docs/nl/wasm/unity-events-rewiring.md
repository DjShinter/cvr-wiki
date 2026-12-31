---
title: Scriptaanroepen vanuit UnityEvents
description: "ChilloutVR WASM-methoden aanroepen via UI Button, Toggle, Slider, CVR Interactable of een andere UnityEvent: ondersteunde argumenttypen en foutopsporing."
tags: [wasm, unity-events]
source: "WasmScripting.ExternallyVisibleAttribute (Assembly-CSharp.dll)"
sourceHash: "817bbde9f529"
---

In een wereld of prop is een UI-component zoals een `Button`, `Toggle`, `Slider`, `Dropdown` of invoerveld, een CVR Interactable of een andere component met een UnityEvent via de Inspector aan een scriptmethode te koppelen. Dit werkt zoals bij gewone Unity-scripts. De methode moet `public` zijn, het attribuut `[ExternallyVisible]` hebben en geen argument of één argument van het type `int`, `float`, `string`, `bool` of `UnityEngine.Object` accepteren. Animatiegebeurtenissen kunnen de methode niet rechtstreeks aanroepen (zie [Bronnen van aanroepen](#where-the-call-can-come-from)).

## Configuratie [#setting-it-up]

1. Schrijf een `public` methode zonder parameter of met één parameter van een ondersteund type en voeg het attribuut `[ExternallyVisible]` toe.
2. Selecteer de component met de gebeurtenis, bijvoorbeeld de `Button`, en klik op + onder de gebeurtenis (On Click).
3. Sleep het GameObject met het script naar het objectveld en selecteer vervolgens het script en de methode in de functielijst. Selecteer bij een methode met een parameter het item onder Dynamic om de waarde van de component te ontvangen (de schuifwaarde, de schakelstand of de tekst), of het item onder Static om een vaste waarde in te voeren.
4. Bouw de content. De CCK leidt elke aanroep tijdens de build om naar het script en schrijft per aanroep één logregel met `[RewireUnityEvents]` in de Unity Console.

```csharp
using UnityEngine;
using WasmScripting;

public partial class Panel : WasmBehaviour
{
    [ExternallyVisible] public void OnButtonClicked()               { Debug.Log("[Panel] clicked"); }
    [ExternallyVisible] public void OnToggled(bool on)              { Debug.Log("[Panel] toggle " + on); }
    [ExternallyVisible] public void OnSliderChanged(float value)    { Debug.Log("[Panel] slider " + value); }
    [ExternallyVisible] public void OnCountSet(int count)           { Debug.Log("[Panel] count " + count); }
    [ExternallyVisible] public void OnNameEntered(string text)      { Debug.Log("[Panel] name " + text); }
    [ExternallyVisible] public void OnObjectPicked(GameObject item) { Debug.Log("[Panel] picked " + item.name); }
}
```

## Verplicht attribuut `[ExternallyVisible]` [#externallyvisible-is-required]

Het spel roept de methode op naam aan en kan daarbij alleen methoden vinden die het attribuut `[ExternallyVisible]` hebben. Zonder het attribuut verschijnt er geen enkele melding. De Inspector toont de methode, de build slaagt en tijdens het uitvoeren heeft de aanroep geen effect. Het attribuut werkt ook op private methoden, maar de functielijst van Unity biedt alleen openbare methoden aan. Maak de methode daarom `public`.

Geef elke methode die op deze manier wordt aangeroepen een unieke naam. De module kent per naam alleen de methode die als eerste in de klasse is gedeclareerd. Andere overloads worden dus nooit aangeroepen. Een koppeling naar een naam met meerdere overloads kan bij een dynamische waarde tot een buildfout leiden.

Methoden die het spel automatisch aanroept, hebben het attribuut niet nodig. Dit geldt voor Unity- en spelgebeurtenissen zoals `Update` en `OnPlayerJoined`, methoden die als callback voor `Networking.OnReceiveMessage` zijn geregistreerd en aanroepen tussen eigen scripts.

## Argumenttypen [#argument-types]

| Parametertype | Vaste waarde uit de Inspector | Dynamische waarde van de gebeurtenis |
| --- | --- | --- |
| Geen | Ja | Niet van toepassing |
| `int` | Ja | Ja, bijvoorbeeld van `Dropdown.onValueChanged` |
| `float` | Ja | Ja, bijvoorbeeld van `Slider.onValueChanged` |
| `string` | Ja, behalve een lege string | Ja, behalve een lege string |
| `bool` | Ja | Ja, bijvoorbeeld van `Toggle.onValueChanged` |
| `UnityEngine.Object` of een subklasse, zoals `GameObject`, `Transform` of `Material` | Ja, behalve None | Ja, behalve None |
| Andere typen, zoals `Vector2` van `ScrollRect.onValueChanged` | Niet beschikbaar in Unity | Nee |

In drie gevallen mislukt de aanroep tijdens het uitvoeren, met een foutmelding in het logbestand van het spel en zonder dat de methode wordt aangeroepen. Een lege string, ingevoerd als vaste waarde of verstuurd vanuit een leeggemaakt invoerveld, leidt tot een `ArgumentNullException`. Een objectargument met de waarde None leidt tot een `NullReferenceException`. Een dynamische waarde van een niet-ondersteund type gaat tijdens de build verloren. Het spel probeert daardoor de methode zonder argument aan te roepen en de aanroep leidt tot een `IndexOutOfRangeException` voordat de methode wordt uitgevoerd. Gebruik voor zulke gebeurtenissen een methode zonder parameter en lees de waarde rechtstreeks uit de component.

Een UnityEvent kan naast het aanroepen van scriptmethoden ook het script aan- en uitzetten via het selectievakje `enabled`. De build schakelt overgeërfde aanroepen uit die in het spel geen functie hebben, namelijk `SendMessage`, `SendMessageUpwards`, `BroadcastMessage`, `CancelInvoke`, `StopCoroutine` en `StopAllCoroutines`.

## Bronnen van aanroepen [#where-the-call-can-come-from]

| Bron | Koppeling |
| --- | --- |
| UI-componenten (`Button`, `Toggle`, `Slider`, `Scrollbar`, `Dropdown`, invoervelden) in werelden en props | Via de gebeurtenis in de Inspector, zoals hierboven beschreven. Avatars kunnen deze componenten niet gebruiken, want het spel verwijdert bij het laden alle UI-objecten van een avatar. |
| CVR Interactable in werelden en props | Voeg een actie met de bewerking Method Call toe en koppel de methode aan de gebeurtenis ervan. |
| Animatiegebeurtenissen in werelden en props | Alleen indirect. Bij het laden van content verwijdert het spel alle animatiegebeurtenissen waarvan de functie niet voorkomt op een korte lijst met CVR-componentfuncties. Een animatiegebeurtenis die rechtstreeks de naam van een scriptmethode opgeeft, wordt daardoor nooit uitgevoerd. Gebruik de eigen trigger van CVR Interactable. Geef de functie van de animatiegebeurtenis de naam `CustomTrigger`, plaats een CVR Interactable op hetzelfde GameObject als de `Animator` en voeg een On Custom Trigger-actie toe met een Method Call die de scriptmethode aanroept. |
| Andere componenten van de content | Elke UnityEvent op een component die het spel voor het betreffende contenttype behoudt. [Toegestane componenten](/cck/allowed-components) vermeldt welke componenten en aanroepen van gebeurtenissen per contenttype behouden blijven. |

## Client waarop de methode wordt uitgevoerd [#which-client-runs-the-method]

Een UnityEvent wordt uitgevoerd op de client waarop de gebeurtenis optreedt. Die client stuurt niets naar andere clients. Bij een klik op de UI wordt de methode alleen uitgevoerd voor de speler die klikt. Verstuur daarom een netwerkbericht en reageer erop op elke client als het resultaat voor alle spelers zichtbaar moet zijn:

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

// A Button calls Ring() only on the client of the player who clicked it.
// The message makes every client run the same reaction.
public partial class ClickBroadcaster : WasmBehaviour
{
    public AudioSource bell;

    void Start()  { Networking.OnReceiveMessage += OnMessage; }
    void OnDestroy() { Networking.OnReceiveMessage -= OnMessage; }

    [ExternallyVisible]
    public void Ring()
    {
        BufferWriter writer = new BufferWriter();
        writer.Write((byte)1);
        Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
    }

    private void OnMessage(Player sender, Span<byte> message)
    {
        if (message.Length > 0 && message[0] == 1)
            bell.Play();
    }
}
```

Met `loopback: true` komt het bericht ook aan bij de lokale scriptinstantie van de afzender, zodat dezelfde code de bel laat horen aan de speler die heeft geklikt. [Netwerkcommunicatie](networking.md) behandelt de limieten voor berichtgrootte en verzendsnelheid.

De omgekeerde richting, waarbij code een `UnityEvent`-veld van het script activeert, wordt beschreven onder [UnityEvent-velden](serialization.md#unityevent-fields). De listeners van zulke velden worden in de huidige CCK nooit uitgevoerd.

## Waarom heeft de aanroep geen effect? [#when-the-call-does-nothing]

Controleer na het bouwen de Unity Console en na het klikken het logbestand van het spel. De build schrijft per omgeleide aanroep één logregel, bijvoorbeeld `[RewireUnityEvents] Panel.OnButtonClicked() -> TriggerScriptEvent` of `[RewireUnityEvents] Panel.OnSliderChanged (event-defined, Float) -> setter+trigger`.

| Symptoom | Oorzaak en oplossing |
| --- | --- |
| Geen logregel met `[RewireUnityEvents]` voor de aanroep | De gebeurtenis verwijst niet naar een script van deze content of het doel ontbreekt. Controleer het objectveld van de gebeurtenis. |
| De logregel is aanwezig, maar er staat niets in het logbestand van het spel | Het attribuut `[ExternallyVisible]` ontbreekt op de methode of de methode is na het koppelen hernoemd (Unity geeft dan aan dat het doel ontbreekt). Voeg het attribuut toe of selecteer de methode opnieuw. |
| `-> no-op (disabled)` | De gebeurtenis roept een van de uitgeschakelde overgeërfde methoden aan, zoals `SendMessage`. |
| `(event-defined, fallback) -> TriggerScriptEvent` bij een methode met een parameter | Het waardetype van de gebeurtenis wordt niet ondersteund. In het logbestand van het spel verschijnt een `IndexOutOfRangeException`. |
| Waarschuwing `Unhandled argument mode` | De aanroep gebruikt een argumentmodus die de CCK niet omleidt. Maak de koppeling opnieuw met een ondersteund type. |
| `ArgumentNullException` of `NullReferenceException` in het logbestand van het spel | De aanroep heeft een lege string of een object met de waarde None doorgegeven. |
| `... threw ..., dispatching to the wasm module to handle.` | De methode is uitgevoerd, maar een aanroep binnen de methode is geweigerd (zie [Toegang tot objecten vanuit scripts](permissions.md)). |
| De lokale speler ziet het resultaat, andere spelers niet | Dit is normaal bij UI-gebeurtenissen. Verstuur een netwerkbericht zoals hierboven beschreven. |

Voeg als eerste regel van de methode een `Debug.Log` met een herkenbaar label toe, zodat uit het logbestand van het spel blijkt of de methode überhaupt is uitgevoerd.

## Verwante onderwerpen [#related]

[Gebeurtenissen](events.md) vermeldt de gebeurtenissen die het spel op naam aanroept, [Ontwikkeling van WASM-scripts](authoring.md) beschrijft de regels voor scriptklassen en [Compileerfouten en foutopsporing](errors-and-debugging.md) geeft aan waar het logbestand van het spel staat.
