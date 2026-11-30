# Tricount — partage de dépenses entre amis

Application web full stack pour gérer les dépenses d'un groupe (voyage, colocation, sortie) : chacun ajoute ce qu'il a payé, l'application répartit les montants entre les participants et calcule qui doit combien à qui.

Projet réalisé en binôme par **Marwan Rabhioui** et **Anas Benzian** dans le cadre du bachelier en Gestion Informatique (EPFC, cours PRID, 2025-2026).

## Fonctionnalités

- Inscription et connexion sécurisées (JWT, mots de passe hachés, validation des formulaires)
- Création et modification de tricounts, ajout de participants
- Ajout de dépenses et répartition entre les participants
- Calcul automatique du solde de chaque participant
- Interface optimiste : l'écran se met à jour sans attendre la réponse du serveur
- Thème sombre

## Stack

| Partie | Technologies |
|---|---|
| Front-end | Angular 20, TypeScript, RxJS, Bootstrap 5, Sass |
| Back-end | ASP.NET Core 9 (C#), API REST, Entity Framework Core, AutoMapper, FluentValidation, Swagger |
| Base de données | PostgreSQL |
| Sécurité | Authentification JWT, hachage des mots de passe |
| Déploiement | Docker, docker-compose |

## Ma contribution (Marwan Rabhioui)

- **Back-end** : modèle de données (entités, relations et contraintes EF Core) et diagramme de classes, endpoints REST (connexion avec JWT, inscription avec validation et hachage du mot de passe, données utilisateur, tricounts), DTO et mapping AutoMapper
- **Front-end** : connexion et intercepteur JWT, écrans de liste, d'affichage, de création et de modification des tricounts, menu latéral (déconnexion, thème sombre), mises à jour optimistes de l'interface

## Structure

```
backend/        API ASP.NET Core (contrôleurs, entités, DTO, services, validateurs)
frontend/       Application Angular
docker/         Dockerfile, docker-compose et scripts de publication
DiagrammeUML/   Diagramme de classes du back-end
scripts/        Scripts PostgreSQL (environnement de l'école)
```

## Lancer le projet en local

Prérequis : .NET 9 SDK, Node.js, PostgreSQL.

```bash
# Back-end : API sur http://localhost:3000 (Swagger sur /swagger)
cd backend
dotnet run

# Front-end
cd frontend
npm install
npm start
```

La chaîne de connexion PostgreSQL se trouve dans `backend/appsettings.json`. La clé JWT et le mot de passe de la base présents dans le code sont des valeurs de développement propres au projet scolaire, pas des secrets de production.
