---
title: Skriptkall fra Unity-hendelser
description: Slik kaller du en metode i et WASM-skript for ChilloutVR fra en UI Button, Toggle, Slider, et inndatafelt, en CVR Interactable eller en annen UnityEvent, hvilke argumenttyper som fungerer, og hvordan du feilsøker kall uten virkning.
tags: [wasm, unity-events]
source: "WasmScripting.ExternallyVisibleAttribute (Assembly-CSharp.dll)"
sourceHash: "48e545845276"
---

I en verden eller prop kan du koble en UI-komponent som `Button`, `Toggle`, `Slider`, `Dropdown` eller et inndatafelt, en CVR Interactable eller en annen komponent med en UnityEvent til en metode i skriptet ditt i Inspector, på samme måte som med vanlige Unity-skript. Metoden må være `public`, ha attributtet `[ExternallyVisible]` og ta enten ingen argumenter eller ett argument av typen `int`, `float`, `string`, `bool` eller `UnityEngine.Object`. Animasjonshendelser kan ikke kalle metoden direkte (se [Kilder til kall](#where-the-call-can-come-from)).

## Oppsett [#setting-it-up]

1. Skriv en `public`-metode uten parametere eller med én parameter av en støttet type, og gi den attributtet `[ExternallyVisible]`.
2. Velg komponenten med hendelsen, for eksempel `Button`, og trykk på + under hendelsen (On Click).
3. Dra GameObject-et med skriptet ditt til objektfeltet, og velg skriptet og metoden fra funksjonslisten. Hvis metoden tar en parameter, velg oppføringen under Dynamic for å motta verdien fra komponenten (glidebryterens verdi, av/på-tilstanden eller teksten), eller oppføringen under Static for å angi en fast verdi.
4. Bygg innholdet. Under bygging kobler CCK om hvert kall slik at det går til skriptet ditt, og skriver én logglinje med `[RewireUnityEvents]` per kall i Unitys Console.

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

## Krav til `[ExternallyVisible]` [#externallyvisible-is-required]

Spillet kaller metoden din ved navn og finner bare metoder som har attributtet `[ExternallyVisible]`. Uten attributtet viser Inspector fremdeles metoden, og byggingen lykkes, men kallet har ingen virkning eller feilmelding under kjøring. Attributtet fungerer også på private metoder, men funksjonslisten i Unity viser bare offentlige metoder, så deklarer metoden som `public`.

Gi hver metode du kaller på denne måten, et eget navn. Modulen kjenner bare til én metode per navn, nemlig den første som er deklarert i klassen. De andre overlastede variantene blir derfor aldri kalt. Hvis du kobler en overlastet metode til en dynamisk verdi, kan byggingen også mislykkes.

Metoder som spillet kaller automatisk, trenger ikke attributtet. Dette gjelder Unity-hendelser og spillhendelser som `Update` og `OnPlayerJoined`, metoder du registrerer som lyttere på `Networking.OnReceiveMessage`, og kall mellom dine egne skript.

## Argumenttyper [#argument-types]

| Parametertype | Statisk verdi fra Inspector | Dynamisk verdi fra hendelsen |
| --- | --- | --- |
| Ingen | Ja | Ikke relevant |
| `int` | Ja | Ja, for eksempel fra `Dropdown.onValueChanged` |
| `float` | Ja | Ja, for eksempel fra `Slider.onValueChanged` |
| `string` | Ja, bortsett fra tomme strenger | Ja, bortsett fra tomme strenger |
| `bool` | Ja | Ja, for eksempel fra `Toggle.onValueChanged` |
| `UnityEngine.Object` eller en underklasse som `GameObject`, `Transform` eller `Material` | Ja, bortsett fra None | Ja, bortsett fra None |
| Alle andre typer, for eksempel `Vector2` fra `ScrollRect.onValueChanged` | Unity tilbyr ikke dette valget | Nei |

I tre tilfeller oppstår det en feil under kjøring. Spillet skriver feilen til spilloggen uten å kalle metoden. En tom streng, enten angitt som en statisk verdi eller sendt fra et inndatafelt som er tømt, fører til et `ArgumentNullException`. Et objektargument med verdien None fører til et `NullReferenceException`. Under bygging forkaster CCK dynamiske verdier av typer som ikke støttes, slik at spillet prøver å kalle metoden uten argumentet. Kallet fører da til et `IndexOutOfRangeException` før metoden kjøres. Bruk en metode uten parameter for slike hendelser, og les verdien direkte fra komponenten.

En UnityEvent kan også slå skriptet av og på via avkrysningsboksen `enabled`. Under bygging deaktiverer CCK de arvede kallene som ikke har noen funksjon i spillet, `SendMessage`, `SendMessageUpwards`, `BroadcastMessage`, `CancelInvoke`, `StopCoroutine` og `StopAllCoroutines`.

## Kilder til kall [#where-the-call-can-come-from]

| Kilde | Kobling |
| --- | --- |
| UI-komponenter (`Button`, `Toggle`, `Slider`, `Scrollbar`, `Dropdown`, inndatafelt) i verdener og propper | Bruk hendelsen i Inspector som beskrevet ovenfor. Avatarer kan ikke bruke disse komponentene fordi spillet fjerner alle UI-objekter på avataren ved innlasting. |
| CVR Interactable, i verdener og propper | Legg til en handling med operasjonen Method Call, og koble metoden til hendelsen. |
| Animasjonshendelser, i verdener og propper | Kan ikke kalle metoden direkte. Ved innlasting av innhold fjerner spillet alle animasjonshendelser med funksjoner som ikke står på spillets korte liste over funksjoner i CVR-komponenter. En animasjonshendelse som angir navnet på metoden din, kommer derfor aldri frem. Veien går via den egendefinerte utløseren i CVR Interactable. Angi `CustomTrigger` som funksjonsnavn i animasjonshendelsen, legg en CVR Interactable-komponent på samme GameObject som `Animator`, og gi komponenten en On Custom Trigger-handling med en Method Call som kaller metoden din. |
| Andre komponenter i innholdet ditt | Bruk en hvilken som helst UnityEvent på en komponent som spillet beholder for innholdstypen. [Tillatte komponenter](/cck/allowed-components) viser hvilke komponenter som beholdes for hver innholdstype, og hvilke hendelseskall som beholdes. |

## Klienten som kjører metoden [#which-client-runs-the-method]

En UnityEvent kjøres på klienten der hendelsen utløses, og sender ingenting til andre klienter. Ved et klikk i brukergrensesnittet kjører metoden bare hos spilleren som klikket. Hvis alle skal se resultatet, send en nettverksmelding og håndter den på hver klient.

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

Med `loopback: true` får også avsenderens egen kopi meldingen, slik at spilleren som klikket, hører klokken via samme kode. [Nettverk](networking.md) beskriver grensene for meldingsstørrelse og sendefrekvens.

Den motsatte retningen, med et `UnityEvent`-felt i skriptet som du utløser fra kode, er beskrevet under [UnityEvent-felt](serialization.md#unityevent-fields). I gjeldende CCK kjøres aldri lytterne for en slik hendelse.

## Hvorfor har kallet ingen virkning? [#when-the-call-does-nothing]

Se i Unitys Console etter bygging og i spilloggen etter at du har klikket. Under bygging skriver CCK én linje per omkoblet kall, for eksempel `[RewireUnityEvents] Panel.OnButtonClicked() -> TriggerScriptEvent` eller `[RewireUnityEvents] Panel.OnSliderChanged (event-defined, Float) -> setter+trigger`.

| Symptom | Årsak og løsning |
| --- | --- |
| Ingen linje med `[RewireUnityEvents]` for kallet | Hendelsen peker ikke på et skript som tilhører dette innholdet, eller målet mangler. Sjekk objektfeltet for hendelsen. |
| Linjen finnes, men ingenting vises i spilloggen | Metoden mangler `[ExternallyVisible]`, eller den har fått nytt navn etter at den ble koblet til (da viser Unity at målet mangler). Legg til attributtet eller velg metoden på nytt. |
| `-> no-op (disabled)` | Hendelsen kaller en av de deaktiverte arvede metodene, for eksempel `SendMessage`. |
| `(event-defined, fallback) -> TriggerScriptEvent` for en metode med en parameter | Hendelsens verditype støttes ikke. Du kan forvente et `IndexOutOfRangeException` i spilloggen. |
| Advarselen `Unhandled argument mode` | Kallet bruker en argumentmodus som CCK ikke kobler om. Sett opp koblingen på nytt med en støttet type. |
| `ArgumentNullException` eller `NullReferenceException` i spilloggen | Kallet fikk en tom streng eller et objekt med verdien None. |
| `... threw ..., dispatching to the wasm module to handle.` | Metoden kjørte, men et kall i den ble avvist (se [Hva et skript har tilgang til](permissions.md)). |
| Fungerer hos deg, men ingen andre ser resultatet | Dette er forventet for UI-hendelser. Send en nettverksmelding som vist ovenfor. |

Legg inn et kall til `Debug.Log` med en tagg som første linje i metoden, slik at du kan se i spilloggen om metoden i det hele tatt kjørte.

## Relatert dokumentasjon [#related]

[Hendelser](events.md) viser hendelsene som spillet kaller ved navn. [Skriv et WASM-skript](authoring.md) beskriver reglene for skriptklasser, og [Kompileringsfeil og feilsøking](errors-and-debugging.md) viser hvor spilloggen ligger.
