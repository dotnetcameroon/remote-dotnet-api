# Utilisateurs et parcours

Ce document décrit qui utilise le service, pour quoi faire, et ce qui se passe quand quelque chose échoue. Il sert de base au [périmètre de la première version](https://github.com/dotnetcameroon/remote-dotnet-api/issues/27).

> **État : à confirmer.** Aucun entretien n'a encore eu lieu. Les besoins ci-dessous sont des suppositions, tirées des tickets et de l'[architecture](../ARCHITECTURE.md). La section [Entretiens](#entretiens) indique comment les vérifier.

Chaque besoin porte une étiquette :

- **[S]** : supposition de l'équipe ;
- **[I1]**, **[I2]**… : besoin entendu pendant l'entretien du même numéro.

## Profils

### Développeur qui cherche une mission

- **Besoin** : trouver vite une mission freelance .NET ouverte à son pays, avec son tarif quand il est connu. [S]
- **Contraintes** : beaucoup d'offres en télétravail excluent son pays sans le dire clairement, et beaucoup d'annonces sont en anglais. [S]
- **Appareil et connexion** : téléphone ou ordinateur, connexion parfois lente et facturée au volume. [S]
- **Accès** : aucun compte.

### Freelance camerounais qui veut être visible

- **Besoin** : être trouvé par des entreprises, au Cameroun et à l'étranger, sans publier son email. [S]
- **Contraintes** : peu de temps pour remplir un profil, et volonté de garder la main sur ses données. [S]
- **Appareil et connexion** : ordinateur pour écrire son profil, téléphone pour le suivre. La connexion peut couper pendant la saisie. [S]
- **Accès** : compte personnel, avec GitHub selon la [proposition actuelle](https://github.com/dotnetcameroon/remote-dotnet-api/issues/19).

### Entreprise qui cherche un développeur

- **Besoin** : trouver un développeur .NET disponible, avec les bonnes compétences, et lui écrire. [S]
- **Contraintes** : la personne qui recrute n'est pas toujours technique et ne connaît pas forcément la communauté. [S]
- **Appareil et connexion** : ordinateur de bureau, bonne connexion. [S]
- **Accès** : aucun compte. Elle passe par le site, qui détient la clé d'API.

### Modérateur

- **Besoin** : décider vite et de façon juste si un profil peut être publié. [S]
- **Contraintes** : membre bénévole, avec peu de temps. Il lui faut des critères écrits. [S]
- **Appareil et connexion** : ordinateur ou téléphone. [S]
- **Accès** : compte personnel avec le rôle modérateur.

## Parcours

### Trouver une mission

1. Le développeur ouvre la page des missions sur dotnet.cm.
2. Il filtre par texte, pays, télétravail ou tarif minimum.
3. Il parcourt les résultats, de la mission la plus récente à la plus ancienne.
4. Il ouvre une mission et voit sa source.
5. Il choisit « Postuler » et arrive sur l'annonce d'origine.

| Cas d'erreur | Ce que voit le développeur | Tickets |
|---|---|---|
| Aucun résultat | Un message clair et ses filtres conservés, pour pouvoir les élargir | [#4](https://github.com/dotnetcameroon/remote-dotnet-api/issues/4), [#48](https://github.com/dotnetcameroon/remote-dotnet-api/issues/48) |
| Filtre invalide | Un message qui indique le filtre à corriger | [#42](https://github.com/dotnetcameroon/remote-dotnet-api/issues/42), [#48](https://github.com/dotnetcameroon/remote-dotnet-api/issues/48) |
| Mission expirée ou retirée | « Cette mission n'est plus disponible », avec un lien vers la recherche | [#4](https://github.com/dotnetcameroon/remote-dotnet-api/issues/4), [#49](https://github.com/dotnetcameroon/remote-dotnet-api/issues/49) |
| Source en panne | Les dernières missions de la source pendant 48 heures. L'équipe est prévenue avant leur disparition | [#7](https://github.com/dotnetcameroon/remote-dotnet-api/issues/7), [#50](https://github.com/dotnetcameroon/remote-dotnet-api/issues/50) |
| API indisponible | Les dernières missions connues, ou un message clair | [#4](https://github.com/dotnetcameroon/remote-dotnet-api/issues/4) |

### Publier son profil

1. Le freelance se connecte.
2. Il remplit son profil et l'enregistre comme brouillon, même incomplet.
3. Il lit le texte de consentement, l'accepte et envoie son profil.
4. Le profil attend la décision d'un modérateur.
5. Le freelance reçoit un email : son profil est publié, ou refusé avec un motif.

Ensuite, il peut modifier son profil, le retirer, télécharger ses données ou tout supprimer. Un profil publié qui est modifié repasse en attente. Les états sont décrits dans l'[architecture](../ARCHITECTURE.md#cycle-de-vie-dun-profil).

| Cas d'erreur | Ce que voit le freelance | Tickets |
|---|---|---|
| Connexion refusée ou annulée | Un retour au site avec un message, sans compte créé | [#19](https://github.com/dotnetcameroon/remote-dotnet-api/issues/19) |
| Saisie invalide | Les erreurs, champ par champ, sans perdre sa saisie | [#20](https://github.com/dotnetcameroon/remote-dotnet-api/issues/20) |
| Profil modifié dans un autre onglet | Un avertissement : la version la plus récente n'est pas écrasée | [#20](https://github.com/dotnetcameroon/remote-dotnet-api/issues/20) |
| Profil incomplet à l'envoi | La liste de ce qui manque | [#52](https://github.com/dotnetcameroon/remote-dotnet-api/issues/52) |
| Texte de consentement mis à jour | Le nouveau texte, à accepter avant l'envoi | [#17](https://github.com/dotnetcameroon/remote-dotnet-api/issues/17), [#52](https://github.com/dotnetcameroon/remote-dotnet-api/issues/52) |
| Profil refusé | Le motif. Il corrige puis renvoie son profil | [#20](https://github.com/dotnetcameroon/remote-dotnet-api/issues/20), [#21](https://github.com/dotnetcameroon/remote-dotnet-api/issues/21), [#55](https://github.com/dotnetcameroon/remote-dotnet-api/issues/55) |
| Email non reçu | L'état du profil et le motif restent visibles dans « Mon profil » | [#20](https://github.com/dotnetcameroon/remote-dotnet-api/issues/20), [#22](https://github.com/dotnetcameroon/remote-dotnet-api/issues/22) |

### Contacter un freelance

1. L'entreprise ouvre la page des freelances sur dotnet.cm.
2. Elle filtre par compétence, ville ou disponibilité.
3. Elle ouvre un profil.
4. Elle remplit le formulaire : nom, entreprise, email et message.
5. Le freelance reçoit le message par email et répond directement à l'entreprise.

L'entreprise ne voit l'email du freelance que si celui-ci lui répond.

| Cas d'erreur | Ce que voit l'entreprise | Tickets |
|---|---|---|
| Aucun résultat | Un message clair et ses filtres conservés | [#22](https://github.com/dotnetcameroon/remote-dotnet-api/issues/22), [#53](https://github.com/dotnetcameroon/remote-dotnet-api/issues/53) |
| Profil retiré entre-temps | « Ce profil n'est pas disponible », sans autre détail | [#54](https://github.com/dotnetcameroon/remote-dotnet-api/issues/54) |
| Message vide ou email invalide | Les champs à corriger, sans perdre le message | [#22](https://github.com/dotnetcameroon/remote-dotnet-api/issues/22), [#56](https://github.com/dotnetcameroon/remote-dotnet-api/issues/56) |
| Messages désactivés par le freelance | « Le message ne peut pas être envoyé à ce freelance » | [#56](https://github.com/dotnetcameroon/remote-dotnet-api/issues/56) |
| Trop de messages envoyés | Une invitation à réessayer plus tard | [#56](https://github.com/dotnetcameroon/remote-dotnet-api/issues/56) |
| Service d'email en panne | La confirmation habituelle : le message part après la panne | [#55](https://github.com/dotnetcameroon/remote-dotnet-api/issues/55), [#56](https://github.com/dotnetcameroon/remote-dotnet-api/issues/56) |

### Valider un profil

1. Le modérateur se connecte.
2. Il ouvre la liste des profils en attente, du plus ancien au plus récent.
3. Il compare le profil aux critères publiés.
4. Il approuve le profil, ou le refuse avec un motif.
5. La décision est enregistrée et le freelance est prévenu.

| Cas d'erreur | Ce que voit le modérateur | Tickets |
|---|---|---|
| Aucun profil en attente | Un message clair | [#21](https://github.com/dotnetcameroon/remote-dotnet-api/issues/21) |
| Refus sans motif | Une demande de motif | [#21](https://github.com/dotnetcameroon/remote-dotnet-api/issues/21) |
| Profil déjà traité par un autre modérateur | Un message qui l'indique. La première décision est gardée | [#21](https://github.com/dotnetcameroon/remote-dotnet-api/issues/21) |
| Son propre profil | Un refus : un autre modérateur doit décider | [#21](https://github.com/dotnetcameroon/remote-dotnet-api/issues/21) |
| Compte sans le rôle modérateur | Un accès refusé | [#19](https://github.com/dotnetcameroon/remote-dotnet-api/issues/19), [#21](https://github.com/dotnetcameroon/remote-dotnet-api/issues/21) |
| Profil publié puis signalé | La possibilité de le dépublier, avec un motif | [#21](https://github.com/dotnetcameroon/remote-dotnet-api/issues/21) |

## Récits utilisateurs

Les numéros servent à citer un récit dans un ticket ou une pull request. Leur priorité sera fixée avec le [périmètre](https://github.com/dotnetcameroon/remote-dotnet-api/issues/27).

### Développeur

| N° | Récit | Tickets |
|---|---|---|
| D1 | En tant que développeur, je veux voir uniquement des missions freelance .NET, afin de ne pas trier des emplois salariés | [#16](https://github.com/dotnetcameroon/remote-dotnet-api/issues/16), [#48](https://github.com/dotnetcameroon/remote-dotnet-api/issues/48) |
| D2 | En tant que développeur, je veux filtrer les missions ouvertes à mon pays, afin de ne postuler que là où je suis accepté | [#4](https://github.com/dotnetcameroon/remote-dotnet-api/issues/4), [#48](https://github.com/dotnetcameroon/remote-dotnet-api/issues/48) |
| D3 | En tant que développeur, je veux filtrer par tarif minimum, afin d'écarter les missions trop peu payées | [#4](https://github.com/dotnetcameroon/remote-dotnet-api/issues/4), [#48](https://github.com/dotnetcameroon/remote-dotnet-api/issues/48) |
| D4 | En tant que développeur, je veux filtrer par compétence, afin de trouver les missions qui me correspondent | [#9](https://github.com/dotnetcameroon/remote-dotnet-api/issues/9) |
| D5 | En tant que développeur, je veux isoler les annonces en français, afin de postuler dans ma langue | [#10](https://github.com/dotnetcameroon/remote-dotnet-api/issues/10) |
| D6 | En tant que développeur, je veux ouvrir l'annonce d'origine, afin de postuler auprès de la bonne entreprise | [#4](https://github.com/dotnetcameroon/remote-dotnet-api/issues/4), [#49](https://github.com/dotnetcameroon/remote-dotnet-api/issues/49) |
| D7 | En tant que développeur, je veux que les missions fermées disparaissent, afin de ne pas perdre de temps | [#8](https://github.com/dotnetcameroon/remote-dotnet-api/issues/8), [#49](https://github.com/dotnetcameroon/remote-dotnet-api/issues/49) |
| D8 | En tant que développeur avec une connexion lente, je veux une page utilisable sur téléphone et sans JavaScript, afin de chercher une mission partout | [#4](https://github.com/dotnetcameroon/remote-dotnet-api/issues/4) |

### Freelance

| N° | Récit | Tickets |
|---|---|---|
| F1 | En tant que freelance, je veux me connecter sans créer de mot de passe, afin de commencer rapidement | [#19](https://github.com/dotnetcameroon/remote-dotnet-api/issues/19) |
| F2 | En tant que freelance, je veux enregistrer un brouillon incomplet, afin de finir mon profil plus tard | [#20](https://github.com/dotnetcameroon/remote-dotnet-api/issues/20) |
| F3 | En tant que freelance, je veux savoir à quoi serviront mes données avant d'envoyer mon profil, afin de donner un accord éclairé | [#17](https://github.com/dotnetcameroon/remote-dotnet-api/issues/17), [#52](https://github.com/dotnetcameroon/remote-dotnet-api/issues/52) |
| F4 | En tant que freelance, je veux connaître la décision et son motif, afin de corriger mon profil si besoin | [#20](https://github.com/dotnetcameroon/remote-dotnet-api/issues/20), [#21](https://github.com/dotnetcameroon/remote-dotnet-api/issues/21), [#55](https://github.com/dotnetcameroon/remote-dotnet-api/issues/55) |
| F5 | En tant que freelance, je veux recevoir des messages sans montrer mon email, afin d'éviter le spam | [#56](https://github.com/dotnetcameroon/remote-dotnet-api/issues/56) |
| F6 | En tant que freelance, je veux désactiver les messages, afin de ne plus être sollicité quand je suis occupé | [#56](https://github.com/dotnetcameroon/remote-dotnet-api/issues/56) |
| F7 | En tant que freelance, je veux retirer mon profil à tout moment, afin de rester maître de ma visibilité | [#52](https://github.com/dotnetcameroon/remote-dotnet-api/issues/52) |
| F8 | En tant que freelance, je veux télécharger et supprimer mes données, afin d'exercer mes droits sans demander à l'équipe | [#57](https://github.com/dotnetcameroon/remote-dotnet-api/issues/57) |

### Entreprise

| N° | Récit | Tickets |
|---|---|---|
| E1 | En tant qu'entreprise, je veux chercher par compétence, ville et disponibilité, afin de trouver un développeur adapté | [#22](https://github.com/dotnetcameroon/remote-dotnet-api/issues/22), [#53](https://github.com/dotnetcameroon/remote-dotnet-api/issues/53) |
| E2 | En tant qu'entreprise, je veux lire un profil complet, afin de juger s'il convient à ma mission | [#22](https://github.com/dotnetcameroon/remote-dotnet-api/issues/22), [#54](https://github.com/dotnetcameroon/remote-dotnet-api/issues/54) |
| E3 | En tant qu'entreprise, je veux écrire à un freelance depuis le site, afin de lui proposer une mission | [#22](https://github.com/dotnetcameroon/remote-dotnet-api/issues/22), [#56](https://github.com/dotnetcameroon/remote-dotnet-api/issues/56) |
| E4 | En tant qu'entreprise, je veux que les profils soient vérifiés, afin de leur faire confiance | [#21](https://github.com/dotnetcameroon/remote-dotnet-api/issues/21) |

### Modérateur

| N° | Récit | Tickets |
|---|---|---|
| M1 | En tant que modérateur, je veux voir les profils en attente du plus ancien au plus récent, afin de traiter chacun à son tour | [#21](https://github.com/dotnetcameroon/remote-dotnet-api/issues/21) |
| M2 | En tant que modérateur, je veux des critères écrits, afin de décider de la même façon que les autres | [#21](https://github.com/dotnetcameroon/remote-dotnet-api/issues/21) |
| M3 | En tant que modérateur, je veux refuser un profil avec un motif, afin que le freelance puisse le corriger | [#21](https://github.com/dotnetcameroon/remote-dotnet-api/issues/21), [#55](https://github.com/dotnetcameroon/remote-dotnet-api/issues/55) |
| M4 | En tant que modérateur, je veux dépublier un profil signalé, afin de protéger la communauté | [#21](https://github.com/dotnetcameroon/remote-dotnet-api/issues/21) |

## Entretiens

Objectif : au moins trois freelances et une entreprise de la communauté. Vingt minutes suffisent.

### Règles

- Demander l'accord de la personne avant de prendre des notes.
- Ne noter ici ni nom, ni email, ni nom d'entreprise : ce dépôt est public.
- Faire raconter une expérience passée plutôt que demander un avis sur le projet.

### Questions aux freelances

1. Comment avez-vous trouvé votre dernière mission ?
2. Qu'est-ce qui vous a fait renoncer à une offre ?
3. Avec quel appareil et quelle connexion cherchez-vous ?
4. Où votre profil est-il visible aujourd'hui, et qu'est-ce que cela vous a apporté ?
5. Quelles informations refuseriez-vous de publier ?

### Questions aux entreprises

1. Comment avez-vous trouvé votre dernier développeur freelance ?
2. Qu'avez-vous vérifié avant de le contacter ?
3. Qu'est-ce qui vous a fait écarter un profil ?
4. Avez-vous déjà travaillé avec un développeur au Cameroun ? Comment cela s'est-il passé ?

### Résultats

| Entretien | Profil | Date | Besoins entendus | Suppositions confirmées ou contredites |
|---|---|---|---|---|
| I1 | Freelance | À faire | | |
| I2 | Freelance | À faire | | |
| I3 | Freelance | À faire | | |
| I4 | Entreprise | À faire | | |
