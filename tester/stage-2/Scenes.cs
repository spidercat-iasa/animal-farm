// Animal Farm - the scenes of stage 2: the feeding line.
//
// A scene is a morning, written as plain code: animals arrive one by one, and each joins the line
// in its own way, through the JoinLine of its class. After every arrival the tester compares the
// line with what the story says it should be. A scene stops at the first thing that goes wrong.
//
// The horses and the raven are given. The sheep, the pigs, the dogs and Napoleon are yours; a
// scene is locked until the classes it needs exist. The cows are the bonus.
#nullable disable

namespace FarmKit
{
    using System;

    public static class Stage2
    {
        public static void Describe(StagePlan stage)
        {
            stage.Scene("PoliteAnimals", "Polite animals", PoliteAnimals);
            stage.Scene("APigArrives", "A pig arrives", APigArrives);
            stage.Scene("PigsBehindPigs", "Pigs behind pigs", PigsBehindPigs);
            stage.Scene("TheDog", "The dog", TheDog);
            stage.Scene("NapoleonArrives", "Napoleon", NapoleonArrives);
            stage.Scene("AfterNapoleon", "After Napoleon", AfterNapoleon);
            stage.Scene("AWholeMorning", "A whole morning", AWholeMorning);
            stage.Bonus("TheCows", "The cows", TheCows);
        }

        // ---- the cast ------------------------------------------------------------------------
        static Animal Sheep(Scene scene, string name, int weight) { return Farm.Make(scene, "Sheep", "Animal", name, "white", weight); }
        static Animal Pig(Scene scene, string name, int weight) { return Farm.Make(scene, "Pig", "Animal", name, "pink", weight); }
        static Animal Dog(Scene scene, string name) { return Farm.Make(scene, "Dog", "Animal", name, "black", 30); }
        static Animal Napoleon(Scene scene) { return Farm.Make(scene, "Napoleon", "Pig"); }
        static Animal Cow(Scene scene, string name, int weight) { return Farm.Make(scene, "Cow", "Animal", name, "brown", weight); }
        static Animal MadCow(Scene scene, string name, int weight) { return Farm.Make(scene, "MadCow", "Cow", name, "white", weight); }

        // ---- 1 ----------------------------------------------------------------------------
        static void PoliteAnimals(Scene scene)
        {
            FeedingLine line = new FeedingLine(scene, "line");
            Animal boxer = new Horse("Boxer", "brown", 950);
            Animal moses = new Raven("Moses", "black", 1);

            line.Arrives(boxer);                        // the first one, into an empty line
            line.Arrives(moses);
            Animal dolly = Sheep(scene, "Dolly", 60);   // a sheep needs no JoinLine of its own
            line.Arrives(dolly);
            line.Arrives(Sheep(scene, "Muriel", 55));
        }

        // ---- 2 ----------------------------------------------------------------------------
        static void APigArrives(Scene scene)
        {
            FeedingLine line = new FeedingLine(scene, "line");
            Animal squealer = Pig(scene, "Squealer", 120);

            line.Arrives(squealer);                     // a pig into an empty line
            line.Empties();

            line.Arrives(new Horse("Boxer", "brown", 950));
            line.Arrives(new Raven("Moses", "black", 1));
            line.Arrives(Sheep(scene, "Dolly", 60));
            line.Arrives(squealer);                     // to the front; the others keep their order
            line.Arrives(new Horse("Clover", "bay", 700));
        }

        // ---- 3 ----------------------------------------------------------------------------
        static void PigsBehindPigs(Scene scene)
        {
            FeedingLine line = new FeedingLine(scene, "line");
            Animal squealer = Pig(scene, "Squealer", 120);
            Animal snowball = Pig(scene, "Snowball", 140);
            Animal minimus = Pig(scene, "Minimus", 100);

            line.Arrives(new Horse("Boxer", "brown", 950));
            line.Arrives(squealer);
            line.Arrives(new Raven("Moses", "black", 1));
            line.Arrives(snowball);                     // behind Squealer, in front of Boxer
            line.Arrives(minimus);                      // behind both pigs
            line.Empties();

            line.Arrives(snowball);                     // a line of pigs only
            line.Arrives(minimus);
            line.Arrives(squealer);
        }

        // ---- 4 ----------------------------------------------------------------------------
        static void TheDog(Scene scene)
        {
            FeedingLine line = new FeedingLine(scene, "line");
            Animal jessie = Dog(scene, "Jessie");
            Animal bluebell = Dog(scene, "Bluebell");

            line.Arrives(jessie);                       // an empty line: nobody to throw out
            line.Empties();

            line.Arrives(new Horse("Boxer", "brown", 950));
            line.Arrives(jessie);                       // a line of one: Boxer is out
            line.Empties();

            line.Arrives(new Horse("Clover", "bay", 700));
            line.Arrives(Sheep(scene, "Dolly", 60));
            line.Arrives(new Raven("Moses", "black", 1));
            line.Arrives(jessie);                       // Moses is out, the others keep their order
            line.Arrives(bluebell);                     // and now Jessie is out
        }

        // ---- 5 ----------------------------------------------------------------------------
        static void NapoleonArrives(Scene scene)
        {
            FeedingLine line = new FeedingLine(scene, "line");
            Animal napoleon = Napoleon(scene);
            Animal boxer = new Horse("Boxer", "brown", 950);

            line.Arrives(napoleon);                     // an empty line
            line.Empties();

            line.Arrives(boxer);
            line.Arrives(napoleon);                     // a line of one
            line.Empties();

            line.Arrives(boxer);
            line.Arrives(Sheep(scene, "Dolly", 60));
            line.Arrives(new Raven("Moses", "black", 1));
            line.Arrives(new Horse("Clover", "bay", 700));
            line.Arrives(napoleon);                     // the last is first, and Napoleon before all
        }

        // ---- 6 ----------------------------------------------------------------------------
        static void AfterNapoleon(Scene scene)
        {
            FeedingLine line = new FeedingLine(scene, "line");

            line.Arrives(new Horse("Boxer", "brown", 950));
            line.Arrives(Sheep(scene, "Dolly", 60));
            line.Arrives(Napoleon(scene));
            line.Arrives(Pig(scene, "Squealer", 120));  // behind Napoleon: he is a pig too
            line.Arrives(new Raven("Moses", "black", 1));
            line.Arrives(Dog(scene, "Jessie"));         // Moses is out
            line.Arrives(Pig(scene, "Snowball", 140));  // behind Napoleon and Squealer
        }

        // ---- 7 ----------------------------------------------------------------------------
        // The same animals on two mornings. Only the order they arrive in is different.
        static void AWholeMorning(Scene scene)
        {
            FeedingLine line = new FeedingLine(scene, "line");
            Animal boxer = new Horse("Boxer", "brown", 950);
            Animal moses = new Raven("Moses", "black", 1);
            Animal dolly = Sheep(scene, "Dolly", 60);
            Animal squealer = Pig(scene, "Squealer", 120);
            Animal snowball = Pig(scene, "Snowball", 140);
            Animal jessie = Dog(scene, "Jessie");
            Animal napoleon = Napoleon(scene);

            line.Arrives(dolly);
            line.Arrives(squealer);
            line.Arrives(boxer);
            line.Arrives(jessie);
            line.Arrives(moses);
            line.Arrives(napoleon);
            line.Arrives(snowball);
            line.Empties();

            line.Arrives(napoleon);
            line.Arrives(moses);
            line.Arrives(snowball);
            line.Arrives(boxer);
            line.Arrives(dolly);
            line.Arrives(jessie);
            line.Arrives(squealer);
        }

        // ---- the bonus ----------------------------------------------------------------------
        // A cow stands in front of the first animal lighter than she is. A mad cow stands right
        // behind the last animal heavier than she is. Almost the same, and not the same.
        static void TheCows(Scene scene)
        {
            FeedingLine line = new FeedingLine(scene, "line");
            Animal daisy = Cow(scene, "Daisy", 500);
            Animal boxer = new Horse("Boxer", "brown", 950);
            Animal clover = new Horse("Clover", "bay", 700);
            Animal mollie = new Horse("Mollie", "white", 500);
            Animal moses = new Raven("Moses", "black", 1);

            line.Arrives(daisy);                        // an empty line
            line.Empties();

            line.Arrives(boxer);
            line.Arrives(clover);
            line.Arrives(daisy);                        // nobody lighter: to the end
            line.Empties();

            line.Arrives(moses);
            line.Arrives(boxer);
            line.Arrives(daisy);                        // Moses is the first lighter one
            line.Empties();

            line.Arrives(boxer);
            line.Arrives(mollie);
            line.Arrives(moses);
            line.Arrives(daisy);                        // Mollie weighs the same: Daisy stands behind her
            line.Empties();

            Animal buttercup = MadCow(scene, "Buttercup", 500);
            line.Arrives(buttercup);                    // an empty line
            line.Empties();

            line.Arrives(moses);
            line.Arrives(mollie);
            line.Arrives(buttercup);                    // nobody heavier: she stands first
            line.Empties();

            line.Arrives(moses);
            line.Arrives(boxer);
            line.Arrives(clover);
            line.Arrives(mollie);
            line.Arrives(daisy);                        // the cow: in front of Moses
            line.Arrives(buttercup);                    // the mad cow: right behind Clover
        }
    }
}
