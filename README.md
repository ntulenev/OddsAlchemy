# OddsAlchemy

<img align="right" width="124" src="src/OddsAlchemy/wwwroot/witch.png" alt="Luna, the OddsAlchemy mascot, holding a potion">

OddsAlchemy is an **interactive demo of how to build a synthetic football odds feed**. It simulates several odds providers and lets you combine their prices into one feed. Change a rule in the browser, compare it with the published result, and inspect the arithmetic behind any price.

**Luna** is the portal’s mascot and guide. Click her in the lower-right corner to explore the controls or follow the [walkthrough](#build-a-feed) below.

Everything runs in one ASP.NET Core process. Matches, quotes, rules and history stay in memory. Restarting resets the demo. No real provider accounts, database or wagering services are involved.

## Run

Install the .NET 10 SDK and Node.js 22 or 24 with npm. From the repository root run

```sh
dotnet run --project src/OddsAlchemy
```

Open [localhost:5076](http://localhost:5076). The build restores the locked browser dependencies and bundles the client. The default profile binds to localhost.

### Run on a trusted network

The app accepts any HTTP host name (`AllowedHosts` is `*`). To listen on all network interfaces instead, start the demo with the `lan` profile.

```sh
dotnet run --project src/OddsAlchemy --launch-profile lan
```

Open `http://<server-name-or-IP>:5076` from another device. The demo has no authentication. Anyone who can reach it can change the shared rules and provider settings. Use this profile only on a trusted network.

## Build a feed

This example follows the **draw** price for **Real Montaña vs Valencia Norte** from the original quotes to the published result. The screenshots come from one session. Your simulated prices will vary.

### 1. Set up the providers

Open **Data Providers Setup**. Atlas and Beacon publish a full market each time. Cascade rotates through individual outcomes. For this example, keep the default 30-second pre-match interval. At kickoff, each provider switches to its faster live interval.

![Provider settings for Atlas, Beacon and Cascade with separate live and pre-match intervals, latency, quality and update mode](docs/screenshots/providers.png)

### 2. Compare the incoming odds

In **Input Odds**, select the first upcoming match and **1X2** (home win, draw, away win). Check **Coverage** for all three outcomes and **Age** for the oldest quote. The initial priority rule selects Atlas, so its draw price of **3.19** also appears in the Synthetic Odds row.

![Input odds for Real Montaña and Valencia Norte with Atlas selected and two providers on standby](docs/screenshots/inputs.png)

### 3. Build a weighted pre-match rule

In **Rule Builder**, choose **Match winner · 1X2**. Drag **Cascade** above **Atlas** using the dotted handle. With the default settings, all three matches switch to Cascade. Set **Minimum quality** to 90 and watch the lines return to Atlas. Cascade scores 78, so the first eligible provider is now Atlas. Click **Discard**.

<details>
<summary>See the preview after dragging Cascade to the top</summary>

![Priority draft with Cascade first, mint lines to all three matches and each preview showing the switch from Atlas to Cascade](docs/screenshots/priority.png)

</details>

Load **Live + pre-match**, then click **Rule 2** on the first upcoming match in **Live preview**. The first rule uses the freshest complete market during live play. The second combines pre-match prices with weights of 60 for Atlas, 30 for Beacon and 10 for Cascade. Leave the target margin at 3%.

The preview updates as you edit. Clear the checkbox beside Atlas and watch Beacon and Cascade move to 75% and 25%. Check Atlas again to restore its weight. These percentages show the mix if all enabled providers qualify. **Explain odds** shows who actually qualified for a match.

- Drag conditional rules to change which runs first. The default stays last. You can also focus a rule or provider checkbox and press **Alt+↑** or **Alt+↓**. Provider order sets priority and breaks ties in **Freshest**.
- Follow the gold line to the selected rule’s settings. Mint lines lead to the matches it prices. A dashed orange line means pricing stopped. **Fallback** means an earlier rule matched but had too few eligible providers.
- On a phone, drag by the dotted handles and tap **Preview** to see highlighted matches. Tap a rule label to return to the editor. Each market keeps its own draft and selected rule.

![Rule Builder linking the pre-match rule to the 60/30/10 blend and the two upcoming matches it prices](docs/screenshots/builder.png)

### 4. Trace the draw price

Select **Explain odds** on the first upcoming match, then **Draw**. The panel holds the quotes at one instant. Compare **Draft** and **Published** against those same inputs, or expand a provider to see why it qualified. **Refresh snapshot** captures a new instant.

In this example, the engine removes each provider’s margin by normalizing the three implied probabilities. It combines the resulting draw probabilities using the weights above. A weighted probability of **30.1758%** gives fair odds of **3.313919**. Dividing by **1.03** adds the target margin. Rounding to two decimal places gives **3.22**.

![Odds explained with provider prices, the skipped live rule, the applied pre-match blend and the draw calculation](docs/screenshots/calculation.png)

### 5. Publish and test an outage

Close the explanation and click **Apply rules**, or press **Ctrl+Enter** (**⌘+Enter** on Mac) while editing. Under **Synthetic Odds**, select the same fixture. **Source selection** shows the three contributing providers. In this snapshot the published draw price has changed from **3.19** to **3.22**. The chart and schedule update as new quotes arrive.

![Published draw price and source weights above a schedule of one live match and two pre-match fixtures](docs/screenshots/output.png)

Pause Atlas in **Source selection**. The pre-match blend redistributes its weight across the remaining eligible providers. Resume Atlas when finished. **Pause view** freezes only your screen.

Applied rules and provider changes affect everyone connected to the same server. Rule Builder follows published changes until you start editing. Your draft stays in the current tab, even if another viewer publishes new rules. **Discard changes** loads the latest published rules. Reloading the tab clears its drafts.

## Luna’s guide

Luna opens automatically on the first successful visit. The home page starts with **Data Providers Setup**. A direct link starts with the requested page. To repeat a tour, click Luna and pick a topic. Inside **Odds explained**, choose **Luna’s guide** to follow the selected calculation. The guide never applies settings.

In **Rule Builder**, choose **Selection method** in Luna’s topic list and press **Next**. Luna opens each tab and highlights the controls you can try. You can also jump directly to a topic such as **Blend · Sliders**.

- **Priority** uses the first eligible provider for every outcome. Drag rows to set the order or uncheck a provider to exclude it.
- **Freshest** compares each eligible provider’s oldest quote. The most recent one wins. Luna shows how provider order breaks ties and where to set age and latency limits.
- **Weighted blend** removes each provider’s margin, averages probabilities by weight and converts them back to odds with the target margin. Drag a slider or enter a weight to see the percentages and color bar change. Try **Equal** or **By quality** to set all enabled weights at once.

Each tab starts with a copy of your selected rule. **Live preview** shows the result as you experiment. Close Luna or move past the method steps to return to your original draft. Choose **Use in draft** to keep the current example. Only **Apply rules** publishes it to everyone.

![Luna highlighting the Atlas weight slider in Weighted blend alongside the provider shares and live odds](docs/screenshots/luna.png)

On narrow screens, the **Input Odds** tour keeps the provider names and the columns Luna is explaining together. Moving on or closing the guide restores the full table.

The browser stores only the first-visit flag `oddsAlchemy.luna.seen` in local storage. Clearing that key brings back the welcome tour. The manual guide works with storage blocked.

## Simulation

- One match runs at a time for 90 real minutes. Every source follows the same UTC schedule and displays exactly two additional pre-match fixtures. The initial six-hour schedule extends by three hours every three hours. Completed fixtures leave the pricing book and only the last final score remains visible.
- Scorelines range from 0–0 to 3–3. Illustrative weights favor low scores. Each match gets private randomized goal times. The schedule and each provider have separate random streams, so pausing a provider leaves future goals and other providers’ prices unchanged. The browser only receives goals already scored. Prices move with the score, remaining time and provider noise. The Total 2.5 market closes after the third goal.
- The first chart includes 125 seconds of simulated pre-match activity. Each provider publishes pre-match odds every 30 seconds by default (configurable from 1 to 600 seconds). At kickoff the visible window opens with complete prices and the current match switches to live timing (250–5000 ms). Goals refresh the live match alone. At kickoff and after a goal, each provider needs a complete line for the new match state. **Awaiting refresh** marks an older line until all its outcomes are replaced. Pausing a provider cancels its pending deliveries. Single-outcome providers rotate independently for each match. Delayed and duplicate messages cannot overwrite newer outcomes.
- Set `Simulation__FeedCount` from 1 to 8 before startup to change the number of sources. The default is three. The application validates this option on startup.

## Pricing rules

Each market supports up to 12 ordered steps including the default. Live filters use elapsed minutes with an inclusive start and exclusive end. Phase, league, score and total goals can be combined.

- **Priority** selects the first eligible provider. **Freshest** compares the oldest outcome of each complete market. **Weighted blend** converts each provider's odds to implied probabilities, normalizes each market, averages with the selected weights and converts back to decimal odds.
- Weight zero removes a provider. Age uses the source timestamp. Latency uses the difference between arrival and publication. Live and pre-match age limits are separate. Pre-match **Auto** allows a full rotation plus 2.5 seconds for delivery. At a 30-second interval that means 32.5 seconds for full markets and 92.5 seconds for single-outcome 1X2. A per-provider age override takes precedence in both phases. A provider overround of 4% means the implied probabilities sum to 104%.
- With at least three eligible feeds, the optional deviation guard compares each fair outcome probability with its median in percentage points. An outlier excludes the entire provider market. The minimum-feed check runs after exclusions.
- Blank target margin keeps the source price for selection rules and gives fair prices for blends. Zero explicitly removes margin. Positive targets add an overround before rounding. The 1.01 floor and rounding can change the realized margin. Pricing parameters are illustrative.

## How the feed works

The same pricing code powers the preview, the explanation and the published board. Follow a quote through the [solution](OddsAlchemy.slnx) in this order.

| Stage | Implementation |
| --- | --- |
| Simulate | [MatchSimulation](src/Logic/Simulation/MatchSimulation.cs) generates scheduled prices and queues deliveries using each provider’s timing settings. |
| Ingest | [FeedSimulator](src/OddsAlchemy/Workers/FeedSimulator.cs) writes batches to a bounded in-memory channel. [OddsEngine](src/Logic/OddsEngine.cs) checks the frame and provider roster before recording accepted quotes. |
| Price | [MarketBook](src/Models/Markets/MarketBook.cs) keeps the latest valid update per provider, fixture, market and outcome. [Recipe](src/Models/Policies/Recipe.cs) evaluates the ordered rules. [Pricing](src/Models/Policies/Pricing.cs) selects or blends eligible prices and applies the margin. |
| Preview | [The HTTP endpoints](src/OddsAlchemy/Routing/DemoEndpoints.cs) accept a draft at `POST /api/rules/preview`. The engine evaluates both rule sets on one snapshot. `PUT /api/rules` publishes a validated recipe for the selected market. |
| Deliver | The [browser client](client/src/main.js) loads `GET /api/board` and receives updates twice per second through SignalR at `/live`. The board retains three minutes of output changes and 15 accepted ticks per provider. |

The [application interfaces](src/Abstractions/Application) separate board reads, provider changes and rule editing. [Models](src/Models) has no project dependencies. [Transport](src/Transport) converts typed domain values to the HTTP and SignalR formats. The [web host](src/OddsAlchemy/Hosting) wires the services together and supplies the running release shown beside **Demo** on every page.

## Verify the build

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

From `client`, run `node --test --experimental-test-coverage --test-coverage-include="src/*.js" tests/*.test.js` to measure the JavaScript modules imported by the unit tests. These cover recipe presets, pricing explanations and chart history. The separate Playwright suite exercises the portal against a running server.

The optional PowerShell check `./tools/Test-BuildRules.ps1` builds temporary positive and negative probes for the shared compiler rules. Pass `-MSBuild` with the Visual Studio MSBuild executable path to use that compiler host.

See [Market research and UI decisions](docs/market-research.md) for the public references behind the controls.
