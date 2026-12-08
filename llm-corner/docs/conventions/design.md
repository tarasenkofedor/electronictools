# Design Guidelines

How ElectronicTools looks, moves and talks. The operator approved these in the first sessions.

## Feeling
At home next to the EA app, but clearly its own thing. Clever, friendly, crafted. A ten-year-old can use it without help.

## Look
- Window 960 x 640, title bar black, side menu `#171B2A`, page `#1D2033`, card and pop-up tones `#272939` to `#343647`, edges `#4A4C62`
  to `#5C5E78`. Text white, secondary `#E4E4E8` and `#C9C8CF`.
- One action colour: blue `#276AFC`. Green `#00FF84` = ready, amber `#FFC247` = might work, grey `#8A8996` = not possible, red = error.
- Font: Onest (embedded). Headlines ExtraBold, up to 64 px for the greeting. Main buttons: spaced capitals.
- Round corners: 8 to 16 px. Space before lines. One main button per screen.
- Flags always come with the language's name; a flag alone is not a language.
- The exact values live in `src/Window.xaml`; change them there, in one place.

## Logo: "Prism"
An E that works like a prism: white light goes in, purple, blue and green come out (one language in, many out).
- Tile gradient `#50368B` to `#133C65`. Letter `#F4FCFD`, tips `#B184EE`, `#76C4F6`, `#35CB90`. Vector: `Mark` in `src/Window.xaml`.
- It is the **current, interim logo**. The operator keeps thinking about a final one; it has to tell people what the app does.
- Rejected, don't bring back: speech bubble with a play sign, toolbox with a bolt, sci-fi mask, gear shaped like an e, ratchet e
  ("doesn't communicate the intent"). Plain blue tilted e: looks like Internet Explorer.
- A logo must be simple, memorable, drawable by hand, readable at 16 px, good on black and on white, and not look like EA's.
- The operator likes soft gradients from purple over diamond blue and diamond white to emerald, white letters, rounded squares.

## Motion
- Everything that changes moves: pop-ups, tabs, lists, slides, progress. 130 to 320 ms, ease-out; nothing jumps or flashes.
- "Morphing" means one shape flows into the next, like liquid. Never finish shape 1 and then visibly draw shape 2. No part may
  appear at full size, and no hand-off may be visible.
- Judge motion frame by frame at 1/60 s and at real speed. The app runs at the screen's own refresh rate.
- Idle screens must not burn CPU: stop redrawing when nothing moves.

## Words
- Plain English, short sentences, "you". Say what happened and what to do next. No registry or developer words in the app,
  except in the confirm pop-up's details.
- Honest: say what the tool can't do, before people try it.
- Never "official", never "EA's". Games and companies are named only to say what the tool works with.

## How to work on design
1. Many options first, on one numbered page the operator can open. Playable pages for motion. Give a recommendation and weak spots.
2. Their idea is built exactly as described; your own versions go on a separate sheet.
3. Look at your own pictures, large and tiny, before showing them.
4. Experiments and their briefs live in `design-lab/` (local only). Pictures are made with `design-lab/sheet.ps1` only
   (`../reference/gotchas.md`, headless browsers).
