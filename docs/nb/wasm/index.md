---
title: WASM-skripting
description: "WASM-skripting i ChilloutVR, hva verdens-, prop- og avatarskript kan gjøre, vanlige misforståelser og hvor veiledninger, API og eksempler finnes."
tags: [wasm, scripting]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "fee85c1e1a73"
---

Med WASM-skripting kan du legge til C#-skript i verdener, propper og avatarer. Du skriver en `WasmBehaviour` omtrent som en `MonoBehaviour` i Unity. Når du bygger innholdet, kompilerer CCK alle skriptene i innholdet til en WebAssembly-modul. Spillet kjører modulen i en sandkasse på hver klient som laster inn innholdet.

Alt i denne delen tar utgangspunkt i CCK 4.0.3-Preview.2-WASM (WASM-modul 0.0.86) og spillbuilden fra 2027-01-01 på public-scripting (build-ID 27823568).

> Status: WASM-innhold kan allerede kjøres på public-scripting, som følger den stabile utgivelsen, og på public-nightly. WASM-versjonen av CCK som bygger innholdet, er fortsatt under lukket testing. Planen er at WASM skal erstatte Lua-skripting i CVR, og både API-et og verktøykjeden endrer seg fortsatt mellom CCK-utgivelsene.

## Verdensskript, propskript og avatarskript [#world-prop-and-avatar-scripts]

| | Verden | Prop | Avatar |
| --- | --- | --- | --- |
| Lengste enkeltkall | 200 ms | 50 ms | 50 ms |
| Endre objekter i eget innhold | Ja | Ja | Nei, kallet kaster et unntak i gjeldende spillbuild |
| Lese data fra andre objekter, spillere og propper | Ja | Ja | Bare via lesemetodene i CVR som ikke har tilgangskontroll |
| Opprette objekter (`Instantiate`, `new GameObject`, `new Material`, `AddComponent` i Unity) | Ja | Nei | Nei |
| Legge til egne skriptklasser med `AddComponent<T>()` | Nei, kallet kaster et unntak i gjeldende spillbuild | Nei, kallet kaster et unntak | Nei |
| Globale innstillinger (gjengivelse, fysikk, tid og kvalitet), `Input`, compute-shadere | Ja | Nei | Nei |
| `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | Ja | Nei | Nei |
| `Player`, `Prop`, `Portal`, `Networking`, `LocalPlayer` | Ja | Ja | Bare de fleste lesemetodene og `Networking` |
| `WasmUtils.GetOwnerContext()` | `Any` på alle klienter | `Self` på klienten til spilleren som satte ut proppen, `Other` på de øvrige klientene | `None` |

Kall som er forbeholdt verdener, kan kompileres og lastes inn i propper og avatarer, men har ingen virkning og returnerer en standardverdi. Avatarskript har enda strengere begrensninger. I gjeldende spillbuild kaster alle medlemmer med tilgangskontroll et unntak ved kall fra avatarskript. Det gjelder nesten alle Unity-medlemmer, selv `transform.position` og `Time.deltaTime`. Se [Kjøring av skript](architecture.md) og [Skriptets tilgang](permissions.md) for reglene.

Hvis du skal skrive et propskript, begynn med [veiledningen i propskripting](/wasm/prop-scripting/). Den dekker hvilke kall som fungerer i propper, hvordan du sikter og utfører en raycast fra spillerens synspunkt, hvordan du registrerer klikk, og hvilke kall som er uten virkning og heller ikke gir feilmelding.

## API-tilgang før skriptskriving [#before-you-write-code]

Begrensningene i Unity-API-et gir to typer feil. Hvis et medlem mangler i CCK-modulen, mislykkes byggingen, vanligvis med `CS1061`, `CS0117`, `CS0103` eller `CS0246`. Hvis medlemmet kan kompileres, men ikke fungerer for innholdstypen du jobber med, som et kall forbeholdt verdener i en prop, gir kallet ingen feilmelding. Det returnerer `0`, `false`, en nullvektor, `null` eller en objektreferanse som ikke er `null`, men gir feil første gang du bruker den. Spillet logger ingen feil i disse tilfellene. Sjekk siden for hvert medlem i [typereferansen](/wasm/api/types/) eller [bindingsoversikten](/wasm/api/bindings-surface/) før du tar det i bruk. Tabellen viser hva innholdsskapere og KI-assistenter oftest tar feil av.

| Spørsmål | Svar for gjeldende spillbuild |
| --- | --- |
| Kan et propskript lese inndata fra mus eller tastatur? | `UnityEngine.Input` er forbeholdt verdener. Bruk `CVR.CVRInput` til å lese inndata. I skrivebordsmodus svarer venstre museknapp til `InteractRight` og høyre til `GripRight`. Se [CVR-inndata](/wasm/api/cvr-input/). |
| Utløses `OnMouseDown` og de øvrige `OnMouse*`-hendelsene? | Nei, spillet utløser ingen av dem for noen innholdstype. Se [Hendelser](/wasm/events/#mouse-events). |
| Kan et propskript utføre en raycast? | Ja. Alle fysikkspørringer i `Physics` har bindinger for propper, også de overlastede variantene som tar `Ray` og `QueryTriggerInteraction`. Bare endring av `Physics.gravity` er forbeholdt verdener. |
| Hvor sikter et propskript fra? | Bruk `Camera.main`, som er skrivebeskyttet, eller `LocalPlayer.PlayerObject.GetViewPoint()` hvis den ikke er tilgjengelig. |
| Hvilke klienter kjører koden for inndata? | Alle klienter som kjører skriptet. For verdener gjelder det alle klienter, og for propper gjelder det klientene der innholdsfilteret Scripts tillater skriptet. La et propskript bare lese inndata når `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` er sant. Vilkåret er bare oppfylt for spilleren som satte ut proppen. I en verden returnerer `GetOwnerContext()` verdien `Any` på alle klienter. La derfor hver klient lese inndata fra sin egen spiller og sende det de øvrige klientene trenger. |
| Kan et propskript opprette objekter eller legge til komponenter? | Det kan ikke opprette Unity-objekter. `Instantiate`, `AddComponent` for Unity-komponenter, `new GameObject()`, `new Material(...)`, `new Mesh()` og teksturkonstruktørene har ingen virkning i en prop. Bygg inn alt i proppen på forhånd og slå det av og på ved behov. Små verdiobjekter som `new MaterialPropertyBlock()` og `new Keyframe(...)` fungerer. Det gjør også `new PhysicMaterial()` og varianten av `new Texture2D(...)` med åtte argumenter. Forsøk på å legge til en egen skriptklasse med `AddComponent<T>()` kaster også et unntak i gjeldende spillbuild (det fungerer bare i CCKs testmodus i Unity-editoren). Legg derfor skriptet på objektet i Unity, deaktiver det om nødvendig, og aktiver det med `enabled`. |
| Hvilke medlemmer kan et avatarskript kalle? | Bare medlemmer uten tilgangskontroll. Det omfatter lesemetodene i CVR (`Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal` og lesemetodene i `CharacterController`), `Networking`, `WasmUtils.GetOwnerContext` og `Debug.Log*`. Alle andre kall kaster et unntak, inkludert `transform.position`, `SetActive`, `Time.deltaTime` og `Player.GetUsername()`. Legg logikk med synlig virkning eller nettverkskommunikasjon i en prop som er festet til avataren. Se [Avatarskript](/wasm/permissions/#avatar-scripts) og [Av- og påslåing av tilbehør](/wasm/examples/avatar/accessory-toggle/). |
| Kan skriptet fange `WasmAccessDeniedException`? | Nei. Alle feil fra spillet når skriptet som en `WasmScripting.WasmRemoteException` med spillets feilmelding. Fang `Exception` og les meldingen. Se [Unntak i skriptet](/wasm/architecture/#when-your-script-throws). |
| Beholder `[WasmSerialized]` en verdi mellom økter? | Nei. Attributtet overfører bare verdien fra Unity-editoren til den ferdige builden. Spillet lagrer ingen endringer skriptet gjør under kjøring. Verdensskript kan lagre data med `FileStorage`. Se [Serialisering](/wasm/serialization/). |
| Fungerer `Rigidbody.velocity`? | Ja, i verdener og propper, under navnet fra Unity 2022. Bruk `velocity`, `drag` og `angularDrag`. CCK-modulen mangler navnene fra Unity 6, `linearVelocity`, `linearDamping` og `angularDamping`, så kall til dem gir `CS1061`. Spillet videresender de gamle navnene til medlemmene i Unity 6. `Object.GetInstanceID`, `TMP_Text.enableWordWrapping`, `PhysicMaterial` og rundt 60 andre medlemmer fungerer på samme måte. Som for alle settere må målobjektet tilhøre eget innhold for å endre verdiene. Se [Utilgjengelige API-er](/wasm/api/not-exposed/#unity-2022-names). |
| Kan et skript styre en CVR Wheel Hub Controller-komponent? | CCKs kjøretøykomponenter har ingen WASM-bindinger, så skriptet kan ikke styre dem direkte. Bruk en Animator-komponent til å styre inndataene, les farten via en CVR Parameter Stream-komponent eller styr `WheelCollider` selv. Se [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller/#from-a-wasm-script). |
| Kan et propskript endre en `AudioSource` ved å sette `priority` eller `spatialize`? | Nei. Begge setterne er forbeholdt verdener og har ingen virkning i propper, men det går an å lese verdiene. `SetSpatializerFloat` har ingen virkning i noen innholdstype og returnerer `false`. Tilpass lyden i proppen med `spatialBlend`, `spread`, `minDistance` og `maxDistance`. Se [Utilgjengelige API-er](/wasm/api/not-exposed/#in-the-module-but-not-callable). |
| Kan en verden lagre filer? | Ja, med `FileStorage` når spilleren har gitt tillatelsen `FileStorageApiAllowed`. I gjeldende spillbuild krever filoppretting også `FileStorageReadRawFiles`. Problemet viser seg ikke i testmodus i Unity-editoren, som bruker nyere lagringskode. Se [Fillagring](/wasm/file-storage/#differences-in-the-current-game-build). |
| Mottar spillere som blir med senere, tidligere nettverksmeldinger? | Nei. Be klienten som har ansvaret, om gjeldende tilstand i `Start`. Se [Nettverk](/wasm/networking/). |

## Sider i ren tekst [#reading-these-pages-as-plain-text]

Hver side har en Markdown-kopi på samme adresse med `.md` lagt til, for eksempel https://cvr.wiki/wasm/events.md eller https://cvr.wiki/wasm/prop-scripting.md. En forespørsel til den vanlige adressen med `Accept: text/markdown` gir samme kopi. På https://cvr.wiki/llms.txt ligger en oversikt over alle sidene, mens https://cvr.wiki/wasm/llms-full.txt og https://cvr.wiki/wasm/api/llms-full.txt samler hver sin del i én fil. Tekstversjonene er nyttige når et verktøy bare gir et sammendrag av den viste siden eller utelater kodeblokkene.

## Veiledninger og referanser [#how-this-section-is-organized]

### Første skript [#start-here]

[Hurtigstart](/wasm/quickstart/) viser hvordan du får et «Hello, world!»-skript til å kjøre på noen minutter. Hvis du vil ha hjelp av et KI-verktøy, les [Skriptskriving med KI](/wasm/ai-assisted-authoring/) og bruk [instruksjonsbyggeren](/wasm/prompt-builder/).

### Begreper [#concepts]

| Side | Innhold |
| --- | --- |
| [API-konvensjoner](/wasm/api-conventions/) | Get- og Set-metoder, navnerom du må importere, lister som er kopier, og medlemmer som har fått nye navn. |
| [Kjøring av skript](/wasm/architecture/) | Én modul per innholdsenhet, objektreferanser, tidsbudsjettet og unntak. |
| [Skriptets livssyklus](/wasm/runtime-lifecycle/) | Innlastingsrekkefølge, hendelser per bilde, hvilke klienter som kjører skriptet, fjerning og ny innlasting. |
| [Skriptskriving](/wasm/authoring/) | Regler for skriptklasser, samspill mellom skript og betingede kompileringssymboler. |
| [Hendelser](/wasm/events/) | Alle hendelser med signatur, når de utløses og på hvilke klienter. |
| [Skriptets tilgang](/wasm/permissions/) | Eget innhold, kallet som er forbeholdt eieren, avviste kall og begrensninger for avatarer. |
| [Verdenstillatelser](/wasm/world-permissions/) | Dialogboksen der spillere gir tilgang til bruker-ID-er, fillagring og nettforespørsler. |
| [Serialisering](/wasm/serialization/) | Hvilke verdier fra Inspector som overføres til skriptfeltene, støttede typer og UnityEvent-felt. |
| [Grenser](/wasm/limits/) | Tidsbudsjett, grensekontroller og kvoter. |
| [Skriptkall fra Unity-hendelser](/wasm/unity-events-rewiring/) | Kall til egne metoder fra knapper, av/på-brytere, glidebrytere og CVR Interactables. |

Hvis noe går galt, kan du slå opp i [Feilsøking](/wasm/troubleshooting/) og [Kompileringsfeil og feilsøking](/wasm/errors-and-debugging/) eller bruke [validatoren](/wasm/validator/). Hvis du har erfaring fra VRChat, les [oversikten for UdonSharp-brukere](/wasm/udonsharp-mapping/).

### Byggeprosess [#build]

[Bygging](/wasm/build-pipeline/) forklarer hva som skjer når du trykker på Build & Test eller Build & Upload, hva som installeres første gang du bygger, hvordan du leser byggefeil, og innstillingene i prosjektbeskrivelsen.

### Inn- og utdata [#io]

[Nettverk](/wasm/networking/) forklarer `SendType`, samling av meldinger i puljer, budsjetter og testkall. [Fillagring](/wasm/file-storage/) beskriver filene som hører til hver verden, og lagringskvoten som gjelder for dem.

### Ytelse [#performance]

[Ytelse](/wasm/performance/) handler om hva kall til spillet koster, hvordan du kan mellomlagre verdier og samle arbeidet i puljer, og hvordan du begrenser antallet minnetildelinger.

### API-referanse [#api-reference]

Begynn med [API-oversikten](/wasm/api/).

| Side | Innhold |
| --- | --- |
| [Bindingsoversikt](/wasm/api/bindings-surface/) | Alle Unity-typer med binding, med merking av typer som er forbeholdt verdener. |
| [CVR-API](/wasm/api/cvr-bindings/) | Alle kall i CVR-API-et, hvilke innholdstyper de fungerer i og tilgangsreglene som gjelder. |
| [LocalPlayer.CharacterController](/wasm/api/character-controller/) | Den lokale spillerens bevegelse og fysikk. |
| [Tilgjengelige UnityEngine-kall](/wasm/api/unity-surface/) | Hvilke Unity-medlemmer som har bindinger, og hvilke som er forbeholdt verdener. |
| [Utilgjengelige API-er](/wasm/api/not-exposed/) | API-er som sandkassen ikke tilbyr, og hvilke alternativer du kan bruke. |

### Eksempler [#examples]

[Eksempeloversikten](/wasm/examples/) samler kontekstpakker for [avatarer](/wasm/examples/avatar/), [propper](/wasm/examples/prop/) og [verdener](/wasm/examples/world/) sammen med [porteringer fra UdonSharp](/wasm/examples/ports/). Under [Eksempler fra fellesskapet](/wasm/community-examples/) finner du skript som andre innholdsskapere har skrevet.
