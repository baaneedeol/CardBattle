# AI-Enhanced Mixed Reality Card Battle

A mixed-reality card battle game developed in Unity for the **Meta Quest 3**. Players use physical playing cards as game inputs while competing against a rule-based AI opponent in a shared physical and virtual tabletop environment.

**Developed by:** Baanee Singh and Angel Gallegos  
**Course:** CSCI 5629 – AI-Enabled Mixed Reality  
**University:** University of Minnesota

**Repository:** https://github.com/baaneedeol/CardBattle

---

## 1. Project Overview

Card Battle combines physical playing cards with virtual game elements. The player presents a physical card to the Quest headset's camera. The application recognizes its rank and suit, determines the corresponding ability, updates the game state, and displays the result through the mixed-reality interface.

The player competes against an AI opponent that selects cards using a rule-based decision system.

### Main Features

- Mixed-reality tabletop gameplay using Meta Quest 3 passthrough.
- Physical playing-card recognition.
- Virtual health indicators and turn information.
- Four card abilities based on suit.
- Rank-based ability strength.
- Rule-based AI opponent.
- Visual effects for attacks, healing, draining, and shielding.
- Match completion and outcome display.

---

## 2. Requirements

### Hardware

- Meta Quest 3 headset.
- Physical playing cards containing the supported ranks and suits.
- Windows or macOS computer capable of running Unity 6.
- USB-C cable for connecting the headset during development and deployment.

### Software

| Software / Package | Version |
|---|---|
| Unity Editor | 6000.3.24f1 |
| Meta XR SDK All-in-One | 207.0.1 |
| Unity OpenXR Plugin | 1.18.0 |
| Universal Render Pipeline | 17.3.0 |
| Unity Input System | 1.20.0 |
| Unity UI (uGUI) | 2.0.0 |

The package dependencies are specified in `Packages/manifest.json`. Unity Package Manager should install the project's declared dependencies when the project is opened.

### Unity Installation

Install Unity Hub and Unity Editor version **6000.3.24f1**.

When installing Unity, include the following modules:

- Android Build Support
- Android SDK & NDK Tools
- OpenJDK

These modules are required for building and deploying the application to a Meta Quest headset.

---

## 3. Downloading the Project

Clone the repository:

```bash
git clone https://github.com/baaneedeol/CardBattle.git
```

Navigate into the project directory:

```bash
cd CardBattle
```

Alternatively, download the repository as a ZIP file from GitHub and extract it.

**Important:** Open the `CardBattle` project root in Unity Hub. Do not open the `Assets` folder by itself.

---

## 4. Opening the Project in Unity

1. Open Unity Hub.
2. Select **Add** or **Add project from disk**.
3. Navigate to the cloned `CardBattle` directory.
4. Select the project folder.
5. Open the project using Unity Editor `6000.3.24f1`.
6. Allow Unity to import the assets and resolve packages.

The first project launch may take several minutes while Unity imports assets and compiles scripts.

If Unity Package Manager prompts you to resolve or install dependencies, allow it to finish before entering Play Mode.

### Verify the Project Setup

After the project opens:

1. Wait for asset importing and script compilation to finish.
2. Check the Console window for compilation errors.
3. Open the project's configured gameplay scene from the `Assets` directory.
4. Confirm that the scene contains the required game objects, scripts, cameras, and mixed-reality components.
5. Check the Build Profiles / Build Settings and confirm that the intended gameplay scene is included.

Use the scene configured by the project developers. The repository's scene names and startup configuration should be checked in Unity rather than assumed.

---

## 5. Meta Quest 3 Setup

The application is designed to run on Meta Quest 3.

### Enable Developer Mode

1. Enable Developer Mode for the Quest headset through the Meta Quest developer setup.
2. Connect the headset to the development computer using USB-C.
3. Put on the headset and accept the USB debugging prompt if it appears.
4. Confirm that Unity can detect the headset as an Android deployment target.

### Configure XR

The project uses the Meta XR SDK and Unity OpenXR.

In Unity:

1. Open **Edit → Project Settings**.
2. Review the XR Plug-in Management settings.
3. Confirm that the Android platform uses the project's intended OpenXR configuration.
4. Confirm that the Meta Quest support settings are enabled.
5. If available, open the Meta XR Project Setup Tool and review its recommended configuration checks.

Avoid replacing the project's existing XR configuration with a new template unless necessary. The project already contains its own XR-related settings and package dependencies.

### Camera Permission

Card recognition requires access to the headset camera.

When launching the application, grant the requested camera permission if prompted. Without camera access, the application may not be able to recognize physical playing cards.

If the permission prompt does not appear or recognition does not work, check the application's Android permissions and the Meta Quest camera-access configuration.

---

## 6. Building and Running on Meta Quest 3

1. Connect the Quest 3 to the development computer.
2. Open the project in Unity.
3. Open **File → Build Profiles** (or the corresponding Build Settings interface).
4. Select the Android platform.
5. Confirm that the intended gameplay scene is included in the build.
6. Confirm that the Android build target and XR settings are configured for Meta Quest.
7. Select the connected Quest headset as the deployment device, if it is listed.
8. Build and Run.

Unity will compile the project and install the application on the headset.

If the headset is not detected, verify the USB connection, Developer Mode, and USB debugging authorization.

**Note:** The project should be opened and tested in the specified Unity version before making changes to graphics, XR, or Android settings.

---

## 7. Starting a Game

Once the application launches:

1. Enter the mixed-reality environment.
2. Follow the on-screen instructions to establish the tabletop play area.
3. Use the start interface to begin a match.
4. Follow the card-scanning instructions to register the player's starting hand.
5. Present supported physical cards to the headset camera during the player's turns.
6. Wait for the application to recognize the card and apply its ability.
7. The AI opponent then selects and plays a card.
8. Continue until the match ends and the result is displayed.

The game uses a starting hand of eight cards. The played cards are removed from the available hand; cards are not replaced.

### Supported Cards

The game uses 16 supported cards:

- Ranks: 2, 4, 6, and 8.
- Suits: Spades, Hearts, Diamonds, and Clubs.

A card's suit determines its ability, while its rank determines the strength of that ability.

| Suit | Ability | Effect |
|---|---|---|
| ♠ Spades | Attack | Deals damage to the opponent. |
| ♥ Hearts | Heal | Restores the player's health, up to 20 HP. |
| ♦ Diamonds | Drain | Damages the opponent and restores the player's health. |
| ♣ Clubs | Shield | Absorbs incoming damage. |

### Game Rules

- Both the player and AI begin with 20 HP.
- Health cannot exceed 20 HP.
- Shield strength is capped at 8 points.
- A shield absorbs incoming damage before health is reduced.
- A shield remains active until it absorbs damage or its owner's next turn.
- Each played card is removed from the available hand.
- The match ends when the game reaches its terminal condition.

---

## 8. Controller Controls

The project includes the following controller mappings:

| Controller Input | Action |
|---|---|
| Right Controller – A | Start game |
| Right Controller – B | Run simulation |
| Right Controller – Right Stick | Restart |
| Right Controller – Trigger | Exit |
| Left Controller – X | Show ability legend |
| Left Controller – Y | Show button legend |

Follow the in-game interface for additional interaction instructions.

---

## 9. AI Opponent

The opponent uses a rule-based decision system. It considers its current health, the player's health, available cards, card strengths, and recent player actions.

Its decision priorities include:

1. Play a winning move when one is available.
2. Heal when health is low and a healing card is available.
3. Use a shield when health is low and healing is unavailable.
4. Use drain when it can restore health while damaging the player.
5. Prioritize attacks when the player is close to defeat.
6. Respond to repeated player attacks or healing.
7. Select another useful action when no higher-priority action applies.

The AI generally selects the highest-ranked card among cards that satisfy the same priority.

---

## 10. Project Structure

The repository follows the standard Unity project layout:

```text
CardBattle/
├── Assets/
│   ├── Scripts and game logic
│   ├── Scenes
│   ├── Materials and prefabs
│   ├── UI and visual assets
│   └── Other project resources
│
├── Packages/
│   └── manifest.json
│
├── ProjectSettings/
│   └── Unity project configuration
│
├── .gitignore
└── README.md
```

The `Assets` directory contains the Unity project content, including gameplay scripts and resources. `Packages/manifest.json` declares the Unity package dependencies, while `ProjectSettings` contains project-level configuration.

---

## 11. Development Notes

This project was developed as a course project for CSCI 5629 at the University of Minnesota.

The application combines:

- Unity and C# for game development.
- Meta XR SDK for mixed-reality functionality.
- OpenXR for XR integration.
- Physical card recognition for player input.
- Rule-based AI for opponent decisions.
- Unity UI and visual effects for gameplay feedback.

For questions about the project or its implementation, please refer to the source code and project documentation in this repository.

---

## 12. Team

**Baanee Singh**  
**Angel Gallegos**

University of Minnesota  
CSCI 5629 – AI-Enabled Mixed Reality

---

## 13. License and Assets

This repository is provided for academic and demonstration purposes.

Third-party assets and packages remain subject to their respective licenses and terms of use. Refer to the original asset sources and package documentation for applicable usage restrictions.
