# The Tavern at the Crossroads

An idle tavern-management game for Android, built in Unity.

You run an inn where roads meet. Adventurers come to rest, eat and drink. Then you send them out on quests. While you're away they fight, explore and loot, and they come back with gold, gear and stories. You spend what they bring on a better tavern, and a better tavern brings in better heroes.

> **Status:** v0.1.0, the first playable build. Every push to `main` builds an APK with GitHub Actions (GameCI) and publishes it as a GitHub Release.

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

### 🍖 Kitchen & Cellar
Food and ale give buffs that raise the chance a quest succeeds. Hire a **cook** and a **brewer** to run production for you.

### 📜 Quest Board
Pick a party, pick a quest and send them off. Quests resolve in real time, from **5 minutes to 8 hours**, so time spent offline still pays.

### ⚔️ Hero Roster
Every hero has a name, a quirk and sometimes a rival. Heroes level up and collect gear. They can also **die** on dangerous quests. The fallen get a place on the **Memorial Wall**.

### 🎻 Bard Stage
Returning parties tell their stories at the bard stage. Those stories unlock **Legends**, which are permanent bonuses that also add lore entries.

### 🔁 Prestige — "Sell the Tavern"
Sell up and open a new tavern in a harder region. Your **reputation** comes with you.

| Region | Theme |
|---|---|
| Forest Crossroads | Starting region |
| Mountain Pass | Dwarves, cold, avalanches |
| Desert Oasis | Caravans, sandstorms |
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
│   ├── GameManager.cs       # Game loop and actions
│   └── GameManager.UI.cs    # All screens (portrait)
├── Editor/TavernBuild.cs    # Project setup + CI build entry point
├── Resources/               # Shaders
└── Icon/                    # App icon (tools/make_icon.py)
```

---

## License

All rights reserved.
