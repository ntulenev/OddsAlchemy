# Synthetic feed builder research

The comparison uses public product descriptions and a technical user guide. No vendor account, live data or proprietary UI was used. The controls and algorithms below are OddsAlchemy design decisions.

| Product | Public capability | Application in OddsAlchemy |
| --- | --- | --- |
| [TXODDS Fusion guide, pp. 33–37](https://txodds.net/wp-content/uploads/2025/11/TXODDS-Fusion-User-Guide-v1.24.pdf#page=33) | Weighted synthetic prices, provider-specific age and implied margin conditions, and demargining. | A feed row has a switch, order and weight. Optional overrides live under **Source limits and outliers**. A blend normalizes implied probabilities before weighting. |
| [OddsMarket Custom AVGLine](https://www.oddsmarket.org/product/custom-avgline-feed/) | Group and competition settings, minimum coverage, stale data controls and deviation filtering. | Match conditions narrow the scope. A minimum source count determines whether a rule can publish. An optional median-based filter rejects a provider if one outcome diverges too far. |
| [LSports TRADE](https://www.lsports.eu/products/trade) | Provider odds alongside managed prices, hierarchical controls and market-specific adjustments. | **Compare inputs** shows provider and published prices for each fixture in the editor. The synthetic output explains selection and data freshness. |

## How to evaluate a rule

Load **Quality first**, then expand the live match in the preview. With three default providers the quality floor excludes Cascade. Increase **Minimum quality** to 99 and inspect which fallback takes over. Set **On insufficient feeds** to **Suspend** to see how that changes the draft while published prices continue to move. The input comparison uses one server snapshot so the displayed price differences isolate the effect of the draft.

The demo exposes a fixed Total 2.5 line and match winner market. It does not implement multi-line selection, a query language, a production pricing model or vendor integrations.
