---
title: Portering av PlayerPicker
description: Reimajos PickingAvatarsUp (VRChat Udon) porterat till CVR WASM, där den upplyfta spelaren följer spelaren som lyfter genom nätverksmeddelanden och egen förflyttning.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/PlayerPicker/PlayerPicker.cs
sourceHash: "ab777a346efd"
---

Originalet lyfter en annan spelare genom att mäta avståndet mellan händerna och den andra spelarens skelettben och teleportera spelarens origo i varje bildruta. En klient i CVR WASM får bara flytta sin egen lokala spelare, så porteringen vänder på förfarandet. Spelaren som lyfter sänder ut ett meddelande om att målspelaren hålls fast, och målspelarens skript flyttar den lokala spelaren mot lyftaren på den egna klienten. Förflyttningen följer därmed åtkomstreglerna och ser fortfarande ut som ett lyft.

## Funktionsstöd i porteringen [#what-ports-and-what-doesnt]

| Funktion | Stöd i porteringen |
| --- | --- |
| Sökning efter närmaste spelare inom en radie | Ja, `Player.GetRemotePlayers()` och `GetViewPoint().GetPointPosition()` |
| Förflyttning av den upplyfta spelaren | Ja, via ett meddelande. Målspelaren förflyttas lokalt med `LocalPlayer.CharacterController.SetPosition()` |
| Lista över tillåtna användare | Ja, en lista med kommatecken mellan användar-ID:n |
| Avståndsmätning mellan hand och skelettben | Nej, andra spelares skelettben är inte tillgängliga. Vypunkten används för en ungefärlig mätning |
| Äldre stöd för simulerad markkontakt | Nej, behövs inte i CVR |
| Täta loggutskrifter och händelser | Nej, ingår inte i porteringen |

## Porteringsstrategi [#port-strategy]

Två nätverksmeddelanden används i porteringen.

| Tagg | Meddelandedata | Riktning | Effekt hos mottagaren |
| --- | --- | --- | --- |
| `MSG_HOLD` | målspelarens nätverks-ID | från lyftaren till målspelaren | Målspelarens skript sätter `beingHeld = true` och börjar flytta den lokala spelaren |
| `MSG_RELEASE` | målspelarens nätverks-ID | från lyftaren till målspelaren | Målspelarens skript sätter `beingHeld = false` och avslutar förflyttningen |

På målspelarens klient flyttar `LateUpdate` den lokala spelaren till objektet `PlayerPicker` i varje bildruta. Hastigheten nollställs först, varefter `SetPosition` och `SignalDiscontinuity` anropas. Eftersom bara den klienten utför förflyttningen behövs ingen skrivrätt över klientgränsen.

## Förflyttning på målspelarens klient [#why-the-inversion-matters]

I originalet utförs förflyttningen av klienten hos spelaren som lyfter. I CVR kan `LocalPlayer.CharacterController` bara flytta spelaren på den klient som utför anropet. Samma omvända förfarande krävs vid alla former av förflyttning av andra spelare. Meddelandemodellen beskrivs närmare på sidan om [nätverk](../../networking.md).

## Koppling mellan komponenter [#wiring]

1. Lägg till `PlayerPicker` på ett objekt i världen som spelaren kan bära, till exempel ett objekt med `CVR Pickup Object` och `CVR Object Sync`. Den upplyfta spelaren flyttas till objektets position på sin egen klient i varje bildruta. Objektet måste därför röra sig på alla klienter, vilket Object Sync sköter så länge någon håller i det.
2. Lägg till `CVR Interactable` på samma objekt (eller använd en `Button` i gränssnittet) och koppla Method Call för en åtgärd till `PlayerPicker.OnGrabClicked` och för en annan till `OnReleaseClicked`, exempelvis med utlösarna On Pickup Use Down och On Pickup Use Up. Låt Broadcast Type stå på Local Not Networked så att åtgärderna bara körs på lyftarens klient.
3. Låt mottagarsidan vara utan ytterligare konfiguration. Världsskriptet körs på varje klient, så målspelarens kopia av `PlayerPicker` tar emot meddelandet och flyttar den lokala spelaren.
4. Lämna `whitelist` tom för att tillåta alla eller ange användar-ID:n åtskilda med kommatecken. När listan används anropas `GetUserId()`, som returnerar ett GUID bestående av nollor om användaren inte har beviljat världsbehörigheten `AccessUserIdentity`. Begär behörigheten en gång vid start (se [Världsbehörigheter](../../world-permissions.md)) eller lämna listan tom.

## Testning [#test-it]

PlayerPicker är ett världsskript och kräver två spelare. Ladda upp världen och anslut med två klienter. Håll objektet `PlayerPicker` inom `Grab Radius` (1 m som standard) från den andra spelarens huvud och tryck på knappen för att ta grepp. Avståndet mäts från objektet och inte från spelaren som håller i det. På den andra klienten flyttas spelaren till objektet i varje bildruta och följer det när det bärs omkring. Tryck på knappen för att släppa greppet så upphör förflyttningen. Om `whitelist` har fyllts i, kontrollera att en spelare som saknas i listan inte kan lyfta andra spelare.

## Källkod [#source]

Hela skriptet finns i [`examples/ports/PlayerPicker/PlayerPicker.cs`](/assets/examples/ports/PlayerPicker/PlayerPicker.cs).
