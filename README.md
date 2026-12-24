# OddsAlchemy

Build and compare synthetic football odds in a local, real-time sandbox. One ASP.NET Core process owns the entire demo. All matches, source quotes, rules, settings and history live in memory. Restarting creates a new schedule and resets the session.

## Run

Install the .NET 10 SDK and Node.js 22 or 24 with npm. From the repository root run

```sh
dotnet run --project src/OddsAlchemy
```

Open [localhost:5076](http://localhost:5076). The build restores the locked browser dependencies and bundles the client. The running app uses local assets and simulated feeds. It has no database, external broker, provider account, wagering or settlement.

### Run on a trusted network

The app accepts any HTTP host name (`AllowedHosts` is `*`). The default launch profile listens on localhost. To listen on all network interfaces instead, start the demo with the `lan` profile.

```sh
dotnet run --project src/OddsAlchemy --launch-profile lan
```

Open `http://<server-name-or-IP>:5076` from another device. Anyone who can reach the demo can change the shared rules and provider settings. Use this profile only on a trusted network.

## Try a feed

1. Open **Data Providers Setup**. Choose live and pre-match intervals for each provider, then click **Apply** on its row. To simulate a delayed feed, set Atlas latency to 4000 ms. **Reset profiles** restores provider defaults.
2. In **Input Odds**, select a match to see each provider’s update interval, prices, age and eligibility. The event log shows the latest arrivals across matches.
3. Open **Rule Builder** and choose **Match winner · 1X2**. Try the **Live + pre-match** preset. The first step takes the freshest eligible live market. The second blends upcoming matches with a target margin. The default rule handles missing coverage.
4. Add, duplicate or move rules. Each condition in one rule must match. A match can use **Try next rule** when coverage is insufficient, or **Suspend** to stop. The last rule always suspends if no usable line remains.
5. Select **Explain odds** on a preview match. Switch between **Draft** and **Published** to see how each rule set priced the same tick. Choose an outcome and expand providers to inspect timing, quality, the margin checks and any exclusions. **Refresh snapshot** captures new quotes without applying changes. **Compare inputs** keeps the compact comparison in the preview.
6. **Apply rules** publishes the whole selected market across all matches. On **Synthetic Odds**, select a fixture to see its odds, oldest required input and source changes. Pause a provider to trigger fallback. **Pause view** freezes just this tab.

Luna opens automatically on the first successful visit in each browser profile. Visiting the root starts the tour at **Data Providers Setup**. A direct link starts on the requested page. The only browser preference the demo writes is `oddsAlchemy.luna.seen` in local storage. Clearing that key brings the welcome tour back. With browser storage blocked, use the manual guide.

Click or tap Luna, the witch in the lower-right corner, to reopen the guide for the current page. Pick any topic to jump to a highlighted control or follow the steps with **Next**. On **Rule Builder**, choose **Explain odds** in Luna’s topics and press **Next** to open the first match, or open any match yourself. Inside the snapshot, **Luna’s guide** starts the walkthrough for the selected match. Luna winks and waves on hover or keyboard focus. During the walkthrough she points out controls, inspects settings and celebrates results. Reduced motion keeps the expressions and skips the movement. The guide never applies settings. Press Escape or use the close button to dismiss it.

All viewers share published rules and simulator settings. Editing a draft affects only that tab. Reloading discards unpublished drafts. The demo has no authentication.

## Simulation

- One match runs at a time for 90 real minutes. Every source follows the same UTC schedule and displays exactly two additional pre-match fixtures. The initial six-hour schedule extends by three hours every three hours. Completed fixtures leave the pricing book and only the last final score remains visible.
- Scorelines range from 0–0 to 3–3. Illustrative weights favor low scores. Each match gets private randomized goal times. The browser only receives goals already scored. Prices move with the score, remaining time and provider noise. The Total 2.5 market closes after the third goal.
- The first chart includes 125 seconds of simulated pre-match activity. Each provider publishes pre-match odds every 30 seconds by default (configurable from 1 to 600 seconds). At kickoff the visible window opens with complete prices and the current match switches to live timing (250–5000 ms). Goals refresh the live match alone. Single-outcome providers rotate independently for each match. Delayed and duplicate messages cannot overwrite newer outcomes.
- Set `Simulation__FeedCount` from 1 to 8 before startup to change the number of sources. The default is three. The application validates this option on startup.

## Follow a calculation

Try **Live + pre-match** and explain an upcoming match. The engine skips the live rule and evaluates the pre-match blend. The explanation lists each provider’s complete line, the effective age limit, its weight and the selection decision. Below that, follow the calculation for Home, Draw or Away from implied probabilities through normalization, weighting, the 3% target margin and final rounding. A suspension shows the reason in place of a price. The snapshot stays fixed while the simulation continues.

## Pricing rules

Each market supports up to 12 ordered steps including the default. Live filters use elapsed minutes with an inclusive start and exclusive end. Phase, league, score and total goals can be combined.

- **Priority** selects the first eligible provider. **Freshest** compares the oldest outcome of each complete market. **Weighted blend** converts each provider's odds to implied probabilities, normalizes each market, averages with the selected weights and converts back to decimal odds.
- Weight zero removes a provider. Age uses the source timestamp. Latency uses the difference between arrival and publication. Live and pre-match age limits are separate. Pre-match **Auto** allows a full rotation plus 2.5 seconds for delivery. At a 30-second interval that means 32.5 seconds for full markets and 92.5 seconds for single-outcome 1X2. A per-provider age override takes precedence in both phases. A provider overround of 4% means the implied probabilities sum to 104%.
- With at least three eligible feeds, the optional deviation guard compares each fair outcome probability with its median in percentage points. An outlier excludes the entire provider market. The minimum-feed check runs after exclusions.
- Blank target margin keeps the source price for selection rules and gives fair prices for blends. Zero explicitly removes margin. Positive targets add an overround before rounding. The 1.01 floor and rounding can change the realized margin. Pricing parameters are illustrative.

## Implementation and verification

The solution groups production code under `src`, one test project per tested layer under `tests`, and the shared Roslyn analyzer under `tools`.

- `Models` owns the match schedule, quotes and pricing rules. It has no project dependencies.
- `Abstractions` defines separate contracts for reading the board, editing providers, managing rules, and processing simulation frames.
- `Logic` coordinates a single in-memory session and generates match frames. Supplying the same start time, random seed, profiles and ticks reproduces a simulation.
- `Transport` translates the domain model to and from the HTTP and SignalR formats.
- `OddsAlchemy` composes the services and owns the clock, bounded channel, background workers, HTTP endpoints, SignalR hub and bundled client.

Three minutes of output changes and 15 accepted ticks per input are retained. The hub sends current state and overlapping recent changes twice per second.

```sh
dotnet test OddsAlchemy.slnx
dotnet format OddsAlchemy.slnx --verify-no-changes --no-restore
dotnet publish src/OddsAlchemy -c Release
cd client
npm test
npx playwright install chromium
npm run test:e2e
```

Run `./tools/Test-Coverage.ps1` in PowerShell to test the Release build and measure C# line and branch coverage. It merges OpenCover hits across test projects so a line exercised by multiple projects counts once. Each run writes fresh reports under `artifacts/coverage`. To inspect a previous run, pass its directory with `-ResultsDirectory`.

The optional PowerShell check `./tools/Test-BuildRules.ps1` builds temporary positive and negative probes for the shared compiler rules. Pass `-MSBuild` with the Visual Studio MSBuild executable path to use that compiler host.

See [Market research and UI decisions](docs/market-research.md) for the public references behind the controls.
