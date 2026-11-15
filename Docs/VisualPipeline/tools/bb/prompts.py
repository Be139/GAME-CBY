"""Billboard prompts, 2026-11-07. One shared brand and style block, one line of content per ad. The robot reference image is passed as the first image."""
import json
import sys

STYLE = (
    "Premium consumer-tech billboard advertisement for HEARTH, a home companion robot company in a near-future city. "
    "Clean modern graphic design, one bold geometric sans-serif headline, generous negative space, soft cinematic lighting, "
    "palette of warm amber, cream and soft teal with only a small accent of neon magenta, high contrast so it reads at night from far away. "
    "The robot must match the first reference image exactly: white rounded capsule body, one large flat glossy black screen on the front, "
    "a thin cyan line around the waist, tread wheels on both sides, no ears, no arms, no face drawn on the screen. "
    "Small HEARTH wordmark in a corner. Stylized but believable 3D render look like a high-end product campaign, not cartoon, not anime, no gritty grunge. "
    "Spell every word exactly as given and add no other text."
)
ADS = {
    "bb_listen": ("2:3", 'Headline "ALWAYS READY TO LISTEN". The robot sits beside a child\'s bed in a softly lit bedroom at night, a warm table lamp, the child asleep. Small line under the headline: "HEARTH Home Unit".'),
    "bb_calmer": ("2:3", 'Headline "A CALMER HOME". The robot stands in a tidy modern living room at blue hour, warm lamps, a couple relaxing on the sofa in the background, slightly out of focus.'),
    "bb_goodnight": ("3:2", 'Headline "NEVER MISS A GOODNIGHT". The robot beside a child reading a picture book on a bed, warm night light, city lights through the window behind.'),
    "bb_sayit": ("3:2", 'Headline "LET HEARTH SAY IT FOR YOU". The robot in the middle of a dinner table between two adults who smile politely, warm pendant light, calm and polished.'),
    "bb_product": ("2:3", 'Hero product shot of the robot on a soft amber-to-teal gradient, slight low angle, rim light. Headline "FEEL UNDERSTOOD". Three small labels under it: "MOOD CARE", "24/7", "FAMILY SYNC".'),
    "bb_sync": ("1:1", 'Headline "YOUR FAMILY, IN SYNC". The robot in front of a warm apartment window at night, three thin glowing lines connecting small round family photos around it like a calm diagram.'),
    "bb_quiet": ("3:2", 'Headline "QUIET HOURS, HANDLED". A night city skyline of apartment towers with warm windows, in many windows a tiny white HEARTH robot silhouette, the big robot in the foreground right.'),
    "bb_vertical": ("3:4", 'Big vertical composition: the robot front view large in the lower half, its black screen catching a soft teal reflection, headline "HEARTH" in tall letters above, small line "Someone is always home."'),
}
out = sys.argv[1]
json.dump({k: {"aspect": a, "prompt": STYLE + " " + c} for k, (a, c) in ADS.items()}, open(out, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print(len(ADS))
