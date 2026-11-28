// Animal Farm - the Main that CI uses in place of yours.
#nullable disable

public static class FarmCiMain
{
    public static int Main()
    {
        return FarmKit.Runner.RunForCi();
    }
}
