# OddsAlchemy

Build and compare synthetic football odds in a local, real-time sandbox. One ASP.NET Core process owns the entire demo. All matches, source quotes, rules, settings and history live in memory. Restarting creates a new schedule and resets the session.

## Run

Install the .NET 10 SDK and Node.js 22 or 24 with npm. From the repository root run

```sh
dotnet run --project src/OddsAlchemy
```

Open [localhost:5076](http://localhost:5076). The build restores the locked browser dependencies and bundles the client. The running app uses local assets and simulated feeds. It has no database, external broker, provider account, wagering or settlement.

## Try a feed

1. Open **Rule builder** and choose **Match winner · 1X2**.
2. Choose **Live + pre-match**. The first step takes the freshest eligible live market. The second blends upcoming matches with a target margin. The default rule handles missing coverage.
3. Add, duplicate or move rules. Each condition in one rule must match. A match can use **Try next rule** when coverage is insufficient, or **Suspend** to stop. The last rule always suspends if no usable line remains.
4. Use **Compare inputs** to inspect raw prices, exclusions and published prices alongside the draft. The preview compares both calculations at the same tick. **Apply rules** publishes the whole selected market across all matches.
5. On **Synthetic output**, select a fixture to see its odds, oldest required input and source changes. Pause a provider to trigger fallback. **Pause view** freezes just this tab.
6. In **Simulator**, set Atlas latency to 4000 ms to exceed the default age limit. Use **Reset profiles** to recover. **Input odds providers** shows arrival and source times and the latest accepted events.

All viewers share published rules and simulator settings. Editing a draft affects only that tab. Reloading discards unpublished drafts. The demo has no authentication and is intended for local use.

## Simulation

- One match runs at a time for 90 real minutes. Every source follows the same UTC schedule and displays exactly two additional pre-match fixtures. The initial six-hour schedule extends by three hours every three hours. Completed fixtures leave the pricing book and only the last final score remains visible.
- Scorelines range from 0–0 to 3–3. Illustrative weights favor low scores. Each match gets private randomized goal times. The browser only receives goals already scored. Prices move with the score, remaining time and provider noise. The Total 2.5 market closes after the third goal.
- The first chart includes 125 seconds of simulated pre-match activity. Kickoffs and goals refresh the book immediately with complete snapshots from unpaused feeds. Subsequent updates use independent intervals, latency, jitter, quality and full or partial delivery. Delayed and duplicate messages cannot overwrite newer outcomes.
- Set `Simulation__FeedCount` from 1 to 8 before startup to change the number of sources. The default is three. The application validates this option on startup.

## Pricing rules

Each market supports up to 12 ordered steps including the default. Live filters use elapsed minutes with an inclusive start and exclusive end. Phase, league, score and total goals can be combined.

- **Priority** selects the first eligible provider. **Freshest** compares the oldest outcome of each complete market. **Weighted blend** converts each provider's odds to implied probabilities, normalizes each market, averages with the selected weights and converts back to decimal odds.
- Weight zero removes a provider. Age uses the source timestamp. Latency uses the difference between arrival and publication. Per-provider age limits override the rule. A provider overround of 4% means the implied probabilities sum to 104%.
- With at least three eligible feeds, the optional deviation guard compares each fair outcome probability with its median in percentage points. An outlier excludes the entire provider market. The minimum-feed check runs after exclusions.
- Blank target margin keeps the source price for selection rules and gives fair prices for blends. Zero explicitly removes margin. Positive targets add an overround before rounding. The 1.01 floor and rounding can change the realized margin. Pricing parameters are illustrative.

## Implementation and verification

`Models` owns the match schedule, quotes and pricing rules. `Abstractions` defines the application and stream contracts. `Logic` coordinates a bounded channel and two background services. `Transport` maps immutable snapshots to wire records. `OddsAlchemy` hosts Minimal APIs, SignalR and the bundled client. Three minutes of output changes and 15 accepted ticks per input are retained. The hub sends current state and overlapping recent changes twice per second.

```sh
dotnet test OddsAlchemy.slnx
dotnet format OddsAlchemy.slnx --verify-no-changes --no-restore
dotnet publish src/OddsAlchemy -c Release
cd client
npm test
npx playwright install chromium
npm run test:e2e
```

The optional PowerShell check `./tools/Test-BuildRules.ps1` builds temporary positive and negative probes for the shared compiler rules. Pass `-MSBuild` with the Visual Studio MSBuild executable path to use that compiler host.

See [Market research and UI decisions](docs/market-research.md) for the public references behind the controls.
