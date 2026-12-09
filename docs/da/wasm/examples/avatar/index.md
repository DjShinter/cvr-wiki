---
title: Eksempler til avatarer
description: "WASM-funktioner på avatarer i det nuværende klientbuild, deres begrænsninger og de metoder, der kan bruges i stedet."
tags: [wasm, examples, avatar]
sourceHash: "d8da6dcc54a7"
---

Et avatarscript kører på alle klienter, der indlæser avataren, både hos spilleren, der bruger den, og hos dem, der ser den. Avatarmoduler bruger samme sæt bindinger som props, hvor `FileStorage`, `WorldPermissions`, `WorldSettings` og `World` er tomme stubbe. Den vigtigste begrænsning i det nuværende klientbuild er, at avatarens rodobjekt slet ingen scriptkontekst får, så alle kald med adgangskontrol kaster en undtagelse. Læs næste afsnit, inden du bygger en avatar med et WASM-script.

## Understøttelse i 4.0.3-Preview.2-WASM [#current-state-on-403-preview2-wasm]

I det nuværende klientbuild (public-scripting fra 2026-12-08, build 27217775, den stabile udgave 2026.4.0 med scripting) tildeler `CVRScriptContext` kun kontekster til rodobjekter med `CVRSpawnable` på props og `CVRWorld` i verdener. Avatarens rodobjekt (`CVRAvatar`) får værdien `None` for både objektkontekst og ejerkontekst, så alle bindinger med adgangskontrol kaster `WasmAccessDeniedException`. Værdien `None` opfylder ingen af kravene til ejerkontekst, heller ikke `Any`.

Blandt Unitys medlemmer er kun `Debug.Log*`, `Object.ToString` og `Object.GetHashCode` undtaget. Kald som `transform.position`, `Time.time` og `GetComponent` kaster derfor en undtagelse, ligesom CVR-kald med adgangskontrol, f.eks. `Player.GetUsername`, `LocalPlayer.Respawn` og `Avatar.SetCollisionExcludeLayers`. Spillet regner ikke avatarens objekter med til adgangsområdet `Self`, så det afviser også skrivninger som `GameObject.SetActive` på avatarens egne underobjekter. Samtidig returnerer `WasmUtils.GetOwnerContext()` værdien `None` i stedet for `Self` eller `Other`.

Kald uden adgangskontrol virker stadig, herunder `Debug.Log`, `Networking.*`, `Avatar.GetCurrentAvatar()`, `Avatar.GetWearer()` og de øvrige læsemetoder på `Player`, `Avatar`, `AvatarPoint`, `Prop` og `Portal`. Det samme gælder `LocalPlayer.PlayerObject`, læsemetoderne på `LocalPlayer.CharacterController` og læsning af `CVRInput`. Scriptet kan afgøre, om den lokale spiller bruger avataren, ved at sammenligne `Avatar.GetCurrentAvatar().GetWearer()` med `LocalPlayer.PlayerObject`, da begge kald kører uden adgangskontrol.

Kald til `Networking` virker i sig selv, men spillerens egen kopi af avataren kan ikke udveksle beskeder med de andre kopier. Netværks-id'et kommer fra rodobjektets navn, og spillerobjektet hedder `_PLAYERLOCAL` på spillerens egen klient, mens det på de andre klienter er opkaldt efter spillerens bruger-id. Spillerens egen kopi får derfor et andet netværks-id end alle de andre, så beskeder mellem den og de øvrige kopier ikke når frem i nogen af retningerne. [Netværk](/wasm/networking/#batching-and-flushing) beskriver, hvordan scriptet bruger id'et.

Hver side i [typereferencen](/wasm/api/types/) angiver, hvilke medlemmer der kan bruges på avatarer. Afprøv avatarscripts i den nuværende klient, før du gør brug af dem. Resten af siden og eksemplerne beskriver, hvordan avatarscripts er tænkt at fungere, når spillet understøtter avatarkontekster.

## Tilsigtede funktioner for avatarscripts [#what-avatar-scripts-are-meant-to-do]

Funktionerne i dette afsnit beskriver den tilsigtede adfærd. I det nuværende klientbuild kaster kald til avatarens eget hierarki en undtagelse, og `WasmUtils.GetOwnerContext()` returnerer `None` på alle klienter.

Et avatarscript kan læse og skrive i avatarens eget hierarki, dvs. i `transform`, underobjekter af typen `GameObject` og deres komponenter. Scriptet reagerer på Unitys livscyklushændelser (`Awake`, `Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`) samt trigger- og kollisionshændelser fra avatarens egne collidere. Det kan også lytte efter spilhændelser i CVR som `OnPlayerJoined`, `OnPlayerLeft` og `OnPlayerRespawned`. Listen omfatter også `OnInstanceOwnerChange`, som udløses, når instansen får en ny ejer, selv om `Networking.GetInstanceOwner()` i det nuværende klientbuild ikke returnerer en spiller, og `OnInputReady`.

Scriptet skal kunne skelne mellem spilleren, der bruger avataren, og dem, der ser den, ved hjælp af `WasmUtils.GetOwnerContext()`. Metoden skal returnere `Self` hos spilleren selv og `Other` på de andre klienter. Scriptet sender og modtager netværksbeskeder med `WasmScripting.Networking`, men i det nuværende klientbuild kan spillerens egen kopi ikke udveksle beskeder med de øvrige. Scriptet læser input med `CVR.CVRInput`, som altid afspejler den lokale spillers input, og skrivninger via `CVRInput.Set*` har kun virkning i virtuelle maskiner til verdener.

## Begrænsninger for avatarscripts [#what-avatar-scripts-cannot-do]

`FileStorage`, `WorldPermissions`, `WorldSettings` og `World` har ingen aktive bindinger på avatarer, så kald til dem hverken gør noget eller melder fejl. Unity-typerne `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input` er desuden forbeholdt verdener. Proplinkeren har dog bindinger til én overbelastning af `Graphics.DrawMeshInstanced` og til `RenderParams.lightProbeProxyVolume`. Begge kald har adgangskontrol og kaster derfor en undtagelse på avatarer, ligesom de navne fra Unity 2022, der nu virker på props (`Rigidbody.velocity`, `PhysicMaterial` og de øvrige).

Kontrollen af adgangsområdet afviser også ændringer på objekter uden for avatarens eget rodobjekt. Avatarscriptet modtager heller aldrig `OnWorldPermissionsChanged`, da spillet kun udløser hændelsen i virtuelle maskiner til verdener.

## Metoder til det nuværende klientbuild [#working-with-these-limits]

I det nuværende klientbuild returnerer `WasmUtils.GetOwnerContext()` værdien `None` på en avatar, så en betingelse med `== Self` aldrig er opfyldt. Sammenlign i stedet `Avatar.GetCurrentAvatar().GetWearer()` med `LocalPlayer.PlayerObject` én gang i `Start`, og gem resultatet, så scriptet ved, om den lokale spiller bruger avataren.

Læg funktioner, der ændrer noget synligt eller skal synkroniseres over netværket, i en prop. Når proppen er fastgjort til avataren med `CVR Attachment`, kan dens script kalde `SetActive` på proppens egne underobjekter og synkronisere tilstanden mellem klienterne. Avatarens Advanced Settings kan klare enkle til- og fravalg uden et script.

Kode, der kun påvirker udseendet, kører på alle klienter, men logik, der kun skal køre én gang, hører til på klienten hos spilleren, der bruger avataren. Brug derfor sammenligningen ovenfor til at begrænse krævende kode og kode, der styrer den fælles tilstand, til den klients kopi. Det samme gælder input, fordi `CVRInput` på de andre klienter afspejler deres lokale spiller. Scriptet bør derfor kun reagere på input hos spilleren, der bruger avataren.

Brug faste hændelseslyttere i Unity til at knytte brugerfladen til `public`-metoder med `[ExternallyVisible]`. Markér private felter med `[WasmSerialized]`, når de skal gemme værdier, du angiver i Inspector, f.eks. en skiftetilstand eller et indeks for tilbehør.

## Typiske fejl [#common-mistakes]

Kontrollen af adgangsområdet forhindrer et avatarscript i at ændre tilstanden i en verden. Den afviser af samme grund også skrivninger til transformer i andet indhold, selv når scriptet har referencer til dem. Om scriptet må læse dem, afhænger af den enkelte bindings maske for adgangsområde.

Avatarer har ingen API til lagring, så scriptets tilstand bevares kun, så længe avataren er indlæst. Spillet sender heller ikke `OnApplicationQuit`, `OnGUI` eller `OnApplicationFocus` til avatarscripts. Under [Hændelser](/wasm/events/) står de hændelser, et avatarscript kan lytte efter.

## Eksempel på avatartilbehør [#included-in-this-book]

[Til- og fravalg af avatartilbehør](/wasm/examples/avatar/accessory-toggle/) viser to metoder i det nuværende klientbuild. En Toggle i Advanced Settings virker uden et script, mens en prop, der fastgøres til avataren, bruger et script til at synkronisere tilbehøret hos alle, der ser avataren.

## Relaterede sider [#related]

Adgangsmodellen er beskrevet under [Tilladelser](/wasm/permissions/), kommunikation med andre klienter under [Netværk](/wasm/networking/) og reglerne for læsning og skrivning af input under [CVR Input](/wasm/api/cvr-input/).
