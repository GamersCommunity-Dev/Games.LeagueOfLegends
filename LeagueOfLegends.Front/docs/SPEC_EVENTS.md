# Spec — Events

Scrims entre équipes, badges team dans le shell, notifications.

## Décisions verrouillées

- **Scrim** : entité jeu (pas les events site). Une équipe hôte, un créneau (début et fin prévue), un format, un adversaire une fois le match confirmé.
- **Inscription par équipe**, jamais par joueur : le capitaine ou le manager propose, demande, accepte, refuse et annule pour toute l'équipe. Les autres membres suivent les scrims de leur équipe.
- **Accepter une demande** confirme le match et retire les deux équipes de tout ce qui chevauche le créneau : demandes envoyées et scrims proposés. Les créneaux qui ne se chevauchent pas restent.
- **Refus** : l'équipe refusée ne peut pas redemander le même scrim.
- **Annulation** : l'hôte supprime son scrim ; si c'est l'adversaire qui se retire, le scrim redevient ouvert.
- **Aucun texte libre** sur un scrim : rien à modérer ni à signaler. Un scrim n'enregistre pas le joueur qui agit, seulement les équipes.
- **Notifications** : kinds jeu (`lfg`, `team-app`, `event`, `wall-moderation`) poussés vers le shell.
- **Badges shell** : `UserGroupRole` câblé sur `Team.Id`. Source de vérité membership reste ici.
- **Remplaçants** : rang `substitute`, hors des 5, plafond souple (ex. 3).
- **SEO / share** : Open Graph sur fiche joueur, team, event.

## D1 — Scrims entre équipes

- [x] `Scrim` + `ScrimRequest`
- [x] `Scrims.Search` / `ListMine` / `Get` / `Create` / `Cancel` / `Withdraw`
- [x] `ScrimRequests.Create` / `Review` / `Delete`
- [x] Une équipe n'est jamais réservée deux fois, même si deux hôtes l'acceptent en même temps (`ScrimWrites.ForTeamsAsync`)
- [x] Front : `/league-of-legends/scrims`, fiche du scrim, prochains scrims sur l'accueil
- [x] Recherche de scrims : filtres par région, rang moyen de l'équipe (min. et max.) et horaires (le match entier tient dans la tranche). Les filtres sont dans l'URL et s'appliquent aux 200 prochains scrims renvoyés par `Search`. Formulaire sur `/league-of-legends/scrims/new`
- [x] Notifications `scrim_request` et `scrim_update`
- [x] MSW + Gateway

Tournois et events libres : plus tard, hors D1.

## D2 — Remplaçants

- [ ] Seed `TeamRank.substitute`
- [ ] Plafond ; `SetRank` / candidatures / LFG
- [ ] Roster UI : 5 starters + banc

## D3 — Notifications + badges shell

- [x] Publish notifications: applications (received, answered) through the platform notification center, kinds declared in `game.json`, per-game / per-kind preferences in the shell bell (Core 10.6.0)
- [x] Publish notifications: scrim requests and updates
- [ ] Publish notifications: moderated post
- [ ] Sync `UserGroupRole` à l’acceptation / kick / leave / disband / transfer
- [ ] Profil public : badges team

## D4 — Share / SEO

- [ ] Titles + descriptions i18n (`lol.*`)
- [ ] Cartes de partage (joueur, team, event)

## Gateway

| Resource      | Public      | Private (auth)                     |
| ------------- | ----------- | ---------------------------------- |
| Scrims        | Search, Get | ListMine, Create, Cancel, Withdraw |
| ScrimRequests |             | Create, Review, Delete             |

## Hors scope

- API Riot, tournois officiels, brackets auto
- Salaires / contrats / orga multi-teams type franchise
- Voice / salon persistant
