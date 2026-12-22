public class MoreSkullsRules
{
    // 10288 completion is NOT the prerequisite: it is itself a repeatable reward quest.
    public static int Quest(bool storyComplete, bool member) => !storyComplete ? 10287 : member ? 10289 : 10288;
    public static (int X, int Y)? SafePoint(string dangerZone) => dangerZone == "A" ? (770,350) : dangerZone == "B" ? (780,420) : null;
    public static bool InDanger(string zone, int x, int y) => zone == "A" ? y >= 390 || x < 721 || x > 832 : zone == "B" && (y < 390 || x < 721 || x > 832);
}
