# Pet Hotel & Grooming — Unity 6 Project

**Apna pet hotel chalao — kutte, billi, khargosh aur tota ki dekhbhal karo, grooming karo, aur sab se bara pet hotel banao!**

- Unity: **6000.6.10f1** (Unity 6) • URP **17.6.0** • IL2CPP / ARM64 • Min SDK 26 • OpenGLES3
- Portrait 9:16 • 60 fps • Package: `com.digitalbrandhive.pethotelgrooming` • Version 1.0.0 (bundle 1)
- Company: Digital Brand Hive • Ek scene: `Assets/Scenes/MainScene.unity` (Main Camera + Sun + PetHotelGame — baaki sab code se banta hai)

## 5 Steps — Unity kholo, Build dabao

1. **Unity Hub me Unity 6000.6.10f1 se project kholo** — folder `Pet-Hotel-Grooming` select karo. Pehli dafa khulne par Android Build Support module install hona chahiye (Unity Hub > Installs > Add Modules > Android Build Support).
2. **PetHotel > Build Full Game dabao** — ye sab kuch set kar deta hai: saare models, characters, icons, audio, fonts, URP Mobile pipeline, app icon, aur Player Settings. Koi alag download nahi chahiye.
3. **AdMob IDs dalo (optional, TEST pehle se on hai)** — game TEST ads ke saath chalti hai. Apne LIVE IDs ke liye: `Assets/Scripts/AdManager.cs` mein `PHG_LIVE_ADS` wali jagah par App ID + Banner / Rewarded / Interstitial IDs dalo, aur `Assets/Scripts/Editor/PetHotelBuilder.cs` mein `AdMobLiveAppId` bharo. **Pet Hotel ke liye AdMob mein NAYA app banao — doosri games wale IDs kabhi use mat karo.** Jab tak LIVE IDs nahi dalte, game TEST mode mein chalegi (koi error nahi).
4. **Quick Test APK phir Final APK** — pehle `PetHotel > Quick Test APK` (fast, Mono/ARMv7) se phone par test karo, phir `PetHotel > Build Android APK` (Final, IL2CPP/ARM64). APK yahan banegi: `Builds/Android/`.
5. **Play Store listing draft included** — neeche dekhein (title, short description). Privacy Policy `Docs/privacy_policy.html` mein hai — usko apni website par host karo aur Play Store mein uska URL dalo (game ke andar URL abhi khaali hai, Rickshaw jaisa — host karne ke baad `PetHotelGame.cs` mein `PrivacyPolicyUrl` bharo).

## Game mein kya hai

- **8 rooms** (sequence unlock): 1 Reception & Lobby (free), 2 Cat Room Rs500, 3 Dog Kennel Rs2,000, 4 Grooming Salon Rs5,000, 5 Bath & Spa Rs12,000, 6 Play Yard Rs25,000, 7 Vet Corner Rs60,000, 8 Luxury Pet Suites Rs150,000.
- **7 pet types**: Kutta/Dog Rs60, Billi/Cat Rs50, Khargosh/Rabbit Rs40, Tota/Parrot Rs70; premium: Panda Rs200, Lomri/Fox Rs150, Penguin Rs180. Khush pet +25–50% tip deta hai.
- **6 staff**: Ayesha Receptionist (free), Bilal Feeder Rs800, Sana Groomer Rs2,000, Dr. Imran Vet Rs5,000, Jani Cleaner Rs1,200, Chotu Play Attendant Rs1,500.
- **9 upgrades**: Tez Khana Rs100, Naram Bistray Rs250, Grooming Kit Rs400, Bara Play Yard Rs600, Khushboo Rs800, Auto Feeder Rs2,000, Vet Kit Rs3,000, Neon Paw Sign Rs5,000, Luxury Beds Rs8,000.
- **10 quests** (Rs100–Rs10,000 reward), **7 tutorial lines**, din/raat cycle (raat = zyada check-ins, khush pets se tip), offline earnings (2 ghante cap, 50%), daily bonus streak 7 din (Rs200–800, ad se 2x), Watch Ad (min Rs500), 2x Boost 60 sec.
- Save: PlayerPrefs JSON, key `PHG_Game_Save_v1`, autosave on.
- UI poori Roman Urdu mein hai. Graphics: clean bright pastel look — mint floor `#CFF5E5`, cream `#FFF6E5`, peach, pink, sky blue. **Dull brown look nahi hai.**

## Copyright — is zip mein koi copyrighted cheez NAHI hai

- **Sirf ye assets hain:** Kenney (CC0 — Cube Pets 2.0 animals, Nature, Furniture, Car, Roads, Suburban kits, Interface Sounds), Quaternius (CC0 — Ultimate Animated Character Pack), code-built primitives / khud banaye hue models, PIL se banaye hue icons, aur Google Fonts (OFL 1.1: Baloo 2, Poppins, Fredoka, Noto Sans Devanagari).
- Kisi aur game ka naam, logo, character, music, screenshot ya trademark copy NAHI kiya gaya. Suzy's Food Restaurant Game sirf style reference tha (clean bright look) — uska naam ya art zip mein kahin NAHI hai.
- **Hatayi gayi cheezein (copyright safety):** Poly Pizza / polyfork.dev ke GLB models — inki jagah code-built primitives hain (kennel, bath tub, grooming table, food bowls, pet beds, play yard, reception desk, paw sign sab code se bane hain). vinish.dev / SoundBible / Alex Morgan ke sounds aur music bhi hataye gaye — inki jagah Kenney CC0 sounds hain.
- Har third-party asset ka license `credits.txt` mein likha hai, aur license files zip mein maujood hain (Kenney/Quaternius LICENSE files, Audio LICENSE).
- **Background music intentionally khaali hai** — Kenney music jingles sirf ~1 second ke stingers hain, poora CC0 music loop pack mein nahi mila. Game music ke baghair bhi poori chalti hai. Music chahiye to koi CC0 loop `Assets/Art/Audio/Music/` mein `bgm_pethotel_day.ogg` / `bgm_pethotel_night.ogg` naam se daal dein — `PetHotelBuilder.cs` mein uski line comment mein likhi hai.

## Missing models — kya code-built hai (chhupaya nahi)

Koi model missing NAHI hai — jo cheez ka exact 3D model kahin free mein nahi mila, woh **code-built primitive** se banayi gayi hai, aur README mein saaf likha hai:

- **Kennel, bath tub, grooming table, food bowls, pet beds, play yard, reception desk, paw sign:** sab code-built primitives hain — koi download nahi chahiye.
- **Pets:** Kenney Cube Pets 2.0 ke animals hain (dog, cat, bunny, parrot, panda, fox, penguin — game mein 7 use hote hain; pack mein kul 24 animals hain, baaki 17 bhi zip mein maujood hain).
- **Characters (staff):** Quaternius animated characters hain (Worker_Male/Female, Casual_Male/Female, Casual2_Male/Female, Casual3_Male/Female, Casual_Bald, Chef_Male). **Mixamo animations NAHI hain** — characters procedural bob se chalte hain (Rickshaw jaisa). Mixamo se free animation baad mein add ki ja sakti hai.
- **Hotel building, rooms, furniture:** code-built hotel + Kenney models (tables, chairs, benches, trees, road signs, cars) — koi alag model download nahi karna.

## Staff hire costs — note

Staff ki hire costs game data mein di gayi hain (Docs/PetHotel-Game-Data.md dekhein): Ayesha Receptionist free, Bilal Feeder Rs800, Sana Groomer Rs2,000, Dr. Imran Vet Rs5,000, Jani Cleaner Rs1,200, Chotu Play Attendant Rs1,500.

## Play Store listing draft

- **Title:** Pet Hotel & Grooming: Idle Pet Game
- **Short description:** Apna pet hotel chalao — kutte, billi aur tota ki dekhbhal karo, grooming karo, aur sab se bara pet hotel banao!
- **Full description:** (Docs/PetHotel-Game-Data.md mein balance sheet ke saath dekhein)
- **Privacy Policy:** Docs/privacy_policy.html — host karke URL dalna hai.
- **App icon:** Assets/Art/AppIcon/ mein hai (512x512, pink paw, mint background, peeli haddi).

## Balance sheet

`Docs/PetHotel-Game-Data.md` — pets, rooms, staff, upgrades, quests, tutorial lines ke exact values.

## Zaroori notes

- **APK is zip mein NAHI hai** — is VM mein Unity nahi hai, is liye APK nahi banayi ja sakti. APK Farhan ke laptop par Unity 6 se banegi (Step 4).
- **Real AdMob IDs NAHI hain** — sirf Google ke official TEST IDs hain. LIVE IDs Farhan ko AdMob mein naya Pet Hotel app bana kar dalne hain (Step 3).
- **App Open ad NAHI bana** — Rickshaw mein bhi nahi tha; AdMob mein baad mein banaya ja sakta hai.
- Pehli dafa Unity mein kholne par "Build Full Game" dabana zaroori hai — warna scene ke fields khaali rahenge (PetHotelBuilder unko assign karta hai).
- Agar Unity mein koi error aaye to pehle `PetHotel > Build Full Game` dobara dabao, phir `Assets > Reimport All` karo.
