# The Tavern at the Crossroads

An idle tavern-management game for Android, built in Unity.

You run an inn where roads meet. Adventurers come to rest, eat and drink. Then you send them out on quests. While you're away they fight, explore and loot, and they come back with gold, gear and stories. You spend what they bring on a better tavern, and a better tavern brings in better heroes.

> **Status:** Pre-production. No playable build yet.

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

- [ ] One tavern interior (low-poly 3D, KayKit style)
- [ ] 4 room tiers
- [ ] Kitchen with basic food buffs
- [ ] Quest board with 10 quests
- [ ] 3 hero classes: **Warrior**, **Ranger**, **Mage**
- [ ] Real-time quest timers + offline progress
- [ ] Returning-party loot reveal
- [ ] Save / load system
- [ ] One prestige region (Mountain Pass)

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
| Art | Low-poly 3D (KayKit assets) |
| CI/CD | GitHub Actions + [GameCI](https://game.ci) |

## Project Structure (planned)

```
Assets/
├── Scripts/
│   ├── Core/        # Game loop, save system, offline progress
│   ├── Tavern/      # Rooms, kitchen, cellar, bard stage
│   ├── Heroes/      # Roster, classes, leveling, gear
│   ├── Quests/      # Quest board, timers, resolution
│   └── UI/
├── Prefabs/
├── Scenes/
└── Art/
```

---

## License

All rights reserved.
