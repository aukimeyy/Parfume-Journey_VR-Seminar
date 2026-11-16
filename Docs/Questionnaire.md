# Post-experience questionnaire (proposed)

Administered on paper or a form after the headset is removed. These are proposed study items for instructor review.
They are not a validated psychometric scale and should not be cited as one.

**Session code (filled in by the researcher):** ______________

## Part 1: Your impression of the perfume

Scale for every item: 1 = strongly disagree, 2 = disagree, 3 = somewhat disagree, 4 = neither agree nor disagree,
5 = somewhat agree, 6 = agree, 7 = strongly agree.

| # | Item | Construct | Variable |
|---|---|---|---|
| 1 | I can clearly imagine the character of this perfume's scent. | Scent imagery | `q_imagery` |
| 2 | I understand the fragrance profile of this perfume. | Perceived understanding | `q_understanding` |
| 3 | I feel confident evaluating this perfume based on the information provided. | Evaluation confidence | `q_confidence` |
| 4 | I found the perfume presentation engaging. | Engagement | `q_engagement` |
| 5 | I would be interested in trying this perfume in real life. | Trial interest | `q_trial` |
| 6 | I would consider purchasing this perfume. | Purchase consideration | `q_purchase` |

## Part 2: About you

7. How much experience with virtual reality headsets did you have before today? (`q_vr_experience`)
   1 = none, 2 = tried once or twice, 3 = a few times, 4 = regular use.

## Part 3: In your own words

8. What impression did the perfume leave on you? (`q_impression`, open text)

## Notes for the team

- Keep the wording identical in both conditions.
- Do not add name, age, gender or contact fields unless the protocol needs them and the consent text covers them.
- Enter answers in a spreadsheet with one row per session code, then join it with `sessions.csv` on `session_id`.
