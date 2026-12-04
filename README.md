# The Tavern at the Crossroads

An idle tavern-management game for Android, built in Unity.

You run an inn where roads meet. Adventurers come to rest, eat and drink. Then you send them out on quests. While you're away they fight, explore and loot, and they come back with gold, gear and stories. You spend what they bring on a better tavern, and a better tavern brings in better heroes.

> **Status:** v0.14.0. Every push to `main` builds an APK with GitHub Actions (GameCI) and publishes it as a GitHub Release.

---

## Core Loop

```
Adventurers arrive ─▶ Rent rooms, eat & drink ─▶ Take quests from the board
        ▲                                                │
        │                                                ▼
 Upgrade the tavern ◀─ Gold, loot & stories ◀─ Quests resolve (even offline)
```

## Features

### 🛏️ Rooms
Rooms upgrade from a **straw cot** all the way to a **royal suite**. Better rooms bring in higher-level heroes and let you house more of them.

### 🗡️ Gear, Blacksmith & Merchant
Weapons (one per class), armour and trinkets drop from quests in five rarities (Common → Legendary) with bonus stats: luck, fortune, wisdom, warding, haste, might. Equip them per hero, sell or salvage spares for scrap, upgrade up to +10 and reforge stats at the **Blacksmith**. A **travelling merchant** visits every half hour or so.

### ✨ Skills
At levels 5, 10, 15, 20 and 25 each hero picks one of two class skills.

### 🚪 Recruits, Guest Requests & Events
Adventurers wait at the door and you choose who gets a room. Guests ask for meals, escorts, trophies or offer heirlooms. Random events (dragon sightings, tax collectors, brawls, festivals, strangers) give you a choice.

### 🍖 Kitchen & Cellar
Food and ale give buffs that raise the chance a quest succeeds. Hire a **cook** and a **brewer** to run production for you.

### 📜 Quest Board
Pick a party, pick a quest and send them off. Quests resolve in real time, from **5 minutes to 8 hours**, so time spent offline still pays.

### ⚔️ Hero Roster
Every hero has a name, a quirk and sometimes a rival. Heroes level up and collect gear. They can also **die** on dangerous quests. The fallen get a place on the **Memorial Wall**.

### 🎻 Bard Stage
Beat a quest 3 times (a boss once) and the bard composes a **Legend**: a permanent gold and success bonus that survives selling the tavern.

### 🏆 Achievements, Tavern Rank & Online
84 achievements in bronze, silver and gold, a tavern rank with perks, decorations with bonuses, hero bonds and rivalries, pets, gear sets and seasonal festivals. An online leaderboard and cloud save run on the Games Hub server.

### 📖 Story, World Boss, Daily Goals
A 20-chapter story across the four regions, a weekly world boss shared by all players on the Games Hub server, a daily chest streak, and daily and weekly goals.

### 🐎 Staff, Stable & Weather
Barmaid, bouncer, scout and stablehand level up. The stable sells horses that speed up quests. The day follows the phone's clock, and the weather changes every 30 minutes.

### 🎲 Knucklebones, Personal Quests & Mentors
Play dice with the patrons for gold. Each hero has a three-chapter personal story (levels 8/16/24) that ends with a legendary heirloom, and veterans from level 20 can retire as mentors who boost XP and their class's power. Name your tavern and paint its sign. Music changes with the time of day and the weather, heroes have portraits and sleep in their beds at night.

### 🛡️ Clerics, Rogues, Yard, Caravans, Bestiary & Weddings
Five classes (Warrior, Ranger, Mage, Cleric, Rogue) with male and female heroes. A training yard for faster XP and sparring, trade caravans to four far markets, Mythic gear, a bestiary of everything you have beaten, and weddings for heroes who become inseparable.

### 💤 Idle: Quest Master, Steward, Counting House
Parties can repeat quests on their own while the game is closed, a steward buys upgrades with spare gold, the counting house raises offline earnings to 100% for up to 2 days, hourglasses skip time, and phone notifications tell you when parties and caravans are back.

### ❄️ Winter Festival
From 25 November to 7 January the island is snowed in: a gift every day, three festive quests that pay Snowflakes, and a festival stall with a Yule Tree, a Frost Sculpture and a Mythic charm.

### 🏰 Royal Treasury, Grand Bazaar & Tavern Wonders
Late-game gold has somewhere to go: endless Treasury donations that survive selling, a daily Bazaar of Epic to Mythic gear, and four Wonders (Castle Keep, Cathedral, Sky Harbour, Wizard Tower) built in five stages each.

### 🗺️ Bounties & Expeditions
Three daily bounties with modifiers (Elite, Swift, Golden, Relic Hunt), and a dungeon per region: clear floor after floor, then go deeper or bring the loot home.

### 🔁 Prestige — "Sell the Tavern"
Sell up and open a new tavern in a harder region. Your **reputation** comes with you.

| Region | Theme |
|---|---|
| Forest Crossroads | Starting region |
| Mountain Pass | Dwarves, cold, avalanches |
| Desert Oasis | Caravans, sandstorms, tombs |
| Haunted Moor | Undead guests, night quests |

### 🎉 Seasonal Events
Limited-time events such as a harvest festival or a dragon sighting, each with its own quests and rewards.

---

## MVP Scope

- [x] One tavern interior (low-poly 3D cutaway, built from code)
- [x] 4 room tiers
- [x] Kitchen with basic food buffs
- [x] Quest board with 10 quests
- [x] 3 hero classes: **Warrior**, **Ranger**, **Mage**
- [x] Real-time quest timers + offline progress
- [x] Returning-party loot reveal
- [x] Save / load system
- [x] One prestige region (Mountain Pass)

## Monetization (optional)

- **Rewarded ads**: double the loot from a quest, or bring a party back instantly
- **Innkeeper's Charter**: one-time purchase that removes ads and adds an extra quest slot

No energy systems and no pay-to-win.

---

## Tech

| | |
|---|---|
| Engine | Unity |
| Platform | Android |
| Art | Low-poly 3D, generated from code (no asset packs) |
| CI/CD | GitHub Actions + [GameCI](https://game.ci) |

## Project Structure

```
Assets/Tavern/
├── Scripts/
│   ├── Core.cs              # Boot, number formatting, clock
│   ├── Data.cs              # Classes, quirks, room tiers, regions + quests, loot
│   ├── State.cs             # Save data (JSON in PlayerPrefs)
│   ├── Sim.cs               # Economy, quests, offline progress, prestige
│   ├── TavernView.cs        # The 3D cutaway tavern, camera, taps
│   ├── Figures.cs           # Low-poly heroes, patrons and staff
│   ├── MeshKit.cs           # Procedural low-poly mesh builder
│   ├── Sfx.cs               # Synthesised sound and lute music
│   ├── GameManager*.cs      # Game loop, actions and all screens (portrait IMGUI)
│   ├── PostFX.cs            # Bloom, colour grading, vignette
├── Editor/TavernBuild.cs    # Project setup + CI build entry point
├── Resources/               # Shaders, UI skin + icons (tools/make_ui.py), fonts (OFL, see Licenses/)
└── Icon/                    # App icon (tools/make_icon.py)
```

---

## License

All rights reserved.
