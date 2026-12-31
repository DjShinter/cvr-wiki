---
title: Kald af scripts fra Unity-hændelser
description: "Kald metoder i ChilloutVRs WASM-scripts via Button, Toggle, Slider, CVR Interactable eller andre UnityEvent-hændelser: argumenttyper og fejlfinding."
tags: [wasm, unity-events]
source: "WasmScripting.ExternallyVisibleAttribute (Assembly-CSharp.dll)"
sourceHash: "817bbde9f529"
---

I en verden eller prop kan du i Inspector knytte en `Button`, `Toggle`, `Slider`, `Dropdown` eller et inputfelt i brugerfladen, en CVR Interactable eller en anden komponent med en UnityEvent til en metode i dit script, ligesom med et almindeligt Unity-script. Metoden skal være `public`, have attributten `[ExternallyVisible]` og tage enten intet argument eller ét argument af typen `int`, `float`, `string`, `bool` eller `UnityEngine.Object`. Animationshændelser kan ikke kalde metoden direkte (se [Kilder til kaldet](#where-the-call-can-come-from)).

## Opsætning [#setting-it-up]

1. Skriv en `public` metode uden parametre eller med én parameter af en understøttet type, og tilføj attributten `[ExternallyVisible]`.
2. Vælg komponenten med hændelsen, f.eks. `Button`, og tryk på + under hændelsen (On Click).
3. Træk det GameObject, som scriptet sidder på, ind i objektfeltet, og vælg derefter scriptet og metoden på listen over funktioner. Hvis metoden har en parameter, skal du vælge punktet under Dynamic for at modtage komponentens værdi (skyderens værdi, afkrydsningsfeltets tilstand eller teksten) eller punktet under Static for at indtaste en fast værdi.
4. Byg indholdet. Under build omlægger CCK hvert kald, så det når scriptet, og skriver én linje med `[RewireUnityEvents]` pr. kald i Unitys Console.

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

## Krav om `[ExternallyVisible]` [#externallyvisible-is-required]

Spillet kalder metoden ved navn og kan kun finde metoder med attributten `[ExternallyVisible]` på den måde. Hvis attributten mangler, vises der ingen fejl. Metoden vises i Inspector, buildet lykkes, og under kørsel har kaldet ingen virkning. Attributten virker også på private metoder, men Unity viser kun offentlige metoder på listen over funktioner, så gør metoden `public`.

Giv hver metode, du vil kalde på denne måde, sit eget navn. Modulet kender kun én metode pr. navn, nemlig den første, der er deklareret i klassen. Spillet kalder derfor aldrig de øvrige overbelastninger, og hvis du tilknytter en overbelastet metode med en dynamisk værdi, kan buildet mislykkes.

Attributten er unødvendig ved Unity- og spilhændelser som `Update` eller `OnPlayerJoined`, ved metoder, du tilmelder som hændelseslyttere på `Networking.OnReceiveMessage`, og ved kald mellem dine egne scripts.

## Argumenttyper [#argument-types]

| Parametertype | Fast værdi fra Inspector | Dynamisk værdi fra hændelsen |
| --- | --- | --- |
| Ingen | Ja | Ikke relevant |
| `int` | Ja | Ja, f.eks. fra `Dropdown.onValueChanged` |
| `float` | Ja | Ja, f.eks. fra `Slider.onValueChanged` |
| `string` | Ja, dog ikke en tom streng | Ja, dog ikke en tom streng |
| `bool` | Ja | Ja, f.eks. fra `Toggle.onValueChanged` |
| `UnityEngine.Object` eller en afledt klasse som `GameObject`, `Transform` eller `Material` | Ja, dog ikke None | Ja, dog ikke None |
| Andre typer, f.eks. `Vector2` fra `ScrollRect.onValueChanged` | Unity tilbyder ikke denne mulighed | Nej |

I tre tilfælde mislykkes kaldet under kørsel. Spillet skriver en fejl i loggen, og metoden køres ikke. En tom streng, enten indtastet som en fast værdi eller sendt fra et inputfelt, der er blevet tømt, fører til en `ArgumentNullException`. Et objektargument med værdien None fører til en `NullReferenceException`. Under build fjernes dynamiske værdier af typer, der ikke understøttes. Spillet forsøger derfor at kalde metoden uden dens argument, og kaldet ender med en `IndexOutOfRangeException`, inden metoden kører. Brug en metode uden parametre til sådanne hændelser, og læs selv værdien fra komponenten.

Ud over at kalde dine metoder kan en UnityEvent slå scriptet til og fra via afkrydsningsfeltet `enabled`. Under build deaktiveres kald til de nedarvede metoder, som ikke har nogen funktion i spillet, nemlig `SendMessage`, `SendMessageUpwards`, `BroadcastMessage`, `CancelInvoke`, `StopCoroutine` og `StopAllCoroutines`.

## Kilder til kaldet [#where-the-call-can-come-from]

| Kilde | Tilknytning |
| --- | --- |
| Komponenter til brugerflader (`Button`, `Toggle`, `Slider`, `Scrollbar`, `Dropdown`, inputfelter) i verdener og props | Brug komponentens hændelse i Inspector som beskrevet ovenfor. På avatarer kan de ikke bruges, fordi spillet fjerner alle objekter til brugerfladen fra avataren ved indlæsning. |
| CVR Interactable i verdener og props | Tilføj en handling med operationen Method Call, og knyt metoden til handlingens hændelse. |
| Animationshændelser i verdener og props | Et direkte kald virker ikke. Når indholdet indlæses, fjerner spillet alle animationshændelser, hvis funktion ikke står på spillets korte liste over funktioner fra CVR-komponenterne. En animationshændelse med dit metodenavn når derfor aldrig frem. Brug den brugerdefinerede trigger i CVR Interactable. Giv animationshændelsens funktion navnet `CustomTrigger`, tilføj en CVR Interactable til samme GameObject som `Animator`, og tilføj en On Custom Trigger-handling med en Method Call, der kalder metoden. |
| Andre komponenter i dit indhold | Enhver UnityEvent på en komponent, som spillet bevarer for den pågældende indholdstype. [Tilladte komponenter](/cck/allowed-components) viser, hvilke komponenter spillet bevarer for hver indholdstype, og hvilke hændelseskald der bevares. |

## Klienten, der kører metoden [#which-client-runs-the-method]

En UnityEvent kører på den klient, hvor hændelsen udløses, og sender intet til andre klienter. Når en spiller klikker på et element i brugerfladen, kører metoden kun hos den pågældende spiller. Hvis alle skal opleve resultatet, skal du sende en netværksbesked og lade hver klient reagere på den, som i dette eksempel.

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

`loopback: true` leverer også beskeden til afsenderens egen kopi af scriptet, så spilleren, der klikkede, hører klokken gennem samme kodeforløb. [Netværk](networking.md) beskriver grænserne for beskedstørrelse og kaldfrekvens.

Det omvendte forløb, hvor et `UnityEvent`-felt i scriptet udløses fra kode, er beskrevet under [UnityEvent-felter](serialization.md#unityevent-fields). Hændelseslytterne på feltet kører aldrig med det nuværende CCK.

## Hvorfor har kaldet ingen virkning? [#when-the-call-does-nothing]

Kontrollér Unitys Console efter build og spillets log efter et klik. Under build skrives én linje til loggen pr. omlagt kald, f.eks. `[RewireUnityEvents] Panel.OnButtonClicked() -> TriggerScriptEvent` eller `[RewireUnityEvents] Panel.OnSliderChanged (event-defined, Float) -> setter+trigger`.

| Symptom | Årsag og løsning |
| --- | --- |
| Ingen linje med `[RewireUnityEvents]` for kaldet | Hændelsen peger ikke på et script i dette indhold, eller målet mangler. Kontrollér hændelsens objektfelt. |
| Linjen vises, men der står intet i spillets log | Metoden mangler `[ExternallyVisible]` eller har skiftet navn efter tilknytningen (Unity viser så målet som manglende). Tilføj attributten, eller vælg metoden igen. |
| `-> no-op (disabled)` | Hændelsen kalder en af de deaktiverede nedarvede metoder som `SendMessage`. |
| `(event-defined, fallback) -> TriggerScriptEvent` for en metode med en parameter | Hændelsens værditype understøttes ikke. Spillets log vil indeholde en `IndexOutOfRangeException`. |
| Advarslen `Unhandled argument mode` | Kaldet bruger en argumenttilstand, som CCK ikke omlægger. Tilknyt metoden igen med en understøttet type. |
| `ArgumentNullException` eller `NullReferenceException` i spillets log | En tom streng eller et objekt med værdien None blev sendt som argument. |
| `... threw ..., dispatching to the wasm module to handle.` | Metoden kørte, men et kald i den blev afvist (se [Hvad et script har adgang til](permissions.md)). |
| Kaldet virker hos dig, men ingen andre ser resultatet | Det er forventet for hændelser fra brugerfladen. Send en netværksbesked som vist ovenfor. |

Tilføj et kald til `Debug.Log` med et genkendeligt mærke som første linje i metoden, så spillets log viser, om metoden overhovedet kørte.

## Relaterede sider [#related]

[Hændelser](events.md) viser de hændelser, spillet kalder ved navn, [Udvikling af et WASM-script](authoring.md) beskriver reglerne for scriptklasser, og [Kompileringsfejl og fejlfinding](errors-and-debugging.md) viser, hvor spillets log findes.
