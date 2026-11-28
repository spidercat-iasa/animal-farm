// Animal Farm - the scenes of stage 1: the farm's register, a NodeList<T> of animals.
//
// A scene is a few calls on your list, written as plain code. The tester applies every call to
// its own model of a line as well, so each call is checked: what it answers, and what the list
// reads afterwards. A scene stops at the first thing that goes wrong.
#nullable disable

namespace FarmKit
{
    using System;

    public static class Stage1
    {
        public static void Describe(StagePlan stage)
        {
            stage.Scene("EmptyFarm", "An empty farm", EmptyFarm);
            stage.Scene("AnimalsArrive", "Animals arrive", AnimalsArrive);
            stage.Scene("EveryoneLeavesAndComesBack", "Everyone leaves, then some come back", EveryoneLeavesAndComesBack);
            stage.Scene("LeavingFromTheEnd", "Leaving from the end", LeavingFromTheEnd);
            stage.Scene("AllAnimalsAreEqual", "All animals are equal", AllAnimalsAreEqual);
            stage.Scene("TwoFarms", "Two farms, and one farm with two names", TwoFarms);
            stage.Scene("CountingLegs", "Four legs good, two legs bad", CountingLegs);
            stage.Scene("NotOnlyAnimals", "Not only animals", NotOnlyAnimals);
            stage.Scene("ABigFarm", "A big farm", ABigFarm, 90);
        }

        // Your NodeList<T>, holding values of the given type, beside the tester's model of a line.
        static dynamic Line(Scene scene, string name, Type of)
        {
            return scene.New(name, new LineModel(), "NodeList", of);
        }

        // ---- 1 ----------------------------------------------------------------------------
        static void EmptyFarm(Scene scene)
        {
            dynamic farm = Line(scene, "farm", typeof(Animal));

            farm.IsEmpty();
            farm.Length();
            farm.ToString();
        }

        // ---- 2 ----------------------------------------------------------------------------
        static void AnimalsArrive(Scene scene)
        {
            dynamic farm = Line(scene, "farm", typeof(Animal));
            Animal boxer = new Horse("Boxer", "brown", 950);
            Animal moses = new Raven("Moses", "black", 1);
            Animal napoleon = new Pig("Napoleon", "black", 160);
            Animal clover = new Horse("Clover", "bay", 700);

            farm.AddLast(boxer);
            farm.IsEmpty();
            farm.GetFirst();
            farm.GetLast();
            farm.ToString();

            farm.AddLast(moses);
            farm.AddFirst(napoleon);                    // pigs go first
            farm.AddLast(clover);
            farm.ToString();
            farm.Length();
            farm.GetFirst();
            farm.GetLast();

            dynamic other = Line(scene, "other", typeof(Animal));
            other.AddFirst(moses);                      // AddFirst into an empty farm
            other.AddLast(boxer);
            other.ToString();
            other.GetLast();
        }

        // ---- 3 ----------------------------------------------------------------------------
        static void EveryoneLeavesAndComesBack(Scene scene)
        {
            dynamic farm = Line(scene, "farm", typeof(Animal));
            Animal boxer = new Horse("Boxer", "brown", 950);
            Animal moses = new Raven("Moses", "black", 1);
            Animal snowball = new Pig("Snowball", "white", 140);
            farm.AddLast(snowball);
            farm.AddLast(boxer);
            farm.AddLast(moses);

            farm.RemoveFirst();
            farm.ToString();
            farm.Length();
            farm.RemoveFirst();
            farm.RemoveFirst();
            farm.IsEmpty();
            farm.Length();
            farm.ToString();

            farm.AddLast(boxer);                        // the farm was full once, and is empty now
            farm.ToString();
            farm.GetFirst();
            farm.GetLast();
            farm.AddLast(moses);
            farm.ToString();
            farm.Length();
        }

        // ---- 4 ----------------------------------------------------------------------------
        static void LeavingFromTheEnd(Scene scene)
        {
            dynamic farm = Line(scene, "farm", typeof(Animal));
            Animal boxer = new Horse("Boxer", "brown", 950);
            Animal moses = new Raven("Moses", "black", 1);
            Animal clover = new Horse("Clover", "bay", 700);
            farm.AddLast(boxer);
            farm.AddLast(moses);
            farm.AddLast(clover);

            farm.RemoveLast();
            farm.ToString();
            farm.GetLast();
            farm.AddLast(clover);                       // right after a RemoveLast
            farm.ToString();

            farm.RemoveLast();
            farm.RemoveLast();
            farm.GetFirst();
            farm.GetLast();
            farm.RemoveLast();                          // the only one
            farm.IsEmpty();
            farm.Length();

            farm.AddFirst(moses);
            farm.AddLast(boxer);
            farm.ToString();
        }

        // ---- 5 ----------------------------------------------------------------------------
        static void AllAnimalsAreEqual(Scene scene)
        {
            dynamic farm = Line(scene, "farm", typeof(Animal));
            Animal napoleon = new Pig("Napoleon", "black", 160);
            Animal boxer = new Horse("Boxer", "brown", 950);
            Animal moses = new Raven("Moses", "black", 1);
            Animal impostor = new Pig("Napoleon", "black", 160);      // another pig, same name

            farm.IsContains(boxer);                     // an empty farm
            farm.AddLast(napoleon);
            farm.AddLast(boxer);
            farm.IsContains(napoleon);                  // the first one
            farm.IsContains(boxer);                     // the last one
            farm.IsContains(moses);                     // never arrived
            farm.IsContains(impostor);                  // same name, another pig

            farm.RemoveFirst();
            farm.IsContains(napoleon);                  // Napoleon left
        }

        // ---- 6 ----------------------------------------------------------------------------
        static void TwoFarms(Scene scene)
        {
            dynamic manor = Line(scene, "manor", typeof(Animal));
            dynamic pinchfield = Line(scene, "pinchfield", typeof(Animal));
            Animal boxer = new Horse("Boxer", "brown", 950);
            Animal moses = new Raven("Moses", "black", 1);
            Animal napoleon = new Pig("Napoleon", "black", 160);

            manor.AddLast(boxer);
            pinchfield.IsEmpty();                       // the other farm is still empty
            pinchfield.Length();
            pinchfield.AddLast(moses);
            manor.ToString();
            pinchfield.ToString();

            dynamic animalFarm = manor;                 // the same farm, renamed
            scene.Alias("animalFarm", manor);
            animalFarm.AddFirst(napoleon);
            manor.ToString();
            manor.GetFirst();
            manor.RemoveFirst();
            manor.RemoveFirst();
            animalFarm.IsEmpty();
        }

        // ---- 7 ----------------------------------------------------------------------------
        // The sum of the legs of all the animals. The farm is the same after as before.
        static int TotalLegs(dynamic farm)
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

        static void CountingLegs(Scene scene)
        {
            dynamic farm = Line(scene, "farm", typeof(Animal));
            scene.Check("TotalLegs of an empty farm", TotalLegs(farm), 0);

            farm.AddLast(new Pig("Squealer", "pink", 90));
            farm.AddLast(new Raven("Moses", "black", 1));
            farm.AddLast(new Horse("Mollie", "white", 500));
            scene.Check("TotalLegs", TotalLegs(farm), 10);
            farm.ToString();
            farm.Length();
            Animal last = farm.GetLast();
            scene.Check("What the last one says", last.Sound(), "Neigh");
            Animal first = farm.GetFirst();
            scene.Check("What the first one says", first.Sound(), "Oink");
        }

        // ---- 8 ----------------------------------------------------------------------------
        static void NotOnlyAnimals(Scene scene)
        {
            dynamic numbers = Line(scene, "numbers", typeof(int));
            numbers.AddLast(7);
            numbers.AddLast(0);
            numbers.AddFirst(-3);
            numbers.ToString();
            numbers.IsContains(0);
            numbers.IsContains(5);
            numbers.RemoveLast();
            numbers.GetLast();

            dynamic commandments = Line(scene, "commandments", typeof(string));
            commandments.AddLast("No animal shall sleep in a bed");
            commandments.AddLast("with sheets");
            commandments.Length();
            string sameWords = new string("with sheets".ToCharArray());     // equal text, another object
            commandments.IsContains(sameWords);
        }

        // ---- 9 ----------------------------------------------------------------------------
        // Thousands of animals. Every call is still checked, but only the totals are logged.
        static void ABigFarm(Scene scene)
        {
            const int N = 50000;
            dynamic farm = Line(scene, "farm", typeof(int));

            scene.Quietly(N + " x AddLast", delegate
            {
                for (int i = 0; i < N; i++)
                    farm.AddLast(i);
            });
            scene.Quietly(N + " x Length and GetLast", delegate
            {
                for (int i = 0; i < N; i++)
                {
                    farm.Length();
                    farm.GetLast();
                }
            });
            scene.Quietly(N + " x RemoveFirst and AddLast", delegate
            {
                for (int i = 0; i < N; i++)
                    farm.AddLast(farm.RemoveFirst());
            });
            farm.GetFirst();
            farm.GetLast();
            scene.Quietly("1000 x RemoveLast", delegate
            {
                for (int i = 0; i < 1000; i++)
                    farm.RemoveLast();
            });
            farm.Length();
        }
    }
}
