# Panzió – szállásfoglalási rendszer

Egy kisebb panzió foglalási rendszerének REST API háttérszolgáltatása. A rendszer kezeli a szobatípusokat, a szobákat, a vendégeket, a foglalásokat és az értékeléseket. A foglalásokra vonatkozó szabályokat a szerver oldalon érvényesíti, és kimutatásokat ad a panzió üzemeltetőinek.

## Technológiák

- .NET 10, ASP.NET Core Web API (controllerek)
- Entity Framework Core 10 (Code First, migrációk)
- SQLite adatbázis
- OpenAPI + Swagger UI

## Indítás

### Előfeltételek

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Entity Framework Core parancssori eszköz:

```bash
dotnet tool install --global dotnet-ef
```

### Lépések

1. A tároló klónozása után lépj be a projekt mappájába:

   ```bash
   cd WebApplication1
   ```

2. A függőségek telepítése:

   ```bash
   dotnet restore
   ```

3. Az adatbázis létrehozása a migrációkból. Ez a kezdeti adatokat is betölti:

   ```bash
   dotnet ef database update
   ```

   Az adatbázis a `WebApplication1/PanzioDb.db` fájlba kerül. A kapcsolati karakterlánc az `appsettings.json` fájlban található (`ConnectionStrings:DefaultDatabase`).

4. Az alkalmazás indítása:

   ```bash
   dotnet run --launch-profile https
   ```

5. A Swagger felület elérhető a böngészőben: <https://localhost:7192/swagger>
   (HTTP-n: <http://localhost:5275/swagger>). Az OpenAPI leírás: `/openapi/v1.json`.


## Projektszerkezet

| Mappa / fájl | Tartalom |
|---|---|
| `Models/` | Adatbázis-entitások (`RoomType`, `Room`, `Guest`, `Booking`, `Review`) és a `BookingStatus` felsorolás |
| `Data/panzioDbContext.cs` | EF Core adatbázis-környezet: kapcsolatok, egyedi indexek, CHECK megszorítások |
| `Data/SeedData.cs` | Kezdeti adatok |
| `Migrations/` | EF Core migrációk |
| `DTOs/` | Adatátviteli objektumok, a bejövő adatok érvényesítésével |
| `Program.cs` | Szolgáltatások regisztrálása (függőséginjektálás), HTTP pipeline, Swagger |

## Adatmodell

```mermaid
erDiagram
    RoomType ||--o{ Room : "tartalmaz"
    Room ||--o{ Booking : "foglalható"
    Guest ||--o{ Booking : "foglal"
    Booking ||--o| Review : "értékelhető"

    RoomType {
        int Id PK
        string Name "kötelező, max. 50, egyedi"
        int Capacity "kötelező, 1-10"
        double PricePerNight "kötelező, > 0"
        string Description "nem kötelező"
    }
    Room {
        int Id PK
        int Number "kötelező, egyedi"
        int Floor "kötelező"
        int RoomTypeId FK "kötelező"
        bool IsActive "kötelező"
    }
    Guest {
        int Id PK
        string Name "kötelező, max. 100"
        string Email "kötelező, egyedi"
        string PhoneNumber "nem kötelező"
        date RegisteredAt "kötelező"
    }
    Booking {
        int Id PK
        int GuestId FK "kötelező"
        int RoomId FK "kötelező"
        date CheckInDate "kötelező"
        date CheckOutDate "kötelező, > CheckInDate"
        int NumberOfGuests "kötelező, >= 1"
        string Status "kötelező, 5 érték"
        double TotalPrice "kötelező, >= 0"
        date CreatedAt "kötelező"
    }
    Review {
        int Id PK
        int BookingId FK "kötelező, egyedi"
        int Rating "kötelező, 1-5"
        string Comment "nem kötelező"
        date CreatedAt "kötelező"
    }
```

### Kapcsolatok

| Kapcsolat | Típus |
|---|---|
| RoomType – Room | egy szobatípushoz több szoba tartozik (1:N) |
| Room – Booking | egy szobához több foglalás tartozik, különböző időszakokra (1:N) |
| Guest – Booking | egy vendéghez több foglalás tartozik (1:N) |
| Booking – Review | egy foglaláshoz legfeljebb egy értékelés tartozik (1:0..1) |

### Adatbázis-szintű megszorítások

A megszorítások nemcsak a DTO-k érvényesítésében, hanem az adatbázisban is érvényesülnek:

| Tábla | Megszorítás | Megvalósítás |
|---|---|---|
| RoomTypes | `Name` egyedi | `IX_RoomTypes_Name` egyedi index |
| RoomTypes | `Capacity` 1 és 10 között | `CK_RoomTypes_Capacity` |
| RoomTypes | `PricePerNight` pozitív | `CK_RoomTypes_PricePerNight` |
| Rooms | `Number` egyedi | `IX_Rooms_Number` egyedi index |
| Guests | `Email` egyedi | `IX_Guests_Email` egyedi index |
| Bookings | a távozás az érkezés napjánál későbbi | `CK_Bookings_Dates` |
| Bookings | `NumberOfGuests` legalább 1 | `CK_Bookings_NumberOfGuests` |
| Bookings | `TotalPrice` nem negatív | `CK_Bookings_TotalPrice` |
| Bookings | `Status` csak az öt megengedett érték egyike | `CK_Bookings_Status` |
| Reviews | `Rating` 1 és 5 között | `CK_Reviews_Rating` |
| Reviews | foglalásonként legfeljebb egy értékelés | `IX_Reviews_BookingId` egyedi index |

A kötelező mezők `NOT NULL` oszlopként jönnek létre. A hosszkorlátokat (`MaxLength`) az SQLite nem érvényesíti, ezeket a DTO-k ellenőrzik.

### Foglalási állapotok

| Érték | Jelentés |
|---|---|
| `Pending` | függő |
| `Confirmed` | megerősített |
| `CheckedIn` | bejelentkezett |
| `CheckedOut` | kijelentkezett (lezárult) |
| `Cancelled` | lemondott |

Az állapot az adatbázisban és a JSON-válaszokban is szövegként szerepel.

### Törlési viselkedés

Jelenleg minden kapcsolat az EF Core alapértelmezése szerint kaszkádolt törlésű. Egy szobatípus törlése a hozzá tartozó szobákat törli, egy szoba vagy vendég törlése a foglalásait, egy foglalás törlése pedig az értékelését.

## Kezdeti adatok

A migrációk a következő adatokat töltik be:

- **4 szobatípus:** Egyágyas (1 fő, 12 000 Ft), Kétágyas (2 fő, 18 000 Ft), Családi (4 fő, 28 000 Ft), Apartman (5 fő, 35 000 Ft)
- **12 szoba** három emeleten; a 104-es szoba inaktív, nem foglalható
- **8 vendég**
- **13 foglalás** minden állapotban: 7 kijelentkezett, 2 bejelentkezett, 2 megerősített, 1 függő, 1 lemondott
- **6 értékelés** lezárult foglalásokhoz

A kezdeti adatok megfelelnek az üzleti szabályoknak: nincs átfedő érvényes foglalás, a létszám nem lépi túl a kapacitást, a teljes ár az éjszakák számából és az éjszakánkénti árból adódik.

## Üzleti szabályok

A szerver a következő szabályokat érvényesíti. Szabálysértés esetén a kérést érthető hibaüzenettel és megfelelő státuszkóddal utasítja vissza.

1. Egy szobára ugyanarra az időszakra nem lehet két érvényes (nem lemondott) foglalás.
2. Csak aktív szoba foglalható.
3. A vendégek száma nem haladhatja meg a szoba típusának kapacitását.
4. A távozás napjának az érkezés napjánál későbbinek kell lennie.
5. A foglalás teljes ára az éjszakák száma és a szobatípus éjszakánkénti ára alapján, a foglalás rögzítésekor számítódik ki.
6. Az új foglalás állapota `Pending`.
7. A foglalás állapota csak értelmes sorrendben változhat:

   | Jelenlegi állapot | Lehetséges új állapot |
   |---|---|
   | `Pending` | `Confirmed`, `Cancelled` |
   | `Confirmed` | `CheckedIn`, `Cancelled` |
   | `CheckedIn` | `CheckedOut` |
   | `CheckedOut` | – (lezárult) |
   | `Cancelled` | – (lezárult) |

8. A foglalás lemondása csak az érkezés napja előtt lehetséges.
9. Értékelést csak lezárult (`CheckedOut`) foglalásra lehet adni, foglalásonként legfeljebb egyet.
10. Egy e-mail címmel csak egy vendég regisztrálhat, és két szobának nem lehet azonos a száma.

## Érvényesítés és hibakezelés

| Helyzet | Státuszkód |
|---|---|
| Sikeres lekérdezés, módosítás | `200 OK` |
| Sikeres létrehozás | `201 Created` |
| Sikeres törlés | `204 No Content` |
| Hibás vagy hiányzó adat (DTO-érvényesítés) | `400 Bad Request` |
| Nem létező erőforrás | `404 Not Found` |
| Ütköző kérés (átfedő foglalás, foglalt e-mail cím vagy szobaszám) | `409 Conflict` |
| Üzleti szabály megsértése (pl. érvénytelen állapotváltás) | `422 Unprocessable Entity` |

A bejövő adatokat a `DTOs` mappa osztályai érvényesítik adatannotációkkal (`Required`, `Range`, `MaxLength`, `EmailAddress`, `Phone`). A dátumpárok sorrendjét az `IValidatableObject` interfész ellenőrzi. A hibaüzenetek magyar nyelvűek.

## Végpontok

Az API nem ad vissza adatbázis-entitásokat, az adatátvitel a `DTOs` mappa osztályain keresztül történik. A listák rendezhetők és lapozhatók (`Page`, `PageSize`, `SortBy`, `SortDescending`), a válasz tartalmazza az összes találat számát (`TotalCount`).

### Szobatípusok – `/api/roomtypes`

| Módszer | Útvonal | Leírás |
|---|---|---|
| `GET` | `/api/roomtypes` | szobatípusok listája |
| `GET` | `/api/roomtypes/{id}` | egy szobatípus |
| `POST` | `/api/roomtypes` | új szobatípus |
| `PUT` | `/api/roomtypes/{id}` | szobatípus módosítása |
| `DELETE` | `/api/roomtypes/{id}` | szobatípus törlése |

### Szobák – `/api/rooms`

| Módszer | Útvonal | Leírás |
|---|---|---|
| `GET` | `/api/rooms` | szobák listája (rendezés, lapozás) |
| `GET` | `/api/rooms/{id}` | egy szoba |
| `GET` | `/api/rooms/available?checkInDate=&checkOutDate=&numberOfGuests=` | szabad szobák keresése időszak és kapacitás szerint |
| `POST` | `/api/rooms` | új szoba |
| `PUT` | `/api/rooms/{id}` | szoba módosítása |
| `DELETE` | `/api/rooms/{id}` | szoba törlése |

### Vendégek – `/api/guests`

| Módszer | Útvonal | Leírás |
|---|---|---|
| `GET` | `/api/guests` | vendégek listája (rendezés, lapozás) |
| `GET` | `/api/guests/{id}` | egy vendég |
| `POST` | `/api/guests` | új vendég |
| `PUT` | `/api/guests/{id}` | vendég módosítása |
| `DELETE` | `/api/guests/{id}` | vendég törlése |

### Foglalások – `/api/bookings`

| Módszer | Útvonal | Leírás |
|---|---|---|
| `GET` | `/api/bookings?from=&to=&status=&guestId=` | foglalások szűrése időszak, állapot és vendég szerint (rendezés, lapozás) |
| `GET` | `/api/bookings/{id}` | egy foglalás |
| `POST` | `/api/bookings` | új foglalás |
| `PUT` | `/api/bookings/{id}` | foglalás módosítása |
| `PATCH` | `/api/bookings/{id}/status` | foglalás állapotának módosítása |
| `DELETE` | `/api/bookings/{id}` | foglalás törlése |

### Értékelések – `/api/reviews`

| Módszer | Útvonal | Leírás |
|---|---|---|
| `GET` | `/api/reviews` | értékelések listája |
| `GET` | `/api/reviews/{id}` | egy értékelés |
| `POST` | `/api/reviews` | új értékelés lezárult foglaláshoz |
| `DELETE` | `/api/reviews/{id}` | értékelés törlése (Admin) |

### Kimutatások – `/api/reports`

| Módszer | Útvonal | Leírás |
|---|---|---|
| `GET` | `/api/reports/occupancy?from=&to=` | foglaltság szobatípusonként |
| `GET` | `/api/reports/revenue?from=&to=` | bevétel havonta |
| `GET` | `/api/reports/room-ratings` | átlagos értékelés szobánként |
| `GET` | `/api/reports/top-guests` | a legtöbbet foglaló vendégek |

A szűrés, a lapozás és az összesítés az adatbázis oldalán fut.

## Tesztelés

Az API a Swagger felületen (`/swagger`) próbálható ki.

## Hitelesítés és jogosultságok

Az API ASP.NET Core Identity-t és rövid élettartamú JWT access tokent használ. Az access és refresh token `HttpOnly`, `Secure`, `SameSite=None` sütiben érkezik; a refresh token adatbázisba csak SHA-256 hash formájában kerül, és frissítéskor rotálódik. A sütivel hitelesített, módosító kérésekhez CSRF-token szükséges.

Az első indítás előtt állítsd be a titkokat user secrets segítségével (a jelszót és a JWT-kulcsot ne tedd forráskódba):

```powershell
cd WebApplication1
dotnet user-secrets set "Jwt:SigningKey" "<legalább 32 UTF-8 bájtos, véletlen kulcs>"
dotnet user-secrets set "AdminBootstrap:Email" "admin@example.com"
dotnet user-secrets set "AdminBootstrap:Password" "<erős, legalább 12 karakteres jelszó>"
```

Ezután alkalmazd az új migrációt, majd indítsd el az API-t:

```powershell
dotnet ef database update
dotnet run --launch-profile https
```

Az alkalmazás nem futtat migrációt automatikusan. Induláskor létrehozza a `Guest` és `Admin` szerepkört, valamint a konfigurált admin felhasználót; ehhez az Identity-migrációnak már alkalmazva kell lennie. A fejlesztői CORS-engedélyezés alapértelmezett originjei a Vite `localhost:5173` címei, további origin a `Cors:AllowedOrigins` konfigurációban adható meg.

### Hitelesítési végpontok

| Módszer | Útvonal | Jogosultság |
|---|---|---|
| `GET` | `/api/auth/csrf` | nyilvános; CSRF-token lekérése |
| `POST` | `/api/auth/register` | nyilvános; Guest fiók és kapcsolódó vendégrekord létrehozása |
| `POST` | `/api/auth/login` | nyilvános; bejelentkezési próbálkozás IP-nként korlátozva |
| `POST` | `/api/auth/logout` | token visszavonása és sütik törlése |
| `POST` | `/api/auth/refresh` | refresh token rotálása |
| `GET` | `/api/auth/me` | bejelentkezett felhasználó |
| `PUT` | `/api/auth/profile` | saját profil módosítása |
| `PUT` | `/api/auth/change-password` | saját jelszó módosítása; refresh tokenek visszavonása |
| `GET` | `/api/admin/users` | Admin felhasználólista |
| `GET` | `/api/admin/users/roles` | Admin hozzárendelhető szerepkörei |
| `PUT` | `/api/admin/users/{id}/role` | Admin szerepkör módosítása |

A böngészős kliens minden módosító kérés előtt kérje le a `/api/auth/csrf` választ, őrizze meg a `requestToken` értéket memóriában, és küldje `X-CSRF-TOKEN` fejlécben. Axios esetén a kéréseknél `withCredentials: true` szükséges. A JWT és a refresh token JavaScriptből nem olvasható.

### Végpont-jogosultságok

- A szobatípusok, szobák, elérhetőség és értékelések olvasása nyilvános.
- A Guest csak a `/api/bookings/mine` útvonalon kérheti le saját foglalásait; foglaláskor a backend az Identity-fiókból veszi a `GuestId`-t, a kliens által küldött értéket figyelmen kívül hagyja.
- A Guest csak saját foglalását mondhatja le, az eredeti állapotátmeneti és lemondási szabályok szerint; más állapotváltás adminisztrátori művelet.
- A Guest csak saját, lezárt foglalásához adhat le értékelést.
- A szobák, szobatípusok, vendégek, foglalások, riportok és értékelések adminisztratív módosítása Admin szerepkört igényel. A védelem szerveroldali.
- A kapcsolt vendég adminisztrátori módosítása az Identity-profilt is szinkronizálja; a vendég törlése a hozzá tartozó Identity-fiókot is törli. A meglévő törlési kaszkád miatt a kapcsolt foglalások és értékelések is törlődnek.

Az új kérések kipróbálásához lásd a [`WebApplication1/Auth.http`](WebApplication1/Auth.http) fájlt.

## Frontend

A `panzio/` mappa egy React 19 + TypeScript + Vite webalkalmazást tartalmaz. A vendégoldal és az adminisztráció külön elrendezést használ; az API-kéréseket Axios, a lekérdezéseket TanStack Query, az űrlapokat React Hook Form és Zod kezeli.

Indítsd el előbb az API-t a fenti beállításokkal, majd egy másik terminálban:

```powershell
cd panzio
npm install
npm run dev
```

A Vite alapértelmezett címe `http://localhost:5173`, az API alapértelmezett címe `https://localhost:7192/api`. Eltérő API-címhez állítsd be a `VITE_API_BASE_URL` környezeti változót, például:

```powershell
$env:VITE_API_BASE_URL = "https://localhost:7192/api"
npm run dev
```

A böngészőnek megbíznia kell az ASP.NET Core HTTPS fejlesztői tanúsítványában. A kliens a hitelesítési sütiket nem olvassa és nem tárolja JavaScriptből; a módosító kérésekhez szükséges CSRF-token memóriában marad.

Főbb vendégfunkciók: szabad szobák keresése, fiók létrehozása és belépés, foglalás, saját foglalások megtekintése és lemondása, profil- és jelszómódosítás, értékelés leadása. Az adminfelületen foglalások állapotai kezelhetők, szobák létrehozhatók, szerkeszthetők és törölhetők, szobatípusok létrehozhatók és törölhetők, vendégadatok módosíthatók és vendégek törölhetők, értékelések törölhetők, felhasználói szerepkörök módosíthatók, valamint a vezérlőpulton árbevételi és kihasználtsági grafikonok tekinthetők meg. A szobatípusok szerkesztésére van adminisztrátori API-végpont, de a jelenlegi webes adminfelületen nincs hozzá szerkesztő űrlap.

A regisztrációs felület legalább 8 karaktert jelez, de a backend tényleges jelszóházirendje legalább 12 karaktert, továbbá számot, kis- és nagybetűt, valamint speciális karaktert követel meg.

Frontend-ellenőrzés:

```powershell
cd panzio
npm run build
npm run lint
```


## Teszteléshez: 

 
Guest:  
    - Email: sanyi@gmail.com
    - Password: SanyiMore_1234

    (Újat is létre lehet hozni)


Admin:
    - Admin: 
        ☼ Email: admin@admin.com
        ☼ Password: Admin?admin123
    - Kadar:
        ☼ Email: kadar@gmail.com
        ☼ Password: Kadar_admin_1234



## Önértékelés

A projekt fejlesztése során Móré Sándor az adatbázis kialakításán, valamint az adatok kezeléséhez szükséges modellek és DTO-k elkészítésén dolgozott. Kádár Benedek László a controllerek és a weboldal kialakításáért felelt, így az API működése és a felhasználói felület is a projekt részeként készülhetett el. Bár a feladatokat megosztottuk, a munkát nem külön-külön végeztük: rendszeresen egyeztettünk, közösen ötleteltünk és terveztünk, valamint együtt alakítottuk ki a rendszer felépítését. A fejlesztés során segítettünk egymásnak a kódírásban és a felmerülő problémák megoldásában. Úgy gondoljuk, hogy a folyamatos együttműködésnek köszönhetően a különböző részek összehangoltan álltak össze egy teljes rendszerré.