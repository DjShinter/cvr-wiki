---
title: Portering av PlayerPicker
description: Reimajos PickingAvatarsUp från VRChat Udon, porterat till CVR WASM så att den upplyfta spelarens egen klient tar emot nätverksmeddelanden och flyttar spelaren mot den som lyfter.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/PlayerPicker/PlayerPicker.cs
sourceHash: "d088020e9d6e"
---

Originalet mäter avståndet från händerna till den andra spelarens skelettben och utför lyftet genom att teleportera den spelarens origo i varje bildruta. Eftersom en klient i CVR WASM bara får flytta sin lokala spelare, sänder spelaren som lyfter ut ett meddelande om att den andra spelaren hålls fast. På mottagarens klient flyttar skriptet sedan den lokala spelaren mot den som lyfter. På så sätt ser förflyttningen fortfarande ut som ett lyft och följer spelets åtkomstregler.

## Funktionsstöd i porteringen [#what-ports-and-what-doesnt]

| Funktion | Stöd i CVR WASM |
| --- | --- |
| Sökning efter närmaste spelare inom en radie | Ja, med `Player.GetRemotePlayers()` och `GetViewPoint().GetPointPosition()` |
| Förflyttning av den upplyfta spelaren | Ja. När meddelandet kommer flyttar klienten sin lokala spelare med `LocalPlayer.CharacterController.SetPosition()` |
| Lista över tillåtna användare | Ja, användar-ID:n anges med kommatecken mellan varje ID |
| Avståndsmätning mellan hand och skelettben | Nej. Eftersom andra spelares skelettben inte är tillgängliga får vypunkten ge ett ungefärligt avstånd |
| Äldre stöd för simulerad markkontakt | Nej, det behövs inte i CVR |
| Täta loggutskrifter och händelser | Nej, de ingår inte i porteringen |

## Nätverksmeddelanden och lokal förflyttning [#port-strategy]

Porteringen använder ett nätverksmeddelande när greppet tas och ett annat när det släpps.

| Tagg | Meddelandedata | Från och till | Åtgärd på mottagarens klient |
| --- | --- | --- | --- |
| `MSG_HOLD` | den upplyfta spelarens nätverks-ID | från spelaren som lyfter till den upplyfta spelaren | Skriptet sätter `beingHeld = true` och börjar flytta den lokala spelaren. |
| `MSG_RELEASE` | den upplyfta spelarens nätverks-ID | från spelaren som lyfter till den upplyfta spelaren | Skriptet sätter `beingHeld = false` och avslutar förflyttningen. |

I varje bildruta flyttar `LateUpdate` den upplyfta spelaren till den position som anges av Transform-komponenten hos spelaren som lyfter. Metoden nollställer först hastigheten och anropar sedan `SetPosition` och `SignalDiscontinuity`. Eftersom allt sker på den upplyfta spelarens klient behövs ingen skrivrätt över klientgränsen.

## Klientens skrivrätt vid förflyttning [#why-the-inversion-matters]

I originalet är det klienten hos spelaren som lyfter som utför förflyttningen. I CVR kan ett anrop via `LocalPlayer.CharacterController` bara flytta den anropande klientens lokala spelare. Samma omvända upplägg behövs alltså varje gång en spelare ska förflytta en annan. Meddelandemodellen beskrivs närmare på sidan om [nätverk](../../networking.md).

## Koppling mellan komponenter [#wiring]

1. Lägg till `PlayerPicker` på utlösarvolymen för greppet eller på rotobjektet för en handhållen prop.
2. Anslut en knapp eller en utlösarvolym i CCK till `OnGrabClicked()` och `OnReleaseClicked()`.
3. Använd samma världsskript på mottagarsidan. Det körs på varje klient, så mottagarens kopia av `PlayerPicker` tar emot meddelandet och flyttar den lokala spelaren utan extra konfiguration.
4. Lämna `whitelist` tom för att tillåta alla användare eller ange ID:n för de användare som ska tillåtas, med kommatecken mellan varje ID. När listan används anropar skriptet `GetUserId()`, som returnerar ett GUID med enbart nollor om användaren inte har beviljat världsbehörigheten `AccessUserIdentity`. Begär därför behörigheten en gång vid start enligt [Världsbehörigheter](../../world-permissions.md) eller låt listan vara tom.

## Källkod [#source]

Det fullständiga skriptet finns i [`examples/ports/PlayerPicker/PlayerPicker.cs`](/assets/examples/ports/PlayerPicker/PlayerPicker.cs).
