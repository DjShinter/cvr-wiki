---
title: "Tekoäly apuna Lua-skriptien kirjoittamisessa"
description: "Järjestelmäkehote, viitesivut ja julkaisua edeltävä tarkistuslista auttavat varmistamaan, että Claude, Gemini, ChatGPT ja paikalliset mallit käyttävät ChilloutVR:n Lua-rajapintaa oikein."
tags: [lua, ai, workflow]
sourceHash: "3f5853db64f6"
---

Kielimallit kirjoittavat oletuksena vakio-Luaa. Jos malli ei tunne CVR:n rajapintaa, se voi keksiä omia rajapintakutsuja tai turvautua esimerkiksi kutsuihin `io.open`, `socket.http` tai `os.execute`. Lisää alla olevat rajoitukset järjestelmäkehotteeseen ja ohjaa malli viitesivuille, jotta se tietää, mitä rajapinta tarjoaa. Tarkista ennen julkaisua jokainen kutsu [sidontaluettelosta](/lua/api/bindings/).

## Järjestelmäkehote [#system-prompt]

Lisää alla oleva tekstilohko siihen kohtaan, jota työkalu käyttää järjestelmäkehotteena. Se voi olla Clauden projektiohje, Geminin Gem, ChatGPT:n mukautetut ohjeet tai Ollaman Modelfilen `SYSTEM`-rivi. Tekstilohko sisältää vain olennaiset taustatiedot, mutta ne riittävät torjumaan useimmat keksityt ominaisuudet.

```text
You are helping write a Lua script for ChilloutVR (CVR). It runs in the CVR
client under a modified MoonSharp interpreter. Constraints you MUST respect:

1. Only these standard libraries exist: basic functions (print, type, pairs,
   tostring, select, ...), string, table, math, coroutine, bit32, metatables
   and os time functions (os.time, os.clock, os.date). There is NO io, NO
   os.execute, NO debug, NO load/loadstring/dofile, NO pcall/xpcall/error.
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
5. Entry points are global functions with Unity names (Start, Update,
   FixedUpdate, LateUpdate, OnTriggerEnter, ...) and CVR events
   (OnPlayerJoined, OnPlayerLeft, OnLocalPlayerAvatarLoaded,
   OnRemotePlayerAvatarLoaded, OnInstanceConnected, OnSpawnableCreated, ...).
6. Every wrapped member is gated by Environment x Object x Owner x Scope.
   Writes usually require the target to be inside the script's own content.
7. Persistence is Storage.Public / Storage.Private (Get*/Set*/HasValue/Clear).
   There is no Save() call; the game saves automatically.
8. Reference documentation lives at https://cvr.wiki/lua. Read those pages
   before answering API questions.

When you are unsure whether a function exists, say so instead of inventing it.
```

## Mallin viiteaineisto [#pages-to-give-the-model]

Pyydä mallia avaamaan alla mainitut sivut tai liitä niiden sisältö keskusteluun.

| Sivu | Sivun sisältö ja käyttötarkoitus |
| --- | --- |
| `/lua/api/bindings/` ja sieltä linkitetyt moduulisivut | Kaikki Luan käytettävissä olevat tyypit moduuleittain, mukaan lukien `require()`-kutsulla ladattavat moduulit. |
| `/lua/api/context-and-permissions/` | Käyttöoikeusmalli, jonka tunteminen auttaa mallia välttämään kutsuja, jotka aiheuttavat poikkeuksen ajon aikana. |
| `/lua/api/globals/` | Globaalien muuttujien ja funktioiden oikeat nimet. |
| `/lua/api/events/` | Tapahtumafunktiot nimineen ja argumentteineen. |
| `/lua/api/storage/` | Pysyvän tallennuksen rajapinta, jonka avulla malli osaa tallentaa tiedot ilman `io.open`-kutsua. |
| `/lua/security/` | Liitä tämä sivu keskusteluun, jos malli yrittää ”salata” suoraan koodiin kirjoitetun salasanan. |
| `/lua/examples/` ja `/lua/recipes/` | Esimerkkejä valmiista toteutustavoista. |

Pyydä mallia avaamaan osoitteet suoraan, jos työkalu voi hakea sivuja verkosta, kuten Clauden verkkohaulla, Geminin verkkolähteillä tai ChatGPT:n selauksella. Näin vastaukset voivat perustua viitesivuihin koulutusaineistosta opittujen tietojen sijaan.

## Työkalukohtaiset ohjeet [#tool-notes]

| Työkalu | Ohjeet |
| --- | --- |
| Claude | Lisää tekstilohko projektiohjeisiin. Pyydä mallia avaamaan viitesivut ennen kirjoittamista ja kommentoimaan koodia vain, jos ratkaisun peruste jää muuten epäselväksi. |
| Gemini | Lisää tekstilohko Gemiin ja toista rajoitukset pitkissä keskusteluissa, sillä Gemini palaa vakio-Luaan muita malleja nopeammin. |
| ChatGPT | Lisää tekstilohko mukautettuihin ohjeisiin tai projektiin. Päättelymalli toimii hyvin, kun se ensin luettelee sidonnat, joita se aikoo käyttää. |
| Paikalliset mallit | Muotoile Modelfileen kirjattavat rajoitukset lyhyiksi ja yksiselitteisiksi lauseiksi. Pienet mallit keksivät herkästi rajapintoja, joten pyydä mallia ensin suunnittelemaan toteutus ja vasta sitten kirjoittamaan koodi. |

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

Pyydä mallia luettelemaan ensin moduulit ja tapahtumat sekä odottamaan vahvistusta ennen kirjoittamista, jotta useimmat keksityt rajapinnat voi havaita ennen kuin ne päätyvät koodiin.

## Tavallisia virheitä mallin tuottamassa koodissa [#common-mistakes]

| Virhe | Seuraus tai toimiva toteutustapa |
| --- | --- |
| `require("socket")`, `require("http")`, `require("CVR.Network")` | Moduulit eivät lataudu, koska ChilloutVR:n Lua-ympäristössä ei ole verkkorajapintaa. |
| `io.open`, `os.execute` | Kutsut puuttuvat Lua-ympäristöstä. Tallenna tiedot pysyvästi `Storage`-rajapinnan kautta ja lue aika `UnityEngine.Time`-tyypin tai `os.time()`-funktion avulla. |
| `pcall` / `error` | Virheenkäsittelykirjastoa ei ladata, joten tarkista arvot ennen kutsua esimerkiksi `IsValid`-funktiolla. |
| `debug.*`, `load`, `loadstring` | ChilloutVR:n Lua-ympäristö ei tarjoa näitä toimintoja. |
| Pienellä alkukirjaimella kirjoitetut tai keksityt globaalit nimet (`players`, `boundObjects`, `PublicBin`) | Oikeat nimet ovat sivulla [Globaalit muuttujat ja funktiot](/lua/api/globals/). |
| Ajoitus pitkillä korutiineilla | Koska skripti toimii tapahtumien ohjaamana, ajastimet sopivat paremmin `Update()`-funktioon. |
| Sidottujen tyyppien käyttäytymisen muuttaminen ajon aikana | Kääreiden kautta käytettävät Unity- ja CVR-objektit ovat userdata-arvoja, joten niille ei voi asettaa metataulua `setmetatable`-kutsulla. |

## Julkaisua edeltävä tarkistuslista [#checklist-before-you-ship]

1. Tarkista, että jokainen `require(...)`-kutsu kohdistuu johonkin kahdeksasta ladattavasta moduulista.
2. Varmista, että jokainen metodikutsu löytyy sidontojen viitesivuilta. Anna skripti uudelleen mallille yhdessä sidontasivun kanssa ja pyydä mallia osoittamaan kutsut, joille se ei löydä vastinetta.
3. Varmista, että skriptin ylimmällä tasolla suoritetaan vain määrittelyt ja tapahtumafunktiot.
4. Varmista, ettei koodiin ole kirjoitettu suoraan salaisuuksia. Katso [Tietoturva](/lua/security/).
5. Suojaa vain omistajalle sallitut kutsut tarkistamalla ensin `IsWornByMe` tai `IsSpawnedByMe`.
6. Varmista, että skripti kirjoittaa vain tarkoitettuihin tallennusavaimiin, sillä yksityisen tallennustilan tiedot säilyvät istunnosta toiseen.

## Miksi malli ei pääse skriptin kirjoittamisessa eteenpäin? [#when-the-model-is-stuck]

Anna mallille oikean kääreluokan nimi, sillä pelkkä kuvaus ei ohjaa mallia yhtä tarkasti. Sidontasivuilla on esimerkiksi luokka `_LUAINSTANCE_ScriptedCamera`.

Pyydä mallia kuvaamaan ennen koodin kirjoittamista, miten skriptin toiminnan voi todeta pelissä. Jos tämäkään ei auta, kokeile toista mallia, sillä mallien puutteet vaihtelevat.

## Aiheesta lisää [#see-also]

[Käyttöönotto](/lua/getting-started/), [Rajapintaviite](/lua/api/), [Konteksti ja käyttöoikeudet](/lua/api/context-and-permissions/) ja [Tietoturvaohjeet](/lua/security/).
