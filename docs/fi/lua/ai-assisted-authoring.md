---
title: "Tekoäly apuna Lua-skriptien kirjoittamisessa"
description: "Järjestelmäkehotteen, viitesivujen ja julkaisua edeltävän tarkistuslistan avulla Claude, Gemini, ChatGPT ja paikalliset mallit pysyvät ChilloutVR:n todellisen Lua-rajapinnan rajoissa."
tags: [lua, ai, workflow]
sourceHash: "08177fa872e5"
---

Kielimallit tuottavat oletusarvoisesti vakio-Luaa. Kun malli ei tunne CVR:n rajapintaa, se keksii sellaisen itse tai turvautuu esimerkiksi kutsuihin `io.open`, `socket.http` tai `os.execute`. Pidä malli oikeilla jäljillä kolmella keinolla. Liitä seuraavat rajoitukset järjestelmäkehotteeseen, anna mallille viitesivut ja tarkista jokainen kutsu [sidontaluettelosta](/lua/api/bindings/) ennen julkaisua.

## Järjestelmäkehote [#system-prompt]

Lisää seuraava tekstilohko siihen kohtaan, jota työkalu käyttää järjestelmäkehotteena. Claudessa se voi olla projektin ohjeet, Geminissä Gem, ChatGPT:ssä mukautetut ohjeet ja Ollamassa Modelfilen `SYSTEM`-rivi. Tekstilohko sisältää vain sen verran taustatietoja, että useimmat mallin keksimät ominaisuudet voi välttää.

```text
You are helping write a Lua script for ChilloutVR (CVR). It runs in the CVR
client under a modified MoonSharp interpreter. Constraints you MUST respect:

1. The interpreter follows Lua 5.2. Only these standard libraries exist:
   basic functions (print, type, pairs, tostring, select, error, assert,
   ...), string, table, math, coroutine, bit32, metatables and os time
   functions (os.time, os.clock, os.date). There is NO io, NO os.execute,
   NO debug, NO load/loadstring/dofile and NO pcall/xpcall: errors cannot
   be caught. An error inside an event stops the script for good, and an
   error in top-level code skips the rest of the file. There are no // or
   bitwise operators; use math.floor and bit32.
2. require() only loads these modules: "System", "UnityEngine",
   "UnityEngine.AI", "UnityEngine.UI", "CVR", "CVR.CCK", "TextMeshPro", "RCC".
   Anything else returns nil.
3. Globals that exist without require: PlayerAPI, AvatarAPI, InstancesAPI,
   SpawnableAPI, WorldAPI, DebugAPI, Storage, BoundObjects, Script,
   gameObject, transform, name, Hash, IsValid, cast, typeof, RunningOnClient,
   RunningOnServer, RunningInAvatar, RunningInProp, RunningInWorld,
   IsWornByMe (avatars only), IsSpawnedByMe (props only).
4. The script is client-side. Every player runs their own copy. There is no
   Lua networking API; do not invent one.
5. Entry points are global functions defined at the top level of the
   file, with Unity names (Start, Update, FixedUpdate, LateUpdate,
   OnTriggerEnter, ...) and CVR events (OnPlayerJoined, OnPlayerLeft,
   OnLocalPlayerAvatarLoaded, OnRemotePlayerAvatarLoaded,
   OnInstanceConnected, OnSpawnableCreated, ...). Each call has a 1 second
   limit; never loop for long in one frame.
   A script that handles events with Unity arguments (collisions,
   triggers) must load UnityEngine = require("UnityEngine") first.
6. A script can read almost anything but can only change objects inside
   its own avatar, prop or world. Some calls only work for the content's
   owner (IsWornByMe / IsSpawnedByMe) or only in worlds. A denied call
   raises an error and stops the script, so check before calling.
7. Persistence is Storage.Public / Storage.Private (Get*/Set*/HasValue/Clear).
   There is no Save() call; the game saves automatically.
8. Reference documentation lives at https://cvr.wiki/lua. Read those pages
   before answering API questions.

When you are unsure whether a function exists, say so instead of inventing it.
```

## Mallin viiteaineisto [#pages-to-give-the-model]

Pyydä mallia hakemaan seuraavat sivut tai liitä niiden sisältö itse keskusteluun.

| Sivu | Mallille annettavat tiedot |
| --- | --- |
| `/lua/api/bindings/` ja sieltä linkitetyt moduulisivut | Kaikki Luan käytettävissä olevat tyypit `require()`-moduuleittain ja niiden tavallisimmat jäsenet. |
| `/lua/api/context-and-permissions/` | Mitä skripti saa muuttaa ja kuka skriptin suorittaa. Ilman näitä tietoja malli tuottaa kutsuja, jotka epäonnistuvat ajon aikana ja pysäyttävät skriptin. |
| `/lua/api/globals/` | Oikeat globaalit nimet. |
| `/lua/api/events/` | Tapahtumafunktioiden nimet ja argumentit. |
| `/lua/api/storage/` | Pysyvä tallennus, jotta malli ei yritä käyttää kutsua `io.open`. |
| `/lua/security/` | Liitä tämä sivu keskusteluun, jos malli yrittää "salata" koodiin suoraan kirjoitettua salasanaa. |
| `/lua/examples/` ja `/lua/recipes/` | Esimerkkejä toimivista toteutustavoista. |

Jos työkalu voi selata verkkoa, kuten Claude verkkohaulla, Gemini verkkolähteillä tai ChatGPT selaustoiminnolla, pyydä sitä avaamaan nämä osoitteet, jotta se ei joudu turvautumaan koulutuksessa oppimiinsa tietoihin.

## Työkalukohtaiset ohjeet [#tool-notes]

| Työkalu | Ohjeet |
| --- | --- |
| Claude | Liitä tekstilohko projektin ohjeisiin. Pyydä mallia avaamaan viitesivujen osoitteet ennen koodin kirjoittamista ja lisäämään kommentteja vain, jos ratkaisun peruste ei muuten käy ilmi. |
| Gemini | Käytä tekstilohkoa Gemissä. Gemini palaa vakio-Luaan muita nopeammin, joten toista rajoitukset pitkissä keskusteluissa. |
| ChatGPT | Käytä mukautettuja ohjeita tai projektia. Päättelymallit toimivat hyvin, kun mallia pyydetään ensin luettelemaan sidonnat, joita se aikoo käyttää. |
| Paikalliset mallit | Pidä Modelfileen lisättävä tekstilohko lyhyenä ja muotoile se toteaviksi lauseiksi. Pienet mallit keksivät herkästi rajapintoja, joten kehotteen voi jakaa kahteen vaiheeseen, joissa malli ensin suunnittelee toteutuksen ja sitten kirjoittaa koodin. |

## Pyyntöpohja [#request-template]

```text
Goal: <one sentence, for example "a button that teleports the local player to a spot when clicked">

Required behaviour:
- <bullet 1>
- <bullet 2>

Constraints:
- Runs as a CVRLuaClientBehaviour on a <world | avatar | prop>.
- Uses only the bindings listed on /lua/api/bindings/.

Output:
- One Lua file.

Before writing, list the modules you will require() and the events you will
define, and wait for me to confirm.
```

Pyydä mallia ensin luettelemaan moduulit ja tapahtumat ja odottamaan vahvistusta. Näin useimmat keksityt rajapinnat voi havaita ennen kuin ne päätyvät koodiin.

## Tavallisia virheitä [#common-mistakes]

| Virhe | Seuraus tai toimiva toteutustapa |
| --- | --- |
| `require("socket")`, `require("http")`, `require("CVR.Network")` | Mikään näistä moduuleista ei lataudu, koska Lua-ympäristössä ei ole verkkorajapintaa. |
| `io.open`, `os.execute` | Nämä eivät ole käytettävissä. Käytä pysyvään tallennukseen rajapintaa `Storage` ja ajan lukemiseen tyyppiä `UnityEngine.Time` tai funktiota `os.time()`. |
| `pcall` / `xpcall` | Nämä eivät ole käytettävissä. Funktiot `error` ja `assert` ovat käytettävissä, mutta niiden aiheuttamia virheitä ei voi ottaa kiinni, joten ne pysäyttävät skriptin. Tarkista arvot ennen kutsua esimerkiksi funktiolla `IsValid`. |
| `debug.*`, `load`, `loadstring` | Nämä eivät ole käytettävissä. |
| Pienellä alkukirjaimella kirjoitetut tai keksityt globaalit nimet (`players`, `boundObjects`, `PublicBin`) | Oikeat nimet ovat sivulla [Globaalit muuttujat ja funktiot](/lua/api/globals/). |
| Pitkät silmukat tai korutiinit ajoituksessa | Tapahtumafunktion kukin kutsu saa kestää enintään yhden sekunnin, ja rajan ylittäminen pysäyttää skriptin. Laske sen sijaan kulunutta aikaa funktiossa `Update()` arvon `UnityEngine.Time.deltaTime` avulla. |
| Unityn tai pelin objektien toiminnan muuttaminen ajon aikana | Objektit ovat userdata-arvoja, ja `setmetatable` toimii vain tauluille. |

## Julkaisua edeltävä tarkistuslista [#checklist-before-you-ship]

1. Tarkista, että jokainen `require(...)`-kutsu kohdistuu johonkin kahdeksasta ladattavasta moduulista.
2. Varmista, että jokainen skriptin käyttämä tyyppi löytyy sidontasivuilta, ja kokeile pelissä jokaista jäsentä, jota niiltä ei löydy. Sivuilta löytyvät tavallisimmat jäsenet, ja olemattoman jäsenen käyttäminen aiheuttaa virheen, joka näkyy Lua-konsolissa.
3. Varmista, että skriptin ylimmällä tasolla suoritetaan vain määrittelyjä ja tapahtumafunktioita ja että kaikki tapahtumafunktiot on määritelty siellä globaaleiksi funktioiksi.
4. Varmista, ettei koodiin ole kirjoitettu suoraan salaisuuksia (katso [Tietoturva](/lua/security/)).
5. Suojaa vain omistajalle sallitut kutsut tarkistamalla ensin `IsWornByMe` tai `IsSpawnedByMe`.
6. Varmista, että skripti kirjoittaa vain tarkoitettuihin tallennusavaimiin, koska yksityisen tallennustilan tiedot säilyvät istunnosta toiseen.

## Mallin ongelmat skriptin kirjoittamisessa [#when-the-model-is-stuck]

Anna mallille tarkat tyyppien ja jäsenten nimet sidontasivuilta, esimerkiksi `UnityEngine.Camera` ja `fieldOfView` tai `Player.TeleportPlayerTo` argumenttiluetteloineen. Oikea nimi ohjaa mallia huomattavasti paremmin kuin pelkkä kuvaus.

Pyydä mallia kertomaan ennen skriptin kirjoittamista, miten skriptin toiminnan voisi tarkistaa pelissä. Jos sekään ei auta, kokeile toista mallia, sillä eri malleilla on erilaisia puutteita.

## Aiheesta lisää [#see-also]

[Käyttöönotto](/lua/getting-started/), [Rajapintaviite](/lua/api/), [Konteksti ja käyttöoikeudet](/lua/api/context-and-permissions/) ja [Tietoturvaohjeet](/lua/security/).
