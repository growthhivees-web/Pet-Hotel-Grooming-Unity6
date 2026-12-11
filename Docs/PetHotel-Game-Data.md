# Pet Hotel & Grooming — Game Data (Roman Urdu + English)

Ye file game ka saara data hai — pets, rooms, staff, upgrades, quests, tutorial aur Play Store listing. Unity mein ye values ScriptableObjects ya ek balance sheet mein daal dein.

## 1. Pets

| Pet | Base Price (Rs) | Type |
|---|---|---|
| Kutta / Dog | 60 | Standard |
| Billi / Cat | 50 | Standard |
| Khargosh / Rabbit | 40 | Standard |
| Tota / Parrot | 70 | Standard |
| Panda | 200 | Premium |
| Lomri / Fox | 150 | Premium |
| Penguin | 180 | Premium |

**Tip:** Khush pet checkout par +25–50% tip deta hai.

## 2. Rooms (Zones)

| Room | Naam | Cost (Rs) |
|---|---|---|
| 1 | Reception & Lobby | Free (start) |
| 2 | Cat Room | 500 |
| 3 | Dog Kennel | 2,000 |
| 4 | Grooming Salon | 5,000 |
| 5 | Bath & Spa | 12,000 |
| 6 | Play Yard | 25,000 |
| 7 | Vet Corner | 60,000 |
| 8 | Luxury Pet Suites | 150,000 |

Rooms sequence mein unlock hote hain — pehle wala khule baghair agla nahi khulta.

## 3. Staff

| Role | Name (game mein) | Hire Cost (Rs) | Kaam |
|---|---|---|---|
| Receptionist | Ayesha | Free (start) | Check-in, paise lena |
| Feeder | Bilal | 800 | Pets ko khana dena |
| Groomer | Sana | 2,000 | Grooming karna |
| Vet | Dr. Imran | 5,000 | Beemar pets ka ilaj |
| Cleaner | Jani | 1,200 | Rooms saaf (speed bonus) |
| Play Attendant | Chotu | 1,500 | Play Yard mein pets khelana |

## 4. Upgrades

| Upgrade | Effect | Base Cost (Rs) | Multiplier |
|---|---|---|---|
| Tez Khana | Feeding speed +10% | 100 | 1.15 |
| Naram Bistray | Pet khushi +10% | 250 | 1.15 |
| Grooming Kit | Grooming speed +10% | 400 | 1.17 |
| Bara Play Yard | Play capacity +10% | 600 | 1.18 |
| Khushboo | Pet khushi +15% | 800 | 1.2 |
| Auto Feeder | Khana auto-serve | 2,000 | — (one time) |
| Vet Kit | Vet speed +15% | 3,000 | 1.25 |
| Neon Paw Sign | Raat ki income +15% | 5,000 | 1.3 |
| Luxury Beds | Sab pets ki price +10% | 8,000 | 1.3 |

## 5. Quests (Tasks)

| Quest | Reward (Rs) |
|---|---|
| 5 pets ka check-in karo | 100 |
| Pehla upgrade khareedo | 150 |
| Rs 1,000 kamao | 300 |
| Cat Room unlock karo | 500 |
| 10 pets groom karo | 800 |
| Feeder hire karo | 1,000 |
| Raat mein 5 happy checkouts | 1,500 |
| Grooming Salon unlock karo | 2,500 |
| Rs 25,000 kamao | 5,000 |
| Luxury Pet Suites unlock karo | 10,000 |

## 6. Tutorial Lines

1. "Assalam-o-Alaikum! Ye aapka naya pet hotel hai. Chalo shuru karte hain!"
2. "Pehla pet aa gaya! Reception par check-in karo."
3. "Pet ko khana do aur bistar tayyar rakho."
4. "Counter par paise pare hain. Tap karke uthao!"
5. "Paise se upgrade khareedo, pets zyada khush honge."
6. "Shabash! Ab Cat Room unlock karo."
7. "Raat ho gayi! Zyada pets check-in hote hain, aur khush pet tip bhi deta hai."

## 7. Play Store Listing (Draft)

**Title:** Pet Hotel & Grooming: Idle Pet Game

**Short description:** Apna pet hotel chalao — kutte, billi aur tota ki dekhbhal karo, grooming karo, aur sab se bara pet hotel banao!

**Long description (points):**
- Apna pet hotel banao
- Kutta, billi, khargosh, tota aur premium pets ki dekhbhal karo
- Grooming salon aur bath & spa unlock karo
- Ayesha, Bilal, Sana aur Dr. Imran ko hire karo
- 8 rooms, 7 pet types, 9 upgrades
- Din aur raat ka system
- Offline bhi kamai
- Bina internet ke khelo

**Note:** "Idle" aur "Tycoon" generic words hain, use kar sakte hain. Kisi aur game ka naam, logo ya screenshots use na karein.

## 8. Unity Packages (Package Manager se, sab free)

| Package | Kis liye |
|---|---|
| AI Navigation | NavMesh (pets aur staff ka chalna) |
| TextMeshPro | Saara text |
| ProBuilder | Simple models khud banana |
| Cinemachine (optional) | Smooth camera |
| Google Mobile Ads Unity Plugin (GitHub: googleads/googleads-mobile-unity) | AdMob ads |
| Unity IAP (baad mein) | Remove Ads, gem packs |
| Firebase Analytics (baad mein) | Players ka data |

## 9. Unity Project Folder Structure

```
Assets/
  _Game/
    Art/
      Models/        (Kenney, Quaternius, khud banaye)
      Materials/     (flat color materials — ek palette)
      Textures/
      Animations/    (Mixamo)
      Sprites/       (icons, UI)
      VFX/
    Audio/
      Music/
      SFX/
      Ambience/
    Fonts/
    Prefabs/
      Characters/
      Furniture/
      Pets/
      Rooms/
    ScriptableObjects/
      Pets/
      Upgrades/
      Quests/
    Scenes/
    Scripts/
  ThirdParty/        (downloaded packs, as-is)
```

**Tip:** Sab models ko ek hi color palette wale materials do (10–15 colors). Is se mukhtalif websites ke models bhi ek hi game ke lagenge, aur draw calls kam honge, to game halka rahega.
