---
title: "Indholdsfiltrering"
description: "ChilloutVRs indlæsning af avatarer, props og verdener: filterindstillinger, størrelsesgrænser, blokering, Lookalikes, serverbehandling og shaderfiltre."
tags: [cck, avatars, props, worlds, content-filter, shaders]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "6862615d6623"
---

Alle avatarer, props og verdener gennemgår spillets indholdsfilter, inden de vises i scenen. Spillet fjerner komponenter, som indholdstypen ikke tillader, og komponenter, som den spiller, der ser indholdet, har valgt fra. Det udskifter shadere efter behov og kopierer materialer til de enkelte indlæste eksemplarer. Kendskab til filteret hjælper dig med at forstå, hvorfor noget virker i editoren, men forsvinder i spillet, og hvordan du kan sikre, at andre spillere ser indholdet, som du har udformet det.

## Indlæsning af indhold [#what-happens-when-content-loads]

1. Hvis ChilloutVRs servere stadig behandler uploadet, venter spillet først på, at behandlingen er færdig (se [Serverbehandling](#server-processing)).
2. Inden spillet henter en avatar, kontrollerer det, om den overhovedet skal vises for den anden spiller. Kontrollen omfatter personlig moderation, indholdsmærker, indstillingen Show Avatars for og størrelsesgrænserne for hentning og udpakket indhold. Hvis avataren ikke skal vises, henter spillet den ikke. Den anden spiller ser i stedet en Lookalike af den eller reservefiguren, og årsagen står som status på navneskiltet hos spilleren, der bruger avataren (se [Blokeret indhold, Lookalikes og status på navneskiltet](#blocked-content-lookalikes-and-the-nameplate-status)). Spillet henter altid din egen avatar uden at kontrollere dine egne størrelsesgrænser. Ved indlæsning gælder din indstilling for voksenindhold dog stadig, og det samme gør filtrene for indholdsmærker, når Filter Own Avatar er slået til (se [Voksenindhold og indholdsmærker](#mature-content-and-content-tags)). Hvis filtrene blokerer avataren, bruger du reservefiguren som et rødt hologram.
3. Når spillet indlæser indholdspakken, kontrollerer det, om uploadet er markeret som indhold uden SPI. Markeringen ændrer ikke længere avatarer eller props. For verdener afgør den kun, om spillet bruger manuel rendering i flere gennemløb i VR (se [Shadere uden single pass instanced-understøttelse](#shaders-without-single-pass-instanced-support)). Spillet anvender ikke længere [rettelser til ældre indhold](#legacy-content-fixes) på gamle indholdspakker.
4. Én gang pr. indholdspakke fjerner spillet alle komponenttyper, som indholdstypen ikke tillader (se listerne under [Tilladte komponenter](/cck/allowed-components)), slår ikke-tilladte Unity Event-kald fra, nulstiller alle GameObject-tags til `Untagged` og retter lagene.
5. Spillet klargør derefter hvert eksemplar, der spawnes, til den spiller, der skal se det. Det anvender spillerens filterindstillinger, kontrollerer grænserne for det enkelte eksemplar, flytter avatarer til spillerlagene og kopierer materialer efter behov. Når meget indhold indlæses på én gang, fordeler spillet arbejdet over flere billeder, så der kan gå et øjeblik, før indholdet vises.
6. Hvis klargøringen af et eksemplar mislykkes, fjerner spillet avataren, og de andre spillere ser reservefiguren som et rødt hologram med status Failed to load på navneskiltet. Hvis kun en enkelt komponent fejler, fjerner spillet den og fortsætter med resten.

For verdener udfører spillet trin 4 og 5 samlet ved indlæsning af scenen og igen for hver prefab, som verdenen senere opretter en instans af. Spillerens filterindstillinger gælder ikke for verdener, så ingen af indstillingerne nedenfor fjerner noget fra en verden.

## Filterindstillinger [#filter-settings]

Hver spiller indstiller filtrene på fanen Content Filters i Settings, hvor avatarer og props har hver sin liste. Enkelte indstillinger for kollisioner på avatarer findes på fanen Interactions. Hvert filter har tre valgmuligheder.

| Valg | Betydning |
|--------|---------|
| Hide (Disable ved kollisionsindstillingerne) | Fjernes for alle. |
| Friends | Fjernes, medmindre indholdet tilhører en ven (avataren bruges af en ven, eller proppen er spawnet af en ven). Din egen avatar og dine egne props tæller som en vens. |
| Show (Everyone ved kollisionsindstillingerne) | Fjernes aldrig. |

Tabellen viser, hvad hver indstilling fjerner, og hvad standardværdien er. Et tomt felt under standardværdien for props betyder, at indstillingen ikke findes for props.

| Menuindstilling | Virkning | Standard for avatarer | Standard for props |
|--------------|-----------|----------------|--------------|
| Loud Audio | Alle `AudioSource`, alle [CVR Particle Sound](/cck/components/cvr-particle-sound) og alle lydfiltre, uanset lydstyrken | Show | Show |
| Audio Filters | Unitys lydfiltre (choruseffekt, forvrængning, ekko, højpas, lavpas og rumklang) og `SteamAudioSource` | Friends | Friends |
| Long Range Audio | Ingen komponenter fjernes. Spillet markerer i stedet `AudioSource` og [CVR Particle Sound](/cck/components/cvr-particle-sound) på avataren eller proppen som lyd med kort rækkevidde (se [Lyd](#audio)) | Show | Show |
| Particle Systems | `ParticleSystem`, dens renderer og kraftfelter | Show | Show |
| Cameras | `Camera`, `Projector`, [CVR Blitter](/cck/components/cvr-blitter), [CVR Blitter Controller](/cck/components/cvr-blitter-controller), [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater), [CVR Material Data Provider](/cck/components/cvr-material-data-provider), [CVR Render Controller](/cck/components/cvr-render-controller), [CVR Texture Property Parser](/cck/components/cvr-texture-property-parser) | Show | Show |
| Lights | `Light` fjernes, og modulet Lights i partikelsystemer slås fra | Show | Show |
| Collider/Trigger (for props under Prop Animator Triggers Interaction) | Box Collider, Capsule Collider, Sphere Collider og Mesh Collider (samt Wheel Collider på avatarer) | Show | Show |
| Enable Colliders (fanen Interactions for avatarer, Prop Physics Intercollision for props) | Avatarer: alle collidere undtagen triggere på din egen avatar. Props: solide collidere. Triggere og Wheel Collider bevares, men kolliderer ikke længere med dig | Everyone | Everyone |
| Enable Selfcollision (fanen Interactions, en kontakt) | Solide collidere på din egen avatar, når indstillingen er slået fra | On | |
| Enable Particle Collision (fanen Interactions for avatarer, Prop Physics Intercollision for props) | Partikelkollision med den lokale spillers lag | Everyone | Everyone |
| Bone Dynamics | Dynamic Bone samt bone cloth og bone spring fra Magica Cloth | Show | Show |
| Cloth Dynamics | Mesh cloth fra Magica Cloth | Show | Show |
| Dynamics Colliders | Collidere fra Dynamic Bone og Magica Cloth | Show | Show |
| Enable Movement Parent (fanen Interactions, fælles indstilling for avatarer og props) | [CVR Movement Parent](/cck/components/cvr-movement-parent) | Everyone | Everyone |
| Video Players | [CVR Video Player](/cck/components/cvr-video-player) | | Friends |
| Wind Zones | Vindzoner fra Unity og Magica | | Show |
| Fluid Volumes | [Fluid Volume](/cck/components/fluid-volume) | | Show |
| Gravity Zones | [Gravity Zone](/cck/components/gravity-zone) | | Friends |
| Custom Shaders | Komponenterne bevares, og shaderne udskiftes (se nedenfor) | Show | Show |
| Scripts | Lua-scripts starter ikke. På scriptinggrenen fjernes WASM-scripts også | Friends | Friends |

Nogle af menupunkternes værktøjstip er upræcise. Loud Audio fjerner alle lydkilder uanset lydstyrken, og Long Range Audio begrænser lydens rækkevidde uden at fjerne lydkilderne.

På scriptinggrenen (public-scripting) fjerner filteret Scripts WASM-scripts fra avatarer og props. En spiller, hvis indstilling skjuler dem, har dermed slet ingen kopi af scriptet. Som standard kører scripts derfor kun for spilleren, der bruger avataren eller spawnede proppen, og dennes venner. Verdensscripts kører for alle, fordi verdensindhold ikke omfattes af spillerens filtre.

På spillerlisten i Quick Menu har Avatar Visibility valgene Force Hide, Force Lookalike, Use Content Filter (standard) og Force Show. Prop Visibility har Force Hide, Use Content Filter og Force Show. Når en spiller vælger Force Show under personlig moderation for enten en spiller eller dennes avatar, bevarer spillet kameraer, lys, dynamiske knogler, dynamiske mesh, dynamikcollidere og scripts, selv om filteret ellers ville fjerne dem. Filtrene for lyd, partikler, collidere og shadere gælder stadig. Force Show for en prop bevarer ingen af disse kategorier.

Filter Own Avatar er som standard slået til og anvender filtrene på din egen avatar, som var den en vens. Når indstillingen er slået fra, behandler spillet din avatar, som om du havde valgt Force Show for den. Husk det ved test, da det, du ser på din egen avatar, afhænger af dine indstillinger for Friends.

På standardgrenen `public` er Lua- og WASM-scripts slet ikke på tilladelseslisten. Spillet fjerner dem derfor fra alle avatarer, props og verdener. De kører kun på scriptinggrenen (public-scripting).

De collidere på avatarer, som filteret bevarer, får en kinematisk `Rigidbody` uden tyngdekraft, hvis de ikke allerede har en. På din egen avatar fjerner spillet altid solide collidere under hofteknoglen, så de ikke kan skubbe dig. Partikler på avatarer og props kolliderer aldrig med lag 2 (`Ignore Raycast`), og spillet begrænser colliderkraften til `1000000`.

Show Lookalikes for (Nobody, Friends eller Everyone, med Everyone som standard, gemt som `ContentFilterLookalikes`) fjerner ingen komponenter. Indstillingen afgør, hvis Lookalike du ser, når selve avataren ikke vises. For spillere, der ikke omfattes af valget, ser du reservefiguren (se [Lookalikes](/avatars/lookalikes)).

### Størrelsesgrænser [#size-limits]

Hver spiller kan desuden indstille to størrelsesgrænser for avatarer og to for props. Grænsen for størrelsen ved hentning er som standard `200` MB (`ContentFilterMaxDownloadSize`, og `ContentFilterPropsMaxDownloadSize` for props), og grænsen for den udpakkede størrelse er som standard `500` MB (`ContentFilterMaxDecompressedSize` og `ContentFilterPropsMaxDecompressedSize`). En MB svarer her til 1.048.576 byte. Størrelsen ved hentning er filens størrelse. Den udpakkede størrelse er den værdi, ChilloutVRs servere angiver for uploadet, som versionsnoterne til 2026.6.0 beskriver som det anslåede hukommelsesforbrug. Spillet kontrollerer først størrelsen ved hentning. En grænse på `0` betyder ubegrænset størrelse, og et upload uden en angivet udpakket størrelse passerer altid den kontrol. Hvis en spiller havde angivet en grænse i den tidligere fælles størrelsesindstilling, beholdes den som grænse for størrelsen ved hentning.

Spillet kontrollerer aldrig størrelsen på din egen avatar, avatarer fra Build & Test, avatarer eller props, som spilleren har valgt Force Show for under personlig moderation, eller verdener. Dine egne props er underlagt dine egne grænser, så længe filtrering af egne props er slået til (`PlayerLocalPropFiltering`, som standard slået til). Hvis en prop overskrider en grænse, afviser spillet at spawne den med Prop spawn refused, "Over your max download size" eller "Over your max decompressed size". Hvis en prop alligevel ankommer og overskrider en grænse, fjerner spillet den med meddelelsen Your prop was removed.

## Grænser under filtrering [#limits-applied-while-filtering]

Spillet tæller visse komponenter i hvert indlæst eksemplar og fjerner dem, der overskrider grænsen. Avatarer og props kan hver have 100 lydkilder og 100 lydfiltre, og en prop kan have én videoafspiller. Øvrige grænser, herunder de eksperimentelle Advanced Safety-grænser, som spilleren kan slå til, fremgår af [Indholdsgrænser](/cck/content-limits).

## Lyd [#audio]

Ved klargøringen af hvert eksemplar sender spillet lyden fra hver `AudioSource` til mixergruppen for avatarer, props eller verdener og giver lydkilden en startprioritet på 64 for verdener, 128 for avatarer og 192 for props. Spillet angiver prioriteten én gang under indlæsningen og nulstiller den ikke senere.

Spillet slår altid Spatialize til på lydkilder på avatarer og props, uanset deres Spatial Blend, så lyden behandles af spillets rumlydsprocessor. Spillet begrænser rækkevidden til 40 m for lydkilder på avatarer, 80 m for lydkilder på props og 15 m for lydkilder med kort rækkevidde. En lydkilde får kort rækkevidde, når den anden spillers Long Range Audio-indstilling skjuler lyd med lang rækkevidde fra den pågældende avatar eller prop. Selve lydkilden bevares. Lydkilder i verdener beholder den Spatialize-indstilling, du har givet dem. Lyd fra [CVR Particle Sound](/cck/components/cvr-particle-sound) følger de samme regler alt efter den indholdstype, komponenten tilhører.

## Blokeret indhold, Lookalikes og status på navneskiltet [#blocked-content-lookalikes-and-the-nameplate-status]

Når en avatar ikke kan eller må indlæses for en spiller, indsætter spillet ikke længere en reserveavatar med årsagen skrevet på den. Spilleren ser en [Lookalike](/avatars/lookalikes) af avataren eller reservefiguren, som er spillets indbyggede erstatningsfigur farvet med avatarbrugerens spillerfarver. Årsagen vises som en statuslinje på navneskiltet hos spilleren, der bruger avataren. Hvis denne spiller bruger en generisk avatar, erstatter spillet en humanoid Lookalike eller reservefiguren med sin generiske erstatningsmodel.

Spillet bruger kun en Lookalike, hvis samtlige årsager er blandt følgende: inkompatibelt indhold, en avatar fra Build & Test eller en forhåndsvisning af en Lookalike, en af de to størrelsesgrænser, indstillingen Show Avatars for, mærkerne Flashing Effects, Screen Effects eller Jumpscare, serverbehandling eller Force Lookalike. Hvis skaberen har angivet, at Lookalike-udgaven ikke har nogen af avatarens indholdsmærker, tillader spillet den også ved voksenindhold og mærkerne Explicit, Suggestive, Violence, Gore og Horror. Undtagen ved Force Lookalike skal indstillingen Show Lookalikes for hos den anden spiller også omfatte spilleren, der bruger avataren. En spiller, der har valgt Force Hide for avataren, ser altid reservefiguren. Det samme gælder en spiller, hvis eksemplar ikke kunne indlæses. Her vises figuren som et rødt hologram.

De tidligere tekster på reserveavataren svarer til følgende statusser på navneskiltet.

| Tidligere tekst på reserveavataren | Status på navneskiltet |
|---------------------------------|------------------|
| Not Logged In | Not logged in, på dit eget navneskilt i loginrummet |
| Avatar Removed | Removed |
| Failed to load Avatar, Bundle Load Failure, Async Error, Error | Failed to load, også når serverbehandlingen mislykkes, eller avatarbrugerens egen klient ikke kunne indlæse avataren |
| Content Incompatible | Incompatible, som også omfatter avatarer fra Build & Test og nu også forhåndsvisninger af Lookalikes |
| Blocked by Max Size | Download size eller Decompressed size |
| Avatar Blocked by Self Moderation | Self Moderation, også ved Force Hide |
| Avatar Blocked by Visibility | Visibility, fra indstillingen Show Avatars for |
| Avatar Blocked for Mature Content | Mature |
| Avatar Blocked by (tag names) | Indholdsmærkets navn efterfulgt af ` +`, når der er flere årsager |

Nye statusser viser forløbet og den personlige moderation: Queued, Downloading N%, Loading, Waiting for wearer, Processing, Processing paused, Lookalike og Shown. [Lookalikes](/avatars/lookalikes#the-nameplate-status) beskriver betydningen af alle statusser.

Hvis din egen avatar ikke kan indlæses, bruger du selv reservefiguren som et rødt hologram. Spillet filtrerer og klargør ikke en Lookalike eller en reservefigur på samme måde som en avatar. Figurerne vises på de samme spillerlag som avatarer, `PlayerLocal` (8) for din egen og `PlayerNetwork` (10) for alle andres.

Props har ingen erstatningsmodel. Spillet undlader blot at spawne en blokeret prop. For dine egne props viser HUD meddelelsen Your prop was removed sammen med årsagen ("Prop Blocked by Self Moderation", "Blocked by Download Size", "Blocked by Decompressed Size" eller navnene på indholdsmærkerne). Spillet springer synlighedsfilteret over for dine egne props og blokerer aldrig en prop, som systemet har spawnet.

## Voksenindhold og indholdsmærker [#mature-content-and-content-tags]

Indholdsmærkerne kommer fra de metadata, der angives ved upload: `Gore`, `Horror`, `Jumpscare`, `Explicit` (nøgenhed), `Suggestive`, `Violence`, `FlashingEffects`, `LoudAudio`, `ScreenEffects` og `LongRangeAudio`. Spillet kontrollerer dem i følgende rækkefølge.

1. Hvis du under personlig moderation har valgt Force Lookalike for en spiller eller dennes avatar, viser spillet avatarens Lookalike (eller reservefiguren, hvis den ikke har en Lookalike) med status Lookalike inden alle andre kontroller. Hvis avataren er mærket med `Explicit` eller `Gore`, og du ikke har slået voksenindhold til, blokerer spillet den i stedet som voksenindhold (status Mature). Spillet anvender aldrig Force Lookalike på din egen avatar.
2. Spillet blokerer en avatar eller prop, der er skjult med Force Hide. Avatarens status er Self Moderation, og for en prop vises Prop Blocked by Self Moderation.
3. Indhold med mærket `Explicit` eller `Gore` er voksenindhold. Hvis spilleren ikke har slået voksenindhold til (kontoen skal have låst adgangen op og indstillingen skal være slået til), blokerer spillet indholdet med status Mature (Prop Blocked for Mature Content for en prop). Et valg om at vise indholdet under personlig moderation kan ikke tilsidesætte blokeringen.
4. Fra dette trin viser spillet indhold, som spilleren har valgt Force Show for.
5. Hvert af mærkerne `Explicit`, `Suggestive`, `FlashingEffects`, `ScreenEffects`, `Violence`, `Gore`, `Horror` og `Jumpscare` blokerer indholdet, hvis den tilsvarende indstilling under Avatar Tag Blocking eller Prop Tag Blocking skjuler det for den spiller, der bruger avataren eller spawnede proppen. Explicit og Gore, Death, Cruelty har som standard værdien Hide, og de øvrige har Show.
6. Indstillingen Show Avatars for eller Show Props for anvendes (status Visibility). Din egen avatar og dine egne props springer dette trin over.
7. Avatarer og props, der passerer kontrollen, kontrolleres mod grænsen for størrelsen ved hentning og derefter grænsen for den udpakkede størrelse. Din egen avatar og indhold, der er valgt Force Show for, er undtaget.

Trin 5 og 6 kan begge gælde. I så fald står Visibility først i statussen efterfulgt af ` +`. For avatarer vises avatarbrugerens Lookalike stadig ved Force Lookalike, Visibility, de to størrelsesgrænser og mærkerne Flashing Effects, Screen Effects og Jumpscare. Undtagen ved Force Lookalike kræver det også, at den anden spillers Show Lookalikes for-indstilling omfatter spilleren, der bruger avataren. Ved voksenindhold og de øvrige mærker vises den kun, hvis skaberen har angivet, at Lookalike-udgaven ikke har nogen af avatarens indholdsmærker. En avatar, der er skjult med Force Hide, erstattes altid af reservefiguren. Se detaljerne under [Lookalikes](/avatars/lookalikes#content-tags-and-filters).

Mærkerne `LoudAudio` og `LongRangeAudio` blokerer aldrig en hel avatar eller prop. Lydfiltrene i tabellen ovenfor virker på komponenterne uanset indholdsmærkerne.

På avatarer kan du mærke enkelte GameObjects med [Advanced Tagging](/cck/components/cvr-avatar). Posterne gælder kun, når Enable Advanced Tagging (`enableAdvancedTagging`) er slået til. Ellers ignorerer spillet en udfyldt liste ved alle nedenstående kontroller. Når spillet klargør et eksemplar, destruerer det hver post med mærker, som den anden spiller filtrerer fra, og aktiverer dens `fallbackGameObject`. Spillet fjerner også poster med mærket `Explicit` eller `Gore`, når den anden spiller har slået voksenindhold fra. Hvis kontoen ikke har låst adgangen op, sker det allerede ved indlæsning af indholdspakken.

## Serverbehandling [#server-processing]

ChilloutVRs servere behandler uploadede avatarer, props og verdener. Hvis API'et angiver, at et upload stadig er under behandling, venter spillet, indtil opgaven er færdig, før det henter filen. Der er ingen tidsgrænse. Ifølge versionsnoterne til 2026.6.0 retter serverbehandlingen indhold til den aktuelle Unity-version og tilpasser shadere uden SPI, så de kan vises i VR. En indholdspakke fra Build & Test indlæses fra din disk og gennemgår aldrig serverbehandlingen.

| Indhold | Under behandling | Behandling mislykket | Behandling sat på pause |
|---------|-----------------------|-------------------|-------------------|
| Verden | Indlæsningsindikatoren viser Server Processing World. | HUD-meddelelsen World unavailable, "Processing it failed, job <id>". Indikatoren viser Processing Failed. | HUD-meddelelsen World unavailable, "Processing is paused for maintenance". Indikatoren viser Processing Paused. |
| Din avatar | Du bruger reservefiguren, og navneskiltet viser status Processing. | HUD viser Avatar unavailable, "Processing it failed, job <id>", og du bruger reservefiguren som et rødt hologram. | HUD viser Avatar unavailable, "Processing is paused for maintenance", og du bruger reservefiguren som et rødt hologram. |
| En anden spillers avatar | Spillerens status er Processing, og du ser spillerens Lookalike eller reservefiguren. | Failed to load, reservefiguren som et rødt hologram | Processing paused, reservefiguren |
| Prop i en instans | Proppen forbliver under indlæsning for alle og indlæses, når behandlingen er færdig. | Spilleren, der spawnede proppen, ser Your prop was removed, "Processing it failed, job <id>", og proppen slettes. | Proppen indlæses ikke. |
| Prop spawnet offline | HUD viser Prop is being processed, "It spawns once it's ready". Proppen spawnes kun, hvis du stadig er i samme verden. | HUD viser Cannot spawn prop, "Processing it failed, job <id>". | HUD viser Cannot spawn prop, "Processing is paused for maintenance". |

Når spillet afviser at spawne en prop, kan meddelelsen Prop spawn refused også ledsages af "Prop is being processed", "Processing it failed" eller "Processing is paused for maintenance". Ved mislykket behandling af en verden skriver spillet `Server side processing failed for world <name> (<id>). This content will be unavailable. You can report this with job ID <id>` i loggen. Ved behandling sat på pause skriver det `Server side processing is paused for maintenance. World <name> (<id>) will be unavailable until it resumes`, og ved mislykket behandling af en prop skriver det `Prop <prop id> (<instance id>) failed processing, job <id>`. Angiv opgavens id, når du indberetter et mislykket upload.

## Filtrering af brugerdefinerede shadere [#custom-shader-filtering]

Når Custom Shaders er indstillet til at skjule en avatars eller props shadere, får hvert materiale i det pågældende eksemplar sin egen instans. Spillet slår instansens shader op igen efter navn med `Shader.Find`. Hvis spillet finder en shader med navnet, bruger materialet den. Ellers bruger materialet Unitys `Standard`-shader. Filteret omfatter også materialer, der kun bruges ved animerede materialeskift, så et skift ikke kan gendanne den oprindelige shader. Forhåndsvisningen af avatarer i menuerne anvender kun filtrene for partikler og brugerdefinerede shadere.

Fordi `Standard` bevarer egenskaber med samme navne, vil et materiale, der også gemmer sin hovedtekstur i `_MainTex` og sin farve i `_Color`, stadig se nogenlunde korrekt ud med erstatningsshaderen.

## Shadere uden single pass instanced-understøttelse [#shaders-without-single-pass-instanced-support]

ChilloutVR renderer i VR med single pass instanced-stereo (SPI). Shadere, der er skrevet til den gamle stereometode med dobbelt bredde, kan blive vist i kun det ene øje. API'et kan stadig markere et upload som indhold uden SPI, men detaljesiderne advarer ikke længere om det, og spillet udskifter ikke længere shaderne på avatarer og props uden SPI i nogen verden. Ifølge versionsnoterne til 2026.6.0 tilpasser ChilloutVRs servere nu indhold uden SPI, så det vises med SPI.

En verden, som spillet stadig behandler som en verden uden SPI, renderes i VR med den manuelle løsning med flere gennemløb. Hvert øje renderes af sit eget kamera, og det globale shadernøgleord `CVR_NON_SPI_HACK` er slået til. I loggen står der `World loaded, non-SPI world detected. Manual multi-pass mitigation strategy selected.` Når du skifter til VR i en sådan verden, beder spillet ikke længere om bekræftelse. Desktop-tilstand påvirkes ikke, så test ældre indhold i VR.

## Rettelser til ældre indhold [#legacy-content-fixes]

Det aktuelle spilbuild retter ikke længere ældre indholdspakker under indlæsning. En `MeshCollider` med et ulæsbart mesh forbliver uændret. Indhold markeret som indhold uden SPI beholder sine shadere. Spillet skifter ikke græs på terræn i verdener bygget med Unity 2019 tilbage til indholdspakkens shader til bølgende græs. TextMeshPro-tekst i indhold bygget før Unity 6 får ikke længere `keepGammaVertexColors`. Ifølge versionsnoterne til 2026.6.0 retter ChilloutVRs servere i stedet uploads til den aktuelle Unity-version (se [Serverbehandling](#server-processing)). For verdener bygget før Unity 6 slår spillet fortsat TextMeshPro-materialernes shadere op igen efter navn.

Unity skal kunne læse et mesh for at bygge en Mesh Collider ud fra det, når collideren bruger andre Cooking Options end standardindstillingerne eller har forskellig skalering langs akserne. Slå derfor Read/Write til for de pågældende mesh, da spillet ikke længere opretter en læsbar kopi for dig.

## Materialeinstanser [#material-instancing]

Avatarer og props får kun deres egen kopi af hvert materiale i visse tilfælde. Med Minimal Instancing slået til (Settings, Experimental, Content Filter, som standard slået til) får et indlæst eksemplar kun sin egen materialeinstans for et materiale, der indeholder en rendertekstur. Spillet kopierer alle materialer, når indholdet har et Lua- eller WASM-script, når filteret for brugerdefinerede shadere udskifter shaderne, eller når spilleren slår indstillingen fra. Øvrige materialer forbliver fælles materialer fra indholdspakken, som alle indlæste eksemplarer af avataren eller proppen bruger.

Spillet kopierer også renderteksturer, der bruges af kopierede materialer, kameraers rendermål og videoafspilleres output. Spillet overtager opdateringen af Custom Render Texture i realtid fra Unity. Når et materiale kopieres, kopierer spillet også Animator Controller, så animationer, der skifter materiale, peger på kopierne. Verdener får aldrig materialekopier pr. eksemplar.

I praksis påvirker enhver skrivning til et delt materiale alle eksemplarer i instansen. [CVR Material Driver](/cck/components/cvr-material-driver) skriver til det delte materiale. Hvis hver avatar skal have sit eget udseende, skal du animere materialeegenskaber på rendereren. Unity anvender da egenskaberne pr. renderer uden at ændre assetet.

## Øvrige faste filterændringer [#other-things-the-filter-always-does]

| Omfang | Ændring |
|----|--------|
| Alt indhold | Alle GameObject-tags bliver til `Untagged`. UnityEvent-kald uden mål, kald til typer eller metoder, der ikke er tilladt for indholdstypen, og kald til objekter uden for indholdet slås fra. |
| Avatarer og props | Spillet sætter renderernes sorteringslag til `0` og sorteringsrækkefølgen til højst `1`. Det fjerner en `Camera` uden måltekstur og begrænser kameraets Depth til intervallet `1` til `99`. Spatialize slås til på alle lydkilder (se [Lyd](#audio)). |
| Verdener | Spillet deaktiverer en `Camera` uden måltekstur og flytter objekter på reserverede lag til `Default` (se [Lag](/cck/layers)). |
| Props | Spillet flytter objekter på lag, som props ikke må bruge, til `Default` (se [Lag](/cck/layers)). |
| Avatarer | Spillet flytter alle objekter til laget for den lokale spiller eller laget for andre spillere. |

## Tilpasning af indhold til filtrene [#making-your-content-survive-the-filter]

| Område | Opsætning |
|------------|---------|
| Lyd | Hold antallet under 100 lydkilder, og tilpas lydene til rumlydsprocessorens rækkevidde (se [Lyd](#audio)). Undgå at bruge Spatial Blend til at gøre dem hørbare overalt. Undgå at være afhængig af lydfiltre, da de fleste spillere kun tillader dem for venner. |
| Kameraer og projektorer | Giv hvert kamera en rendertekstur som mål, og kontrollér, at indholdet stadig ser korrekt ud, når kameraerne filtreres fra. |
| Brugerdefinerede shadere | Sørg for, at `_MainTex` og `_Color` er udfyldt, så materialet ser rimeligt ud med `Standard` som erstatningsshader, og brug shadere med SPI-understøttelse. |
| Ældre uploads | Upload igen med en aktuel CCK-version. Spillet retter ikke længere selv ældre indhold ved indlæsning. |
| Mesh Collider | Slå Read/Write til for mesh, som en Mesh Collider bruger med andre Cooking Options end standardindstillingerne eller med forskellig skalering langs akserne. |
| Mærkede dele | Angiv avatarens indholdsmærker retvisende, og tilføj Advanced Tagging-poster med et `fallbackGameObject`, så dele, der filtreres fra, får en erstatning. |
| Collidere, stof og lys | Gør dem valgfrie. Andre spillere kan slå dem alle fra. |
| Scripts | Sørg for, at indholdet kan bruges, når dets scripts ikke kører. Som standard starter Lua-scripts kun, og WASM-scripts på scriptinggrenen findes kun, hos spilleren, der bruger avataren eller spawnede proppen, samt hos dennes venner. Den offentlige gren fjerner Lua- og WASM-scripts helt. |
| Filstørrelse | Hold avatarer og props under 200 MB ved hentning og 500 MB i udpakket størrelse, som er de grænser, alle spillere starter med. Hold dem endnu mindre af hensyn til spillere, der sænker grænserne. |
| Dit udseende, når avataren ikke vises | Kontrollér din avatars [Lookalike](/avatars/lookalikes), som andre spillere ser, når de filtrerer eller skjuler din avatar, eller endnu ikke har indlæst den. |
| GameObject-tags | Undgå at være afhængig af dem. Spillet nulstiller dem alle til `Untagged`. |
| UnityEvents | Kald kun tilladte mål i dit eget indhold. |
| Delte materialer | Regn med, at materialeændringer vises på alle eksemplarer, medmindre materialet har sin egen instans (se ovenfor). |

## Kameraer med en tekstur som rendermål [#cameras-that-render-to-a-texture]

Når et kamera har renderet til en `targetTexture`, knytter spillet kameraet til dets GameObject. Når dette GameObject deaktiveres, slår spillet kameraet fra, hvis det var slået til. Når GameObject aktiveres igen, slår spillet kameraet til, selv hvis et script eller en animation i mellemtiden har slået kameraet fra. Hvis du slår en sådan kamerakomponent fra, mens dens GameObject er inaktivt, kan du derfor forvente, at kameraet bliver slået til igen, når GameObject aktiveres.

## Relaterede sider [#related]

[Tilladte komponenter](/cck/allowed-components) viser, hvilke komponenter de forskellige indholdstyper kan beholde, og hvordan du kan se, hvad der er fjernet. [Indholdsgrænser](/cck/content-limits) beskriver grænserne for hver indholdstype, [Lag](/cck/layers) gennemgår lagreglerne, og [Lookalikes](/avatars/lookalikes) forklarer, hvad spillerne ser i stedet for en avatar, de ikke viser. Siderne under [CCK-komponenter](/cck/components/) angiver, hvilken filterkategori hver komponent tilhører.
