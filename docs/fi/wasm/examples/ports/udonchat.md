---
title: UdonChatin WASM-sovitus
description: UdonChatin pääohjaimen ja tapahtumankäsittelijän CVR WASM -sovitus, jossa merkkijonoihin perustuva EventReceiver korvataan suorilla metodikutsuilla ja erillisillä verkkoviestien lähetyskutsuilla.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/UdonChat/ChatController.cs
sourceHash: "55636cfb8507"
---

UdonChatin perustoiminto on siirrettävissä suoraan CVR WASMiin. Skripti lukee `InputField`-komponentin tekstin, lähettää keskusteluviestin kaikille ja lisää sen keskustelulokiin. Paketin UdonStringEvent-tapahtumaväylä (`EventReceiver.SendEvent(name, payload)`) voidaan korvata viitteellä ja metodikutsulla, sillä WASM-skriptit voivat kutsua toistensa metodeja suoraan. Maailman omaa näppäimistöjärjestelmää ei ole sovitettu, koska CVR:n sisäänrakennettu tekstinsyöttö tekee sen 13 näppäinten tilaa seuraavaa skriptiä tarpeettomiksi.

## Sovituksen kattavuus [#what-ports-and-what-doesnt]

| UdonChatin skripti | Toimivuus sovituksessa |
| --- | --- |
| `ChatController` | Sovitettu (`ChatController.cs`) |
| `ChatEventHandler` | Sovitettu (`ChatEventHandler.cs`), kutsutaan suoraan ilman tapahtumaväylää. |
| `UdonLogger` + `LoggerButtons` | Sovitettu yksinkertaisemmaksi rengaspuskuriksi tiedostossa `UdonChatLog.cs`. |
| `EventEmitter` / `EventReceiver` (UdonStringEvent) | Poistettu, sillä suorat kutsut korvaavat väylän. |
| `InWorldKeyboardManager` ja 12 näppäimistöskriptiä | Jätetty pois. Käytä pelin omaa näppäimistöä. |
| `PlayerTracker`, `GenericButton*`, `KeyEventListener` | Jätetty pois, sillä ne palvelevat alkuperäisen näppäimistön käyttöliittymää. |

## Sovituksen toteutus [#port-strategy]

### EventReceiverin merkkijonovälityksen korvaaminen suorilla kutsuilla [#from-eventreceiver-string-dispatch-to-direct-calls]

UdonSharpissa ei ole yleiskäyttöisiä funktio-osoittimia tai delegaatteja käyttäytymiskomponenttien välisiin kutsuihin, joten UdonChat valitsee kutsuttavan metodin merkkijonona annetun nimen perusteella.

```csharp
// Udon original — broadcast
receiver.SendEvent("ChatMessage", message.Replace(",", "|"));

// Udon original — handler
switch (e[0])
{
    case "ChatMessage": logger.Notice(characterName + ": " + e[1]); break;
}
```

WASMissa riittää viite kohteeseen ja suora metodikutsu.

```csharp
// WASM port — broadcast over the network + deliver to the local handler
Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
// handler invoked on receive, author taken from the network sender
receiver.Handle(sender.GetUsername(), text);
```

### Verkkoliikenne [#networking]

Viestin lähetys kaikille tehdään kutsulla `Networking.SendMessage`, jonka argumentti `loopback: true` välittää viestin myös lähettäjälle ja lisää sen tämän keskustelulokiin. Viesti sisältää tiedot `[byte tag, string text]`. `BufferWriter.Write(string)` lisää null-arvon ilmaisevan lipun ja tekstin pituustiedon, ja `BufferReader.Read(out string)` lukee ne. Kirjoittajan nimi saadaan vastaanoton takaisinkutsun argumentista `sender` viestin sisällön sijaan, joten toisen pelaajan nimellä ei voi lähettää viestejä. Vastaanottajat myös lyhentävät tekstin enintään kentän `maxMessageLength` määrittämään pituuteen.

### Kiellettyjen sanojen suodatin [#bad-word-filter]

Suodatin on mukana sovituksessa. Se muuntaa yleiset leet-merkinnät takaisin kirjaimiksi (`1→i`, `3→e` jne.), vaihtaa tekstin pieniksi kirjaimiksi ja etsii kielletyt sanat yksitellen kutsulla `IndexOf(..., OrdinalIgnoreCase)`. Kaikki tarkistukset tehdään paikallisesti lähettäjän peliasiakkaalla ennen viestin lähettämistä muille pelaajille.

## Käyttöönotto [#wiring]

1. Luo Canvas ja lisää siihen maailmakoordinaatistossa toimiva `InputField` tekstinsyöttöä varten, `Text` keskustelulokia varten sekä `Button` lähetystä varten.
2. Lisää `ChatController` komponentin `InputField` yhteyteen. Kytke kenttään `input` komponentti `InputField` ja kenttään `receiver` komponentti `ChatEventHandler` (katso jäljempänä). Täytä taulukko `badWords` Inspectorissa.
3. Aseta lähetyspainikkeen OnClick-tapahtuman kohteeksi `ChatController.OnSendClicked`.
4. Lisää `ChatEventHandler` GameObjectiin, joka on ohjaimen objektin rinnalla saman yläobjektin alla, ja kytke sen kenttään `logger` komponentti `UdonChatLog`.
5. Kytke `UdonChatLog`-komponentin kenttään `output` lokia näyttävä `Text`.

## Testaus [#test-it]

Keskustelu toimii maailmaskriptillä. Lähetä maailma ja liity siihen kahdella peliasiakkaalla. Kirjoita toisella peliasiakkaalla viesti ja paina lähetyspainiketta. Viesti näkyy molempien peliasiakkaiden keskustelulokissa lähettäjän käyttäjänimen kanssa. Kokeile taulukossa `badWords` olevaa sanaa ja varmista, ettei viesti koskaan päädy toiselle peliasiakkaalle.

## Lähdekoodi [#source]

Sovituksen lähdekoodi löytyy tiedostoista [`examples/ports/UdonChat/ChatController.cs`](/assets/examples/ports/UdonChat/ChatController.cs), [`examples/ports/UdonChat/ChatEventHandler.cs`](/assets/examples/ports/UdonChat/ChatEventHandler.cs) ja [`examples/ports/UdonChat/UdonChatLog.cs`](/assets/examples/ports/UdonChat/UdonChatLog.cs).
