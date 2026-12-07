// Animal Farm - what the scenes of stage 2 are made of: the feeding line, and your animals.
//
// The line is a queue of the tester's own, handed to your animals through IIasaQueue<Animal>, so
// a scene does not depend on how your own queue is built. Your stack and your queue are still at
// work: they are the helpers inside your JoinLine.
// Nothing in this file is yours to write or to change.
#nullable disable

namespace FarmKit
{
    using System;
    using System.Collections.Generic;
    using System.Reflection;

    // Thrown by the tester's queue when Remove or Head is called on an empty line.
    public class EmptyQueueException : Exception
    {
        public EmptyQueueException(string op) : base(op + " was called on an empty queue") { }
    }

    internal class FarmQueue : IIasaQueue<Animal>
    {
        private Queue<Animal> items = new Queue<Animal>();

        public void Insert(Animal x) { this.items.Enqueue(x); }
        public bool IsEmpty() { return this.items.Count == 0; }

        public Animal Remove()
        {
            if (this.items.Count == 0) throw new EmptyQueueException("Remove");
            return this.items.Dequeue();
        }

        public Animal Head()
        {
            if (this.items.Count == 0) throw new EmptyQueueException("Head");
            return this.items.Peek();
        }

        internal List<Animal> Snapshot() { return new List<Animal>(this.items); }
        internal void Clear() { this.items.Clear(); }
    }

    // The feeding line of one scene: the tester's queue, and beside it what the story says the
    // line should be after every arrival.
    public class FeedingLine
    {
        private Scene scene;
        private string name;
        private FarmQueue queue = new FarmQueue();
        private List<Animal> want = new List<Animal>();

        public FeedingLine(Scene scene, string name)
        {
            this.scene = scene;
            this.name = name;
            scene.log.Write(new Json().S("new", name).S("kind", "line").S("class", "FeedingLine").S("of", "Animal"));
            scene.log.Write(State(new Json().S("after", "new").S("on", name)));
        }

        // The animal joins the line in its own way: animal.JoinLine(line). Then the line is compared
        // with what the story says.
        public void Arrives(Animal animal)
        {
            string shown = this.scene.Id(animal) + ".JoinLine(" + this.name + ")";
            this.scene.log.Write(new Json().S("call", "JoinLine").S("by", this.scene.Id(animal)).S("on", this.name)
                .L("args", new List<string> { this.name }));

            Story.Joins(this.want, animal);
            try { animal.JoinLine(this.queue); }
            catch (Exception e) { this.scene.Crash(e, shown); }

            Json after = new Json().S("after", "JoinLine").S("on", this.name);
            List<Animal> got = this.queue.Snapshot();
            bool same = got.Count == this.want.Count;
            for (int i = 0; same && i < got.Count; i++)
                same = object.ReferenceEquals(got[i], this.want[i]);
            State(after);
            if (!same) after.S("fail", "diverged");
            this.scene.log.Write(after);
            if (!same)
                throw new Stop("failed", "After " + this.scene.Id(animal) + " joined, the line should be "
                    + Names(this.want) + "; yours is " + Names(got) + ".");
        }

        // Everyone eats and the line is empty again. This is the tester's doing, not your code.
        public void Empties()
        {
            this.scene.log.Write(new Json().S("call", "Empties").S("by", "").S("on", this.name).L("args", new List<string>()));
            this.queue.Clear();
            this.want.Clear();
            this.scene.log.Write(State(new Json().S("after", "Empties").S("on", this.name)));
        }

        private Json State(Json line)
        {
            return line.L("want", Ids(this.want)).L("got", Ids(this.queue.Snapshot()));
        }

        private List<string> Ids(List<Animal> animals)
        {
            List<string> ids = new List<string>();
            foreach (Animal a in animals) ids.Add(a == null ? "null" : this.scene.Id(a));
            return ids;
        }

        private string Names(List<Animal> animals) { return "[" + string.Join(", ", Ids(animals)) + "]"; }
    }

    // The story's rules, one per kind of animal: where it stands when it joins the line.
    internal static class Story
    {
        // The rule an animal follows is that of its own class, or of the nearest class above it
        // that has one: a Napoleon follows Napoleon's rule, and is still a pig to the others.
        private static bool Is(Animal a, string className)
        {
            for (Type t = a.GetType(); t != null && t != typeof(Animal); t = t.BaseType)
                if (t.Name == className) return true;
            return false;
        }

        public static void Joins(List<Animal> line, Animal a)
        {
            if (Is(a, "Napoleon"))
            {
                line.Reverse();
                line.Insert(0, a);
            }
            else if (Is(a, "Pig"))
            {
                int at = 0;
                while (at < line.Count && Is(line[at], "Pig")) at++;
                line.Insert(at, a);
            }
            else if (Is(a, "Dog"))
            {
                if (line.Count > 0) line.RemoveAt(line.Count - 1);
                line.Add(a);
            }
            else if (Is(a, "MadCow"))
            {
                int at = 0;                                 // right behind the last heavier animal
                for (int i = 0; i < line.Count; i++)
                    if (line[i].GetWeight() > a.GetWeight()) at = i + 1;
                line.Insert(at, a);
            }
            else if (Is(a, "Cow"))
            {
                int at = 0;                                 // in front of the first lighter animal
                while (at < line.Count && line[at].GetWeight() >= a.GetWeight()) at++;
                line.Insert(at, a);
            }
            else line.Add(a);                               // polite: to the end
        }
    }

    // Your animals, found by the names of their classes.
    public static class Farm
    {
        // An animal of yours: Farm.Make(scene, "Sheep", "Animal", "Dolly", "white", 60).
        // parent is the class it must inherit from.
        public static Animal Make(Scene scene, string className, string parent, params object[] args)
        {
            Type type = scene.FindClass(className, 0, className);

            bool inherits = false;
            for (Type t = type.BaseType; t != null; t = t.BaseType)
                if (t.Name == parent) inherits = true;
            if (!inherits)
                scene.Lock(className, className + " should inherit from " + parent);
            if (type.IsAbstract)
                scene.Lock(className, className + " is abstract, so no " + className + " can be created. Does it have Legs and Sound?");

            Type[] kinds = new Type[args.Length];
            List<string> names = new List<string>();
            for (int i = 0; i < args.Length; i++)
            {
                kinds[i] = args[i].GetType();
                names.Add(Words.TypeName(kinds[i]));
            }
            string shape = className + "(" + string.Join(", ", names) + ")";
            ConstructorInfo maker = type.GetConstructor(kinds);
            if (maker == null)
                scene.Lock(shape, className + " has no public constructor " + shape);

            object made = null;
            try { made = maker.Invoke(args); }
            catch (TargetInvocationException e) { scene.Crash(e.InnerException, "new " + shape); }
            return (Animal)made;
        }
    }
}
