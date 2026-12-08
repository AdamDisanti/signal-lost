# Cavendish's radio

Branch: `feature/playtest-round3` (Adam's playtest, 12-07)

## What it does

The player can talk to Cavendish from anywhere on every island instead of walking back to camp after each task.

- **R** (rebindable: Settings, "Radio Cavendish") does what **E** on Cavendish does, over the radio. Quest popups open as usual, with "(over the radio)" by the title, and stay open at any distance. His short reminders, which are speech bubbles over his head, come as subtitles marked "Cavendish (radio)" and clear on their own.
- A hint at the right of the HUD shows the key. When Cavendish has news (his quest signal is on, the one the scanner follows), it pulses "Cavendish has news!". It hides in menus and cutscenes, during a voyage, while dead, and where there is no Cavendish.
- Walking up and pressing E still works the same way.
- In the tutorial the radio works once the mechanic has met him (from the gear search on).
- Cavendish never hands over anything physical in a talk (his rewards are scrap and the next job), so every talk works by radio. The boat still needs a visit: E on it at the dock.

Code: `NPC/CavendishRadio.cs` (made on every scene load), `DialogueUi.ExpectRadio` / `RadioCall`, `NpcDialogue.Radio`. Smoke test: `tools/unity/CavendishRadioSmoke.cs` (the Mudlands; screenshots `Logs/Radio_Hint.png` and `Logs/Radio_Popup.png`).

## Trophies and ship parts

- **Picking a trophy up is enough to carry on.** In the Crystal Caves, the desert and the Mudlands a job's loot is done once its trophy and part are picked up. Before, the trophy had to be on a stand first. The quest text says to put it on the rack at camp any time, and the stands' quest signals stay on while it is carried.
- **The first time the player is back at camp** (within 18 m of a stand) with a trophy still in the pockets, Cavendish says to put it on the rack and a banner says how (`Progression/TrophyReminder.cs`, once per trophy per session).
- **The boat won't sail** while a trophy is still in the pockets: "Put the ... on the trophy rack before you sail." (`DockBoat`). The dev menu's "ignore requirements" skips this too.
- **Ship parts** are handed over in the next talk with Cavendish, which can be a radio call. Nothing waits on a visit.
- **Unchanged:** the islands' wrap-ups (the Caves' gill frond, the desert's Core Worm fang) still ask for the last trophy on the rack before Cavendish's closing talk, since that is the end of the level anyway. The tutorial still has its trophy step before it sails. In the desert the Core Worm is armed under the rack as soon as the last Chop Shop trophy is picked up, so it bursts out when the player brings it home.

## Design note

Christian chose to keep the walk back to Cavendish as the Mudlands' loop rather than radio check-ins (see [design.md](design.md), "Mudlands"). Adam's 12-07 playtest reverses this for all islands. The walk back is still rewarded (Eugene's shop, the trophy rack, the boat), but is no longer required after every task.

## Playtest round 4 (12-07)

- **The pop-up:** whenever Cavendish gets news (his quest signal comes on: a job done, a report due), a banner says "Cavendish has news / Press [R] to radio him - no need to walk back". It waits 1.5 s, and until the radio can reach him with no menu or dialogue up, so it isn't missed (`CavendishRadio.NewsPopup`, once per piece of news, on every island).
- **The Mudlands** (it wasn't working there): its report objectives said "Report to Cavendish at camp" and its Cavendish had no quest signal, so the hint never said he had news. Every report text now ends with the radio hint, and the story gives him a signal during report steps.
- **Test pass:** `tools/unity/MudRadioPassSmoke.cs` walks the whole Mudlands chain. The welcome and all ten reports are radioed from 289 m away, each with the pop-up and the news hint, through to Done with no errors. It beats the lamplighters before the lanterns, so it gets past Lights Out (where `MudStorySmoke` stops).
