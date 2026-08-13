# Use Case Diagram — Treibn

**Project:** Treibn (Ducki) — 2.5D Cooperative Multiplayer Social Hub Game
**Diagram Type:** UML Use Case Diagram
**Figure Reference:** Figure 5

---

## Actors

| Actor | Description |
|-------|-------------|
| **Player** | The primary user who plays the game. Can act as Host (server), Client (joiner), or Solo player. Interacts with all game systems. |
| **NPC** | Non-player characters in the hub world who provide dialogue and operate shops. |
| **Game System** | The underlying system that provides backend services like saving, networking, and audio management. |

---

## Use Cases by Category

### 1. Session & Networking

| Use Case | Actor | Description |
|----------|-------|-------------|
| **Host Online Session** | Player | Creates a Steam lobby and starts a server using Mirror networking. Acts as the host-authoritative physics owner. *Includes: starting the server.* |
| **Join Online Session** | Player | Joins an existing game session via Steam friend invite or lobby browser. Connects through Steam Datagram Relay. |
| **Play Solo Mode** | Player | Loads the hub world without any networking, for single-player exploration and mini-games. |
| **Configure Settings** | Player | Adjusts game settings including audio volume, graphics options, and other preferences. |

### 2. Hub World

| Use Case | Actor | Description |
|----------|-------|-------------|
| **Explore Hub World** | Player | Walks around the 2.5D Ducki hub world using a third-person follow camera. *Includes: movement and camera control.* |
| **Manage Inventory** | Player | Collects items from the world, equips accessories, and drops items back. 15-slot inventory system. |
| **Enter / Exit Rooms** | Player | Teleports between rooms and mini-game scenes via teleport doors and mini-game entrances. |

### 3. Customization & Progression

| Use Case | Actor | Description |
|----------|-------|-------------|
| **Customize Character** | Player | Changes character appearance through the wardrobe system — selects skins (Duck, Ari, Daru, Host variants) and equips accessories (hats, glasses, etc.). *Includes: skin selection and accessory equipping.* |
| **Buy Cosmetics** | Player | Purchases cosmetic items from NPC-run shops using in-game coins earned through mini-games. *«extends» Customize Character* |
| **Earn Currency** | Player | Earns coins as rewards for playing mini-games (Claw Machine, Chess vs AI, Kraken's Kitchen). |

### 4. Mini-Games

| Use Case | Actor | Description |
|----------|-------|-------------|
| **Play Claw Machine** | Player | Operates the arcade claw machine in the hub world to win plushy prizes and coins. Supports multiplayer cooperative control. |
| **Play Chess** | Player | Plays chess in the hub world environment. Full chess engine integration with networked multiplayer validation. |
| — vs AI Mode | Player | *«extends» Play Chess.* Plays against the AI opponent and earns coins as reward. |
| — Online PvP Mode | Player | *«extends» Play Chess.* Plays against another human player online. No coin rewards per design. |
| **Kraken's Kitchen** | Player | Flagship cooperative mini-game combining Overcooked-style cooking with a Kraken boss defense. *Includes: cooking mechanics and boss defense (cannons, dodging AOE attacks).* |

### 5. NPC Interactions

| Use Case | Actor | Description |
|----------|-------|-------------|
| **Talk to NPC** | Player, NPC | Engages in branching dialogue trees with NPC characters. Dialogue choices can trigger actions like opening shops. *Includes: dialogue choice system.* |
| **Operate Shop** | NPC | NPC vendors run cosmetic shops where players can purchase skins and accessories with coins. |

### 6. System Services

| Use Case | Actor | Description |
|----------|-------|-------------|
| **Steam Cloud Save** | Game System | Automatically saves and loads player profile data (coins, cosmetics, inventory) to Steam Cloud for persistence across sessions. |
| **Network Synchronization** | Game System | Handles all multiplayer state sync via Mirror networking with FizzyFacepunch Steam transport. Server-authoritative physics on the host. |
| **Audio Management** | Game System | Global audio manager that handles sound effects, background music, and volume control across all scenes. |

---

## Relationship Types

| Relationship | Notation | Meaning |
|--------------|----------|---------|
| **Association** | Solid line | Connects an actor to a use case they perform. |
| **«include»** | Dashed gray arrow with arrowhead pointing to the included use case | A base use case always includes another use case's behavior. The included use case is mandatory. |
| **«extend»** | Dashed indigo arrow with arrowhead pointing to the base use case | An extending use case optionally adds behavior to a base use case under certain conditions. |

---

## Color Coding

- **Indigo (primary):** Core / flagship use cases of the Treibn system
- **Teal (secondary):** NPC-related use cases
- **Gray:** Standard use cases
