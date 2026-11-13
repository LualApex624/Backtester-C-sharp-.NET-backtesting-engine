# Backtester — moteur de backtest C# / .NET

Application web (Blazor, .NET 8) qui rejoue des stratégies de trading sur des prix historiques et mesure leur performance.
Projet du cours ST2OOS (EFREI, 2026/2027).

## Ce que fait l'application

- Récupère les prix historiques (journaliers ou hebdomadaires) via l'API **Twelve Data**, les garde dans un cache local, ou les lit depuis des fichiers CSV.
- Propose **6 stratégies** et un **Buy & Hold** de référence ; chaque stratégie a des réglages modifiables dans l'interface.
- Simule bar par bar : signal à la clôture, exécution à l'ouverture suivante, frais et slippage à chaque ordre.
- Calcule : rendement cumulé, rendement annualisé, rendement moyen par période, volatilité, ratio de Sharpe, drawdown maximal, nombre d'ordres, taux de réussite.
- Affiche courbe de capital, drawdown, indicateurs et liste des ordres, et génère un **rapport HTML** imprimable en PDF.

## Prérequis

- [.NET SDK 8](https://dotnet.microsoft.com/download/dotnet/8.0)
- Une clé gratuite [Twelve Data](https://twelvedata.com) (800 appels par jour) — facultative si tu utilises des fichiers CSV.

## Démarrage

```bash
git clone <url-du-depot>
cd Backtester

# Clé API : stockée hors du code (jamais dans git)
dotnet user-secrets init --project Backtester.Web
dotnet user-secrets set "TwelveData:ApiKey" "TA_CLE" --project Backtester.Web

dotnet run --project Backtester.Web
```

Puis ouvre l'adresse affichée dans le terminal (par exemple `https://localhost:5001`).

### Sans clé API : fichiers CSV

Dépose des fichiers dans `Backtester.Web/market-data/csv/` :

- `AAPL.csv` ou `AAPL_daily.csv` pour le journalier, `AAPL_weekly.csv` pour l'hebdomadaire ;
- colonnes `date, open, high, low, close` (et `volume`, facultatif) ; séparateur `,` ou `;` ; dates `AAAA-MM-JJ`.

Les prix téléchargés sont mis en cache dans `Backtester.Web/market-data/cache/` (12 h) ; si l'API est indisponible, le cache est utilisé même périmé.

## Utilisation

1. Choisis une stratégie, un actif (deux pour le ratio trading), la fréquence, la période, le capital, les frais.
2. Ajuste les réglages de la stratégie.
3. Clique sur **Lancer le backtest**, puis éventuellement **Télécharger le rapport (HTML)** ; ouvre-le dans un navigateur et imprime-le en PDF si besoin.

## Stratégies

| Stratégie | Règle |
|---|---|
| Croisement de moyennes mobiles | Achat quand la moyenne courte passe au-dessus de la longue, sortie au croisement inverse |
| Retour à la moyenne (RSI) | Achat sous le seuil de survente, sortie au-dessus du seuil de surachat |
| Retour à la moyenne (Bollinger) | Achat sous la bande basse, sortie au retour à la moyenne |
| Momentum (MACD) | Achat quand le MACD croise sa ligne de signal à la hausse, sortie au croisement inverse |
| Breakout (Donchian) | Achat si la clôture dépasse le plus haut des N barres précédentes, sortie sous le plus bas des M précédentes |
| Ratio trading (2 actifs) | Z-score du log du ratio A/B : retour vers la moyenne, jambes de 50 % |
| Buy & Hold | Référence |

Toutes les stratégies sont « long uniquement » sauf le ratio trading (une jambe courte). Détails et écarts avec le sujet : [docs/decisions.md](docs/decisions.md).

### Ajouter sa propre stratégie

Une classe C# suffit, elle apparaît automatiquement dans l'interface : voir [docs/custom-strategy.md](docs/custom-strategy.md).

## Architecture

```
Backtester.Web/
  Domain/       Bar, PriceSeries, IStrategy, TargetWeights… (types de base)
  Indicators/   SMA, EMA, RSI, MACD, Bollinger, z-score… (causaux, sans regard vers le futur)
  Strategies/   les stratégies + catalogue découvert par réflexion
  Engine/       moteur de backtest bar par bar
  Metrics/      indicateurs de performance
  Data/         Twelve Data, CSV, cache fichier, chaîne de secours
  Services/     BacktestService, rapport HTML
  Components/   interface Blazor (page, graphiques SVG)
Backtester.Tests/   tests xUnit
docs/               décisions de conception, gabarit de stratégie
```

Principes :

- **Pas de regard vers le futur** : une stratégie ne reçoit qu'un historique en lecture seule qui lève une erreur si elle tente d'accéder à une barre future ; les indicateurs sont testés pour ne dépendre que du passé.
- **`decimal` pour l'argent, `double` pour les statistiques.**
- Décisions de conception : [docs/decisions.md](docs/decisions.md).

## Tests

```bash
dotnet test
```

Les tests couvrent les indicateurs, le moteur (exécution, frais, positions), les métriques, les stratégies (valeurs vérifiées à la main, absence de regard vers le futur), les fournisseurs de données et le rapport.

## Limites connues

- Prix ajustés des splits **sans dividendes** : rendement « prix » uniquement.
- Une seule période et un seul jeu de paramètres par lancement, sans validation hors échantillon : risque de surajustement.
- Pas de levier, de taxes, d'impact de marché ni de gestion de la liquidité.
- Offre gratuite Twelve Data : 8 appels par minute, 800 par jour, 5000 barres par requête.
