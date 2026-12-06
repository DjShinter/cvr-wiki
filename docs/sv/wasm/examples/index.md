---
title: Exempel
description: Sex WASM-exempel som stegvis går från enkel loggning till nätverkssynkronisering, kompletterade med exempel för avatarer, props och världar samt porteringar från UdonSharp.
tags: [wasm, examples]
sourceHash: "dd08f47778bc"
---

De sex fristående skripten visar hur vanliga uppgifter löses i CVR WASM, från enkel loggning till synkronisering av tillstånd över nätverket. De kompletteras av exempel för avatarer, props och världar samt [porteringar från UdonSharp](/wasm/examples/ports/) för skapare som tidigare arbetat med VRChat. Alla exempel är avsedda för CCK 4.0.3-Preview.2-WASM.

## Användning av exemplen [#how-to-use]

1. Öppna Unity-projektet där paketet `CVR.CCK.Wasm` är importerat och lägg till komponenten `CCKWasmProjectDescriptor` på världens eller propens rotobjekt.
2. Kopiera exemplets `.cs`-fil till projektets mapp `Assets/`.
3. Lägg till skriptkomponenten på ett GameObject i innehållet eller lägg till skriptet i projektbeskrivarens lista `includedScripts`.
4. Koppla de serialiserade referenserna i Inspector, inklusive TMP-text, knappar, transformkomponenter och arrayen med kontrollpunkter.
5. Bygg med CCK, som kompilerar alla skript som ingår i innehållet till en gemensam modul. Bindningarna till modulen upprättas vid körning.

## Exempel i ordningsföljd [#the-examples]

Eftersom varje exempel bygger vidare på det föregående fungerar ordningsföljden som en introduktion till skriptning i WASM.

| # | Exempel | Kontext | Teknik |
| --- | --- | --- | --- |
| 01 | [Hej världen](/wasm/examples/01-hello-world/) | värld, prop | `Start`, `Update`, `OnDestroy`, `Debug.Log`, `Time.time`, `[WasmSerialized]` |
| 02 | [Klickräknare](/wasm/examples/02-click-counter/) | värld | Omkoppling av `Button.onClick`, `[ExternallyVisible]`, `TextMeshProUGUI` |
| 03 | [Tidsstyrd rörelse](/wasm/examples/03-timed-animator/) | värld, prop | Animering av en transformkomponent via `Update`, metoder för styrning vid körning och skrivning inom åtkomstomfånget `Self` |
| 04 | [Tävlingssystem med varvräkning](/wasm/examples/04-racing-system/) | värld | Samverkan mellan flera skript, `OnPlayerTriggerEnter`, `LocalPlayer.PlayerObject`, validering av varv och HUD |
| 05 | [Anteckningsblock med fillagring](/wasm/examples/05-file-storage-notepad/) | värld | `WorldPermissions.Request`, `FileStorage`, `TMP_InputField` och bibehållen grundfunktion vid begränsningar |
| 06 | [Nätverkssynkroniserad räknare](/wasm/examples/06-networked-counter/) | värld | `Networking.SendMessage` och `OnReceiveMessage`, `BufferWriter` och `BufferReader` samt skrivrätt för spelaren med lägst nätverks-ID, med synkronisering och överlåtelse via `OnPlayerJoined` och `OnPlayerLeft` |

## Exempel per kontext [#context-packs]

De mindre skripten är grupperade efter vilken typ av innehåll de körs på, [avatar](/wasm/examples/avatar/), [prop](/wasm/examples/prop/) eller [värld](/wasm/examples/world/).

## Porteringar från UdonSharp [#udonsharp-ports]

För projekt som flyttas från VRChat samlar [översikten över porteringarna](/wasm/examples/ports/) fem paket från communityn (AAChair, OpenFlight, HnFClimbing, PlayerPicker och UdonChat) och [sex kodexempel från VRChat-dokumentationen](/wasm/examples/ports/snippets/) som har porterats till CVR WASM. Genomgångarna visar vad som går att återanvända och vad som måste anpassas.

## Förberedelser inför en build [#before-you-build]

Kontrollera att paketet `CVR.CCK.Wasm` är importerat. Vid den första builden hämtas byggverktygen och cachas under `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/` så att efterföljande builds går snabbare.

Avatarer och props delar en uppsättning bindningar, medan världarnas uppsättning också omfattar `FileStorage`, `WorldPermissions`, `WorldSettings`, `World` och Unity-typer som enbart fungerar i världar (`Graphics`, `ComputeShader`, `Input` med flera). När en prop- eller avatarmodul anropar en funktion som bara finns i världar ersätts anropet av en tom stubb som returnerar ett standardvärde utan att göra något. I den aktuella spelbuilden kastar alla medlemmar som gör en åtkomstkontroll dessutom undantag när de anropas på avatarer, vilket gör att de flesta Unity-anrop misslyckas där. Begränsningarna beskrivs närmare i [WASM-exempel för avatarer](/wasm/examples/avatar/).

Alla exempel följer samma [behörighetsmodell](/wasm/permissions/). För att ett skript ska kunna skriva till ett objekt måste objektet ingå i samma innehåll som skriptet, och vissa anrop kräver dessutom en viss ägarkontext.

## Vidare läsning [#related]

Arbetsgången beskrivs i [Skriptarbete i WASM](/wasm/authoring/). I [Händelser](/wasm/events/) finns metodnamnen som byggprocessen letar efter, och [API-referensen](/wasm/api/) visar var typerna som används i exemplen finns dokumenterade.
