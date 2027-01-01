---
title: Voorbeelden voor avatars
description: "Wat een WASM-script op een avatar in de huidige build van het spel wel en niet kan, en welke alternatieven er zijn."
tags: [wasm, examples, avatar]
sourceHash: "3f54925fe0f7"
---

Een avatarscript draait op elke client die de avatar laadt en toestaat dat de bijbehorende scripts worden uitgevoerd, ook op de clients van andere spelers. Standaard laat het contentfilter Scripts van een speler het script alleen draaien als die speler zelf of een vriend de avatar draagt, tenzij de speler de weergave van de avatar expliciet afdwingt (zie [Uitvoering van scripts per client](/wasm/runtime-lifecycle#who-runs-your-code)). In de huidige build van het spel kunnen avatarscripts maar weinig: bijna elke aanroep die een Unity-object benadert mislukt, zelfs bij onderliggende objecten van de eigen avatar. Lees de volgende sectie voordat een script voor een avatar wordt gebouwd. Een prop die aan de avatar is bevestigd, is meestal geschikter.

## Beschikbare aanroepen op avatars [#what-runs-on-an-avatar-today]

In de huidige build van het spel (public-scripting 27823568) behandelt het spel een avatarscript alsof het geen eigenaar heeft, en alle objecten, inclusief onderliggende objecten van de eigen avatar, als content van een ander. Daardoor treedt bij elke aanroep die een Unity-object uitleest of wijzigt een uitzondering op. Dat geldt voor `transform.position`, `Time.time`, `GetComponent`, `GameObject.SetActive` en bijna elk ander Unity-API-element, maar ook voor CVR-aanroepen zoals `Player.GetUsername`, `Player.GetUserId`, `LocalPlayer.Respawn` en de setters van `LocalPlayer.CharacterController`. De uitzonderingsmelding vermeldt het API-element en de reden, bijvoorbeeld `requires Any owner context, this script runs as None.` bij een leesactie of `requires Self scope, the target object is ExternalContent.` bij een schrijfactie. Dezelfde tekst verschijnt in het logbestand van het spel.

De volgende aanroepen werken nog wel.

| Beschikbaar op een avatar | Toelichting |
| --- | --- |
| `Debug.Log`, `Debug.LogWarning`, `Debug.LogError` | Schrijven naar het logbestand van het spel. |
| `Avatar.GetCurrentAvatar()`, `Avatar.GetWearer()` en de overige getters van `Player`, `Avatar`, `AvatarPoint`, `Prop` en `Portal` | Ook `Player.GetAllPlayers`, `GetRemotePlayers` en `GetNetworkId` werken. `GetUsername` en `GetUserId` werken niet. |
| `LocalPlayer.PlayerObject` en de getters van `LocalPlayer.CharacterController` | Bij de setters treedt een uitzondering op. |
| Uitlezen van `CVRInput` | Altijd de invoer van de speler op de betreffende client. |
| `Networking.SendMessage` en `Networking.OnReceiveMessage` | Werken, met de onderstaande beperking. |
| `WasmUtils.GetObjectContext()` | Geeft `Avatar` terug. De CCK legt de waarde vast bij het bouwen van het script. |
| `WasmUtils.GetOwnerContext()` | Geeft op elke client `None` terug, waardoor geen onderscheid mogelijk is tussen de speler die de avatar draagt en andere spelers die deze zien. |

Vergelijk `Avatar.GetCurrentAvatar().GetWearer()` met `LocalPlayer.PlayerObject` om te bepalen wie de avatar draagt. Beide aanroepen werken op een avatar.

Netwerkcommunicatie is slechts beperkt bruikbaar. De kopie van de avatar bij de speler die deze draagt en de kopieën op alle andere clients worden onderling niet als hetzelfde object herkend. Berichten van de kopie bij de speler die de avatar draagt komen daarom niet bij de overige kopieën aan, en omgekeerd komen berichten aan die kopie ook niet aan. De kopieën op de clients van twee andere spelers kunnen elkaar wel bereiken. [Netwerkcommunicatie](/wasm/networking/#batching-and-flushing) legt uit hoe het spel kopieën aan elkaar koppelt.

Elke pagina in het [typenoverzicht](/wasm/api/types/) vermeldt welke API-elementen op avatars werken. Test avatarscripts ook in het spel zelf, naast het testen in de editor.

## Beoogde werking van avatarscripts [#what-avatar-scripts-are-meant-to-do]

De CCK-module beschrijft avatarscripts die de speler die de avatar draagt (`Self`) kunnen onderscheiden van andere spelers (`Other`) en objecten binnen de eigen avatar kunnen wijzigen. In de huidige build van het spel krijgen avatarscripts die context nog niet. Gebruik daarom voor zichtbare veranderingen of netwerksynchronisatie een prop en beperk avatarscripts tot de aanroepen in de bovenstaande tabel.

## Niet-beschikbare functies [#what-avatar-scripts-cannot-do]

`FileStorage`, `WorldPermissions`, `WorldSettings` en `World` zijn alleen beschikbaar in werelden. Op een avatar compileert de aanroep wel, maar doet die niets en geeft die een standaardwaarde terug. `OnWorldPermissionsChanged` wordt nooit geactiveerd op de kopieën van een avatar bij andere spelers. In de huidige build van het spel ontvangt de kopie bij de speler die de avatar draagt wel de keuzes voor de wereld, maar kan die nog altijd geen rechten aanvragen of `FileStorage` gebruiken (zie [Wereldrechten](/wasm/world-permissions/#props-and-avatars)). Het aanmaken van objecten (`Instantiate`, `AddComponent`, `new GameObject()` en dergelijke) en Unity-typen die alleen in werelden beschikbaar zijn, zoals `Graphics`, `ComputeShader` en `Input`, werken op dezelfde manier. Bij alle overige aanroepen die een Unity-object benaderen treedt een uitzondering op, zoals hierboven beschreven. Beperk avatarscripts daarom tot de aanroepen in de tabel.

Er is geen API voor opslag op avatars. De toestand blijft dus alleen bewaard zolang de avatar geladen is. `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause` en `OnGUI` worden bij geen enkel script aangeroepen ([Gebeurtenissen](/wasm/events/) vermeldt welke gebeurtenissen wel beschikbaar zijn).

## Werkwijze binnen de beperkingen [#working-with-these-limits]

Voor eenvoudige schakelaars is geen script nodig. Via Advanced Settings van de avatar kunnen objecten worden getoond en verborgen, en het spel synchroniseert de stand voor alle spelers die de avatar zien.

Voor zichtbare veranderingen of netwerksynchronisatie is een prop die met een `CVR Attachment` aan de avatar is bevestigd geschikter. Op een prop werkt `SetActive` voor de onderliggende objecten van de prop op elke client die het script uitvoert, onderscheidt `WasmUtils.GetOwnerContext()` de speler die de prop heeft gespawnd en bereiken berichten elke kopie van het script. Het voorbeeld [Schakelaar voor accessoires](/wasm/examples/avatar/accessory-toggle/) laat precies deze aanpak zien.

Een script op de avatar draait op elke client die dit toestaat. Gebruik de bovenstaande controle van de speler die de avatar draagt voor handelingen die slechts eenmaal mogen plaatsvinden. Reageer ook alleen op `CVRInput` op de client van die speler, omdat de waarde op andere clients de invoer van de betreffende andere speler bevat.

## Testen [#test-it]

Upload de avatar (of gebruik Build & Test in de CCK, waarmee de avatar alleen op de eigen client wordt geladen), draag de avatar en open het logbestand van het spel zoals beschreven bij [Logbestanden van het spel](/logs/). Elke mislukte aanroep levert een regel met een uitzondering op. Ga met een tweede client dezelfde instantie binnen om te zien wat andere spelers te zien krijgen. Het script draait immers afzonderlijk op elke client. Op de client van een vriend draait een eigen kopie van het script. De client van een speler buiten de vriendenlijst laat zien wat de meeste spelers krijgen, namelijk met het standaardfilter Scripts helemaal geen kopie van het script.

## Voorbeeld in deze sectie [#example-in-this-section]

[Schakelaar voor accessoires](/wasm/examples/avatar/accessory-toggle/) laat zien hoe accessoires in de huidige build van het spel aan- en uitgezet kunnen worden, via een schakelaar in Advanced Settings zonder script of via een prop met een script die aan de avatar wordt bevestigd en de keuze synchroniseert voor spelers bij wie het script draait.

## Verwante onderwerpen [#related]

[Rechten](/wasm/permissions/) behandelt het toegangsmodel, [Netwerkcommunicatie](/wasm/networking/) beschrijft het bereiken van andere clients en [CVR-invoer](/wasm/api/cvr-input/) gaat in op de regels voor het lezen en schrijven van invoer.
