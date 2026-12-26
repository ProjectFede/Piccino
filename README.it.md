<div align="center">

<img src="src/Piccino/wwwroot/favicon.svg" width="96" alt="Logo di Piccino">

# Piccino

**Nomi brevi per i link che apri ogni giorno.**<br>
Scrivi `localhost:5211/gh` e si apre il tuo GitHub. Per Windows e Linux, solo sul tuo computer.

<p>
  <a href="https://github.com/ProjectFede/Piccino/releases/latest"><img src="assets/buttons/scarica.svg" alt="Scarica"></a>
  <a href="LICENSE"><img src="assets/buttons/licenza-mit.svg" alt="Licenza MIT"></a>
  <a href="src/Piccino/wwwroot/fonts/OFL.txt"><img src="assets/buttons/licenza-font.svg" alt="Licenza font"></a>
  <a href="https://dotnet.microsoft.com/download/dotnet/10.0"><img src="assets/buttons/dotnet.svg" alt=".NET 10"></a>
</p>

[A cosa serve](#a-cosa-serve) · [Avvio](#avvio) · [Cosa fa](#cosa-fa) · [Scelte tecniche](#scelte-tecniche) · [Privacy](#dati-e-privacy)

[English](README.md) · **Italiano**

![Creazione di un link, QR code, filtro per tag e tema scuro](assets/piccino.gif)

</div>

> L'interfaccia è in inglese.

## A cosa serve

Alcune pagine che apri ogni giorno hanno indirizzi impossibili da ricordare: una repository, una bacheca di ticket, un documento condiviso, un pannello di gestione. Finisci per cercarle nella cronologia, nelle vecchie chat o tra centinaia di preferiti.

Con Piccino dai a ognuna un nome breve e lo scrivi nella barra degli indirizzi. Per esempio:

| Scrivi | Si apre |
| --- | --- |
| `localhost:5211/ticket` | la bacheca dei ticket del tuo team, con i filtri già applicati |
| `localhost:5211/ore` | il foglio ore da compilare ogni venerdì |
| `localhost:5211/router` | la pagina di configurazione del router |
| `localhost:5211/treno` | l'orario del treno che prendi per andare al lavoro |

> [!NOTE]
> Piccino è per chi lo installa: i nomi brevi funzionano solo sul tuo computer, mentre l'app è avviata. Non serve a creare link da mandare ad altri.

Puoi anche:

- **Aggiornare un indirizzo che cambia.** Lo correggi una volta e continui a scrivere lo stesso nome.
- **Dare una scadenza** ai link che ti servono per poco, come quelli di un corso: dopo la data scelta non si aprono più.
- **Passare una pagina al tuo telefono.** Il QR code contiene l'indirizzo originale e non quello breve, quindi il telefono la apre anche senza Piccino.
- **Fare ordine.** Le statistiche mostrano quali link usi davvero e quali non apri mai.

## Avvio

### App per Windows

1. Scarica lo zip dall'[ultima release](https://github.com/ProjectFede/Piccino/releases/latest) ed estrailo.
2. Apri `Piccino.exe`: Piccino si apre in una finestra sua, usando Edge o Chrome. Non serve installare .NET.

I nomi brevi funzionano anche dopo aver chiuso la finestra. Per spegnere Piccino usa il pulsante di accensione in alto. L'app non è firmata, quindi la prima volta Windows può mostrare un avviso.

### App per Linux

1. Scarica il file `.tar.gz` dall'[ultima release](https://github.com/ProjectFede/Piccino/releases/latest) ed estrailo.
2. Esegui `./Piccino` nella sua cartella: la pagina si apre nel browser. Non serve installare .NET.

### Dal codice

Serve [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

1. Scarica il progetto:

   ```powershell
   git clone https://github.com/ProjectFede/Piccino.git
   cd Piccino
   ```

2. Avvialo:

   ```powershell
   dotnet run --project src/Piccino
   ```

3. Apri [localhost:5211](http://localhost:5211).

Per spegnerlo premi `Ctrl+C` nel terminale. Il database si crea da solo al primo avvio.

## Cosa fa

- **Nomi brevi** scelti da te o ricavati dal sito: `github.com` diventa `/github`. Se ne scrivi uno che non esiste, Piccino ti propone di crearlo.
- **Gruppi** che aprono più link insieme: `/mattina` apre posta, calendario e ticket.
- **Ricerca rapida**: scrivi qualche lettera e premi Invio per aprire il primo risultato.
- **Link più usati** sempre in alto, e un riepilogo di quelli che non apri mai.
- **Statistiche** con i clic degli ultimi 30 giorni.
- **Scadenza e limite di clic**, da attivare solo sui link che vuoi.
- **Tag colorati**, ricerca, filtri e ordinamento.
- **Selezione multipla** per eliminare più link o cambiarne il tag insieme.
- **QR code** con l'indirizzo originale, da leggere con il telefono o scaricare come immagine.
- **Importazione dal browser** e pulsante per i preferiti che salva la pagina che stai guardando.
- **Backup** in un solo file. Il ripristino aggiunge quello che manca e non sovrascrive mai i tuoi link.
- **Icona sul desktop** e **avvio con Windows** facoltativo (solo Windows).
- **Tema chiaro e scuro**, con una pagina che si adatta alla finestra.

I gruppi tengono insieme i link che apri nello stesso momento. Lo stesso link può stare in più gruppi:

![Tre gruppi con i loro link: morning, redesign e study](assets/groups.png)

## Scelte tecniche

ASP.NET Core con controller, Entity Framework Core con SQLite, xUnit. Il frontend è in HTML, CSS e JavaScript, senza framework e senza passaggi di build.

- **Clic contati nel database.** Contatore e limite si controllano con un solo aggiornamento atomico: due clic nello stesso istante non si perdono e il limite non si supera.
- **Nomi unici garantiti dal database.** Un indice unico, che non distingue maiuscole e minuscole, blocca i doppioni anche quando due richieste arrivano insieme.
- **Redirect 302 senza cache.** Ogni apertura passa da Piccino, quindi viene contata. Un link inesistente risponde 404, uno scaduto 410.
- **Operazioni multiple tutto o niente.** Se uno dei link selezionati non esiste più, o un backup non è valido, non cambia nulla.
- **Solo indirizzi `http` e `https`.** I dati inseriti non diventano mai HTML nella pagina.
- **Test su SQLite vero**, non su un database simulato, comprese le richieste contemporanee.

## Dati e privacy

Piccino risponde solo su `localhost` e non usa servizi esterni, account o tracciamento. Su Windows i link sono in `%LOCALAPPDATA%\Piccino\piccino.db`: per fare un backup, spegni Piccino e copia quel file.

## Sviluppo

```powershell
dotnet build
dotnet test
```

Con l'app avviata, l'API si può provare su [localhost:5211/scalar](http://localhost:5211/scalar).

```text
src/Piccino           applicazione e API
src/Piccino/wwwroot   pagina web
tests/Piccino.Tests   test
```

## Licenza

[MIT](LICENSE). Il font [Space Grotesk](https://github.com/floriankarsten/space-grotesk) è distribuito con licenza [SIL Open Font License](src/Piccino/wwwroot/fonts/OFL.txt).
