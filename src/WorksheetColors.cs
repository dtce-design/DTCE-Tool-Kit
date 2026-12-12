using System.Drawing;
namespace BeamScheduleFormatter {
static class WorksheetColors {
 /* inputs and computed cells clearly apart in every table (owner, 21 November 2026: "di ko naman na makita if anong cell ang input lang
    at cell na automatic computation"): pale yellow = you type here, pale green-grey = computed by the app */
 /* the mock-up (owner, 11 December 2026: "Gayahin yung mockup to the dot"; supersedes the yellow inputs of 21 November): you type in white cells,
    computed cells are the light system fill - inputs and computed cells still clearly apart */
 internal static Color Input {get{return DesktopAppearance.Palette.Surface;}}
 /* only the input cells are coloured (owner, 21 November 2026: "input cells lang ang may color"); computed cells stay plain */
 internal static Color Output {get{return DesktopAppearance.Palette.Dark?Color.FromArgb(36,36,38):Color.FromArgb(243,243,246);}}
 internal static Color Selection {get{return DesktopAppearance.Palette.Selected;}}
 internal static Color Focus {get{return DesktopAppearance.Palette.Accent;}}
}
}
