# Timber & Iron (3D axe throwing)

Unity 6000.6.12f1, C#, Windows.

## Play
Download it from https://wilbrown.net/timberandiron/, or run `Build\AxeThrowing.exe` after building.

- Mouse: aim
- Hold left button: wind up. Release: throw
- Right click: cancel a wind-up
- H: show or hide the green "stick zone" on the power meter
- Esc: back to title (quits from the title)

Ten throws at 4 m, 5 m and 6.5 m. Rings score 6, 4, 3, 2, 1; the blue dots score 8.

## Develop
1. Add this folder in Unity Hub and open `Assets/Scenes/Main.unity`.
2. In Unity: Edit > Preferences > External Tools > External Script Editor > Visual Studio 2026.
3. Double-click any script to open the solution, or open `AxeThrowing.sln`.
4. Rebuild the game from the menu: Axe Throwing > Build Windows Game.

| File | Contents |
| --- | --- |
| `Assets/Scripts/ThrowMath.cs` | Flight, rotation and scoring rules (tune difficulty here) |
| `Assets/Scripts/Game.cs` | Match flow, input, HUD |
| `Assets/Scripts/Arena.cs` | Lane, lights, target stand |
| `Assets/Scripts/Art.cs` | Axe mesh and generated textures |
| `Assets/Scripts/Sounds.cs` | Generated sound effects |
| `Assets/Editor/ProjectSetup.cs` | Scene setup and build menu |
