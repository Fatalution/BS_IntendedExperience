# Using Intended Experience

## Settings

Found in Mod Settings → Intended Experience.

- **Enabled:** turns the mod on or off. The same switch is in the song browser tab. While it's off, the other settings are hidden.

### Map Types

Pick GLS (v3/v4), Modcharts or Chroma at the top. The toggles in the colored area below it apply to the picked type only.

<img width="700" alt="Map type tabs with the GLS (v3/v4) rules" src="https://github.com/user-attachments/assets/c762bd08-71db-48a9-836b-f34cca53d75c" />

- **GLS (v3/v4):** any map on a v3+ environment (Weave and newer).
- **Modchart:** any map that requires Noodle Extensions, Mapping Extensions or Vivify, whatever the environment.
- **Chroma:** any map that suggests or requires Chroma and isn't on a GLS environment.

> [!NOTE]
> A GLS map that lists Chroma in its suggestions (e.g. only to bring up Settings Setter) is still treated as a GLS map.

#### Apply Intended Experience

Switches Effects to All Effects, turns off your environment override and uses the intended colors. If this toggle is off, IE won't apply to the selected map type, and the toggles below are greyed out.

> [!NOTE]
> On 1.29.1 there's no Notes Only option, but IE will set everything up as if it exists.

#### Apply to ranked maps

Also changes settings for maps ranked on ScoreSaber or BeatLeader. Filters out all the ranked maps if disabled.

> [!NOTE]
> You can use the IE button next to Play to overrule "Apply to ranked maps" per map.

#### Set Effects Brightness to 100%

Raises BeatSaberPlus GameTweaker's brightness override to 100%. A higher one is left as it is.

> [!NOTE]
> IE is made to show maps the way the mapper intended, so I don't recommend changing the brightness it sets. If you really want to, hold the "100%" in "Set Effects Brightness to 100%" to pick a value between 50% and 100% for the selected map type.

<img width="700" alt="Brightness popup" src="https://github.com/user-attachments/assets/303fbfcb-35fc-460b-9e25-6b5ee898e9ee" />

### Replays and Multiplayer+

- **Apply to replays:** also changes settings for replays.
- **Apply in Multiplayer+:** in Multiplayer+ lobbies, applies the map's Settings Setter and IE's changes without asking.

### Menu

- **Tint Play button:** turns the Play button orange when IE will change something for the map.
- **Show tooltips:** shows hover hints on the Play and IE buttons.
- **Show changes in Settings Setter:** shows IE's changes in a Settings Setter window after pressing Play, even if the map doesn't have Settings Setter configured.

### Excluded maps

The maps you excluded with the IE button. Each map can be removed, or the whole list cleared.

### Included ranked maps

The ranked maps you included with the IE button. Each map can be removed, or the whole list cleared.

> [!NOTE]
> This list only works for map types with "Apply to ranked maps" disabled.

<img width="700" alt="Excluded and included map lists" src="https://github.com/user-attachments/assets/e8c32ec0-6349-4e44-b632-8e18b6252297" />

## In game

- **Orange Play button:** IE will change something for this map. Hover over it to see what.
- **IE button** (next to Play, on GLS maps, Chroma maps and modcharts): excludes the selected map, or brings it back. On a ranked map whose type has "Apply to ranked maps" off, it's crossed out and turns IE on for that map.
- **Mod Settings → Intended Experience:** settings, excluded maps and included ranked maps.
- **Song browser, left menu → Mods → Intended Experience:** the Enabled switch, the selected map's type (GLS (v3/v4), Modchart, Chroma or Legacy, and whether it's ranked) and the list of changes.

## Settings Setter

Heck's Settings Setter lets a map ask for settings before it starts. Anything a map's Settings Setter sets is left to it, and IE adds its own rows to the same window.

On maps without one, turn on "Show changes in Settings Setter" to get the same kind of window for IE's changes.

In Multiplayer+ lobbies there's no window, so the map's Settings Setter and IE's changes are applied without asking.
