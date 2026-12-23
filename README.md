# The Hollow Tower

A dark fantasy roguelite where a witch locked in a cursed prison tower fights her way to the top by mixing her own spells, while an old prisoner, Morgana the Scribe, remembers every run and talks back when you type to her.

## Team
| Name | Student No | GitHub | Role |
|------|------------|--------|------|
| Tala Alsayed | 2404040036 | [talawy7](https://github.com/talawy7) | Game design, programming, level design (Cell, Floors 1, 3, 4, Boss), UI art, Unity integration |
| Kerem Yaşar | 230404019 | [KeremYasar-DotKent](https://github.com/KeremYasar-DotKent) | Sound design (all sound effects, music and the Warden's voice), audio integration in Unity, Floor 2 and Tutorial level design |

Repository: https://github.com/talawy7/GDSHollowTower · Engine: Unity 6 (6000.6.11f1), URP

Gameplay video (2:54): [Docs/Turtles_Gameplay_Video.mp4](Docs/Turtles_Gameplay_Video.mp4)

## Quick start (from a clean Windows PC)
1. Download `Turtles_Final_Build.zip` and unzip it anywhere (for example the Desktop). Unity does not need to be installed.
2. **For Morgana's AI (optional):** put the file `morgana_key.txt` in the same folder as `HollowTower.exe`. For grading, this file is only in our private Uzem upload. Without it, the whole game still plays from start to end; Morgana then answers with her written lines.
3. Double-click `HollowTower.exe`.
4. In the main menu press **New Game**. The tutorial floor teaches the controls; then you start in the Cell next to Morgana.
5. Esc opens the pause menu (Resume, Settings, Main Menu, Give Up, Quit).

## The AI feature: talking to Morgana
- **What it does:** in the Cell, press F next to Morgana and type anything in the box "Say something to Morgana... (Enter)". She answers in character, using her memory of your runs (deaths, killers, spells, best floor). Being friendly raises her trust, being rude lowers it, and asking for help can earn a boon for the next run (for example less damage from the enemy that kills you most).
- **Local or cloud:** cloud. Google Gemini API, model `gemini-3.5-flash-lite`, called from `Assets/Scripts/Scribe/MorganaLLM.cs` with UnityWebRequest (async; "Morgana is writing..." shows while it waits).
- **The model proposes, the code decides:** the reply must be 2–240 characters with no code, links or "as an AI"; the intent must be friendly, rude, help or other; a boon can only come from our list, once per run and never after a rude message.
- **Fallback:** no key file, no internet, a 15 s timeout or a bad answer → Morgana says one of her written lines. The game never needs the model.
- **Measured:** 4.1–7.6 s per reply in our test (3 calls, 22 Dec). Cost per play session on Gemini's free tier: €0.
- **How to set it up:**
  1. Create a key at https://aistudio.google.com ("Get API key" → "Create API key").
  2. Make a text file `morgana_key.txt` whose first line is the key and nothing else.
  3. In the Unity editor, put it in the project folder (next to `Assets`). In a build, put it next to `HollowTower.exe`.
  4. Optional: a second line names another Gemini model.
  5. Never commit the key: `.gitignore` already ignores `morgana_key.txt`.
- **Test in the editor:** menu **Hollow Tower → Debug → Test Morgana AI** sends three test lines and writes the replies and times to the Console.

## Unity version and packages
- Unity **6000.6.11f1**, Universal Render Pipeline (URP 17.6.0)
- Input System 1.20.1, AI Navigation 2.0.16 (NavMesh), Timeline 6.6.0, uGUI 2.6.0, Shader Graph 17.6.0, Post Processing 3.5.4
- Asset packs: see section 8 (Credits & Licences)

## Known bugs
- No known crashes or soft-locks on the normal path through the game.
- Morgana's AI replies take 4–8 seconds, and need internet and the key file; otherwise she uses her written lines.
- One floor tile on Floor 4 (`Floor_04 (45)`) has a negative-scale BoxCollider; Unity logs a warning about it, but it does not affect play.

## 1. Concept
You play a witch who was locked in the Hollow Tower, a gothic prison for people who used forbidden magic. You climb it floor by floor: on each floor waves of skeleton enemies attack, and you fight with spells you build yourself from an element (Fire, Ice, Lightning) and a delivery style (Projectile, Orb, Nova). After each floor you pick a reward, and at the top you fight the Warden, the tower's jailer. When you die you wake up in your cell next to the Scribe, who remembers how you died and changes what she says. The goal is to beat the Warden and escape.

## 2. Genre & Mood
**Genre:** top-down action roguelite (dark fantasy).
**Mood:** dark, cold and lonely between fights; tense and powerful during fights. The world is grey stone, chains and mist; only the spells are bright. We want the player to feel trapped at first, then stronger with every floor.

## 3. Core Loop
Wake up in the Cell → talk to the Scribe, buy upgrades with Soul Ink → step into the light to start a run → clear 3 waves of enemies on a floor → pick 1 of 3 rewards → read the book to climb to the next floor → … → fight the Warden → escape, or die and start again from the Cell (keeping Soul Ink upgrades).

## 4. Controls
| Key | Action |
|-----|--------|
| WASD | Move |
| Mouse | Aim |
| Left mouse button | Normal spell attack |
| Mouse wheel | Switch between your 3 element slots |
| E (hold E + wheel to choose) | Cast the delivery style: Projectile, Orb or Nova |
| Q (hold Q + wheel to choose) | Big skill: Chain Reaction or Fusion Strike (charges up as you deal damage) |
| Space | Dodge |
| F | Talk / interact / read the exit book |
| Tab | Soul Altar (upgrades, in the Cell) |
| Esc | Pause |

## 5. Scope
- **Size:** the Cell (hub), a tutorial room, 4 floors with 3 enemy waves each, and the boss floor. One full run takes about 20–30 minutes.
- **Content:** 3 elements × 3 delivery styles, 2 big skills, 3 element reactions, 6 skeleton enemy types plus elites, 1 boss with 2 phases, 12 rewards, 15 permanent upgrades, and the Scribe NPC with about 460 lines.
- **Not in the game:** multiplayer, controller support, an open world, random level generation, more than one boss, a full story campaign, and spoken dialogue for the Scribe.

## 6. Audio Vision
- **What the world sounds like:** a cold stone prison. In the Cell it is almost silent: a low drone, dripping water, chains, crackling torches and the Scribe's quill scratching. Each floor has its own fight music (tribal drums, a ghostly choir, war drums, dark industrial), and the Warden has a big orchestral boss theme with an organ and choir. Sounds are dry and close so that fights stay readable.
- **The 3 most important sounds, and why:**
  1. **Spell casts and hits** (Fire crackle, Ice crack, Lightning zap): the player casts all the time, and each element must sound different so you know what you cast and that it hit.
  2. **Attack warnings** (`SFX_Telegraph_Warning`, the skeletons' special-attack sounds and the Warden's beam charge): they tell you to dodge, even when the attack is off-screen or behind other enemies.
  3. **The Warden's voice**: he speaks in the cutscene and shouts during the fight, which tells the story and also warns which attack is coming ("Burn." before a fire slam, "Hide, little witch." before the beam).
- **How sound helps the player play (things you understand only by listening):**
  - Which enemy is attacking and with what: every skeleton type and every special attack has its own sound.
  - That the Warden teleported behind you, or is charging his beam.
  - That your E or Q skill is ready again (`SFX_Skill_Ready`, `SFX_Q_Charged`), so you don't need to look at the HUD.
  - That a reaction worked (Shatter, Overload, Charged Freeze each have their own sound).
  - Where a Soul Heart (health pickup) is, by its heartbeat loop in 3D.
  - That a new wave is starting or the floor is cleared.
- **Mixer and 3D:** every sound goes through one Audio Mixer (`Assets/Resources/Audio/HollowTowerMixer.mixer`) with the groups Music, SFX, Ambience, UI and Voice. Sounds in the world (enemies, spells, torches, footsteps) are 3D: they come from the left or right and get quieter with distance. Music, UI and the Warden's speech are 2D.

## 7. Sound List
Updated as we work. All files are in `Assets/Audio` and registered in `Assets/Resources/Audio/SoundLibrary.asset`; the exact prompts for every AI sound are kept in `Docs/SoundPrompts.txt`.
Note: the floor music, skeleton, Warden and voice sounds were added on 14 Dec.

| # | Sound | Category | Trigger | Where / When | Source | Why | Status |
|---|---|---|---|---|---|---|---|
| 1 | `Music_Boss_Warden` | Music | Game state | Boss fight with the Warden | AI – Suno, prompt: "Epic dark fantasy boss battle, 140 BPM. Pipe organ, full orchestra, pounding taiko and war drums, a big choir chanting in Latin-sounding syllables, a fast string ostinato, brass stabs. Menacing and huge. Halfway through it gets more intense (for phase 2). Seamless loop." | Big boss theme; tells you this is the final fight | Implemented |
| 2 | `Music_Floor1_GoblinWarrens` | Music | Enter area | Floor 1 | AI – Stable Audio, prompt: "Dark fantasy combat music, tribal hand drums, low brass stabs, gritty plucked strings, mischievous and frantic, 120 BPM" | Fight music; tells you combat has started | Implemented |
| 3 | `Music_Floor2_HauntedCells` | Music | Enter area | Floor 2 | AI – Stable Audio, prompt: "Eerie dark fantasy combat music, wordless ghostly choir, detuned music box, tense tremolo strings, heavy reverb, 100 BPM" | Eerie music for the haunted floor | Implemented |
| 4 | `Music_Floor3_KnightsHall` | Music | Enter area | Floor 3 | AI – Stable Audio, prompt: "Dark fantasy battle music, slow heavy war drums, deep cello and double bass ostinato, low brass swells, dark male choir, ominous and powerful, cinematic orchestral, instrumental, 95 BPM" | War drums for the knights' floor | Implemented |
| 5 | `Music_Floor4_TortureChambers` | Music | Enter area | Floor 4 | AI – Stable Audio, prompt: "Dark fantasy ambient music, glassy bell tones, soft harp arpeggios, deep atmospheric pad, low strings, ethereal wordless female choir, slow tribal drums, mysterious, magical, eerie and beautiful, instrumental, 85 BPM" | Darkest floor music before the boss | Implemented |
| 6 | `Music_MainMenu` | Music | Game state | Main menu | AI – Stable Audio, prompt: "Dark fantasy main menu theme, slow haunting piano and solo cello, distant wordless female choir, soft strings, mysterious and melancholic, 70 BPM" | Sets the dark, sad mood before you play | Implemented |
| 7 | `Music_Tutorial` | Music | Enter area | Tutorial (the Scribe's memory) | AI – Stable Audio, prompt: "Calm mystical underscore, harp arpeggios, soft airy pads, gentle bells, like a faded memory, peaceful but strange, 80 BPM" | Calm and dreamy, so the training feels like a memory | Implemented |
| 8 | `Music_Cell_Ambience` | Ambience | Enter area | The Cell (starting room) | AI – Stable Audio, prompt: "Dark dungeon ambience, low droning pad, distant dripping water, faint wind through stone corridors, very quiet, no melody, no drums" | Quiet prison drone; tells you this is the safe room | Implemented |
| 9 | `SFX_Chains` | Ambience | Distance (3D) | Hanging chains | AI – ElevenLabs Sound Effects, our starting prompt (reworded a little in the tool): "Hanging chains rattling in a dungeon, eerie" | Prison feeling | Implemented |
| 10 | `SFX_Torch_Loop` | Ambience | Distance (3D) | Near wall torches | AI – ElevenLabs (made by Tala) | Crackling fire; you can hear where the torches are | Implemented |
| 11 | `SFX_Water_Drip` | Ambience | Distance (3D) | Random drips in the dungeon | AI – ElevenLabs Sound Effects, prompt: "Single water drop falling into a small puddle, short and close, light natural echo, game sound effect" | Wet, cold prison feeling | Implemented |
| 12 | `SFX_Door_Slam` | Foley | Game state | Cell door closes | AI – ElevenLabs Sound Effects, prompt: "Heavy iron cell door slamming shut, loud metallic bang, short tail, close, clean game sound effect" | Prison feeling | Implemented |
| 13 | `SFX_Footstep_Stone` | Foley | Movement (animation event) | Player walking | AI – ElevenLabs Sound Effects, prompt: "Single soft footstep of a light leather boot on damp stone floor in a dungeon, close, dry, no reverb tail" | Feeling of walking on stone | Implemented |
| 14 | `SFX_Knight_Step` | Foley | Distance (3D) | Old knight enemy (not used on floors now): step | AI – ElevenLabs Sound Effects, prompt: "Single heavy armoured footstep, metal plates clanking, dry close-miked foley, clean studio recording, game sound effect" | Tells you what the enemy is doing | Implemented |
| 15 | `SFX_Lock_Turn` | Foley | Game state | Lock turning | AI – ElevenLabs Sound Effects, prompt: "Old iron key turning in a heavy lock, mechanical click, dry close-miked foley, clean game sound effect" | Prison feeling | Implemented |
| 16 | `SFX_Player_GetUp` | Foley | Game state | Player wakes up in the Cell | AI – ElevenLabs Sound Effects, prompt: "Someone slowly getting up from a cold stone floor, cloth rustle, tired breath, a chain clinks" | Shows the run starts again | Implemented |
| 17 | `SFX_Scribe_PageTurn` | Foley | Game state | The Scribe turns a page while talking | AI – ElevenLabs Sound Effects, prompt: "Old book page turning, dry parchment rustle, close-miked foley, clean studio recording" | Makes her feel alive | Implemented |
| 18 | `SFX_Scribe_Quill_Loop` | Foley | Distance (3D) | The Scribe writing in the Cell | AI – ElevenLabs Sound Effects, prompt: "Quill pen scratching on parchment, steady writing, dry close-miked foley, clean studio recording, seamless loop" | You hear where the Scribe is before you see her | Implemented |
| 19 | `SFX_Skeleton_Step` | Foley | Movement (animation event) | Skeleton walking | AI – ElevenLabs Sound Effects, prompt: "Single footstep of a walking skeleton on a stone floor: a dry bony click with a light rattle of loose bones. Short and close, 0.4 seconds" | You hear enemies around you | Implemented |
| 20 | `SFX_Arrow_Impact` | SFX | Collision | Arrow hits the ground or the player | AI – ElevenLabs Sound Effects, prompt: "Arrow thudding into stone and wood, a short sharp impact, 0.4 seconds" | Tells you where arrows land | Implemented |
| 21 | `SFX_Dodge` | SFX | Key press (Space) | Player dodges | Own recording – Kerem Yaşar (recorded at home; trimmed and cleaned) | Confirms the dodge happened | Implemented |
| 22 | `SFX_Elite_Spawn` | SFX | Game state | An elite enemy spawns | AI – ElevenLabs Sound Effects, prompt: "Deep ominous horn blast and a low monster growl, a powerful enemy appears, clean game sound effect" | Warns of a stronger enemy | Implemented |
| 23 | `SFX_Enemy_Frozen` | SFX | Collision | Enemy is frozen by Ice | AI – ElevenLabs Sound Effects, prompt: "Creature frozen solid, crunching ice forming quickly, dry close-miked, clean game sound effect" | Confirms the freeze worked | Implemented |
| 24 | `SFX_Enemy_Stunned` | SFX | Collision | Enemy is stunned | AI – ElevenLabs Sound Effects, our starting prompt (reworded a little in the tool): "Electric stun buzz with small sparks" | Confirms the stun worked | Implemented |
| 25 | `SFX_ExitBook_Read` | SFX | Key press (F) | Reading the exit book | AI – ElevenLabs Sound Effects, prompt: "Pages of a heavy old book flipping quickly, then a strong magical whoosh sweeping upward and fading away" | Confirms you climb to the next floor | Implemented |
| 26 | `SFX_ExitBook_Rise` | SFX | Game state | The exit book rises from the floor | AI – ElevenLabs Sound Effects, prompt: "Heavy stone lectern grinding slowly up out of a stone floor with a low rumble, then a soft magical glow humming to life with a gentle shimmer" | Draws you to the exit | Implemented |
| 27 | `SFX_Exit_Open` | SFX | Game state | Floor cleared, exit opens | AI – ElevenLabs Sound Effects, prompt: "Heavy stone door grinding open with a humming magical glow, close, clean game sound effect" | Tells you the way out is open | Implemented |
| 28 | `SFX_Fire_Cast` | SFX | Key press (LMB/E) | Casting a Fire spell | AI – ElevenLabs Sound Effects, prompt: "Short burst of fire igniting from a hand, quick flame whoosh, fantasy spell" | Each element sounds different, so you know what you cast | Implemented |
| 29 | `SFX_Fire_Impact` | SFX | Collision | Fire spell hits | AI – ElevenLabs Sound Effects, prompt: "Fireball bursting against stone, fiery explosion and crackle, short" | Confirms the hit | Implemented |
| 30 | `SFX_Fire_Projectile_Loop` | SFX | Distance (3D) | Fire projectile flying | AI – ElevenLabs Sound Effects, prompt: "Small fireball flying through the air, steady crackling flame roar, seamless loop" | You can follow your shot by ear | Implemented |
| 31 | `SFX_Ghost_Attack` | SFX | Collision | Ghost (not used on floors now): attack | AI – ElevenLabs Sound Effects, prompt: "Ghostly shriek lunging forward, eerie whoosh, short, clean isolated game sound effect" | Tells you what the enemy is doing | Implemented |
| 32 | `SFX_Ghost_Death` | SFX | Game state | Ghost (not used on floors now): death | AI – ElevenLabs Sound Effects, prompt: "Ghost dissolving into the air, fading whisper and soft wind, clean isolated game sound effect" | Tells you what the enemy is doing | Implemented |
| 33 | `SFX_Ghost_Hurt` | SFX | Collision | Ghost (not used on floors now): hurt | Internet – Freesound (CC0): [link](https://freesound.org/) | Tells you what the enemy is doing | Implemented |
| 34 | `SFX_Ghost_Idle_Loop` | SFX | Distance (3D) | Ghost (not used on floors now): idle | AI – ElevenLabs Sound Effects, prompt: "Faint ghostly moaning, quiet and eerie, steady, clean isolated game sound effect, seamless loop" | Tells you what the enemy is doing | Implemented |
| 35 | `SFX_Goblin_Alert` | SFX | Game state | Goblins (tutorial only now): alert | AI – ElevenLabs Sound Effects, prompt: "Goblin cackling, it has spotted someone, mischievous, dry close-miked, clean creature game sound effect" | Tells you what the enemy is doing | Implemented |
| 36 | `SFX_Goblin_Attack` | SFX | Collision | Goblins (tutorial only now): attack | AI – ElevenLabs Sound Effects, prompt: "Small goblin snarling while swinging a crude blade, quick whoosh, dry close-miked, clean creature game sound effect" | Tells you what the enemy is doing | Implemented |
| 37 | `SFX_Goblin_Death` | SFX | Game state | Goblins (tutorial only now): death | AI – ElevenLabs Sound Effects, prompt: "Goblin dying screech, then a small body thud, dry close-miked, clean creature game sound effect" | Tells you what the enemy is doing | Implemented |
| 38 | `SFX_Goblin_Hurt` | SFX | Collision | Goblins (tutorial only now): hurt | AI – ElevenLabs Sound Effects, prompt: "Small goblin squealing in pain, short high-pitched yelp, dry close-miked, clean creature game sound effect" | Tells you what the enemy is doing | Implemented |
| 39 | `SFX_Ice_Cast` | SFX | Key press (LMB/E) | Casting a Ice spell | Internet – Freesound (CC0): [link](https://freesound.org/), [link](https://freesound.org/) – mixed by us | Each element sounds different, so you know what you cast | Implemented |
| 40 | `SFX_Ice_Impact` | SFX | Collision | Ice spell hits | Internet – Freesound (CC0): [link](https://freesound.org/) | Confirms the hit | Implemented |
| 41 | `SFX_Ice_Projectile_Loop` | SFX | Distance (3D) | Ice projectile flying | Internet – Freesound (CC0): [link](https://freesound.org/) | You can follow your shot by ear | Implemented |
| 42 | `SFX_Knight_ArmorHit` | SFX | Collision | Old knight enemy (not used on floors now): armorhit | AI – ElevenLabs Sound Effects, prompt: "Magic hitting steel plate armour, sharp metallic clang, short, dry, clean game sound effect" | Tells you what the enemy is doing | Implemented |
| 43 | `SFX_Knight_Attack` | SFX | Collision | Old knight enemy (not used on floors now): attack | AI – ElevenLabs Sound Effects, prompt: "Heavy armoured knight swinging a large sword, metal whoosh and male grunt, dry close-miked, clean game sound effect" | Tells you what the enemy is doing | Implemented |
| 44 | `SFX_Knight_Death` | SFX | Game state | Old knight enemy (not used on floors now): death | AI – ElevenLabs Sound Effects, prompt: "Armoured knight collapsing, metal armour crashing to the ground, dry close-miked foley, clean game sound effect" | Tells you what the enemy is doing | Implemented |
| 45 | `SFX_Lightning_Cast` | SFX | Key press (LMB/E) | Casting a Lightning spell | AI – ElevenLabs Sound Effects, prompt: "Electric spell charging and releasing, sharp crackling zap, short and punchy, dry, clean isolated game sound effect" | Each element sounds different, so you know what you cast | Implemented |
| 46 | `SFX_Lightning_Impact` | SFX | Collision | Lightning spell hits | Internet – Freesound (CC0): [link](https://freesound.org/) | Confirms the hit | Implemented |
| 47 | `SFX_Lightning_Projectile_Loop` | SFX | Distance (3D) | Lightning projectile flying | AI – ElevenLabs Sound Effects, prompt: "Ball of lightning flying, steady buzzing electric hum with small crackles, clean isolated game sound effect, seamless loop" | You can follow your shot by ear | Implemented |
| 48 | `SFX_Nova_Explosion` | SFX | Collision | Nova explodes | AI – ElevenLabs Sound Effects, prompt: "Magic explosion, deep punchy boom with a ringing magical shimmer and light debris, clean close game sound effect" | Shows the blast area | Implemented |
| 49 | `SFX_Orb_Cast` | SFX | Key press (E) | Casting an Orb | AI – ElevenLabs Sound Effects, prompt: "Large glowing magic orb forming in the hands, deep humming swell, smooth, clean isolated game sound effect" | Big, slow sound for the big, slow spell | Implemented |
| 50 | `SFX_Player_BigHit` | SFX | Collision | Player takes a big hit | AI – ElevenLabs Sound Effects, prompt: "Heavy body blow, a woman gasps and staggers back, cloth and leather movement" | Warns that a big chunk of health is gone | Implemented |
| 51 | `SFX_Player_Death` | SFX | Game state | Player dies | AI – ElevenLabs Sound Effects, our starting prompt (reworded a little in the tool): "A woman's last exhausted gasp, then her body collapses onto a stone floor with a cloth rustle" | Clear end of the run | Implemented |
| 52 | `SFX_Q_ChainReaction` | SFX | Key press (Q) | Chain Reaction | Internet – Freesound (CC0): [link](https://freesound.org/), [link](https://freesound.org/) – mixed by us | Chains rattling = enemies pulled together | Implemented |
| 53 | `SFX_Q_FusionStrike` | SFX | Key press (Q) | Fusion Strike | AI – ElevenLabs Sound Effects, prompt: "Fire, ice and lightning merging into one huge magic bolt, roaring powerful launch, epic, clean close game sound effect" | Biggest spell, biggest sound | Implemented |
| 54 | `SFX_Reaction_ChargedFreeze` | SFX | Collision | Ice + Lightning reaction | AI – ElevenLabs Sound Effects, prompt: "Electric current freezing into ice, crackling zaps over crunching frost, dry close-miked, clean game sound effect" | Rewards combining elements; you hear the combo worked | Implemented |
| 55 | `SFX_Reaction_Overload` | SFX | Collision | Fire + Lightning reaction | AI – ElevenLabs Sound Effects, prompt: "Fire and electricity colliding, thunderous punchy boom with crackling sparks and a shockwave whoosh, clean game sound effect" | Rewards combining elements; you hear the combo worked | Implemented |
| 56 | `SFX_Reaction_Shatter` | SFX | Collision | Fire + Ice reaction | AI – ElevenLabs Sound Effects, prompt: "Big block of ice exploding into many pieces, glassy shatter with a short fiery hiss, punchy, clean close game sound effect" | Rewards combining elements; you hear the combo worked | Implemented |
| 57 | `SFX_RunStart_Light` | SFX | Enter area | Stepping into the light in the Cell | AI – ElevenLabs Sound Effects, prompt: "Pillar of magical light humming, then swelling bright as someone steps in, teleport, clean game sound effect" | Starts the run | Implemented |
| 58 | `SFX_Scribe_Appear` | SFX | Game state | The Scribe appears | AI – ElevenLabs Sound Effects, prompt: "Soft ghostly shimmer and paper rustle, a spirit appears, gentle, clean game sound effect" | Tells you she is here | Implemented |
| 59 | `SFX_Skeleton_Alert` | SFX | Distance (3D) | A skeleton spots the player | AI – ElevenLabs Sound Effects, prompt: "Undead skeleton hiss and dry bone rattle, a short raspy growl from a throat with no flesh, 1 second" | Combat feedback | Implemented |
| 60 | `SFX_Skeleton_Archer_Shoot` | SFX | Distance (3D) | Archer fires an arrow | AI – ElevenLabs Sound Effects, prompt: "Old wooden bow creak and twang, an arrow whooshing away, 0.8 seconds" | Each special attack has its own sound, so you can tell which one is coming without looking | Implemented |
| 61 | `SFX_Skeleton_Archer_Volley` | SFX | Distance (3D) | Archer fires a fan of arrows | AI – ElevenLabs Sound Effects, prompt: "Several bows released together, many arrows whistling through the air, 1.5 seconds" | Each special attack has its own sound, so you can tell which one is coming without looking | Implemented |
| 62 | `SFX_Skeleton_Attack` | SFX | Distance (3D) | Normal sword/axe swing | AI – ElevenLabs Sound Effects, prompt: "Heavy rusty sword whoosh with a bony grunt and rattling joints, 0.6 seconds" | Combat feedback | Implemented |
| 63 | `SFX_Skeleton_Brute_LeapChop` | SFX | Distance (3D) | Brute jumps and chops | AI – ElevenLabs Sound Effects, our starting prompt (reworded a little in the tool): "Big leap grunt, a whoosh, then a huge axe slamming into stone with debris, 1.5 seconds" | Each special attack has its own sound, so you can tell which one is coming without looking | Implemented |
| 64 | `SFX_Skeleton_Death` | SFX | Distance (3D) | Skeleton collapses | AI – ElevenLabs Sound Effects, prompt: "Skeleton collapsing into a pile of bones on stone, bones scattering and a skull rolling, a fading ghostly sigh, 2 seconds" | Combat feedback | Implemented |
| 65 | `SFX_Skeleton_Hurt` | SFX | Collision | Skeleton takes a hit | AI – ElevenLabs Sound Effects, prompt: "Bones cracking and clattering from a hit, a short pained rasp, 0.5 seconds" | Combat feedback | Implemented |
| 66 | `SFX_Skeleton_King_Summon` | SFX | Distance (3D) | King raises the dead | AI – ElevenLabs Sound Effects, prompt: "Deep commanding undead roar, the ground cracking open, bones assembling and rattling, 3 seconds" | Each special attack has its own sound, so you can tell which one is coming without looking | Implemented |
| 67 | `SFX_Skeleton_Knight_GroundSlam` | SFX | Distance (3D) | Knight slams the ground | AI – ElevenLabs Sound Effects, prompt: "Massive greatsword slam into a stone floor, a deep boom, cracking rock, a short rumble, 1.5 seconds" | Each special attack has its own sound, so you can tell which one is coming without looking | Implemented |
| 68 | `SFX_Skeleton_Knight_WarCry` | SFX | Distance (3D) | Knight powers up the others | AI – ElevenLabs Sound Effects, prompt: "Undead war cry, a hollow echoing roar from an armored skeleton, with an eerie magical shimmer, 2 seconds" | Each special attack has its own sound, so you can tell which one is coming without looking | Implemented |
| 69 | `SFX_Skeleton_Mage_BoneRain` | SFX | Distance (3D) | Mage calls bone rain | AI – ElevenLabs Sound Effects, prompt: "Ghostly chant rising, then bones and shards falling from above and clattering on stone, 2.5 seconds" | Each special attack has its own sound, so you can tell which one is coming without looking | Implemented |
| 70 | `SFX_Skeleton_Mage_Cast` | SFX | Distance (3D) | Mage casts a bolt | AI – ElevenLabs Sound Effects, prompt: "Dark necromantic spell charge, a crackling purple energy whoosh, 1 second" | Each special attack has its own sound, so you can tell which one is coming without looking | Implemented |
| 71 | `SFX_Skeleton_Warrior_ShieldCharge` | SFX | Distance (3D) | Warrior charges with his shield | AI – ElevenLabs Sound Effects, prompt: "Running armored charge, a metal shield scraping, a heavy shield bash impact, 1.5 seconds" | Each special attack has its own sound, so you can tell which one is coming without looking | Implemented |
| 72 | `SFX_SoulHeart_Appear` | SFX | Game state | A Soul Heart (health pickup) appears in the boss fight | AI – ElevenLabs Sound Effects, prompt: "Soft magical appearance: one deep warm heartbeat thump followed by a gentle shimmering chime ringing out softly. Warm and calm" | Tells you healing is available | Implemented |
| 73 | `SFX_SoulHeart_Loop` | SFX | Distance (3D) | While a Soul Heart floats | AI – ElevenLabs Sound Effects, prompt: "Slow gentle heartbeat, one soft double beat, over a faint warm glowing hum. Calm, magical, steady, seamless loop" | You can find it by its heartbeat | Implemented |
| 74 | `SFX_SoulHeart_Pickup` | SFX | Collision | Picking up a Soul Heart | AI – ElevenLabs Sound Effects, prompt: "Warm healing spell: a soft heartbeat thump and a rising swell of bright sparkling chimes. Satisfying and warm, dark fantasy" | Confirms you healed | Implemented |
| 75 | `SFX_Telegraph_Warning` | SFX | Game state | Red warning circle before a big attack | AI – ElevenLabs Sound Effects, prompt: "One deep heavy war drum hit, low and dull, with a short tense rumble after it. 0.6 seconds" | Tells you to dodge, even off-screen | Implemented |
| 76 | `SFX_Warden_Arrive` | SFX | Game state | Boss: The Warden lands | AI – ElevenLabs Sound Effects, prompt: "A heavy armored giant drops from above and lands hard on a stone floor: one massive low boom, stone cracking under the impact, then iron chains clattering down and settling. Dry, close, cinematic, dark fantasy" | Boss feedback; each attack sounds different | Implemented |
| 77 | `SFX_Warden_Beam_Charge` | SFX | Game state | Boss: His beam charges | AI – ElevenLabs Sound Effects, prompt: "Magical energy charging up: a low hum rising in pitch into a tense high whine, growing louder and stronger, ending abruptly at its peak. Ominous, dark fantasy" | Warns you to hide behind a pillar | Implemented |
| 78 | `SFX_Warden_Beam_Loop` | SFX | Distance (3D) | Boss: While the beam sweeps | AI – ElevenLabs Sound Effects, prompt: "Loud continuous sizzling, like a red-hot iron pressed onto wet stone, a strong steady hiss with soft crackles and a low rumble underneath. Constant, seamless loop, 3 seconds" | Boss feedback; each attack sounds different | Implemented |
| 79 | `SFX_Warden_Bolt_Cast` | SFX | Game state | Boss: He throws bolts | AI – ElevenLabs Sound Effects, prompt: "Short magic bolt thrown from a hand: a quick charged zap and a fast whoosh flying away. Tight and punchy" | Boss feedback; each attack sounds different | Implemented |
| 80 | `SFX_Warden_Death` | SFX | Game state | Boss: He dies | AI – ElevenLabs Sound Effects, prompt: "Giant boss dying: a long agonized roar that cracks and breaks apart, bursts of magic exploding, heavy iron chains crashing onto a stone floor, a final deep boom, then silence" | Boss feedback; each attack sounds different | Implemented |
| 81 | `SFX_Warden_Float_Loop` | SFX | Distance (3D) | Boss: While he floats | AI – ElevenLabs Sound Effects, prompt: "Deep dark rumbling hum, like a huge cursed object floating in a stone hall. Low, smooth, steady, seamless loop, 4 seconds" | You always hear where he is | Implemented |
| 82 | `SFX_Warden_Hurt` | SFX | Game state | Boss: He takes a big hit | AI – ElevenLabs Sound Effects, prompt: "Short deep angry grunt of pain from a huge powerful man, with a quick rattle of iron chains. Close and dry" | Boss feedback; each attack sounds different | Implemented |
| 83 | `SFX_Warden_Ink_Rise` | SFX | Game state | Boss: Ink floods the floor | AI – ElevenLabs Sound Effects, prompt: "Thick black liquid bubbling up through cracks in a stone floor and spreading out: slow heavy gurgling bubbles and wet sticky sloshing over a low ominous rumble" | Warns you to find a safe circle | Implemented |
| 84 | `SFX_Warden_Pillar_Rise` | SFX | Game state | Boss: Cover pillars rise | AI – ElevenLabs Sound Effects, prompt: "Huge stone pillar grinding up out of a stone floor: heavy rough stone scraping, a low rumble, pebbles and dust falling, ending with a solid thud as it stops" | Boss feedback; each attack sounds different | Implemented |
| 85 | `SFX_Warden_Roar` | SFX | Game state | Boss: Phase 2 starts | AI – ElevenLabs Sound Effects, prompt: "Furious deep roar of a giant monstrous jailer, raw and powerful, echoing in a large stone hall, ending in a low rumbling boom. Terrifying dark fantasy boss" | Tells you the fight just got harder | Implemented |
| 86 | `SFX_Warden_Slam_Fire` | SFX | Game state | Boss: Fire slam | AI – ElevenLabs Sound Effects, prompt: "Massive fire explosion bursting up from a stone floor: a deep whump of igniting flames, a roaring burst of fire, then flames crackling as it fades. Powerful, close, cinematic" | Boss feedback; each attack sounds different | Implemented |
| 87 | `SFX_Warden_Slam_Ice` | SFX | Game state | Boss: Ice slam | AI – ElevenLabs Sound Effects, prompt: "Huge ice crystals erupting from a stone floor: a heavy crunching impact, sharp ice cracking and splintering, glassy shards tinkling as they settle. Crisp and powerful" | Boss feedback; each attack sounds different | Implemented |
| 88 | `SFX_Warden_Slam_Lightning` | SFX | Game state | Boss: Lightning strike | AI – ElevenLabs Sound Effects, prompt: "Lightning bolt striking a stone floor very close: an instant sharp electric crack, a deep booming thunderclap, then a buzzing electric crackle fading out. Loud, close, cinematic" | Boss feedback; each attack sounds different | Implemented |
| 89 | `SFX_Warden_Teleport` | SFX | Game state | Boss: He teleports | AI – ElevenLabs Sound Effects, prompt: "Quick dark magic teleport: a sharp sucking whoosh inward, a muffled pop, then a short crackling burst outward. Tight and punchy" | Tells you he moved, even behind you | Implemented |
| 90 | `SFX_Wave_Clear` | SFX | Game state | All enemies in a wave are dead | AI – ElevenLabs Sound Effects, our starting prompt (reworded a little in the tool): "Calm magical chime with a soft choir, the fight is won" | Tells you the wave is over | Implemented |
| 91 | `SFX_Wave_Start` | SFX | Game state | A new enemy wave starts | AI – ElevenLabs Sound Effects, prompt: "War drum hit and a low horn, a new wave of enemies is coming, clean game sound effect" | Tells you enemies are coming | Implemented |
| 92 | `SFX_DeathScreen` | UI | Game state | "YOU DIED" screen | AI – ElevenLabs Sound Effects, our starting prompt (reworded a little in the tool): "Dark ominous low boom with a choir sting, game over" | Heavy, sad sting for losing | Implemented |
| 93 | `SFX_ElementSwitch` | UI | Key press (1/2, scroll) | Switching element | AI – ElevenLabs Sound Effects, prompt: "Tiny soft magical click, glowing rune switching, very short, dry, clean UI game sound effect" | Confirms the element changed | Implemented |
| 94 | `SFX_Menu_Open` | UI | Key press (Esc, Tab) | Opening pause / Soul Altar | AI – ElevenLabs Sound Effects, prompt: "Old book opening, quick parchment page flip, dry close-miked foley, clean UI sound" | Menu feedback | Implemented |
| 95 | `SFX_Q_Charged` | UI | Game state | Q fully charged | AI – ElevenLabs Sound Effects, prompt: "Rising magical power-up shimmer, energy fully charged, bright and clean, game sound effect" | You hear when the big skill is ready | Implemented |
| 96 | `SFX_Reward_Appear` | UI | Game state | Reward cards appear | AI – ElevenLabs Sound Effects, prompt: "Three magic cards appearing with sparkles and a soft whoosh, bright, clean game sound effect" | Tells you to pick a reward | Implemented |
| 97 | `SFX_Reward_Pick` | UI | UI click | Choosing a reward card | AI – ElevenLabs Sound Effects, prompt: "Card chosen, bright magical confirm chime, short, clean UI sound" | Confirms the choice | Implemented |
| 98 | `SFX_Scribe_TextBlip` | UI | Game state | Her text typing out | AI – ElevenLabs Sound Effects, prompt: "Very soft quiet paper tick, one tiny short click, dry, clean UI sound" | Gives her lines a voice-like rhythm | Implemented |
| 99 | `SFX_Skill_Ready` | UI | Game state | E or Q off cooldown | AI – ElevenLabs Sound Effects, prompt: "Soft rising magical chime, ability ready, short and bright, clean UI game sound effect" | You know the skill is ready without looking at the HUD | Implemented |
| 100 | `SFX_SoulInk_Gain` | UI | Collision | Collecting Soul Ink | Own recording – Tala Alsayed (a penny) | Reward feedback | Implemented |
| 101 | `SFX_Tutorial_TaskDone` | UI | Game state | A tutorial lesson is done | AI – ElevenLabs Sound Effects, prompt: "Soft bright chime, a task is completed, clean UI sound" | Tells you to move on | Implemented |
| 102 | `SFX_UI_Back` | UI | UI click | Closing a menu | AI – ElevenLabs Sound Effects, prompt: "Soft low wooden click, closing a menu, short, dry, clean UI sound" | Menu feedback | Implemented |
| 103 | `SFX_UI_Click` | UI | UI click | Pressing a button | AI – ElevenLabs Sound Effects, prompt: "Soft wooden button press with a faint magical chime, short, dry, clean UI sound" | Menu feedback | Implemented |
| 104 | `SFX_UI_Hover` | UI | UI click (hover) | Mouse over a button | AI – ElevenLabs Sound Effects, prompt: "Very soft subtle parchment tick, tiny and short, dry, clean UI sound" | Menu feedback | Implemented |
| 105 | `SFX_Upgrade_Buy` | UI | UI click | Buying an upgrade at the Soul Altar | AI – ElevenLabs Sound Effects, prompt: "Magical upgrade bought, rising chime and swirling ink whoosh, clean UI sound" | Reward feedback | Implemented |
| 106 | `SFX_Upgrade_Denied` | UI | UI click | Not enough Soul Ink | AI – ElevenLabs Sound Effects, prompt: "Soft dull thud, action not allowed, short, dry, clean UI sound" | Tells you the purchase failed | Implemented |
| 107 | `SFX_Player_Hurt` | Voice | Collision | Player takes damage | AI – ElevenLabs Sound Effects, prompt: "Short pained grunt of a young woman hit in combat, breathy, no words" | Tells you that you got hit even if you look away | Implemented |
| 108 | `VO_Warden_Attack` | Voice | Game state | The Warden speaks: His slams | AI – ElevenLabs Voice Design + Text to Speech (Eleven v3) | His shout also warns you what attack is coming | Implemented |
| 109 | `VO_Warden_Beam` | Voice | Game state | The Warden speaks: Beam charging | AI – ElevenLabs Voice Design + Text to Speech (Eleven v3) | His shout also warns you what attack is coming | Implemented |
| 110 | `VO_Warden_Death` | Voice | Game state | The Warden speaks: He dies | AI – ElevenLabs Voice Design + Text to Speech (Eleven v3) | His shout also warns you what attack is coming | Implemented |
| 111 | `VO_Warden_Heal` | Voice | Game state | The Warden speaks: Player picks up a Soul Heart | AI – ElevenLabs Voice Design + Text to Speech (Eleven v3) | His shout also warns you what attack is coming | Implemented |
| 112 | `VO_Warden_Hurt` | Voice | Game state | The Warden speaks: Taking a hit | AI – ElevenLabs Voice Design + Text to Speech (Eleven v3) | His shout also warns you what attack is coming | Implemented |
| 113 | `VO_Warden_Ink` | Voice | Game state | The Warden speaks: Ink flood | AI – ElevenLabs Voice Design + Text to Speech (Eleven v3) | His shout also warns you what attack is coming | Implemented |
| 114 | `VO_Warden_Intro_Last` | Voice | Game state | The Warden speaks: Last intro line | AI – ElevenLabs Voice Design + Text to Speech (Eleven v3) | The boss talks, so the story is told by voice | Implemented |
| 115 | `VO_Warden_Intro` | Voice | Game state | The Warden speaks: Cutscene before the fight | AI – ElevenLabs Voice Design + Text to Speech (Eleven v3) | The boss talks, so the story is told by voice | Implemented |
| 116 | `VO_Warden_Phase2` | Voice | Game state | The Warden speaks: Phase 2 | AI – ElevenLabs Voice Design + Text to Speech (Eleven v3) | His shout also warns you what attack is coming | Implemented |
| 117 | `VO_Warden_PlayerDeath` | Voice | Game state | The Warden speaks: Player dies | AI – ElevenLabs Voice Design + Text to Speech (Eleven v3) | His shout also warns you what attack is coming | Implemented |
| 118 | `VO_Warden_PlayerLow` | Voice | Game state | The Warden speaks: Player under 25% health | AI – ElevenLabs Voice Design + Text to Speech (Eleven v3) | His shout also warns you what attack is coming | Implemented |
| 119 | `VO_Warden_ReplyA` | Voice | Game state | The Warden speaks: Reply to "Because I'm innocent." | AI – ElevenLabs Voice Design + Text to Speech (Eleven v3) | The boss talks, so the story is told by voice | Implemented |
| 120 | `VO_Warden_ReplyB` | Voice | Game state | The Warden speaks: Reply to "You won't have a choice." | AI – ElevenLabs Voice Design + Text to Speech (Eleven v3) | The boss talks, so the story is told by voice | Implemented |
| 121 | `VO_Warden_Teleport` | Voice | Game state | The Warden speaks: Teleport | AI – ElevenLabs Voice Design + Text to Speech (Eleven v3) | His shout also warns you what attack is coming | Implemented |
| 122 | `SFX_RunBook_Open` | Foley | Key press (F) | Opening the book that starts a run | Own recording – Tala Alsayed | You feel the old, heavy book in your hands | Implemented |
| 123 | `SFX_Abyss_Voice_Loop` | Ambience | Distance (3D) | Near the holes on Floors 1, 2 and 4; very soft on other floors with an abyss | AI – ElevenLabs (made by Tala) | The abyss sounds alive and warns you of the edge | Implemented |
| 124 | `VO_Morgana_Hum_Loop` | Voice | Distance (3D) | Morgana hums in the Cell after your first death | AI – ElevenLabs (made by Tala) | She feels like a person, and you can hear where she is | Implemented |

**Planned (not in the game yet):**

| # | Sound | Category | Trigger | Where / When | Source | Why | Status |
|---|---|---|---|---|---|---|---|
| 1 | `Music_Victory` | Music | Game state | Win screen after escaping | AI – Stable Audio, prompt: "Triumphant but bittersweet ending theme, rising strings and wordless choir, warm horns, hopeful, slow, ends softly" | Rewards the player for escaping | Planned |
| 2 | `Music_Intro_Cutscene` | Music | Game state | First-time intro | AI – Stable Audio (prompt in Docs/SoundPrompts.txt) | Sets up the story | Planned |
| 3 | `Ambience_Storm_Loop` | Ambience | Always on (2D loop) | Outside the tower windows | AI – Stable Audio, prompt: "Thunderstorm outside a stone tower at night, heavy rain, howling wind, distant thunder rolls, no music" | Makes the tower feel high and isolated | Planned |
| 4 | Floor ambience loops (wind over the abyss) | Ambience | Always on (2D loop) | Under the music on Floors 1–4 | AI – ElevenLabs Sound Effects | Gives each floor its own air | Planned |

Category: Ambience / Foley / SFX / UI / Music / Voice
Trigger: UI click · Distance (3D) · Enter area · Key press · Collision · Movement · Speed · Game state
Source: Own recording / Internet (link) / AI (tool + prompt)
Status: Planned / Implemented / Final

## 8. Credits & Licences
**Sound**
- ElevenLabs Sound Effects and ElevenLabs Voice Design / Text to Speech (AI sound effects and the Warden's voice) – https://elevenlabs.io – used under our ElevenLabs plan's terms.
- Stable Audio by Stability AI (AI music) – https://stableaudio.com – used under our Stable Audio plan's terms.
- Suno (AI music, the Warden's boss theme) – https://suno.com – used under Suno's terms.
- Freesound sounds, all **CC0** (public domain): "Sword Swing 1" by Nomagician (https://freesound.org/people/Nomagician/sounds/840716/), "Iceball" by NearTheAtmoshphere (https://freesound.org/people/NearTheAtmoshphere/sounds/683180/), "Ice Magic Arrow_type 01" by lotteria001 (https://freesound.org/people/lotteria001/sounds/709888/), "ICEBrk_Break04" by InMotionAudio (https://freesound.org/people/InMotionAudio/sounds/719973/), "Electric zap.wav" by michael_grinnell (https://freesound.org/people/michael_grinnell/sounds/512471/), "Fire.ogg" by egomassive (https://freesound.org/people/egomassive/sounds/536783/), "metal_chain_dragloop" by funkysandwich (https://freesound.org/people/funkysandwich/sounds/871033/), "Scream.wav" by Merrick079 (https://freesound.org/people/Merrick079/sounds/567892/).
- Own recordings: `SFX_Dodge` by Kerem Yaşar; `SFX_RunBook_Open` and `SFX_SoulInk_Gain` by Tala Alsayed.

**3D models, animations and art**
- "Wizard – DOOM: The Dark Ages" by wrimpr (the Warden) – Sketchfab – **CC-BY 4.0**.
- "Maya Female Character" by al8na (the Scribe) – Sketchfab – **CC-BY-NC 4.0**.
- "Statue of a woman" by Catarinaz – Sketchfab – **CC-BY 4.0**.
- Player witch model (Yennefer upload by "Cradle of the Cube", Sketchfab, CC-BY; the character belongs to CD Projekt) – used for this course project only.
- Animations: Mixamo (Adobe), free to use in projects.
- Skeleton Mega Pack (enemies), Multistory Dungeons 2 (level pieces), Hovl Studio VFX packs (spell and particle effects), Temple of Cthulhu environment pack – Unity Asset Store, Standard Unity Asset Store EULA.
- UI art: made by Tala with help from ChatGPT / Gemini image generation (AI-assisted), and Figma.
- Fonts: EB Garamond and Cormorant Garamond – SIL Open Font License (OFL).

**AI tools used in development:** Claude and ChatGPT (code help, with a comment at the top of every AI-assisted script), ElevenLabs, Stable Audio and Suno (sound). Full prompt log: [Prompt Log sheet](https://docs.google.com/spreadsheets/d/1hX5rGC_Tt9nMDUO7xrBF5OYwV3OW1LALpDXTq48BAz4/edit?usp=sharing).
