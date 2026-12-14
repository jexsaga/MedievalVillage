# Ablation study summary

Study tag: `ABL20261213093244`  
Generations per run: 20  
Each run is reduced to its own mean over the phase first; cells show the mean and standard deviation across runs (seeds).

## Early phase (generations 1-5)

| Condition | Runs | BestFitness | AvgFitness | AliveCount | ArmedPct | ForagerPct | SentinelPct | SlayerPct | Alarms | VillagersEaten | CoopHits | DragonDefeats |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Full | 4 | 194.46 ± 15.29 | 81.82 ± 4.73 | 11.40 ± 0.63 | 8.50 ± 3.79 | 8.00 ± 1.83 | 28.75 ± 2.06 | 0.25 ± 0.50 | 21.30 ± 2.22 | 8.30 ± 0.96 | 0.00 ± 0.00 | 0.00 ± 0.00 |
| NoDangerZones | 4 | 190.21 ± 29.70 | 80.77 ± 11.20 | 10.60 ± 1.07 | 11.00 ± 7.02 | 8.50 ± 6.03 | 32.00 ± 6.06 | 0.25 ± 0.50 | 25.60 ± 9.04 | 8.95 ± 1.11 | 0.00 ± 0.00 | 0.00 ± 0.00 |
| NoAlarms | 4 | 179.22 ± 35.67 | 83.41 ± 15.60 | 12.30 ± 1.32 | 10.00 ± 9.90 | 14.75 ± 7.59 | 3.00 ± 1.83 | 0.25 ± 0.50 | 0.00 ± 0.00 | 7.40 ± 1.43 | 0.00 ± 0.00 | 0.00 ± 0.00 |
| StaticDragon | 4 | 195.46 ± 23.99 | 84.32 ± 10.69 | 12.05 ± 2.07 | 7.75 ± 3.77 | 10.50 ± 2.38 | 27.75 ± 3.10 | 0.25 ± 0.50 | 25.75 ± 6.92 | 7.65 ± 1.98 | 0.00 ± 0.00 | 0.00 ± 0.00 |
| NoSocialCues | 4 | 170.99 ± 31.20 | 74.45 ± 10.61 | 11.60 ± 1.75 | 5.25 ± 4.43 | 10.75 ± 4.43 | 3.00 ± 2.58 | 0.25 ± 0.50 | 0.00 ± 0.00 | 8.25 ± 1.88 | 0.00 ± 0.00 | 0.00 ± 0.00 |

## Late phase (generations 11-20)

| Condition | Runs | BestFitness | AvgFitness | AliveCount | ArmedPct | ForagerPct | SentinelPct | SlayerPct | Alarms | VillagersEaten | CoopHits | DragonDefeats |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Full | 4 | 221.44 ± 22.22 | 108.02 ± 18.98 | 11.70 ± 0.57 | 31.50 ± 21.97 | 9.88 ± 5.82 | 44.38 ± 23.93 | 1.00 ± 1.35 | 37.03 ± 21.96 | 6.93 ± 1.42 | 0.20 ± 0.23 | 0.00 ± 0.00 |
| NoDangerZones | 4 | 235.03 ± 12.67 | 115.89 ± 17.58 | 13.00 ± 1.35 | 28.63 ± 18.90 | 18.63 ± 4.68 | 48.75 ± 6.64 | 0.13 ± 0.25 | 39.53 ± 6.98 | 6.90 ± 1.41 | 0.00 ± 0.00 | 0.00 ± 0.00 |
| NoAlarms | 4 | 202.83 ± 23.33 | 104.37 ± 24.85 | 13.53 ± 1.56 | 24.50 ± 19.96 | 23.25 ± 14.60 | 2.00 ± 2.45 | 1.13 ± 1.11 | 0.00 ± 0.00 | 6.43 ± 1.54 | 0.13 ± 0.15 | 0.00 ± 0.00 |
| StaticDragon | 4 | 227.10 ± 54.78 | 101.10 ± 13.13 | 12.78 ± 1.02 | 15.88 ± 13.90 | 11.38 ± 15.42 | 42.88 ± 15.09 | 0.13 ± 0.25 | 38.50 ± 16.14 | 7.08 ± 1.03 | 0.28 ± 0.55 | 0.05 ± 0.10 |
| NoSocialCues | 4 | 219.16 ± 27.48 | 96.26 ± 7.31 | 12.08 ± 0.74 | 20.38 ± 4.35 | 23.00 ± 16.58 | 1.00 ± 1.35 | 1.13 ± 1.11 | 0.00 ± 0.00 | 7.65 ± 0.79 | 0.10 ± 0.20 | 0.00 ± 0.00 |

Runs share initial worlds per seed, but agent dynamics depend on frame timing, so repeated runs of the same seed are close but not bit-identical.
