# Jellyfin.Plugin.FinnishMetadata

Native Jellyfin C# metadata plugin for **Yle Areena** (`areena.yle.fi`), **Ruutu** (`ruutu.fi`), and **MTV Katsomo** (`mtv.fi`), with built-in support for **FlickFetch** `.txt` sidecar descriptions and Finnish episode naming conventions.

## Supported Filename Formats

1. **Standard `SxxExx`:**
   - `Muistojeni Karjala (2026) - S01E01 - Lapsuus Karjalassa.mkv`
2. **Finnish `Kausi XX - Jakso YY` (with or without air date):**
   - `Sarjan Nimi - Kausi 01 - Jakso 03 - Jakson nimi.mkv`
   - `Sarjan Nimi - 2024-02-05 - Kausi 01 - Jakso 03 - Jakson nimi.mkv`
   - `Sarjan Nimi (2025) - Kausi 2 Jakso 4 - Jakson nimi.mkv`
3. **Finnish `Jakso YY` (defaults to Season 1 if `Kausi` is omitted):**
   - `Erittäin salainen - Vakoilua Suomessa - 2024-02-05 - Jakso 01 - Seksiä, rakkautta ja vakoilua.mkv`
4. **FlickFetch Sidecar `.txt` Files:**
   - Automatically reads `<video_filename>.txt` in the same folder for episode/movie descriptions (ignoring `.srt` subtitle files).

## Only Finnish Content

With **Only Finnish content** enabled in the plugin settings (the default), automatic matches are skipped for shows and movies that have no Finnish audio track, unless TMDB does not know the title. Files without audio language tags are not skipped. IDs in folder names (`[1-78389903]`, `[ruutu-4839488]`, `[katsomo-a4589b05fe34c07b81bb]`) and items you identify yourself always apply.

## Yle API Key

Yle Areena title search needs an API key. Order your own at <https://tunnus.yle.fi/api-avaimet> and enter the App ID and App Key in the plugin settings. If they are blank or rejected, the plugin falls back to the key of the Areena website, which may stop working at any time.

## Installing in Jellyfin

Requires Jellyfin 10.10 or newer.

### From the plugin catalog (recommended)

1. In Jellyfin, go to **Dashboard -> Plugins -> Manage Repositories** (called **Repositories** or **Catalog** in some versions) and add a repository with this URL:

   ```text
   https://github.com/furcalor/FinnishJellyfinMetadata/releases/latest/download/manifest.json
   ```

2. Find **Finnish Streaming Metadata** among the available plugins and install it.
3. Restart Jellyfin.

New releases then show up in Jellyfin as plugin updates.

### From a release zip

1. Download `finnish-metadata_<version>.zip` from the [latest release](https://github.com/furcalor/FinnishJellyfinMetadata/releases/latest).
2. Extract it into a new folder named `FinnishMetadata` in the Jellyfin `plugins` directory:
   - **Linux:** `/var/lib/jellyfin/plugins/FinnishMetadata/`
   - **Docker:** `/config/plugins/FinnishMetadata/`
   - **Windows:** `%ProgramData%\Jellyfin\Server\plugins\FinnishMetadata\`
3. Restart Jellyfin.

If you installed the plugin by hand before, delete the old folder first so that it is not loaded twice.

### After installing

1. Go to **Dashboard -> Libraries -> [Your Library] -> Manage Library** and enable **Finnish Streaming (Areena, Ruutu, Katsomo)** under the Series and Movie fetchers, **Finnish Streaming Episode Provider** under the Episode fetchers and **Finnish Streaming Images** under the image fetchers.
2. Refresh existing shows with **Replace all metadata**.

## Building the Plugin

Requires the **.NET 8.0 SDK**.

```bash
dotnet build Jellyfin.Plugin.FinnishMetadata.sln -c Release
```

The DLL is written to `Jellyfin.Plugin.FinnishMetadata/bin/Release/net8.0/`.

## Publishing a Release

Push a version tag:

```bash
git tag v1.1.0
git push origin v1.1.0
```

The [release workflow](.github/workflows/release.yml) builds the plugin with that version number and publishes a GitHub release with the zip and the `manifest.json` that Jellyfin reads. Always use a higher version than the last one, otherwise Jellyfin does not offer it as an update.
