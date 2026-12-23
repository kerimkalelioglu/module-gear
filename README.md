# Module Gear

A tiny, portable Windows tool for involute spur gears with a metric module.
Enter the module, number of teeth, pressure angle and profile shift. The program draws the true tooth shape with every dimension labelled and lists all values in a table.

![screenshot](docs/screenshot.png)

- **One small .exe.** No installation and no internet connection needed. It runs on Windows 10 and 11 out of the box, using the .NET Framework 4 that ships with Windows.
- **Built-in standards.** Module series follow DIN 780 / ISO 54 (series 1 and 2, 0.2 to 50) and the basic rack follows ISO 53 (ha = 1·m, hf = 1.25·m, ρf = 0.38·m). The program also warns about undercut and pointed teeth.
- Sister programs: [Metric Thread Profile](https://github.com/kerimkalelioglu/metric-thread-profile) and [Module Worm](https://github.com/kerimkalelioglu/module-worm).

## Download

Get `ModuleGear.exe` from the [Releases](../../releases) page and double-click it.

## Shown values

| Symbol | Meaning | Formula |
|---|---|---|
| d | Pitch (reference) diameter | m·z |
| da | Tip diameter (blank) | d + 2·m·(1 + x) |
| df | Root diameter | d − 2·m·(1.25 − x) |
| db | Base circle diameter | d·cos α |
| ha, hf, h | Addendum, dedendum, whole depth | m(1+x), m(1.25−x), 2.25·m |
| p, pb | Circular pitch, base pitch | π·m, p·cos α |
| s, e | Tooth thickness / space width on d | m(π/2 + 2x·tan α), p − s |
| sa | Tooth thickness at the tip | |
| c, ρf | Bottom clearance, root fillet radius | 0.25·m, 0.38·m |
| k, Wk | Teeth spanned, span measurement | m·cos α·[π(k − 0.5) + z·inv α] + 2xm·sin α |
| dp, Md | Pin diameter, dimension over two pins | dp ≈ 1.728·m |
| s̄c, h̄c | Chordal tooth thickness and height (gear tooth caliper) | d·sin ψ, ha + d/2·(1 − cos ψ) |
| z min | Fewest teeth without undercut | 2(1 − x)/sin²α |

Values are nominal dimensions without tolerances.

You can also start it from the command line: `ModuleGear.exe <m> <z> [α] [x]`, e.g. `ModuleGear.exe 2 20 20 0`

## Building from source

No SDK required. Run `build.bat`. It compiles `src/ModuleGear.cs` with the C# compiler included in Windows.

## License

[GNU GPL v3](LICENSE). You may use, copy, modify and even sell this software freely. If you distribute a modified version, or a product built on it, you must publish its complete source code under the same license.
