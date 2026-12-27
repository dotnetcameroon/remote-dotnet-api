# Remote .NET API

![Build and Test](https://github.com/dotnetcameroon/remote-dotnet-api/actions/workflows/build-and-test.yml/badge.svg)

L'API de la communauté [.NET Cameroon](https://dotnet.cm) qui :

- **collecte et affiche les missions freelance .NET** ouvertes aux pays francophones ;
- **met en avant les développeurs .NET camerounais** auprès des entreprises (à venir).

**Technologies** : .NET 11, ASP.NET Core. À venir : EF Core avec SQL Server, et hébergement sur Azure.

## Architecture

```mermaid
flowchart LR
    Sources[Sources de missions] --> Collector
    Collector[Collecte planifiée] --> DB[(SQL Server)]
    DB <--> API[API ASP.NET Core]
    API --> Site[dotnet.cm]
    Freelance[Développeurs .NET camerounais] -->|profil| API
```

Ce schéma montre la cible. Les choix, le modèle de données et l'état d'avancement sont décrits dans [docs/ARCHITECTURE.md](./docs/ARCHITECTURE.md).

## Collecte des missions

> Aujourd'hui, l'API renvoie aussi des emplois salariés. En attendant le ticket [#16](https://github.com/dotnetcameroon/remote-dotnet-api/issues/16), ajoutez `contract=Contract` pour n'obtenir que les missions.

1. **Collecte** : toutes les 6 heures, chaque source activée est lue en entier.
2. **Tri** : seules restent les offres .NET ouvertes à au moins un pays francophone, quelle que soit la langue de l'annonce.
3. **Nettoyage** : les offres fermées ou expirées disparaissent, et une offre présente sur plusieurs sources n'apparaît qu'une fois.
4. **API** : les applications de la communauté lisent le résultat.

Si une source tombe en panne, ses dernières offres restent visibles 48 heures.

## Sources

| Source | Couverture | Activation | État |
|---|---|---|---|
| [Himalayas](https://himalayas.app/api) | Télétravail, tous pays | Active par défaut, sans clé | Testée en réel |
| [France Travail](https://francetravail.io) | France | `ClientId` et `ClientSecret` | Testée uniquement avec des réponses simulées |
| [Adzuna](https://developer.adzuna.com) | France, Belgique, Suisse, Canada | `AppId` et `AppKey` | Testée uniquement avec des réponses simulées |

### Règles à respecter

Les offres appartiennent à leurs sources. Toute application qui les affiche doit :

- citer la source avec un lien visible ;
- utiliser le champ `url` tel quel pour le bouton « Postuler » ;
- ne pas transmettre les offres à d'autres sites, ni par un flux, ni par des données structurées `JobPosting`.

C'est pour cette raison que l'API demande une clé, réservée aux applications de la communauté.

## Démarrer

Prérequis : [SDK .NET 11](https://dotnet.microsoft.com/download/dotnet/11.0).

```sh
dotnet run --project src/RemoteDotnetApi.Api
curl -H "X-Api-Key: dev-key" "http://localhost:5080/api/jobs?country=CM&contract=Contract"
```

La première collecte prend quelques minutes, car les requêtes sont espacées pour respecter les limites des sources.

Pour lancer une seule collecte, sans l'API :

```sh
dotnet run --project src/RemoteDotnetApi.Collector
```

Le programme s'arrête ensuite, avec un code d'erreur si toutes les sources ont échoué. En attendant SQL Server ([#13](https://github.com/dotnetcameroon/remote-dotnet-api/issues/13)), l'API ne voit pas ses résultats avant son prochain redémarrage : elle continue donc à collecter elle-même. Ne lancez pas les deux en même temps sur le même fichier.

```sh
dotnet test
```

## API

Toutes les routes `/api` exigent l'en-tête `X-Api-Key`.

| Route | Description |
|---|---|
| `GET /api/jobs` | Offres ouvertes, de la plus récente à la plus ancienne |
| `GET /api/jobs/{id}` | Une offre |
| `GET /api/sources` | État de chaque source |
| `GET /health` | État du service, sans clé |
| `GET /openapi/v1.json` | Description OpenAPI, sans clé |

Filtres de `GET /api/jobs` :

| Paramètre | Exemple | Description |
|---|---|---|
| `q` | `blazor` | Texte cherché dans le titre, l'entreprise et le résumé |
| `country` | `CM` | Code ISO d'un pays francophone |
| `remote` | `true` | Télétravail |
| `contract` | `Contract` | `Contract` (missions freelance), `FullTime`, `PartTime`, `Temporary`, `Internship`, `Other` |
| `page`, `pageSize` | `1`, `20` | 100 offres par page au maximum |

## Configuration

Par variables d'environnement. Ne jamais committer de clé.

| Variable | Description |
|---|---|
| `Api__Keys__0` | Clé d'une application (`Api__Keys__1` pour la suivante). Sans clé, tout est refusé |
| `Sources__Himalayas__ApiKey` | Facultative, augmente les limites |
| `Sources__FranceTravail__ClientId`, `Sources__FranceTravail__ClientSecret` | Identifiants France Travail |
| `Sources__Adzuna__AppId`, `Sources__Adzuna__AppKey` | Identifiants Adzuna |
| `Sync__IntervalHours` | Intervalle entre deux collectes (6 par défaut) |
| `Storage__Path` | Fichier où les offres sont conservées |

```sh
docker build --target api -t remote-dotnet-api .
docker run -p 8080:8080 -e Api__Keys__0=<clé> -v remote-dotnet-data:/app/data remote-dotnet-api
```

L'image du programme de collecte se construit avec `--target collector`.

Une seule instance doit tourner à la fois : les offres sont gardées en mémoire et dans un fichier.

## Contribuer

Lisez l'[architecture](./docs/ARCHITECTURE.md), choisissez un [ticket](https://github.com/dotnetcameroon/remote-dotnet-api/issues), créez une branche `feature/<nom>` depuis `main`, puis ouvrez une pull request.

Pour ajouter une source, implémentez `IJobSource` dans `src/RemoteDotnetApi.Infrastructure/Missions` et déclarez-la dans `MissionsServiceCollectionExtensions.cs`. Vérifiez d'abord que ses conditions d'utilisation autorisent l'affichage de ses offres : pas d'aspiration de sites sans accord.

## Licence

[MIT](./LICENSE.txt)
