---
title: Eksempler til avatarer
description: "Muligheder og begrænsninger for WASM-scripts på avatarer i det nuværende klientbuild samt alternative fremgangsmåder."
tags: [wasm, examples, avatar]
sourceHash: "3f54925fe0f7"
---

Et avatarscript kører på alle klienter, der indlæser avataren og tillader dens scripts, også hos andre spillere end den, der bruger avataren. Som standard tillader indholdsfilteret Scripts kun, at scriptet kører hos spilleren selv og spillerens venner, medmindre en anden spiller gennemtvinger visning af avataren (se [Hvem kører din kode](/wasm/runtime-lifecycle#who-runs-your-code)). Mulighederne for avatarscripts er meget begrænsede i det nuværende klientbuild. Næsten alle kald til Unity-objekter fejler, selv på avatarens egne underobjekter. Læs næste afsnit, før du bygger noget på en avatar, da en prop fastgjort til avataren som regel er bedre egnet til scriptet.

## Understøttelse på avatarer i det nuværende klientbuild [#what-runs-on-an-avatar-today]

I det nuværende klientbuild (public-scripting 27823568) behandler spillet et avatarscript som ejerløst og alle objekter, også avatarens egne underobjekter, som andre spilleres indhold. Alle kald, der læser eller skriver til et Unity-objekt, kaster derfor en undtagelse. Det gælder `transform.position`, `Time.time`, `GetComponent`, `GameObject.SetActive` og næsten alle andre Unity-medlemmer samt CVR-kald som `Player.GetUsername`, `Player.GetUserId`, `LocalPlayer.Respawn` og skrivemetoderne på `LocalPlayer.CharacterController`. Fejlmeddelelsen angiver medlemmet og årsagen, f.eks. `requires Any owner context, this script runs as None.` ved læsning eller `requires Self scope, the target object is ExternalContent.` ved skrivning. Spillets log viser samme tekst.

Følgende kald virker stadig.

| Virker på avatarer | Bemærkninger |
| --- | --- |
| `Debug.Log`, `Debug.LogWarning`, `Debug.LogError` | Skriver til spillets log. |
| `Avatar.GetCurrentAvatar()`, `Avatar.GetWearer()` og de øvrige læsemetoder på `Player`, `Avatar`, `AvatarPoint`, `Prop` og `Portal` | Omfatter også `Player.GetAllPlayers`, `GetRemotePlayers` og `GetNetworkId`. `GetUsername` og `GetUserId` virker ikke. |
| `LocalPlayer.PlayerObject` og læsemetoderne på `LocalPlayer.CharacterController` | Skrivemetoderne kaster en undtagelse. |
| Læsning af `CVRInput` | Afspejler altid den lokale spillers input. |
| `Networking.SendMessage` og `Networking.OnReceiveMessage` | Begge virker, dog med begrænsningen beskrevet nedenfor. |
| `WasmUtils.GetObjectContext()` | Returnerer `Avatar`. Værdien fastlægges, når CCK bygger scriptet. |
| `WasmUtils.GetOwnerContext()` | Returnerer `None` på alle klienter og kan derfor ikke skelne mellem spilleren, der bruger avataren, og en spiller, der ser den. |

Sammenlign `Avatar.GetCurrentAvatar().GetWearer()` med `LocalPlayer.PlayerObject` for at afgøre, om den lokale spiller bruger avataren. Begge kald virker på en avatar.

Netværkskommunikationen er også begrænset. Spillerens egen kopi af avataren og kopierne på alle andre klienter genkender ikke hinanden som samme objekt. Beskeder fra spillerens egen kopi når derfor aldrig frem til de øvrige kopier, og beskeder til spillerens egen kopi kommer heller aldrig frem. Kopier af avataren på to andre spilleres klienter kan udveksle beskeder. [Netværk](/wasm/networking/#batching-and-flushing) beskriver, hvordan kopierne knyttes sammen.

Hver side i [typereferencen](/wasm/api/types/) angiver, hvilke medlemmer der virker på avatarer. Afprøv avatarscripts i selve spillet ud over i editoren.

## Tilsigtede funktioner for avatarscripts [#what-avatar-scripts-are-meant-to-do]

CCK-modulet beskriver avatarscripts, der kan skelne mellem spilleren, der bruger avataren (`Self`), og de spillere, der ser den (`Other`), samt ændre objekter i deres egen avatar. Det nuværende klientbuild giver endnu ikke avatarscripts den kontekst. Læg derfor funktioner, der ændrer noget synligt eller kræver netværkskommunikation, i en prop, og begræns avatarscripts til kaldene i tabellen ovenfor.

## Begrænsninger for avatarscripts [#what-avatar-scripts-cannot-do]

`FileStorage`, `WorldPermissions`, `WorldSettings` og `World` er forbeholdt verdener. Kald til dem på avatarer kompilerer, men gør intet og returnerer standardværdier. `OnWorldPermissionsChanged` kører aldrig på andre spilleres kopier af en avatar. I det nuværende klientbuild modtager spillerens egen kopi dog verdenens tilladelsesvalg, men den kan stadig hverken anmode om tilladelser eller bruge `FileStorage` (se [Verdenstilladelser](/wasm/world-permissions/#props-and-avatars)). Oprettelse af objekter (`Instantiate`, `AddComponent`, `new GameObject()` og lignende) og Unity-typer, der er forbeholdt verdener, f.eks. `Graphics`, `ComputeShader` og `Input`, fungerer på samme måde. Alle øvrige kald til Unity-objekter kaster en undtagelse som beskrevet ovenfor, så hold avatarscripts til kaldene i tabellen.

Avatarer har ingen API til lagring, så tilstanden bevares kun, så længe avataren er indlæst. Spillet kalder aldrig `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause` eller `OnGUI` på noget script ([Hændelser](/wasm/events/) viser, hvilke hændelser du kan lytte efter).

## Metoder til det nuværende klientbuild [#working-with-these-limits]

Enkle til- og fravalg kræver slet ikke et script. Avatarens Advanced Settings viser og skjuler objekter, og spillet synkroniserer tilstanden hos alle, der ser avataren.

Funktioner, der ændrer noget synligt eller kræver netværkskommunikation, fungerer bedre i en prop, der er fastgjort til avataren med `CVR Attachment`. På en prop virker `SetActive` på proppens egne underobjekter på alle klienter, der kører scriptet. `WasmUtils.GetOwnerContext()` skelner spilleren, der spawnede proppen, fra de øvrige, og beskeder når frem til alle kopier af scriptet. Det viser eksemplet [Til- og fravalg af avatartilbehør](/wasm/examples/avatar/accessory-toggle/).

Hvis du beholder et script på avataren, så husk, at det kører på alle klienter, der tillader det. Brug kontrollen af, hvem der bruger avataren, ovenfor til at begrænse handlinger, der kun skal ske én gang. Reagér kun på `CVRInput` på klienten hos spilleren, der bruger avataren, da det ellers afspejler input fra den spiller, der ser den.

## Afprøvning [#test-it]

Upload avataren (eller brug Build & Test i CCK, som kun indlæser den på din egen klient), tag den på, og åbn spillets log som beskrevet under [Spillets log](/logs/). Hvert fejlslagent kald efterlader en linje med en undtagelse i loggen. Tilslut en anden klient til samme instans for at se, hvad andre spillere oplever, da scriptet kører separat på hver klient. På en vens klient kan du se en anden spillers kopi af scriptet. På en klient, der ikke tilhører en ven, kan du se, hvad de fleste andre spillere oplever. Med standardfilteret Scripts indlæser deres klient slet ingen kopi af scriptet.

## Eksempel i dette afsnit [#example-in-this-section]

[Til- og fravalg af avatartilbehør](/wasm/examples/avatar/accessory-toggle/) viser, hvordan tilbehør kan vises og skjules i det nuværende klientbuild, enten med en Toggle i Advanced Settings uden script eller med en prop fastgjort til avataren, hvis script synkroniserer tilbehøret hos de spillere, der kører det.

## Relaterede sider [#related]

[Tilladelser](/wasm/permissions/) beskriver adgangsmodellen, [Netværk](/wasm/networking/) beskriver kommunikationen med andre klienter, og [CVR Input](/wasm/api/cvr-input/) gennemgår reglerne for læsning og skrivning af input.
