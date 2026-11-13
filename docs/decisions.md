# Décisions techniques

Dernière mise à jour : 2026-11-13. Chaque décision a été validée avant implémentation.

## Cadre
- Sujet : application de backtesting en C# / .NET avec interface web, données Alpha Vantage « or any other API of your choosing ».
- Livrables : code (back + front), rapport, vidéo de démo de 5 min.
- Principe : toujours l'option la plus simple et la moins coûteuse en temps.

## Fondations
| # | Décision | Justification |
|---|---|---|
| D1 | JetBrains Rider | Outil déjà utilisé |
| D2 | Monolithe modulaire : 2 projets (`Backtester.Web`, `Backtester.Tests`), dossiers `Domain/`, `Data/`, `Engine/`, `Indicators/`, `Strategies/`, `Web/` | Moins de setup ; `Domain` et `Engine` ne dépendent jamais de `Web` |
| D3 | Repo privé, branche par module, Conventional Commits, CI GitHub Actions (build + tests) | Historique lisible, `main` toujours fonctionnel |

## Données
| # | Décision | Justification |
|---|---|---|
| D4 | Twelve Data (source principale) + import CSV | Alpha Vantage gratuit : 100 points par requête, 25 requêtes/jour. Twelve Data : 5 000 points par requête, 800 appels/jour. Test AAPL : 5 000 barres de 2006-12-28 à 2026-11-12, sans trou |
| D5 | SQLite + EF Core | Mise à jour incrémentale, types stricts, historique des backtests au même endroit |
| D6 | `decimal` pour prix, cash et valeur du portefeuille ; `double` pour les statistiques | Exactitude monétaire / calculs statistiques |
| D11 | Weekly récupéré via l'API (`interval=1week`), clé de cache `(symbole, intervalle)` | Plus simple que le rééchantillonnage. Exclure la barre de la semaine en cours |

Limite connue : prix ajustés des splits ; les dividendes semblent non inclus (rendement en prix, pas rendement total). À mentionner dans le rapport.

## Moteur
| # | Décision | Justification |
|---|---|---|
| D7 | Bar par bar | Évite le look-ahead par construction |
| D8 | Signal à la clôture de t, exécution à l'ouverture de t+1 | Pas de fill optimiste |
| D9 | Quantités signées (long/short dans le moteur), long-only all-in par défaut, 5 bps de frais + 5 bps de slippage, capital initial paramétrable | Le ratio trading exige une jambe courte |
| D10 | Multi-actifs dès le départ | Le ratio trading utilise deux actifs |
| D18 | `IStrategy` renvoie des poids cibles par actif ; le moteur convertit en ordres | Mono-actif : 0 ou 1. Ratio trading et futures stratégies de portefeuille sans réécriture |
| D12 | Stratégies = classes C# avec paramètres déclarés par attributs ; l'UI génère le formulaire par réflexion ; gabarit fourni | Correspond aux « templates » du sujet |
| D13 | Sharpe en √252, taux sans risque 0 paramétrable ; rendement cumulé, CAGR, volatilité, max drawdown, nombre de trades, win rate | Standard |

## Stratégies (6) + benchmark
1. Moving Average Crossover (SMA)
2. Mean Reversion RSI
3. Mean Reversion Bollinger
4. Momentum MACD (standard : EMA12 − EMA26, signal EMA9). Le PDF du sujet inverse la soustraction : noté dans le rapport
5. Breakout (Donchian)
6. Ratio Trading (z-score du log-ratio de deux actions, ex. KO/PEP)
+ Buy & Hold comme benchmark.

## Interface et livrables
| # | Décision |
|---|---|
| D14 | Blazor Web App (interactivité serveur) |
| D15 | Graphiques : Blazor-ApexCharts, compatibilité à vérifier |
| D16 | Rapport : HTML autonome imprimable d'abord, PDF ensuite si le temps le permet |
| D17 | Tests xUnit (indicateurs, moteur, anti look-ahead) ; clé API via user-secrets |

## Précisions du moteur (module Engine)
- Un symbole n'est négocié que lorsque son poids cible change ; entre deux signaux, la position dérive avec le prix (pas de rééquilibrage quotidien).
- D19 : exposition brute (somme des |poids|) plafonnée à 100 % par défaut — pas de levier caché.
- Parts fractionnaires ; dimensionnement avec une marge pour les frais et le slippage.
- Prix de revient moyen, frais inclus : le gain réalisé de chaque exécution de clôture est net de frais.
- Pas de frais d'emprunt ni d'appel de marge sur les positions courtes (simplification à signaler dans le rapport).
- Dates alignées par jointure interne entre les symboles.

## Définitions des métriques (module Metrics)
- Rendement d'une période : E(t)/E(t-1) − 1 ; annualisation en √252 (journalier) ou √52 (hebdomadaire).
- Volatilité : écart-type d'échantillon (n − 1) des rendements, annualisé.
- Sharpe : (rendement moyen − taux sans risque / périodes par an) / écart-type × √périodes par an ; valeur 0 si l'écart-type est nul. Taux sans risque : 0 par défaut, paramétrable.
- CAGR : (valeur finale / capital initial)^(1 / années) − 1, années = jours calendaires / 365,25.
- Max drawdown : plus forte baisse relative depuis un sommet (valeur négative).
- Trade fermé = exécution dont le gain réalisé est non nul ; taux de trades gagnants = gagnants / fermés (frais inclus).
- Limite : un Sharpe ou un CAGR calculé sur une période courte est peu significatif ; à rappeler dans le rapport.

## Stratégies (module Strategies)
- Les stratégies ne gardent aucun état : à chaque clôture, elles recalculent les poids de tout l'historique visible et retiennent le dernier. Simple, testable, sans look-ahead ; coût en O(n²) acceptable pour quelques milliers de barres.
- Découverte par réflexion : toute classe marquée `[StrategyInfo]` apparaît dans le catalogue ; ses propriétés marquées `[Param]` alimentent le formulaire de l'interface (D12).
- Croisement SMA : achat au croisement haussier, sortie au croisement baissier (seuls les croisements observés déclenchent, pas l'état initial).
- RSI : achat sous le seuil de survente, sortie au-dessus du seuil de surachat, position conservée entre les deux.
- Bollinger : achat sous la bande basse ; sortie à la moyenne par défaut (le guide du sujet propose la bande haute, disponible en option) — écart assumé : sortir à la bande haute maintient la position très longtemps.
- MACD : croisement MACD / ligne de signal (momentum « simple » : ROC non retenu).
- Breakout : achat si la clôture dépasse le plus haut des N barres précédentes, sortie sous le plus bas des M barres précédentes (canal de Donchian).
- Ratio trading : z-score du log-ratio A/B ; entrée à ±EntryZ, sortie quand |z| repasse sous ExitZ ; jambes de 50 % (exposition brute 100 %).
- Buy & Hold : benchmark.
