# Experience concept

## The customer problem

People who buy perfume online cannot smell it first. A list of ingredients and a product photo say little about what a
fragrance feels like, so unfamiliar perfumes are hard to judge and risky to buy.

ESSENCE explores one possible answer: let customers build a simple fragrance themselves and then show them its character
as a place. The aim is to help them

- understand the role of top, heart and base notes,
- imagine the character of a fragrance they have never smelled,
- form an emotional association with the product, and
- feel more confident evaluating it.

VR does not transmit scent. Every world in ESSENCE is an artistic interpretation and the app says so on its World card.

## Target customer

Digitally engaged fragrance customers who enjoy discovering new perfumes, personalised products and premium brand experiences.
The experience assumes no previous VR experience.

## Value drivers

| Driver | How the design serves it |
|---|---|
| Product understanding (primary) | Three labelled stations teach the note pyramid; the formula panel always shows the three layers; note cards explain each role |
| Memorable brand experience (primary) | The personalised bottle, its name and the doorway into the perfume's own world |
| Engagement | Physical vials to pick up, a bottle to inspect, a world to walk through |
| Perceived personalisation | 27 recipes, each with its own name, story, bottle colours and note accents in the world |
| Purchase interest | The bottle stays the centre of every space and carries the perfume's name |

## The journey (about 5 to 8 minutes)

1. **Welcome**: a panel with *Begin*, *Skip tutorial* and, for the researcher, *Research session*.
2. **Onboarding** (30 to 60 s): one instruction at a time: point and select, grab and release, teleport, pick up a vial.
3. **Atelier**: four stations in an arc, read left to right: Top notes, Heart notes, Base notes, Your Fragrance.
4. **Ingredient selection**: picking up a vial chooses that note. A ring under the vial, the section sign and the formula panel show the choice. Picking another vial replaces it. *Start over* clears everything.
5. **Creation**: *Create My Perfume* is refused with a message until all three layers are chosen. Then the pedestal light swells once, the bottle takes its colours and name, and the perfume card appears.
6. **Reveal**: the doorway at the back of the atelier lights up in the perfume's colours. The visitor walks or teleports to it and chooses *Enter*.
7. **Fragrance world**: after a fade (no visible motion) the visitor stands in the perfume's world with the bottle on a central display, its story card, and three stands that explain its notes.
8. **Evaluation and end**: *Return to atelier* or *Finish*, then *Start again*.

## From notes to worlds

Each note carries editable influence weights towards the five worlds (see `Assets/_Project/ESSENCE/ScriptableObjects/Notes`).
The world with the highest total wins; ties go to the earlier world in the catalog. Each note also switches on its own accent
group in whatever world is shown, and nudges the light colour.

| Note | Main pull | Accent in every world |
|---|---|---|
| Bergamot | Sunlit Citrus Grove | potted citrus trees, warmer light |
| Marine Accord | Coastal Haze | reflecting pool, pale rocks, cool fill light |
| Pink Pepper | Golden Amber Twilight | pink-berried shrubs, warm sparkle |
| Jasmine | Botanical Dream Garden | white flowering shrubs |
| Lavender | Botanical Dream Garden | lavender rows |
| Rose | Botanical Dream Garden | rose shrubs |
| Cedarwood | Misty Cedar Forest | young cedars, log pile |
| Amber Accord | Golden Amber Twilight | amber lanterns, golden light |
| Vanilla | Golden Amber Twilight / Garden | cream glow lights |

These weights are design choices that can be changed in the Inspector. They do not model how fragrance is perceived.
