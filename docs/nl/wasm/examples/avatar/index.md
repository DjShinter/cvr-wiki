---
title: Voorbeelden voor avatars
description: "De mogelijkheden van WASM-scripts op avatars in de huidige build en manieren om met de beperkingen om te gaan."
tags: [wasm, examples, avatar]
sourceHash: "d8da6dcc54a7"
---

Een avatarscript draait op elke client die de avatar laadt, ook bij andere spelers. Omdat avatarmodules dezelfde bindings gebruiken als props, zijn `FileStorage`, `WorldPermissions`, `WorldSettings` en `World` op avatars lege stubs. In de huidige build krijgt het hoofdobject van een avatar bovendien helemaal geen scriptcontext, waardoor elke aanroep met een toegangscontrole tot een uitzondering leidt. Lees daarom het volgende gedeelte voordat er een script voor een avatar wordt gemaakt.

## Stand van zaken in 4.0.3-Preview.2-WASM [#current-state-on-403-preview2-wasm]

In de huidige build (public-scripting, 8 december 2026, build 27217775, de stabiele release 2026.4.0 met scripting) kent `CVRScriptContext` alleen een context toe aan hoofdobjecten met `CVRSpawnable` (prop) of `CVRWorld` (wereld). Het hoofdobject van een avatar (`CVRAvatar`) krijgt voor de objectcontext en de eigenaarscontext de waarde `None`. Daardoor leidt elke aanroep via een binding die een toegangscontrole uitvoert tot een `WasmAccessDeniedException`, want `None` komt met geen enkele vereiste eigenaarscontext overeen, zelfs niet met `Any`.

Dit geldt voor alle API-elementen van Unity behalve `Debug.Log*`, `Object.ToString` en `Object.GetHashCode`. Aanroepen zoals `transform.position`, `Time.time` en `GetComponent` leiden dus tot een uitzondering, net als CVR-aanroepen met een toegangscontrole, zoals `Player.GetUsername`, `LocalPlayer.Respawn` en `Avatar.SetCollisionExcludeLayers`. Omdat objecten binnen de avatar niet als onderdeel van de scope `Self` gelden, weigert de toegangscontrole ook schrijfacties op eigen onderliggende objecten, zoals `GameObject.SetActive`. `WasmUtils.GetOwnerContext()` geeft `None` terug in plaats van `Self` of `Other`.

Aanroepen zonder toegangscontrole blijven werken. Daaronder vallen `Debug.Log`, `Networking.*`, `Avatar.GetCurrentAvatar()` en `Avatar.GetWearer()`, evenals de overige getters van `Player`, `Avatar`, `AvatarPoint`, `Prop` en `Portal`, `LocalPlayer.PlayerObject` en de getters van `LocalPlayer.CharacterController`. Ook `CVRInput` is uit te lezen. Vergelijk `Avatar.GetCurrentAvatar().GetWearer()` met `LocalPlayer.PlayerObject` om vast te stellen of de lokale speler de avatar draagt. Geen van beide aanroepen voert een toegangscontrole uit.

Aanroepen naar `Networking` werken, maar bereiken niet alle kopieën van de avatar. Het netwerk-ID is afgeleid van de naam van het hoofdobject. Dat spelerobject heet op de eigen client `_PLAYERLOCAL`, terwijl het op alle overige clients is genoemd naar het gebruikers-ID van de speler die de avatar draagt. De eigen kopie krijgt daardoor een ander netwerk-ID dan de overige kopieën, waardoor berichten van die speler de overige kopieën niet bereiken en berichten aan de eigen kopie evenmin aankomen. In [Netwerkcommunicatie](/wasm/networking/#batching-and-flushing) staat hoe het spel dat netwerk-ID gebruikt.

Elke pagina in het [typenoverzicht](/wasm/api/types/) geeft aan welke API-elementen op avatars werken. Test avatarscripts op de huidige client voordat ze worden ingezet. De verdere uitleg en voorbeelden gaan uit van de beoogde werkwijze zodra avatarcontexten werken. De huidige build ondersteunt die werkwijze nog niet volledig.

## Beoogde werking van avatarscripts [#what-avatar-scripts-are-meant-to-do]

Dit gedeelte beschrijft het gedrag waarvoor avatarscripts zijn ontworpen. Bij toegang tot de eigen hiërarchie treedt in de huidige build nog een uitzondering op en `WasmUtils.GetOwnerContext()` geeft op elke client `None` terug.

Een avatarscript kan de eigen hiërarchie uitlezen en wijzigen, waaronder `transform` en de onderliggende objecten van het type `GameObject` met hun componenten. Het script reageert op gebeurtenissen in de Unity-levenscyclus (`Awake`, `Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`) en op trigger- en botsingsgebeurtenissen van zijn eigen colliders. Daarnaast kan het spelgebeurtenissen van CVR afhandelen, zoals `OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnInstanceOwnerChange` (bij een wisseling van instantie-eigenaar, hoewel `Networking.GetInstanceOwner()` in de huidige build geen echte speler teruggeeft) en `OnInputReady`.

Met `WasmUtils.GetOwnerContext()` kan het script de speler die de avatar draagt onderscheiden van andere spelers. De aanroep hoort `Self` terug te geven op de client van de speler die de avatar draagt en `Other` op de clients van de overige spelers. Via `WasmScripting.Networking` kan het script netwerkberichten versturen en ontvangen, al komen die in de huidige build niet over tussen de eigen kopie van de avatar en de overige kopieën. Het script leest de invoer uit via `CVR.CVRInput`, dat altijd de waarden van de lokale speler levert. Schrijven via `CVRInput.Set*` heeft alleen effect in wereld-VM's.

## Niet-beschikbare functies [#what-avatar-scripts-cannot-do]

Omdat `FileStorage`, `WorldPermissions`, `WorldSettings` en `World` voor avatars geen bindings hebben, blijven aanroepen naar die typen zonder effect of melding. Ook Unity-typen die voorbehouden zijn aan werelden (`Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input`) zijn op avatars niet beschikbaar. De proplinker bevat wel één overload van `Graphics.DrawMeshInstanced` en `RenderParams.lightProbeProxyVolume`, maar aanroepen daarvan leiden op avatars door de toegangscontrole tot een uitzondering. Hetzelfde geldt voor de namen uit Unity 2022 die nu in props werken, zoals `Rigidbody.velocity` en `PhysicMaterial`.

De scopecontrole weigert wijzigingen aan objecten buiten de hiërarchie van het eigen hoofdobject. Een avatarscript ontvangt ook nooit `OnWorldPermissionsChanged`, omdat die gebeurtenis alleen in wereld-VM's optreedt.

## Werkwijze binnen de beperkingen [#working-with-these-limits]

In de huidige build geeft `WasmUtils.GetOwnerContext()` op een avatar `None` terug, zodat een controle op `== Self` altijd mislukt. Vergelijk in `Start` één keer de uitkomst van `Avatar.GetCurrentAvatar().GetWearer()` met `LocalPlayer.PlayerObject` om vast te stellen of de lokale speler de avatar draagt en bewaar de uitkomst van die vergelijking.

Gebruik een prop voor zichtbare wijzigingen of netwerkcommunicatie. Een prop die met `CVR Attachment` aan de avatar vastzit, kan `SetActive` op zijn eigen onderliggende objecten aanroepen en wijzigingen tussen clients synchroniseren. Voor eenvoudig aan- en uitzetten volstaat Advanced Settings van de avatar, zonder script.

Cosmetische code draait op elke client, terwijl logica die maar één keer mag draaien thuishoort op de client van de speler die de avatar draagt. Gebruik de bovenstaande controle om code die veel rekenkracht vraagt of de gedeelde toestand bepaalt alleen op die client uit te voeren. Verwerk ook invoer alleen op die client, omdat `CVRInput` op elke andere client de invoer van die andere speler levert.

Koppel de UI via opgeslagen UnityEvent-aanroepen aan `public` methoden met `[ExternallyVisible]`. Voorzie privévelden met een in de Inspector ingestelde waarde, zoals de schakelstand of de index van een accessoire, van `[WasmSerialized]`.

## Veelgemaakte fouten [#common-mistakes]

Een avatarscript kan de toestand van de wereld niet wijzigen, omdat de scopecontroles die wijzigingen weigeren. Om dezelfde reden is een Transform in andere content ook met een referentie niet te wijzigen. Zelfs voor het uitlezen bepaalt het scopemasker van elke binding of de aanroep is toegestaan.

Zonder opslag-API voor avatars blijft de toestand alleen bewaard zolang de avatar geladen is. Het spel geeft ook `OnApplicationQuit`, `OnGUI` en `OnApplicationFocus` niet door. In [Gebeurtenissen](/wasm/events/) staat welke gebeurtenissen een avatarscript wel kan afhandelen.

## Voorbeeld voor accessoires [#included-in-this-book]

[Schakelaar voor accessoires](/wasm/examples/avatar/accessory-toggle/) laat zien hoe accessoires in de huidige build aan en uit kunnen. Een Toggle in Advanced Settings werkt zonder script. Een prop die aan de avatar is bevestigd, kan met een script de gekozen stand met alle andere spelers synchroniseren.

## Verwante onderwerpen [#related]

[Rechten](/wasm/permissions/) beschrijft het toegangsmodel, [Netwerkcommunicatie](/wasm/networking/) legt uit hoe scripts andere clients bereiken en [CVR-invoer](/wasm/api/cvr-input/) behandelt de regels voor het lezen en schrijven van invoer.
