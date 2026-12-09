---
title: WASM-skripting
description: WASM-skripting i ChilloutVR, der Wasmtime kjører C#-skript som WebAssembly i en sandkasse, med arkitektur, skriptveiledning, tillatelser, API-referanse og eksempler.
tags: [wasm, scripting]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "8b7df6cdf4ed"
---

I ChilloutVR kjører C#-skript som WebAssembly-moduler i det innebygde kjøremiljøet Wasmtime. CCK kompilerer skriptene med NativeAOT-verktøykjeden fra forhåndsversjonen av .NET 10 og med WASI SDK 25, og klienten laster inn én modul for hvert rotobjekt, altså én per verden, prop eller avatar. Verdensskript har tilgang til hele API-et, mens API-et for propper og avatarer mangler funksjoner for objektoppretting, globale innstillinger og tjenester for verdener.

Sidene i denne delen beskriver CCK 4.0.3-Preview.2-WASM (WASM-modul 0.0.86) og spillbuilden fra 2026-12-08 på public-scripting (build-ID 27217775), den stabile utgaven 2026.4.0 med skriptstøtte.

> WASM-innhold kan allerede kjøres på public-scripting, selv om CCK-versjonen som bygger innholdet, fortsatt er under lukket testing. Planen er å erstatte Lua-skripting i CVR med WASM, og både API-et og verktøykjeden endrer seg fortsatt fra én CCK-utgivelse til den neste.

## Verdensskript, propskript og avatarskript [#world-prop-and-avatar-scripts]

| | Verden | Prop | Avatar |
| --- | --- | --- | --- |
| Lenker på vertssiden | Verdenslenker | Proplenker | Proplenker |
| Beregningsbudsjett per kall | 10 til 200 ms | 2 til 50 ms | 2 til 50 ms |
| Objektoppretting med `Instantiate`, `AddComponent`, `new GameObject`, `new Material`, `new Mesh`, `new RenderTexture` og de fleste overlastede variantene av `new Texture2D` | Ja | Nei | Nei |
| Globale innstillinger for gjengivelse, fysikk, tid og kvalitet | Ja | Nei | Nei |
| `Input`, compute-shadere, `Graphics` (unntatt én overlastet variant av `DrawMeshInstanced`) | Ja | Nei | Nei |
| `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | Ja | Nei | Nei |
| API-ene Player, Prop, Portal, Networking og LocalPlayer | Ja | Ja | Bare medlemmer uten tilgangskontroll (lesemetodene og `Networking`) |
| Unity-medlemmer med tilgangskontroll (nesten alle, inkludert `transform.position`) | Ja | Ja, for målobjekter som består tilgangskontrollen | Nei, kallene kaster unntak |
| Eierkontekst | `Any` | `Self` på klienten til spilleren som satte ut proppen, `Other` på de øvrige klientene | `None` i denne spillbuilden |

Skript i propper og avatarer kan kompileres og lastes inn med kall som bare er tilgjengelige i verdener, men kallene har da ingen virkning. I gjeldende spillbuild er tilgangen enda snevrere for avatarskript, fordi hvert kall til et medlem med tilgangskontroll kaster et unntak. Det omfatter alle Unity-medlemmer med unntak av `Debug.Log*`, `Object.ToString` og `Object.GetHashCode`. Rundt 137 medlemmer med binding fungerer i avatarskript, og de fleste er lesemetoder i CVR. Se [Arkitektur](architecture.md) og [Tillatelser](permissions.md).

Hvis du skal skrive et propskript, begynn med [veiledningen i propskripting](/wasm/prop-scripting/). Den beskriver hvilke kall propskript kan bruke, hvordan du sikter og utfører en raycast fra spillerens synspunkt, hvordan du registrerer museklikk, og hvilke kall som er uten virkning og heller ikke gir feilmelding.

## API-tilgang før skriptskriving [#before-you-write-code]

Skriptet kan bygges selv med kall til Unity-medlemmer som mangler binding eller bare virker i verdener. Et slikt kall returnerer `0`, `false`, en nullvektor eller et håndtak som har en annen verdi enn `null`, men som gir feil første gang du bruker det. Spillet logger ingen feil i disse tilfellene. Sjekk siden for hvert medlem i [typereferansen](/wasm/api/types/) eller [bindingsoversikten](/wasm/api/bindings-surface/) før du tar det i bruk, og les siden for innholdstypen du jobber med, siden virkemåten kan avvike fra det vanlige i Unity. Tabellen viser hva innholdsskapere og KI-assistenter oftest tar feil av.

| Spørsmål | Svar for gjeldende spillbuild |
| --- | --- |
| Kan et propskript lese inndata fra mus eller tastatur? | Siden `UnityEngine.Input` bare er tilgjengelig i verdener, bruker propskript `CVR.CVRInput` til å lese inndata. I skrivebordsmodus svarer venstre museknapp til `InteractRight` og høyre til `GripRight`. Se [CVR-inndata](/wasm/api/cvr-input/). |
| Utløses `OnMouseDown` og de øvrige `OnMouse*`-hendelsene? | Spillet utløser ikke disse hendelsene for noen av innholdstypene. Se [Hendelser](/wasm/events/). |
| Kan et propskript utføre en raycast? | Alle fysikkspørringer i `Physics` har bindinger for propper, også de overlastede variantene som tar `Ray` og `QueryTriggerInteraction`. Det er bare endring av `Physics.gravity` som er forbeholdt verdener. |
| Hvilket synspunkt kan et propskript sikte fra? | Bruk `Camera.main`, som er skrivebeskyttet. Hvis den ikke er tilgjengelig, kan du bruke `LocalPlayer.PlayerObject.GetViewPoint()`. |
| Hvilke klienter kjører koden for inndata? | Alle klienter kjører skriptet, så la det bare lese inndata når `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` er sant. Vilkåret er bare oppfylt på klienten til spilleren som satte ut proppen. |
| Kan et propskript opprette objekter eller legge til komponenter? | `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` og teksturkonstruktørene er stubber i propper. Bygg inn alt i proppen på forhånd og slå det av og på ved behov. Små verdiobjekter som `new MaterialPropertyBlock()` og `new Keyframe(...)` fungerer. Det gjør også `new PhysicMaterial()` og varianten av `new Texture2D(...)` med åtte argumenter, som får bindinger for propper gjennom spillets kompatibilitetsimporter for Unity 2022. |
| Hvilke medlemmer kan et avatarskript kalle? | Avatarskript kan bare bruke medlemmer uten tilgangskontroll. Det omfatter lesemetodene i CVR (`Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal` og lesemetodene i `CharacterController`) samt `Networking`, `WasmUtils.GetOwnerContext` og `Debug.Log*`. Alle andre kall, inkludert `transform.position` og `SetActive`, kaster `WasmAccessDeniedException` i gjeldende spillbuild. `GetOwnerContext()` returnerer `None`, og meldinger fra skriptkopien på klienten til spilleren som bruker avataren, når aldri andre klienter. Legg derfor logikk med synlig virkning eller nettverkstrafikk i en prop som er festet til avataren. Se [Av- og påslåing av tilbehør](/wasm/examples/avatar/accessory-toggle/). |
| Fungerer `Rigidbody.velocity`? | Ja, i verdener og propper. Spillet registrerer kompatibilitetsimporter for Unity 2022 i begge lenkerne, slik at navnene i CCK-modulen gir tilgang til medlemmene i Unity 6. Du kan lese og sette `linearVelocity` via `velocity`, og `drag` og `angularDrag` svarer til henholdsvis `linearDamping` og `angularDamping`. `Object.GetInstanceID`, `TMP_Text.enableWordWrapping`, `PhysicMaterial` og rundt 60 andre medlemmer fungerer på samme måte. Som ved andre skriveoperasjoner må målobjektet ligge i eget innhold. Det samme kravet gjelder for `GetInstanceID`. I avatarskript kaster disse kallene unntak, som alle andre kall med tilgangskontroll. Se [Utilgjengelige API-er](/wasm/api/not-exposed/#unity-2022-names). |
| Kan et skript styre en CVR Wheel Hub Controller-komponent? | CCKs kjøretøykomponenter har ingen WASM-bindinger, så skriptet kan ikke styre dem direkte. Bruk en Animator-komponent til å styre inndataene, les hastigheten via en CVR Parameter Stream-komponent eller styr `WheelCollider` selv. Se [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller/#from-a-wasm-script). |
| Kan en verden lagre filer? | Verdensskript kan bruke `FileStorage` når brukeren har gitt tillatelsen `FileStorageApiAllowed`. I gjeldende spillbuild krever filoppretting også `FileStorageReadRawFiles`. Dette kommer ikke fram i testmodus i Unity-editoren, siden den bruker nyere lagringskode. Se [Fillagring](/wasm/file-storage/#differences-in-the-current-game-build). |
| Mottar spillere som blir med senere, nettverksmeldinger som allerede er sendt? | Spillet sender ikke tidligere meldinger på nytt. Be eieren om gjeldende tilstand i `Start`. Se [Nettverk](/wasm/networking/). |

## Sider i ren tekst [#reading-these-pages-as-plain-text]

Hver side har en Markdown-kopi på samme adresse med `.md` lagt til, for eksempel https://cvr.wiki/wasm/events.md eller https://cvr.wiki/wasm/prop-scripting.md. En forespørsel til den vanlige adressen med `Accept: text/markdown` gir samme kopi. På https://cvr.wiki/llms.txt ligger en oversikt over alle sidene, mens https://cvr.wiki/wasm/llms-full.txt og https://cvr.wiki/wasm/api/llms-full.txt samler hver sin del i én fil. Bruk tekstversjonene hvis verktøyet bare gir et sammendrag av den viste siden eller utelater kodeblokkene.

## Veiledninger og referanser [#how-this-section-is-organized]

### Første skript [#start-here]

[Hurtigstart](/wasm/quickstart/) viser hvordan du får et «Hello, world!»-skript til å kjøre på fem minutter. Vil du bruke et KI-verktøy til å skrive skript, kan du lese [Skriptskriving med KI](/wasm/ai-assisted-authoring/) og bruke [instruksjonsbyggeren](/wasm/prompt-builder/).

### Begreper [#concepts]

| Side | Innhold |
| --- | --- |
| [API-konvensjoner](/wasm/api-conventions/) | Metodebasert API, navnerom og regler for navn. |
| [Arkitektur](/wasm/architecture/) | Koblingen mellom Wasmtime og spillet, oppsettet av verdenslenkeren og proplenkeren, samt bruken av ett Wasmtime-lager per rotobjekt. |
| [Skriptets livssyklus](/wasm/runtime-lifecycle/) | Innlasting og instansiering av skript, utsending av hendelser og opprydding. |
| [Skriptskriving](/wasm/authoring/) | Skriptklasser som arver fra `WasmBehaviour`, gjenkjenning av hendelser og `CCKWasmProjectDescriptor`. |
| [Hendelser](/wasm/events/) | Hendelser fra Unity, fysikksystemet og spillet. |
| [Tillatelser](/wasm/permissions/) | Fordeling av bindinger mellom lenkerne og kontroll av eier og tilgangsområde. |
| [Verdenstillatelser](/wasm/world-permissions/) | Tilgang til identitet, lagring og HTTP-domener etter godkjenning fra brukeren. |
| [Serialisering](/wasm/serialization/) | Attributtene `[WasmSerialized]` og `[NonWasmSerialized]` og håndtering av standardverdier. |
| [Grenser](/wasm/limits/) | Beregningsbudsjett, grensekontroller for Unity-kall og kvoter. |
| [Omkobling av Unity-hendelser](/wasm/unity-events-rewiring/) | Videresending av `Button.onClick` til skriptet. |

Hvis noe går galt, kan du slå opp i [Feilsøking](/wasm/troubleshooting/) og [Kompileringsfeil og feilsøking](/wasm/errors-and-debugging/) eller sjekke skriptet med [validatoren](/wasm/validator/). Hvis du har erfaring fra VRChat, finner du tilsvarende funksjoner i [oversikten for UdonSharp-brukere](/wasm/udonsharp-mapping/).

### Byggeprosess [#build]

[Byggeprosessen](/wasm/build-pipeline/) beskriver filen `WasmModule.csproj` som CCK genererer, trinnet `dotnet publish` og installasjonen av verktøy ved behov.

### Inn- og utdata [#io]

[Nettverk](/wasm/networking/) beskriver `SendType`, hvordan meldinger sendes i puljer, og hvilke budsjetter og testkall som finnes. [Fillagring](/wasm/file-storage/) beskriver filene i verdens nøkkelverdilager og lagringskvoten som gjelder for dem.

### Ytelse [#performance]

[Ytelse](/wasm/performance/) beskriver hva kall mellom gjest og vert koster, hvordan du kan mellomlagre verdier og samle arbeidet i puljer, og hvordan du begrenser antallet minnetildelinger.

### API-referanse [#api-reference]

[API-oversikten](/wasm/api/) er inngangen til referansen.

| Side | Innhold |
| --- | --- |
| [Bindingsoversikt](/wasm/api/bindings-surface/) | Alle Unity-typer med binding, med merking av typer som bare er tilgjengelige i verdener. |
| [CVR-vertsfunksjoner](/wasm/api/cvr-bindings/) | Funksjoner i importmodulen `CVR`, blant annet `Player_fn_GetUserId_1`. |
| [LocalPlayer.CharacterController](/wasm/api/character-controller/) | Den lokale spillerens bevegelse og fysikk. |
| [Tilgjengelige UnityEngine-kall](/wasm/api/unity-surface/) | Generering og fordeling av Unity-bindinger og kontrollene som gjelder for dem. |
| [Utilgjengelige API-er](/wasm/api/not-exposed/) | API-er som sandkassen ikke tilbyr, og tilgjengelige alternativer. |

### Eksempler [#examples]

[Eksempeloversikten](/wasm/examples/) samler kontekstpakker for [avatarer](/wasm/examples/avatar/), [propper](/wasm/examples/prop/) og [verdener](/wasm/examples/world/) sammen med [porteringer fra UdonSharp](/wasm/examples/ports/). Under [Eksempler fra fellesskapet](/wasm/community-examples/) finner du skript som andre innholdsskapere har skrevet.

## Referansekilder [#reference-sources]

I spillets `WasmScripting`-navnerom i `Assembly-CSharp.dll` ligger den virtuelle maskinen, bindingene og grensekontrollene for vertens kjøremiljø. `ABI_RC.Systems.WasmScripting` inneholder koblingen til innholdsinnlastingen og tillatelsessiden. De genererte Unity-bindingene ligger under `WasmScripting.Bindings.*`.

I CCK ligger koden for Unity-editoren og byggeprosessen i `Assembly-CSharp-Editor.dll` (`WasmBuildProcessor`, `WasmBuildUtility`, `CCKWasmProjectDescriptorEditor`). `Assembly-CSharp.dll` inneholder CCKs kopi av kjøremiljøet samt attributter, enumer, stubber og bindinger, hovedsakelig i navnerommene `WasmScripting`, `WasmScripting.Bindings.*`, `WasmScripting.Enums` og `CVR`.

CCK leverer Wasmtime i `Assets/CVR.CCK.Wasm/Wasmtime/` som `CVR.Wasmtime.dll` sammen med plattformspesifikke kjøremiljøer for `win-x64` og `android-aarch64`.
