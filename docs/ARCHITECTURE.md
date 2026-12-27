# Architecture

Remote .NET API a deux objectifs :

1. **Missions** : collecter et afficher les missions freelance .NET ouvertes aux pays francophones.
2. **Freelances** : mettre en avant les développeurs .NET camerounais auprès des entreprises.

Les emplois salariés ne font pas partie du service.

> Ce document décrit la **cible**. La section [État actuel](#état-actuel) indique ce qui existe déjà.

## Vue d'ensemble

```mermaid
flowchart LR
    subgraph Sources
        H[Himalayas]
        P[Plateformes partenaires]
        A[Adzuna]
        E[Missions déposées<br/>par les entreprises]
    end

    subgraph Azure
        C[Collector<br/>tâche planifiée]
        API[Api<br/>ASP.NET Core]
        DB[(Azure SQL<br/>Database)]
        KV[Key Vault]
        AI[Application<br/>Insights]
    end

    S[Site dotnet.cm]
    L[Freelance]
    M[Modérateur]

    H & P & A & E --> C
    C --> DB
    API <--> DB
    S -->|clé d'API| API
    L -->|gère son profil| API
    M -->|valide les profils| API
    KV -.secrets.-> C & API
    C & API -.journaux.-> AI
```

La collecte et l'API sont deux programmes séparés : une collecte lente ou en panne ne ralentit pas l'API, et l'API peut avoir plusieurs instances sans lancer plusieurs collectes.

## Organisation du code

Un **monolithe modulaire** : un seul dépôt et une seule base, avec deux modules qui ne dépendent pas l'un de l'autre. Des microservices ajouteraient des déploiements et des appels réseau sans bénéfice à notre échelle.

```mermaid
flowchart TD
    Api --> Infrastructure
    Collector --> Infrastructure
    Api --> Core
    Collector --> Core
    Infrastructure --> Core
```

| Projet | Rôle | Dépend de |
|---|---|---|
| `RemoteDotnetApi.Core` | Entités, règles métier, cas d'usage et interfaces | Rien |
| `RemoteDotnetApi.Infrastructure` | EF Core, SQL Server, connecteurs vers les sources | `Core` |
| `RemoteDotnetApi.Api` | Routes HTTP, authentification, OpenAPI | `Core`, `Infrastructure` |
| `RemoteDotnetApi.Collector` | Programme qui lance une collecte puis s'arrête | `Core`, `Infrastructure` |

Dans chaque projet, le code est rangé par module : `Missions` et `Freelancers`.

## Données

```mermaid
erDiagram
    MISSION {
        string Id PK
        string Source
        string Title
        string Company
        decimal RateMin
        decimal RateMax
        string RateCurrency
        string RatePeriod "Heure, jour, mois"
        string Url
        datetimeoffset PublishedAt
        datetimeoffset ExpiresAt
    }
    MISSION ||--o{ MISSION_COUNTRY : "ouverte à"
    SOURCE_SYNC ||--o{ MISSION : collecte
    SOURCE_SYNC {
        string Source PK
        datetimeoffset SyncedAt
    }
    FREELANCER {
        guid Id PK
        string DisplayName
        string Headline
        string City
        string Status "Brouillon, En attente, Publié, Refusé"
        datetimeoffset ConsentedAt
    }
    FREELANCER }o--o{ SKILL : "maîtrise"
    MISSION }o--o{ SKILL : demande
```

### Cycle de vie d'un profil

```mermaid
stateDiagram-v2
    [*] --> Brouillon
    Brouillon --> EnAttente: envoi avec consentement
    EnAttente --> Publié: approuvé
    EnAttente --> Refusé: refusé avec un motif
    Refusé --> EnAttente: corrigé
    Publié --> EnAttente: modifié
    Publié --> Brouillon: retiré par le freelance
```

Le freelance peut supprimer son profil à tout moment, quel que soit son état.

## Routes

| Route | Accès | Rôle |
|---|---|---|
| `GET /api/missions` | Clé d'API | Rechercher des missions |
| `GET /api/missions/{id}` | Clé d'API | Une mission |
| `GET /api/sources` | Clé d'API | État des sources |
| `GET /api/skills` | Clé d'API | Compétences partagées par les missions et les profils |
| `GET /api/freelancers` | Clé d'API | Rechercher les profils publiés |
| `GET /api/freelancers/{id}` | Clé d'API | Un profil publié |
| `POST /api/freelancers/{id}/contact` | Clé d'API | Écrire à un freelance sans voir son email |
| `GET`, `PUT /api/me/profile` | Freelance connecté | Lire et modifier son profil |
| `POST /api/me/profile/submit` et `/withdraw` | Freelance connecté | Envoyer son profil en validation, ou le retirer |
| `GET /api/me/export` | Freelance connecté | Télécharger ses données |
| `DELETE /api/me` | Freelance connecté | Supprimer son compte et ses données |
| `GET /api/admin/freelancers` | Modérateur | Profils à valider |
| `POST /api/admin/freelancers/{id}/approve` et `/reject` | Modérateur | Approuver ou refuser un profil |

## Hébergement Azure

| Besoin | Service | Raison |
|---|---|---|
| API | Container Apps | Réutilise le `Dockerfile` et s'arrête quand personne ne l'utilise |
| Collecte | Tâche planifiée Container Apps | Une seule exécution à la fois, facturée seulement pendant la collecte |
| Base de données | Azure SQL Database | SQL Server géré, avec une [offre gratuite](https://learn.microsoft.com/azure/azure-sql/database/free-offer) |
| Secrets | Key Vault | Aucun secret dans le dépôt ni dans l'image |
| Accès entre services | Identités managées | Aucun mot de passe de base de données |
| Suivi | Application Insights | Journaux, erreurs et alertes |
| Création des ressources | Bicep | Environnement reproductible et relu en pull request |
| Déploiement | GitHub Actions avec OIDC | Aucun identifiant Azure permanent dans GitHub |

L'arrêt automatique de l'API et de la base réduit le coût, mais la première requête après une pause est plus lente. Le site doit donc garder les réponses en cache.

## Règles non négociables

- **Conditions des sources** : citer la source, garder le lien d'origine et ne pas retransmettre les offres à d'autres sites. C'est pourquoi l'API demande une clé.
- **Consentement** : aucun profil n'est créé ou publié sans l'accord explicite du freelance. Aucun profil n'est copié depuis LinkedIn, Malt ou un autre site.
- **Coordonnées privées** : l'email d'un freelance n'est jamais renvoyé par les routes publiques.
- **Panne isolée** : une source qui échoue n'efface pas ses missions et ne bloque pas les autres.

## État actuel

| Élément | État |
|---|---|
| Collecte Himalayas | Fait |
| Connecteurs France Travail et Adzuna | Écrits, à valider avec de vrais comptes. France Travail publie surtout des emplois salariés |
| Limiter la collecte aux missions | À faire : les emplois salariés sont encore renvoyés |
| Recherche, sous le nom `/api/jobs` | Fait |
| Stockage | En mémoire et dans un fichier JSON, à remplacer par SQL Server |
| Projets séparés `Core`, `Infrastructure`, `Api`, `Collector` | Fait. L'API collecte encore elle-même, jusqu'au passage à SQL Server |
| Profils de freelances | À faire |
| Hébergement Azure | À faire |

L'avancement est suivi dans la [feuille de route](https://github.com/dotnetcameroon/remote-dotnet-api/issues/24).
