<div align="center">

<img src="src/Piccino/wwwroot/favicon.svg" width="96" alt="Piccino logo">

# Piccino

**Short names for the links you open every day.**<br>
Type `localhost:5211/gh` and your GitHub opens. For Windows and Linux, only on your computer.

<p>
  <a href="https://github.com/ProjectFede/Piccino/releases/latest"><img src="assets/buttons/download.svg" alt="Download"></a>
  <a href="LICENSE"><img src="assets/buttons/mit-license.svg" alt="MIT license"></a>
  <a href="src/Piccino/wwwroot/fonts/OFL.txt"><img src="assets/buttons/font-license.svg" alt="Font license"></a>
  <a href="https://dotnet.microsoft.com/download/dotnet/10.0"><img src="assets/buttons/dotnet.svg" alt=".NET 10"></a>
</p>

[Why it's useful](#why-its-useful) · [Getting started](#getting-started) · [Features](#features) · [Technical choices](#technical-choices) · [Privacy](#data-and-privacy)

**English** · [Italiano](README.it.md)

![Creating a link, QR code, tag filter and dark theme](assets/piccino.gif)

</div>

## Why it's useful

Some pages you open every day have addresses you can't remember: a repository, a ticket board, a shared document, an admin page. You end up searching for them in your history, in old chats or among hundreds of bookmarks.

With Piccino you give each one a short name and type it in the address bar. For example:

| You type | It opens |
| --- | --- |
| `localhost:5211/board` | your team's ticket board, with the filters already applied |
| `localhost:5211/timesheet` | the timesheet you fill in every Friday |
| `localhost:5211/router` | your router's settings page |
| `localhost:5211/train` | the timetable of the train you take to work |

> [!NOTE]
> Piccino is for the person who installs it: short names work only on your computer, while the app is running. It is not meant for creating links to send to other people.

You can also:

- **Update an address that changes.** Fix it once and keep typing the same name.
- **Set an expiry date** on links you need only for a while, such as those of a course: after that date they stop opening.
- **Move a page to your phone.** The QR code contains the original address, not the short one, so your phone opens it even without Piccino.
- **Tidy up.** The statistics show which links you really use and which you never open.

## Getting started

### Windows app

1. Download the zip from the [latest release](https://github.com/ProjectFede/Piccino/releases/latest) and extract it.
2. Open `Piccino.exe`: Piccino opens in its own window, using Edge or Chrome. You don't need to install .NET.

Short names keep working after you close the window. To stop Piccino, use the power button at the top. The app is not signed, so Windows may show a warning the first time.

### Linux app

1. Download the `.tar.gz` file from the [latest release](https://github.com/ProjectFede/Piccino/releases/latest) and extract it.
2. Run `./Piccino` in its folder: the page opens in your browser. You don't need to install .NET.

### From source

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

1. Download the project:

   ```powershell
   git clone https://github.com/ProjectFede/Piccino.git
   cd Piccino
   ```

2. Run it:

   ```powershell
   dotnet run --project src/Piccino
   ```

3. Open [localhost:5211](http://localhost:5211).

Press `Ctrl+C` in the terminal to stop it. The database is created automatically on first run.

## Features

- **Short names** chosen by you or taken from the site: `github.com` becomes `/github`. Type one that doesn't exist and Piccino offers to create it.
- **Groups** that open several links together: `/morning` opens your mail, calendar and tickets.
- **Quick search**: type a few letters and press Enter to open the first result.
- **Most used links** always at the top, and a summary of the ones you never open.
- **Statistics** with the clicks of the last 30 days.
- **Expiry date and click limit**, only on the links you want.
- **Colored tags**, search, filters and sorting.
- **Multiple selection** to delete several links or change their tag at once.
- **QR code** with the original address, to scan with your phone or download as an image.
- **Import from your browser** and a bookmarks bar button that saves the page you are viewing.
- **Backup** in a single file. Restoring it adds what is missing and never overwrites your links.
- **Desktop icon** and optional **start with Windows** (Windows only).
- **Light and dark theme**, on a page that adapts to the window.

Groups keep together the links you open at the same time. The same link can be in more than one:

![Three groups with their links: morning, redesign and study](assets/groups.png)

## Technical choices

ASP.NET Core with controllers, Entity Framework Core with SQLite, xUnit. The frontend is plain HTML, CSS and JavaScript, with no framework and no build step.

- **Clicks counted in the database.** Counter and limit are checked in a single atomic update: two clicks at the same moment are both counted, and the limit is never exceeded.
- **Unique names guaranteed by the database.** A case-insensitive unique index blocks duplicates even when two requests arrive together.
- **302 redirects without caching.** Every visit goes through Piccino, so it is counted. A missing link returns 404, an expired one 410.
- **All-or-nothing bulk operations.** If one of the selected links no longer exists, or a backup is not valid, nothing changes.
- **Only `http` and `https` addresses.** What you enter never becomes HTML in the page.
- **Tests on real SQLite**, not on a simulated database, including concurrent requests.

## Data and privacy

Piccino answers only on `localhost` and uses no external services, accounts or tracking. On Windows your links are stored in `%LOCALAPPDATA%\Piccino\piccino.db`: to back them up, stop Piccino and copy that file.

## Development

```powershell
dotnet build
dotnet test
```

While the app is running, you can try the API at [localhost:5211/scalar](http://localhost:5211/scalar).

```text
src/Piccino           application and API
src/Piccino/wwwroot   web page
tests/Piccino.Tests   tests
```

## License

[MIT](LICENSE). The [Space Grotesk](https://github.com/floriankarsten/space-grotesk) font is distributed under the [SIL Open Font License](src/Piccino/wwwroot/fonts/OFL.txt).
