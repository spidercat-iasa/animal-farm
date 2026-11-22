// Animal Farm - the tester.
//
// This file does not compile yet: there is no NodeList<T>. You write it, in a file of your own,
// over the Node<T> in Node.cs. The animals are in Animals.cs.
// Do not change the files in this folder. When the last line says "All ok.", you are done.
#nullable disable   // ignore this line

using System;

public class Program
{
    public static void Main()
    {
        EmptyFarm();
        AnimalsArrive();
        EveryoneLeavesAndComesBack();
        LeavingFromTheEnd();
        AllAnimalsAreEqual();
        TwoFarms();
        CountingLegs();
        NotOnlyAnimals();
        ABigFarm();

        Console.WriteLine();
        Console.WriteLine(failed == 0 ? "All ok." : failed + " FAILED.");
    }

    // ---- 1 --------------------------------------------------------------------------------
    static void EmptyFarm()
    {
        Title("1. An empty farm");
        NodeList<Animal> farm = new NodeList<Animal>();

        Check("IsEmpty", farm.IsEmpty(), true);
        Check("Length", farm.Length(), 0);
        Check("ToString", farm.ToString(), "[]");
    }

    // ---- 2 --------------------------------------------------------------------------------
    static void AnimalsArrive()
    {
        Title("2. Animals arrive");
        NodeList<Animal> farm = new NodeList<Animal>();
        Animal boxer = new Horse("Boxer", "brown", 950);
        Animal moses = new Raven("Moses", "black", 1);
        Animal napoleon = new Pig("Napoleon", "black", 160);
        Animal clover = new Horse("Clover", "bay", 700);

        farm.AddLast(boxer);
        Check("one animal: IsEmpty", farm.IsEmpty(), false);
        Check("one animal: GetFirst", farm.GetFirst(), boxer);
        Check("one animal: GetLast", farm.GetLast(), boxer);
        Check("one animal: ToString", farm.ToString(), "[Boxer]");

        farm.AddLast(moses);
        farm.AddFirst(napoleon);                    // pigs go first
        farm.AddLast(clover);
        Check("four animals: ToString", farm.ToString(), "[Napoleon, Boxer, Moses, Clover]");
        Check("four animals: Length", farm.Length(), 4);
        Check("four animals: GetFirst", farm.GetFirst(), napoleon);
        Check("four animals: GetLast", farm.GetLast(), clover);

        NodeList<Animal> other = new NodeList<Animal>();
        other.AddFirst(moses);                      // AddFirst into an empty farm
        other.AddLast(boxer);
        Check("AddFirst then AddLast", other.ToString(), "[Moses, Boxer]");
        Check("AddFirst then AddLast: GetLast", other.GetLast(), boxer);
    }

    // ---- 3 --------------------------------------------------------------------------------
    static void EveryoneLeavesAndComesBack()
    {
        Title("3. Everyone leaves, then some come back");
        NodeList<Animal> farm = new NodeList<Animal>();
        Animal boxer = new Horse("Boxer", "brown", 950);
        Animal moses = new Raven("Moses", "black", 1);
        Animal snowball = new Pig("Snowball", "white", 140);
        farm.AddLast(snowball);
        farm.AddLast(boxer);
        farm.AddLast(moses);

        Check("RemoveFirst returns", farm.RemoveFirst(), snowball);
        Check("after one left", farm.ToString(), "[Boxer, Moses]");
        Check("Length", farm.Length(), 2);
        Check("RemoveFirst returns", farm.RemoveFirst(), boxer);
        Check("RemoveFirst returns", farm.RemoveFirst(), moses);
        Check("all left: IsEmpty", farm.IsEmpty(), true);
        Check("all left: Length", farm.Length(), 0);
        Check("all left: ToString", farm.ToString(), "[]");

        farm.AddLast(boxer);                        // the farm was full once, and is empty now
        Check("Boxer is back", farm.ToString(), "[Boxer]");
        Check("Boxer is back: GetFirst", farm.GetFirst(), boxer);
        Check("Boxer is back: GetLast", farm.GetLast(), boxer);
        farm.AddLast(moses);
        Check("Moses is back", farm.ToString(), "[Boxer, Moses]");
        Check("Moses is back: Length", farm.Length(), 2);
    }

    // ---- 4 --------------------------------------------------------------------------------
    static void LeavingFromTheEnd()
    {
        Title("4. Leaving from the end");
        NodeList<Animal> farm = new NodeList<Animal>();
        Animal boxer = new Horse("Boxer", "brown", 950);
        Animal moses = new Raven("Moses", "black", 1);
        Animal clover = new Horse("Clover", "bay", 700);
        farm.AddLast(boxer);
        farm.AddLast(moses);
        farm.AddLast(clover);

        Check("RemoveLast returns", farm.RemoveLast(), clover);
        Check("after one left", farm.ToString(), "[Boxer, Moses]");
        Check("GetLast", farm.GetLast(), moses);
        farm.AddLast(clover);                       // right after a RemoveLast
        Check("Clover is back", farm.ToString(), "[Boxer, Moses, Clover]");

        Check("RemoveLast returns", farm.RemoveLast(), clover);
        Check("RemoveLast returns", farm.RemoveLast(), moses);
        Check("one animal: GetFirst", farm.GetFirst(), boxer);
        Check("one animal: GetLast", farm.GetLast(), boxer);
        Check("RemoveLast returns", farm.RemoveLast(), boxer);      // the only one
        Check("all left: IsEmpty", farm.IsEmpty(), true);
        Check("all left: Length", farm.Length(), 0);

        farm.AddFirst(moses);
        farm.AddLast(boxer);
        Check("two are back", farm.ToString(), "[Moses, Boxer]");
    }

    // ---- 5 --------------------------------------------------------------------------------
    static void AllAnimalsAreEqual()
    {
        Title("5. All animals are equal");
        NodeList<Animal> farm = new NodeList<Animal>();
        Animal napoleon = new Pig("Napoleon", "black", 160);
        Animal boxer = new Horse("Boxer", "brown", 950);
        Animal moses = new Raven("Moses", "black", 1);
        Animal impostor = new Pig("Napoleon", "black", 160);      // another pig, same name

        Check("empty farm: IsContains", farm.IsContains(boxer), false);
        farm.AddLast(napoleon);
        farm.AddLast(boxer);
        Check("the first one", farm.IsContains(napoleon), true);
        Check("the last one", farm.IsContains(boxer), true);
        Check("never arrived", farm.IsContains(moses), false);
        Check("same name, another pig", farm.IsContains(impostor), false);

        farm.RemoveFirst();
        Check("Napoleon left", farm.IsContains(napoleon), false);
    }

    // ---- 6 --------------------------------------------------------------------------------
    static void TwoFarms()
    {
        Title("6. Two farms, and one farm with two names");
        NodeList<Animal> manor = new NodeList<Animal>();
        NodeList<Animal> pinchfield = new NodeList<Animal>();
        Animal boxer = new Horse("Boxer", "brown", 950);
        Animal moses = new Raven("Moses", "black", 1);
        Animal napoleon = new Pig("Napoleon", "black", 160);

        manor.AddLast(boxer);
        Check("the other farm is still empty", pinchfield.IsEmpty(), true);
        Check("the other farm: Length", pinchfield.Length(), 0);
        pinchfield.AddLast(moses);
        Check("manor", manor.ToString(), "[Boxer]");
        Check("pinchfield", pinchfield.ToString(), "[Moses]");

        NodeList<Animal> animalFarm = manor;      // the same farm, renamed
        animalFarm.AddFirst(napoleon);
        Check("seen through the old name", manor.ToString(), "[Napoleon, Boxer]");
        Check("seen through the old name: GetFirst", manor.GetFirst(), napoleon);
        manor.RemoveFirst();
        manor.RemoveFirst();
        Check("emptied through the old name", animalFarm.IsEmpty(), true);
    }

    // ---- 7 --------------------------------------------------------------------------------
    // The sum of the legs of all the animals. The farm is the same after as before.
    static int TotalLegs(NodeList<Animal> farm)
    {
        int sum = 0;
        int n = farm.Length();
        for (int i = 0; i < n; i++)
        {
            Animal a = farm.RemoveFirst();
            sum += a.Legs();
            farm.AddLast(a);
        }
        return sum;
    }

    static void CountingLegs()
    {
        Title("7. Four legs good, two legs bad");
        NodeList<Animal> farm = new NodeList<Animal>();
        Check("empty farm: TotalLegs", TotalLegs(farm), 0);

        farm.AddLast(new Pig("Squealer", "pink", 90));
        farm.AddLast(new Raven("Moses", "black", 1));
        farm.AddLast(new Horse("Mollie", "white", 500));
        Check("TotalLegs", TotalLegs(farm), 10);
        Check("the farm after TotalLegs", farm.ToString(), "[Squealer, Moses, Mollie]");
        Check("Length after TotalLegs", farm.Length(), 3);
        Check("the last one says", farm.GetLast().Sound(), "Neigh");
        Check("the first one says", farm.GetFirst().Sound(), "Oink");
    }

    // ---- 8 --------------------------------------------------------------------------------
    static void NotOnlyAnimals()
    {
        Title("8. Not only animals");
        NodeList<int> numbers = new NodeList<int>();
        numbers.AddLast(7);
        numbers.AddLast(0);
        numbers.AddFirst(-3);
        Check("ints: ToString", numbers.ToString(), "[-3, 7, 0]");
        Check("ints: IsContains(0)", numbers.IsContains(0), true);
        Check("ints: IsContains(5)", numbers.IsContains(5), false);
        Check("ints: RemoveLast", numbers.RemoveLast(), 0);
        Check("ints: GetLast", numbers.GetLast(), 7);

        NodeList<string> commandments = new NodeList<string>();
        commandments.AddLast("No animal shall sleep in a bed");
        commandments.AddLast("with sheets");
        Check("strings: Length", commandments.Length(), 2);
        Check("strings: IsContains", commandments.IsContains("with " + "sheets"), true);
    }

    // ---- 9 --------------------------------------------------------------------------------
    static void ABigFarm()
    {
        Title("9. A big farm");
        const int N = 50000;
        NodeList<int> farm = new NodeList<int>();
        System.Diagnostics.Stopwatch watch = new System.Diagnostics.Stopwatch();

        watch.Restart();
        for (int i = 0; i < N; i++)
            farm.AddLast(i);
        Timed(N + " x AddLast", watch);

        watch.Restart();
        long sum = 0;
        for (int i = 0; i < N; i++)
            sum += farm.Length() + farm.GetLast();
        Timed(N + " x Length and GetLast", watch);
        Check("the sum", sum, 2L * N * N - N);

        watch.Restart();
        for (int i = 0; i < N; i++)
            farm.AddLast(farm.RemoveFirst());
        Timed(N + " x RemoveFirst and AddLast", watch);
        Check("GetFirst after a full round", farm.GetFirst(), 0);
        Check("GetLast after a full round", farm.GetLast(), N - 1);

        watch.Restart();
        for (int i = 0; i < 1000; i++)
            farm.RemoveLast();
        Timed("1000 x RemoveLast", watch);
        Check("Length", farm.Length(), N - 1000);
    }

    // ---- the checking machinery -------------------------------------------------------------
    static int failed = 0;

    static void Title(string title)
    {
        Console.WriteLine();
        Console.WriteLine(title);
    }

    static void Check(string what, object actual, object expected)
    {
        if (Equals(actual, expected))
            Console.WriteLine("  ok    " + what);
        else
        {
            failed++;
            Console.WriteLine("  FAIL  " + what + ": expected " + expected + ", got " + actual);
        }
    }

    static void Timed(string what, System.Diagnostics.Stopwatch watch)
    {
        Console.WriteLine("  ....  " + what + ": " + watch.ElapsedMilliseconds + " ms");
    }
}

