---
title: Portering av PlayerPicker
description: En portering av Reimajos PickingAvatarsUp (VRChat Udon) till CVR WASM där den upplyfta spelaren följer den som lyfter med hjälp av nätverksmeddelanden.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/PlayerPicker/PlayerPicker.cs
sourceHash: "d088020e9d6e"
---

Originalet lyfter en annan spelare genom att mäta avståndet från händerna till spelarens skelettben och teleportera spelarens origo varje bildruta. I CVR WASM kan varje klient bara flytta sin egen lokala spelare, så porteringen vänder på förloppet. Spelaren som lyfter sänder ut ett meddelande om att greppet har tagits. Den upplyfta spelarens skript flyttar sedan sin egen spelare mot den som lyfter. Det ser fortfarande ut som ett lyft och håller sig inom säkerhetsgränsen.

## Vad går att portera?

| Funktion | Går att portera? |
| --- | --- |
| Hitta närmaste spelare inom en radie | Ja, med `Player.GetRemotePlayers()` + `GetViewPoint().GetPointPosition()` |
| Flytta den upplyfta spelaren | Ja, via ett meddelande. Spelaren flyttar sig själv med `LocalPlayer.CharacterController.SetPosition()` |
| Lista över tillåtna användare | Ja, som en kommaseparerad lista med användar-ID:n |
| Mäta avståndet från handen till skelettbenen | Nej, fjärrspelares skelettben är inte tillgängliga. Blickpunkten används som approximation |
| Simulerad markkontakt från originalet | Nej, den behövs inte i CVR |
| Omfattande loggning och händelser | Nej, det har inte porterats |

## Så fungerar porteringen

Porteringen använder två nätverksmeddelanden.

| Tagg | Meddelandedata | Riktning | Effekt hos mottagaren |
| --- | --- | --- | --- |
| `MSG_HOLD` | målets nätverks-ID | den som lyfter → målet | målet sätter `beingHeld = true` och börjar flytta sig självt |
| `MSG_RELEASE` | målets nätverks-ID | den som lyfter → målet | målet sätter `beingHeld = false` och slutar flytta sig självt |

På målets klient flyttar `LateUpdate` den lokala spelaren till den lyftande spelarens transformkomponent varje bildruta. Skriptet nollställer först hastigheten och anropar sedan `SetPosition` och `SignalDiscontinuity`. Målets klient sköter hela förflyttningen med sin egen skrivrätt.

## Därför behöver du vända på förloppet

I originalet flyttas den upplyfta spelaren av den lyftande spelarens klient. I CVR flyttar `LocalPlayer.CharacterController` bara spelaren på den klient som gör anropet. Använd samma upplägg varje gång en spelare ska få en annan spelare att förflyttas. På sidan om [nätverk](../../networking.md) beskrivs meddelandemodellen närmare.

## Koppla komponenterna

1. Lägg till `PlayerPicker` på greppets utlösarvolym eller på rotobjektet för en handhållen prop.
2. Koppla en CCK-knapp eller utlösarvolym till `OnGrabClicked()` och `OnReleaseClicked()`.
3. Mottagaren behöver ingen extra konfiguration. Världsskriptet körs på varje klient, så målets kopia av `PlayerPicker` tar emot meddelandet och flyttar sin lokala spelare.
4. Lämna `whitelist` tom om du vill tillåta alla, eller fyll i en kommaseparerad lista med användar-ID:n. När listan används anropas `GetUserId()`. Metoden ger ett GUID med enbart nollor om användaren inte har beviljat världsbehörigheten `AccessUserIdentity`. Begär därför behörigheten en gång vid start (se [Världsbehörigheter](../../world-permissions.md)) eller lämna listan tom.

## Källa

Hela skriptet finns i [`examples/ports/PlayerPicker/PlayerPicker.cs`](/assets/examples/ports/PlayerPicker/PlayerPicker.cs).
