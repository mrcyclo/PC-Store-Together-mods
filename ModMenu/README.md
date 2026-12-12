# ModMenu: in-game mod menu for PC Store Simulator Together

A BepInEx mod that adds a small menu, opened with **F1**, for switching mod features on and off.

## Requirements

- PC Store Simulator Together (Steam)
- BepInEx 5 installed in the game folder (`BepInEx\core` and `winhttp.dll` present)

## Install

Copy the built `PCStoreModMenu.dll` into:

```
<game folder>\BepInEx\plugins\PCStoreModMenu\
```

To uninstall, delete that folder.

## Using the menu

- Press **F1** in the shop to open the menu; **F1**, **Esc** or **Done** closes it. While it is open the
  cursor is free and your character does not move.
- The menu looks like the game's Settings window: each feature has a tab on the left.
- Like the game's own Esc menu, it pauses the game in a solo session. In co-op the shop keeps running.
- F1 does nothing while another window is open (a price dialog, the shop computer, a bench, the card
  reader, settings).
- Each feature's tab starts with an **Enabled** switch, followed by its settings. Every feature is off
  until you switch it on.
- Settings are saved in `BepInEx\config\pcstore.together.modmenu.cfg`.

## Features

### Auto Price

Prices products on shelves for you, using the same options as the game's price dialog.

- **Automatic:** about once a second, any product on a shelf that has no price yet gets one. Prices you set
  yourself are never changed automatically.
- **Markup over market price:** a slider from -50% to +500% in steps of 5. `0%` means market price.
- **Round up:** rounds the result up to a whole dollar, like the dialog's Round up button.
- **Apply to all products on shelves:** sets every product currently on shelves to the current rule,
  including ones you priced yourself. This is the only action that overwrites existing prices.

Prices go through the game's own price request, so in co-op the host checks them and every player sees
them. Players without the mod are not affected, and a client with the mod can price products the same way
it could by hand.

The game's price list holds up to 256 products. When it is full, Auto Price pauses and says so in the menu.

Not covered: prices of custom PCs on PC displays, which the game sets per PC.

### Auto Checkout

Finishes a sale at your register after you scan the last item:

- **Choose Cash or Card:** presses the button that matches how the customer pays.
- **Give change for cash:** counts out the change, largest note or coin first, then completes the sale. It
  hands over one piece at a time and waits for the register to update, so it never gives more change than
  owed. If the till cannot cover the change, it stops and the menu shows why.
- **Enter the card amount:** types the exact total on the card terminal, which completes the sale.

Each step has its own switch. It only works at a register you are serving, while you stand behind the
counter, and uses the same register actions as your own clicks, so it also works as a co-op client. Scanning
is still up to you.

### Free Roam

Turns off the four invisible walls around the shop and car park, so you can walk out past them. Only your own
walls change, so it works in co-op without affecting anyone else. The ground may end outside: **Return to the
shop** puts you back at the morning start position, and works even with the feature switched off.

### Free Placement

Lets you build and move furniture (shelves, checkouts, floor decor, and furniture you pick up and move) where
the game normally refuses:

- in any room, or outdoors;
- overlapping other furniture or its browsing space;
- with something in the way, or where customers would stand.

These limits stay: the grid and 8 m reach, and the way in and doorways (so customers can always get in).
Checkouts, built or moved, still need indoor floor and room for the cashier. Boxes, packages, and wall or table
decor are not affected.

"Things in the way" includes walls, loose boxes, other players and customers: furniture can be placed right
through them, so take care not to trap anyone.

In co-op both the player placing and the room owner check every placement, so it only works when both have it
switched on. Furniture placed while it was on stays put after you switch it off, except extra workbenches you
have never moved, which the game may move off other furniture again.

### Jump

Press Space to jump; hold it to jump again on every landing (bunnyhop). Jump height is adjustable from 0.5 to
2 m, and bunnyhop has its own switch. Your speed stays what the game gives you.

Space is also the game's Confirm key, and the jump follows that binding if you change it. To keep Confirm
working, there is no jump while the screen offers Space for something else (confirming a cash sale, approving a
card payment, ordering with the scanner) or while you push a trolley. Each player jumps on their own machine,
so it works in co-op.

### Auto Screw

Turns screws and motherboard standoffs at the PC bench for you, with two switches:

- **Screw parts and standoffs in** (Install mode): every installed part with loose screws gets them all in.
  Holding a motherboard fits the standoffs it needs in an empty case. Holding a different motherboard model
  than the case is set up for first takes the old standoffs out; the game then switches the layout and the new
  standoffs go in.
- **Unscrew the selected part** (Remove mode): the part you select loses all its screws, so you only have to
  pull it. Standoffs are never removed in Remove mode.

Good to know: entering Remove mode on a closed case selects its side panel by itself, so the panel's screws
come out at once, and going back to Install mode screws it shut again. Scrolling the hotbar past a motherboard
of another model already swaps the standoffs.

Screws pop in or out without the spin and sound. It goes through the game's own requests and checks, so it
works in co-op and on customer machines, and leaves alone a slot another player is working on.

## Build

Requires the .NET SDK and the repo at `<game folder>\mods_src`:

```
ModMenu\build.bat
```

It builds Release and copies the DLL into `BepInEx\plugins\PCStoreModMenu\`. Pass another game folder as
the first argument to install there instead.

Unit tests for the pure logic (price math, change planner): `dotnet test tests\ModMenu.Tests`.
