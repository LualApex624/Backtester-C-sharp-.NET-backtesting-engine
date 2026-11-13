# Script de la vidéo de démonstration (5 minutes)

À répéter une fois avant d'enregistrer. Préparer : application lancée, clé API configurée, une première requête déjà faite (données en cache), navigateur en plein écran.

| Temps | À l'écran | À dire |
|---|---|---|
| 0:00 – 0:30 | Page d'accueil de l'application | Présenter le projet : moteur de backtest en C#/.NET, interface Blazor, données Twelve Data. Annoncer le plan : démo, résultats, architecture. |
| 0:30 – 1:30 | Choisir *Croisement de moyennes mobiles*, actif AAPL, journalier. Montrer les réglages (50/200). Lancer. | Les réglages viennent de la stratégie elle-même (formulaire généré automatiquement). Signal à la clôture, exécution à l'ouverture suivante, frais et slippage. |
| 1:30 – 2:30 | Courbe de capital, drawdown, tableau d'indicateurs | Comparer à Buy & Hold. Expliquer rendement annualisé, volatilité, Sharpe, drawdown maximal. Dire honnêtement si la stratégie bat ou non la référence. |
| 2:30 – 3:15 | Liste des ordres | Montrer achats/ventes, frais, gain réalisé. |
| 3:15 – 4:00 | Passer à *Ratio trading* (KO / PEP) ou *RSI*, relancer | Montrer qu'ajouter une stratégie ne demande qu'une classe (ouvrir `docs/custom-strategy.md` ou le code d'une stratégie quelques secondes). |
| 4:00 – 4:30 | Passer en hebdomadaire, changer la période, télécharger le rapport et l'ouvrir | Rapport HTML autonome, imprimable en PDF : configuration, indicateurs, graphiques, hypothèses et limites. |
| 4:30 – 5:00 | Terminal : `dotnet test` (tous les tests passent), puis schéma des dossiers du README | Architecture en couches ; tests ; garantie d'absence de regard vers le futur ; limites (dividendes, surajustement). Conclusion. |

## Conseils

- Une phrase par écran : le jury doit comprendre sans lire.
- Prévoir un plan B si le réseau coupe : fichiers CSV dans `market-data/csv` et cache déjà rempli.
- Ne montre jamais la clé API à l'écran.
