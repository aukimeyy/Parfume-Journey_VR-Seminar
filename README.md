# Parfume-Journey_VR-Seminar

## BYREDO: Immersive Fragrance Discovery in Virtual Reality

**Course:** Advanced Seminar Management & Marketing: Virtual Reality Applications in Marketing Research (MGTHN0183)  
**University:** Technical University of Munich (TUM)

**Unity project (setup, build, install on the Quest 3, how to add your perfume):** see [Docs/ProjectGuide.md](Docs/ProjectGuide.md) and [Docs/AddYourPerfume.md](Docs/AddYourPerfume.md).

---

## 1. Project Overview

This project explores how virtual reality can enhance fragrance discovery through an immersive branded experience.

Using four BYREDO fragrances, we combine virtual environments with physical perfume samples to investigate how scent-environment congruence influences consumer responses.

The four selected fragrances are:

- **Alto Astral**
- **Rose of No Man’s Land Absolu**
- **Mojave Ghost**
- **Blanche**

Each fragrance is represented by a distinct virtual world inspired by its olfactory identity.

---

## 2. Experience Canvas

| Element | Description |
|---|---|
| Customer | Potential premium fragrance customers |
| Job | Discover and evaluate a fragrance before making a purchase decision |
| Pattern | Branded Event |
| Key Moment | Smelling a real fragrance sample while being immersed in a matching virtual world |
| Measure | Purchase intention and sample request behavior |
| Constraints | Four fragrances, simple interaction, physical scent samples, limited prototype scope, target frame rate of 72 FPS |

---

## 3. Brand and Fragrance Selection

### Brand
**BYREDO**

### Selected Fragrances

#### 1. Alto Astral
- **Type:** Eau de Parfum
- **Top notes:** Aldehyde, Coconut Water
- **Heart notes:** Incense, Jasmine, Milky Musk
- **Base notes:** Sandalwood, Cashmere Wood, Salted Amber
- **Proposed VR world:** Tropical World
- **Visual direction:** Warm sun, tropical vegetation, bright colors, exotic atmosphere

#### 2. Rose of No Man’s Land Absolu
- **Type:** Absolu de Parfum
- **Top notes:** Pink Pepper, Saffron, Blackcurrant
- **Heart notes:** Black Raspberry, Peony, Roses
- **Base notes:** Black Amber, Papyrus, Patchouli
- **Proposed VR world:** Floral / Rose Garden World
- **Visual direction:** Roses, deep pink and red tones, elegant garden atmosphere, soft dramatic lighting

#### 3. Mojave Ghost
- **Type:** Eau de Parfum
- **Top notes:** Ambrette, Naseberry
- **Heart notes:** Magnolia, Sandalwood, Violet
- **Base notes:** Cedarwood, Magnolia, Musk, Vetiver
- **Proposed VR world:** Desert World
- **Visual direction:** Desert landscape, warm sand tones, dry nature, sunset-like ambience

#### 4. Blanche
- **Type:** Eau de Parfum
- **Top notes:** Aldehydes, White Rose, Pink Pepper
- **Heart notes:** Peony, Neroli, Violet
- **Base notes:** Blonde Woods, Musk, Sandalwood
- **Proposed VR world:** Clean White Linen World
- **Visual direction:** Sunlit white linen drying in a soft breeze, white flowers, pale wood, bright airy light, calm and pure atmosphere

---

## 4. Marketing Value Driver

The main value driver of the project is **multisensory congruence** between the physical fragrance and the virtual environment.

The idea is that a fragrance-specific virtual world can make the scent more meaningful, memorable and emotionally engaging for consumers.

This should positively influence:
- purchase intention
- willingness to request a sample

---

## 5. Research Question

How does the congruence between a virtual environment and a physical fragrance influence consumers’ purchase intention and sample request behavior?

---

## 6. Final Hypothesis

**H1:** Consumers who experience a fragrance in a scent-congruent virtual environment will report higher purchase intention and a higher likelihood of requesting a sample than consumers who experience the same fragrance in a neutral virtual environment.

---

## 7. Experimental Design

### Independent Variable
**Scent-environment congruence**

### Condition A – Congruent Environment
Participants experience one of the BYREDO fragrances in a matching fragrance-specific virtual environment.

Examples:
- Alto Astral → Tropical world
- Rose of No Man’s Land Absolu → Rose garden world
- Mojave Ghost → Desert world
- Blanche → Clean white linen world

### Condition B – Neutral Environment
Participants experience the same fragrance in a neutral virtual showroom without fragrance-specific environmental cues.

### Control Elements
The following will remain constant across conditions:
- same fragrance sample
- same brand information
- same interaction flow
- same exposure duration
- same measurement questions

---

## 8. Dependent Variables

### DV1 – Purchase Intention
Measured with a 7-point Likert scale.

Example item:
> “I would consider purchasing this fragrance.”

Scale:
- 1 = Strongly disagree
- 7 = Strongly agree

### DV2 – Sample Request Behavior
Measured as a behavioral choice at the end of the experience.

Participants are asked whether they would like to request a sample.

Values:
- 1 = Yes
- 0 = No

This variable can be logged directly by the application.

---

## 9. Stage 6 – Selected Modern Feature

### Hand Tracking
For Stage 6, we want to implement **hand tracking** so that users can interact with virtual perfume bottles in a more natural way without relying only on controllers.

This feature supports:
- intuitive product interaction
- a more immersive brand experience
- a smoother transition between virtual exploration and physical scent sampling


### Required Building Block and XR Rig

- Primary Meta Building Block: Hand Tracking
- Supporting interaction: Grab Interaction
- Required SDK: Meta XR Core SDK
- Planned XR Rig: Existing XR Origin (XRI + OpenXR)
- Additional package: XR Hands

The existing XR Origin will be retained to avoid
conflicting camera rigs, subject to compatibility testing.

The minimum functional implementation allows users
to grab and inspect at least one BYREDO perfume
bottle using their hands without controllers.

Hand tracking loss and recovery events will be logged.

### Official Meta Documentation

- [Hand Tracking Overview](https://developers.meta.com/vr/documentation/unity/unity-handtracking-overview/)
- [Building Blocks Overview](https://developers.meta.com/vr/documentation/unity/unity-building-blocks-overview/)
- [Hand Grab Interactions](https://developers.meta.com/vr/documentation/unity/unity-isdk-hand-grab-interaction/)

---

## 10. Experience Storyboard

### Beat 1 – Welcome
The participant enters a premium BYREDO-inspired virtual boutique.

### Beat 2 – Selection
The participant sees the available fragrances and chooses one of the four options:
- Alto Astral
- Rose of No Man’s Land Absolu
- Mojave Ghost
- Blanche

### Beat 3 – Immersion
The environment transforms into the selected fragrance world.

### Beat 4 – Key Moment
The participant sees the virtual bottle and smells the matching physical fragrance sample.

### Beat 5 – Reflection
The participant answers short evaluation questions, including purchase intention.

### Beat 6 – Final Choice
The participant indicates whether they would like to request a sample.

---

## 11. Marketing Checkpoint

### Who is the customer?
Potential premium fragrance customers who want to discover and evaluate fragrances before purchase.

### What is the value driver?
Multisensory congruence between a fragrance and the virtual environment.

### What number would prove it?
Higher purchase intention scores and higher sample request rates in the congruent condition.

### Does the key moment relate to the product or brand, not the technology?
Yes. The key moment focuses on smelling the fragrance in a matching branded world. The technology supports the experience but is not the main point.

### Would it work without a headset? If yes, why VR?
A similar concept could exist in a physical retail environment, but VR allows greater control, immersion and flexibility in designing multiple sensory worlds.

### Does the experiment variable change something a marketer could actually decide?
Yes. Marketers can decide whether to present fragrances in neutral settings or in highly congruent immersive environments.

---

## 12. Prototype Scope

### Included
- BYREDO-inspired virtual boutique
- Four virtual fragrance choices
- Four fragrance-inspired world concepts
- One neutral control environment
- Physical fragrance sampling
- Basic interaction
- Hand tracking as planned Stage 6 feature
- Purchase intention measurement
- Sample request logging

### Out of Scope
- Full virtual checkout
- Multiplayer features
- Complex avatars
- Large fragrance catalog beyond the selected four
- Advanced personalization

---

## 13. Implementation Status

- [x] Brand selected
- [x] Four fragrances selected
- [x] Experience concept defined
- [x] Research question drafted
- [x] Hypothesis drafted
- [x] Dependent variables defined
- [x] Modern feature selected
- [x] Storyboard direction defined
- [ ] README uploaded to repository
- [ ] Unity implementation completed
- [ ] Hand tracking implemented
- [ ] Soundscape implemented
- [ ] Logging implemented
- [ ] Credits.md completed
- [ ] Headset testing completed

---

## 14. References

### Fragrances
- BYREDO Alto Astral
- BYREDO Rose of No Man’s Land Absolu
- BYREDO Mojave Ghost
- BYREDO Blanche

### Course Material
- TUM – Session 5: The Marketing Experience
- TUM – Lab: Brand Your Prototype (Stage 4)

### Technical Reference
- Meta XR / Meta Interaction SDK documentation

---

## Disclaimer

This is an independent academic project developed for educational purposes only.

No official affiliation with or endorsement by BYREDO is claimed.
