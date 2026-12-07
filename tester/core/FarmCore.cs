// Animal Farm - the tester's core, shared by every stage.
//
// It finds your classes by name, plays the scenes of a stage against them, keeps its own model of
// what each structure should hold, and writes what happened to a log, one JSON object per line.
// The log's format is tester/LOG.md in the central repository. Nothing in this file is yours to
// write or to change.
#nullable disable

// The one line to add to your own Main, if you want to run the scenes on your computer:
//     FarmTester.Run();
public static class FarmTester
{
    public static void Run() { FarmKit.Runner.RunHere(); }
}

// Everything else lives in a namespace of its own, with its usings inside, so that no class of
// yours (a Stack, a Queue, a List) can be mistaken for one the tester uses.
namespace FarmKit
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Dynamic;
    using System.Globalization;
    using System.IO;
    using System.IO.Compression;
    using System.Reflection;
    using System.Text;

    // ---- a stage and its scenes -------------------------------------------------------------

    public delegate void SceneBody(Scene scene);

    public class ScenePlan
    {
        public string Id;
        public string Title;
        public SceneBody Body;
        public int Seconds;
        public bool Optional;   // a bonus: played and shown, but it never turns the run red
    }

    public class StagePlan
    {
        public int Number;
        public List<ScenePlan> Scenes = new List<ScenePlan>();

        public StagePlan(int number) { this.Number = number; }

        public void Scene(string id, string title, SceneBody body) { Scene(id, title, body, 10); }

        // seconds: how long the scene may run before it is declared frozen.
        public void Scene(string id, string title, SceneBody body, int seconds)
        {
            ScenePlan plan = new ScenePlan();
            plan.Id = id;
            plan.Title = title;
            plan.Body = body;
            plan.Seconds = seconds;
            this.Scenes.Add(plan);
        }

        // A scene for a bonus part of the stage. It may stay locked, or fail, and the run is still ok.
        public void Bonus(string id, string title, SceneBody body)
        {
            Scene(id, title, body, 10);
            this.Scenes[this.Scenes.Count - 1].Optional = true;
        }
    }

    // ---- the model: what a structure should hold ----------------------------------------------

    // One model per kind of structure. A later stage adds a kind by adding a class like LineModel.
    public abstract class Model
    {
        public abstract string Kind { get; }
        public abstract bool Knows(string op, int argCount);
        public abstract bool Answers(string op);
        public abstract object Apply(string op, object[] args);
        public abstract int Count { get; }
        public abstract IEnumerable<object> Items();
    }

    // A line: things enter and leave at both ends. Stage 1's NodeList<T>.
    public class LineModel : Model
    {
        private LinkedList<object> items = new LinkedList<object>();

        public override string Kind { get { return "line"; } }
        public override int Count { get { return this.items.Count; } }
        public override IEnumerable<object> Items() { return this.items; }

        public override bool Knows(string op, int argCount)
        {
            switch (op)
            {
                case "IsEmpty": case "Length": case "GetFirst": case "GetLast":
                case "RemoveFirst": case "RemoveLast": case "ToString":
                    return argCount == 0;
                case "AddFirst": case "AddLast": case "IsContains":
                    return argCount == 1;
            }
            return false;
        }

        public override bool Answers(string op) { return op != "AddFirst" && op != "AddLast"; }

        public override object Apply(string op, object[] args)
        {
            switch (op)
            {
                case "IsEmpty": return this.items.Count == 0;
                case "Length": return this.items.Count;
                case "AddFirst": this.items.AddFirst(args[0]); return null;
                case "AddLast": this.items.AddLast(args[0]); return null;
                case "IsContains": return this.items.Contains(args[0]);
                case "ToString":
                    StringBuilder text = new StringBuilder("[");
                    foreach (object item in this.items)
                    {
                        if (text.Length > 1) text.Append(", ");
                        text.Append(Words.Plain(item));
                    }
                    return text.Append("]").ToString();
            }
            if (this.items.Count == 0)
                throw new TesterBug(op + " on an empty line: the scene breaks the operation's own assumption");
            object value;
            switch (op)
            {
                case "GetFirst": return this.items.First.Value;
                case "GetLast": return this.items.Last.Value;
                case "RemoveFirst": value = this.items.First.Value; this.items.RemoveFirst(); return value;
                case "RemoveLast": value = this.items.Last.Value; this.items.RemoveLast(); return value;
            }
            throw new TesterBug("the line model does not know " + op);
        }
    }

    // ---- a structure of theirs, as a scene holds it -------------------------------------------

    // A scene holds this in a variable of type dynamic, so farm.AddLast(boxer) is written as plain
    // code. Every call lands in Scene.Call, which applies it to their object and to the model.
    public class Structure : DynamicObject
    {
        internal Scene scene;
        internal string name;
        internal string className;
        internal object theirs;
        internal Type type;
        internal Model model;
        internal bool hasToString;
        internal string lastWant;
        internal string lastGot;
        internal Dictionary<string, MethodInfo> methods = new Dictionary<string, MethodInfo>();

        public override bool TryInvokeMember(InvokeMemberBinder binder, object[] args, out object result)
        {
            result = this.scene.Call(this, binder.Name, args);
            return true;
        }

        public override string ToString() { return (string)this.scene.Call(this, "ToString", new object[0]); }
    }

    // ---- how a scene ends early ----------------------------------------------------------------

    internal class Stop : Exception
    {
        public string Result;      // failed, locked, crashed
        public string Say;         // one sentence for the console and the summary
        public Stop(string result, string say) : base(say) { this.Result = result; this.Say = say; }
    }

    // The tester itself is wrong, not the student's code.
    internal class TesterBug : Exception
    {
        public TesterBug(string message) : base(message) { }
    }

    // ---- a scene while it plays ------------------------------------------------------------------

    public class Scene
    {
        private const int Big = 24;     // a structure longer than this is logged as a summary

        internal Log log;
        private bool quiet;
        private long quietCalls;
        private Json pending;       // a call made quietly, written only if it goes wrong
        private List<object> cast = new List<object>();
        private List<string> castIds = new List<string>();

        internal Scene(Log log) { this.log = log; }

        // A new structure of theirs: New("register", new LineModel(), "NodeList", typeof(Animal)).
        public dynamic New(string name, Model model, string className, params Type[] of)
        {
            Structure s = new Structure();
            s.scene = this;
            s.name = name;
            s.model = model;
            s.className = className;

            Json line = new Json().S("new", name).S("kind", model.Kind).S("class", className);
            if (of.Length > 0) line.S("of", Words.TypeName(of[0]));
            this.log.Write(line);

            string generic = className + (of.Length > 0 ? "<T>" : "");
            Type open = FindClass(className, of.Length, generic);
            s.type = of.Length > 0 ? open.MakeGenericType(of) : open;
            ConstructorInfo maker = s.type.GetConstructor(Type.EmptyTypes);
            if (maker == null)
                Lock(className + "()", generic + " has no public constructor without parameters");
            try { s.theirs = maker.Invoke(new object[0]); }
            catch (TargetInvocationException e) { Crash(e.InnerException, "new " + className + "()"); }

            MethodInfo text = s.type.GetMethod("ToString", BindingFlags.Public | BindingFlags.Instance, null, Type.EmptyTypes, null);
            s.hasToString = text != null && text.DeclaringType != typeof(object);

            Json after = new Json().S("after", "new").S("on", name);
            bool same = State(s, after);
            if (!same) after.S("fail", "diverged");
            this.log.Write(after);
            if (!same)
                throw new Stop("failed", "A new " + className + " should be empty: " + Differs(s));
            return s;
        }

        // An answer the tester works out itself, from several calls: Check("TotalLegs", legs, 10).
        public void Check(string what, object got, object want)
        {
            bool same = object.Equals(got, want);
            Json line = new Json().S("check", what).S("want", Id(want)).S("got", Id(got));
            if (!same) line.S("fail", "answer");
            this.log.Write(line);
            if (!same)
                throw new Stop("failed", what + " should be " + Id(want) + "; yours is " + Id(got) + ".");
        }

        // Many calls that are checked but not logged one by one: a farm of thousands.
        public void Quietly(string what, Action body)
        {
            this.log.Write(new Json().S("quiet", what));
            this.quiet = true;
            this.quietCalls = 0;
            Stopwatch watch = Stopwatch.StartNew();
            try { body(); }
            finally { this.quiet = false; }
            long ms = Environment.GetEnvironmentVariable("FARM_FIXED_TIMES") == "1" ? 0 : watch.ElapsedMilliseconds;
            this.log.Write(new Json().S("quiet-end", what).N("calls", this.quietCalls).N("ms", ms));
        }

        // A second variable for the same structure: Alias("animalFarm", manor).
        public void Alias(string name, object structure)
        {
            this.log.Write(new Json().S("alias", name).S("of", ((Structure)structure).name));
        }

        // Every call a scene makes on a structure comes through here.
        internal object Call(Structure s, string op, object[] args)
        {
            if (!s.model.Knows(op, args.Length))
                throw new TesterBug("a scene calls " + op + " with " + args.Length + " argument(s) on a " + s.model.Kind);

            string shown = Shown(op, args);
            Json call = new Json().S("call", op).S("on", s.name).L("args", Ids(args));
            if (this.quiet) { this.quietCalls++; this.pending = call; }
            else this.log.Write(call);

            MethodInfo method = FindMethod(s, op, args.Length);

            bool answers = s.model.Answers(op);
            object want = s.model.Apply(op, args);
            object got = null;
            try
            {
                got = method.Invoke(s.theirs, args);
            }
            catch (TargetInvocationException e)
            {
                Crash(e.InnerException, shown);
            }
            catch (ArgumentException)
            {
                Lock(op, op + " does not accept " + Describe(args) + ": check the type of its parameter");
            }

            Json after = new Json().S("after", op).S("on", s.name);
            bool rightAnswer = true;
            if (answers)
            {
                rightAnswer = object.Equals(want, got);
                after.Raw("answer", new Json().S("want", Id(want)).S("got", Id(got)).ToString());
            }
            bool same = this.quiet || State(s, after);

            if (rightAnswer && same)
            {
                if (!this.quiet) this.log.Write(after);
                this.pending = null;
                return got;
            }
            after.S("fail", rightAnswer ? "diverged" : "answer");
            Reveal();
            this.log.Write(after);
            if (!rightAnswer)
                throw new Stop("failed", shown + " should answer " + Id(want) + "; yours answered " + Id(got) + ".");
            throw new Stop("failed", "After " + shown + " " + Differs(s));
        }

        // Adds what the structure should hold and what theirs holds to a log line.
        // False when the two are known to differ.
        private bool State(Structure s, Json line)
        {
            int count = s.model.Count;
            List<string> want = new List<string>();
            List<string> plain = new List<string>();
            foreach (object item in s.model.Items())
            {
                if (count <= Big) want.Add(Id(item));
                plain.Add(Words.Plain(item));
                if (count > Big && plain.Count == 3) break;
            }
            if (count > Big)
            {
                // Too long to draw or to read back through their ToString: the size and the front.
                line.N("size", count).L("front", plain);
                return true;
            }
            line.L("want", want);
            s.lastWant = "[" + string.Join(", ", plain) + "]";
            s.lastGot = null;
            if (!s.hasToString) return true;

            string text = null;
            try { text = s.theirs.ToString(); }
            catch (Exception e)
            {
                this.log.Write(line);
                Crash(e, "ToString()");
            }
            s.lastGot = text;
            List<string> got = Words.ParseList(text);
            if (got == null)
            {
                // Not the [a, b] shape, so their structure cannot be read. An explicit ToString
                // call in a scene is what judges the shape.
                line.S("gotText", text == null ? "null" : text);
                return true;
            }
            line.L("got", got);
            if (got.Count != plain.Count) return false;
            for (int i = 0; i < got.Count; i++)
                if (got[i] != plain[i]) return false;
            return true;
        }

        private static string Differs(Structure s)
        {
            return "the " + s.model.Kind + " should read " + s.lastWant + "; yours reads " + s.lastGot + ".";
        }

        // ---- finding their classes and methods ------------------------------------------------

        internal Type FindClass(string className, int typeParameters, string generic)
        {
            string wanted = typeParameters > 0 ? className + "`" + typeParameters : className;
            Type sameLetters = null;
            Type otherShape = null;
            foreach (Type t in typeof(Animal).Assembly.GetTypes())
            {
                if (t.IsNested || t.Namespace == "FarmKit") continue;
                if (t.Name == wanted) return t;
                if (string.Equals(t.Name, wanted, StringComparison.OrdinalIgnoreCase)) sameLetters = t;
                string bare = t.Name.Split('`')[0];
                if (bare == className) otherShape = t;
            }
            if (sameLetters != null)
                Lock(generic, "found a class named " + sameLetters.Name.Split('`')[0] + ", but names are case-sensitive: it should be " + className);
            if (otherShape != null)
                Lock(generic, typeParameters > 0
                    ? "found " + className + ", but it should be generic: " + generic
                    : "found " + className + ", but it should not be generic");
            Lock(generic, "there is no class " + generic);
            return null;
        }

        private MethodInfo FindMethod(Structure s, string op, int argCount)
        {
            string key = op + "/" + argCount;
            MethodInfo found;
            if (s.methods.TryGetValue(key, out found)) return found;

            string owner = s.className;
            if (op == "ToString" && !s.hasToString)
                Lock(op, owner + " does not override ToString");

            MethodInfo otherCount = null;
            MethodInfo hidden = null;
            MethodInfo sameLetters = null;
            BindingFlags all = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            foreach (MethodInfo m in s.type.GetMethods(all))
            {
                if (m.DeclaringType == typeof(object) && op != "ToString") continue;
                if (m.Name == op)
                {
                    if (m.GetParameters().Length != argCount) otherCount = m;
                    else if (!m.IsPublic) hidden = m;
                    else if (found == null) found = m;
                }
                else if (string.Equals(m.Name, op, StringComparison.OrdinalIgnoreCase)) sameLetters = m;
            }
            if (found == null)
            {
                if (hidden != null) Lock(op, op + " is not public");
                if (otherCount != null)
                    Lock(op, op + " should take " + argCount + " parameter" + (argCount == 1 ? "" : "s") + ", yours takes " + otherCount.GetParameters().Length);
                if (sameLetters != null)
                    Lock(op, "found " + sameLetters.Name + ", but names are case-sensitive: it should be " + op);
                Lock(op, owner + " has no method " + op);
            }
            if (s.model.Answers(op) && found.ReturnType == typeof(void))
                Lock(op, op + " should return a value, yours is void");
            s.methods[key] = found;
            return found;
        }

        // ---- ending a scene early ---------------------------------------------------------------

        private void Reveal()
        {
            if (this.pending != null) this.log.Write(this.pending);
            this.pending = null;
        }

        internal void Lock(string needs, string why)
        {
            Reveal();
            this.log.Write(new Json().S("locked", needs).S("why", why));
            throw new Stop("locked", "Needs " + needs + ": " + why + ".");
        }

        internal void Crash(Exception e, string shown)
        {
            Reveal();
            string kind = e == null ? "Exception" : e.GetType().Name;
            this.log.Write(new Json().S("crash", kind).S("in", shown));
            throw new Stop("crashed", shown + " crashed: " + kind + ".");
        }

        // ---- names for values ---------------------------------------------------------------------

        // The name a value goes by in the log. An animal is announced the first time it is seen;
        // a second animal with the same name gets a number, since it is a different animal.
        internal string Id(object value)
        {
            Animal animal = value as Animal;
            if (animal == null) return Words.Plain(value);
            for (int i = 0; i < this.cast.Count; i++)
                if (object.ReferenceEquals(this.cast[i], value)) return this.castIds[i];
            string name = animal.GetName();
            string id = name;
            for (int n = 2; this.castIds.Contains(id); n++) id = name + "-" + n;
            this.cast.Add(value);
            this.castIds.Add(id);
            this.log.Write(new Json().Raw("cast", new Json().S("id", id).S("name", name)
                .S("is", animal.GetType().Name).S("color", animal.GetColor()).N("weight", animal.GetWeight()).ToString()));
            return id;
        }

        private List<string> Ids(object[] values)
        {
            List<string> ids = new List<string>();
            foreach (object value in values) ids.Add(Id(value));
            return ids;
        }

        private string Shown(string op, object[] args)
        {
            return op + "(" + string.Join(", ", Ids(args)) + ")";
        }

        private static string Describe(object[] args)
        {
            List<string> kinds = new List<string>();
            foreach (object arg in args) kinds.Add(arg == null ? "null" : Words.TypeName(arg.GetType()));
            return "(" + string.Join(", ", kinds) + ")";
        }
    }

    // ---- small helpers ---------------------------------------------------------------------------

    internal static class Words
    {
        // A value as their ToString would print it.
        public static string Plain(object value)
        {
            if (value == null) return "null";
            if (value is bool) return (bool)value ? "true" : "false";
            return Convert.ToString(value, CultureInfo.InvariantCulture);
        }

        public static string TypeName(Type t)
        {
            if (t == typeof(int)) return "int";
            if (t == typeof(string)) return "string";
            if (t == typeof(bool)) return "bool";
            if (t == typeof(double)) return "double";
            return t.Name.Split('`')[0];
        }

        // "[a, b]" as a list; null when the text does not have that shape.
        public static List<string> ParseList(string text)
        {
            if (text == null) return null;
            string t = text.Trim();
            if (t.Length < 2 || t[0] != '[' || t[t.Length - 1] != ']') return null;
            List<string> items = new List<string>();
            string inside = t.Substring(1, t.Length - 2);
            if (inside.Trim().Length == 0) return items;
            foreach (string part in inside.Split(','))
            {
                if (part.Trim().Length == 0) return null;       // "[a, ]": not the shape
                items.Add(part.Trim());
            }
            return items;
        }
    }

    // One JSON object, built field by field.
    public class Json
    {
        private StringBuilder text = new StringBuilder("{");

        private Json Key(string key)
        {
            if (this.text.Length > 1) this.text.Append(',');
            Quote(this.text, key);
            this.text.Append(':');
            return this;
        }

        public Json S(string key, string value) { Key(key); Quote(this.text, value); return this; }
        public Json N(string key, long value) { Key(key); this.text.Append(value.ToString(CultureInfo.InvariantCulture)); return this; }
        public Json B(string key, bool value) { Key(key); this.text.Append(value ? "true" : "false"); return this; }
        public Json Raw(string key, string json) { Key(key); this.text.Append(json); return this; }

        public Json L(string key, IList<string> values)
        {
            Key(key);
            this.text.Append('[');
            for (int i = 0; i < values.Count; i++)
            {
                if (i > 0) this.text.Append(',');
                Quote(this.text, values[i]);
            }
            this.text.Append(']');
            return this;
        }

        public override string ToString() { return this.text.ToString() + "}"; }

        private static void Quote(StringBuilder to, string value)
        {
            if (value == null) { to.Append("null"); return; }
            to.Append('"');
            foreach (char c in value)
            {
                if (c == '"') to.Append("\\\"");
                else if (c == '\\') to.Append("\\\\");
                else if (c == '\n') to.Append("\\n");
                else if (c == '\r') to.Append("\\r");
                else if (c == '\t') to.Append("\\t");
                else if (c < ' ' || c == (char)0x2028 || c == (char)0x2029) to.Append("\\u").Append(((int)c).ToString("x4"));
                else to.Append(c);
            }
            to.Append('"');
        }
    }

    // The log file. Every line is on disk before the next call starts, and the file is never held
    // open, so a scene that freezes or dies leaves everything up to that moment behind.
    public class Log
    {
        public readonly string Path;
        private static readonly UTF8Encoding Plain = new UTF8Encoding(false);

        public Log(string path) { this.Path = path; }

        public void Start() { File.WriteAllText(this.Path, "", Plain); }
        public void Write(Json line) { File.AppendAllText(this.Path, line.ToString() + "\n", Plain); }

        // After a process was stopped in the middle of a line.
        public void EndLine()
        {
            string all = File.ReadAllText(this.Path, Plain);
            if (all.Length > 0 && all[all.Length - 1] != '\n') File.AppendAllText(this.Path, "\n", Plain);
        }

        public string LastLine()
        {
            string[] lines = File.ReadAllLines(this.Path, Plain);
            for (int i = lines.Length - 1; i >= 0; i--)
                if (lines[i].Trim().Length > 0) return lines[i];
            return "";
        }
    }

    // ---- running a stage ---------------------------------------------------------------------------

    public static class Runner
    {
        public const int Format = 1;
        public const string Page = "https://spidercat-iasa.github.io/animal-farm/";
        private const int LinkLimit = 12000;    // characters; a longer log is handed over as a file

        private class Outcome
        {
            public ScenePlan Plan;
            public string Result;
            public string Say;
        }

        // On a student's computer: every scene in this process, one after another.
        public static void RunHere()
        {
            List<ScenePlan> scenes;
            int stage = Plans(out scenes);
            Log log = new Log(Env("FARM_LOG", "farm-log.jsonl"));
            Begin(log, stage, scenes);
            List<Outcome> outcomes = new List<Outcome>();
            foreach (ScenePlan plan in scenes) outcomes.Add(Play(plan, log));
            Finish(log, outcomes);
        }

        // In CI: each scene in a process of its own, so a scene that freezes or dies ends alone.
        public static int RunForCi()
        {
            List<ScenePlan> scenes;
            int stage = Plans(out scenes);
            Log log = new Log(Env("FARM_LOG", "farm-log.jsonl"));

            string only = Environment.GetEnvironmentVariable("FARM_SCENE");
            if (only != null)
            {
                foreach (ScenePlan plan in scenes)
                    if (plan.Id == only)
                    {
                        Outcome outcome = Play(plan, log);
                        File.WriteAllText(Env("FARM_SAY", "farm-say.txt"), outcome.Say == null ? "" : outcome.Say);
                    }
                return 0;
            }

            Begin(log, stage, scenes);
            List<Outcome> outcomes = new List<Outcome>();
            foreach (ScenePlan plan in scenes) outcomes.Add(PlayApart(plan, log));
            return Finish(log, outcomes);
        }

        // The stages built into this program: classes FarmKit.Stage1, FarmKit.Stage2, ...
        private static int Plans(out List<ScenePlan> scenes)
        {
            SortedDictionary<int, MethodInfo> found = new SortedDictionary<int, MethodInfo>();
            foreach (Type t in typeof(Runner).Assembly.GetTypes())
            {
                int number;
                if (t.Namespace != "FarmKit" || !t.Name.StartsWith("Stage")) continue;
                if (!int.TryParse(t.Name.Substring(5), out number)) continue;
                MethodInfo describe = t.GetMethod("Describe", BindingFlags.Public | BindingFlags.Static);
                if (describe != null) found[number] = describe;
            }
            scenes = new List<ScenePlan>();
            int last = 0;
            foreach (KeyValuePair<int, MethodInfo> stage in found)
            {
                StagePlan plan = new StagePlan(stage.Key);
                stage.Value.Invoke(null, new object[] { plan });
                scenes.AddRange(plan.Scenes);
                last = stage.Key;
            }
            if (last == 0) throw new TesterBug("no stage found: the scenes file is missing");
            return last;
        }

        private static void Begin(Log log, int stage, List<ScenePlan> scenes)
        {
            List<string> ids = new List<string>();
            List<string> optional = new List<string>();
            foreach (ScenePlan plan in scenes)
            {
                ids.Add(plan.Id);
                if (plan.Optional) optional.Add(plan.Id);
            }
            log.Start();
            Json header = new Json().N("farm", Format).N("stage", stage).L("scenes", ids);
            if (optional.Count > 0) header.L("optional", optional);
            log.Write(header);
        }

        private static Outcome Play(ScenePlan plan, Log log)
        {
            Outcome outcome = new Outcome();
            outcome.Plan = plan;
            outcome.Result = "ok";
            log.Write(new Json().S("scene", plan.Id));
            try
            {
                plan.Body(new Scene(log));
            }
            catch (Stop stop)
            {
                outcome.Result = stop.Result;
                outcome.Say = stop.Say;
            }
            catch (Exception e)
            {
                // Not their code: every call into it is caught where it is made.
                outcome.Result = "tester-error";
                outcome.Say = "The tester itself went wrong here, not your code. Tell your teacher: " + e.GetType().Name + ", " + e.Message;
                log.Write(new Json().S("tester-error", e.GetType().Name + ": " + e.Message));
            }
            log.Write(new Json().S("scene-end", plan.Id).S("result", outcome.Result));
            return outcome;
        }

        private static Outcome PlayApart(ScenePlan plan, Log log)
        {
            Outcome outcome = new Outcome();
            outcome.Plan = plan;
            string sayPath = System.IO.Path.GetTempFileName();

            ProcessStartInfo start = new ProcessStartInfo();
            string exe = Environment.ProcessPath;
            start.FileName = exe;
            if (System.IO.Path.GetFileNameWithoutExtension(exe).ToLowerInvariant() == "dotnet")
                start.ArgumentList.Add(Assembly.GetEntryAssembly().Location);
            start.Environment["FARM_SCENE"] = plan.Id;
            start.Environment["FARM_LOG"] = log.Path;
            start.Environment["FARM_SAY"] = sayPath;
            start.UseShellExecute = false;
            start.RedirectStandardInput = true;
            start.RedirectStandardOutput = true;
            start.RedirectStandardError = true;

            List<string> printed = new List<string>();
            bool overflow = false;
            DataReceivedEventHandler keep = delegate (object sender, DataReceivedEventArgs e)
            {
                if (e.Data == null) return;
                lock (printed)
                {
                    if (e.Data.Contains("Stack overflow")) overflow = true;
                    if (printed.Count < 20) printed.Add(e.Data.Length > 200 ? e.Data.Substring(0, 200) : e.Data);
                }
            };

            Process child = new Process();
            child.StartInfo = start;
            child.OutputDataReceived += keep;
            child.ErrorDataReceived += keep;
            child.Start();
            child.StandardInput.Close();
            child.BeginOutputReadLine();
            child.BeginErrorReadLine();

            bool finished = child.WaitForExit(plan.Seconds * 1000);
            if (!finished)
            {
                try { child.Kill(true); } catch (Exception) { }
            }
            child.WaitForExit();

            log.EndLine();
            string last = log.LastLine();
            string ending = "\"scene-end\":\"" + plan.Id + "\",\"result\":\"";
            int at = last.IndexOf(ending);
            if (!finished)
            {
                outcome.Result = "froze";
                outcome.Say = "Did not finish within " + plan.Seconds + " seconds. Look for a loop that never ends.";
                log.Write(new Json().N("froze", plan.Seconds));
                log.Write(new Json().S("scene-end", plan.Id).S("result", "froze"));
            }
            else if (at >= 0)
            {
                string rest = last.Substring(at + ending.Length);
                outcome.Result = rest.Substring(0, rest.IndexOf('"'));
                outcome.Say = File.Exists(sayPath) ? File.ReadAllText(sayPath) : "";
                if (outcome.Say.Length == 0) outcome.Say = null;
            }
            else
            {
                outcome.Result = "crashed";
                if (overflow)
                {
                    outcome.Say = "The program died of a stack overflow: a function that keeps calling itself and never stops.";
                    log.Write(new Json().S("crash", "StackOverflowException"));
                }
                else
                {
                    outcome.Say = "The program stopped in the middle of the scene (exit code " + child.ExitCode + ").";
                    log.Write(new Json().N("died", child.ExitCode));
                }
                log.Write(new Json().S("scene-end", plan.Id).S("result", "crashed"));
            }
            try { File.Delete(sayPath); } catch (Exception) { }

            if (printed.Count > 0 && !overflow)
            {
                Console.WriteLine("Printed by your code during \"" + plan.Title + "\" (the first lines):");
                foreach (string line in printed) Console.WriteLine("    | " + line);
            }
            return outcome;
        }

        // The closing line of the log, the console summary, the Markdown summary, the link.
        private static int Finish(Log log, List<Outcome> outcomes)
        {
            Dictionary<string, int> counts = new Dictionary<string, int>();
            foreach (string result in new string[] { "ok", "failed", "locked", "crashed", "froze", "tester-error" })
                counts[result] = 0;
            foreach (Outcome o in outcomes) counts[o.Result]++;

            Json end = new Json().B("end", true);
            foreach (KeyValuePair<string, int> count in counts)
                if (count.Key != "tester-error" || count.Value > 0) end.N(count.Key, count.Value);
            log.Write(end);

            // A bonus scene is counted apart: whatever its result, it does not decide the run.
            int required = 0, requiredOk = 0, bonus = 0, bonusOk = 0;
            foreach (Outcome o in outcomes)
            {
                if (o.Plan.Optional) { bonus++; if (o.Result == "ok") bonusOk++; }
                else { required++; if (o.Result == "ok") requiredOk++; }
            }
            bool allOk = requiredOk == required;
            string verdict = allOk ? "All ok" : requiredOk + " of " + required + " scenes ok";
            if (bonus > 0) verdict += bonusOk == bonus ? ", and the bonus too" : ", the bonus is not done";
            string link = Link(log);

            Console.WriteLine();
            int number = 0;
            foreach (Outcome o in outcomes)
            {
                number++;
                Console.WriteLine("  " + o.Result.ToUpperInvariant().PadRight(8) + number + ". " + o.Plan.Title + (o.Plan.Optional ? " (bonus)" : ""));
                if (o.Say != null) Console.WriteLine("          " + o.Say);
            }
            Console.WriteLine();
            Console.WriteLine(verdict + ".");
            Console.WriteLine();
            if (link != null) Console.WriteLine("Watch your farm: " + link);
            else Console.WriteLine("Watch your farm: open " + Page + " and drop this file on it: " + System.IO.Path.GetFullPath(log.Path));

            string summaryPath = Environment.GetEnvironmentVariable("FARM_SUMMARY");
            if (summaryPath != null)
            {
                StringBuilder md = new StringBuilder();
                md.Append("## " + verdict + "\n\n");
                if (link != null) md.Append("**[Watch your farm](" + link + ")**\n\n");
                else md.Append("**Watch your farm:** download `farm-log` below, open " + Page + " and drop the file on the page.\n\n");
                md.Append("| | scene | result | |\n|---|---|---|---|\n");
                number = 0;
                foreach (Outcome o in outcomes)
                {
                    number++;
                    string say = o.Say == null ? "" : o.Say.Replace("|", "\\|").Replace("<", "&lt;").Replace("\n", " ");
                    md.Append("| " + number + " | " + o.Plan.Title + (o.Plan.Optional ? " (bonus)" : "") + " | " + o.Result + " | " + say + " |\n");
                }
                File.WriteAllText(summaryPath, md.ToString());
            }
            return allOk ? 0 : 1;
        }

        // The page's address with the whole log inside it, after the #. Null when it is too long.
        private static string Link(Log log)
        {
            byte[] raw = File.ReadAllBytes(log.Path);
            MemoryStream packed = new MemoryStream();
            using (GZipStream zip = new GZipStream(packed, CompressionLevel.Optimal))
                zip.Write(raw, 0, raw.Length);
            string text = Convert.ToBase64String(packed.ToArray()).TrimEnd('=').Replace('+', '-').Replace('/', '_');
            string link = Env("FARM_PAGE", Page) + "#v" + Format + "." + text;
            return link.Length <= LinkLimit ? link : null;
        }

        private static string Env(string name, string otherwise)
        {
            string value = Environment.GetEnvironmentVariable(name);
            return string.IsNullOrEmpty(value) ? otherwise : value;
        }
    }
}
