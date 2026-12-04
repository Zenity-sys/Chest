## 0.6.10

- Clues are detected instantly again, even when spam opening.
- A casket that is still loading more items updates that same clue. A different item set is a new clue on the first frame.
- Hovering, a short alt-tab, or the same window coming back does not count a logged reward again.

## 0.6.9

- A reward is logged only after its item count and signature stay still for a few frames, so a casket that is still loading is not counted twice. A reroll replaces that pending casket.
- Once a reward is logged, hovering, alt-tabbing, or the window disappearing and coming back does not log it again. A different value, or a new casket, does.
- Reopening Chest starts a blank session. History and the lifetime chest are kept.
- Icons saved from an earlier session resolve again, including unknown crops and wiki sprites, instead of yellow diamonds.
- A flat square behind an icon is removed, so only the item shows.
- A low-confidence match stays Unknown instead of taking the wrong name.
- The coin icon shows one number, the running total, and stack labels stay inside their own cells.
- Every stack count uses the RuneScape truncation colours: yellow under 100K, white with a K from 100K, green with an M from 10M, then blue B and purple T. The number is always rounded down.
- After an update, What's new opens once. Got it remembers the version, the same way AFK Warden and Toolkit do.

## 0.6.8

- More reward icons are recognised, including stack sizes of holy biscuits, yew seeds, purple sweets, and onyx bolt tips, and a noted item is unwrapped before it is named.
- An old wiki cache is cleared on upgrade, and a stack of more than one item is never renamed into worn gear.
- A wide comma in the reward value no longer drops the rest of the number.

## 0.6.7

- Reward values keep every digit, including long amounts with several commas, and values over two billion no longer overflow.
- A stack of an unknown item is no longer renamed into worn gear such as a staff.

## 0.6.6

- REROLL REWARD (2) reads as 2. A wide digit with a flat base is a 2 when 1, 3, 4 and 5 do not match.

## 0.6.5

- REROLL REWARD (1) and (2) read as 1 and 2. A new casket clears a reroll count that could not be read, so a later casket is not treated as a reroll.

## 0.6.4

- Tabbing away and back does not count the same reward again, even if one stack digit flickers. One bad frame while the window uncovers is ignored.
- Grid stack numbers use a small crisp font with a single shadow.
- The detection log keeps about a minute of reads and records the reward mark on each open and reroll.

## 0.6.3

- A new casket logs on the first read, so fast clicking is not skipped. A half-drawn reward with the same value updates that casket instead of adding another.
- A reroll removes the previous items and value whether the button changes first or the new items appear first. A grey REROLL REWARD still counts as 0.
- Settings text has room to draw, and the title is not cut off at the top.

## 0.6.2

- Coming back to the same reward, even after an alt-tab, does not count it again. Reset and Undo clear that memory.
- A spent reroll, shown as a grey REROLL REWARD button, replaces the last casket and removes its items and value.
- A yellow 20 on a bright rune reads 20.

## 0.6.1

- Settings opens beside the reward panel. Closing Settings leaves the panel open.
- A reroll replaces the last casket, including when the window blinks or the items change a moment before the reroll number drops.
- An open casket is counted once. The same items, quantities, and value are ignored when the picture shifts.
- A short blink of the reward window does not start a new casket. A padded grab that misses the title checks the whole client before calling it closed.
- Yellow stack numbers on bright icons read the full count, including 150.

## 0.6.0

- Fallen stars, prismatic stars, XP lamps, prismatic lamps, crossbows, salvage, seeds, and other common casket drops have clean sprites.
- An unknown item is shown immediately, then named in the background when a wiki sprite matches. The sprite is cached for later. A weak match stays Unknown.
- Opening the next casket without closing the reward window counts as a new casket once the new items settle. A one-step reroll still replaces the last casket.
- Saved icons from an older version are matched by name. A missing picture stays visible.
- Reset on the reward panel asks for a second click.
- Each client uses its own resolution and DPI. After the reward window is found, later reads stay on that region.
- Chest paints its own panel out of the capture. Companion can open it with a client handle, a process id, or bind.txt.

## 0.5.0

- The window matches the Kavros Chest design: navy and gold, the Kavros crest, a splash screen, and a settings window.
- The chest lists every item from the current session. Grid and List switch in the overlay and in Settings.
- Reward icons are the clean wiki sprites. A screen crop is kept only when nothing on the reward lists matches.
- Grid icons sit on the dark panel with a yellow count. List rows show the icon, the name, and the quantity. Hovering an icon shows its name and count.
- A screen crop, used only when no sprite exists, drops the slot behind it and the yellow stack digit in the corner.
- History lists each logged casket. Undo, Unknown, and Debug stay on the panel.
- Event Token uses a clean sprite. The slot and the yellow count are not part of the picture.

## 0.4.2

- An open reward window is logged once. It is counted again only after it closes, or replaced when the reroll number drops by one.
- The reward value keeps commas and ignores the COINS text, including amounts with an 8.
- Item pictures keep their pixels. The count sits above the icon, drawn once.
- Debug saves a zip of the current capture and the recent detection log.

## 0.4.1

- A casket is logged as soon as TRAIL COMPLETE is on screen. Other red panels no longer block it.
- The same item is one stack. Each icon shows a single count.
- Crops lose the slot tile behind them. Clean sprites stay crisp.
- Checking for updates downloads the new version and restarts.
- Saved rewards sit outside the install folder so Setup can replace the program.

## 0.4.0

- A new casket is counted unless REROLL REWARD (n) drops by exactly one on the same window. n staying the same or going up is not a reroll.
- The grid shows clean item sprites. A screen crop is only a last resort, and its flat background is removed first.
- CLUE REWARDS sits in a gold-edged tab. Stack numbers use a dark outline and K/M for large amounts. Hovering an item shows its name and count on the panel.
- CURRENT REWARD VALUE and the OPENED CLUES, UNDO, and UNKNOWN buttons stay under the grid.

## 0.3.0

- The reward panel matches the in-game chest: gold CLUE REWARDS title, icons straight on the dark panel at their own size, and no boxes.
- CURRENT REWARD VALUE is the sum of the value read from each casket. A reroll replaces that casket's value.
- OPENED CLUES, UNDO, and UNKNOWN sit on the three buttons under the value line.
- Noted rewards are counted and shown as the unnoted item.
- Reward icons use the clean item sprites, including Ancient bones and Box of clue scrolls.

## 0.2.0

- The loading screen uses the five casket icons.
- A casket is counted as soon as TRAIL COMPLETE appears. A reroll replaces that casket instead of adding another. The next window, after this one closes, is a new casket.
- Only a window whose title reads TRAIL COMPLETE is counted.
- Undo removes the last casket. Click it twice.
- The panel stays on the game window, above that window only, and can be collapsed.
- Unknown folder opens the folder of icons Chest could not name.
- The reward grid is a clean navy panel titled Clue Rewards. Stack numbers stay with their icons when you scroll.
- More reward icons, taken from collection log shots.

## 0.1.0

First release of Chest, a Kavros casket reward logger.

- Watches the game window you pick and reads the reward panel from the screen.
- One combined chest: item icons, quantities, caskets opened, and reward value.
- A reroll updates the open reward. The casket is logged when the window closes.
- Unknown icons are kept and saved so they can be named later.
- Totals are stored in `%LocalAppData%\Chest`.
- Setup.exe updates itself from GitHub Releases.
