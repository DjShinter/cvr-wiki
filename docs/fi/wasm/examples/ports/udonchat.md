---
title: UdonChatin WASM-sovitus
description: UdonChatin pääohjaimen ja tapahtumankäsittelijän CVR WASM -sovituksessa merkkijonon perusteella toimivan EventReceiverin tilalla ovat suorat metodikutsut ja erilliset verkkoviestien lähetyskutsut.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/UdonChat/ChatController.cs
sourceHash: "511b855dd8df"
---

UdonChatin perustoiminnon voi siirtää sellaisenaan CVR WASMiin. Skripti lukee tekstin `InputField`-komponentista, lähettää viestin kaikille ja näyttää sen keskustelulokissa. WASM-skriptit voivat kutsua toistensa metodeja suoraan, joten sovituksessa paketin UdonStringEvent-tapahtumaväylän (`EventReceiver.SendEvent(name, payload)`) tilalle riittävät objektiviite ja metodikutsu. Koska CVR:ssä on sisäänrakennettu tekstinsyöttö, sovituksesta jäävät pois sekä maailman oma näppäimistö että sen 13 näppäinten tilaa seuraavaa skriptiä.

## Sovituksen kattavuus [#what-ports-and-what-doesnt]

| UdonChatin skripti | Toimivuus sovituksessa |
| --- | --- |
| `ChatController` | Sovitettu tiedostoon `ChatController.cs`. |
| `ChatEventHandler` | Sovitettu tiedostoon `ChatEventHandler.cs`. Käsittelijää kutsutaan suoraan. |
| `UdonLogger` + `LoggerButtons` | Korvattu tiedostossa `UdonChatLog.cs` yksinkertaisemmalla rengaspuskurilla. |
| `EventEmitter` / `EventReceiver` (UdonStringEvent) | Suorat kutsut korvaavat tapahtumaväylän. |
| `InWorldKeyboardManager` ja 12 näppäimistöskriptiä | Jätetty pois. Käytä pelin omaa näppäimistöä. |
| `PlayerTracker`, `GenericButton*`, `KeyEventListener` | Jätetty pois, sillä ne palvelevat vain alkuperäisen näppäimistön käyttöliittymää. |

## Sovituksen toteutus [#port-strategy]

### Suorat metodikutsut [#from-eventreceiver-string-dispatch-to-direct-calls]

Koska UdonSharp ei tarjoa yleiskäyttöisiä funktio-osoittimia tai delegaatteja käyttäytymiskomponenttien välisiin kutsuihin, UdonChat päättelee kutsuttavan metodin merkkijonona annetusta nimestä.

```csharp
// Udon original — broadcast
receiver.SendEvent("ChatMessage", message.Replace(",", "|"));

// Udon original — handler
switch (e[0])
{
    case "ChatMessage": logger.Notice(characterName + ": " + e[1]); break;
}
```

WASM-toteutus säilyttää viitteen kohdeobjektiin ja kutsuu sen metodia suoraan.

```csharp
// WASM port — broadcast over the network + deliver to the local handler
Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
// handler invoked on receive, author taken from the network sender
receiver.Handle(sender.GetUsername(), text);
```

### Verkkoliikenne [#networking]

Skripti lähettää viestin kaikille kutsulla `Networking.SendMessage`. Argumentin `loopback: true` ansiosta viesti välittyy myös lähettäjälle ja näkyy tämän lokissa. Viestin sisältö `[byte tag, string text]` koostuu yhden tavun viestitunnisteesta ja tekstistä. `BufferWriter.Write(string)` ilmaisee lipulla, onko merkkijono null, ja kirjoittaa pituustiedon tekstin eteen. Vastaanottaja lukee molemmat tiedot kutsulla `BufferReader.Read(out string)`.

Kirjoittajan nimi saadaan vastaanoton takaisinkutsun argumentista `sender`, joten viestin sisältöä muuttamalla ei voi esiintyä toisen pelaajan nimellä. Vastaanottava skripti lyhentää tekstin tarvittaessa kentässä `maxMessageLength` määritettyyn enimmäispituuteen.

### Kiellettyjen sanojen suodatin [#bad-word-filter]

Sovitus säilyttää kiellettyjen sanojen suodattimen, joka tarkistaa viestin lähettäjän peliasiakkaalla ennen lähetystä. Suodatin muuntaa tavalliset leet-merkinnät takaisin kirjaimiksi (`1→i`, `3→e` ja niin edelleen), vaihtaa tekstin pieniksi kirjaimiksi ja etsii kunkin kielletyn sanan kutsulla `IndexOf(..., OrdinalIgnoreCase)`.

## Käyttöönotto [#wiring]

1. Luo maailmakoordinaatistossa toimiva Canvas. Lisää siihen `InputField` viestin kirjoittamiseen, `Text` keskustelulokin näyttämiseen ja `Button` viestin lähettämiseen.
2. Lisää `ChatController` objektiin, jossa on `InputField`. Aseta kentän `input` kohteeksi `InputField` ja kentän `receiver` kohteeksi `ChatEventHandler` (katso vaihe 4). Anna kielletyt sanat Inspectorin `badWords`-taulukossa.
3. Kytke lähetyspainikkeen OnClick-tapahtuma kutsumaan metodia `ChatController.OnSendClicked`.
4. Lisää `ChatEventHandler` GameObjectiin, joka on hierarkiassa ohjaimen GameObjectin rinnalla saman yläobjektin alla. Aseta sen `logger`-kentän kohteeksi `UdonChatLog`.
5. Aseta `UdonChatLog`-komponentin kentän `output` kohteeksi lokia näyttävä `Text`-komponentti.

## Lähdekoodi [#source]

Sovituksen lähdekoodi on jaettu tiedostoihin [`examples/ports/UdonChat/ChatController.cs`](/assets/examples/ports/UdonChat/ChatController.cs), [`examples/ports/UdonChat/ChatEventHandler.cs`](/assets/examples/ports/UdonChat/ChatEventHandler.cs) ja [`examples/ports/UdonChat/UdonChatLog.cs`](/assets/examples/ports/UdonChat/UdonChatLog.cs).
