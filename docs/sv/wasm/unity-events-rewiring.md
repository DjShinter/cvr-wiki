---
title: Skriptanrop från Unity-händelser
description: "Anropa WASM-skriptmetoder i ChilloutVR från UI Button, Toggle, Slider, CVR Interactable eller andra UnityEvent. Argumenttyper som stöds och felsökning."
tags: [wasm, unity-events]
source: "WasmScripting.ExternallyVisibleAttribute (Assembly-CSharp.dll)"
sourceHash: "817bbde9f529"
---

I en värld eller prop går det att koppla en UI-komponent som `Button`, `Toggle`, `Slider`, `Dropdown` eller ett inmatningsfält, en CVR Interactable eller valfri annan komponent med en Unity-händelse till en metod i skriptet. Kopplingen görs i Inspector på samma sätt som för vanliga Unity-skript. Metoden måste vara `public`, ha attributet `[ExternallyVisible]` och ta antingen inget argument eller ett argument av typen `int`, `float`, `string`, `bool` eller `UnityEngine.Object`. Animationshändelser kan inte anropa metoden direkt (se [Källor till anrop](#where-the-call-can-come-from)).

## Konfiguration [#setting-it-up]

1. Skriv en `public`-metod utan parameter eller med en parameter av en typ som stöds, och märk metoden med `[ExternallyVisible]`.
2. Markera komponenten med händelsen, till exempel `Button`, och tryck på + under dess händelse (On Click).
3. Dra det GameObject som innehåller skriptet till objektfältet och välj sedan skriptet och metoden i funktionslistan. För en metod med en parameter, välj alternativet under Dynamic för att ta emot komponentens värde (reglagets värde, växlingsläget eller texten), eller alternativet under Static för att ange ett fast värde.
4. Bygg innehållet. CCK kopplar om varje anrop till skriptet när innehållet byggs och skriver en rad med `[RewireUnityEvents]` per anrop i Unitys Console.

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

## Krav på `[ExternallyVisible]` [#externallyvisible-is-required]

Spelet anropar metoden via namn och hittar bara metoder märkta med `[ExternallyVisible]` på det sättet. Om attributet saknas visas inget fel: metoden syns i Inspector, innehållet går att bygga och vid körning får anropet ingen effekt utan att något felmeddelande visas. Attributet fungerar även på privata metoder, men Unitys funktionslista visar bara publika metoder. Deklarera därför metoden som `public`.

Varje metod som anropas på det här sättet behöver ett eget namn. Modulen känner bara till en metod per namn, den som deklareras först i klassen. Övriga överlagringar anropas därför aldrig, och en koppling till ett överlagrat metodnamn med ett dynamiskt värde kan göra att innehållet inte går att bygga.

Attributet behövs inte för metoder som spelet anropar automatiskt, som Unity- och spelhändelserna `Update` och `OnPlayerJoined`, metoder som registreras som prenumeranter på `Networking.OnReceiveMessage` eller anrop mellan egna skript.

## Argumenttyper [#argument-types]

| Parametertyp | Statiskt värde från Inspector | Dynamiskt värde från händelsen |
| --- | --- | --- |
| Ingen | Ja | Inte tillämpligt |
| `int` | Ja | Ja, till exempel från `Dropdown.onValueChanged` |
| `float` | Ja | Ja, till exempel från `Slider.onValueChanged` |
| `string` | Ja, utom en tom sträng | Ja, utom en tom sträng |
| `bool` | Ja | Ja, till exempel från `Toggle.onValueChanged` |
| `UnityEngine.Object` eller en härledd klass, till exempel `GameObject`, `Transform` eller `Material` | Ja, utom None | Ja, utom None |
| Övriga typer, till exempel `Vector2` från `ScrollRect.onValueChanged` | Visas inte i Unity | Nej |

Tre fall leder till körfel, som skrivs till spelloggen utan att metoden anropas. En tom sträng, oavsett om den anges som ett statiskt värde eller skickas från ett inmatningsfält som tömts, leder till `ArgumentNullException`. Om ett objektargument är None leder det till `NullReferenceException`. Om ett dynamiskt värde har en typ som inte stöds tas värdet bort när innehållet byggs. Spelet försöker därför anropa metoden utan argumentet, vilket leder till `IndexOutOfRangeException` innan metoden körs. Använd en metod utan parameter för sådana händelser och läs värdet direkt från komponenten i skriptet.

Utöver metodanrop kan en Unity-händelse aktivera och inaktivera skriptet via dess kryssruta `enabled`. Vid bygget inaktiveras de ärvda anrop som saknar funktion i spelet, `SendMessage`, `SendMessageUpwards`, `BroadcastMessage`, `CancelInvoke`, `StopCoroutine` och `StopAllCoroutines`.

## Källor till anrop [#where-the-call-can-come-from]

| Källa | Koppling |
| --- | --- |
| UI-komponenter (`Button`, `Toggle`, `Slider`, `Scrollbar`, `Dropdown`, inmatningsfält) i världar och props | Via komponentens händelse i Inspector enligt stegen ovan. Avatarer kan inte använda dessa komponenter eftersom spelet tar bort alla UI-objekt på avataren när den läses in. |
| CVR Interactable i världar och props | Lägg till en åtgärd med operationen Method Call och koppla metoden i dess händelse. |
| Animationshändelser i världar och props | Direktanrop fungerar inte. När innehållet läses in tar spelet bort alla animationshändelser vars funktion inte ingår i en kort lista med funktioner från CVR-komponenter. En animationshändelse som anger skriptets metodnamn kommer därför aldrig fram. Anropet kan bara gå via en egen utlösare i CVR Interactable. Ange `CustomTrigger` som funktion i animationshändelsen, lägg en CVR Interactable på samma GameObject som `Animator` och lägg till en On Custom Trigger-åtgärd med en Method Call som anropar metoden. |
| Andra komponenter i innehållet | Valfri Unity-händelse på en komponent som spelet behåller för den aktuella innehållstypen. I [Tillåtna komponenter](/cck/allowed-components) anges vilka komponenter som behålls för varje innehållstyp och vilka händelseanrop som finns kvar. |

## Klienten som kör metoden [#which-client-runs-the-method]

En Unity-händelse körs på den klient där den utlöses, och inget skickas till andra klienter. Ett klick i gränssnittet anropar bara metoden hos spelaren som klickade. För att alla ska se resultatet behöver ett nätverksmeddelande skickas och hanteras på varje klient:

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

`loopback: true` levererar meddelandet även till avsändarens egen kopia av skriptet, så att spelaren som klickade hör klockan via samma kod. [Nätverk](networking.md) beskriver gränser för meddelandestorlek och sändningstakt.

Den omvända riktningen, ett `UnityEvent`-fält i skriptet där händelsen utlöses från kod, beskrivs under [UnityEvent-fält](serialization.md#unityevent-fields). Lyssnarna i sådana fält körs aldrig med den aktuella CCK-versionen.

## Anrop utan effekt [#when-the-call-does-nothing]

Kontrollera Unitys Console efter bygget och spelloggen efter klicket. Vid bygget loggas varje omkopplat anrop på en egen rad, till exempel `[RewireUnityEvents] Panel.OnButtonClicked() -> TriggerScriptEvent` eller `[RewireUnityEvents] Panel.OnSliderChanged (event-defined, Float) -> setter+trigger`.

| Symtom | Orsak och åtgärd |
| --- | --- |
| Ingen rad med `[RewireUnityEvents]` för anropet | Händelsen pekar inte på ett skript som tillhör innehållet, eller så saknas målet. Kontrollera händelsens objektfält. |
| Raden finns men inget syns i spelloggen | Metoden saknar `[ExternallyVisible]` eller har bytt namn efter att kopplingen gjordes (Unity visar då att målet saknas). Lägg till attributet eller välj metoden på nytt. |
| `-> no-op (disabled)` | Händelsen anropar en av de inaktiverade ärvda metoderna, till exempel `SendMessage`. |
| `(event-defined, fallback) -> TriggerScriptEvent` för en metod med parameter | Händelsens värdetyp stöds inte. Ett `IndexOutOfRangeException` kommer att visas i spelloggen. |
| Varning med `Unhandled argument mode` | Anropet använder ett argumentläge som CCK inte kopplar om. Koppla om händelsen med en typ som stöds. |
| `ArgumentNullException` eller `NullReferenceException` i spelloggen | En tom sträng eller ett objekt med värdet None skickades som argument. |
| `... threw ..., dispatching to the wasm module to handle.` | Metoden kördes men ett anrop inuti den nekades (se [Skriptets åtkomst](permissions.md)). |
| Anropet fungerar lokalt men andra spelare märker inget | Förväntat beteende för UI-händelser. Skicka ett nätverksmeddelande enligt exemplet ovan. |

Lägg till ett `Debug.Log`-anrop med en tagg på första raden i metoden så att spelloggen visar om metoden över huvud taget kördes.

## Vidare läsning [#related]

[Händelser](events.md) listar de händelser som spelet anropar via namn, [Skriptarbete i WASM](authoring.md) beskriver reglerna för skriptklasser och [Kompileringsfel och felsökning](errors-and-debugging.md) visar var spelloggen finns.
