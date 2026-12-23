# Indoor Flower Beds (RimWorld 1.7)

Bring flowers indoors with beds made from wood, stone or metal. The finer the material, the more beautiful the bed.

## Shapes
- Full bed: fills a tile. Beds of the same material placed side by side join into one big bed.
- Half bed: a narrow bed along a wall.
- Long half bed: the same, two tiles long.
- Small corner bed: a little triangle that closes the corner between two half beds.
- Corner bed: a triangle that tucks into a corner.

Under Furniture: right-click the Flower bed button to choose the shape. Colonists sow the beds with daylilies, roses, ferns, boxwood, snake plants, ivy, bird of paradise or monstera. The green plants grow slowly and last much longer. People in a room with green plants get a mood buff that helps offset cabin fever: +2 from one full-grown bed, +4 from three, +6 from five. It lasts 12 hours after they leave. Flowers do not count.

## Install
Put this folder in `RimWorld/Mods` and enable it in the mod list.

## Build
Needs the .NET 10 SDK:

    dotnet build Source/FlowerBeds -c Release

The DLL is written to `1.7/Assemblies`.

## Scripts
    powershell -ExecutionPolicy Bypass -File scripts/build.ps1
    powershell -ExecutionPolicy Bypass -File scripts/publish.ps1 -DryRun

`publish.ps1` updates the Steam Workshop item with [SteamCMD](https://developer.valvesoftware.com/wiki/SteamCMD). A mod must be uploaded from the game once before it can be updated this way.
