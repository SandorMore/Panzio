# Panzió webalkalmazás

Reszponzív React + TypeScript frontend vendégfoglalási felülettel és külön adminisztrációs elrendezéssel.

## Fejlesztői indítás

Előfeltétel a Node.js olyan verziója, amelyet a projektben rögzített Vite támogat. Az API-t előbb állítsd be és indítsd el a [repository fő README-je](../README.md) szerint; a frontend HTTPS-en kommunikál vele.

```powershell
npm install
npm run dev
```

Alapértelmezett fejlesztői cím: `http://localhost:5173`. Az API alapértelmezett címe `https://localhost:7192/api`; ezt a `VITE_API_BASE_URL` környezeti változóval lehet felülírni:

```powershell
$env:VITE_API_BASE_URL = "https://localhost:7192/api"
npm run dev
```

A böngészőnek megbízhatónak kell tekintenie a backend HTTPS fejlesztői tanúsítványát. A tokeneket a backend `HttpOnly` sütiben kezeli; a frontend csak a CSRF-kéréshez szükséges tokent tartja memóriában.

## Oldalak

- **Vendégoldal:** panzióbemutató, elérhetőségkereső, szobatípusok, értékelések, fiók létrehozása és belépés.
- **Foglalás:** hitelesített vendég foglalásának rögzítése és visszaigazolási állapot megjelenítése.
- **Vendégfiók:** saját foglalások, lemondás az üzleti szabályok szerint, profil- és jelszómódosítás, értékelés leadása lezárt foglalásról.
- **Adminfelület:** riportok és grafikonok, foglalási állapotok, szobák és szobatípusok, vendégek, értékelések és felhasználói szerepkörök kezelése.

## Ellenőrzés

```powershell
npm run build
npm run lint
```

A jelenlegi márkanév, szövegek és külső fotók bemutató jellegűek. Éles használat előtt cseréld a tényleges panzió arculatára, helyszínére, saját képeire és elérhetőségeire. A fotók Unsplashről, a betűtípusok Google Fonts szolgáltatásból töltődnek be.
