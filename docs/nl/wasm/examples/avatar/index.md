---
title: Voorbeelden voor avatars
description: "Wat een WASM-script op een avatar in de huidige build kan doen en hoe je omgaat met de beperkingen."
tags: [wasm, examples, avatar]
sourceHash: "86c3497fd889"
---

Een avatarscript draait op elke client die de avatar laadt, dus ook bij andere spelers. Avatarmodules gebruiken dezelfde bindings als props. Op avatars zijn `FileStorage`, `WorldPermissions`, `WorldSettings` en `World` daarom lege stubs. In de huidige build krijgt het hoofdobject van een avatar bovendien geen scriptcontext. Elke aanroep met een toegangscontrole geeft daardoor een uitzondering. Lees het volgende gedeelte voordat je iets voor een avatar bouwt.

## Stand van zaken in 4.0.3-Preview.2-WASM

In de huidige build wijst `CVRScriptContext` alleen een context toe aan hoofdobjecten met `CVRSpawnable` (prop) of `CVRWorld` (wereld). Het hoofdobject van een avatar (`CVRAvatar`) krijgt `None` als objectcontext en als eigenaarscontext. Elke binding die een toegangscontrole uitvoert, geeft daardoor een `WasmAccessDeniedException`. `None` voldoet aan geen enkele vereiste eigenaarscontext, zelfs niet aan `Any`.

Dat geldt voor alle Unity-leden behalve `Debug.Log*`, `Object.ToString` en `Object.GetHashCode`. Onder meer `transform.position`, `Time.time` en `GetComponent` geven dus een uitzondering. Hetzelfde geldt voor CVR-aanroepen met een toegangscontrole, zoals `Player.GetUsername`, `LocalPlayer.Respawn` en `Avatar.SetCollisionExcludeLayers`. Objecten binnen de avatar vallen buiten de scope `Self`. Schrijfacties zoals `GameObject.SetActive` op de eigen onderliggende objecten worden daarom geweigerd. `WasmUtils.GetOwnerContext()` geeft `None` terug waar je `Self` of `Other` zou verwachten.

Aanroepen zonder toegangscontrole werken wel. Je kunt `Debug.Log`, `Networking.*`, `Avatar.GetCurrentAvatar()` en `Avatar.GetWearer()` gebruiken, net als de overige getters van `Player`, `Avatar`, `AvatarPoint`, `Prop` en `Portal`, `LocalPlayer.PlayerObject` en de getters van `LocalPlayer.CharacterController`. Je kunt ook `CVRInput` uitlezen. Vergelijk `Avatar.GetCurrentAvatar().GetWearer()` met `LocalPlayer.PlayerObject` om te zien of de lokale speler de avatar draagt. Beide aanroepen slaan de toegangscontrole over.

Ook aanroepen naar `Networking` werken, maar het bereik is beperkt. Het netwerk-ID is afgeleid van de naam van het hoofdobject. Op de client van de speler die de avatar draagt, heet het spelerobject `_PLAYERLOCAL`. Bij andere spelers is dat object vernoemd naar het gebruikers-ID van de speler die de avatar draagt. Daardoor heeft diens eigen kopie van de avatar een ander netwerk-ID dan de andere kopieën. Berichten van die speler bereiken de andere kopieën niet, en berichten aan diens eigen kopie komen nooit aan. [Netwerkcommunicatie](/wasm/networking/#batching-and-flushing) legt uit hoe dit ID wordt gebruikt.

Op elke pagina in het [typenoverzicht](/wasm/api/types/) staat welke leden werken op avatars. Test avatarscripts op de huidige client voordat je erop vertrouwt. De rest van deze pagina en de voorbeelden beschrijven de beoogde werkwijze zodra avatarcontexten werken.

## Wat avatarscripts moeten kunnen

Dit is het beoogde gedrag. In de huidige build geven de aanroepen naar de hiërarchie hieronder een uitzondering en geeft `WasmUtils.GetOwnerContext()` op elke client `None` terug.

Een avatarscript kan zijn eigen hiërarchie uitlezen en wijzigen, waaronder `transform`, onderliggende objecten van het type `GameObject` en hun componenten. Het reageert op Unity-gebeurtenissen in de levenscyclus (`Awake`, `Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`) en op trigger- en botsingsgebeurtenissen van de eigen colliders. Het kan ook spelgebeurtenissen van CVR ontvangen, zoals `OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnInstanceOwnerChange` (bij een wisseling van instantie-eigenaar, al geeft `Networking.GetInstanceOwner()` in de huidige build geen echte speler terug) en `OnInputReady`.

Met `WasmUtils.GetOwnerContext()` kan het script bepalen wie de avatar draagt. De aanroep hoort `Self` terug te geven op de client van de speler die de avatar draagt en `Other` op de clients van andere spelers. Het script verstuurt en ontvangt netwerkberichten via `WasmScripting.Networking`. In de huidige build komen daarmee geen berichten over tussen de eigen kopie van de avatar en die van andere spelers. Het script leest invoer via `CVR.CVRInput`. De waarden komen altijd van de lokale speler en schrijfacties via `CVRInput.Set*` hebben alleen effect in wereld-VM's.

## Wat avatarscripts niet kunnen

Voor avatars zijn `FileStorage`, `WorldPermissions`, `WorldSettings` en `World` niet gebonden. Aanroepen naar die typen doen stilzwijgend niets. Ook de Unity-typen die alleen voor werelden bedoeld zijn (`Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input`) zijn onbeschikbaar.

De scopecontrole verhindert dat een avatarscript objecten buiten het eigen hoofdobject wijzigt. Een avatarscript ontvangt ook nooit `OnWorldPermissionsChanged`, want die gebeurtenis wordt alleen in wereld-VM's doorgegeven.

## Omgaan met deze beperkingen

In de huidige build geeft `WasmUtils.GetOwnerContext()` op een avatar `None` terug, waardoor een controle op `== Self` nooit slaagt. Vergelijk één keer in `Start` de waarde van `Avatar.GetCurrentAvatar().GetWearer()` met `LocalPlayer.PlayerObject` en bewaar de uitkomst. Zo weet je of de lokale speler de avatar draagt.

Gebruik een prop voor alles wat zichtbaar moet zijn of via het netwerk moet lopen. Een prop die met `CVR Attachment` aan de avatar vastzit, kan `SetActive` op de eigen onderliggende objecten aanroepen en tussen clients synchroniseren. Voor eenvoudig aan- en uitzetten volstaat Advanced Settings van de avatar.

Cosmetische code draait op elke client. Laat logica die maar één keer mag draaien over aan de speler die de avatar draagt. Gebruik de controle hierboven om te bepalen of je dure code of code die wijzigingen voor iedereen doorvoert moet uitvoeren. Doe hetzelfde voor invoer. Op de client van een andere speler geeft `CVRInput` de invoer van die speler terug. Verwerk de invoer daarom alleen op de client van de speler die de avatar draagt.

Koppel de UI met opgeslagen UnityEvent-aanroepen aan `public` methoden met `[ExternallyVisible]`. Zet `[WasmSerialized]` op privévelden waarvan je de waarde in de Inspector instelt, zoals de schakelstand of de index van een accessoire.

## Veelgemaakte fouten

Een avatarscript kan de toestand van de wereld niet wijzigen, want de scopecontroles weigeren dat. Ook met een referentie naar een transform in andere content kun je die transform om dezelfde reden niet wijzigen. Zelfs uitlezen hangt af van het scopemasker van de binding.

Er is geen opslag-API voor avatars. De toestand blijft alleen behouden zolang de avatar geladen is. Ook `OnApplicationQuit`, `OnGUI` en `OnApplicationFocus` worden niet doorgegeven. In [Gebeurtenissen](/wasm/events/) staat welke gebeurtenissen je vanaf een avatar kunt afhandelen.

## Het voorbeeld

[Accessoires aan- en uitzetten](/wasm/examples/avatar/accessory-toggle/) laat zien hoe je in de huidige build accessoires wisselt. Je kunt een Toggle in Advanced Settings gebruiken zonder script, of een prop met een script aan de avatar vastmaken en de keuze met alle andere spelers synchroniseren.

## Zie ook

[Rechten](/wasm/permissions/) beschrijft het toegangsmodel, [Netwerkcommunicatie](/wasm/networking/) legt uit hoe je andere clients bereikt en [CVR-invoer](/wasm/api/cvr-input/) behandelt de regels voor het lezen en schrijven van invoer.
