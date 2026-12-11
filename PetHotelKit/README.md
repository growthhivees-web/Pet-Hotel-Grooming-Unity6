# Pet Hotel Kit (Unity 6, Android)

Pet Hotel & Grooming ke liye tayyar starter kit — Rickshaw Fleet Empire se nikala hua kaam, Pet Hotel ke naam/package se adapt kiya gaya: har nayi game isi se shuru karo, taake ads, privacy, icon aur build ka kaam dobara na karna pade.

> **Note:** `Docs/AdMob_SDK/GoogleMobileAds-v11.7.0.unitypackage` is kit mein copy NAHI kiya gaya — woh pehle se main project ke `Docs/AdMob_SDK/` folder mein maujood hai, is liye dobara copy karne ki zaroorat nahi.

## Kya kya tayyar hai

| File | Kaam |
|---|---|
| `Assets/StarterKit/Runtime/GameConfig.cs` | **Sirf ye file badlo**: naam, package ID, AdMob IDs, icon, scene |
| `Assets/StarterKit/Runtime/AdManager.cs` | AdMob, Google policy ke mutabiq: UMP consent, rewarded (reward sirf poora ad dekhne par), interstitial (frequency cap), bottom banner, TEST/LIVE mode |
| `Assets/StarterKit/Runtime/SaveSystem.cs` | Save/Load (JSON), offline kamai, daily bonus streak |
| `Assets/StarterKit/Runtime/UIKit.cs` | Code se UI: canvas, button, panel, popup, card fit |
| `Assets/StarterKit/Editor/KitBuilder.cs` | **GameKit** menu: player settings, ads import/config, app icon, Quick APK, Final APK |
| `ProjectSettings/GvhProjectSettings.xml` | Android Resolver ka auto-popup band (ye build ko atka deta tha) |
| `Docs/AdMob_SDK/GoogleMobileAds-v11.7.0.unitypackage` | Google ka AdMob plugin — is kit mein copy nahi, main project ke `Docs/AdMob_SDK/` mein maujood hai |
| `Docs/privacy_policy_template.html` | Privacy policy: `{{GAME_NAME}}`, `{{COMPANY}}`, `{{DATE}}`, `[YOUR-SUPPORT-EMAIL]` badlo |

## Nayi game shuru karne ke steps

1. **Unity Hub > New project > Universal 3D (URP)**, Unity 6.6. Platform: **Android** par switch karo.
2. Kit ke `Assets/StarterKit` folder ko naye project ke `Assets` mein copy karo.
   `Docs` folder project ke root mein aur `ProjectSettings/GvhProjectSettings.xml` project ki `ProjectSettings` mein copy karo.
3. `GameConfig.cs` kholo, game ka naam, package ID aur icon path likho. Icon 512x512 PNG ho.
4. Unity menu: **GameKit > 1. Apply Player Settings**
5. **GameKit > Ads > 1. Import Google Mobile Ads SDK**. "Missing signature" aaye to **Import Anyway** dabao.
6. AdMob console mein naya app banao, App ID aur unit IDs `GameConfig.cs` mein daalo, phir **GameKit > Ads > 2. Configure**.
7. Game banao. Ads aise lagao:
   ```csharp
   new GameObject("AdManager").AddComponent<GameKit.AdManager>();      // game shuru par ek baar
   GameKit.AdManager.Instance.ShowRewardedAd(() => GiveCoins(500), () => Toast("Ad abhi tayyar nahi"));
   GameKit.AdManager.Instance.OnRoundCompleted();                       // level/round khatam par (interstitial, cap ke saath)
   GameKit.AdManager.Instance.ShowPrivacyOptions(err => {});           // Settings > Privacy button
   ```

## Testing aur release

| Kab | Menu | Waqt |
|---|---|---|
| Rozana testing | Unity **Play** button | foran |
| Phone par check | **GameKit > Build > Quick Test APK** (Mono, ARMv7, Development) | ~3–5 min |
| Phone USB se laga ho | **GameKit > Build > Quick Test - Build & Run** | ~3–5 min, khud install |
| Play Store | **GameKit > Ads > Use LIVE ads**, phir **GameKit > Build > FINAL APK** (IL2CPP, ARM64) | 25–40 min (pehli baar), baad mein kam |

Quick APK sirf testing ke liye hai. Play Store hamesha FINAL wali.

## Account safe rakhne ke usool (AdMob)

- Testing hamesha **TEST ads** se karo. Apne real ads par kabhi click mat karo.
- Rewarded ad sirf user ke button dabane par chale, aur reward sirf poora dekhne par mile.
- Interstitial sirf natural break par aaye (round khatam, level up), gameplay ke beech nahi.
- Banner buttons se door rakho. Koi popup ya panel khule to `HideBanner()`.
- AdMob > Privacy & messaging mein GDPR message banao, warna consent form nahi aayega.
- Play Console: Data safety form, privacy policy ka link, aur website par `app-ads.txt`.

## Build tez rakhne ke liye

- Antivirus (Avast) mein project folder aur Unity ka folder exclusion mein daalo.
- Build ke dauran Unity band mat karo aur PC sleep na ho. Agli build pichli ka kaam dobara use karti hai.
- Models **FBX** mein lo. `.glb` ke liye alag package (glTFast) chahiye.
- Poora plan (features, assets, screenshots) shuru mein ek saath do, taake rework na ho.
