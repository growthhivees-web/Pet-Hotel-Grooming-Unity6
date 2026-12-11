# Pet Hotel & Grooming — GitHub Push Guide (Roman Urdu)

Ye project GitHub par daalne ke liye tayyar hai. `.gitignore` pehle se laga hua hai,
is liye Library, Temp, Builds, APK aur keystore GitHub par nahi jayenge.
Sirf Assets, Packages, ProjectSettings, Docs aur README jayega — bilkul Rickshaw wale tareeqe se.

## Step 1 — GitHub par khaali repo banao
1. GitHub kholo, apne account (growthhivees-web) se login karo.
2. Upar right side `+` dabao, phir **New repository**.
3. Repository name likho: `Pet-Hotel-Grooming-Unity6`
4. **README, .gitignore, license — teeno ko tick MAT karo.** Repo bilkul khaali rakho.
5. **Create repository** dabao.
6. Repo ka link copy kar lo, maslan:
   `https://github.com/growthhivees-web/Pet-Hotel-Grooming-Unity6.git`

## Step 2 — Laptop par zip kholo
1. `Pet-Hotel-Grooming-GitHub.zip` download karo (Chrome se, taake download ruke nahi).
2. Zip ko extract karo. Andar `Pet-Hotel-Grooming` folder milega.
3. Us folder ke andar jao — jahan Assets, Packages, ProjectSettings dikhai dein.

## Step 3 — Commands chalao (ek ek karke)
Folder ke andar khaali jagah par right-click karke **Open in Terminal** karo,
ya folder ke address bar mein `cmd` likh kar Enter dabao. Phir ye commands
ek ek karke chalao:

```
git init
git add .
git commit -m "Pet Hotel and Grooming Unity 6 project"
git branch -M main
git remote add origin https://github.com/growthhivees-web/Pet-Hotel-Grooming-Unity6.git
git push -u origin main
```

Note: `git remote add origin` wali line mein apne repo ka asal link daalna,
jo Step 1 mein copy kiya tha. Agar repo ka naam kuch aur rakha hai to link bhi waisa hi hoga.

## Step 4 — Check karo
1. GitHub par repo kholo aur page refresh karo.
2. Root mein ye dikhai dena chahiye: `Assets`, `Packages`, `ProjectSettings`, `.gitignore`, `README.md`
3. Library, Temp ya Builds folder NAHI dikhai dena chahiye. Agar dikhe to ruk jao aur screenshot bhejo.

## Yaad rakho
- GitHub sirf code rakhta hai, game wahan build nahi hota.
- Build hamesha Unity mein laptop par hoga: Unity Hub mein project kholo,
  PetHotel menu se **Build Full Game**, phir Quick Test APK aur Final APK.
- APK, keystore aur password kabhi GitHub par mat daalna — `.gitignore` inhein rokta hai,
  lekin khud bhi khayal rakhna.
