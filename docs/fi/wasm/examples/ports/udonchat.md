---
title: UdonChat-sovitus
description: UdonChatin pääohjaimen ja tapahtumankäsittelijän CVR WASM -sovitus korvaa merkkijonoilla toimivan EventReceiverin suorilla metodikutsuilla ja erillisillä verkkokutsuilla.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/UdonChat/ChatController.cs
sourceHash: "511b855dd8df"
---

UdonChatin perustoiminto soveltuu suoraan CVR WASMille. Skripti lukee tekstin `InputField`-kentästä, lähettää viestin kaikille ja näyttää sen keskustelulokissa. WASM-skriptit voivat kutsua toistensa metodeja suoraan, joten sovitus korvaa paketin UdonStringEvent-tapahtumaväylän (`EventReceiver.SendEvent(name, payload)`) objektiviitteellä ja metodikutsulla. Maailman oma näppäimistö ja sen 13 näppäimiä seuraavaa skriptiä jäävät pois, sillä CVR:ssä on sisäänrakennettu tekstinsyöttö.

## Sovituksen kattavuus

| UdonChatin skripti | Toimivuus sovituksessa |
| --- | --- |
| `ChatController` | Sovitettu tiedostoon `ChatController.cs`. |
| `ChatEventHandler` | Sovitettu tiedostoon `ChatEventHandler.cs`. Käsittelijää kutsutaan suoraan. |
| `UdonLogger` + `LoggerButtons` | Korvattu tiedostossa `UdonChatLog.cs` yksinkertaisemmalla rengaspuskurilla. |
| `EventEmitter` / `EventReceiver` (UdonStringEvent) | Suorat kutsut korvaavat tapahtumaväylän. |
| `InWorldKeyboardManager` ja 12 näppäimistöskriptiä | Jätetty pois. Käytä pelin omaa näppäimistöä. |
| `PlayerTracker`, `GenericButton*`, `KeyEventListener` | Jätetty pois, sillä ne palvelevat vain alkuperäisen näppäimistön käyttöliittymää. |

## Sovituksen toteutus

### EventReceiverin merkkijonoista suoriin kutsuihin

UdonSharpissa käyttäytymiskomponenttien välisiin kutsuihin ei ole yleiskäyttöisiä funktio-osoittimia tai delegaatteja, joten UdonChat valitsee käsittelijän merkkijonona annetun nimen perusteella.

```csharp
// Udon original — broadcast
receiver.SendEvent("ChatMessage", message.Replace(",", "|"));

// Udon original — handler
switch (e[0])
{
    case "ChatMessage": logger.Notice(characterName + ": " + e[1]); break;
}
```

WASMissa voit kutsua metodia suoraan objektiviitteen kautta.

```csharp
// WASM port — broadcast over the network + deliver to the local handler
Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
// handler invoked on receive, author taken from the network sender
receiver.Handle(sender.GetUsername(), text);
```

### Verkkoliikenne

Skripti lähettää viestin kaikille kutsumalla metodia `Networking.SendMessage` asetuksella `loopback: true`. Näin lähettäjäkin vastaanottaa oman viestinsä ja näyttää sen lokissa. Viestin sisältö on `[byte tag, string text]`. `BufferWriter.Write(string)` lisää tiedon null-arvosta ja pituuden, ja `BufferReader.Read(out string)` lukee ne. Skripti hakee kirjoittajan nimen vastaanoton takaisinkutsun argumentista `sender`. Siksi lähettäjä ei voi vaihtaa nimeään muokkaamalla viestin sisältöä. Vastaanottajat myös lyhentävät tekstin enintään asetuksen `maxMessageLength` mittaiseksi.

### Kiellettyjen sanojen suodatin

Sovitus säilyttää suodattimen. Se purkaa tavalliset leet-korvaukset (`1→i`, `3→e` ja niin edelleen), muuntaa tekstin pieniksi kirjaimiksi ja etsii jokaisen kielletyn sanan kutsulla `IndexOf(..., OrdinalIgnoreCase)`. Tarkistus tapahtuu lähettäjän peliasiakkaalla ennen viestin lähetystä.

## Kytkentä

1. Luo Canvas, jossa on maailmakoordinaatistossa oleva `InputField` kirjoittamista varten, `Text` lokia varten ja `Button` lähettämistä varten.
2. Lisää `ChatController` samaan objektiin kuin `InputField`. Kytke `input` komponenttiin `InputField` ja `receiver` komponenttiin `ChatEventHandler` (katso alla). Täytä `badWords`-taulukko Inspectorissa.
3. Aseta lähetyspainikkeen OnClick-tapahtuman kohteeksi `ChatController.OnSendClicked`.
4. Lisää `ChatEventHandler` rinnakkaiseen GameObject-objektiin ja kytke sen `logger`-kenttä komponenttiin `UdonChatLog`.
5. Kytke `UdonChatLog`-komponentin `output` lokin `Text`-komponenttiin.

## Lähdekoodi

Sovituksen tiedostot ovat [`examples/ports/UdonChat/ChatController.cs`](/assets/examples/ports/UdonChat/ChatController.cs), [`examples/ports/UdonChat/ChatEventHandler.cs`](/assets/examples/ports/UdonChat/ChatEventHandler.cs) ja [`examples/ports/UdonChat/UdonChatLog.cs`](/assets/examples/ports/UdonChat/UdonChatLog.cs).
