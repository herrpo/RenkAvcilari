# Renk Avcıları (Color Hunters)

A C# Windows Forms game developed as an Object-Oriented Programming (OOP) term project at Sakarya University, featuring a custom Spider-Verse–inspired UI rendered with GDI+.

## Features

* **3 Difficulty Levels:**
* **Easy:** 5×5 grid
* **Medium:** 6×7 grid
* **Hard:** 7×7 grid
*(Grid size, color count, Joker availability, and timer adjust automatically per level.)*


* **3 Cleaner Types:**
* **NormalTemizleyici:** Clears front-row boxes matching its own color (chains automatically if the box behind matches).
* **JokerTemizleyici:** Clears boxes of any color with a lower capacity.
* **BombaTemizleyici:** Single-use cleaner that clears the entire front row regardless of color.


* **Custom GDI+ UI & Animations:** Corner lighting/webs, animated box clearing via `animTimer`, countdown via `sureTimer`, and queue overflow (`+N`) indicator.
* **Keyboard Shortcuts:** `1`–`5` to select active cleaners, `N` to start a new game.
* **End-of-Game Summary:** Displays final score, move count, and rank.

## Project Structure

* `Modules/ITemizleyebilir.cs` — Cleaner interface
* `Modules/Temizleyici.cs` — Abstract base class (encapsulation & shared logic)
* `Modules/NormalTemizleyici.cs` — Color-matching cleaner
* `Modules/JokerTemizleyici.cs` — Wildcard cleaner
* `Modules/BombaTemizleyici.cs` — Single-use row bomb
* `Modules/OyunAlani.cs` — Grid management (`List<Kutu>[]`, `Dictionary<Renk, int>`)
* `Modules/OyunYoneticisi.cs` — Game loop, levels & queue (`List`, `Queue`)
* `Modules/Kutu.cs` — Box model
* `Modules/Renk.cs` — Color enum
* `Modules/Form1.cs` — Main UI, GDI+ rendering & timers
* `Modules/Form1.resx`
* `Properties/`
* `App.config`
* `Form1.Designer.cs`
* `Program.cs`
* `RenkAvcilari.csproj`

## OOP Concepts Applied

* **Abstraction & Inheritance:** `Temizleyici` is an abstract base class implementing `ITemizleyebilir`, inherited by `NormalTemizleyici`, `JokerTemizleyici`, and `BombaTemizleyici`.
* **Polymorphism:** `HedefMi`, `Temizle`, and `GorevBittiMi` are overridden per cleaner type and handled uniformly through `List<Temizleyici>`.
* **Encapsulation:** Internal fields (`renk`, `kapasite`) are private and only modified via controlled methods (`KapasiteAzalt`).
* **Collections:** `List<Kutu>[]` for columns, `Dictionary<Renk, int>` for remaining color counts, `List<Temizleyici>` for active slots, and `Queue<Temizleyici>` for upcoming cleaners.

## How to Run

1. Open `RenkAvcilari.csproj` in **Visual Studio**.
2. Press **F5** (or click **Start**) to build and run the game.

## Author

* **Arian Nabil** — Sakarya University, Information Systems Engineering
