# Backtester

Application web de backtesting de stratégies de trading (C# / .NET, Blazor), projet ST2OOS — EFREI 2026/2027.

Données de marché : Twelve Data (API) + import CSV, cache local SQLite.

> Statut : en construction. Les choix techniques sont dans [`docs/decisions.md`](docs/decisions.md).

## Démarrage rapide

À compléter une fois le squelette de la solution en place (prérequis, clé API via `dotnet user-secrets`, lancement, tests).

## Sécurité

La clé API ne doit jamais être commitée : utiliser `dotnet user-secrets` ou une variable d'environnement.
