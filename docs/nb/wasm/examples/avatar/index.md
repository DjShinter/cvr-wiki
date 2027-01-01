---
title: Eksempler for avatarer
description: "Muligheter og begrensninger for WASM-skript på avatarer i gjeldende spillbuild, og alternative løsninger."
tags: [wasm, examples, avatar]
sourceHash: "3f54925fe0f7"
---

Et avatarskript kjører på alle klienter som laster inn avataren og tillater at skriptene kjøres, også hos andre spillere enn den som bruker avataren. Med standardinnstillingen for Scripts-filteret kjøres skriptet bare hvis avataren brukes av den lokale spilleren eller en av spillerens venner, med mindre spilleren velger å tvinge visning av avataren (se [Hvem kjører koden din](/wasm/runtime-lifecycle#who-runs-your-code)). I gjeldende spillbuild kan avatarskript gjøre svært lite, fordi nesten alle kall som berører Unity-objekter, mislykkes, også på avatarens egne underordnede objekter. Les neste avsnitt før du lager noe med skript på en avatar. Ofte er det bedre å legge skriptet på en prop som festes til avataren.

## Tilgjengelige kall på avatarer i dag [#what-runs-on-an-avatar-today]

I gjeldende spillbuild (public-scripting 27823568) behandler spillet avatarskript som skript uten eier, og alle objekter regnes som en annens innhold, også avatarens egne underordnede objekter. Alle kall som leser eller skriver til Unity-objekter, kaster dermed unntak. Det gjelder `transform.position`, `Time.time`, `GetComponent`, `GameObject.SetActive` og nesten alle andre Unity-medlemmer, i tillegg til CVR-kall som `Player.GetUsername`, `Player.GetUserId`, `LocalPlayer.Respawn` og settermetodene i `LocalPlayer.CharacterController`. Unntaksmeldingen angir medlemmet og årsaken, for eksempel `requires Any owner context, this script runs as None.` ved lesing eller `requires Self scope, the target object is ExternalContent.` ved skriving. Samme tekst vises i spilloggen.

Følgende kall fungerer fortsatt:

| Fungerer på avatarer | Merknader |
| --- | --- |
| `Debug.Log`, `Debug.LogWarning`, `Debug.LogError` | Skriver til spilloggen. |
| `Avatar.GetCurrentAvatar()`, `Avatar.GetWearer()` og de øvrige lesemetodene for `Player`, `Avatar`, `AvatarPoint`, `Prop` og `Portal` | Omfatter `Player.GetAllPlayers`, `GetRemotePlayers` og `GetNetworkId`. `GetUsername` og `GetUserId` fungerer ikke. |
| `LocalPlayer.PlayerObject` og lesemetodene i `LocalPlayer.CharacterController` | Settermetodene kaster unntak. |
| Lesing fra `CVRInput` | Inndata kommer alltid fra den lokale spilleren. |
| `Networking.SendMessage` og `Networking.OnReceiveMessage` | Kallene fungerer med begrensningen nedenfor. |
| `WasmUtils.GetObjectContext()` | Returnerer `Avatar`. CCK fastsetter verdien når skriptet bygges. |
| `WasmUtils.GetOwnerContext()` | Returnerer `None` på alle klienter og kan dermed ikke skille spilleren som bruker avataren, fra dem som ser den. |

For å finne ut om skriptet kjører hos spilleren som bruker avataren, sammenligner du `Avatar.GetCurrentAvatar().GetWearer()` med `LocalPlayer.PlayerObject`. Begge kallene fungerer på avatarer.

Nettverkskommunikasjonen har en vesentlig begrensning. Avatarkopien på spillerens egen klient og kopiene hos alle andre gjenkjenner ikke hverandre som samme objekt. Meldinger fra spillerens egen kopi når derfor aldri de andre kopiene, og meldinger til den kommer heller ikke frem. Kopiene på klientene til to spillere som ser avataren, kan kommunisere med hverandre. [Nettverk](/wasm/networking/#batching-and-flushing) forklarer hvordan kopiene knyttes til hverandre.

Hver side i [typereferansen](/wasm/api/types/) markerer hvilke medlemmer som fungerer på avatarer. Test avatarskript i selve spillet i tillegg til i Unity-editoren.

## Tiltenkte funksjoner for avatarskript [#what-avatar-scripts-are-meant-to-do]

CCK-modulen beskriver avatarskript som kan skille spilleren som bruker avataren (`Self`), fra dem som ser den (`Other`), og endre objekter i sin egen avatar. I gjeldende spillbuild får avatarskript ennå ikke denne konteksten. Bruk derfor en prop til synlige endringer og nettverkssynkronisering, og hold deg til kallene i tabellen ovenfor når du skriver avatarskript.

## Begrensninger for avatarskript [#what-avatar-scripts-cannot-do]

`FileStorage`, `WorldPermissions`, `WorldSettings` og `World` er forbeholdt verdener. Kallene kompilerer i avatarskript, men har ingen virkning og returnerer standardverdier. `OnWorldPermissionsChanged` kjøres aldri på andre spilleres kopier av avataren. I gjeldende spillbuild mottar kopien hos spilleren som bruker avataren, valgene for verdenstillatelsene, men kan fortsatt verken be om tillatelser eller bruke `FileStorage` (se [Verdenstillatelser](/wasm/world-permissions/#props-and-avatars)). Det samme gjelder oppretting av objekter (`Instantiate`, `AddComponent`, `new GameObject()` og lignende) og Unity-typer som er forbeholdt verdener, for eksempel `Graphics`, `ComputeShader` og `Input`. Alle øvrige kall som berører Unity-objekter, kaster unntak som beskrevet ovenfor. Hold derfor avatarskript til kallene i tabellen.

Det finnes ikke noe lagrings-API for avatarer, så tilstanden bevares bare så lenge avataren er lastet inn. `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause` og `OnGUI` kalles aldri på noen skript (se [Hendelser](/wasm/events/) for hendelsene du kan lytte til).

## Løsninger innenfor begrensningene [#working-with-these-limits]

Enkle vekslevalg krever ingen skript. Avatarens Advanced Settings viser og skjuler objekter, og spillet synkroniserer valgene for alle som ser avataren.

Bruk helst en prop festet til avataren med en `CVR Attachment` til alt som skal vises eller synkroniseres over nettverket. I en prop fungerer `SetActive` på proppens egne underordnede objekter på alle klienter som kjører skriptet. Med `WasmUtils.GetOwnerContext()` kan skriptet identifisere spilleren som satte ut proppen, og meldingene kommer frem til alle kopiene av skriptet. Eksemplet [Tilbehørsvalg for avatarer](/wasm/examples/avatar/accessory-toggle/) viser akkurat dette.

Hvis du beholder et skript på avataren, må du huske at det kjøres på alle klienter som tillater det. Bruk sjekken ovenfor til å sørge for at handlinger som bare skal skje én gang, utføres på klienten til spilleren som bruker avataren. Reager også bare på `CVRInput` på denne klienten, siden verdiene på andre klienter beskriver spillerne som ser avataren.

## Testing [#test-it]

Last opp avataren (eller bruk Build & Test i CCK, som bare laster den inn på din egen klient), ta den i bruk og åpne spilloggen som beskrevet i [Spillogger](/logs/). Hvert mislykkede kall etterlater en linje med en unntaksmelding. Bli med i en instans med en annen klient for å se hva andre spillere får, siden skriptet kjøres separat på hver klient. En venns klient lar deg se kopien av skriptet hos en spiller som ser avataren. En klient som tilhører en spiller du ikke er venn med, viser hva de fleste andre spillere får. Med standardinnstillingen for Scripts får de ingen kopi av skriptet.

## Eksempel i denne delen [#example-in-this-section]

[Tilbehørsvalg for avatarer](/wasm/examples/avatar/accessory-toggle/) viser hvordan du kan veksle mellom tilbehørsobjekter i gjeldende spillbuild, enten med et vekslevalg i Advanced Settings uten skript, eller med en prop festet til avataren med et skript som synkroniserer valget for dem som kjører det.

## Relaterte emner [#related]

[Tillatelser](/wasm/permissions/) beskriver tilgangsmodellen, [Nettverk](/wasm/networking/) forklarer kommunikasjon med andre klienter, og [CVR Input](/wasm/api/cvr-input/) gir reglene for lesing og skriving av inndata.
